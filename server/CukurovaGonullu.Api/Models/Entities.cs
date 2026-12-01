namespace CukurovaGonullu.Api.Models;

public enum Rol { Admin, Baskan, Sekreter, DepoSorumlusu, SahaPersoneli, Sayman }
public enum PersonelTipi { Daimi, Gonullu, DisPersonel }
public enum BasvuruDurumu { Bekliyor, Onaylandi, Reddedildi }
public enum GorevDurumu { Atandi, Ustlenildi, Basladi, Tamamlandi, Iptal }
public enum MedyaTipi { Foto, Video, Imza }
public enum StokHareketTipi { Giris, Cikis, Sayim }
public enum CagriTipi { KanBagisi, Afet }
public enum CagriDurumu { Acik, Kapandi }
public enum YanitDurumu { Geliyorum, Yolda, Vardim, Gelemiyorum }
public enum ToplantiTuru { YonetimKurulu, GenelKurul, Gonullu, DivanDenetim }
public enum YaziTuru { Stant, KanKampanyasi, OzelGun, YardimDagitim, Diger }
public enum YaziDurumu { Taslak, ImzaBekliyor, Gonderildi, IzinVerildi, Reddedildi }

/// <summary>Sisteme giriş yapabilen herkes: ofis çalışanları ve saha personeli.</summary>
public class Kullanici
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string KullaniciAdi { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string? Telefon { get; set; }
    public string? Eposta { get; set; }      // giriş doğrulama kodu buraya gider
    public string SifreHash { get; set; } = "";
    public Rol Rol { get; set; }
    public PersonelTipi PersonelTipi { get; set; } = PersonelTipi.Daimi;
    public bool Aktif { get; set; } = true;
    public bool SifreDegismeli { get; set; }
    public bool OnayBekliyor { get; set; }   // kayıt ekranından gelen, yönetici onayı bekleyen hesap
    public string? Unvan { get; set; }       // Şube Başkanı, Sekreter, Gönüllü…
    public string? KartNo { get; set; }
    public string? KanGrubu { get; set; } // "A+", "0-" … (kan bağışı çağrıları için)
    public string? FotoYolu { get; set; }    // profil fotoğrafı (medya klasöründe)
    public DateTime? FotoTarihi { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public DateTime? SonGirisTarihi { get; set; }
}

/// <summary>APK'dan gelen gönüllü / dış personel başvurusu.</summary>
public class GonulluBasvuru
{
    public Guid Id { get; set; } = Guid.NewGuid();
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
    public PersonelTipi BasvuruTipi { get; set; } = PersonelTipi.Gonullu;
    public bool KvkkOnay { get; set; }
    public DateTime KvkkOnayTarihi { get; set; }
    public BasvuruDurumu Durum { get; set; } = BasvuruDurumu.Bekliyor;
    public string? IncelemeNotu { get; set; }
    public Guid? InceleyenId { get; set; }
    public DateTime? IncelemeTarihi { get; set; }
    public Guid? KullaniciId { get; set; }
    public DateTime BasvuruTarihi { get; set; } = DateTime.UtcNow;
}

/// <summary>Yardım alan hane (ihtiyaç sahibi dosyası).</summary>
public class Hane
{
    public Guid Id { get; set; } = Guid.NewGuid();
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
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}

public class Urun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Ad { get; set; } = "";
    public string Birim { get; set; } = "adet";
    public string? Barkod { get; set; }
    public decimal StokMiktari { get; set; }
    public decimal KritikSeviye { get; set; }
    public DateOnly? SonKullanmaTarihi { get; set; }
    public bool Aktif { get; set; } = true;
    public uint Surum { get; set; } // PostgreSQL xmin ile eşzamanlılık kontrolü
    // Stok kartı (Logo Tiger düzeni)
    public string? Kod { get; set; }
    public string? GrupKodu { get; set; }
    public string? RafKonum { get; set; }
    public decimal? BirimDeger { get; set; }
    public decimal AzamiSeviye { get; set; }
    public string? Aciklama2 { get; set; }
}

