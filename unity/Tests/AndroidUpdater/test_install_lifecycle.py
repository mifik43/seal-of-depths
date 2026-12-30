#!/usr/bin/env python3
"""Host lifecycle regression: compile the actual native Activity and transfer code with Android doubles.
No Android package is downloaded or installed. Signature/archive verification is a controllable double;
actual size/SHA-256 verification uses UpdateTransfer.java.
"""
from pathlib import Path
import subprocess
import tempfile
import sys

SOURCE = Path(__file__).resolve().parents[2] / "Assets/Plugins/Android/RealmUpdater.androidlib/src/main/java/com/sealofdepths/updater"
# Optional source overrides allow running the same regression against the previous revision.
ACTIVITY = Path(sys.argv[1]) if len(sys.argv)>1 else SOURCE / "UpdateInstallActivity.java"
TRANSFER = Path(sys.argv[2]) if len(sys.argv)>2 else SOURCE / "UpdateTransfer.java"
STUBS = {
"android/os/Bundle.java": """package android.os;
public class Bundle { private final java.util.Map<String,Integer> map=new java.util.HashMap<>();
public int getInt(String key,int def){return map.getOrDefault(key,def);} public void putInt(String k,int v){map.put(k,v);}
}""",
"android/os/Handler.java": """package android.os;
public class Handler { public static final java.util.ArrayDeque<Runnable> delayed=new java.util.ArrayDeque<>();
public Handler(Object looper){} public void postDelayed(Runnable r,long ms){delayed.add(r);}
public static void tick(){while(!delayed.isEmpty())delayed.removeFirst().run();}
}""",
"android/net/Uri.java": """package android.net; public class Uri { public final String text; private Uri(String t){text=t;}
public static Uri parse(String t){return new Uri(t);} }""",
"android/content/DialogInterface.java": """package android.content; public interface DialogInterface {
interface OnClickListener{void onClick(DialogInterface d,int w);} interface OnCancelListener{void onCancel(DialogInterface d);}
}""",
"android/content/Intent.java": """package android.content; import android.net.Uri;
public class Intent {
public static final String ACTION_INSTALL_PACKAGE="android.intent.action.INSTALL_PACKAGE",EXTRA_RETURN_RESULT="return";
public static final int FLAG_GRANT_READ_URI_PERMISSION=1; public String action; public Uri data; public int flags; public ComponentName component;
public Intent(){} public Intent(String a){action=a;} public Intent(String a,Uri u){action=a;data=u;}
public long getLongExtra(String k,long d){return d;} public String getStringExtra(String k){return k;}
public Intent setDataAndType(Uri u,String t){data=u;return this;} public Intent setClipData(ClipData c){return this;}
public Intent addFlags(int f){flags|=f;return this;} public Intent putExtra(String k,boolean v){return this;}
public Intent setComponent(ComponentName c){component=c;return this;}
}""",
"android/content/ClipData.java": """package android.content; import android.net.Uri; public class ClipData { public static ClipData newRawUri(String s,Uri u){return new ClipData();} }""",
"android/content/ComponentName.java": """package android.content; public class ComponentName {public final String pkg,name;
public ComponentName(String p,String n){pkg=p;name=n;} }""",
"android/content/pm/ApplicationInfo.java": """package android.content.pm; public class ApplicationInfo {public static final int FLAG_SYSTEM=1,FLAG_UPDATED_SYSTEM_APP=2; public int flags;}""",
"android/content/pm/ActivityInfo.java": """package android.content.pm; public class ActivityInfo {public ApplicationInfo applicationInfo=new ApplicationInfo(); public String packageName="system",name="Installer";}""",
"android/content/pm/ResolveInfo.java": """package android.content.pm; public class ResolveInfo {public ActivityInfo activityInfo=new ActivityInfo();}""",
"android/content/pm/PackageManager.java": """package android.content.pm;
import android.content.Intent;
public class PackageManager {public static boolean permitted, trusted=true; public static long installed=1; public static final int MATCH_DEFAULT_ONLY=1;
public boolean canRequestPackageInstalls(){return permitted;}
public java.util.List<ResolveInfo> queryIntentActivities(Intent i,int flags){ResolveInfo r=new ResolveInfo();if(trusted)r.activityInfo.applicationInfo.flags=1;return java.util.Collections.singletonList(r);}
public long getPackageInfo(String p,int flags){return installed;}
}""",
"android/provider/Settings.java": """package android.provider; public class Settings {public static final String ACTION_MANAGE_UNKNOWN_APP_SOURCES="settings";}""",
"org/json/JSONObject.java": """package org.json; public class JSONObject {public JSONObject put(String k,Object v){return this;}}""",
"android/app/Activity.java": """package android.app; import android.os.Bundle;import android.content.Intent;import android.content.pm.PackageManager;
public class Activity {
public static final int RESULT_CANCELED=0;public volatile boolean finishing,destroyed;
public final PackageManager manager=new PackageManager();
public final java.util.List<Intent> opened=new java.util.ArrayList<>();public final java.util.List<Integer> requests=new java.util.ArrayList<>();
public final java.util.concurrent.ConcurrentLinkedQueue<Runnable> ui=new java.util.concurrent.ConcurrentLinkedQueue<>();
public AlertDialog displayed;
protected void onCreate(Bundle b){} protected void onPostResume(){} protected void onPause(){} protected void onSaveInstanceState(Bundle b){}
protected void onActivityResult(int request,int result,Intent data){}protected void onDestroy(){destroyed=true;}
public Intent getIntent(){return new Intent();} public PackageManager getPackageManager(){return manager;}
public Object getMainLooper(){return null;}public boolean isFinishing(){return finishing;}public boolean isDestroyed(){return destroyed;}
public void finish(){finishing=true;}public void startActivityForResult(Intent i,int r){opened.add(i);requests.add(r);}
public void runOnUiThread(Runnable r){ui.add(r);}public void pump(){Runnable r;while((r=ui.poll())!=null)r.run();}
}""",
"android/app/AlertDialog.java": """package android.app;import android.content.DialogInterface;
public class AlertDialog implements DialogInterface{
public String title,positive,negative;public boolean closed;public OnClickListener yes,no;public OnCancelListener cancel;
public void dismiss(){closed=true;}public void clickYes(){if(closed||yes==null)throw new AssertionError("no open positive action");closed=true;yes.onClick(this,1);}
public void clickNo(){if(closed||no==null)throw new AssertionError("no open negative action");closed=true;no.onClick(this,-1);}
public void back(){if(closed||cancel==null)throw new AssertionError("no open cancel action");closed=true;cancel.onCancel(this);}
public static class Builder{private final Activity a;private final AlertDialog d=new AlertDialog();public Builder(Activity a){this.a=a;}
public Builder setTitle(String s){d.title=s;return this;}public Builder setMessage(String s){return this;}
public Builder setNegativeButton(String s,OnClickListener l){d.negative=s;d.no=l;return this;}
public Builder setPositiveButton(String s,OnClickListener l){d.positive=s;d.yes=l;return this;}
public Builder setOnCancelListener(OnCancelListener l){d.cancel=l;return this;}
public AlertDialog show(){a.displayed=d;return d;}
}}""",
"com/sealofdepths/updater/RealmUpdater.java": """package com.sealofdepths.updater;import android.app.Activity;import java.io.*;import java.security.*;
public class RealmUpdater {public static final String APP="com.sealofdepths.unitydemo";static File file;static boolean reject;static int verifyCount;
static class Release {long code=2,size=3;String version="0.2",sha;}
static Release parse(String ignored)throws Exception{Release r=new Release();r.sha=UpdateTransfer.hex(MessageDigest.getInstance("SHA-256").digest(new byte[]{1,2,3}));return r;}
static File candidate(Activity a,Release r){return file;}
static void verifyArchive(Activity a,File f,Release r)throws Exception{verifyCount++;if(reject)throw new Problem("archive signature mismatch");}
static long code(long installed){return installed;}static String diagnostic(Exception e,String s){return e.getMessage();}
static class Problem extends IOException{Problem(String s){super(s);}}
}""",
"com/sealofdepths/updater/InstallLifecycleTest.java": """package com.sealofdepths.updater;
import android.os.*;import android.app.Activity;import android.content.*;import android.content.pm.PackageManager;import java.io.*;import java.nio.file.*;
public class InstallLifecycleTest {
static int checks;
static void check(boolean ok,String name){if(!ok)throw new AssertionError(name);checks++;}
static UpdateInstallActivity start(Bundle state,boolean permitted){PackageManager.permitted=permitted;UpdateInstallActivity a=new UpdateInstallActivity();a.onCreate(state);a.onPostResume();return a;}
static Bundle save(UpdateInstallActivity a){Bundle b=new Bundle();a.onSaveInstanceState(b);return b;}
static void pumpUntil(UpdateInstallActivity a,java.util.function.BooleanSupplier condition)throws Exception{
long deadline=System.nanoTime()+3_000_000_000L;
while(!condition.getAsBoolean()&&System.nanoTime()<deadline){a.pump();Thread.sleep(2);}
a.pump();check(condition.getAsBoolean(),"worker completion");
}
static int last(UpdateInstallActivity a){return a.requests.get(a.requests.size()-1);}
static void complete(UpdateInstallActivity a,int code){a.onActivityResult(code,Activity.RESULT_CANCELED,new Intent());}
static void paused(UpdateInstallActivity a){a.onPause();}
public static void main(String[] args)throws Exception{
Path temp=Files.createTempDirectory("realm-install-test");RealmUpdater.file=temp.resolve("candidate-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.apk").toFile();
Files.write(RealmUpdater.file.toPath(),new byte[]{1,2,3});
try{
UpdateInstallActivity a=start(null,false);
check("Открыть настройки".equals(a.displayed.positive),"initial explicit permission offer");
a.displayed.clickYes();check(a.opened.size()==1&&"settings".equals(a.opened.get(0).action),"permission-only launch");
int request=last(a);paused(a);PackageManager.permitted=true;complete(a,request);a.onPostResume();
check("Установить".equals(a.displayed.positive)&&a.opened.size()==1,"permission return awaits explicit install");
Bundle saved=save(a);a.onDestroy();UpdateInstallActivity b=start(saved,true);
// The regression: state already restored after permission; old onCreate starts verification instead of showing the explicit offer.
Thread.sleep(30);b.pump();
check("Установить".equals(b.displayed.positive)&&b.opened.isEmpty(),"recreation after permission must not install automatically");
b.displayed.clickYes();pumpUntil(b,()->b.opened.size()==1);
check(Intent.ACTION_INSTALL_PACKAGE.equals(b.opened.get(0).action),"explicit action launches installer");
check(b.opened.get(0).data.text.startsWith("content://"+RealmUpdater.APP+".realm-update/candidate-"),"fixed provider authority");
check(b.opened.get(0).flags==Intent.FLAG_GRANT_READ_URI_PERMISSION&&"system".equals(b.opened.get(0).component.pkg),"system-only read grant");
int install=last(b);paused(b);complete(b,install);b.onPostResume();
check("Повторить".equals(b.displayed.positive),"cancelled install can retry without download");
b.displayed.clickYes();b.displayed.clickYes();pumpUntil(b,()->b.opened.size()==2);
int secondInstall=last(b);check(secondInstall!=install,"fresh request identity");
complete(b,install);check(b.opened.size()==2&&save(b).getInt("waiting",0)!=0,"old result cannot clear newer installer");
complete(b,999);check(save(b).getInt("waiting",0)!=0,"foreign result ignored");
paused(b);complete(b,secondInstall);b.onPostResume();b.displayed.clickNo();check(b.finishing,"return to game on cancellation");
UpdateInstallActivity c=start(null,false);c.displayed.clickYes();int c1=last(c);paused(c);c.onPostResume();paused(c);
Handler.tick();check(save(c).getInt("waiting",0)!=0,"paused fallback cannot clear request");
c.onPostResume();Handler.tick();check("Открыть настройки".equals(c.displayed.positive),"missing result fallback while resumed");
c.displayed.clickYes();int c2=last(c);check(c2!=c1,"new permission request ID");
complete(c,c1);check(save(c).getInt("waiting",0)!=0,"late permission result ignored");
Bundle pending=save(c);c.onDestroy();UpdateInstallActivity d=start(pending,false);
check(save(d).getInt("waitingRequest",0)==c2,"pending request survives recreation");complete(d,c2);d.onPostResume();
check("Открыть настройки".equals(d.displayed.positive),"denial remains explicit");d.displayed.back();check(d.finishing,"back returns to game");Handler.tick();
int verified=RealmUpdater.verifyCount;UpdateInstallActivity e=start(null,true);pumpUntil(e,()->e.opened.size()==1);
check(RealmUpdater.verifyCount==verified+1,"original explicit confirmation still verifies then launches");
e.onDestroy();RealmUpdater.reject=true;UpdateInstallActivity f=start(null,true);pumpUntil(f,()->"Установка не завершена".equals(f.displayed.title));
check(f.opened.isEmpty(),"archive validation failure blocks installer");f.onDestroy();RealmUpdater.reject=false;
Files.write(RealmUpdater.file.toPath(),new byte[]{1,2,4});verified=RealmUpdater.verifyCount;
UpdateInstallActivity g=start(null,true);pumpUntil(g,()->"Установка не завершена".equals(g.displayed.title));
check(g.opened.isEmpty()&&RealmUpdater.verifyCount==verified,"actual hash failure prevents archive/installer");g.onDestroy();
Files.write(RealmUpdater.file.toPath(),new byte[]{1,2,3});PackageManager.trusted=false;
UpdateInstallActivity h=start(null,true);pumpUntil(h,()->"Установка не завершена".equals(h.displayed.title));
check(h.opened.isEmpty(),"no untrusted installer");h.onDestroy();PackageManager.trusted=true;
UpdateInstallActivity i=start(null,false);PackageManager.permitted=true;i.displayed.clickYes();
check("Установить".equals(i.displayed.positive)&&i.opened.isEmpty(),"permission changed while settings-labelled button was visible: explicit confirmation");
i.displayed.clickNo();check(i.finishing,"defer after externally granted permission");
System.out.println("Android install lifecycle: "+checks+" checks passed");
}finally{Files.deleteIfExists(RealmUpdater.file.toPath());Files.deleteIfExists(temp);}
}}"""
}
with tempfile.TemporaryDirectory(prefix="realm-install-host-") as directory:
    root = Path(directory)
    for path, content in STUBS.items():
        dest = root / path
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_text(content, encoding="utf-8")
    classes = root / "classes"
    classes.mkdir()
    # javac module also works when only the JDK runtime launcher is on PATH.
    subprocess.run(["java", "-m", "jdk.compiler/com.sun.tools.javac.Main", "-encoding", "UTF-8", "-d", str(classes),
                    *map(str, root.rglob("*.java")), str(ACTIVITY), str(TRANSFER)], check=True)
    subprocess.run(["java", "-cp", str(classes), "com.sealofdepths.updater.InstallLifecycleTest"], check=True)
