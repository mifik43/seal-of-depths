package com.sealofdepths.updater;

import android.app.Activity;
import android.app.AlertDialog;
import android.app.ProgressDialog;
import android.widget.Toast;
import android.content.DialogInterface;
import android.content.Intent;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;
import android.content.pm.Signature;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import org.json.JSONObject;
import java.io.ByteArrayOutputStream;
import java.io.File;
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
    static final String HOME_BASE = "https://coop.sssmall75.ru/updates/android-test/";
    static final String HOME_MANIFEST = HOME_BASE + "mobile-update.json";
    static final long MAX_APK = 512L * 1024 * 1024;
    private static final Handler ui = new Handler(Looper.getMainLooper());
    private static final ExecutorService worker = Executors.newSingleThreadExecutor();
    private static boolean busy;
    private static boolean foreground=true;
    private static Runnable deferred;
    private static AlertDialog channelChoice;
    private static Activity choiceActivity;
    private static String phase="Проверка обновлений"; // UI-thread only, one operation or prompt at a time.
    private RealmUpdater() {}
    static final class Release {
        final long code,size; final String version,sha,url; final boolean home;
        Release(long c,String v,String h,long s,String u,boolean test){code=c;version=v;sha=h;size=s;url=u;home=test;}
    }
    static final class Problem extends IOException {
        Problem(String message){super(message);}
    }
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
        String homeExpected=HOME_BASE+"mobile-v"+versionCode+"/SealOfDepths-Unity-"+v+".apk";
        boolean home=homeExpected.equals(url);
        if(!expected.equals(url)&&!home)throw new Problem("Неофициальный адрес APK.");
        return new Release(versionCode,v,sha,size,url,home);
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
    static HttpsURLConnection apkConnection(Release r,long offset)throws Exception{
        String address=r.url;
        for(int i=0;i<4;i++){
            HttpsURLConnection c=connect(address);boolean retained=false;
            if(offset>0)c.setRequestProperty("Range","bytes="+offset+"-");
            try{
                int status=c.getResponseCode();
                if(status==200||status==206||status==416||UpdateTransfer.retryable(status)){retained=true;return c;}
                if(status==301||status==302||status==303||status==307||status==308){
                    String location=c.getHeaderField("Location");
                    URI dest=location==null?null:new URI(location);
                    if(r.home||dest==null||!allowedRedirect(dest))throw new UpdateTransfer.Rejected("Недопустимое перенаправление APK.");
                    address=dest.toASCIIString();
                }else throw new UpdateTransfer.Rejected("Загрузка APK: HTTP "+status+".");
            }finally{if(!retained)c.disconnect();}
        }
        throw new UpdateTransfer.Rejected("Слишком много перенаправлений APK.");
    }
    static Release fetchOnce(boolean home)throws Exception{
        HttpsURLConnection c=connect(home?HOME_MANIFEST:MANIFEST);
        try{
            int status=c.getResponseCode();
            if(status==404)return null; // No published update channel yet.
            if(UpdateTransfer.retryable(status))throw new UpdateTransfer.Retry("Проверка обновления: HTTP "+status+".");
            if(status!=200)throw new Problem("Проверка обновления: HTTP "+status+".");
            ByteArrayOutputStream out=new ByteArrayOutputStream();
            try(InputStream in=c.getInputStream()){
                byte[] buffer=new byte[4096];int n;
                while((n=in.read(buffer))!=-1){if(out.size()+n>32768)throw new Problem("Манифест слишком велик.");out.write(buffer,0,n);}
            }
            Release r=parse(new String(out.toByteArray(),StandardCharsets.UTF_8));
            if(r.home!=home)throw new Problem("Манифест другого канала обновления.");
            return r;
        }finally{c.disconnect();}
    }
    static Release fetch(boolean home)throws Exception{
        for(int i=0;;i++){
            try{return fetchOnce(home);}
            catch(Exception e){
                if(i>=2||e instanceof Problem||!UpdateTransfer.temporary(e))throw e;
                Thread.sleep(1000*(i+1));
            }
        }
    }
    static void whenActive(Activity a,Runnable action){
        if(!live(a)){busy=false;deferred=null;return;}
        if(foreground)action.run();else deferred=()->{if(live(a))action.run();else busy=false;};
    }
    public static void onPaused(Activity a,boolean paused){
        ui.post(()->{
            foreground=!paused;
            if(!paused&&deferred!=null){Runnable r=deferred;deferred=null;r.run();}
        });
    }
    static void message(Activity a,String title,String body){
        if(!live(a))return;
        new AlertDialog.Builder(a).setTitle(title).setMessage(body).setPositiveButton("OK",null).show();
    }
    static String diagnostic(Exception e,String stage){
        return e instanceof Problem||e instanceof UpdateTransfer.Retry||e instanceof UpdateTransfer.Rejected?e.getMessage():stage+": "+e.getClass().getSimpleName()+".";
    }
    public static void check(Activity activity,boolean manual){
        if(!manual){checkChannel(activity,false,false);return;}
        ui.post(()->{
            if(!live(activity))return;
            if(channelChoice!=null&&choiceActivity!=activity&&!live(choiceActivity)){
                channelChoice.dismiss();channelChoice=null;choiceActivity=null;busy=false;
            }
            if(busy){Toast.makeText(activity,phase,Toast.LENGTH_SHORT).show();return;}
            busy=true;phase="Выбор канала обновления";
            choiceActivity=activity;
            channelChoice=new AlertDialog.Builder(activity).setTitle("Обновление игры")
                .setMessage("Стабильный выпуск — обычное обновление. Домашний тест — только для проверки новой сборки; возврат возможен лишь через более новую версию.")
                .setPositiveButton("Стабильный",(d,w)->{clearChoice();checkChannel(activity,true,false);})
                .setNegativeButton("Отмена",(d,w)->clearChoice())
                .setNeutralButton("Домашний тест",(d,w)->{clearChoice();checkChannel(activity,true,true);})
                .setOnCancelListener(d->clearChoice()).show();
        });
    }
    private static void clearChoice(){channelChoice=null;choiceActivity=null;busy=false;}
    private static void checkChannel(Activity activity,boolean manual,boolean home){
        ui.post(()-> {
            if(!live(activity))return;
            if(Build.VERSION.SDK_INT<26 || !APP.equals(activity.getPackageName())){
                if(manual)message(activity,"Обновление","Поддерживается Android 8+ и официальная версия игры.");
                return;
            }
            if(busy){if(manual)Toast.makeText(activity,phase,Toast.LENGTH_SHORT).show();return;}
            busy=true;phase="Проверка обновлений…";
            worker.execute(()->{
                try{
                    PackageInfo installed=activity.getPackageManager().getPackageInfo(APP,signatureFlags());
                    Release release=fetch(home);
                    // A stable startup must not discard a partially downloaded test update.
                    // The next actual download performs bounded cache cleanup.
                    ui.post(()->{
                        if(!live(activity)){busy=false;return;}
                        if(release==null||release.code<=code(installed)){
                            busy=false;
                            if(manual)message(activity,"Обновление",release==null?"Канал обновлений пока не опубликован.":"Установлена актуальная версия.");
                        }else whenActive(activity,()->offer(activity,release));
                    });
                }catch(Exception e){ui.post(()->{busy=false;if(manual)whenActive(activity,()->message(activity,"Не удалось проверить",diagnostic(e,"Проверка обновлений")));});}
            });
        });
    }
    static void offer(Activity a,Release r){
        phase="Доступно обновление "+r.version;
        AlertDialog dialog=new AlertDialog.Builder(a).setTitle(r.home?"Доступна тестовая версия":"Доступна новая версия")
            .setMessage("Версия "+r.version+" · "+String.format(Locale.ROOT,"%.1f",r.size/1048576.0)+" МБ.\nОбновление будет скачано в игре. Android попросит подтвердить установку. Сохранения и данные не удаляются.")
            .setNegativeButton("Позже",(d,w)->busy=false)
            .setPositiveButton("Скачать",(d,w)->download(a,r))
            .setOnCancelListener(d->busy=false).create();
        dialog.show();
    }
    static File directory(Activity a){return new File(a.getCacheDir(),UpdateProvider.DIRECTORY);}
    static File candidate(Activity a,Release r){return new File(directory(a),"candidate-"+r.sha+".apk");}
    static void cleanOther(Activity a,File keep,File partial){
        File[] files=directory(a).listFiles();
        if(files!=null)for(File f:files)
            if(!f.equals(keep)&&!f.equals(partial)&&("candidate.partial.apk".equals(f.getName())||
                f.getName().matches("candidate-[0-9a-f]{64}(\\.partial)?\\.apk")))deleteOwn(f);
    }
    static void deleteOwn(File file){if(file.exists())file.delete();}
    static UpdateTransfer.Response open(Release r,long offset)throws Exception{
        HttpsURLConnection c=apkConnection(r,offset);
        int status=c.getResponseCode();
        return new UpdateTransfer.Response(){
            public int status(){return status;}
            public long contentLength(){return c.getContentLengthLong();}
            public String contentRange(){return c.getHeaderField("Content-Range");}
            public InputStream body()throws Exception{return c.getInputStream();}
            public void close(){c.disconnect();}
        };
    }
    static void download(Activity a,Release release){
        if(!live(a)){busy=false;return;}
        phase="Загрузка / проверка обновления…";
        Cancel cancel=new Cancel();
        ProgressDialog progress=new ProgressDialog(a);
        progress.setTitle("Подготовка обновления");progress.setProgressStyle(ProgressDialog.STYLE_HORIZONTAL);
        progress.setMax(100);progress.setProgress(0);progress.setCancelable(false);
        progress.setButton(DialogInterface.BUTTON_NEGATIVE,"Отмена",(d,w)->cancel.stopped=true);
        progress.show();
        worker.execute(()->{
            File finalFile=candidate(a,release),part=new File(directory(a),"candidate-"+release.sha+".partial.apk");
            UpdateTransfer.Observer observer=new UpdateTransfer.Observer(){
                public boolean cancelled(){return cancel.stopped||!live(a);}
                public void status(String msg,int percent){
                    ui.post(()->{phase=msg;if(live(a)&&progress.isShowing()){progress.setTitle(msg);progress.setProgress(percent);}});
                }
            };
            try{
                if(!directory(a).isDirectory()&&!directory(a).mkdirs())throw new Problem("Не удалось создать временный каталог.");
                cleanOther(a,finalFile,part);
                boolean cached=false;
                if(finalFile.exists()){
                    observer.status("Проверка скачанного APK",100);
                    try{
                        cached=UpdateTransfer.hashMatches(finalFile,release.size,release.sha,observer);
                        if(cached)verifyArchive(a,finalFile,release);
                    }catch(UpdateTransfer.Cancelled e){throw e;}
                    catch(Exception e){cached=false;}
                    if(!cached)deleteOwn(finalFile);
                }
                if(!cached){
                    long available=directory(a).getUsableSpace();
                    if(available<Math.max(0,release.size-part.length())+32L*1024*1024)
                        throw new Problem("Недостаточно места для загрузки обновления.");
                    UpdateTransfer.obtain(part,release.size,release.sha,offset->open(release,offset),observer,Thread::sleep);
                    UpdateTransfer.stop(observer);
                    try{verifyArchive(a,part,release);}catch(Exception e){deleteOwn(part);throw e;}
                    if(!part.renameTo(finalFile))throw new Problem("Не удалось сохранить проверенный APK.");
                }
                UpdateTransfer.stop(observer);
                ui.post(()->{
                    if(live(a))progress.dismiss();
                    if(cancel.stopped||!live(a)){busy=false;return;}
                    whenActive(a,()->installOffer(a,release,finalFile));
                });
            }catch(Exception e){
                ui.post(()->{if(live(a))progress.dismiss();busy=false;
                    if(!(e instanceof UpdateTransfer.Cancelled)&&!cancel.stopped)
                        whenActive(a,()->retryOffer(a,release,diagnostic(e,"Загрузка")));
                });
            }
        });
    }
    static void retryOffer(Activity a,Release release,String error){
        if(!live(a))return;
        new AlertDialog.Builder(a).setTitle("Обновление не завершено")
            .setMessage(error+"\nПовторная попытка использует уже загруженные данные, если версия и SHA-256 не изменились.")
            .setPositiveButton("Повторить",(d,w)->checkChannel(a,true,release.home))
            .setNegativeButton("Позже",null).show();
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
        phase="APK проверен, ожидается подтверждение";
        AlertDialog dialog=new AlertDialog.Builder(a).setTitle("APK проверен")
            .setMessage("Версия "+release.version+" готова. Android запросит подтверждение установки. Если она не завершится, скачанный APK останется для повторной попытки.")
            .setNegativeButton("Позже",(d,w)->busy=false)
            .setPositiveButton("Установить",null)
            .setOnCancelListener(d->busy=false).create();
        dialog.setOnShowListener(d->dialog.getButton(DialogInterface.BUTTON_POSITIVE).setOnClickListener(v->{
            try{
                if(!file.isFile()||file.length()!=release.size){
                    dialog.dismiss();busy=false;retryOffer(a,release,"Временный APK недоступен. Скачайте его снова.");return;
                }
                Intent proxy=new Intent(a,UpdateInstallActivity.class);
                proxy.putExtra("code",release.code).putExtra("size",release.size)
                    .putExtra("version",release.version).putExtra("sha",release.sha).putExtra("url",release.url);
                a.startActivity(proxy);
                dialog.dismiss();busy=false;
            }catch(Exception e){message(a,"Не удалось открыть установку",diagnostic(e,"Android Installer"));}
        }));
        dialog.show();
    }
}
