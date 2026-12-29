package com.sealofdepths.updater;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;
import java.io.File;
import java.io.FileNotFoundException;

/** Only the verified, private, fixed-name candidate can be granted to the system installer. */
public final class UpdateProvider extends ContentProvider {
    static final String DIRECTORY = "realm-update-v1";
    @Override public boolean onCreate() { return true; }
    private File candidate(Uri uri) {
        if (getContext() == null || !"content".equals(uri.getScheme())
            || !(getContext().getPackageName() + ".realm-update").equals(uri.getAuthority())
            || uri.getEncodedPath()==null || !uri.getEncodedPath().matches("/candidate-[0-9a-f]{64}\\.apk") || uri.getQuery() != null || uri.getFragment() != null) {
            throw new SecurityException("Invalid update URI");
        }
        return new File(new File(getContext().getCacheDir(), DIRECTORY), uri.getEncodedPath().substring(1));
    }
    @Override public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        if (!"r".equals(mode)) throw new SecurityException("Read only");
        return ParcelFileDescriptor.open(candidate(uri), ParcelFileDescriptor.MODE_READ_ONLY);
    }
    @Override public String getType(Uri uri) { candidate(uri); return "application/vnd.android.package-archive"; }
    @Override public Cursor query(Uri uri, String[] projection, String sel, String[] args, String order) {
        File file = candidate(uri);
        String[] cols = projection != null ? projection : new String[]{OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE};
        MatrixCursor cursor = new MatrixCursor(cols, 1);
        Object[] values = new Object[cols.length];
        for (int i=0;i<cols.length;i++) {
            if (OpenableColumns.DISPLAY_NAME.equals(cols[i])) values[i] = "SealOfDepths.apk";
            else if (OpenableColumns.SIZE.equals(cols[i])) values[i] = file.length();
        }
        cursor.addRow(values); return cursor;
    }
    @Override public Uri insert(Uri uri, ContentValues vals) { throw new SecurityException("Read only"); }
    @Override public int update(Uri uri, ContentValues vals, String sel, String[] args) { throw new SecurityException("Read only"); }
    @Override public int delete(Uri uri, String sel, String[] args) { throw new SecurityException("Read only"); }
}
