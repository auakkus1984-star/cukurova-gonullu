namespace CukurovaGonullu.Masaustu.Models;

// Sunucudan gelen JSON'ların karşılıkları. Ekranda gösterilen Türkçe metinler "...Metni" özelliklerinde.

public static class Etiket
{
    public static string Durum(string? d) => d switch
    {
        "Atandi" => "Atandı",
        "Ustlenildi" => "Üstlenildi",
        "Basladi" => "Teslim ediliyor",
        "Tamamlandi" => "Tamamlandı",
        "Iptal" => "İptal",
        "Bekliyor" => "Bekliyor",
        "Onaylandi" => "Onaylandı",
        "Reddedildi" => "Reddedildi",
        "Acik" => "Açık",
        "Kapandi" => "Kapandı",
        "Geliyorum" => "Geliyor",
        "Yolda" => "Yolda",
        "Vardim" => "Vardı",
        "Gelemiyorum" => "Gelemiyor",
        "Taslak" => "Taslak",
        "ImzaBekliyor" => "İmzada",
        "Gonderildi" => "Gönderildi",
        "IzinVerildi" => "İzin verildi",
        "Kayitli" => "Kayıtlı",
        "Havalede" => "Havalede",
        "Cevaplandi" => "Cevaplandı",
        _ => d ?? ""
    };

    public static readonly System.Globalization.CultureInfo Tr = new("tr-TR");

    public static string Odeme(string? o) => o switch { "Havale" => "Havale / EFT", "KrediKarti" => "Kredi kartı", "Cek" => "Çek", _ => "Nakit" };

    public static string Ivedilik(string? i) => i switch { "Ivedi" => "İvedi", "CokIvedi" => "Çok ivedi", _ => "Normal" };

    public static string Rol(string? r) => r switch
    {
        "Admin" => "Yönetici",
        "Baskan" => "Başkan",
        "Sekreter" => "Sekreter",
        "DepoSorumlusu" => "Depo sorumlusu",
        "Sayman" => "Sayman",
        "SahaPersoneli" => "Saha personeli",
        _ => r ?? ""
    };

    public static string Tip(string? t) => t switch
    {
        "Daimi" => "Daimi",
        "Gonullu" => "Gönüllü",
        "DisPersonel" => "Dış personel",
        _ => t ?? ""
    };

    public static string Saat(DateTime? utc) => utc is null ? "" : utc.Value.ToLocalTime().ToString("HH:mm");
    public static string Tarih(DateTime? utc) => utc is null ? "" : utc.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
}

