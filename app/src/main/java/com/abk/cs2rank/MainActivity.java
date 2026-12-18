package com.abk.cs2rank;

import android.app.Activity;
import android.app.DownloadManager;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.SharedPreferences;
import android.content.pm.PackageInfo;
import android.graphics.Color;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.provider.Settings;
import android.webkit.JavascriptInterface;
import android.webkit.ValueCallback;
import android.webkit.WebChromeClient;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;

import androidx.core.content.FileProvider;

import org.json.JSONObject;

import java.io.BufferedReader;
import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.InputStream;
import java.net.HttpURLConnection;
import java.net.URL;

public class MainActivity extends Activity {
    static final String DATA_URL = "https://script.google.com/macros/s/AKfycbzbfnk4uWoTv4B4yFMIP9oFc_BkkWrNFE2QLuBUxR3nJSFiNhLO6sdOMk9uEChhZrJh/exec?k=cs2-oku-Rm4tZ9pQ";
    static final String VERSION_URL = "https://github.com/arcabdullahkiris-sketch/cs2-rank/releases/latest/download/version.json";

    WebView wv;
    ValueCallback<Uri[]> fileCb;
    SharedPreferences prefs;
    long downloadId = -1;

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        prefs = getSharedPreferences("cs2", MODE_PRIVATE);
        getWindow().setStatusBarColor(Color.parseColor("#0B1426"));
        getWindow().setNavigationBarColor(Color.parseColor("#0B1426"));
        wv = new WebView(this);
        wv.setBackgroundColor(Color.parseColor("#0B1426"));
        setContentView(wv);
        WebSettings s = wv.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        wv.setWebViewClient(new WebViewClient());
        wv.setWebChromeClient(new WebChromeClient() {
            @Override
            public boolean onShowFileChooser(WebView w, ValueCallback<Uri[]> cb, FileChooserParams p) {
                if (fileCb != null) fileCb.onReceiveValue(null);
                fileCb = cb;
                try {
                    Intent i = new Intent(Intent.ACTION_GET_CONTENT);
                    i.addCategory(Intent.CATEGORY_OPENABLE);
                    i.setType("*/*");
                    i.putExtra(Intent.EXTRA_MIME_TYPES, new String[]{"image/*", "video/*"});
                    i.putExtra(Intent.EXTRA_ALLOW_MULTIPLE, true);
                    startActivityForResult(Intent.createChooser(i, "Fotoğraf / video seç"), 77);
                } catch (Exception e) {
                    fileCb = null;
                    return false;
                }
                return true;
            }
        });
        wv.addJavascriptInterface(new Bridge(), "Android");
        wv.loadUrl("file:///android_asset/index.html");
    }

    @Override
    protected void onActivityResult(int req, int res, Intent data) {
        super.onActivityResult(req, res, data);
        if (req != 77 || fileCb == null) return;
        Uri[] r = null;
        if (res == RESULT_OK && data != null) {
            if (data.getClipData() != null) {
                int n = data.getClipData().getItemCount();
                r = new Uri[n];
                for (int i = 0; i < n; i++) r[i] = data.getClipData().getItemAt(i).getUri();
            } else if (data.getData() != null) {
                r = new Uri[]{data.getData()};
            }
        }
        fileCb.onReceiveValue(r);
        fileCb = null;
    }

    @Override
    protected void onResume() {
        super.onResume();
        if (wv != null) js("if(window.autoRefresh)autoRefresh()");
    }

    @Override
    public void onBackPressed() {
        wv.evaluateJavascript("(window.onBack&&window.onBack())?'1':'0'", v -> {
            if (!"\"1\"".equals(v)) finish();
        });
    }

    String http(String u) throws Exception {
        HttpURLConnection c = (HttpURLConnection) new URL(u).openConnection();
        c.setConnectTimeout(15000);
        c.setReadTimeout(30000);
        c.setInstanceFollowRedirects(true);
        InputStream in = c.getInputStream();
        ByteArrayOutputStream o = new ByteArrayOutputStream();
        byte[] buf = new byte[8192];
        int n;
        while ((n = in.read(buf)) > 0) o.write(buf, 0, n);
        in.close();
        return o.toString("UTF-8");
    }

    void js(String call) {
        runOnUiThread(() -> wv.evaluateJavascript(call, null));
    }

    int myCode() {
        try {
            PackageInfo p = getPackageManager().getPackageInfo(getPackageName(), 0);
            return p.versionCode;
        } catch (Exception e) {
            return 0;
        }
    }

    class Bridge {
        @JavascriptInterface
        public String version() {
            return String.valueOf(myCode());
        }

        @JavascriptInterface
        public String cached() {
            return prefs.getString("data", "");
        }

        @JavascriptInterface
        public void fetchData() {
            new Thread(() -> {
                try {
                    String s = http(DATA_URL);
                    new JSONObject(s);
                    prefs.edit().putString("data", s).apply();
                    js("onData(" + JSONObject.quote(s) + ")");
                } catch (Exception e) {
                    js("onDataError(" + JSONObject.quote(String.valueOf(e.getMessage())) + ")");
                }
            }).start();
        }

        @JavascriptInterface
        public void checkUpdate() {
            new Thread(() -> {
                try {
                    JSONObject j = new JSONObject(http(VERSION_URL));
                    int latest = j.getInt("versionCode");
                    String url = j.getString("url");
                    boolean yeni = latest > myCode();
                    js("onUpdate(" + (yeni ? "true" : "false") + "," + latest + "," + JSONObject.quote(url) + ")");
                } catch (Exception e) {
                    js("onUpdateError(" + JSONObject.quote(String.valueOf(e.getMessage())) + ")");
                }
            }).start();
        }

        @JavascriptInterface
        public void share(String text) {
            runOnUiThread(() -> {
                Intent i = new Intent(Intent.ACTION_SEND);
                i.setType("text/plain");
                i.putExtra(Intent.EXTRA_TEXT, text);
                startActivity(Intent.createChooser(i, "Paylaş"));
            });
        }

        @JavascriptInterface
        public void install(String url) {
            runOnUiThread(() -> startInstall(url));
        }
    }

    void startInstall(String url) {
        if (Build.VERSION.SDK_INT >= 26 && !getPackageManager().canRequestPackageInstalls()) {
            js("onInstallState('izin')");
            Intent i = new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + getPackageName()));
            startActivity(i);
            return;
        }
        File f = new File(getExternalFilesDir(null), "cs2rank.apk");
        if (f.exists()) f.delete();
        DownloadManager dm = (DownloadManager) getSystemService(Context.DOWNLOAD_SERVICE);
        DownloadManager.Request r = new DownloadManager.Request(Uri.parse(url));
        r.setDestinationInExternalFilesDir(this, null, "cs2rank.apk");
        r.setTitle("CS2 Rank güncellemesi");
        r.setNotificationVisibility(DownloadManager.Request.VISIBILITY_VISIBLE);
        downloadId = dm.enqueue(r);
        js("onInstallState('indiriliyor')");
        BroadcastReceiver rc = new BroadcastReceiver() {
            @Override
            public void onReceive(Context c, Intent in) {
                long id = in.getLongExtra(DownloadManager.EXTRA_DOWNLOAD_ID, -1);
                if (id != downloadId) return;
                try {
                    unregisterReceiver(this);
                } catch (Exception ignored) {
                }
                File apk = new File(getExternalFilesDir(null), "cs2rank.apk");
                if (!apk.exists()) {
                    js("onInstallState('hata')");
                    return;
                }
                Uri u = FileProvider.getUriForFile(MainActivity.this, "com.abk.cs2rank.fp", apk);
                Intent iv = new Intent(Intent.ACTION_VIEW);
                iv.setDataAndType(u, "application/vnd.android.package-archive");
                iv.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_ACTIVITY_NEW_TASK);
                startActivity(iv);
                js("onInstallState('kuruluyor')");
            }
        };
        IntentFilter fl = new IntentFilter(DownloadManager.ACTION_DOWNLOAD_COMPLETE);
        if (Build.VERSION.SDK_INT >= 33) registerReceiver(rc, fl, Context.RECEIVER_EXPORTED);
        else registerReceiver(rc, fl);
    }
}
