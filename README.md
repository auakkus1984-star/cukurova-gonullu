# Çukurova Gönüllü (1. aşama)

Kızılay Adana Çukurova Şubesi için gönüllü, saha teslimatı ve depo sistemi.
Raks&Ay Yazılım tarafından şubeye armağandır.

Sunucu, masaüstü programı ve (sırada) APK. Masaüstü ve APK sunucuya HTTPS üzerinden bağlanır.

```
server/   ASP.NET Core 8 API (C#)
desktop/  Şube ofisi masaüstü programı (WPF, .NET 8) + Inno Setup kurulum betiği
deploy/   Docker, Nginx, yedek betiği
assets/   Kızılay logosu, uygulama ikonu (.ico / 512 px) — masaüstü ve APK'da kullanılır
```

Sunucunun ana adresi (`https://api.kizilaycukurovagonullu.com.tr`) logolu bir karşılama sayfası gösterir. Logo `/logo.png`, ikon `/ikon-512.png` adresinden de alınabilir.

## 1. Sunucuya kurulum (Ubuntu)

Gerekenler: Docker + Docker Compose eklentisi, Nginx, certbot. Diğer programlar zaten çalışıyorsa bunlar büyük ihtimalle kurulu.

```bash
# Kodu sunucuya al
sudo mkdir -p /opt/cukurova-gonullu && sudo chown $USER /opt/cukurova-gonullu
git clone <REPO_ADRESI> /opt/cukurova-gonullu
cd /opt/cukurova-gonullu/deploy

# Ayarlar
cp .env.ornek .env
nano .env          # şifreleri ve alan adını doldur (rastgele değer için: openssl rand -base64 48)

# Çalıştır
docker compose up -d --build
docker compose logs api | grep "İLK KURULUM"   # 6 haneli kurulum kodu burada yazar
curl http://127.0.0.1:5081/saglik
```

### İlk giriş (yönetici hesabı)

Masaüstü programını açın → giriş ekranında **Kayıt olun** → sunucu kaydındaki 6 haneli **kurulum kodunu** girin,
ad soyad, kullanıcı adı ve kendi şifrenizi belirleyin. Bu ilk hesap **Yönetici** olur ve doğrudan giriş yapılır.
(Kod her sunucu açılışında yenilenir; ilk hesap oluşunca bir daha kullanılmaz.)

Sonra başkan, sekreter ve diğerleri de **Kayıt olun** der; hesapları **onay bekler**.
Yönetici veya başkan **Kullanıcılar** ekranından **Kaydı onayla** deyince kendi şifreleriyle girerler.
İsterseniz kullanıcıları doğrudan Kullanıcılar ekranından da açabilirsiniz (geçici şifreyle; ilk girişte değiştirilir).

### Alan adı ve HTTPS

1. Alan adı panelinde `api` için sunucunun IP adresine bir **A kaydı** aç.
2. `deploy/nginx/cukurova-gonullu.conf` içindeki alan adını değiştir ve kur:

```bash
sudo cp nginx/cukurova-gonullu.conf /etc/nginx/sites-available/cukurova-gonullu
sudo ln -s /etc/nginx/sites-available/cukurova-gonullu /etc/nginx/sites-enabled/
sudo nginx -t && sudo systemctl reload nginx
sudo certbot --nginx -d api.kizilaycukurovagonullu.com.tr
```

`.env` içindeki `API_PORT` başka bir programla çakışırsa iki yerde değiştir: `.env` ve Nginx dosyasındaki `proxy_pass` satırı.

### Gece yedeği

```bash
chmod +x /opt/cukurova-gonullu/deploy/yedek-al.sh
sudo crontab -e
# şu satırı ekle:
15 3 * * * /opt/cukurova-gonullu/deploy/yedek-al.sh >> /var/log/cukurova-yedek.log 2>&1
```

Yedekler `/var/yedek/cukurova-gonullu` altına gider, 14 gün saklanır. Mümkünse bu klasörü haftada bir başka bir yere (harici disk, ikinci sunucu) kopyalayın.

### Güncelleme

```bash
cd /opt/cukurova-gonullu && git pull && cd deploy && docker compose up -d --build
```

## 2. Kaynak kullanımı

Diğer programları etkilememesi için sınırlar `docker-compose.yml` içinde:
API en fazla 1 çekirdek / 768 MB, veritabanı en fazla 1 çekirdek / 512 MB.
Disk: fotoğraf telefonda küçültülüp gönderilir, video 720p ve en fazla 30 saniye (≈ 5–10 MB).

## 3. Roller

| Rol | Ne yapabilir |
|---|---|
| Admin, Başkan | Her şey + kullanıcı yönetimi |
| Sekreter | Başvuru onayı, hane kayıtları, görev atama, depo |
| Depo sorumlusu | Ürün ve stok hareketleri, panoyu görme |
| Saha personeli | Yalnızca kendine atanan görevler (APK) |

İhtiyaç sahibi ve gönüllü bilgileri yalnızca ofis rollerine açıktır. Detay görüntüleme, onay, teslimat ve stok hareketleri **işlem kaydına** yazılır (kim, ne zaman, hangi IP).