public class KullaniciBilgi
{
    public Guid Id { get; set; }
    public string KullaniciAdi { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string? Telefon { get; set; }
    public string? Eposta { get; set; }
    public string EpostaMetni => string.IsNullOrWhiteSpace(Eposta) ? "⚠ yok" : Eposta;
    public string Rol { get; set; } = "";
    public string? Unvan { get; set; }
    public string PersonelTipi { get; set; } = "";
    public bool Aktif { get; set; }
    public bool OnayBekliyor { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public string? KartNo { get; set; }
    public string? KanGrubu { get; set; }
    public bool SifreDegismeli { get; set; }
    public DateTime? SonGirisTarihi { get; set; }
    public bool FotoVar { get; set; }
    public DateTime? FotoTarihi { get; set; }

    public string RolMetni => Etiket.Rol(Rol);
    public string TipMetni => Etiket.Tip(PersonelTipi);
    public string AktifMetni => OnayBekliyor ? "Onay bekliyor" : Aktif ? "Aktif" : "Pasif";
    public string RolUnvanMetni => string.IsNullOrWhiteSpace(Unvan) || Unvan == RolMetni ? RolMetni : $"{RolMetni} · {Unvan}";
    public string SonGirisMetni => Etiket.Tarih(SonGirisTarihi);
    public bool YoneticiMi => Rol is "Admin" or "Baskan";
    public bool GorevYonetebilir => Rol is "Admin" or "Baskan" or "Sekreter";
    public bool MuhasebeGorebilir => Rol is "Admin" or "Baskan" or "Sekreter" or "Sayman";
    public bool SaymanMi => Rol == "Sayman";
}

public class GirisCevabi
{
    public string? Token { get; set; }
    public KullaniciBilgi? Kullanici { get; set; }
    public bool DogrulamaGerekli { get; set; }
    public Guid DogrulamaId { get; set; }
    public string? Eposta { get; set; }
    public string? Uyari { get; set; }
}

public record GirisSonucu(bool KodGerekli, Guid DogrulamaId, string? Eposta, string? Uyari);

// ---------- Pano ----------
public class PanoOzet
{
    public int AktifGonullu { get; set; }
    public int AyBasindanBeriGonullu { get; set; }
    public int BugunGorev { get; set; }
    public int BugunTamamlanan { get; set; }
    public int BuAyTeslimat { get; set; }
    public int KritikStok { get; set; }
    public int BekleyenBasvuru { get; set; }
}

public class PanoGorev
{
    public Guid Id { get; set; }
    public string GorevNo { get; set; } = "";
    public string Durum { get; set; } = "";
    public string Personel { get; set; } = "";
    public string? Mahalle { get; set; }
    public string? Ilce { get; set; }
    public string Ozet { get; set; } = "";
    public string DurumMetni => Etiket.Durum(Durum);
    public string Yer => string.Join(" / ", new[] { Mahalle, Ilce }.Where(x => !string.IsNullOrWhiteSpace(x)));
}

public class PanoTamamlanan
{
    public Guid Id { get; set; }
    public string GorevNo { get; set; } = "";
    public DateTime? TamamlanmaTarihi { get; set; }
    public string Personel { get; set; } = "";
    public string? Mahalle { get; set; }
    public string Ozet { get; set; } = "";
    public int FotoSayisi { get; set; }
    public int VideoSayisi { get; set; }
    public bool ImzaVar { get; set; }
    public bool KonumVar { get; set; }
    public string SaatMetni => Etiket.Saat(TamamlanmaTarihi);
    public string AltSatir => $"{Personel} · {Mahalle}";
    public string FotoMetni => $"{FotoSayisi} fotoğraf";
    public string VideoMetni => $"{VideoSayisi} video";
}

public class PanoUrun
{
    public Guid Id { get; set; }
    public string Ad { get; set; } = "";
    public string Birim { get; set; } = "";
    public decimal StokMiktari { get; set; }
    public decimal KritikSeviye { get; set; }
    public string MiktarMetni => $"{StokMiktari:0.##} {Birim}";
    public double Oran => KritikSeviye <= 0 ? 1 : Math.Clamp((double)(StokMiktari / KritikSeviye), 0.03, 1);
}

public class PanoBasvuru
{
    public Guid Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public List<string> Yetenekler { get; set; } = new();
    public string? Musaitlik { get; set; }
    public string Bas => string.Concat(AdSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpper(p[0])));
    public string AltSatir => string.Join(" · ", Yetenekler.Take(2).Append(Musaitlik ?? "").Where(x => x.Length > 0));
}

public class PanoVerisi
{
    public PanoOzet Ozet { get; set; } = new();
    public List<PanoGorev> CanliGorevler { get; set; } = new();
    public List<PanoTamamlanan> SonTamamlananlar { get; set; } = new();
    public List<PanoUrun> KritikUrunler { get; set; } = new();
    public List<PanoBasvuru> BekleyenBasvurular { get; set; } = new();
}

// ---------- Gönüllü başvuruları ----------
public class Basvuru
{
    public Guid Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string TcKimlikNo { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string? Eposta { get; set; }
    public DateOnly? DogumTarihi { get; set; }
    public string? KanGrubu { get; set; }
    public string? Meslek { get; set; }
    public List<string> Yetenekler { get; set; } = new();
    public string? Musaitlik { get; set; }
    public string? Ilce { get; set; }
    public string? Mahalle { get; set; }
    public string BasvuruTipi { get; set; } = "";
    public string Durum { get; set; } = "";
    public string? IncelemeNotu { get; set; }
    public DateTime BasvuruTarihi { get; set; }

    public string DurumMetni => Etiket.Durum(Durum);
    public string TipMetni => Etiket.Tip(BasvuruTipi);
    public string YeteneklerMetni => string.Join(", ", Yetenekler);
    public string TarihMetni => Etiket.Tarih(BasvuruTarihi);
    public string Yer => string.Join(" / ", new[] { Mahalle, Ilce }.Where(x => !string.IsNullOrWhiteSpace(x)));
    public bool Bekliyor => Durum == "Bekliyor";
}

public class OnayCevabi
{
    public string KullaniciAdi { get; set; } = "";
    public string GeciciSifre { get; set; } = "";
    public string KartNo { get; set; } = "";
}

// ---------- Haneler ----------
public class Hane
{
    public Guid Id { get; set; }
    public string DosyaNo { get; set; } = "";
    public string BasvuranAdSoyad { get; set; } = "";
    public string? Telefon { get; set; }
    public string Adres { get; set; } = "";
    public string? Mahalle { get; set; }
    public string? Ilce { get; set; }
    public int KisiSayisi { get; set; } = 1;
    public string? Notlar { get; set; }
    public double? Enlem { get; set; }
    public double? Boylam { get; set; }
    public bool Aktif { get; set; } = true;
    public string Yer => string.Join(" / ", new[] { Mahalle, Ilce }.Where(x => !string.IsNullOrWhiteSpace(x)));
    public string Gorunen => $"{DosyaNo} · {BasvuranAdSoyad} · {Yer}";
}

public class MukerrerKayit
{
    public Guid Id { get; set; }
    public int Sira { get; set; }
    public string Durum { get; set; } = "";
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? TamamlanmaTarihi { get; set; }
    public List<string> Kalemler { get; set; } = new();
    public string Metin => $"GT-{Sira} · {Etiket.Durum(Durum)} · {Etiket.Tarih(TamamlanmaTarihi ?? OlusturmaTarihi)} · {string.Join(", ", Kalemler)}";
}

// ---------- Depo ----------
public class Urun
{
    public Guid Id { get; set; }
    public string Ad { get; set; } = "";
    public string Birim { get; set; } = "adet";
    public string? Barkod { get; set; }
    public decimal StokMiktari { get; set; }
    public decimal KritikSeviye { get; set; }
    public DateOnly? SonKullanmaTarihi { get; set; }
    public bool Aktif { get; set; } = true;
    public bool KritikMi => StokMiktari <= KritikSeviye;
    public string StokMetni => $"{StokMiktari:0.##} {Birim}";
    public string KritikMetni => $"{KritikSeviye:0.##} {Birim}";
    public string SktMetni => SonKullanmaTarihi?.ToString("dd.MM.yyyy") ?? "";
    public string DurumMetni => KritikMi ? "Kritik" : "Yeterli";
}

public class StokHareketi
{
    public Guid Id { get; set; }
    public decimal Miktar { get; set; }
    public string Tip { get; set; } = "";
    public string? Aciklama { get; set; }
    public string? Bagisci { get; set; }
    public DateTime Tarih { get; set; }
    public string TarihMetni => Etiket.Tarih(Tarih);
    public string AciklamaMetni => string.Join(" · ", new[] { Bagisci is null ? null : "Bağışçı: " + Bagisci, Aciklama }.Where(x => !string.IsNullOrWhiteSpace(x)));
    public string MiktarMetni => Miktar > 0 ? $"+{Miktar:0.##}" : $"{Miktar:0.##}";
    public string TipMetni => Tip switch { "Giris" => "Giriş", "Cikis" => "Çıkış", "Sayim" => "Sayım", _ => Tip };
}

// ---------- Görevler ----------
public class SahaPersoneli
{
    public Guid Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? Telefon { get; set; }
    public string PersonelTipi { get; set; } = "";
    public int AcikGorev { get; set; }
    public string Bilgi => $"{Etiket.Tip(PersonelTipi)} · {(AcikGorev == 0 ? "müsait" : $"{AcikGorev} açık görev")}";
}

public class GorevKalem
{
    public Guid Id { get; set; }
    public Guid UrunId { get; set; }
    public string Ad { get; set; } = "";
    public string Birim { get; set; } = "";
    public decimal Miktar { get; set; }
    public bool TeslimEdildi { get; set; } = true;
    public string Metin => $"{Ad} × {Miktar:0.##} {Birim}{(TeslimEdildi ? "" : " (teslim edilmedi)")}";
}

public class GorevHaneOzet
{
    public Guid Id { get; set; }
    public string DosyaNo { get; set; } = "";
    public string Adres { get; set; } = "";
    public string? Mahalle { get; set; }
    public string? Ilce { get; set; }
    public string? Telefon { get; set; }
}

public class KisiOzet
{
    public Guid Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? Telefon { get; set; }
}

public class GorevSatiri
{
    public Guid Id { get; set; }
    public string GorevNo { get; set; } = "";
    public string Durum { get; set; } = "";
    public string? Not { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? TamamlanmaTarihi { get; set; }
    public GorevHaneOzet Hane { get; set; } = new();
    public KisiOzet Personel { get; set; } = new();
    public List<GorevKalem> Kalemler { get; set; } = new();
    public int FotoSayisi { get; set; }
    public int VideoSayisi { get; set; }
    public bool ImzaVar { get; set; }

    public string DurumMetni => Etiket.Durum(Durum);
    public string KalemOzet => string.Join(", ", Kalemler.Select(k => $"{k.Ad} ×{k.Miktar:0.##}"));
    public string Yer => string.Join(" / ", new[] { Hane.Mahalle, Hane.Ilce }.Where(x => !string.IsNullOrWhiteSpace(x)));
    public string TarihMetni => Etiket.Tarih(TamamlanmaTarihi ?? OlusturmaTarihi);
    public string KanitMetni => Durum == "Tamamlandi" ? $"İmza {(ImzaVar ? "✓" : "✗")} · {FotoSayisi} foto · {VideoSayisi} video" : "";
}

public class TeslimBilgi
{
    public string? TeslimAlanAdSoyad { get; set; }
    public bool TeslimKvkkOnay { get; set; }
    public double? TeslimEnlem { get; set; }
    public double? TeslimBoylam { get; set; }
    public double? TeslimKonumHassasiyetMetre { get; set; }
    public DateTime? TeslimCihazSaati { get; set; }
}

public class Medya
{
    public Guid Id { get; set; }
    public string Tip { get; set; } = "";
    public string IcerikTipi { get; set; } = "";
    public long Boyut { get; set; }
    public DateTime? CekimTarihi { get; set; }
    public string Adres { get; set; } = "";
}

public class GorevDetay
{
    public Guid Id { get; set; }
    public string GorevNo { get; set; } = "";
    public string Durum { get; set; } = "";
    public string? Not { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? UstlenmeTarihi { get; set; }
    public DateTime? BaslamaTarihi { get; set; }
    public DateTime? TamamlanmaTarihi { get; set; }
    public string? IptalNedeni { get; set; }
    public Hane Hane { get; set; } = new();
    public KisiOzet Personel { get; set; } = new();
    public List<GorevKalem> Kalemler { get; set; } = new();
    public TeslimBilgi? Teslim { get; set; }
    public List<Medya> Medyalar { get; set; } = new();
}

public class GorevOlusturCevabi
{
    public Guid Id { get; set; }
    public string GorevNo { get; set; } = "";
    public List<MukerrerKayit> MukerrerUyari { get; set; } = new();
}

// ---------- Çağrılar (kan bağışı, afet) ----------
public class CagriOzet
{
    public Guid Id { get; set; }
    public string Tip { get; set; } = "";
    public string Baslik { get; set; } = "";
    public string? Aciklama { get; set; }
    public string? AlanKanGrubu { get; set; }
    public List<string> UygunKanGruplari { get; set; } = new();
    public string? Yer { get; set; }
    public double? Enlem { get; set; }
    public double? Boylam { get; set; }
    public string Durum { get; set; } = "";
    public int HedefSayisi { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? KapanisTarihi { get; set; }
    public int Geliyor { get; set; }
    public int Vardi { get; set; }
    public int Gelemiyor { get; set; }

    public bool KanMi => Tip == "KanBagisi";
    public string TipMetni => KanMi ? $"Kan bağışı · {AlanKanGrubu}" : "Afet / acil toplanma";
    public string DurumMetni => Etiket.Durum(Durum);
    public string TarihMetni => Etiket.Tarih(OlusturmaTarihi);
    public string YanitOzet => $"{Geliyor} geliyor · {Vardi} vardı · {Gelemiyor} gelemiyor · {HedefSayisi} kişiye gitti";
}

public class CagriYanitSatiri
{
    public Guid Id { get; set; }
    public string Durum { get; set; } = "";
    public string? Not { get; set; }
    public double? Enlem { get; set; }
    public double? Boylam { get; set; }
    public DateTime Tarih { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? Telefon { get; set; }
    public string? KanGrubu { get; set; }
    public string DurumMetni => Etiket.Durum(Durum);
    public string SaatMetni => Etiket.Tarih(Tarih);
    public bool KonumVar => Enlem is not null && Boylam is not null;
}

public class CagriDetay
{
    public CagriOzet Cagri { get; set; } = new();
    public List<CagriYanitSatiri> Yanitlar { get; set; } = new();
}

public class CagriAcCevabi
{
    public Guid Id { get; set; }
    public int HedefSayisi { get; set; }
    public List<string> UygunKanGruplari { get; set; } = new();
}

// ---------- Bağışçılar ----------
public class Bagisci
{
    public Guid Id { get; set; }
    public string Ad { get; set; } = "";
    public bool KurumMu { get; set; }
    public string? Telefon { get; set; }
    public string? Eposta { get; set; }
    public string? Notlar { get; set; }
    public bool Aktif { get; set; } = true;
    public int BagisSayisi { get; set; }
    public DateTime? SonBagis { get; set; }
    public string TipMetni => KurumMu ? "Kurum" : "Kişi";
    public string SonBagisMetni => SonBagis is null ? "—" : SonBagis.Value.ToLocalTime().ToString("dd.MM.yyyy");
    public override string ToString() => Ad;
}

public class BagisSatiri
{
    public Guid UrunId { get; set; }
    public string Urun { get; set; } = "";
    public string Birim { get; set; } = "";
    public decimal Miktar { get; set; }
    public DateTime Tarih { get; set; }
    public string? Aciklama { get; set; }
    public string Metin => $"{Tarih.ToLocalTime():dd.MM.yyyy} · {Urun} {Miktar:0.##} {Birim}";
}

public class EtkiSatiri
{
    public string Urun { get; set; } = "";
    public string Birim { get; set; } = "";
    public decimal Bagislanan { get; set; }
    public decimal DagitilanToplam { get; set; }
    public int HaneSayisi { get; set; }
    public string Metin => $"{Urun}: {Bagislanan:0.##} {Birim} bağışlandı · bu dönemde {HaneSayisi} haneye ulaştı";
}

public class BagisciEtki
{
    public Bagisci Bagisci { get; set; } = new();
    public List<BagisSatiri> Bagislar { get; set; } = new();
    public List<EtkiSatiri> Etki { get; set; } = new();
    public int ToplamHane { get; set; }
    public string Mesaj { get; set; } = "";
}

// ---------- Aylık şeffaflık raporu ----------
public class RaporUrun
{
    public string Ad { get; set; } = "";
    public string Birim { get; set; } = "";
    public decimal Miktar { get; set; }
    public string MiktarMetni => $"{Miktar:0.##} {Birim}";
}

public class RaporMahalle
{
    public string Mahalle { get; set; } = "";
    public int HaneSayisi { get; set; }
}

public class AylikRapor
{
    public string Donem { get; set; } = "";
    public int TeslimatSayisi { get; set; }
    public int HaneSayisi { get; set; }
    public int UlasilanKisi { get; set; }
    public int GorevAlanPersonel { get; set; }
    public double SahaSaati { get; set; }
    public double OrtalamaTeslimSaat { get; set; }
    public int AktifGonullu { get; set; }
    public int YeniGonullu { get; set; }
    public int BagisGirisSayisi { get; set; }
    public int BagisciSayisi { get; set; }
    public int KanCagrisi { get; set; }
    public int AfetCagrisi { get; set; }
    public int CagriyaGelen { get; set; }
    public List<RaporUrun> Urunler { get; set; } = new();
    public List<RaporMahalle> Mahalleler { get; set; } = new();
}

// ---------- Üyeler, toplantılar, hazırun ----------
public static class Toplanti_
{
    public static readonly (string Kod, string Ad)[] Turler =
    [
        ("YonetimKurulu", "Yönetim Kurulu"), ("GenelKurul", "Genel Kurul"), ("Gonullu", "Gönüllü Toplantısı"), ("DivanDenetim", "Divan / Denetim Kurulu")
    ];
    public static string Ad(string kod) => Turler.FirstOrDefault(t => t.Kod == kod).Ad ?? kod;
}

public class Uye
{
    public Guid Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? UyeNo { get; set; }
    public string? Unvan { get; set; }
    public List<string> Kurullar { get; set; } = new();
    public string? Telefon { get; set; }
    public string? Eposta { get; set; }
    public bool Aktif { get; set; } = true;
    public string KurullarMetni => string.Join(", ", Kurullar.Select(Toplanti_.Ad));