public class StokHareketi
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UrunId { get; set; }
    public Urun? Urun { get; set; }
    public decimal Miktar { get; set; } // girişte +, çıkışta -
    public StokHareketTipi Tip { get; set; }
    public string? Aciklama { get; set; }
    public Guid? GorevId { get; set; }
    public Guid? BagisciId { get; set; } // bağış girişlerinde
    public Bagisci? Bagisci { get; set; }
    public Guid KullaniciId { get; set; }
    public DateTime Tarih { get; set; } = DateTime.UtcNow;
    public string? FisNo { get; set; }
}

/// <summary>Sekreterin atadığı saha teslimat görevi.</summary>
public class Gorev
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Sira { get; set; } // GT-xxxx numarası
    public Guid HaneId { get; set; }
    public Hane? Hane { get; set; }
    public Guid AtananPersonelId { get; set; }
    public Kullanici? AtananPersonel { get; set; }
    public Guid OlusturanId { get; set; }
    public GorevDurumu Durum { get; set; } = GorevDurumu.Atandi;
    public string? Not { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public DateTime? UstlenmeTarihi { get; set; }
    public DateTime? BaslamaTarihi { get; set; }
    public DateTime? TamamlanmaTarihi { get; set; }
    public string? IptalNedeni { get; set; }

    // Teslim kanıtı
    public string? TeslimAlanAdSoyad { get; set; }
    public bool TeslimKvkkOnay { get; set; }
    public double? TeslimEnlem { get; set; }
    public double? TeslimBoylam { get; set; }
    public double? TeslimKonumHassasiyetMetre { get; set; }
    public DateTime? TeslimCihazSaati { get; set; }

    public List<GorevKalemi> Kalemler { get; set; } = new();
    public List<GorevMedya> Medyalar { get; set; } = new();

    public string GorevNo => $"GT-{Sira}";
}

public class GorevKalemi
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GorevId { get; set; }
    public Guid UrunId { get; set; }
    public Urun? Urun { get; set; }
    public decimal Miktar { get; set; }
    public bool TeslimEdildi { get; set; } = true;
}

public class GorevMedya
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GorevId { get; set; }
    public MedyaTipi Tip { get; set; }
    public string DosyaYolu { get; set; } = "";
    public string IcerikTipi { get; set; } = "";
    public long Boyut { get; set; }
    public DateTime? CekimTarihi { get; set; }
    public DateTime YuklemeTarihi { get; set; } = DateTime.UtcNow;
    public Guid YukleyenId { get; set; }
}

/// <summary>Kim neyi ne zaman yaptı / görüntüledi.</summary>
public class IslemKaydi
{
    public long Id { get; set; }
    public Guid? KullaniciId { get; set; }
    public string Islem { get; set; } = "";
    public string Varlik { get; set; } = "";
    public string? VarlikId { get; set; }
    public string? Detay { get; set; }
    public string? IpAdresi { get; set; }
    public DateTime Tarih { get; set; } = DateTime.UtcNow;
}

/// <summary>Bağış yapan kişi veya kurum.</summary>
public class Bagisci
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Ad { get; set; } = "";
    public bool KurumMu { get; set; }
    public string? Telefon { get; set; }
    public string? Eposta { get; set; }
    public string? Notlar { get; set; }
    public bool Aktif { get; set; } = true;
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}

/// <summary>Kan bağışı çağrısı veya afet/acil toplanma çağrısı.</summary>
public class Cagri
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public CagriTipi Tip { get; set; }
    public string Baslik { get; set; } = "";
    public string? Aciklama { get; set; }
    public string? AlanKanGrubu { get; set; }          // kan bağışında hastanın kan grubu
    public List<string> UygunKanGruplari { get; set; } = new(); // bağış yapabilecek gruplar
    public string? Yer { get; set; }                   // hastane / toplanma noktası
    public double? Enlem { get; set; }
    public double? Boylam { get; set; }
    public CagriDurumu Durum { get; set; } = CagriDurumu.Acik;
    public int HedefSayisi { get; set; }
    public Guid OlusturanId { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public DateTime? KapanisTarihi { get; set; }
    public List<CagriYaniti> Yanitlar { get; set; } = new();
}

public class CagriYaniti
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CagriId { get; set; }
    public Guid KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }
    public YanitDurumu Durum { get; set; }
    public string? Not { get; set; }
    public double? Enlem { get; set; }
    public double? Boylam { get; set; }
    public DateTime Tarih { get; set; } = DateTime.UtcNow;
}

