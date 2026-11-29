package tr.org.kizilay.cukurovagonullu;

import android.Manifest;
import android.app.Activity;
import android.content.ActivityNotFoundException;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.provider.MediaStore;
import android.webkit.GeolocationPermissions;
import android.webkit.ValueCallback;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Toast;

import androidx.core.content.FileProvider;

import com.google.zxing.integration.android.IntentIntegrator;
import com.google.zxing.integration.android.IntentResult;

import org.json.JSONObject;

import java.io.File;
import java.io.IOException;
import java.io.InputStream;
import java.util.HashMap;
import java.util.Map;

/**
 * Uygulamanın tek ekranı. Arayüz telefondaki assets/web klasöründen gelir; ama tarayıcıya
 * https://api.kizilaycukurovagonullu.com.tr/apk/ adresindeymiş gibi sunulur. Böylece
 * sunucuya yapılan istekler "aynı site" sayılır ve konum gibi güvenli özellikler çalışır.
 */
public class AnaAktivite extends Activity {

    static final String SUNUCU = "api.kizilaycukurovagonullu.com.tr";
    static final String UYGULAMA_ADRESI = "https://" + SUNUCU + "/apk/";

    private static final int KAMERA_FOTO = 11;
    private static final int KAMERA_VIDEO = 12;
    private static final int DOSYA_SEC = 13;
    private static final int IZIN_KONUM = 21;
    private static final int IZIN_BILDIRIM = 22;
    private static final int IZIN_KAMERA = 23;

    private WebView web;
    private ValueCallback<Uri[]> dosyaGeriDonus;
    private Uri cekilenFoto;
    private File cekilenFotoDosyasi;
    private String bekleyenKonumKaynagi;
    private GeolocationPermissions.Callback bekleyenKonumCevabi;
    private WebChromeClient.FileChooserParams bekleyenCekim;

    private static final Map<String, String> TURLER = new HashMap<>();
    static {
        TURLER.put("html", "text/html");
        TURLER.put("js", "application/javascript");
        TURLER.put("css", "text/css");
        TURLER.put("png", "image/png");
        TURLER.put("jpg", "image/jpeg");
        TURLER.put("jpeg", "image/jpeg");
        TURLER.put("svg", "image/svg+xml");
        TURLER.put("json", "application/json");
        TURLER.put("woff2", "font/woff2");
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        web = new WebView(this);
        setContentView(web);

        WebSettings ayar = web.getSettings();
        ayar.setJavaScriptEnabled(true);
        ayar.setDomStorageEnabled(true);
        ayar.setDatabaseEnabled(true);
        ayar.setGeolocationEnabled(true);
        ayar.setAllowFileAccess(false);
        ayar.setAllowContentAccess(true);
        ayar.setMediaPlaybackRequiresUserGesture(false);
        ayar.setTextZoom(100);
        ayar.setUserAgentString(ayar.getUserAgentString() + " CukurovaGonulluApk/" + surum());

        web.addJavascriptInterface(new Kopru(this), "Telefon");
        web.setWebViewClient(new YerelIstemci());
        web.setWebChromeClient(new KromIstemci());

        if (Build.VERSION.SDK_INT >= 33
                && checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED) {
            requestPermissions(new String[]{Manifest.permission.POST_NOTIFICATIONS}, IZIN_BILDIRIM);
        }

        BildirimIsi.kur(this);
        web.loadUrl(UYGULAMA_ADRESI + "index.html" + bildirimHedefi(getIntent()));
    }

