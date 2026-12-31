package com.sealofdepths.updater;
import java.util.Base64;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
class CodecSmoke {
 static int count;
 static void assertTrue(boolean value){count++;if(!value)throw new AssertionError("codec check "+count);}
 interface Attempt {void run() throws Exception;}
 static void reject(Attempt attempt){boolean denied=false;try{attempt.run();}catch(Exception e){denied=true;}assertTrue(denied);}
 public static void main(String[] args) throws Exception {
  KeyGenerator gen=KeyGenerator.getInstance("AES");gen.init(256);SecretKey key=gen.generateKey(),wrong=gen.generateKey();
  String invite="0".repeat(32)+"a".repeat(32);
  String a=CoopInviteCodec.seal(key,invite),b=CoopInviteCodec.seal(key,invite);
  assertTrue(!a.equals(b));assertTrue(!a.contains(invite));assertTrue(CoopInviteCodec.open(key,a).equals(invite));assertTrue(CoopInviteCodec.open(key,b).equals(invite));
  reject(()->CoopInviteCodec.open(wrong,a));reject(()->CoopInviteCodec.open(key,"abc"));reject(()->CoopInviteCodec.open(key,null));reject(()->CoopInviteCodec.open(key,"a".repeat(161)));
  reject(()->CoopInviteCodec.seal(key,"bad"));reject(()->CoopInviteCodec.seal(key,null));
  byte[] enc=Base64.getDecoder().decode(a);
  for(int i=0;i<enc.length;i++){byte[] copy=enc.clone();copy[i]^=1;String tampered=Base64.getEncoder().encodeToString(copy);reject(()->CoopInviteCodec.open(key,tampered));}
  assertTrue(CoopInviteCodec.valid(invite));assertTrue(!CoopInviteCodec.valid("A".repeat(64)));assertTrue(!CoopInviteCodec.valid("x".repeat(64)));
  System.out.println("Invite encryption/GCM tamper checks: "+count+" passed (JDK provider, AndroidKeyStore device test pending)");
 }
}
