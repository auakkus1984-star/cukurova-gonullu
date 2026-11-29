package tr.org.kizilay.cukurovagonullu;

import android.content.Context;
import android.content.SharedPreferences;
import android.webkit.JavascriptInterface;

/** Web arayüzünün telefona ulaştığı köprü: window.Telefon.xxx() */
public class Kopru {
    private final AnaAktivite aktivite;

    Kopru(AnaAktivite a) { aktivite = a; }

    static SharedPreferences ayarlar(Context c) {
        return c.getSharedPreferences("oturum", Context.MODE_PRIVATE);
    }

    /** Giriş yapılınca: arka planda bildirim kontrolü için anahtar saklanır. */
    @JavascriptInterface
    public void oturumKaydet(String token) {
        ayarlar(aktivite).edit().putString("token", token).apply();
        BildirimIsi.kur(aktivite);
    }

    @JavascriptInterface
    public void oturumKapat() {
        ayarlar(aktivite).edit().remove("token").remove("gosterilen").remove("ilk_bitti").apply();
        BildirimIsi.durdur(aktivite);
    }

    /** Uygulama açıkken gelen yeni bildirimler sistem bildirimi olarak tekrar çıkmasın. */
    @JavascriptInterface
    public void goruldu(String bildirimId) {
        BildirimIsi.gorulduIsaretle(aktivite, bildirimId);
    }

    @JavascriptInterface
    public void barkodOku() {
        aktivite.runOnUiThread(aktivite::barkodBaslat);
    }

    @JavascriptInterface
    public String surum() { return aktivite.surum(); }

    @JavascriptInterface
    public void titret() {
        android.os.Vibrator v = (android.os.Vibrator) aktivite.getSystemService(Context.VIBRATOR_SERVICE);
        if (v != null && v.hasVibrator()) v.vibrate(60);
    }
}
