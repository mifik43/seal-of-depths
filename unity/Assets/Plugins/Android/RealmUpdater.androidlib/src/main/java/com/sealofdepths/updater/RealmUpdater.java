package com.sealofdepths.updater;

import android.app.Activity;
import android.app.AlertDialog;
import android.app.ProgressDialog;
import android.content.ClipData;
import android.content.DialogInterface;
import android.content.Intent;
import android.content.pm.PackageInfo;
import android.content.pm.ApplicationInfo;
import android.content.pm.ResolveInfo;
import android.content.ComponentName;
import android.content.pm.PackageManager;
import android.content.pm.Signature;
import android.net.Uri;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.provider.Settings;
import org.json.JSONObject;
import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.net.URI;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;

import java.util.HashSet;
import java.util.Locale;
import java.util.Set;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import javax.net.ssl.HttpsURLConnection;

/** The native installer always asks the owner to confirm. No browser, secret, or silent install. */
public final class RealmUpdater {
    static final String APP = "com.sealofdepths.unitydemo";
    static final String MANIFEST = "https://raw.githubusercontent.com/mifik43/seal-of-depths/refs/heads/engine/unity/unity/mobile-update.json";
    static final long MAX_APK = 512L * 1024 * 1024;
    private static final Handler ui = new Handler(Looper.getMainLooper());
    private static final ExecutorService worker = Executors.newSingleThreadExecutor();
    private static boolean busy; // UI-thread only, one operation or prompt at a time.
    private RealmUpdater() {}
    static final class Release {
        final long code,size; final String version,sha,url;
        Release(long c,String v,String h,long s,String u){code=c;version=v;sha=h;size=s;url=u;}
    }
    static final class Problem extends IOException {
        Problem(String message){super(message);}
    }
    static final class Cancelled extends IOException {}
    static final class Cancel { volatile boolean stopped; }
    static boolean live(Activity a){return a != null && !a.isFinishing() && !a.isDestroyed();}
    static long code(PackageInfo p){return Build.VERSION.SDK_INT>=28?p.getLongVersionCode():p.versionCode;}
    static int signatureFlags(){return Build.VERSION.SDK_INT>=28?PackageManager.GET_SIGNING_CERTIFICATES:PackageManager.GET_SIGNATURES;}
    static Set<String> signers(PackageInfo p)throws Exception{
        Signature[] sig=Build.VERSION.SDK_INT>=28?
            (p.signingInfo==null?null:p.signingInfo.getApkContentsSigners()):p.signatures;
        if(sig==null || sig.length==0) throw new Problem("Не удалось прочитать подпись APK.");
        Set<String> set=new HashSet<>();
        for(Signature s:sig)set.add(hex(MessageDigest.getInstance("SHA-256").digest(s.toByteArray())));
        return set;
    }
    static String hex(byte[] data){
        StringBuilder b=new StringBuilder(data.length*2);
        for(byte v:data)b.append(String.format(Locale.ROOT,"%02x",v&255));
        return b.toString();
    }
    static long integer(JSONObject json,String key)throws Exception{
        Object value=json.get(key);
        if(!(value instanceof Integer)&&!(value instanceof Long))throw new Problem("Неверное поле "+key+".");
        return ((Number)value).longValue();
    }
    static String string(JSONObject json,String key)throws Exception{
        Object value=json.get(key);
        if(!(value instanceof String))throw new Problem("Неверное поле "+key+".");
        return (String)value;
    }
    static Release parse(String body)throws Exception{
        JSONObject j=new JSONObject(body);
        if(!APP.equals(string(j,"packageName")))throw new Problem("Манифест другого приложения.");
        long versionCode=integer(j,"versionCode"),size=integer(j,"sizeBytes");
        String v=string(j,"versionName"),sha=string(j,"sha256"),url=string(j,"apkUrl");
        if(versionCode<1 || versionCode>2100000000L || size<1 || size>MAX_APK
            || !v.matches("[0-9]{1,6}(\\.[0-9]{1,6}){1,3}") || !sha.matches("[0-9a-f]{64}"))
            throw new Problem("Некорректная версия, размер или контрольная сумма.");
        String expected="https://github.com/mifik43/seal-of-depths/releases/download/mobile-v"+versionCode+"/SealOfDepths-Unity-"+v+".apk";
        if(!expected.equals(url))throw new Problem("Неофициальный адрес APK.");
        return new Release(versionCode,v,sha,size,url);
    }
    static boolean allowedRedirect(URI u){
        String h=u.getHost();
        return "https".equals(u.getScheme()) && u.getUserInfo()==null && u.getFragment()==null
            && (u.getPort()==-1 || u.getPort()==443)
            && ("release-assets.githubusercontent.com".equals(h)||"objects.githubusercontent.com".equals(h));
    }
    static HttpsURLConnection connect(String address)throws Exception{
        HttpsURLConnection c=(HttpsURLConnection)new URL(address).openConnection();
        c.setConnectTimeout(15000);c.setReadTimeout(30000);c.setInstanceFollowRedirects(false);
        c.setUseCaches(false);c.setRequestProperty("Cache-Control","no-cache");
        c.setRequestProperty("Accept-Encoding","identity");
        c.setRequestProperty("User-Agent","SealOfDepths-Unity-Updater");
        return c;
    }
    static HttpsURLConnection apkConnection(Release r)throws Exception{
        String address=r.url;
        for(int i=0;i<4;i++){
            HttpsURLConnection c=connect(address);boolean retained=false;
            try{
                int status=c.getResponseCode();
                if(status==200){retained=true;return c;}
                if(status==301||status==302||status==303||status==307||status==308){
                    String location=c.getHeaderField("Location");
                    URI dest=location==null?null:new URI(location);
                    if(dest==null||!allowedRedirect(dest))throw new Problem("Недопустимое перенаправление APK.");
                    address=dest.toASCIIString();
                }else throw new Problem("Загрузка APK: HTTP "+status+".");
            }finally{if(!retained)c.disconnect();}
        }
        throw new Problem("Слишком много перенаправлений APK.");
    }
    static Release fetch()throws Exception{
        HttpsURLConnection c=connect(MANIFEST);
        try{
            int status=c.getResponseCode();
            if(status==404)return null; // No published update channel yet.
            if(status!=200)throw new Problem("Проверка обновления: HTTP "+status+".");
            ByteArrayOutputStream out=new ByteArrayOutputStream();
            try(InputStream in=c.getInputStream()){
                byte[] buffer=new byte[4096];int n;
                while((n=in.read(buffer))!=-1){if(out.size()+n>32768)throw new Problem("Манифест слишком велик.");out.write(buffer,0,n);}
            }
            return parse(new String(out.toByteArray(),StandardCharsets.UTF_8));
        }finally{c.disconnect();}
    }
    static void message(Activity a,String title,String body){
        if(!live(a))return;
        new AlertDialog.Builder(a).setTitle(title).setMessage(body).setPositiveButton("OK",null).show();
    }
    static String diagnostic(Exception e,String stage){
        return e instanceof Problem?e.getMessage():stage+": "+e.getClass().getSimpleName()+".";
    }
    public static void check(Activity activity,boolean manual){
        ui.post(()-> {
            if(!live(activity))return;
            if(Build.VERSION.SDK_INT<26 || !APP.equals(activity.getPackageName())){
                if(manual)message(activity,"Обновление","Поддерживается Android 8+ и официальная версия игры.");
                return;
            }
            if(busy)return;
            busy=true;
            worker.execute(()->{
                try{
                    PackageInfo installed=activity.getPackageManager().getPackageInfo(APP,signatureFlags());
                    Release release=fetch();
                    ui.post(()->{
                        if(!live(activity)){busy=false;return;}
                        if(release==null||release.code<=code(installed)){
                            busy=false;
                            if(manual)message(activity,"Обновление",release==null?"Канал обновлений пока не опубликован.":"Установлена актуальная версия.");
                        }else offer(activity,release);
                    });
                }catch(Exception e){ui.post(()->{busy=false;if(manual)message(activity,"Не удалось проверить",diagnostic(e,"Проверка обновлений"));});}
            });
        });
    }
    static void offer(Activity a,Release r){
        AlertDialog dialog=new AlertDialog.Builder(a).setTitle("Доступна новая версия")
            .setMessage("Версия "+r.version+" · "+String.format(Locale.ROOT,"%.1f",r.size/1048576.0)+" МБ.\nОбновление будет скачано в игре. Android попросит подтвердить установку. Сохранения и данные не удаляются.")
            .setNegativeButton("Позже",(d,w)->busy=false)
            .setPositiveButton("Скачать",(d,w)->download(a,r))
            .setOnCancelListener(d->busy=false).create();
        dialog.show();
    }
    static File directory(Activity a){return new File(a.getCacheDir(),UpdateProvider.DIRECTORY);}
    static File candidate(Activity a,Release r){return new File(directory(a),"candidate-"+r.sha+".apk");}
    static void cleanOwn(Activity a){
        File[] files=directory(a).listFiles();
        if(files!=null)for(File f:files)
            if("candidate.partial.apk".equals(f.getName())||f.getName().matches("candidate-[0-9a-f]{64}\\.apk"))deleteOwn(f);
    }
    static void deleteOwn(File file){if(file.exists())file.delete();}
    static void download(Activity a,Release release){
        if(!live(a)){busy=false;return;}
        Cancel cancel=new Cancel();
        ProgressDialog progress=new ProgressDialog(a);
        progress.setTitle("Загрузка обновления");progress.setProgressStyle(ProgressDialog.STYLE_HORIZONTAL);
        progress.setMax(100);progress.setProgress(0);progress.setCancelable(false);
        progress.setButton(DialogInterface.BUTTON_NEGATIVE,"Отмена",(d,w)->cancel.stopped=true);
        progress.show();
        worker.execute(()->{
            File finalFile=candidate(a,release),part=new File(finalFile.getParentFile(),"candidate.partial.apk");
            try{
                if(!finalFile.getParentFile().isDirectory()&&!finalFile.getParentFile().mkdirs())
                    throw new Problem("Не удалось создать временный каталог.");
                cleanOwn(a);
                if(finalFile.getParentFile().getUsableSpace()<release.size+32L*1024*1024)
                    throw new Problem("Недостаточно места для загрузки обновления.");
                MessageDigest hash=MessageDigest.getInstance("SHA-256");
                HttpsURLConnection c=apkConnection(release);
                try{
                    long header=c.getContentLengthLong();
                    if(header>=0&&header!=release.size)throw new Problem("Размер ответа не совпадает с манифестом.");
                    long received=0;int last=-1;
                    try(InputStream input=c.getInputStream();FileOutputStream output=new FileOutputStream(part)){
                        byte[] buffer=new byte[65536];int n;
                        while((n=input.read(buffer))!=-1){
                            if(cancel.stopped)throw new Cancelled();
                            received+=n;if(received>release.size)throw new Problem("APK превышает ожидаемый размер.");
                            output.write(buffer,0,n);hash.update(buffer,0,n);
                            int percent=(int)(received*100/release.size);
                            if(percent!=last){last=percent;ui.post(()->{if(live(a)&&progress.isShowing())progress.setProgress(percent);});}
                        }
                        output.getFD().sync();
                    }
                    if(received!=release.size||!release.sha.equals(hex(hash.digest())))
                        throw new Problem("Размер или SHA-256 APK не совпадает. Установка отменена.");
                }finally{c.disconnect();}
                if(cancel.stopped)throw new Cancelled();
                verifyArchive(a,part,release);
                if(cancel.stopped)throw new Cancelled();
                if(!part.renameTo(finalFile))throw new Problem("Не удалось сохранить проверенный APK.");
                ui.post(()->{
                    if(live(a))progress.dismiss();
                    if(cancel.stopped||!live(a)){deleteOwn(finalFile);busy=false;return;}
                    installOffer(a,release,finalFile);
                });
            }catch(Exception e){
                deleteOwn(part);deleteOwn(finalFile);
                ui.post(()->{if(live(a))progress.dismiss();busy=false;
                    if(!(e instanceof Cancelled)&&!cancel.stopped)message(a,"Обновление не скачано",diagnostic(e,"Загрузка")+"\nПовторите через меню обновления.");});
            }
        });
    }
    static void verifyArchive(Activity a, File file,Release release)throws Exception{
        PackageManager pm=a.getPackageManager();
        PackageInfo installed=pm.getPackageInfo(APP,signatureFlags());
        PackageInfo archive=pm.getPackageArchiveInfo(file.getAbsolutePath(),signatureFlags());
        if(archive==null||!APP.equals(archive.packageName)||code(archive)!=release.code
            ||!release.version.equals(archive.versionName)||code(archive)<=code(installed))
            throw new Problem("APK другого приложения, версии или устаревший.");
        if(!signers(installed).equals(signers(archive)))throw new Problem("Подпись APK не совпадает с установленной игрой.");
    }
    static void installOffer(Activity a,Release release,File file){
        AlertDialog dialog=new AlertDialog.Builder(a).setTitle("APK проверен")
            .setMessage("Версия "+release.version+" готова. Нажмите «Установить» и подтвердите системное окно Android. Если установка из этого источника запрещена, откроются настройки разрешения; вернитесь сюда и нажмите «Установить» ещё раз.")
            .setNegativeButton("Позже",(d,w)->{busy=false;deleteOwn(file);})
            .setPositiveButton("Установить",null)
            .setOnCancelListener(d->{busy=false;deleteOwn(file);}).create();
        dialog.setOnShowListener(d->dialog.getButton(DialogInterface.BUTTON_POSITIVE).setOnClickListener(v->{
            try{
                if(!a.getPackageManager().canRequestPackageInstalls()){
                    Intent settings=new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,Uri.parse("package:"+APP));
                    a.startActivity(settings); return; // No silent change; owner must explicitly permit and retry.
                }
                // The verified file is private; only this exact URI is granted to the system installer.
                Uri uri=Uri.parse("content://"+APP+".realm-update/"+file.getName());
                Intent install=new Intent(Intent.ACTION_INSTALL_PACKAGE);
                install.setDataAndType(uri,"application/vnd.android.package-archive");
                install.setClipData(ClipData.newRawUri("APK",uri));
                install.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                // Do not hand the URI to an arbitrary third-party intent handler.
                ResolveInfo trusted=null;
                for(ResolveInfo info:a.getPackageManager().queryIntentActivities(install,PackageManager.MATCH_DEFAULT_ONLY)){
                    if(info.activityInfo!=null&&info.activityInfo.applicationInfo!=null
                        &&(info.activityInfo.applicationInfo.flags&(ApplicationInfo.FLAG_SYSTEM|ApplicationInfo.FLAG_UPDATED_SYSTEM_APP))!=0){
                        trusted=info;break;
                    }
                }
                if(trusted==null)throw new Problem("Системный установщик APK недоступен.");
                install.setComponent(new ComponentName(trusted.activityInfo.packageName,trusted.activityInfo.name));
                if(!file.isFile()||file.length()!=release.size)throw new Problem("Временный APK недоступен. Скачайте его снова.");
                a.startActivity(install);
                dialog.dismiss();busy=false;
            }catch(Exception e){message(a,"Не удалось открыть установку",diagnostic(e,"Android Installer"));}
        }));
        dialog.show();
    }
}