    @Override
    protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        String hedef = bildirimHedefi(intent);
        if (!hedef.isEmpty()) web.evaluateJavascript("location.hash='" + hedef.substring(1) + "'", null);
    }

    /** Bildirime dokunulduysa ilgili ekranın adresi (#/gorev/... gibi). */
    private String bildirimHedefi(Intent intent) {
        if (intent == null) return "";
        String h = intent.getStringExtra("hedef");
        return (h != null && h.matches("#/[a-z]+(/[0-9a-fA-F-]+)?")) ? h : "";
    }

    String surum() {
        try {
            return getPackageManager().getPackageInfo(getPackageName(), 0).versionName;
        } catch (PackageManager.NameNotFoundException e) {
            return "?";
        }
    }

    @Override
    public void onBackPressed() {
        if (web.canGoBack()) web.goBack();
        else super.onBackPressed();
    }

    // ---------------- Yerel dosyaları sunma ----------------
    private class YerelIstemci extends WebViewClient {
        @Override
        public WebResourceResponse shouldInterceptRequest(WebView view, WebResourceRequest req) {
            Uri u = req.getUrl();
            String yol = u.getPath();
            if (!SUNUCU.equals(u.getHost()) || yol == null || !yol.startsWith("/apk/")) return null;
            String ad = yol.substring(5);
            if (ad.isEmpty()) ad = "index.html";
            if (ad.contains("..")) return null;
            String uzanti = ad.contains(".") ? ad.substring(ad.lastIndexOf('.') + 1).toLowerCase() : "";
            String tur = TURLER.containsKey(uzanti) ? TURLER.get(uzanti) : "application/octet-stream";
            try {
                InputStream akis = getAssets().open("web/" + ad);
                WebResourceResponse c = new WebResourceResponse(tur, tur.startsWith("text") || uzanti.equals("js") ? "utf-8" : null, akis);
                Map<String, String> basliklar = new HashMap<>();
                basliklar.put("Cache-Control", "no-store");
                c.setResponseHeaders(basliklar);
                return c;
            } catch (IOException e) {
                return new WebResourceResponse("text/plain", "utf-8", 404, "Yok", null, null);
            }
        }

        @Override
        public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest req) {
            Uri u = req.getUrl();
            if ("https".equals(u.getScheme()) && SUNUCU.equals(u.getHost())) return false;
            // tel:, geo:, harita bağlantıları vb. telefonun kendi uygulamasında açılır
            try {
                Intent i = "tel".equals(u.getScheme()) ? new Intent(Intent.ACTION_DIAL, u) : new Intent(Intent.ACTION_VIEW, u);
                startActivity(i);
            } catch (ActivityNotFoundException e) {
                Toast.makeText(AnaAktivite.this, "Bu bağlantıyı açacak uygulama bulunamadı.", Toast.LENGTH_SHORT).show();
            }
            return true;
        }
    }

    // ---------------- Kamera, video ve konum ----------------
    private class KromIstemci extends WebChromeClient {
        @Override
        public void onGeolocationPermissionsShowPrompt(String origin, GeolocationPermissions.Callback callback) {
            if (konumIzniVar()) {
                callback.invoke(origin, true, false);
            } else {
                bekleyenKonumKaynagi = origin;
                bekleyenKonumCevabi = callback;
                requestPermissions(new String[]{Manifest.permission.ACCESS_FINE_LOCATION,
                        Manifest.permission.ACCESS_COARSE_LOCATION}, IZIN_KONUM);
            }
        }

        @Override
        public boolean onShowFileChooser(WebView view, ValueCallback<Uri[]> geriDonus, FileChooserParams p) {
            if (dosyaGeriDonus != null) dosyaGeriDonus.onReceiveValue(null);
            dosyaGeriDonus = geriDonus;
            if (p.isCaptureEnabled() && checkSelfPermission(Manifest.permission.CAMERA) != PackageManager.PERMISSION_GRANTED) {
                bekleyenCekim = p;
                requestPermissions(new String[]{Manifest.permission.CAMERA}, IZIN_KAMERA);
                return true;
            }
            return kameraAc(p);
        }
    }

    private boolean kameraAc(WebChromeClient.FileChooserParams p) {
        String turler = String.join(",", p.getAcceptTypes());
        boolean video = turler.contains("video");
        try {
            if (p.isCaptureEnabled() && video) {
                Intent i = new Intent(MediaStore.ACTION_VIDEO_CAPTURE);
                i.putExtra(MediaStore.EXTRA_DURATION_LIMIT, 30);
                i.putExtra(MediaStore.EXTRA_SIZE_LIMIT, 55L * 1024 * 1024);
                i.putExtra(MediaStore.EXTRA_VIDEO_QUALITY, 1);
                startActivityForResult(i, KAMERA_VIDEO);
            } else if (p.isCaptureEnabled()) {
                File klasor = new File(getCacheDir(), "cekim");
                if (!klasor.exists() && !klasor.mkdirs()) throw new IOException("klasör");
                cekilenFotoDosyasi = new File(klasor, "foto_" + System.currentTimeMillis() + ".jpg");
                cekilenFoto = FileProvider.getUriForFile(this, getPackageName() + ".dosyalar", cekilenFotoDosyasi);
                Intent i = new Intent(MediaStore.ACTION_IMAGE_CAPTURE);
                i.putExtra(MediaStore.EXTRA_OUTPUT, cekilenFoto);
                i.addFlags(Intent.FLAG_GRANT_WRITE_URI_PERMISSION | Intent.FLAG_GRANT_READ_URI_PERMISSION);
                startActivityForResult(i, KAMERA_FOTO);
            } else {
                startActivityForResult(p.createIntent(), DOSYA_SEC);
            }
            return true;
        } catch (Exception e) {
            if (dosyaGeriDonus != null) dosyaGeriDonus.onReceiveValue(null);
            dosyaGeriDonus = null;
            Toast.makeText(this, "Kamera açılamadı.", Toast.LENGTH_LONG).show();
            return true;
        }
    }

    /** Depo: barkod okuyucuyu açar; sonuç window.barkodGeldi(kod) ile arayüze döner. */
    void barkodBaslat() {
        IntentIntegrator ii = new IntentIntegrator(this);
        ii.setPrompt("Barkodu kırmızı çizginin üzerine getirin");
        ii.setBeepEnabled(true);
        ii.setOrientationLocked(false);
        ii.initiateScan();
    }

    @Override
    protected void onActivityResult(int istek, int sonuc, Intent veri) {
        super.onActivityResult(istek, sonuc, veri);
        if (istek == IntentIntegrator.REQUEST_CODE) {
            IntentResult r = IntentIntegrator.parseActivityResult(istek, sonuc, veri);
            String kod = r != null ? r.getContents() : null;
            web.evaluateJavascript("window.barkodGeldi && window.barkodGeldi(" + (kod == null ? "null" : JSONObject.quote(kod)) + ")", null);
            return;
        }
        if (dosyaGeriDonus == null) return;
        Uri[] secilen = null;
        if (sonuc == RESULT_OK) {
            if (istek == KAMERA_FOTO) {
                if (cekilenFotoDosyasi != null && cekilenFotoDosyasi.length() > 0) secilen = new Uri[]{cekilenFoto};
            } else if (istek == KAMERA_VIDEO) {
                if (veri != null && veri.getData() != null) secilen = new Uri[]{veri.getData()};
            } else if (istek == DOSYA_SEC) {
                secilen = WebChromeClient.FileChooserParams.parseResult(sonuc, veri);
            }
        }
        dosyaGeriDonus.onReceiveValue(secilen);
        dosyaGeriDonus = null;
    }

    private boolean konumIzniVar() {
        return checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION) == PackageManager.PERMISSION_GRANTED
                || checkSelfPermission(Manifest.permission.ACCESS_COARSE_LOCATION) == PackageManager.PERMISSION_GRANTED;
    }

    @Override
    public void onRequestPermissionsResult(int istek, String[] izinler, int[] sonuclar) {
        super.onRequestPermissionsResult(istek, izinler, sonuclar);
        if (istek == IZIN_KAMERA && bekleyenCekim != null) {
            WebChromeClient.FileChooserParams p = bekleyenCekim;
            bekleyenCekim = null;
            if (checkSelfPermission(Manifest.permission.CAMERA) == PackageManager.PERMISSION_GRANTED) {
                kameraAc(p);
            } else {
                if (dosyaGeriDonus != null) dosyaGeriDonus.onReceiveValue(null);
                dosyaGeriDonus = null;
                Toast.makeText(this, "Fotoğraf çekmek için kamera izni gerekli.", Toast.LENGTH_LONG).show();
            }
            return;
        }
        if (istek == IZIN_KONUM && bekleyenKonumCevabi != null) {
            bekleyenKonumCevabi.invoke(bekleyenKonumKaynagi, konumIzniVar(), false);
            bekleyenKonumCevabi = null;
        }
    }

    @Override
    protected void onResume() {
        super.onResume();
        if (web != null) web.evaluateJavascript("window.onOneGeldi && window.onOneGeldi()", null);
    }
}
