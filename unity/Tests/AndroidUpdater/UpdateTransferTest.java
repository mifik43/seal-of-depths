package com.sealofdepths.updater;
import java.io.*;
import java.nio.file.*;
import java.security.*;
import java.util.*;
import javax.net.ssl.SSLException;

public final class UpdateTransferTest {
    static int checks;
    static final byte[] DATA = new byte[4096];
    static final String SHA;
    static {
        new Random(74).nextBytes(DATA);
        try { SHA=UpdateTransfer.hex(MessageDigest.getInstance("SHA-256").digest(DATA)); }
        catch(Exception e){throw new RuntimeException(e);}
    }
    static void check(boolean ok,String name){if(!ok)throw new AssertionError(name);checks++;}
    static UpdateTransfer.Observer observer(boolean cancelled){
        return new UpdateTransfer.Observer(){public boolean cancelled(){return cancelled;}public void status(String m,int p){}};
    }
    static UpdateTransfer.Response response(int status,byte[] content,long length,String range){
        return new UpdateTransfer.Response(){
            public int status(){return status;}public long contentLength(){return length;}public String contentRange(){return range;}
            public InputStream body(){return new ByteArrayInputStream(content);}public void close(){}
        };
    }
    static UpdateTransfer.Response full(){return response(200,DATA,DATA.length,null);}
    static UpdateTransfer.Response suffix(long offset){
        return response(206,Arrays.copyOfRange(DATA,(int)offset,DATA.length),DATA.length-offset,
                "bytes "+offset+"-"+(DATA.length-1)+"/"+DATA.length);
    }
    interface Action { void run()throws Exception; }
    static void rejected(Action a,Class<? extends Exception> type)throws Exception{
        try{a.run();throw new AssertionError("Expected "+type);}catch(Exception e){check(type.isInstance(e),"Unexpected rejection "+e);}
    }
    static void clean(File f)throws Exception{Files.deleteIfExists(f.toPath());}
    static void seed(File f,int n)throws Exception{Files.write(f.toPath(),Arrays.copyOf(DATA,n));}
    static void obtain(File f,UpdateTransfer.Source source)throws Exception{
        UpdateTransfer.obtain(f,DATA.length,SHA,source,observer(false),ms->{});
    }
    public static void main(String[] args)throws Exception{
        File dir=Files.createTempDirectory("realm-updater-fixture").toFile(), f=new File(dir,"candidate.partial.apk");
        File save=new File(dir,"player-save.json");Files.write(save.toPath(),new byte[]{7,8,9});
        try {
            int[] calls={0};obtain(f,o->{check(o==0,"first offset");calls[0]++;return full();});
            check(calls[0]==1&&UpdateTransfer.hashMatches(f,DATA.length,SHA,observer(false)),"single full transfer");
            obtain(f,o->{throw new AssertionError("Verified full partial should not redownload");});check(f.length()==DATA.length,"full partial reuse");
            clean(f);calls[0]=0;
            obtain(f,o->{calls[0]++;if(calls[0]==1){check(o==0,"broken first offset");return response(200,Arrays.copyOf(DATA,1000),DATA.length,null);}
                check(o==1000,"resume offset");return suffix(o);});check(calls[0]==2,"resume after short network body");
            clean(f);seed(f,123);calls[0]=0;
            obtain(f,o->{calls[0]++;check(o==123,"range request");return full();});check(calls[0]==1&&f.length()==DATA.length,"200 ignores Range without duplicate");
            clean(f);seed(f,444);calls[0]=0;
            obtain(f,o->{calls[0]++;if(calls[0]==1){check(o==444,"416 offset");return response(416,new byte[0],0,null);}check(o==0,"416 resets");return full();});
            check(calls[0]==2,"416 repair");
            clean(f);seed(f,20);calls[0]=0;
            obtain(f,o->{calls[0]++;check(o==20,"503 preserves resume");return calls[0]==1?response(503,new byte[0],0,null):suffix(o);});
            check(calls[0]==2,"503 retries");
            clean(f);seed(f,88);calls[0]=0;
            rejected(()->obtain(f,o->{calls[0]++;throw new IOException("timeout");}),IOException.class);
            check(calls[0]==3&&f.length()==88,"bounded timeout + retained partial");
            clean(f);seed(f,50);calls[0]=0;
            rejected(()->obtain(f,o->{calls[0]++;throw new SSLException("untrusted");}),SSLException.class);
            check(calls[0]==1,"SSL not retried");
            clean(f);seed(f,50);calls[0]=0;
            rejected(()->obtain(f,o->{calls[0]++;return response(206,DATA,DATA.length,"bytes 0-4095/4096");}),UpdateTransfer.Rejected.class);
            check(calls[0]==1&&!f.exists(),"invalid content range causes deletion");
            clean(f);calls[0]=0;
            rejected(()->obtain(f,o->{calls[0]++;return response(200,DATA,DATA.length+1,null);}),UpdateTransfer.Rejected.class);
            check(calls[0]==1,"invalid Content-Length rejected");
            clean(f);calls[0]=0;
            obtain(f,o->{calls[0]++;if(calls[0]==1){byte[] altered=DATA.clone();altered[0]^=1;return response(200,altered,altered.length,null);}
                check(o==0,"hash failure restarts");return full();});
            check(calls[0]==2,"corrupted transfer repaired");
            clean(f);seed(f,52);
            rejected(()->UpdateTransfer.obtain(f,DATA.length,SHA,o->{throw new AssertionError("cancelled before network");},observer(true),ms->{}),UpdateTransfer.Cancelled.class);
            check(f.length()==52,"cancel preserves partial");
            check(Arrays.equals(Files.readAllBytes(save.toPath()),new byte[]{7,8,9}),"save untouched");
            System.out.println("Android update transfer: "+checks+" checks passed");
        }finally{clean(f);clean(save);dir.delete();}
    }
}
