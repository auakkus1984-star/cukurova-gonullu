package tr.org.kizilay.cukurovagonullu;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.app.job.JobInfo;
import android.app.job.JobParameters;
import android.app.job.JobScheduler;
import android.app.job.JobService;
import android.content.ComponentName;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.os.Build;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.HashSet;
import java.util.Set;

/**
 * Uygulama kapalıyken de yaklaşık 15 dakikada bir sunucuya bakar; yeni görev, kan bağışı
 * veya afet çağrısı varsa telefona bildirim düşürür.
 */
public class BildirimIsi extends JobService {
    private static final int IS_NO = 4201;
    static final String KANAL_ACIL = "acil_cagri";
    static final String KANAL_GOREV = "gorev";

    static void kur(Context c) {
        kanallariOlustur(c);
        if (Kopru.ayarlar(c).getString("token", null) == null) return;
        JobScheduler js = (JobScheduler) c.getSystemService(Context.JOB_SCHEDULER_SERVICE);
        if (js == null) return;
        for (JobInfo j : js.getAllPendingJobs()) if (j.getId() == IS_NO) return;
        JobInfo is = new JobInfo.Builder(IS_NO, new ComponentName(c, BildirimIsi.class))
                .setRequiredNetworkType(JobInfo.NETWORK_TYPE_ANY)
                .setPeriodic(15 * 60 * 1000L)
                .setPersisted(true)
                .build();
        js.schedule(is);
    }

    static void durdur(Context c) {
        JobScheduler js = (JobScheduler) c.getSystemService(Context.JOB_SCHEDULER_SERVICE);
        if (js != null) js.cancel(IS_NO);
    }

    static void gorulduIsaretle(Context c, String id) {
        SharedPreferences a = Kopru.ayarlar(c);
        Set<String> g = new HashSet<>(a.getStringSet("gosterilen", new HashSet<>()));
        g.add(id);
        if (g.size() > 300) g.clear();
        a.edit().putStringSet("gosterilen", g).apply();
    }

    static void kanallariOlustur(Context c) {
        if (Build.VERSION.SDK_INT < 26) return;
        NotificationManager nm = c.getSystemService(NotificationManager.class);
        NotificationChannel acil = new NotificationChannel(KANAL_ACIL, "Kan bağışı ve afet çağrıları", NotificationManager.IMPORTANCE_HIGH);
        acil.setDescription("Şubeden gelen acil çağrılar");
        acil.enableVibration(true);
        acil.setLightColor(Color.RED);
        nm.createNotificationChannel(acil);
        nm.createNotificationChannel(new NotificationChannel(KANAL_GOREV, "Teslimat görevleri", NotificationManager.IMPORTANCE_DEFAULT));
    }

    @Override
    public boolean onStartJob(JobParameters params) {
        new Thread(() -> {
            try { kontrolEt(); } catch (Exception ignored) { }
            jobFinished(params, false);
        }).start();
        return true;
    }

    @Override
    public boolean onStopJob(JobParameters params) { return true; }

    private void kontrolEt() throws Exception {
        SharedPreferences a = Kopru.ayarlar(this);
        String token = a.getString("token", null);
        if (token == null) return;

        HttpURLConnection b = (HttpURLConnection) new URL("https://" + AnaAktivite.SUNUCU + "/api/bildirimler/benim").openConnection();
        b.setConnectTimeout(15000);
        b.setReadTimeout(20000);
        b.setRequestProperty("Authorization", "Bearer " + token);
        b.setRequestProperty("Accept", "application/json");
        int kod = b.getResponseCode();
        if (kod == 401) { a.edit().remove("token").apply(); durdur(this); return; }
        if (kod != 200) return;

        StringBuilder sb = new StringBuilder();
        try (BufferedReader r = new BufferedReader(new InputStreamReader(b.getInputStream(), StandardCharsets.UTF_8))) {
            String satir;
            while ((satir = r.readLine()) != null) sb.append(satir);
        }
        JSONArray liste = new JSONArray(sb.toString());
        Set<String> gosterilen = new HashSet<>(a.getStringSet("gosterilen", new HashSet<>()));
        NotificationManager nm = getSystemService(NotificationManager.class);
        boolean ilkCalisma = !a.getBoolean("ilk_bitti", false);

        for (int i = 0; i < liste.length(); i++) {
            JSONObject x = liste.getJSONObject(i);
            String id = x.optString("id");
            if (x.optBoolean("okundu") || gosterilen.contains(id)) continue;
            gosterilen.add(id);
            if (ilkCalisma) continue; // ilk kurulumda eski bildirimleri yağdırma
            String tur = x.optString("tur");
            boolean acil = tur.equals("KanBagisi") || tur.equals("Afet");
            String hedef = tur.equals("Gorev") && !x.isNull("ilgiliId") ? "#/gorev/" + x.optString("ilgiliId")
                    : acil ? "#/cagrilar" : "#/bildirimler";

            Intent ac = new Intent(this, AnaAktivite.class).putExtra("hedef", hedef)
                    .addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP);
            PendingIntent pi = PendingIntent.getActivity(this, id.hashCode(), ac,
                    PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);

            Notification.Builder nb = Build.VERSION.SDK_INT >= 26
                    ? new Notification.Builder(this, acil ? KANAL_ACIL : KANAL_GOREV)
                    : new Notification.Builder(this);
            nb.setSmallIcon(R.drawable.ic_bildirim)
                    .setColor(Color.rgb(0xB3, 0x12, 0x2B))
                    .setContentTitle(x.optString("baslik"))
                    .setContentText(x.optString("metin"))
                    .setStyle(new Notification.BigTextStyle().bigText(x.optString("metin")))
                    .setAutoCancel(true)
                    .setContentIntent(pi);
            if (Build.VERSION.SDK_INT < 26 && acil) nb.setPriority(Notification.PRIORITY_HIGH).setDefaults(Notification.DEFAULT_ALL);
            if (nm != null) nm.notify(id.hashCode(), nb.build());
        }
        if (gosterilen.size() > 300) gosterilen.clear();
        a.edit().putStringSet("gosterilen", gosterilen).putBoolean("ilk_bitti", true).apply();
    }
}