    // Üye giriş bildirgesi
    public string? TcKimlikNo { get; set; }
    public string? BabaAdi { get; set; }
    public string? AnaAdi { get; set; }
    public string? DogumYeri { get; set; }
    public DateOnly? DogumTarihi { get; set; }
    public string? Cinsiyet { get; set; }
    public string? MedeniHal { get; set; }
    public string? KanGrubu { get; set; }
    public string? NufusIl { get; set; }
    public string? NufusIlce { get; set; }
    public string? NufusMahalleKoy { get; set; }
    public string? CiltNo { get; set; }
    public string? AileSiraNo { get; set; }
    public string? SiraNo { get; set; }
    public string? Meslek { get; set; }
    public string? OgrenimDurumu { get; set; }
    public string? IsYeri { get; set; }
    public string? IkametAdresi { get; set; }
    public string? IsAdresi { get; set; }
    public string? TavsiyeEden1 { get; set; }
    public string? TavsiyeEden2 { get; set; }
    public bool EngelBeyani { get; set; }
    public bool KvkkOnay { get; set; }
    public DateOnly? BasvuruTarihi { get; set; }
    public DateOnly? KararTarihi { get; set; }
    public string? KararNo { get; set; }
    public DateOnly? AyrilmaTarihi { get; set; }
    public string? AyrilmaNedeni { get; set; }
    public string? Notlar { get; set; }
    public bool FotoVar { get; set; }