## 4. API özeti

| | Uç nokta | Kim |
|---|---|---|
| Giriş | `POST /api/auth/giris` · `GET /api/auth/ben` · `POST /api/auth/sifre-degistir` · `GET /api/auth/kurulum-durumu` · `POST /api/auth/kayit` | herkes |
| Kayıt onayı | `POST /api/kullanicilar/{id}/onayla` · `DELETE /api/kullanicilar/{id}` (yalnızca onay bekleyen) | yönetici, başkan |
| Başvuru | `POST /api/basvurular` (APK, girişsiz) · `GET /api/basvurular` · `POST /api/basvurular/{id}/onayla` · `/reddet` | ofis |
| Kart | `GET /api/kart/{kartNo}` (QR okutma) | ofis |
| Haneler | `GET/POST/PUT /api/haneler` · `GET /api/haneler/{id}/mukerrer` | sekreter+ |
| Depo | `GET/POST/PUT /api/urunler` · `POST /api/urunler/{id}/hareket` · `GET /api/urunler/barkod/{kod}` | depo |
| Görev (ofis) | `POST /api/gorevler` · `GET /api/gorevler` · `/iptal` · `/yeniden-ata` | sekreter+ |
| Görev (saha) | `GET /api/gorevler/benim` · `/ustlen` · `/basla` · `/medya` · `/tamamla` | saha |
| Pano | `GET /api/pano` | ofis |
| Çağrılar | `POST /api/cagrilar` (kan bağışı / afet) · `GET /api/cagrilar` · `GET /api/cagrilar/{id}` · `/kapat` | sekreter+ / ofis |
| Çağrı (saha) | `GET /api/cagrilar/benim` · `POST /api/cagrilar/{id}/yanit` · `GET /api/bildirimler/benim` | saha |
| Bağışçılar | `GET/POST/PUT /api/bagiscilar` · `GET /api/bagiscilar/{id}/etki?gun=30` | depo |
| Rapor | `GET /api/raporlar/aylik?yil=2026&ay=11` | ofis |
| Üyeler | `GET/POST/PUT /api/uyeler` · `GET /api/uyeler/hazirun-onerisi?tur=YonetimKurulu` | sekreter+ |
| Toplantılar | `GET/POST/PUT /api/toplantilar` · `/katilim` · `POST/GET /api/toplantilar/{id}/tarama` | sekreter+ |
| Resmî yazılar | `GET/POST/PUT /api/yazilar` · `POST/GET /api/yazilar/{id}/tarama` · `GET/POST/PUT /api/ozel-gunler` | sekreter+ |

Teslimat akışı: **Atandı → Üstlenildi → Başladı → Tamamlandı**.
Tamamlamak için imza + en az 1 fotoğraf + konum + KVKK onayı zorunlu; tamamlanınca stok otomatik düşer.
Telefon çevrimdışıyken biriken istekler tekrar gönderilebilir: aynı istek iki kez gelirse ikinci kez işlenmez.

Test için `.env` içinde `SWAGGER_ACIK=true` yapıp `https://<alan-adı>/swagger` adresinden tüm uç noktaları deneyebilirsiniz.

## 5. Bilinen sınırlar (sonraki adımlar)

- Veritabanı şeması ilk açılışta otomatik oluşturuluyor. Canlıya gerçek veriyle geçmeden önce EF Core migration'a geçilecek, böylece sonraki sürümlerde tablo değişiklikleri veri kaybı olmadan uygulanır.
- Pano şimdilik 15 saniyede bir yenilenerek "canlı" görünüyor; ileride SignalR ile anlık bildirim eklenecek.
- Çağrı ve görev bildirimleri sunucuda hazırlanır; gönüllünün telefonuna APK ile düşer (önce uygulama açılınca/periyodik, ardından anlık bildirim).
- Kan bağışı çağrısı gönüllünün kayıtlı kan grubuna göre gider. Bu bir ön elemedir; bağışa uygunluk kararını her zaman hastane / kan merkezi verir.
- Bağış etkisi, bağışlanan ürünün bağış tarihinden sonra teslim edildiği haneleri sayar ("bağışınızın da katkısıyla"); tek tek koli takibi değildir.
- Resmî yazı şablonları genel bir başlangıçtır; valilik/kaymakamlığın istediği biçim ya da ek belgeler farklıysa metin yazı başına düzenlenebilir. İmza ıslak imzadır; e-imza ileride eklenebilir.
- `.env` içine `SUBE_BASKANI=` yazılırsa yazıların imza bloğuna otomatik girer.
- Sırada: gelen-giden evrak (2. aşama), muhasebe ve banka ekstresi aktarımı (3. aşama).

## 6. Masaüstü programı

**Kurulum dosyası (setup exe):** kodu GitHub'a gönderince *Actions → Masaüstü kurulum dosyası* çalışır ve
`CukurovaGonullu-Kurulum-1.0.x.exe` dosyasını üretir (Actions sayfasında, çalışmanın altındaki *Artifacts* bölümünden indirilir).
`v1.0.0` gibi bir etiket (tag) gönderilirse kurulum dosyası **Releases** sayfasına da eklenir.
Kurulum .NET'i içinde taşır; şube bilgisayarlarına ayrıca bir şey kurmak gerekmez.

