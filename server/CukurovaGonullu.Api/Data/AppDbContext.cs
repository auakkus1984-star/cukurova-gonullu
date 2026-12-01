using CukurovaGonullu.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<GonulluBasvuru> Basvurular => Set<GonulluBasvuru>();
    public DbSet<Hane> Haneler => Set<Hane>();
    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<StokHareketi> StokHareketleri => Set<StokHareketi>();
    public DbSet<Gorev> Gorevler => Set<Gorev>();
    public DbSet<GorevKalemi> GorevKalemleri => Set<GorevKalemi>();
    public DbSet<GorevMedya> GorevMedyalari => Set<GorevMedya>();
    public DbSet<IslemKaydi> IslemKayitlari => Set<IslemKaydi>();
    public DbSet<Bagisci> Bagiscilar => Set<Bagisci>();
    public DbSet<Cagri> Cagrilar => Set<Cagri>();
    public DbSet<CagriYaniti> CagriYanitlari => Set<CagriYaniti>();
    public DbSet<Bildirim> Bildirimler => Set<Bildirim>();
    public DbSet<Uye> Uyeler => Set<Uye>();
    public DbSet<Toplanti> Toplantilar => Set<Toplanti>();
    public DbSet<ToplantiKatilimci> ToplantiKatilimcilari => Set<ToplantiKatilimci>();
    public DbSet<ResmiYazi> ResmiYazilar => Set<ResmiYazi>();
    public DbSet<OzelGun> OzelGunler => Set<OzelGun>();
    public DbSet<Ayar> Ayarlar => Set<Ayar>();
    public DbSet<WebAbonelik> WebAbonelikler => Set<WebAbonelik>();
    public DbSet<Paylasim> Paylasimlar => Set<Paylasim>();
    public DbSet<KadroUyesi> KadroUyeleri => Set<KadroUyesi>();
    public DbSet<SosyalForm> SosyalFormlar => Set<SosyalForm>();
    public DbSet<EpostaBaglanti> EpostaBaglantilari => Set<EpostaBaglanti>();
    public DbSet<TarihceOlayi> TarihceOlaylari => Set<TarihceOlayi>();
    public DbSet<IletisimMesaji> IletisimMesajlari => Set<IletisimMesaji>();
    public DbSet<PaylasimMedya> PaylasimMedyalari => Set<PaylasimMedya>();
    public DbSet<Evrak> Evraklar => Set<Evrak>();
    public DbSet<EvrakEki> EvrakEkleri => Set<EvrakEki>();
    public DbSet<MaliHesap> MaliHesaplar => Set<MaliHesap>();
    public DbSet<MaliKategori> MaliKategoriler => Set<MaliKategori>();
    public DbSet<MaliKayit> MaliKayitlar => Set<MaliKayit>();
    public DbSet<BagisMakbuzu> BagisMakbuzlari => Set<BagisMakbuzu>();
    public DbSet<UyeAidati> UyeAidatlari => Set<UyeAidati>();
    public DbSet<GonulluSaati> GonulluSaatleri => Set<GonulluSaati>();
    public DbSet<DogrulamaKodu> DogrulamaKodlari => Set<DogrulamaKodu>();
    public DbSet<TesekkurBelgesi> TesekkurBelgeleri => Set<TesekkurBelgesi>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasSequence<int>("gorev_sira").StartsAt(1001);
        b.Entity<Ayar>().HasKey(x => x.Anahtar);
        b.Entity<GonulluSaati>(e => { e.Property(x => x.Saat).HasPrecision(6, 2); e.HasIndex(x => new { x.KullaniciId, x.Tarih }); });
        b.Entity<TesekkurBelgesi>(e => { e.Property(x => x.Saat).HasPrecision(8, 2); e.HasIndex(x => x.Kod).IsUnique(); });
        b.Entity<MaliHesap>(e =>
        {
            e.Property(x => x.Tur).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.AcilisBakiyesi).HasPrecision(14, 2);
        });
        b.Entity<MaliKategori>(e => e.Property(x => x.Tur).HasConversion<string>().HasMaxLength(12));
        b.Entity<MaliKayit>(e =>
        {
            e.Property(x => x.Tur).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Tutar).HasPrecision(14, 2);
            e.HasOne(x => x.Hesap).WithMany().HasForeignKey(x => x.HesapId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.KarsiHesap).WithMany().HasForeignKey(x => x.KarsiHesapId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Kategori).WithMany().HasForeignKey(x => x.KategoriId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.Tarih);
            e.HasIndex(x => x.HesapId);
            e.HasIndex(x => x.EkstreAnahtari);
        });
        b.Entity<BagisMakbuzu>(e =>
        {
            e.Property(x => x.OdemeSekli).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Tutar).HasPrecision(14, 2);
            e.HasIndex(x => new { x.Yil, x.Sira }).IsUnique();
            e.Ignore(x => x.MakbuzNo);
        });
        b.Entity<UyeAidati>(e =>
        {
            e.Property(x => x.OdemeSekli).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Tutar).HasPrecision(14, 2);
            e.HasOne(x => x.Uye).WithMany().HasForeignKey(x => x.UyeId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.UyeId, x.Yil });
        });
        b.Entity<Evrak>(e =>
        {
            e.Property(x => x.Yon).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Durum).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Ivedilik).HasConversion<string>().HasMaxLength(12);
            e.HasIndex(x => new { x.Yon, x.Yil, x.Sira }).IsUnique();
            e.HasIndex(x => x.IlgiliEvrakId);
            e.HasIndex(x => x.HavaleEdilenId);
            e.HasOne(x => x.HavaleEdilen).WithMany().HasForeignKey(x => x.HavaleEdilenId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.Ekler).WithOne().HasForeignKey(x => x.EvrakId).OnDelete(DeleteBehavior.Cascade);
            e.Ignore(x => x.KayitNo);
        });

        b.Entity<Uye>(e => e.HasIndex(x => x.AdSoyad));
        b.Entity<Toplanti>(e =>
        {
            e.Property(x => x.Tur).HasConversion<string>().HasMaxLength(24);
            e.HasIndex(x => x.Tarih);
            e.HasMany(x => x.Katilimcilar).WithOne().HasForeignKey(x => x.ToplantiId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<ResmiYazi>(e =>
        {
            e.Property(x => x.Tur).HasConversion<string>().HasMaxLength(24);
            e.Property(x => x.Durum).HasConversion<string>().HasMaxLength(24);
            e.HasIndex(x => new { x.Yil, x.Sira }).IsUnique();
            e.HasIndex(x => new { x.OzelGunId, x.Yil });
            e.Ignore(x => x.SayiNo);
        });

        b.Entity<Kullanici>(e =>
        {
            e.HasIndex(x => x.KullaniciAdi).IsUnique();
            e.HasIndex(x => x.KartNo).IsUnique();
            e.Property(x => x.KullaniciAdi).HasMaxLength(64);
            e.Property(x => x.AdSoyad).HasMaxLength(128);
            e.Property(x => x.Rol).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.PersonelTipi).HasConversion<string>().HasMaxLength(32);
        });

        b.Entity<GonulluBasvuru>(e =>
        {
            e.HasIndex(x => x.Durum);
            e.HasIndex(x => x.TcKimlikNo);
            e.Property(x => x.TcKimlikNo).HasMaxLength(11);
            e.Property(x => x.Durum).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.BasvuruTipi).HasConversion<string>().HasMaxLength(32);
        });

        b.Entity<Hane>(e =>
        {
            e.HasIndex(x => x.DosyaNo).IsUnique();
            e.Property(x => x.DosyaNo).HasMaxLength(32);
        });

        b.Entity<Urun>(e =>
        {
            e.HasIndex(x => x.Barkod).IsUnique();
            e.Property(x => x.StokMiktari).HasPrecision(12, 2);
            e.Property(x => x.BirimDeger).HasPrecision(14, 2);
            e.Property(x => x.AzamiSeviye).HasPrecision(12, 2);
            e.Property(x => x.KritikSeviye).HasPrecision(12, 2);
            e.Property(x => x.Surum).IsRowVersion();
        });

        b.Entity<StokHareketi>(e =>
        {
            e.HasIndex(x => new { x.UrunId, x.Tarih });
            e.Property(x => x.Miktar).HasPrecision(12, 2);
            e.Property(x => x.Tip).HasConversion<string>().HasMaxLength(16);
        });

        b.Entity<Gorev>(e =>
        {
            e.Property(x => x.Sira).HasDefaultValueSql("nextval('gorev_sira')");
            e.HasIndex(x => x.Sira).IsUnique();
            e.HasIndex(x => new { x.AtananPersonelId, x.Durum });
            e.HasIndex(x => new { x.HaneId, x.TamamlanmaTarihi });
            e.Property(x => x.Durum).HasConversion<string>().HasMaxLength(16);
            e.Ignore(x => x.GorevNo);
            e.HasOne(x => x.Hane).WithMany().HasForeignKey(x => x.HaneId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AtananPersonel).WithMany().HasForeignKey(x => x.AtananPersonelId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Kalemler).WithOne().HasForeignKey(x => x.GorevId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Medyalar).WithOne().HasForeignKey(x => x.GorevId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<GorevKalemi>(e => e.Property(x => x.Miktar).HasPrecision(12, 2));

        b.Entity<GorevMedya>(e => e.Property(x => x.Tip).HasConversion<string>().HasMaxLength(16));

        b.Entity<IslemKaydi>(e => e.HasIndex(x => x.Tarih));

        b.Entity<Bagisci>(e => e.HasIndex(x => x.Ad));

        b.Entity<Cagri>(e =>
        {
            e.Property(x => x.Tip).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Durum).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.Durum, x.OlusturmaTarihi });
            e.HasMany(x => x.Yanitlar).WithOne().HasForeignKey(x => x.CagriId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CagriYaniti>(e =>
        {
            e.Property(x => x.Durum).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.CagriId, x.KullaniciId }).IsUnique();
            e.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Bildirim>(e => e.HasIndex(x => new { x.KullaniciId, x.Tarih }));
        b.Entity<Paylasim>(e => { e.HasIndex(x => new { x.Yayinda, x.Tarih }); e.HasMany(x => x.Medyalar).WithOne().HasForeignKey(m => m.PaylasimId).OnDelete(DeleteBehavior.Cascade); });
        b.Entity<PaylasimMedya>(e => e.Property(x => x.Tip).HasConversion<string>());
        b.Entity<SosyalForm>(e => e.HasIndex(x => new { x.HaneId, x.Tarih }));
        b.Entity<EpostaBaglanti>(e => { e.HasIndex(x => new { x.KullaniciId, x.Eposta }).IsUnique(); e.Property(x => x.Eposta).HasMaxLength(200); });
        b.Entity<IletisimMesaji>(e => e.HasIndex(x => new { x.Durum, x.Tarih }));
        b.Entity<WebAbonelik>(e => { e.HasIndex(x => x.Endpoint).IsUnique(); e.HasIndex(x => x.KullaniciId); });

        b.Entity<StokHareketi>().HasOne(x => x.Bagisci).WithMany().HasForeignKey(x => x.BagisciId).OnDelete(DeleteBehavior.SetNull);
    }
}