    public string UyelikMetni => AyrilmaTarihi is { } a ? $"Ayrıldı {a:dd.MM.yyyy}"
        : KararTarihi is { } k ? $"{k:dd.MM.yyyy}" + (KararNo is null ? "" : $" · {KararNo}") : "Karar bekliyor";
}

public class ToplantiOzet
{
    public Guid Id { get; set; }
    public string Tur { get; set; } = "";
    public bool Olaganustu { get; set; }
    public string SiraNo { get; set; } = "";
    public DateTime Tarih { get; set; }
    public string Yer { get; set; } = "";
    public int KatilimciSayisi { get; set; }
    public int KatilanSayisi { get; set; }
    public bool TaramaVar { get; set; }
    public string TurMetni => Toplanti_.Ad(Tur);
    public string OlaganMetni => Olaganustu ? "Olağanüstü" : "Olağan";
    public string TarihMetni => Etiket.Tarih(Tarih);
    public string KatilimMetni => $"{KatilanSayisi} / {KatilimciSayisi}";
    public string TaramaMetni => TaramaVar ? "İmzalı ✓" : "—";
}

public class Katilimci : System.ComponentModel.INotifyPropertyChanged
{
    private bool? _katildi;
    public Guid Id { get; set; }
    public int Sira { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? Unvan { get; set; }
    public Guid? UyeId { get; set; }
    public Guid? KullaniciId { get; set; }
    public bool? Katildi
    {
        get => _katildi;
        set { _katildi = value; PropertyChanged?.Invoke(this, new(nameof(Katildi))); }
    }
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
}

public class ToplantiDetay
{
    public Guid Id { get; set; }
    public string Tur { get; set; } = "";
    public bool Olaganustu { get; set; }
    public string SiraNo { get; set; } = "";
    public DateTime Tarih { get; set; }
    public string Yer { get; set; } = "";
    public List<string> Gundem { get; set; } = new();
    public string? Notlar { get; set; }
    public List<Katilimci> Katilimcilar { get; set; } = new();
    public string TurMetni => Toplanti_.Ad(Tur);
    public string Baslik => $"{TurMetni} {(Olaganustu ? "Olağanüstü" : "Olağan")} Toplantısı";
}

public class ToplantiCevabi
{
    public ToplantiDetay Toplanti { get; set; } = new();
    public bool TaramaVar { get; set; }
}

// ---------- Resmî yazılar ----------
public static class Yazi_
{
    public static readonly (string Kod, string Ad)[] Turler =
    [
        ("Stant", "Stant / kermes izni"), ("KanKampanyasi", "Kan bağışı kampanyası"), ("OzelGun", "Özel gün etkinliği"),
        ("YardimDagitim", "Yardım dağıtımı / toplama"), ("Diger", "Diğer")
    ];
    public static readonly (string Kod, string Ad)[] Durumlar =
    [
        ("Taslak", "Taslak"), ("ImzaBekliyor", "İmzada"), ("Gonderildi", "Gönderildi"), ("IzinVerildi", "İzin verildi"), ("Reddedildi", "Reddedildi")
    ];
    public static readonly string[] Muhataplar =
    [
        "ADANA VALİLİĞİNE", "ÇUKUROVA KAYMAKAMLIĞINA", "SEYHAN KAYMAKAMLIĞINA", "YÜREĞİR KAYMAKAMLIĞINA", "SARIÇAM KAYMAKAMLIĞINA",
        "ÇUKUROVA BELEDİYE BAŞKANLIĞINA", "ADANA BÜYÜKŞEHİR BELEDİYE BAŞKANLIĞINA", "ADANA İL EMNİYET MÜDÜRLÜĞÜNE"
    ];
    public static string Ad(string kod) => Turler.FirstOrDefault(t => t.Kod == kod).Ad ?? kod;
}

public class ResmiYazi
{
    public Guid Id { get; set; }
    public string SayiNo { get; set; } = "";
    public string Tur { get; set; } = "";
    public string Muhatap { get; set; } = "";
    public string Konu { get; set; } = "";
    public string Metin { get; set; } = "";
    public string? Ekler { get; set; }
    public DateOnly? EtkinlikBaslangic { get; set; }
    public DateOnly? EtkinlikBitis { get; set; }
    public string? Saat { get; set; }
    public string? Yer { get; set; }
    public string ImzaAdSoyad { get; set; } = "";
    public string ImzaUnvan { get; set; } = "";
    public string Durum { get; set; } = "";
    public bool OtomatikHazirlandi { get; set; }
    public string? Notlar { get; set; }
    public DateTime YaziTarihi { get; set; }
    public bool TaramaVar { get; set; }
    public string? TaramaTipi { get; set; }