**Modüller**

| Modül | Ne yapar |
|---|---|
| Açılış + Giriş + Kayıt | Logolu açılış, sunucu kontrolü, **Kayıt olun** (ilk kayıt kurulum koduyla yönetici olur, sonrakiler onay bekler), geçici şifreyle açılan hesaplarda ilk girişte zorunlu şifre değişimi |
| Pano | Özet kartlar, 15 sn'de bir yenilenen canlı saha görevleri, son teslimatlar, kritik stok, bekleyen başvurular |
| Gönüllüler | Başvuru listesi/arama, KVKK uyarılı detay, onayla (hesap + kart no + geçici şifre) / reddet |
| Saha Görevleri | Duruma ve güne göre liste, yeni görev, görev detayı |
| Yeni teslimat görevi | Hane arama, 30 günlük mükerrer uyarısı, depodan ürün seçimi, personel seçimi |
| Görev detayı | Akış, imza, fotoğraflar (büyütme), video oynatma, haritada teslim konumu, iptal / başka personele aktarma |
| Teslim tutanağı | Logolu, imzalı, fotoğraflı A4 tutanak; "Microsoft Print to PDF" ile PDF olarak da kaydedilir |
| Depo | Ürünler, barkod okuyucuyla arama, giriş / çıkış / sayım, ürün bazında hareket geçmişi |
| İhtiyaç Sahipleri | Hane dosyaları, ekle/düzenle, "bu haneye görev ver" |
| Kullanıcılar | (Yönetici/Başkan) kullanıcı ekle, rol, kan grubu ve durum değiştir, şifre sıfırla |
| Çağrılar | Acil kan bağışı (yalnızca uygun kan grubundaki gönüllülere) ve afet/acil toplanma (tüm gönüllülere) çağrısı; geliyor / yolda / vardı / gelemiyor yanıtları canlı |
| Bağışçılar | Bağışçı kaydı, bağışın kaç haneye ulaştığı, hazır teşekkür mesajı (kopyala, WhatsApp, e-posta) |
| Şeffaflık Raporu | Aylık teslimat, hane, kişi, saha emeği, gönüllü, bağış ve çağrı sayıları; logolu A4 PDF |
| Toplantılar · Hazırun | Yönetim kurulu, genel kurul, gönüllü, divan/denetim; olağan/olağanüstü; gündem; liste kurula göre kendiliğinden dolar; çok sayfalı imza sütunlu hazırun cetveli; katılım işaretleme; ıslak imzalı taramayı ekleme |
| Üyeler ve Kurullar | Üye kaydı ve hangi kurullarda olduğu (hazırun listeleri buradan dolar) |
| Resmî Yazılar | Valilik/kaymakamlığa sayılı (ÇKR-2026/0001), antetli izin yazıları: stant/kermes, kan bağışı kampanyası, özel gün, yardım dağıtımı; metin şablondan gelir, düzenlenebilir; yazdır → ıslak imza → taramayı ekle; durum takibi (taslak, imzada, gönderildi, izin verildi, reddedildi) |
| Özel günler | Kızılay Haftası, Dünya Kızılhaç ve Kızılay Günü, Dünya Kan Bağışçıları Günü, Uluslararası Gönüllüler Günü, Deprem Haftası hazır gelir; bayramlar gibi kayan günler yılıyla eklenir. Her birinden 21 gün (ayarlanabilir) önce izin yazısı taslağı kendiliğinden hazırlanır |

Sunucu adresi programda hazır gelir (`https://api.kizilaycukurovagonullu.com.tr`); gerekirse giriş ekranındaki **Sunucu ayarı** bağlantısından değiştirilir.
Saha personeli hesabıyla masaüstüne girilmez; onlar APK'yı kullanır.

## Android uygulaması (APK)

- Kaynak: `mobile/android` (Java WebView kabuğu + `assets/web` içindeki arayüz).
- Her `main` gönderiminde GitHub Actions APK derler. Sabit indirme bağlantısı:
  https://github.com/auakkus1984-star/cukurova-gonullu/releases/download/apk/CukurovaGonullu.apk
- Ekranlar: açılış, giriş, gönüllü başvurusu, görevlerim, görev ayrıntısı, teslimat (foto, video, imza, konum, KVKK), çağrılar (kan/afet), bildirimler, profil.
- İnternet yokken teslimat verileri telefonda saklanır, bağlantı gelince sırayla gönderilir.
- Uygulama kapalıyken ~15 dakikada bir yeni görev/çağrı bildirimi kontrol edilir.
- **İmza anahtarı:** şimdilik depodaki geçici anahtarla imzalanıyor. Gönüllülere yaygın dağıtımdan önce kalıcı anahtar
  oluşturulup `APK_KEYSTORE_B64`, `APK_KEYSTORE_SIFRE`, `APK_KEYSTORE_ALIAS` gizli değişkenlerine eklenmeli
  (anahtar değişince telefonlarda uygulama bir kez kaldırılıp yeniden kurulur).
