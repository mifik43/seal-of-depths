package com.sealofdepths.updater;

import java.nio.charset.StandardCharsets;
import java.security.GeneralSecurityException;
import java.util.Arrays;
import java.util.Base64;
import javax.crypto.Cipher;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

/** Authenticates the local encrypted invite; never stores the plaintext. */
final class CoopInviteCodec {
    private static final byte[] AAD = "seal-coop-invite-v1".getBytes(StandardCharsets.US_ASCII);
    private static final int IV_BYTES = 12, CIPHER_BYTES = 80, TOTAL_BYTES = 1 + IV_BYTES + CIPHER_BYTES;
    static boolean valid(String key) {
        if (key == null || key.length() != 64) return false;
        for (int i=0;i<key.length();i++) {
            char c=key.charAt(i);
            if (!(c>='0' && c<='9') && !(c>='a' && c<='f')) return false;
        }
        return true;
    }
    static String seal(SecretKey secret, String invite) throws GeneralSecurityException {
        if (!valid(invite)) throw new GeneralSecurityException("invalid invitation");
        Cipher cipher=Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.ENCRYPT_MODE,secret); // AndroidKeyStore must generate the random IV.
        cipher.updateAAD(AAD);
        byte[] plain=invite.getBytes(StandardCharsets.US_ASCII);
        try {
            byte[] iv=cipher.getIV(), encrypted=cipher.doFinal(plain);
            if(iv==null || iv.length!=IV_BYTES || encrypted.length!=CIPHER_BYTES) throw new GeneralSecurityException("invalid encrypted invitation");
            byte[] result=new byte[TOTAL_BYTES]; result[0]=1;
            System.arraycopy(iv,0,result,1,IV_BYTES);
            System.arraycopy(encrypted,0,result,1+IV_BYTES,CIPHER_BYTES);
            return Base64.getEncoder().encodeToString(result);
        } finally { Arrays.fill(plain,(byte)0); }
    }
    static String open(SecretKey secret, String stored) throws GeneralSecurityException {
        if (stored==null || stored.length()>160) throw new GeneralSecurityException("invalid encrypted invitation");
        byte[] entry=Base64.getDecoder().decode(stored);
        if(entry.length!=TOTAL_BYTES || entry[0]!=1) throw new GeneralSecurityException("invalid encrypted invitation");
        Cipher cipher=Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.DECRYPT_MODE,secret,new GCMParameterSpec(128,entry,1,IV_BYTES));
        cipher.updateAAD(AAD);
        byte[] plain=cipher.doFinal(entry,1+IV_BYTES,CIPHER_BYTES);
        try {
            String result=new String(plain,StandardCharsets.US_ASCII);
            if (!valid(result)) throw new GeneralSecurityException("invalid decrypted invitation");
            return result;
        } finally { Arrays.fill(plain,(byte)0); }
    }
}