    public string TurMetni => Yazi_.Ad(Tur);
    public string DurumMetni => Etiket.Durum(Durum);
    public string EtkinlikMetni => EtkinlikBaslangic is null ? "" :
        EtkinlikBitis is null || EtkinlikBitis == EtkinlikBaslangic ? $"{EtkinlikBaslangic:dd.MM.yyyy}" : $"{EtkinlikBaslangic:dd.MM} - {EtkinlikBitis:dd.MM.yyyy}";
    public string OtoMetni => OtomatikHazirlandi ? "Otomatik" : "";
}

public class OzelGun
{
    public Guid Id { get; set; }
    public string Ad { get; set; } = "";
    public int Ay { get; set; }
    public int Gun { get; set; }
    public int SureGun { get; set; } = 1;
    public int? Yil { get; set; }
    public int KacGunOnce { get; set; } = 21;
    public string Muhatap { get; set; } = "";
    public string Etkinlik { get; set; } = "";
    public string? Yer { get; set; }
    public bool Aktif { get; set; } = true;
}

public class OzelGunSatiri
{
    public OzelGun Gun { get; set; } = new();
    public DateOnly? Siradaki { get; set; }
    public string Ad => Gun.Ad;
    public string TarihMetni => Siradaki is null ? "—" : Siradaki.Value.ToString("d MMMM yyyy", new System.Globalization.CultureInfo("tr-TR"));
    public int? KalanGun => Siradaki is null ? null : Siradaki.Value.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber;
    public string KalanMetni => KalanGun switch { null => "", 0 => "bugün", < 0 => "sürüyor", var k => $"{k} gün kaldı" };
    public string HatirlatmaMetni => $"{Gun.KacGunOnce} gün önce taslak · {Gun.Muhatap}";
}

public class KayanYaziAyari
{
    public string Metin { get; set; } = "";
    public bool Aktif { get; set; }
}

// ---------------- Gelen-giden evrak ----------------
public class EvrakOzet
{
    public Guid Id { get; set; }
    public string KayitNo { get; set; } = "";
    public string Yon { get; set; } = "";
    public DateTime KayitTarihi { get; set; }
    public DateOnly? BelgeTarihi { get; set; }
    public string? BelgeSayisi { get; set; }
    public string Kurum { get; set; } = "";
    public string Konu { get; set; } = "";
    public string Ivedilik { get; set; } = "Normal";
    public bool Gizli { get; set; }
    public bool CevapGerekli { get; set; }
    public DateOnly? SonCevapTarihi { get; set; }
    public string Durum { get; set; } = "";
    public string? HavaleEdilen { get; set; }
    public string? DosyaKodu { get; set; }
    public int EkSayisi { get; set; }
    public bool Geciken { get; set; }

    public string YonMetni => Yon == "Gelen" ? "↘ Gelen" : "↗ Giden";
    public string TarihMetni => KayitTarihi.ToLocalTime().ToString("dd.MM.yyyy");
    public string DurumMetni => Etiket.Durum(Durum);
    public string IvedilikMetni => Etiket.Ivedilik(Ivedilik);
    public string SonCevapMetni => !CevapGerekli ? "" : (Geciken ? "⚠ " : "") + SonCevapTarihi?.ToString("dd.MM.yyyy");
    public string EkMetni => EkSayisi > 0 ? $"📎 {EkSayisi}" : "";
    public string BelgeMetni => string.Join(" · ", new[] { BelgeTarihi?.ToString("dd.MM.yyyy"), BelgeSayisi }.Where(x => !string.IsNullOrEmpty(x)));
}

public class EvrakEkiBilgi
{
    public Guid Id { get; set; }
    public string Ad { get; set; } = "";
    public string IcerikTipi { get; set; } = "";
    public long Boyut { get; set; }
    public DateTime YuklemeTarihi { get; set; }
    public string Metin => $"{Ad}  ({Boyut / 1024.0:0} KB · {YuklemeTarihi.ToLocalTime():dd.MM.yyyy})";
}

public class EvrakBilgi
{
    public Guid Id { get; set; }
    public string KayitNo { get; set; } = "";
    public string Yon { get; set; } = "Gelen";
    public DateTime KayitTarihi { get; set; }
    public DateOnly? BelgeTarihi { get; set; }
    public string? BelgeSayisi { get; set; }
    public string Kurum { get; set; } = "";
    public string Konu { get; set; } = "";
    public string? Ozet { get; set; }
    public string? DosyaKodu { get; set; }
    public string? TeslimSekli { get; set; }
    public string Ivedilik { get; set; } = "Normal";
    public bool Gizli { get; set; }
    public bool CevapGerekli { get; set; }
    public DateOnly? SonCevapTarihi { get; set; }
    public string Durum { get; set; } = "Kayitli";
    public Guid? HavaleEdilenId { get; set; }
    public string? HavaleEdilen { get; set; }
    public string? HavaleNotu { get; set; }
    public DateTime? HavaleTarihi { get; set; }
    public Guid? IlgiliEvrakId { get; set; }
    public Guid? ResmiYaziId { get; set; }
    public string? KapanisNotu { get; set; }
    public List<EvrakEkiBilgi> Ekler { get; set; } = new();
}

public class EvrakBaglanti
{
    public Guid Id { get; set; }
    public string KayitNo { get; set; } = "";
    public string Konu { get; set; } = "";
    public string Kurum { get; set; } = "";
    public string Metin => $"{KayitNo} · {Kurum} · {Konu}";
}

public class EvrakDetay
{
    public EvrakBilgi Evrak { get; set; } = new();
    public EvrakBaglanti? Ilgili { get; set; }
    public List<EvrakBaglanti> Cevaplar { get; set; } = new();
}

public class HavaleKisisi
{
    public Guid Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string Rol { get; set; } = "";
    public string? Unvan { get; set; }
    public string Metin => $"{AdSoyad} · {(string.IsNullOrWhiteSpace(Unvan) ? Etiket.Rol(Rol) : Unvan)}";
}

public class EvrakSayilari
{
    public int BanaHavale { get; set; }
    public int CevapBekleyen { get; set; }
    public int Geciken { get; set; }
    public int SuresiYaklasan { get; set; }
    public int BuYilGelen { get; set; }
    public int BuYilGiden { get; set; }
}

// ======================= Muhasebe =======================
public static class Para
{
    public static string Yaz(decimal t) => t.ToString("#,##0.00", Etiket.Tr) + " ₺";

