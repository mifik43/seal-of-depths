package com.sealofdepths.updater;

import java.io.*;
import java.security.MessageDigest;
import java.util.Locale;
import javax.net.ssl.SSLException;

/** Bounded, resumable transfer. A partial is never exposed to the installer. */
final class UpdateTransfer {
    interface Source { Response open(long offset) throws Exception; }
    interface Response extends Closeable {
        int status(); long contentLength(); String contentRange(); InputStream body() throws Exception;
    }
    interface Observer { boolean cancelled(); void status(String message,int percent); }
    interface Delay { void pause(int milliseconds) throws Exception; }
    static class Rejected extends IOException { Rejected(String s){super(s);} }
    static class Retry extends IOException { Retry(String s){super(s);} }
    static class Cancelled extends IOException {}
    static String hex(byte[] data){
        StringBuilder b=new StringBuilder(data.length*2);
        for(byte v:data)b.append(String.format(Locale.ROOT,"%02x",v&255));
        return b.toString();
    }
    static boolean retryable(int status){return status==403||status==408||status==429||status==500||status==502||status==503||status==504;}
    static boolean temporary(Exception e){return e instanceof IOException && !(e instanceof Rejected) && !(e instanceof Cancelled) && !(e instanceof SSLException);}
    static void stop(Observer o)throws Cancelled{if(o.cancelled())throw new Cancelled();}
    static boolean hashMatches(File file,long expected,String sha,Observer o)throws Exception{
        if(!file.isFile()||file.length()!=expected)return false;
        MessageDigest hash=MessageDigest.getInstance("SHA-256");
        try(InputStream in=new FileInputStream(file)){
            byte[] buf=new byte[65536];int n;long received=0;
            while((n=in.read(buf))!=-1){stop(o);received+=n;if(received>expected)return false;hash.update(buf,0,n);}
            return received==expected&&sha.equals(hex(hash.digest()));
        }
    }
    static void truncate(File f)throws IOException{try(RandomAccessFile r=new RandomAccessFile(f,"rw")){r.setLength(0);}}
    /** Source must start each open at a fresh, allowlisted HTTPS release URL. */
    static void obtain(File partial,long expected,String sha,Source source,Observer observer,Delay delay)throws Exception{
        if(expected<=0||!sha.matches("[0-9a-f]{64}"))throw new Rejected("Некорректный размер или SHA-256.");
        if(partial.length()>expected)truncate(partial);
        Exception last=null;
        for(int attempt=0;attempt<3;attempt++){
            stop(observer);
            try{
                long offset=partial.length();
                if(offset==expected){
                    observer.status("Проверка SHA-256",100);
                    if(hashMatches(partial,expected,sha,observer))return;
                    truncate(partial);offset=0;
                }
                try(Response response=source.open(offset)){
                    int status=response.status();
                    if(retryable(status))throw new Retry("Сервер загрузки: HTTP "+status+".");
                    if(status==416&&offset>0){truncate(partial);throw new Retry("Сервер сбросил докачку (HTTP 416).");}
                    if(status==200){ // Range ignored: do not append duplicate bytes.
                        if(offset>0)truncate(partial);
                        offset=0;
                    }else if(status==206&&offset>0){
                        String exact="bytes "+offset+"-"+(expected-1)+"/"+expected;
                        if(!exact.equals(response.contentRange()))throw new Rejected("Некорректный Content-Range.");
                    }else throw new Rejected("Загрузка APK: HTTP "+status+".");
                    long remaining=expected-offset,header=response.contentLength();
                    if(header>=0&&header!=remaining)throw new Rejected("Размер ответа не совпадает с манифестом.");
                    long received=offset;int lastPercent=-1;
                    try(InputStream in=response.body();FileOutputStream out=new FileOutputStream(partial,offset>0)){
                        byte[] buf=new byte[65536];int n;
                        while((n=in.read(buf))!=-1){
                            stop(observer);received+=n;
                            if(received>expected)throw new Rejected("APK превышает ожидаемый размер.");
                            out.write(buf,0,n);
                            int percent=(int)(received*100/expected);
                            if(percent!=lastPercent){lastPercent=percent;observer.status("Загрузка APK",percent);}
                        }
                        out.getFD().sync();
                    }
                    if(received!=expected)throw new Retry("Загрузка прервалась до завершения.");
                }
                observer.status("Проверка SHA-256",100);
                if(hashMatches(partial,expected,sha,observer))return;
                // Resume bytes could be corrupted; permit one fresh bounded attempt.
                truncate(partial);
                throw new Retry("Контрольная сумма не совпала; повторная полная загрузка.");
            }catch(Exception e){
                last=e;
                if(e instanceof Cancelled)throw e;
                if(!temporary(e)){if(e instanceof Rejected)partial.delete();throw e;}
                if(attempt<2){
                    observer.status("Связь прервана. Повтор "+(attempt+2)+"/3", (int)(partial.length()*100/expected));
                    delay.pause(1000*(attempt+1));
                }
            }
        }
        throw last==null?new Retry("Не удалось скачать APK."):last;
    }
}
