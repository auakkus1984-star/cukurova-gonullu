using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CukurovaGonullu.Api.Services;

public class JwtAyarlari
{
    public string Anahtar { get; set; } = "";
    public string Yayinci { get; set; } = "cukurova-gonullu";
    public int GecerlilikSaat { get; set; } = 12;
}

public class TokenServisi(JwtAyarlari ayar)
{
    public string Uret(Kullanici k)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, k.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, k.Id.ToString()),
            new Claim(ClaimTypes.Name, k.AdSoyad),
            new Claim(ClaimTypes.Role, k.Rol.ToString()),
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ayar.Anahtar));
        var token = new JwtSecurityToken(
            issuer: ayar.Yayinci,
            audience: ayar.Yayinci,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(ayar.GecerlilikSaat),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public static class Sifre
{
    private static readonly PasswordHasher<Kullanici> Hasher = new();
    public static string Hashle(Kullanici k, string sifre) => Hasher.HashPassword(k, sifre);
    public static bool Dogrula(Kullanici k, string sifre) =>
        Hasher.VerifyHashedPassword(k, k.SifreHash, sifre) != PasswordVerificationResult.Failed;

    /// <summary>Okunması kolay geçici şifre (karışan 0/O, 1/l harfleri yok).</summary>
    public static string GeciciUret()
    {
        const string h = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKMNPQRSTUVWXYZ23456789";
        return new string(Enumerable.Range(0, 10).Select(_ => h[RandomNumberGenerator.GetInt32(h.Length)]).ToArray());
    }
}

public static class TcKimlik
{
    public static bool Gecerli(string? tc)
    {
        if (tc is null || tc.Length != 11 || !tc.All(char.IsDigit) || tc[0] == '0') return false;
        var d = tc.Select(c => c - '0').ToArray();
        int tek = d[0] + d[2] + d[4] + d[6] + d[8];
        int cift = d[1] + d[3] + d[5] + d[7];
        if (((tek * 7 - cift) % 10 + 10) % 10 != d[9]) return false;
        return d.Take(10).Sum() % 10 == d[10];
    }

    public static string Maskele(string tc) => tc.Length == 11 ? $"{tc[..3]}*****{tc[^3..]}" : "***";
}

public static class KullaniciBilgisi
{
    public static Guid Id(this ClaimsPrincipal u) =>
        Guid.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    public static bool OfisRoluMu(this ClaimsPrincipal u) => !u.IsInRole(nameof(Rol.SahaPersoneli));
}

public class IslemKaydedici(AppDbContext db, IHttpContextAccessor http)
{
    public void Ekle(string islem, string varlik, object? varlikId = null, string? detay = null)
    {
        var ctx = http.HttpContext;
        Guid? kid = null;
        if (ctx?.User.Identity?.IsAuthenticated == true) kid = ctx.User.Id();
        db.IslemKayitlari.Add(new IslemKaydi
        {
            KullaniciId = kid,
            Islem = islem,
            Varlik = varlik,
            VarlikId = varlikId?.ToString(),
            Detay = detay,
            IpAdresi = ctx?.Connection.RemoteIpAddress?.ToString(),
        });
    }
}

/// <summary>Fotoğraf, video ve imzaları diskte saklar.</summary>
public class MedyaDeposu(IConfiguration cfg)
{
    private readonly string _kok = cfg["Medya:Klasor"] ?? "/data/medya";

    public static readonly Dictionary<MedyaTipi, (long MaxBayt, string[] Turler)> Kurallar = new()
    {
        [MedyaTipi.Foto] = (10 * 1024 * 1024, new[] { "image/jpeg", "image/png", "image/webp" }),
        [MedyaTipi.Imza] = (2 * 1024 * 1024, new[] { "image/png", "image/webp" }),
        [MedyaTipi.Video] = (60 * 1024 * 1024, new[] { "video/mp4", "video/3gpp", "video/webm" }),
    };

    public async Task<string> KaydetAsync(Guid gorevId, IFormFile dosya, CancellationToken ct)
    {
        var uzanti = dosya.ContentType switch
        {
            "image/jpeg" => ".jpg", "image/png" => ".png", "image/webp" => ".webp",
            "video/mp4" => ".mp4", "video/3gpp" => ".3gp", "video/webm" => ".webm", "video/quicktime" => ".mov", "application/pdf" => ".pdf",
            _ => ".bin"
        };
        var simdi = DateTime.UtcNow;
        var goreli = Path.Combine(simdi.ToString("yyyy"), simdi.ToString("MM"), gorevId.ToString("N"), Guid.NewGuid().ToString("N") + uzanti);
        var tam = Path.Combine(_kok, goreli);
        Directory.CreateDirectory(Path.GetDirectoryName(tam)!);
        await using var fs = File.Create(tam);
        await dosya.CopyToAsync(fs, ct);
        return goreli;
    }

    /// <summary>Bayt dizisini kaydeder (e-posta ekleri vb.).</summary>
    public async Task<string> BaytKaydetAsync(Guid klasor, byte[] veri, string uzanti, CancellationToken ct = default)
    {
        uzanti = System.Text.RegularExpressions.Regex.IsMatch(uzanti, @"^\.[A-Za-z0-9]{1,6}$") ? uzanti.ToLowerInvariant() : ".bin";
        var simdi = DateTime.UtcNow;
        var goreli = Path.Combine(simdi.ToString("yyyy"), simdi.ToString("MM"), klasor.ToString("N"), Guid.NewGuid().ToString("N") + uzanti);
        var tam = Path.Combine(_kok, goreli);
        Directory.CreateDirectory(Path.GetDirectoryName(tam)!);
        await File.WriteAllBytesAsync(tam, veri, ct);
        return goreli;
    }

    public static readonly string[] ProfilTurleri = ["image/jpeg", "image/png", "image/webp"];
    public const long ProfilMaxBayt = 5 * 1024 * 1024;

    /// <summary>Profil fotoğrafını kaydeder; eskisi varsa siler.</summary>
    public async Task<string> ProfilKaydetAsync(Guid kullaniciId, IFormFile dosya, string? eskiYol, CancellationToken ct)
    {
        var uzanti = dosya.ContentType switch { "image/png" => ".png", "image/webp" => ".webp", _ => ".jpg" };
        var goreli = Path.Combine("profil", $"{kullaniciId:N}_{DateTime.UtcNow.Ticks}{uzanti}");
        var tam = Path.Combine(_kok, goreli);
        Directory.CreateDirectory(Path.GetDirectoryName(tam)!);
        await using (var fs = File.Create(tam)) await dosya.CopyToAsync(fs, ct);
        Sil(eskiYol);
        return goreli;
    }

    public void Sil(string? goreli)
    {
        if (string.IsNullOrEmpty(goreli)) return;
        try { var t = TamYol(goreli); if (File.Exists(t)) File.Delete(t); } catch { /* yok say */ }
    }

    public string TamYol(string goreli)
    {
        var tam = Path.GetFullPath(Path.Combine(_kok, goreli));
        if (!tam.StartsWith(Path.GetFullPath(_kok), StringComparison.Ordinal))
            throw new UnauthorizedAccessException();
        return tam;
    }
}

/// <summary>Hiç kullanıcı yokken ilk yöneticiyi kaydettirmek için tek seferlik kod (her açılışta yenilenir, sunucu kaydına yazılır).</summary>
public static class IlkKurulum
{
    public static readonly string Kod = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
}

public static class Baslangic
{
    /// <summary>
    /// Sonradan eklenen modüllerin tablolarını mevcut veritabanına ekler (EnsureCreated var olan veritabanına dokunmaz).
    /// EF'in kendi oluşturma betiğinden yalnızca eksik tablolara ait CREATE TABLE / CREATE INDEX komutları çalıştırılır.
    /// </summary>
    /// <summary>
    /// Var olan tablolara sonradan eklenen alanları (sütunları) ekler. Boş bırakılabilen alanlar boş,
    /// zorunlu alanlar türüne uygun varsayılan değerle (false, 0, '') eklenir. Mevcut veri değişmez.
    /// </summary>
    private static async Task EksikSutunlariEkleAsync(AppDbContext db, ILogger log)
    {
        var mevcut = (await db.Database.SqlQueryRaw<string>(
                @"SELECT table_name || '.' || column_name AS ""Value"" FROM information_schema.columns WHERE table_schema = 'public'").ToListAsync())
            .ToHashSet(StringComparer.Ordinal);
        var tablolar = mevcut.Select(x => x[..x.IndexOf('.')]).ToHashSet(StringComparer.Ordinal);
        foreach (var et in db.Model.GetEntityTypes())
        {
            var tablo = et.GetTableName();
            if (tablo is null || !tablolar.Contains(tablo)) continue;
            var so = Microsoft.EntityFrameworkCore.Metadata.StoreObjectIdentifier.Table(tablo, et.GetSchema());
            foreach (var p in et.GetProperties())
            {
                var kolon = p.GetColumnName(so);
                if (kolon is null || mevcut.Contains($"{tablo}.{kolon}")) continue;
                var tip = p.GetColumnType();
                var bos = p.IsColumnNullable(so);
                var varsayilan = bos ? "" : " NOT NULL DEFAULT " + (tip switch
                {
                    "boolean" => "false",
                    "uuid" => "'00000000-0000-0000-0000-000000000000'",
                    "date" => "CURRENT_DATE",
                    _ when tip.StartsWith("timestamp") => "now()",
                    _ when tip.EndsWith("[]") => "ARRAY[]::" + tip,
                    _ when tip.StartsWith("numeric") || tip is "integer" or "bigint" or "smallint" or "real" or "double precision" => "0",
                    _ => "''",
                });
                await db.Database.ExecuteSqlRawAsync($"ALTER TABLE \"{tablo}\" ADD COLUMN IF NOT EXISTS \"{kolon}\" {tip}{varsayilan}");
                log.LogInformation("Yeni alan eklendi: {Tablo}.{Kolon}", tablo, kolon);
            }
        }
    }

    private static async Task EksikTablolariOlusturAsync(AppDbContext db, ILogger log)
    {
        var mevcut = (await db.Database.SqlQueryRaw<string>(
                @"SELECT table_name AS ""Value"" FROM information_schema.tables WHERE table_schema = 'public'").ToListAsync())
            .ToHashSet(StringComparer.Ordinal);
        var betik = db.Database.GenerateCreateScript();
        var eksik = new HashSet<string>(StringComparer.Ordinal);
        foreach (var komut in System.Text.RegularExpressions.Regex.Split(betik, @";\s*\r?\n"))
        {
            var k = komut.Trim();
            if (k.Length == 0) continue;
            var tablo = System.Text.RegularExpressions.Regex.Match(k, @"^CREATE TABLE ""(\w+)""");
            if (tablo.Success)
            {
                if (mevcut.Contains(tablo.Groups[1].Value)) continue;
                eksik.Add(tablo.Groups[1].Value);
                await db.Database.ExecuteSqlRawAsync(k);
                log.LogInformation("Yeni tablo oluşturuldu: {Tablo}", tablo.Groups[1].Value);
                continue;
            }
            var indeks = System.Text.RegularExpressions.Regex.Match(k, @"^CREATE (UNIQUE )?INDEX .* ON ""(\w+)""");
            if (indeks.Success && eksik.Contains(indeks.Groups[2].Value))
                await db.Database.ExecuteSqlRawAsync(k);
        }
    }

    /// <summary>Veritabanını oluşturur, ilk yönetici hesabını açar.</summary>
    public static async Task HazirlaAsync(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Baslangic");

        for (var deneme = 1; ; deneme++)
        {
            try { await db.Database.EnsureCreatedAsync(); break; }
            catch (Exception ex) when (deneme < 10)
            {
                log.LogWarning("Veritabanı hazır değil ({Deneme}/10): {Mesaj}", deneme, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }

        // Sonradan eklenen alanlar (EnsureCreated mevcut tabloyu güncellemez)
        await db.Database.ExecuteSqlRawAsync(
            @"ALTER TABLE ""Kullanicilar"" ADD COLUMN IF NOT EXISTS ""FotoYolu"" text;
              ALTER TABLE ""Kullanicilar"" ADD COLUMN IF NOT EXISTS ""FotoTarihi"" timestamp with time zone;
              CREATE TABLE IF NOT EXISTS ""Ayarlar"" (""Anahtar"" text PRIMARY KEY, ""Deger"" text NOT NULL, ""GuncellemeTarihi"" timestamp with time zone NOT NULL);");

        // Yeni modül tabloları: hata olursa sistem yine açılsın, kayda düşsün
        try
        {
            await EksikTablolariOlusturAsync(db, log);
            await EksikSutunlariEkleAsync(db, log);
            await CukurovaGonullu.Api.Endpoints.MuhasebeEndpoints.VarsayilanlariOlusturAsync(db);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Yeni modül tabloları hazırlanamadı: {Mesaj}", ex.Message);
        }

        if (!await db.OzelGunler.AnyAsync())
        {
            const string muhatap = "ÇUKUROVA KAYMAKAMLIĞINA";
            db.OzelGunler.AddRange(
                new OzelGun { Ad = "Kızılay Haftası", Ay = 10, Gun = 29, SureGun = 7, Muhatap = muhatap,
                    Etkinlik = "Kızılay Haftası kapsamında stant açılması, tanıtım ve kan bağışı etkinliği düzenlenmesi" },
                new OzelGun { Ad = "Dünya Kızılhaç ve Kızılay Günü", Ay = 5, Gun = 8, Muhatap = muhatap,
                    Etkinlik = "tanıtım standı açılması ve gönüllü buluşması düzenlenmesi" },
                new OzelGun { Ad = "Dünya Kan Bağışçıları Günü", Ay = 6, Gun = 14, Muhatap = muhatap,
                    Etkinlik = "kan bağışı aracının konumlandırılarak kan bağışı kampanyası düzenlenmesi" },
                new OzelGun { Ad = "Uluslararası Gönüllüler Günü", Ay = 12, Gun = 5, Muhatap = muhatap,
                    Etkinlik = "gönüllü tanıtım standı açılması ve gönüllü kazanım etkinliği düzenlenmesi" },
                new OzelGun { Ad = "Deprem Haftası", Ay = 3, Gun = 1, SureGun = 7, Muhatap = muhatap,
                    Etkinlik = "afet bilinçlendirme standı açılması ve afet hazırlık eğitimi düzenlenmesi" });
            await db.SaveChangesAsync();
        }

        if (await db.Kullanicilar.AnyAsync()) return;

        var adminAdi = cfg["IlkYonetici:KullaniciAdi"] ?? "admin";
        var adminSifre = cfg["IlkYonetici:Sifre"];
        if (string.IsNullOrWhiteSpace(adminSifre))
        {
            // Yönetici, programdaki "Kayıt olun" ekranından kurulum koduyla oluşturulacak
            log.LogWarning("==== İLK KURULUM ==== Henüz kullanıcı yok. Masaüstü programında \"Kayıt olun\" deyip şu kurulum kodunu girin: {Kod}", IlkKurulum.Kod);
            return;
        }
        if (adminSifre.Length < 10)
            throw new InvalidOperationException("IlkYonetici__Sifre en az 10 karakter olmalı (.env dosyasına bakın) ya da boş bırakıp kayıt ekranını kullanın.");

        var admin = new Kullanici
        {
            KullaniciAdi = adminAdi,
            AdSoyad = cfg["IlkYonetici:AdSoyad"] ?? "Sistem Yöneticisi",
            Rol = Rol.Admin,
            SifreDegismeli = true,
        };
        admin.SifreHash = Sifre.Hashle(admin, adminSifre);
        db.Kullanicilar.Add(admin);
        await db.SaveChangesAsync();
        log.LogInformation("İlk yönetici hesabı oluşturuldu: {Ad}", adminAdi);
    }
}