/// <summary>Telefona gidecek bildirim. APK bunları çeker (ileride anlık push da eklenecek).</summary>
public class Bildirim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid KullaniciId { get; set; }
    public string Tur { get; set; } = "";   // KanBagisi, Afet, Gorev
    public string Baslik { get; set; } = "";
    public string Metin { get; set; } = "";
    public Guid? IlgiliId { get; set; }
    public bool Okundu { get; set; }
    public DateTime Tarih { get; set; } = DateTime.UtcNow;
    /// <summary>iPhone/web uygulamasına anlık bildirim olarak gönderildi mi?</summary>
    public bool WebIletildi { get; set; }
}

/// <summary>iPhone / tarayıcı uygulamasının anlık bildirim (Web Push) aboneliği.</summary>
public class WebAbonelik
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid KullaniciId { get; set; }
    public string Endpoint { get; set; } = "";
    public string P256dh { get; set; } = "";
    public string Auth { get; set; } = "";
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}

/// <summary>Şube üyesi / kurul üyesi (hazırun listeleri için).</summary>
public class Uye
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string AdSoyad { get; set; } = "";
    public string? UyeNo { get; set; }
    public string? Unvan { get; set; }                       // Başkan, Sayman, Üye…
    public List<string> Kurullar { get; set; } = new(); // ToplantiTuru adları: hangi toplantıların hazırununda yer alır
    public string? Telefon { get; set; }
    public string? Eposta { get; set; }
    public bool Aktif { get; set; } = true;
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;

    // ---- Üye giriş bildirgesi (Dernekler mevzuatı) ----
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
    public bool EngelBeyani { get; set; }          // "üyeliğime engel yasal bir durum yoktur"
    public bool KvkkOnay { get; set; }
    public DateOnly? BasvuruTarihi { get; set; }
    public DateOnly? KararTarihi { get; set; }     // Yönetim Kurulu kabul kararı
    public string? KararNo { get; set; }
    public DateOnly? AyrilmaTarihi { get; set; }
    public string? AyrilmaNedeni { get; set; }
    public string? Notlar { get; set; }
    public string? FotoYolu { get; set; }
}

public class Toplanti
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public ToplantiTuru Tur { get; set; }
    public bool Olaganustu { get; set; }
    public string SiraNo { get; set; } = "";       // 2026/12
    public DateTime Tarih { get; set; }            // UTC, saat dahil
    public string Yer { get; set; } = "";
    public List<string> Gundem { get; set; } = new();
    public string? Notlar { get; set; }
    public string? TaramaYolu { get; set; }        // ıslak imzalı hazırunun taraması
    public string? TaramaTipi { get; set; }
    public Guid OlusturanId { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public List<ToplantiKatilimci> Katilimcilar { get; set; } = new();
}

public class ToplantiKatilimci
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ToplantiId { get; set; }
    public int Sira { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? Unvan { get; set; }
    public Guid? UyeId { get; set; }
    public Guid? KullaniciId { get; set; }
    public bool? Katildi { get; set; }             // null: işaretlenmedi
}

/// <summary>Valilik / kaymakamlığa giden sayılı resmî yazı.</summary>
public class ResmiYazi
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Sira { get; set; }
    public int Yil { get; set; }
    public YaziTuru Tur { get; set; }
    public string Muhatap { get; set; } = "";      // ÇUKUROVA KAYMAKAMLIĞINA
    public string Konu { get; set; } = "";
    public string Metin { get; set; } = "";
    public string? Ekler { get; set; }
    public DateOnly? EtkinlikBaslangic { get; set; }
    public DateOnly? EtkinlikBitis { get; set; }
    public string? Saat { get; set; }
    public string? Yer { get; set; }
    public string ImzaAdSoyad { get; set; } = "";
    public string ImzaUnvan { get; set; } = "Şube Başkanı";
    public YaziDurumu Durum { get; set; } = YaziDurumu.Taslak;
    public Guid? OzelGunId { get; set; }
    public bool OtomatikHazirlandi { get; set; }
    public string? TaramaYolu { get; set; }
    public string? TaramaTipi { get; set; }
    public string? Notlar { get; set; }
    public Guid? OlusturanId { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public DateTime YaziTarihi { get; set; } = DateTime.UtcNow;
    public string SayiNo => $"ÇKR-{Yil}/{Sira:D4}";
}

