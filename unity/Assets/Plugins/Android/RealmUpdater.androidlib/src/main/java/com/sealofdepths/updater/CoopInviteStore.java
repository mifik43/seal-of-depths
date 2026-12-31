package com.sealofdepths.updater;

import android.app.Activity;
import android.content.Context;
import android.content.SharedPreferences;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import java.security.KeyStore;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;

/** Only called after an explicit remember action AND successful server login. */
public final class CoopInviteStore {
    private static final String ALIAS="seal_coop_invite_v1", PREFS="seal_coop_invite_store_v1", FIELD="encrypted_invite";
    private static SharedPreferences prefs(Activity activity) {
        return activity.getApplicationContext().getSharedPreferences(PREFS,Context.MODE_PRIVATE);
    }
    private static KeyStore store() throws Exception {
        KeyStore ks=KeyStore.getInstance("AndroidKeyStore");ks.load(null);return ks;
    }
    public static synchronized boolean has(Activity activity) {
        try{return prefs(activity).contains(FIELD);}catch(Exception e){return false;}
    }
    public static synchronized String read(Activity activity) {
        try {
            String ciphertext=prefs(activity).getString(FIELD,null);
            if(ciphertext==null)return "";
            SecretKey key=(SecretKey)store().getKey(ALIAS,null);
            if(key==null)return ""; // A restored ciphertext without the device key cannot be decrypted.
            return CoopInviteCodec.open(key,ciphertext);
        }catch(Exception e){return "";}
    }
    public static synchronized boolean save(Activity activity,String invite) {
        if(!CoopInviteCodec.valid(invite))return false;
        try {
            KeyStore ks=store();SecretKey key=(SecretKey)ks.getKey(ALIAS,null);
            if(key==null){
                KeyGenerator generator=KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES,"AndroidKeyStore");
                generator.init(new KeyGenParameterSpec.Builder(ALIAS,KeyProperties.PURPOSE_ENCRYPT|KeyProperties.PURPOSE_DECRYPT)
                    .setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
                    .setKeySize(256).setRandomizedEncryptionRequired(true).build());
                key=generator.generateKey();
            }
            String ciphertext=CoopInviteCodec.seal(key,invite);
            return prefs(activity).edit().putString(FIELD,ciphertext).commit();
        }catch(Exception e){return false;}
    }
    public static synchronized boolean clear(Activity activity) {
        try {
            if(!prefs(activity).edit().remove(FIELD).commit())return false;
            try{store().deleteEntry(ALIAS);}catch(Exception ignored){}
            return true;
        }catch(Exception e){return false;}
    }
}