    /// <summary>"1.234,56", "1234.56", "1 234,5 ₺" gibi yazımları çözer.</summary>
    public static bool Coz(string? metin, out decimal tutar)
    {
        var m = (metin ?? "").Replace("₺", "").Replace("TL", "").Replace("tl", "").Replace(" ", "").Replace("\u00a0", "").Trim();
        var eksi = m.StartsWith('-') || (m.StartsWith('(') && m.EndsWith(')'));
        m = m.Trim('-', '+', '(', ')');
        var nokta = m.LastIndexOf('.');
        var virgul = m.LastIndexOf(',');
        if (nokta >= 0 && virgul >= 0)
            m = nokta > virgul ? m.Replace(",", "") : m.Replace(".", "").Replace(',', '.');
        else if (virgul >= 0)
            m = m.Count(c => c == ',') > 1 ? m.Replace(",", "") : m.Replace(',', '.');
        else if (nokta >= 0 && (m.Count(c => c == '.') > 1 || m.Length - nokta - 1 == 3))
            m = m.Replace(".", "");
        var ok = decimal.TryParse(m, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out tutar);
        if (ok && eksi) tutar = -tutar;
        return ok;
    }

    private static readonly string[] Birler = { "", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz" };
    private static readonly string[] Onlar = { "", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan" };

    private static string Uclu(int n)
    {
        var y = n / 100; var o = n / 10 % 10; var b = n % 10;
        return (y == 0 ? "" : (y == 1 ? "" : Birler[y]) + "yüz") + Onlar[o] + Birler[b];
    }

    /// <summary>Makbuz için tutarı yazıyla: "bin iki yüz elli Türk lirası kırk kuruş".</summary>
    public static string YaziIle(decimal tutar)
    {
        tutar = Math.Round(Math.Abs(tutar), 2);
        var lira = (long)Math.Floor(tutar);
        var kurus = (int)Math.Round((tutar - lira) * 100);
        string Sayi(long n)
        {
            if (n == 0) return "sıfır";
            string[] basamak = { "", "bin", "milyon", "milyar", "trilyon" };
            var parcalar = new List<string>();
            for (var i = 0; n > 0; i++, n /= 1000)
            {
                var u = (int)(n % 1000);
                if (u == 0) continue;
                parcalar.Insert(0, (i == 1 && u == 1 ? "" : Uclu(u)) + basamak[i]);
            }
            return string.Join("", parcalar);
        }
        var metin = Sayi(lira) + " Türk lirası";
        if (kurus > 0) metin += " " + Sayi(kurus) + " kuruş";
        return metin;
    }
}

public class MaliHesapBilgi
{
    public Guid Id { get; set; }
    public string Ad { get; set; } = "";
    public string Tur { get; set; } = "Kasa";
    public string? BankaAdi { get; set; }
    public string? Iban { get; set; }
    public decimal AcilisBakiyesi { get; set; }
    public DateOnly AcilisTarihi { get; set; }
    public bool Aktif { get; set; } = true;
    public decimal Bakiye { get; set; }
    public string TurMetni => Tur == "Banka" ? "Banka" : "Kasa";
    public string BakiyeMetni => Para.Yaz(Bakiye);
    public string AcilisMetni => $"{Para.Yaz(AcilisBakiyesi)} · {AcilisTarihi:dd.MM.yyyy}";
    public string Metin => string.IsNullOrEmpty(Tur) ? Ad : $"{Ad} ({TurMetni})";
    public string Ayrinti => Tur == "Banka" ? $"{BankaAdi} {Iban}".Trim() : "Nakit";
    public string AktifMetni => Aktif ? "" : "Pasif";
}

public class MaliKategoriBilgi
{
    public Guid Id { get; set; }
    public string Ad { get; set; } = "";
    public string Tur { get; set; } = "Gider";
    public bool Aktif { get; set; } = true;
    public string TurMetni => Tur == "Gelir" ? "Gelir" : "Gider";
    public string AktifMetni => Aktif ? "" : "Pasif";
}

public class MaliKayitBilgi
{
    public Guid Id { get; set; }
    public DateOnly Tarih { get; set; }
    public string Tur { get; set; } = "";
    public Guid HesapId { get; set; }
    public string Hesap { get; set; } = "";
    public Guid? KarsiHesapId { get; set; }
    public string? KarsiHesap { get; set; }
    public Guid? KategoriId { get; set; }
    public string? Kategori { get; set; }
    public decimal Tutar { get; set; }
    public string Aciklama { get; set; } = "";
    public string? BelgeNo { get; set; }
    public string? KarsiTaraf { get; set; }
    public Guid? BagisciId { get; set; }
    public Guid? UyeId { get; set; }
    public Guid? MakbuzId { get; set; }
    public Guid? AidatId { get; set; }
    public bool Onayli { get; set; }
    public DateTime? OnayTarihi { get; set; }
    public bool Iptal { get; set; }
    public string? IptalNedeni { get; set; }
    public bool BelgeVar { get; set; }
    public bool Otomatik { get; set; }

    public string TarihMetni => Tarih.ToString("dd.MM.yyyy");
    public string HesapMetni => Tur == "Virman" ? $"{Hesap} → {KarsiHesap}" : Hesap;
    public string KalemMetni => Tur == "Virman" ? "Virman (hesaplar arası)" : Kategori ?? "⚠ Sınıflandırılmamış";
    public string GirisMetni => Tur == "Gelir" ? Para.Yaz(Tutar) : "";
    public string CikisMetni => Tur == "Gider" ? Para.Yaz(Tutar) : Tur == "Virman" ? "↔ " + Para.Yaz(Tutar) : "";
    public string OnayMetni => Iptal ? "İptal" : Onayli ? "✓ Onaylı" : "Onay bekliyor";
    public string BelgeMetni => (BelgeVar ? "📎 " : "") + (BelgeNo ?? "");
    public string Durum => Iptal ? "Iptal" : Onayli ? "Onaylandi" : "Bekliyor";
}

public class MakbuzBilgi
{
    public Guid Id { get; set; }
    public string MakbuzNo { get; set; } = "";
    public int Yil { get; set; }
    public DateOnly Tarih { get; set; }
    public string BagisciAdi { get; set; } = "";
    public string? KimlikNo { get; set; }
    public string? Adres { get; set; }
    public string? Telefon { get; set; }
    public decimal Tutar { get; set; }
    public string OdemeSekli { get; set; } = "Nakit";
    public string? Aciklama { get; set; }
    public Guid HesapId { get; set; }
    public bool Iptal { get; set; }
    public string? IptalNedeni { get; set; }
    public string TarihMetni => Tarih.ToString("dd.MM.yyyy");
    public string TutarMetni => Para.Yaz(Tutar);
    public string OdemeMetni => Etiket.Odeme(OdemeSekli);
    public string Durum => Iptal ? "Iptal" : "Tamamlandi";
    public string DurumMetni => Iptal ? "İptal" : "Geçerli";
}

public class AidatOdeme
{
    public Guid Id { get; set; }
    public decimal Tutar { get; set; }
    public DateOnly OdemeTarihi { get; set; }
    public string OdemeSekli { get; set; } = "";
}

public class AidatUye
{
    public Guid UyeId { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? UyeNo { get; set; }
    public string? Telefon { get; set; }
    public decimal Odenen { get; set; }
    public decimal Kalan { get; set; }
    public DateOnly? SonOdeme { get; set; }
    public List<AidatOdeme> Odemeler { get; set; } = new();
    public string OdenenMetni => Odenen > 0 ? Para.Yaz(Odenen) : "";
    public string KalanMetni => Kalan > 0 ? Para.Yaz(Kalan) : "";
    public string SonOdemeMetni => SonOdeme?.ToString("dd.MM.yyyy") ?? "";
    public string Durum => Kalan <= 0 && Odenen > 0 ? "Tamamlandi" : Odenen > 0 ? "Ustlenildi" : "Bekliyor";
    public string DurumMetni => Kalan <= 0 && Odenen > 0 ? "Ödendi" : Odenen > 0 ? "Kısmi" : "Ödenmedi";
}

public class AidatListesi
{
    public int Yil { get; set; }
    public decimal Tutar { get; set; }
    public List<AidatUye> Uyeler { get; set; } = new();
    public decimal ToplamTahsil { get; set; }
    public decimal Beklenen { get; set; }
}

public class MuhasebeOzet
{
    public List<MaliHesapBilgi> Hesaplar { get; set; } = new();
    public decimal ToplamBakiye { get; set; }
    public decimal BuAyGelir { get; set; }
    public decimal BuAyGider { get; set; }
    public int OnayBekleyen { get; set; }
    public int KategorisizKayit { get; set; }
    public int BuYilMakbuz { get; set; }
}

public class RaporKalem
{
    public string Kalem { get; set; } = "";
    public decimal Tutar { get; set; }
    public int Adet { get; set; }
    public string TutarMetni => Para.Yaz(Tutar);
}

public class RaporAy
{
    public string Ay { get; set; } = "";
    public decimal Gelir { get; set; }
    public decimal Gider { get; set; }
    public string AyMetni => DateTime.TryParse(Ay + "-01", out var t) ? t.ToString("MMMM yyyy", Etiket.Tr) : Ay;
    public string GelirMetni => Para.Yaz(Gelir);
    public string GiderMetni => Para.Yaz(Gider);
    public string FarkMetni => Para.Yaz(Gelir - Gider);
}

public class RaporHesap
{
    public Guid Id { get; set; }
    public string Ad { get; set; } = "";
    public string Tur { get; set; } = "";
    public decimal Acilis { get; set; }
    public decimal Kapanis { get; set; }
    public string AcilisMetni => Para.Yaz(Acilis);
    public string KapanisMetni => Para.Yaz(Kapanis);
}

public class MaliRapor
{
    public DateOnly Baslangic { get; set; }
    public DateOnly Bitis { get; set; }
    public decimal ToplamGelir { get; set; }
    public decimal ToplamGider { get; set; }
    public List<RaporKalem> Gelirler { get; set; } = new();
    public List<RaporKalem> Giderler { get; set; } = new();
    public List<RaporAy> Aylik { get; set; } = new();
    public List<RaporHesap> Hesaplar { get; set; } = new();
    public int OnaysizKayit { get; set; }
}

public class BagisciKisa
{
    public Guid Id { get; set; }
    public string Ad { get; set; } = "";
    public bool KurumMu { get; set; }
    public string? Telefon { get; set; }
    public override string ToString() => Ad;
}

public class UyeKisa
{
    public Guid Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public override string ToString() => AdSoyad;
}

public class SeriNoktasi
{
    public string Etiket { get; set; } = "";
    public DateOnly Baslangic { get; set; }
    public DateOnly Bitis { get; set; }
    public decimal Gelir { get; set; }
    public decimal Gider { get; set; }
    public string DonemMetni => Baslangic.Year == Bitis.Year && Baslangic.Month == 1 && Bitis.Month == 12 && Bitis.Day == 31
        ? Baslangic.Year.ToString() : $"{Baslangic:dd.MM.yyyy} – {Bitis:dd.MM.yyyy}";
    public string GelirMetni => Para.Yaz(Gelir);
    public string GiderMetni => Para.Yaz(Gider);
    public string FarkMetni => Para.Yaz(Gelir - Gider);
}

// ---------------- Denetim izi ----------------
public class IslemKaydiBilgi
{
    public long Id { get; set; }
    public DateTime Tarih { get; set; }
    public string Islem { get; set; } = "";
    public string Varlik { get; set; } = "";
    public string? VarlikId { get; set; }
    public string? Detay { get; set; }
    public string? IpAdresi { get; set; }
    public Guid? KullaniciId { get; set; }
    public string Kullanici { get; set; } = "";
    public string TarihMetni => Tarih.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");
    public string IslemMetni => DenetimEtiket.Islem(Islem);
    public string ModulMetni => DenetimEtiket.Modul(Varlik);
}

public class IslemKaydiSayfasi
{
    public int Toplam { get; set; }
    public int Sayfa { get; set; }
    public List<IslemKaydiBilgi> Kayitlar { get; set; } = new();
}

public class KisiSecenek
{
    public Guid Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public override string ToString() => AdSoyad;
}

public class DenetimSecenekleri
{
    public List<string> Varliklar { get; set; } = new();
    public List<KisiSecenek> Kullanicilar { get; set; } = new();
}

public static class DenetimEtiket
{
    public static string Modul(string v) => v switch
    {
        "Kullanici" => "Kullanıcı", "GonulluBasvuru" or "Basvuru" => "Gönüllü başvurusu", "Hane" => "İhtiyaç sahibi",
        "Urun" => "Depo · ürün", "StokHareketi" => "Depo · hareket", "Gorev" => "Saha görevi", "Cagri" => "Çağrı",
        "Bagisci" => "Bağışçı", "Uye" => "Üye", "Toplanti" => "Toplantı", "ResmiYazi" => "Resmî yazı", "OzelGun" => "Özel gün",
        "Evrak" => "Evrak", "MaliKayit" => "Muhasebe · kayıt", "MaliHesap" => "Muhasebe · hesap", "BagisMakbuzu" => "Bağış makbuzu",
        "UyeAidati" => "Üye aidatı", "Ayar" => "Ayar", "GonulluSaati" => "Gönüllü saati", "TesekkurBelgesi" => "Teşekkür belgesi",
        _ => v,
    };

    public static string Islem(string i) => i switch
    {
        "Olusturdu" => "Oluşturdu", "Guncelledi" => "Güncelledi", "Sildi" => "Sildi", "Goruntuledi" => "Görüntüledi",
        "Onayladi" => "Onayladı", "Reddetti" => "Reddetti", "IptalEtti" => "İptal etti", "GirisYapti" => "Giriş yaptı",
        "BasarisizGiris" => "⚠ Başarısız giriş", "AcilisDegisti" => "Açılış bakiyesi değişti", "AidatTutari" => "Aidat tutarı",
        "BelgeEkledi" => "Belge ekledi", "CagriActi" => "Çağrı açtı", "CagriKapatti" => "Çağrı kapattı", "DurumDegisti" => "Durum değişti",
        "HesapOnayladi" => "Hesap onayladı", "KatilimKaydetti" => "Katılım kaydetti", "KayitReddetti" => "Kayıt reddetti",
        "SaatEkledi" => "Saat ekledi", "SaatSildi" => "Saat sildi", "Tamamladi" => "Tamamladı", "TaramaEkledi" => "Tarama ekledi",
        "YenidenActi" => "Yeniden açtı", "YenidenAtadi" => "Yeniden atadı", "SifreDegistirdi" => "Şifre değiştirdi", "SifreSifirladi" => "Şifre sıfırladı",
        "HavaleEtti" => "Havale etti", "Kapatti" => "Kapattı", "MakbuzKesti" => "Makbuz kesti", "MakbuzIptal" => "Makbuz iptal",
        "AidatTahsil" => "Aidat tahsil", "AidatIptal" => "Aidat iptal", "EkstreAktardi" => "Ekstre aktardı", "BelgeVerdi" => "Belge verdi",
        "FotoGuncelledi" => "Fotoğraf güncelledi", "EkYukledi" => "Ek yükledi", "EkSildi" => "Ek sildi", "EkActi" => "Ek açtı",
        _ => i,
    };
}

// ---------------- Gönüllü saatleri ----------------
public class SaatSatiri
{
    public int Sira { get; set; }
    public Guid KullaniciId { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? KartNo { get; set; }
    public int TeslimatSayisi { get; set; }
    public decimal TeslimatSaat { get; set; }
    public int CagriKatilim { get; set; }
    public decimal CagriSaat { get; set; }
    public decimal ManuelSaat { get; set; }
    public decimal Toplam { get; set; }
    public string SiraMetni => Sira switch { 1 => "🥇", 2 => "🥈", 3 => "🥉", _ => Sira.ToString() };
    public string ToplamMetni => Toplam.ToString("0.##", Etiket.Tr) + " saat";
    public string TeslimatMetni => TeslimatSayisi > 0 ? $"{TeslimatSayisi} · {TeslimatSaat.ToString("0.##", Etiket.Tr)} sa" : "";
    public string CagriMetni => CagriKatilim > 0 ? $"{CagriKatilim} · {CagriSaat.ToString("0.##", Etiket.Tr)} sa" : "";
    public string ManuelMetni => ManuelSaat > 0 ? ManuelSaat.ToString("0.##", Etiket.Tr) + " sa" : "";
}

public class SaatAyrinti
{
    public DateTime Tarih { get; set; }
    public string Tur { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public decimal Saat { get; set; }
    public bool Otomatik { get; set; }
    public Guid? ManuelId { get; set; }
    public string TarihMetni => Tarih.ToLocalTime().ToString("dd.MM.yyyy");
    public string SaatMetni => Saat.ToString("0.##", Etiket.Tr);
    public string KaynakMetni => Otomatik ? "Otomatik" : "Elle";
}

public class TesekkurBelgesiBilgi
{
    public string Kod { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public int Yil { get; set; }
    public decimal Saat { get; set; }
    public int TeslimatSayisi { get; set; }
    public int CagriKatilim { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public string Baskan { get; set; } = "";
    public string DogrulamaAdresi { get; set; } = "";
}

// ---------------- Faaliyet raporu ----------------
public class FaaliyetRaporu
{
    public DateOnly Baslangic { get; set; }
    public DateOnly Bitis { get; set; }
    public FrGonullu Gonullu { get; set; } = new();
    public FrSaha Saha { get; set; } = new();
    public FrDepo Depo { get; set; } = new();
    public FrCagri Cagri { get; set; } = new();
    public FrMali Mali { get; set; } = new();
    public FrKurumsal Kurumsal { get; set; } = new();
    public List<FrAy> Aylar { get; set; } = new();
}
public class FrGonullu
{
    public int AktifSaha { get; set; }
    public int Yeni { get; set; }
    public int Basvuru { get; set; }
    public int BasvuruOnay { get; set; }
    public decimal ToplamSaat { get; set; }
    public int HizmetVeren { get; set; }
    public List<FrEmektar> EnEmektar { get; set; } = new();
}
public class FrEmektar
{
    public string AdSoyad { get; set; } = "";
    public decimal Toplam { get; set; }
    public int TeslimatSayisi { get; set; }
    public int CagriKatilim { get; set; }
}
public class FrSaha
{
    public int Teslimat { get; set; }
    public int Hane { get; set; }
    public int Kisi { get; set; }
    public List<FrUrun> Dagitilan { get; set; } = new();
}
public class FrUrun
{
    public string Ad { get; set; } = "";
    public string Birim { get; set; } = "";
    public decimal Miktar { get; set; }
    public string MiktarMetni => Miktar.ToString("#,##0.##", Etiket.Tr) + " " + Birim;
}
public class FrDepo { public int Giris { get; set; } public int Cikis { get; set; } public int Sayim { get; set; } public int AyniBagis { get; set; } public int YeniBagisci { get; set; } }
public class FrCagri { public int Kan { get; set; } public int Afet { get; set; } public int Geliyorum { get; set; } public int Vardim { get; set; } }
public class FrMali { public decimal Gelir { get; set; } public decimal Gider { get; set; } public int MakbuzAdet { get; set; } public decimal MakbuzToplam { get; set; } public decimal Aidat { get; set; } }
public class FrToplantiTuru { public string Tur { get; set; } = ""; public int Adet { get; set; } }
public class FrKurumsal
{
    public int Toplanti { get; set; }
    public List<FrToplantiTuru> ToplantiTurleri { get; set; } = new();
    public int ResmiYazi { get; set; }
    public int GelenEvrak { get; set; }
    public int GidenEvrak { get; set; }
}
public class FrAy { public string Etiket { get; set; } = ""; public int Teslimat { get; set; } public decimal Gelir { get; set; } public decimal Gider { get; set; } }