/// <summary>Her yıl tekrar eden özel gün; yaklaşınca izin yazısı taslağı kendiliğinden hazırlanır.</summary>
public class OzelGun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Ad { get; set; } = "";
    public int Ay { get; set; }
    public int Gun { get; set; }
    public int SureGun { get; set; } = 1;
    public int? Yil { get; set; }                  // dolu ise sadece o yıl (bayramlar gibi kayan günler)
    public int KacGunOnce { get; set; } = 21;
    public string Muhatap { get; set; } = "ÇUKUROVA KAYMAKAMLIĞINA";
    public string Etkinlik { get; set; } = "stant açılması ve tanıtım/kan bağışı etkinliği düzenlenmesi";
    public string? Yer { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>Şube genelindeki küçük ayarlar (ör. APK'daki kayan yazı).</summary>
public class Ayar
{
    public string Anahtar { get; set; } = "";
    public string Deger { get; set; } = "";
    public DateTime GuncellemeTarihi { get; set; } = DateTime.UtcNow;
}

public enum EvrakYonu { Gelen, Giden }
public enum EvrakDurumu { Kayitli, Havalede, Cevaplandi, Kapandi }
public enum Ivedilik { Normal, Ivedi, CokIvedi }

/// <summary>Gelen-giden evrak kayıt defteri.</summary>
public class Evrak
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public EvrakYonu Yon { get; set; }
    public int Yil { get; set; }
    public int Sira { get; set; }
    public DateTime KayitTarihi { get; set; } = DateTime.UtcNow;
    public DateOnly? BelgeTarihi { get; set; }      // evrakın üzerindeki tarih
    public string? BelgeSayisi { get; set; }        // karşı kurumun sayısı / bizim giden sayımız
    public string Kurum { get; set; } = "";         // gelende gönderen, gidende alıcı
    public string Konu { get; set; } = "";
    public string? Ozet { get; set; }
    public string? DosyaKodu { get; set; }          // standart dosya planı kodu
    public string? TeslimSekli { get; set; }        // Elden, Posta, KEP, E-posta, Kargo
    public Ivedilik Ivedilik { get; set; } = Ivedilik.Normal;
    public bool Gizli { get; set; }
    public bool CevapGerekli { get; set; }
    public DateOnly? SonCevapTarihi { get; set; }
    public EvrakDurumu Durum { get; set; } = EvrakDurumu.Kayitli;
    public Guid? HavaleEdilenId { get; set; }
    public Kullanici? HavaleEdilen { get; set; }
    public string? HavaleNotu { get; set; }
    public DateTime? HavaleTarihi { get; set; }
    public Guid? IlgiliEvrakId { get; set; }        // gidende: cevap verilen gelen evrak
    public Guid? ResmiYaziId { get; set; }
    public string? KapanisNotu { get; set; }
    public Guid? OlusturanId { get; set; }
    public List<EvrakEki> Ekler { get; set; } = new();
    public string KayitNo => $"{(Yon == EvrakYonu.Gelen ? "GLN" : "GDN")}-{Yil}/{Sira:D4}";
}

public class EvrakEki
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EvrakId { get; set; }
    public string Ad { get; set; } = "";
    public string DosyaYolu { get; set; } = "";
    public string IcerikTipi { get; set; } = "";
    public long Boyut { get; set; }
    public Guid YukleyenId { get; set; }
    public DateTime YuklemeTarihi { get; set; } = DateTime.UtcNow;
}

// ======================= Muhasebe (şube içi mali takip) =======================
public enum HesapTuru { Kasa, Banka }
public enum KayitTuru { Gelir, Gider, Virman }
public enum OdemeSekli { Nakit, Havale, KrediKarti, Cek }

