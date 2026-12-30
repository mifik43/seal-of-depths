package com.sealofdepths.updater;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.ClipData;
import android.content.ComponentName;
import android.content.Intent;
import android.content.pm.ApplicationInfo;
import android.content.pm.PackageManager;
import android.content.pm.ResolveInfo;
import android.net.Uri;
import android.os.Bundle;
import android.provider.Settings;
import org.json.JSONObject;
import java.io.File;

/** Non-exported native activity owns the system result; Unity activity need not forward callbacks. */
public final class UpdateInstallActivity extends Activity {
    private static final int SETTINGS=701, INSTALL=702;
    private RealmUpdater.Release release;
    private File candidate;
    private int waiting,waitingRequest,nextRequest=703;
    private long returnGeneration;
    private boolean verifying,resumed,verifiedPending;
    private AlertDialog dialog;
    @Override public void onCreate(Bundle state){
        super.onCreate(state);
        try{
            Intent i=getIntent();
            JSONObject j=new JSONObject().put("packageName",RealmUpdater.APP)
                .put("versionCode",i.getLongExtra("code",0)).put("sizeBytes",i.getLongExtra("size",0))
                .put("versionName",i.getStringExtra("version")).put("sha256",i.getStringExtra("sha"))
                .put("apkUrl",i.getStringExtra("url"));
            release=RealmUpdater.parse(j.toString());
            candidate=RealmUpdater.candidate(this,release);
        }catch(Exception e){showFailure("Некорректные данные обновления.",false);return;}
        if(state!=null){
            waiting=state.getInt("waiting",0);
            waitingRequest=state.getInt("waitingRequest",waiting);
            nextRequest=Math.max(703,state.getInt("nextRequest",703));
            if(waiting!=SETTINGS&&waiting!=INSTALL)clearWaiting();
        }
        if(waiting==0){
            // A recreated activity may have been awaiting a fresh confirmation after
            // settings, retry or cancellation. Never infer consent from permission alone.
            if(state==null&&getPackageManager().canRequestPackageInstalls())verifyThenLaunch();
            else showReady(state==null?"APK готов к проверке и установке.":"Обновление восстановлено. Подтвердите установку.");
        }
    }
    @Override protected void onPostResume(){
        super.onPostResume();
        // OEM settings/install screens occasionally return without a result after recreation.
        resumed=true;
        if(verifiedPending){verifiedPending=false;launchInstaller();return;}
        final int kind=waiting,request=waitingRequest;
        final long generation=++returnGeneration;
        if(kind!=0)new android.os.Handler(getMainLooper()).postDelayed(()->{
            if(live()&&resumed&&returnGeneration==generation&&waiting==kind&&waitingRequest==request){
                clearWaiting();
                if(kind==SETTINGS)showReady("Возврат из настроек. Проверьте разрешение.");
                else showFailure("Android вернул управление без подтверждения установки. APK сохранён.",true);
            }
        },700);
    }
    @Override protected void onPause(){resumed=false;returnGeneration++;super.onPause();}
    @Override protected void onSaveInstanceState(Bundle out){
        super.onSaveInstanceState(out);
        out.putInt("waiting",waiting);out.putInt("waitingRequest",waitingRequest);out.putInt("nextRequest",nextRequest);
    }
    private void clearWaiting(){waiting=0;waitingRequest=0;returnGeneration++;}
    private int beginRequest(int kind)throws RealmUpdater.Problem{
        if(nextRequest>65534)throw new RealmUpdater.Problem("Слишком много попыток. Откройте обновление заново.");
        returnGeneration++;waiting=kind;waitingRequest=nextRequest++;
        return waitingRequest;
    }
    private boolean live(){return !isFinishing()&&!isDestroyed();}
    private void closeDialog(){if(dialog!=null)dialog.dismiss();dialog=null;}
    private void showReady(String detail){
        if(!live())return;
        closeDialog();clearWaiting();
        boolean permitted=getPackageManager().canRequestPackageInstalls();
        dialog=new AlertDialog.Builder(this).setTitle("Обновление "+release.version)
            .setMessage(detail+(permitted?"\nAndroid попросит подтвердить установку.":"\nРазрешите установку из этого приложения в настройках Android. После возврата нажмите «Установить»."))
            .setNegativeButton("Позже",(d,w)->finish())
            .setPositiveButton(permitted?"Установить":"Открыть настройки",(d,w)->{
                boolean allowedNow=getPackageManager().canRequestPackageInstalls();
                if(allowedNow!=permitted){
                    // The button was labelled for a different action; ask again.
                    showReady("Разрешение изменилось. Подтвердите следующий шаг.");return;
                }
                if(!allowedNow){
                    try{
                        int request=beginRequest(SETTINGS);
                        startActivityForResult(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,Uri.parse("package:"+RealmUpdater.APP)),request);
                    }catch(Exception e){clearWaiting();showFailure("Не удалось открыть настройки разрешения.",true);}
                }else verifyThenLaunch();
            }).setOnCancelListener(d->finish()).show();
    }
    private void showFailure(String detail,boolean retry){
        if(!live())return;
        closeDialog();clearWaiting();
        AlertDialog.Builder builder=new AlertDialog.Builder(this).setTitle("Установка не завершена").setMessage(detail)
            .setNegativeButton("Вернуться в игру",(d,w)->finish()).setOnCancelListener(d->finish());
        if(retry)builder.setPositiveButton("Повторить",(d,w)->showReady("Скачанный APK будет проверен повторно."));
        dialog=builder.show();
    }
    private void verifyThenLaunch(){
        if(verifying||!live())return;
        verifying=true;closeDialog();
        dialog=new AlertDialog.Builder(this).setTitle("Проверка APK").setMessage("Проверяем размер, SHA-256, версию и подпись…")
            .setNegativeButton("Отмена",(d,w)->finish()).setOnCancelListener(d->finish()).show();
        new Thread(()->{
            try{
                UpdateTransfer.Observer observer=new UpdateTransfer.Observer(){
                    public boolean cancelled(){return !live();}
                    public void status(String m,int p){}
                };
                if(!UpdateTransfer.hashMatches(candidate,release.size,release.sha,observer))
                    throw new RealmUpdater.Problem("APK отсутствует или контрольная сумма не совпадает. Скачайте его снова через меню игры.");
                RealmUpdater.verifyArchive(this,candidate,release);
                runOnUiThread(()->{verifying=false;if(live()){if(resumed)launchInstaller();else verifiedPending=true;}});
            }catch(Exception e){
                runOnUiThread(()->{verifying=false;if(live())showFailure(RealmUpdater.diagnostic(e,"Проверка APK"),false);});
            }
        },"Realm-APK-verification").start();
    }
    private void launchInstaller(){
        closeDialog();
        if(!getPackageManager().canRequestPackageInstalls()){showReady("Разрешение не предоставлено.");return;}
        try{
            Uri uri=Uri.parse("content://"+RealmUpdater.APP+".realm-update/"+candidate.getName());
            Intent install=new Intent(Intent.ACTION_INSTALL_PACKAGE);
            install.setDataAndType(uri,"application/vnd.android.package-archive");
            install.setClipData(ClipData.newRawUri("APK",uri));
            install.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            install.putExtra(Intent.EXTRA_RETURN_RESULT,true);
            ResolveInfo trusted=null;
            for(ResolveInfo info:getPackageManager().queryIntentActivities(install,PackageManager.MATCH_DEFAULT_ONLY)){
                if(info.activityInfo!=null&&info.activityInfo.applicationInfo!=null &&
                    (info.activityInfo.applicationInfo.flags&(ApplicationInfo.FLAG_SYSTEM|ApplicationInfo.FLAG_UPDATED_SYSTEM_APP))!=0){trusted=info;break;}
            }
            if(trusted==null)throw new RealmUpdater.Problem("Системный установщик APK недоступен.");
            install.setComponent(new ComponentName(trusted.activityInfo.packageName,trusted.activityInfo.name));
            int request=beginRequest(INSTALL);
            startActivityForResult(install,request);
        }catch(Exception e){clearWaiting();showFailure(RealmUpdater.diagnostic(e,"Android Installer"),true);}
    }
    @Override protected void onActivityResult(int request,int result,Intent data){
        super.onActivityResult(request,result,data);
        if(waiting==0||request!=waitingRequest)return; // Late/foreign results cannot clear a newer request.
        int kind=waiting;clearWaiting();
        if(kind==SETTINGS){
            showReady(getPackageManager().canRequestPackageInstalls()?"Разрешение получено.":"Разрешение не предоставлено. Можно повторить или вернуться в игру.");
        }else if(kind==INSTALL){
            try{
                long installed=RealmUpdater.code(getPackageManager().getPackageInfo(RealmUpdater.APP,0));
                if(installed>=release.code){finish();return;}
            }catch(Exception ignored){}
            showFailure(result==RESULT_CANCELED?"Android отменил или не завершил установку. APK сохранён.":"Android вернул результат "+result+", но новая версия ещё не установлена. APK сохранён.",true);
        }
    }
    @Override protected void onDestroy(){resumed=false;returnGeneration++;closeDialog();super.onDestroy();}
}
