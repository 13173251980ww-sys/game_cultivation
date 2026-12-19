package com.cultivation.local;

import android.app.Activity;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.AtomicFile;

import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import java.util.Arrays;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

/** Keystore holds the non-exportable key. Only the IV and authenticated ciphertext go on disk. */
public final class SettingsVault {
    private static final String STORE = "AndroidKeyStore";
    private static final String ALIAS = "cultivation.ui.settings.v1";
    private static final int IV_BYTES = 12;

    private static AtomicFile file(Activity activity) {
        return new AtomicFile(new File(activity.getNoBackupFilesDir(), "ai-settings.dat"));
    }

    private static SecretKey key(boolean create) throws Exception {
        KeyStore store = KeyStore.getInstance(STORE);
        store.load(null);
        SecretKey key = (SecretKey) store.getKey(ALIAS, null);
        if (key != null) return key;
        if (!create) throw new IOException("Missing settings key");
        KeyGenerator generator = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, STORE);
        generator.init(new KeyGenParameterSpec.Builder(ALIAS,
                KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT)
                .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
                .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
                .setKeySize(256).build());
        return generator.generateKey();
    }

    public static synchronized String load(Activity activity) throws Exception {
        AtomicFile settings = file(activity);
        byte[] encrypted;
        try {
            encrypted = settings.readFully();
        } catch (java.io.FileNotFoundException e) {
            if (!settings.getBaseFile().exists()) return "";
            throw e;
        }
        if (encrypted.length < IV_BYTES + 16) throw new IOException("Invalid settings file");
        Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.DECRYPT_MODE, key(false), new GCMParameterSpec(128, encrypted, 0, IV_BYTES));
        byte[] clear = cipher.doFinal(encrypted, IV_BYTES, encrypted.length - IV_BYTES);
        try {
            return new String(clear, StandardCharsets.UTF_8);
        } finally {
            Arrays.fill(clear, (byte) 0);
        }
    }

    public static synchronized void save(Activity activity, String json) throws Exception {
        AtomicFile settings = file(activity);
        if (json.isEmpty()) {
            settings.delete();
            if (settings.getBaseFile().exists()) throw new IOException("Settings not removed");
            return;
        }
        Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.ENCRYPT_MODE, key(true));
        byte[] iv = cipher.getIV();
        if (iv.length != IV_BYTES) throw new IOException("Unexpected IV size");
        byte[] clear = json.getBytes(StandardCharsets.UTF_8);
        byte[] encrypted;
        try {
            encrypted = cipher.doFinal(clear);
        } finally {
            Arrays.fill(clear, (byte) 0);
        }
        FileOutputStream stream = settings.startWrite();
        try {
            stream.write(iv);
            stream.write(encrypted);
            settings.finishWrite(stream);
        } catch (IOException e) {
            settings.failWrite(stream);
            throw e;
        }
    }
}