/// <summary>Kasa veya banka hesabı.</summary>
public class MaliHesap
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Ad { get; set; } = "";
    public HesapTuru Tur { get; set; }
    public string? BankaAdi { get; set; }
    public string? Iban { get; set; }
    public decimal AcilisBakiyesi { get; set; }
    public DateOnly AcilisTarihi { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>Gelir veya gider kalemi (Bağış, Üye aidatı, Kira, Elektrik…).</summary>
public class MaliKategori
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Ad { get; set; } = "";
    public KayitTuru Tur { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>Kasa/banka hareketi. Silinmez; yanlışsa iptal edilir.</summary>
public class MaliKayit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly Tarih { get; set; }
    public KayitTuru Tur { get; set; }
    public Guid HesapId { get; set; }
    public MaliHesap? Hesap { get; set; }
    public Guid? KarsiHesapId { get; set; }        // virmanda paranın gittiği hesap
    public MaliHesap? KarsiHesap { get; set; }
    public Guid? KategoriId { get; set; }
    public MaliKategori? Kategori { get; set; }
    public decimal Tutar { get; set; }             // her zaman pozitif
    public string Aciklama { get; set; } = "";
    public string? BelgeNo { get; set; }           // fatura / dekont / makbuz no
    public string? KarsiTaraf { get; set; }        // kimden alındı / kime ödendi
    public Guid? BagisciId { get; set; }
    public Guid? UyeId { get; set; }
    public Guid? MakbuzId { get; set; }
    public Guid? AidatId { get; set; }
    public string? EkstreAnahtari { get; set; }    // banka ekstresinden aktarılan satırın tekrar gelmemesi için
    public string? BelgeYolu { get; set; }         // taranmış fatura / dekont
    public string? BelgeTipi { get; set; }
    public bool Onayli { get; set; }
    public Guid? OnaylayanId { get; set; }
    public DateTime? OnayTarihi { get; set; }
    public bool Iptal { get; set; }
    public string? IptalNedeni { get; set; }
    public Guid OlusturanId { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}

/// <summary>Numaralı bağış alındı belgesi.</summary>
public class BagisMakbuzu
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Yil { get; set; }
    public int Sira { get; set; }
    public DateOnly Tarih { get; set; }
    public string BagisciAdi { get; set; } = "";
    public string? KimlikNo { get; set; }          // T.C. kimlik / vergi no
    public string? Adres { get; set; }
    public string? Telefon { get; set; }
    public decimal Tutar { get; set; }
    public OdemeSekli OdemeSekli { get; set; }
    public string? Aciklama { get; set; }          // bağışın amacı
    public Guid HesapId { get; set; }
    public Guid? KayitId { get; set; }
    public Guid? BagisciId { get; set; }
    public bool Iptal { get; set; }
    public string? IptalNedeni { get; set; }
    public Guid OlusturanId { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public string MakbuzNo => $"BM-{Yil}/{Sira:D4}";
}

/// <summary>Üyenin bir yıla ait aidat ödemesi.</summary>
public class UyeAidati
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UyeId { get; set; }
    public Uye? Uye { get; set; }
    public int Yil { get; set; }
    public decimal Tutar { get; set; }
    public DateOnly OdemeTarihi { get; set; }
    public OdemeSekli OdemeSekli { get; set; }
    public Guid HesapId { get; set; }
    public Guid? KayitId { get; set; }
    public bool Iptal { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}

/// <summary>Elle girilen gönüllü hizmet saati (etkinlik, stant, ofis desteği…). Teslimat ve çağrı saatleri otomatik hesaplanır.</summary>
public class GonulluSaati
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid KullaniciId { get; set; }
    public DateOnly Tarih { get; set; }
    public decimal Saat { get; set; }
    public string Tur { get; set; } = "Etkinlik";
    public string Aciklama { get; set; } = "";
    public Guid GirenId { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}

/// <summary>Basılan teşekkür belgesi; üzerindeki kodla internetten doğrulanır.</summary>
public class TesekkurBelgesi
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Kod { get; set; } = "";
    public Guid KullaniciId { get; set; }
    public string AdSoyad { get; set; } = "";
    public int Yil { get; set; }
    public decimal Saat { get; set; }
    public int TeslimatSayisi { get; set; }
    public int CagriKatilim { get; set; }
    public Guid OlusturanId { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}

/// <summary>Girişte e-postaya gönderilen tek kullanımlık kod (yalnızca özeti saklanır).</summary>
public class DogrulamaKodu
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid KullaniciId { get; set; }
    public string KodOzeti { get; set; } = "";
    public DateTime SonGecerlilik { get; set; }
    public int Deneme { get; set; }
    public int Gonderim { get; set; } = 1;
    public bool Kullanildi { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    /// <summary>"" = giriş doğrulaması, "Sifre" = şifremi unuttum. Şifre kodu girişte kullanılamaz.</summary>
    public string Amac { get; set; } = "";
}

/// <summary>Vitrindeki "Faaliyetlerimizden" paylaşımı: kermes, ziyaret, buluşma… (fotoğraf, kısa video, not)</summary>
public class Paylasim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Baslik { get; set; } = "";
    public string? Metin { get; set; }
    public DateOnly Tarih { get; set; }
    public string? Yer { get; set; }
    public string? YoutubeAdresi { get; set; }
    public bool Yayinda { get; set; }
    public Guid OlusturanId { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public DateTime? YayinTarihi { get; set; }
    public List<PaylasimMedya> Medyalar { get; set; } = new();
}

public class PaylasimMedya
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PaylasimId { get; set; }
    public MedyaTipi Tip { get; set; }
    public string DosyaYolu { get; set; } = "";
    public string IcerikTipi { get; set; } = "";
    public long Boyut { get; set; }
    public int Sira { get; set; }
    public DateTime YuklemeTarihi { get; set; } = DateTime.UtcNow;
}

/// <summary>Vitrinde başkan ve kurullar ("Yönetim kadromuz").</summary>
public class KadroUyesi
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string AdSoyad { get; set; } = "";
    public string Gorev { get; set; } = "";
    public string Kurul { get; set; } = "YonetimKurulu"; // Baskan, YonetimKurulu, DenetimKurulu, DivanKurulu, Diger
    public string? Mesaj { get; set; }                  // başkanın mesajı vb.
    public int Sira { get; set; }
    public string? FotoYolu { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>Tarihçe zaman çizelgesi maddesi.</summary>
public class TarihceOlayi
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Yil { get; set; }
    public string Baslik { get; set; } = "";
    public string? Metin { get; set; }
    public int Sira { get; set; }
}

/// <summary>"Önerileriniz bizim için çok önemli" kutusundan gelen mesaj.</summary>
public class IletisimMesaji
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? AdSoyad { get; set; }
    public string? Eposta { get; set; }
    public string? Telefon { get; set; }
    public string Konu { get; set; } = "Oneri";        // Oneri, Tesekkur, Sikayet, IsBirligi, Diger
    public string Metin { get; set; } = "";
    public bool Isimsiz { get; set; }
    public string Durum { get; set; } = "Yeni";        // Yeni, Okundu, Cevaplandi, Arsiv
    public string? Cevap { get; set; }
    public Guid? CevaplayanId { get; set; }
    public DateTime? CevapTarihi { get; set; }
    public string? IpAdresi { get; set; }
    public DateTime Tarih { get; set; } = DateTime.UtcNow;
}

/// <summary>Kızılay sosyal yardım belgeleri (FRM.043 başvuru, FRM.006 açık rıza, FRM.005 ihtiyaç tespit, ayni yardım teslim). Alanlar JSON olarak saklanır.</summary>
public class SosyalForm
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid HaneId { get; set; }
    public string Tur { get; set; } = "";       // Basvuru, AcikRiza, IhtiyacTespit, AyniTeslim
    public DateOnly Tarih { get; set; }
    public string Veri { get; set; } = "{}";
    public string? Ozet { get; set; }
    public string? TaramaYolu { get; set; }
    public Guid OlusturanId { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public DateTime? GuncellemeTarihi { get; set; }
}

/// <summary>Kurum maili (Microsoft 365) bağlantısı. Şifre tutulmaz; Microsoft'un verdiği yenileme anahtarı şifreli saklanır.</summary>
public class EpostaBaglanti
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid KullaniciId { get; set; }
    public string Eposta { get; set; } = "";
    public string? AdSoyad { get; set; }
    public string YenilemeSifreli { get; set; } = "";
    public bool SubeKutusu { get; set; }          // kurucu/başkan/sekreter hepsi görür
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public DateTime? SonKullanim { get; set; }
}
