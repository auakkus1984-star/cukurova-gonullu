using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>Sunucudan dönen anlaşılır hata (Türkçe mesajıyla).</summary>
public class ApiHatasi(string mesaj, HttpStatusCode? kod = null) : Exception(mesaj)
{
    public HttpStatusCode? Kod { get; } = kod;
}

/// <summary>Kullanıcıya özel ayarlar: %AppData%\CukurovaGonullu\ayarlar.json</summary>
public class Ayarlar
{
    public const string VarsayilanSunucu = "https://api.kizilaycukurovagonullu.com.tr";
    public string Sunucu { get; set; } = VarsayilanSunucu;
    public string? SonKullaniciAdi { get; set; }

    private static string Yol => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CukurovaGonullu", "ayarlar.json");

    public static Ayarlar Yukle()
    {
        try
        {
            if (File.Exists(Yol)) return JsonSerializer.Deserialize<Ayarlar>(File.ReadAllText(Yol)) ?? new Ayarlar();
        }
        catch { /* bozuk dosya: varsayılanlarla devam */ }
        return new Ayarlar();
    }

    public void Kaydet()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Yol)!);
            File.WriteAllText(Yol, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* ayar kaydedilemezse program yine çalışır */ }
    }
}

public class ApiIstemci
{
    public static ApiIstemci Ornek { get; } = new();

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        PropertyNameCaseInsensitive = true,
    };

    private HttpClient _http = new();
    public Ayarlar Ayarlar { get; private set; } = Ayarlar.Yukle();
    public KullaniciBilgi? Ben { get; private set; }

    public ApiIstemci() => SunucuyuAyarla(Ayarlar.Sunucu);

    public void SunucuyuAyarla(string adres)
    {
        adres = adres.Trim().TrimEnd('/');
        if (!adres.StartsWith("http", StringComparison.OrdinalIgnoreCase)) adres = "https://" + adres;
        Ayarlar.Sunucu = adres;
        var token = _http.DefaultRequestHeaders.Authorization;
        _http = new HttpClient { BaseAddress = new Uri(adres + "/"), Timeout = TimeSpan.FromSeconds(30) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("CukurovaGonullu-Masaustu/1.0");
        _http.DefaultRequestHeaders.Authorization = token;
    }

    // ---------- Temel istekler ----------
    public async Task<bool> SaglikAsync()
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            var r = await _http.GetAsync("saglik", cts.Token);
            return r.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    private async Task<T> GonderAsync<T>(HttpMethod yontem, string yol, object? govde = null)
    {
        using var istek = new HttpRequestMessage(yontem, yol);
        if (govde is not null) istek.Content = JsonContent.Create(govde, options: Json);
        HttpResponseMessage cevap;
        try { cevap = await _http.SendAsync(istek); }
        catch (TaskCanceledException) { throw new ApiHatasi("Sunucu zamanında cevap vermedi. İnternet bağlantınızı kontrol edin."); }
        catch (HttpRequestException) { throw new ApiHatasi($"Sunucuya ulaşılamadı ({Ayarlar.Sunucu}). İnternet bağlantınızı kontrol edin."); }

        using (cevap)
        {
            if (!cevap.IsSuccessStatusCode) throw await HataOkuAsync(cevap);
            if (typeof(T) == typeof(bool) || cevap.StatusCode == HttpStatusCode.NoContent || cevap.Content.Headers.ContentLength == 0)
                return default!;
            return (await cevap.Content.ReadFromJsonAsync<T>(Json))!;
        }
    }

    private static async Task<ApiHatasi> HataOkuAsync(HttpResponseMessage r)
    {
        string? mesaj = null;
        try
        {
            var j = await r.Content.ReadFromJsonAsync<JsonElement>();
            if (j.TryGetProperty("errors", out var hatalar) && hatalar.ValueKind == JsonValueKind.Object)
                mesaj = string.Join("\n", hatalar.EnumerateObject().SelectMany(p => p.Value.EnumerateArray().Select(v => v.GetString())));
            else if (j.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.String) mesaj = d.GetString();
            else if (j.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.String) mesaj = t.GetString();
        }
        catch { /* gövde JSON değil */ }

        mesaj ??= r.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Oturumunuzun süresi doldu. Lütfen yeniden giriş yapın.",
            HttpStatusCode.Forbidden => "Bu işlem için yetkiniz yok.",
            HttpStatusCode.NotFound => "Kayıt bulunamadı.",
            HttpStatusCode.TooManyRequests => "Çok fazla deneme yapıldı. Birkaç dakika sonra tekrar deneyin.",
            _ => $"Sunucu hatası ({(int)r.StatusCode})."
        };
        return new ApiHatasi(mesaj, r.StatusCode);
    }

    private Task<T> Getir<T>(string yol) => GonderAsync<T>(HttpMethod.Get, yol);
    private Task<T> Gonder<T>(string yol, object? govde = null) => GonderAsync<T>(HttpMethod.Post, yol, govde ?? new { });
    private Task<T> Guncelle<T>(string yol, object govde) => GonderAsync<T>(HttpMethod.Put, yol, govde);
    private static string E(string s) => Uri.EscapeDataString(s);

    // ---------- Giriş ----------
    /// <summary>Şifre doğruysa ya oturum açılır ya da e-postaya kod gönderilip kod adımı istenir.</summary>
    public async Task<GirisSonucu> GirisAsync(string kullaniciAdi, string sifre)
    {
        var c = await Gonder<GirisCevabi>("api/auth/giris", new { kullaniciAdi, sifre });
        Ayarlar.SonKullaniciAdi = kullaniciAdi;
        Ayarlar.Kaydet();
        if (c.DogrulamaGerekli) return new GirisSonucu(true, c.DogrulamaId, c.Eposta, null);
        OturumAc(c);
        return new GirisSonucu(false, Guid.Empty, null, c.Uyari);
    }

    public async Task DogrulaAsync(Guid dogrulamaId, string kod) =>
        OturumAc(await Gonder<GirisCevabi>("api/auth/dogrula", new { dogrulamaId, kod }));

    public async Task<(Guid Id, string Eposta)> SifreUnuttumAsync(string kullaniciAdi)
    {
        var j = await Gonder<JsonElement>("api/auth/sifre-unuttum", new { kullaniciAdi });
        return (j.GetProperty("dogrulamaId").GetGuid(), j.GetProperty("eposta").GetString() ?? "");
    }

    public async Task<string> SifreYenileAsync(Guid dogrulamaId, string kod, string yeniSifre) =>
        (await Gonder<JsonElement>("api/auth/sifre-yenile", new { dogrulamaId, kod, yeniSifre })).GetProperty("kullaniciAdi").GetString() ?? "";

    public async Task<string> KodYenidenAsync(Guid dogrulamaId) =>
        (await Gonder<JsonElement>("api/auth/kod-yeniden", new { dogrulamaId })).GetProperty("eposta").GetString() ?? "";

    private void OturumAc(GirisCevabi c)
    {
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", c.Token);
        Ben = c.Kullanici;
    }

    public async Task<KullaniciBilgi> EpostamiKaydetAsync(string eposta)
    {
        var k = await GonderAsync<KullaniciBilgi>(HttpMethod.Put, "api/auth/ben/eposta", new { eposta });
        Ben = k;
        return k;
    }

    public async Task<bool?> IlkKurulumMuAsync()
    {
        try { return (await Getir<JsonElement>("api/auth/kurulum-durumu")).GetProperty("ilkKurulum").GetBoolean(); }
        catch { return null; } // sunucuya ulaşılamadı
    }

    /// <summary>Kayıt ol. İlk kurulumda yönetici olarak oturum da açılır (true döner).</summary>
    public async Task<(bool OturumAcildi, string Mesaj)> KayitAsync(object govde, string kullaniciAdi)
    {
        var c = await Gonder<JsonElement>("api/auth/kayit", govde);
        var mesaj = c.GetProperty("mesaj").GetString() ?? "";
        if (!c.GetProperty("ilkKurulum").GetBoolean()) return (false, mesaj);
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", c.GetProperty("token").GetString());
        Ben = c.GetProperty("kullanici").Deserialize<KullaniciBilgi>(Json);
        Ayarlar.SonKullaniciAdi = kullaniciAdi;
        Ayarlar.Kaydet();
        return (true, mesaj);
    }

    public void Cikis()
    {
        _http.DefaultRequestHeaders.Authorization = null;
        Ben = null;
    }

    public Task SifreDegistirAsync(string eskiSifre, string yeniSifre) =>
        Gonder<bool>("api/auth/sifre-degistir", new { eskiSifre, yeniSifre });

    // ---------- Pano ----------
    public Task<PanoVerisi> PanoAsync() => Getir<PanoVerisi>("api/pano");

    // ---------- Başvurular ----------
    public Task<List<Basvuru>> BasvurularAsync(string? durum) =>
        Getir<List<Basvuru>>("api/basvurular" + (durum is null ? "" : $"?durum={durum}"));
    public Task<Basvuru> BasvuruAsync(Guid id) => Getir<Basvuru>($"api/basvurular/{id}");
    public Task<OnayCevabi> OnaylaAsync(Guid id, string? kullaniciAdi, string? not) =>
        Gonder<OnayCevabi>($"api/basvurular/{id}/onayla", new { kullaniciAdi, not });
    public Task ReddetAsync(Guid id, string? not) => Gonder<bool>($"api/basvurular/{id}/reddet", new { not });

    // ---------- Kullanıcılar ----------
    public Task<List<KullaniciBilgi>> KullanicilarAsync() => Getir<List<KullaniciBilgi>>("api/kullanicilar");
    public Task<List<SahaPersoneli>> SahaPersoneliAsync() => Getir<List<SahaPersoneli>>("api/kullanicilar/saha");
    public Task<JsonElement> KullaniciOlusturAsync(object govde) => Gonder<JsonElement>("api/kullanicilar", govde);
    public Task<KullaniciBilgi> KullaniciGuncelleAsync(Guid id, object govde) => Guncelle<KullaniciBilgi>($"api/kullanicilar/{id}", govde);
    public Task<KullaniciBilgi> KullaniciOnaylaAsync(Guid id, string? rol) => Gonder<KullaniciBilgi>($"api/kullanicilar/{id}/onayla", new { rol });
    public Task KullaniciSilAsync(Guid id) => GonderAsync<bool>(HttpMethod.Delete, $"api/kullanicilar/{id}");
    public Task<JsonElement> SifreSifirlaAsync(Guid id) => Gonder<JsonElement>($"api/kullanicilar/{id}/sifre-sifirla");

    // ---------- Haneler ----------
    public Task<List<Hane>> HanelerAsync(string? ara) =>
        Getir<List<Hane>>("api/haneler" + (string.IsNullOrWhiteSpace(ara) ? "" : $"?ara={E(ara)}"));
    public Task<Hane> HaneEkleAsync(Hane h) => Gonder<Hane>("api/haneler", HaneGovde(h));
    public Task<Hane> HaneGuncelleAsync(Hane h) => Guncelle<Hane>($"api/haneler/{h.Id}", HaneGovde(h));
    public Task<List<MukerrerKayit>> MukerrerAsync(Guid haneId) => Getir<List<MukerrerKayit>>($"api/haneler/{haneId}/mukerrer?gun=30");
    private static object HaneGovde(Hane h) => new
    {
        h.DosyaNo, h.BasvuranAdSoyad, h.Telefon, h.Adres, h.Mahalle, h.Ilce, h.KisiSayisi, h.Notlar, h.Enlem, h.Boylam, h.Aktif
    };

    // ---------- Depo ----------
    public Task<List<Urun>> UrunlerAsync(bool sadeceKritik = false) =>
        Getir<List<Urun>>("api/urunler" + (sadeceKritik ? "?kritik=true" : ""));
    public Task<Urun> UrunEkleAsync(Urun u) => Gonder<Urun>("api/urunler", UrunGovde(u));
    public Task<Urun> UrunGuncelleAsync(Urun u) => Guncelle<Urun>($"api/urunler/{u.Id}", UrunGovde(u));
    public Task<Urun> StokHareketAsync(Guid id, string tip, decimal miktar, string? aciklama, Guid? bagisciId = null) =>
        Gonder<Urun>($"api/urunler/{id}/hareket", new { tip, miktar, aciklama, bagisciId });
    public Task<List<StokHareketi>> HareketlerAsync(Guid id) => Getir<List<StokHareketi>>($"api/urunler/{id}/hareketler");
    private static object UrunGovde(Urun u) => new
    {
        u.Ad, u.Birim, Barkod = string.IsNullOrWhiteSpace(u.Barkod) ? null : u.Barkod.Trim(), u.KritikSeviye, u.SonKullanmaTarihi, u.Aktif
    };

    // ---------- Görevler ----------
    public Task<List<GorevSatiri>> GorevlerAsync(string? durum, DateOnly? tarih)
    {
        var q = new List<string>();
        if (durum is not null) q.Add($"durum={durum}");
        if (tarih is not null) q.Add($"tarih={tarih:yyyy-MM-dd}");
        return Getir<List<GorevSatiri>>("api/gorevler" + (q.Count > 0 ? "?" + string.Join("&", q) : ""));
    }
    public Task<GorevDetay> GorevAsync(Guid id) => Getir<GorevDetay>($"api/gorevler/{id}");
    public Task<GorevOlusturCevabi> GorevOlusturAsync(Guid haneId, Guid personelId, string? not, IEnumerable<(Guid UrunId, decimal Miktar)> kalemler) =>
        Gonder<GorevOlusturCevabi>("api/gorevler", new
        {
            haneId, atananPersonelId = personelId, not,
            kalemler = kalemler.Select(k => new { urunId = k.UrunId, miktar = k.Miktar }).ToList()
        });
    public Task IptalAsync(Guid id, string neden) => Gonder<bool>($"api/gorevler/{id}/iptal", new { neden });
    public Task YenidenAtaAsync(Guid id, Guid personelId) => Gonder<bool>($"api/gorevler/{id}/yeniden-ata", new { personelId });

    // ---------- Çağrılar ----------
    public Task<List<CagriOzet>> CagrilarAsync(bool sadeceAcik = false) =>
        Getir<List<CagriOzet>>("api/cagrilar" + (sadeceAcik ? "?acik=true" : ""));
    public Task<CagriDetay> CagriAsync(Guid id) => Getir<CagriDetay>($"api/cagrilar/{id}");
    public Task<CagriAcCevabi> CagriAcAsync(string tip, string baslik, string? aciklama, string? alanKanGrubu, string? yer) =>
        Gonder<CagriAcCevabi>("api/cagrilar", new { tip, baslik, aciklama, alanKanGrubu, yer });
    public Task CagriKapatAsync(Guid id) => Gonder<bool>($"api/cagrilar/{id}/kapat");

    // ---------- Bağışçılar ----------
    public Task<List<Bagisci>> BagiscilarAsync(string? ara = null) =>
        Getir<List<Bagisci>>("api/bagiscilar" + (string.IsNullOrWhiteSpace(ara) ? "" : $"?ara={E(ara)}"));
    public Task<Bagisci> BagisciKaydetAsync(Bagisci b) => b.Id == Guid.Empty
        ? Gonder<Bagisci>("api/bagiscilar", BagisciGovde(b))
        : Guncelle<Bagisci>($"api/bagiscilar/{b.Id}", BagisciGovde(b));
    public Task<BagisciEtki> BagisciEtkiAsync(Guid id, int gun) => Getir<BagisciEtki>($"api/bagiscilar/{id}/etki?gun={gun}");
    private static object BagisciGovde(Bagisci b) => new { b.Ad, b.KurumMu, b.Telefon, b.Eposta, b.Notlar, b.Aktif };

    // ---------- Raporlar ----------
    public Task<AylikRapor> AylikRaporAsync(int yil, int ay) => Getir<AylikRapor>($"api/raporlar/aylik?yil={yil}&ay={ay}");

    // ---------- Üyeler ve toplantılar ----------
    public Task<List<Uye>> UyelerAsync(string? ara = null, bool ayrilanlar = false) =>
        Getir<List<Uye>>("api/uyeler?" + (ayrilanlar ? "ayrilanlar=true&" : "") + (string.IsNullOrWhiteSpace(ara) ? "" : $"ara={E(ara)}"));
    public Task<Uye> UyeAsync(Guid id) => Getir<Uye>($"api/uyeler/{id}");
    public Task<Uye> UyeKaydetAsync(Uye u) => u.Id == Guid.Empty
        ? Gonder<Uye>("api/uyeler", UyeGovde(u)) : Guncelle<Uye>($"api/uyeler/{u.Id}", UyeGovde(u));
    private static object UyeGovde(Uye u) => new
    {
        u.AdSoyad, u.UyeNo, u.Unvan, u.Kurullar, u.Telefon, u.Eposta, u.Aktif, Ayrintili = true,
        u.TcKimlikNo, u.BabaAdi, u.AnaAdi, u.DogumYeri, u.DogumTarihi, u.Cinsiyet, u.MedeniHal, u.KanGrubu,
        u.NufusIl, u.NufusIlce, u.NufusMahalleKoy, u.CiltNo, u.AileSiraNo, u.SiraNo, u.Meslek, u.OgrenimDurumu, u.IsYeri,
        u.IkametAdresi, u.IsAdresi, u.TavsiyeEden1, u.TavsiyeEden2, u.EngelBeyani, u.KvkkOnay,
        u.BasvuruTarihi, u.KararTarihi, u.KararNo, u.AyrilmaTarihi, u.AyrilmaNedeni, u.Notlar,
    };
    public async Task<Uye> UyeFotoYukleAsync(Guid id, byte[] jpeg)
    {
        using var icerik = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(jpeg);
        dosya.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        icerik.Add(dosya, "dosya", "uye.jpg");
        HttpResponseMessage r;
        try { r = await _http.PostAsync($"api/uyeler/{id}/foto", icerik); }
        catch (HttpRequestException) { throw new ApiHatasi("Sunucuya ulaşılamadı."); }
        using (r)
        {
            if (!r.IsSuccessStatusCode) throw await HataOkuAsync(r);
            return (await r.Content.ReadFromJsonAsync<Uye>(Json))!;
        }
    }
    public Task<Uye> UyeFotoSilAsync(Guid id) => GonderAsync<Uye>(HttpMethod.Delete, $"api/uyeler/{id}/foto");
    public async Task<byte[]?> UyeFotoAsync(Guid id)
    {
        using var r = await _http.GetAsync($"api/uyeler/{id}/foto");
        if (r.StatusCode == HttpStatusCode.NotFound) return null;
        if (!r.IsSuccessStatusCode) throw await HataOkuAsync(r);
        return await r.Content.ReadAsByteArrayAsync();
    }
    public Task<List<Katilimci>> HazirunOnerisiAsync(string tur) => Getir<List<Katilimci>>($"api/uyeler/hazirun-onerisi?tur={tur}");

    public Task<List<ToplantiOzet>> ToplantilarAsync() => Getir<List<ToplantiOzet>>("api/toplantilar");
    public Task<ToplantiCevabi> ToplantiAsync(Guid id) => Getir<ToplantiCevabi>($"api/toplantilar/{id}");
    public Task<JsonElement> ToplantiKaydetAsync(Guid? id, object govde) => id is null
        ? Gonder<JsonElement>("api/toplantilar", govde) : Guncelle<JsonElement>($"api/toplantilar/{id}", govde);
    public Task KatilimKaydetAsync(Guid id, IEnumerable<Katilimci> liste) =>
        Gonder<bool>($"api/toplantilar/{id}/katilim", liste.Select(k => new { katilimciId = k.Id, katildi = k.Katildi }).ToList());

    // ---------- Resmî yazılar ----------
    public Task<List<ResmiYazi>> YazilarAsync() => Getir<List<ResmiYazi>>("api/yazilar");
    public Task<ResmiYazi> YaziAsync(Guid id) => Getir<ResmiYazi>($"api/yazilar/{id}");
    public Task<ResmiYazi> YaziOlusturAsync(object govde) => Gonder<ResmiYazi>("api/yazilar", govde);
    public Task<ResmiYazi> YaziGuncelleAsync(ResmiYazi y) => Guncelle<ResmiYazi>($"api/yazilar/{y.Id}", new
    {
        y.Muhatap, y.Konu, y.Metin, y.Ekler, y.ImzaAdSoyad, y.ImzaUnvan, y.Durum, y.Notlar, y.YaziTarihi
    });
    public Task<List<OzelGunSatiri>> OzelGunlerAsync() => Getir<List<OzelGunSatiri>>("api/ozel-gunler");
    public Task<OzelGun> OzelGunKaydetAsync(OzelGun g) => g.Id == Guid.Empty
        ? Gonder<OzelGun>("api/ozel-gunler", OzelGunGovde(g)) : Guncelle<OzelGun>($"api/ozel-gunler/{g.Id}", OzelGunGovde(g));
    private static object OzelGunGovde(OzelGun g) => new { g.Ad, g.Ay, g.Gun, g.SureGun, g.Yil, g.KacGunOnce, g.Muhatap, g.Etkinlik, g.Yer, g.Aktif };

    /// <summary>Islak imzalı taramayı (PDF/JPG/PNG) yükler. yol: "api/yazilar/{id}/tarama" gibi.</summary>
    public async Task TaramaYukleAsync(string yol, string dosyaYolu)
    {
        var tur = Path.GetExtension(dosyaYolu).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf", ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg",
            _ => throw new ApiHatasi("Yalnızca PDF, JPG veya PNG yükleyebilirsiniz.")
        };
        using var icerik = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(await File.ReadAllBytesAsync(dosyaYolu));
        dosya.Headers.ContentType = new MediaTypeHeaderValue(tur);
        icerik.Add(dosya, "dosya", Path.GetFileName(dosyaYolu));
        HttpResponseMessage r;
        try { r = await _http.PostAsync(yol, icerik); }
        catch (HttpRequestException) { throw new ApiHatasi("Sunucuya ulaşılamadı."); }
        using (r) if (!r.IsSuccessStatusCode) throw await HataOkuAsync(r);
    }

    public Task<FaaliyetRaporu> FaaliyetRaporuAsync(DateOnly bas, DateOnly bit) =>
        Getir<FaaliyetRaporu>($"api/faaliyet-raporu?baslangic={Gun(bas)}&bitis={Gun(bit)}");

    // ---------- Gönüllü saatleri ----------
    public Task<List<SaatSatiri>> GonulluSaatleriAsync(int yil) => Getir<List<SaatSatiri>>($"api/gonullu-saatleri?yil={yil}");
    public Task<List<SaatAyrinti>> SaatAyrintiAsync(Guid kisi, int yil) => Getir<List<SaatAyrinti>>($"api/gonullu-saatleri/{kisi}?yil={yil}");
    public Task SaatEkleAsync(object govde) => Gonder<JsonElement>("api/gonullu-saatleri", govde);
    public Task SaatSilAsync(Guid id) => GonderAsync<bool>(HttpMethod.Delete, $"api/gonullu-saatleri/{id}");
    public Task<TesekkurBelgesiBilgi> BelgeOlusturAsync(Guid kisi, int yil) => Gonder<TesekkurBelgesiBilgi>("api/belgeler", new { kullaniciId = kisi, yil });

    // ---------- Denetim izi ----------
    public Task<IslemKaydiSayfasi> IslemKayitlariAsync(DateOnly? bas, DateOnly? bit, Guid? kisi, string? modul, string? ara, int sayfa)
    {
        var q = new List<string> { "sayfa=" + sayfa };
        if (bas is { } b) q.Add("baslangic=" + Gun(b));
        if (bit is { } t) q.Add("bitis=" + Gun(t));
        if (kisi is not null) q.Add("kullaniciId=" + kisi);
        if (!string.IsNullOrEmpty(modul)) q.Add("varlik=" + Uri.EscapeDataString(modul));
        if (!string.IsNullOrWhiteSpace(ara)) q.Add("ara=" + Uri.EscapeDataString(ara.Trim()));
        return Getir<IslemKaydiSayfasi>("api/islem-kayitlari?" + string.Join("&", q));
    }
    public Task<DenetimSecenekleri> DenetimSecenekleriAsync() => Getir<DenetimSecenekleri>("api/islem-kayitlari/secenekler");

    // ---------- Muhasebe ----------
    private static string Gun(DateOnly d) => d.ToString("yyyy-MM-dd");
    public Task<MuhasebeOzet> MuhasebeOzetAsync() => Getir<MuhasebeOzet>("api/muhasebe/ozet");
    public Task<List<MaliHesapBilgi>> MaliHesaplarAsync() => Getir<List<MaliHesapBilgi>>("api/muhasebe/hesaplar");
    public Task<MaliHesapBilgi> MaliHesapKaydetAsync(Guid? id, object govde) =>
        id is null ? Gonder<MaliHesapBilgi>("api/muhasebe/hesaplar", govde) : Guncelle<MaliHesapBilgi>($"api/muhasebe/hesaplar/{id}", govde);
    public Task<List<MaliKategoriBilgi>> MaliKategorilerAsync() => Getir<List<MaliKategoriBilgi>>("api/muhasebe/kategoriler");
    public Task<MaliKategoriBilgi> MaliKategoriKaydetAsync(Guid? id, object govde) =>
        id is null ? Gonder<MaliKategoriBilgi>("api/muhasebe/kategoriler", govde) : Guncelle<MaliKategoriBilgi>($"api/muhasebe/kategoriler/{id}", govde);
    public Task<List<MaliKayitBilgi>> MaliKayitlarAsync(DateOnly? bas, DateOnly? bit, Guid? hesapId, string? tur, string? ara, bool onaysiz, bool iptaller)
    {
        var q = new List<string>();
        if (bas is { } b) q.Add("baslangic=" + Gun(b));
        if (bit is { } t) q.Add("bitis=" + Gun(t));
        if (hesapId is not null) q.Add("hesapId=" + hesapId);
        if (!string.IsNullOrEmpty(tur)) q.Add("tur=" + tur);
        if (!string.IsNullOrWhiteSpace(ara)) q.Add("ara=" + Uri.EscapeDataString(ara.Trim()));
        if (onaysiz) q.Add("onaysiz=true");
        if (iptaller) q.Add("iptaller=true");
        return Getir<List<MaliKayitBilgi>>("api/muhasebe/kayitlar" + (q.Count > 0 ? "?" + string.Join("&", q) : ""));
    }
    public Task MaliKayitKaydetAsync(Guid? id, object govde) =>
        id is null ? Gonder<JsonElement>("api/muhasebe/kayitlar", govde) : Guncelle<JsonElement>($"api/muhasebe/kayitlar/{id}", govde);
    public Task<JsonElement> MaliKayitOnaylaAsync(IEnumerable<Guid> idler) => Gonder<JsonElement>("api/muhasebe/kayitlar/onayla", new { idler });
    public Task MaliKayitIptalAsync(Guid id, string neden) => Gonder<bool>($"api/muhasebe/kayitlar/{id}/iptal", new { neden });
    public Task MaliBelgeYukleAsync(Guid id, string dosya) => TaramaYukleAsync($"api/muhasebe/kayitlar/{id}/belge", dosya);
    public Task<byte[]> MaliBelgeAsync(Guid id) => MedyaAsync($"api/muhasebe/kayitlar/{id}/belge");
    public Task<List<MakbuzBilgi>> MakbuzlarAsync(int yil) => Getir<List<MakbuzBilgi>>($"api/muhasebe/makbuzlar?yil={yil}");
    public Task<MakbuzBilgi> MakbuzKesAsync(object govde) => Gonder<MakbuzBilgi>("api/muhasebe/makbuzlar", govde);
    public Task MakbuzIptalAsync(Guid id, string neden) => Gonder<bool>($"api/muhasebe/makbuzlar/{id}/iptal", new { neden });
    public Task<List<BagisciKisa>> MaliBagiscilarAsync() => Getir<List<BagisciKisa>>("api/muhasebe/bagiscilar");
    public Task<AidatListesi> AidatlarAsync(int yil) => Getir<AidatListesi>($"api/muhasebe/aidatlar?yil={yil}");
    public Task AidatTutariAsync(int yil, decimal tutar) => GonderAsync<bool>(HttpMethod.Put, "api/muhasebe/aidatlar/tutar", new { yil, tutar });
    public Task AidatTahsilAsync(object govde) => Gonder<JsonElement>("api/muhasebe/aidatlar", govde);
    public Task AidatIptalAsync(Guid id) => Gonder<bool>($"api/muhasebe/aidatlar/{id}/iptal");
    public Task<JsonElement> EkstreAktarAsync(object govde) => Gonder<JsonElement>("api/muhasebe/ekstre", govde);
    public Task<List<SeriNoktasi>> MaliSeriAsync(string periyot) => Getir<List<SeriNoktasi>>($"api/muhasebe/seri?periyot={periyot}");
    public Task<MaliRapor> MaliRaporAsync(DateOnly bas, DateOnly bit) => Getir<MaliRapor>($"api/muhasebe/rapor?baslangic={Gun(bas)}&bitis={Gun(bit)}");

    // ---------- Gelen-giden evrak ----------
    public Task<List<EvrakOzet>> EvraklarAsync(string? yon, int? yil, string? durum, string? ara, bool bana, bool geciken)
    {
        var q = new List<string>();
        if (!string.IsNullOrEmpty(yon)) q.Add("yon=" + yon);
        if (yil is not null) q.Add("yil=" + yil);
        if (!string.IsNullOrEmpty(durum)) q.Add("durum=" + durum);
        if (!string.IsNullOrWhiteSpace(ara)) q.Add("ara=" + Uri.EscapeDataString(ara.Trim()));
        if (bana) q.Add("bana=true");
        if (geciken) q.Add("geciken=true");
        return Getir<List<EvrakOzet>>("api/evraklar" + (q.Count > 0 ? "?" + string.Join("&", q) : ""));
    }
    public Task<EvrakSayilari> EvrakSayilariAsync() => Getir<EvrakSayilari>("api/evraklar/ozet");
    public Task<EvrakDetay> EvrakAsync(Guid id) => Getir<EvrakDetay>($"api/evraklar/{id}");
    public Task<EvrakBilgi> EvrakKaydetAsync(Guid? id, object govde) =>
        id is null ? Gonder<EvrakBilgi>("api/evraklar", govde) : Guncelle<EvrakBilgi>($"api/evraklar/{id}", govde);
    public Task HavaleEtAsync(Guid id, Guid kullaniciId, string? not) => Gonder<JsonElement>($"api/evraklar/{id}/havale", new { kullaniciId, not });
    public Task EvrakKapatAsync(Guid id, string? not) => Gonder<JsonElement>($"api/evraklar/{id}/kapat", new { not });
    public Task EvrakYenidenAcAsync(Guid id) => Gonder<JsonElement>($"api/evraklar/{id}/yeniden-ac");
    public Task EvrakEkYukleAsync(Guid id, string dosyaYolu) => TaramaYukleAsync($"api/evraklar/{id}/ek", dosyaYolu);
    public Task<byte[]> EvrakEkiAsync(Guid ekId) => MedyaAsync($"api/evraklar/ek/{ekId}");
    public Task EvrakEkSilAsync(Guid ekId) => GonderAsync<bool>(HttpMethod.Delete, $"api/evraklar/ek/{ekId}");
    public Task<List<HavaleKisisi>> HavaleKisileriAsync() => Getir<List<HavaleKisisi>>("api/evraklar/havale-kisileri");

    public Task<KayanYaziAyari> KayanYaziAsync() => Getir<KayanYaziAyari>("api/ayarlar/kayan-yazi");
    public Task<KayanYaziAyari> KayanYaziKaydetAsync(string metin, bool aktif) =>
        GonderAsync<KayanYaziAyari>(HttpMethod.Put, "api/ayarlar/kayan-yazi", new { metin, aktif });

    /// <summary>Profil fotoğrafı yükler. kullaniciId boşsa kendi fotoğrafı.</summary>
    public async Task<KullaniciBilgi> FotoYukleAsync(Guid? kullaniciId, byte[] jpeg)
    {
        using var icerik = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(jpeg);
        dosya.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        icerik.Add(dosya, "dosya", "profil.jpg");
        var yol = kullaniciId is null ? "api/auth/ben/foto" : $"api/kullanicilar/{kullaniciId}/foto";
        HttpResponseMessage r;
        try { r = await _http.PostAsync(yol, icerik); }
        catch (HttpRequestException) { throw new ApiHatasi("Sunucuya ulaşılamadı."); }
        using (r)
        {
            if (!r.IsSuccessStatusCode) throw await HataOkuAsync(r);
            var k = (await r.Content.ReadFromJsonAsync<KullaniciBilgi>(Json))!;
            if (kullaniciId is null || kullaniciId == Ben?.Id) Ben = k;
            return k;
        }
    }

    public async Task<KullaniciBilgi> FotoSilAsync(Guid? kullaniciId)
    {
        var k = await GonderAsync<KullaniciBilgi>(HttpMethod.Delete, kullaniciId is null ? "api/auth/ben/foto" : $"api/kullanicilar/{kullaniciId}/foto");
        if (kullaniciId is null || kullaniciId == Ben?.Id) Ben = k;
        return k;
    }

    /// <summary>Profil fotoğrafını indirir; yoksa null.</summary>
    public async Task<byte[]?> FotoAsync(Guid kullaniciId)
    {
        using var r = await _http.GetAsync($"api/kullanicilar/{kullaniciId}/foto");
        if (r.StatusCode == HttpStatusCode.NotFound) return null;
        if (!r.IsSuccessStatusCode) throw await HataOkuAsync(r);
        return await r.Content.ReadAsByteArrayAsync();
    }

    /// <summary>Fotoğraf, imza veya videoyu indirir (yetkili istek).</summary>
    public async Task<byte[]> MedyaAsync(string adres)
    {
        var r = await _http.GetAsync(adres.TrimStart('/'));
        if (!r.IsSuccessStatusCode) throw await HataOkuAsync(r);
        return await r.Content.ReadAsByteArrayAsync();
    }
}
