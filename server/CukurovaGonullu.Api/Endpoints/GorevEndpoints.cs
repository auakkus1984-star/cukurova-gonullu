using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record GorevKalemIstegi(Guid UrunId, decimal Miktar);
public record GorevOlusturIstegi(Guid HaneId, Guid AtananPersonelId, string? Not, List<GorevKalemIstegi> Kalemler);
public record TamamlaIstegi(
    string TeslimAlanAdSoyad, bool KvkkOnay, double Enlem, double Boylam, double? HassasiyetMetre,
    DateTime? CihazSaati, List<Guid>? TeslimEdilmeyenKalemler);
public record IptalIstegi(string Neden);
public record YenidenAtaIstegi(Guid PersonelId);

public static class GorevEndpoints
{
    private static readonly GorevDurumu[] Acik = [GorevDurumu.Atandi, GorevDurumu.Ustlenildi, GorevDurumu.Basladi];

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/gorevler").WithTags("Saha görevleri").RequireAuthorization();

        // ---------- Ofis tarafı ----------
        g.MapPost("/", async (GorevOlusturIstegi i, HttpContext ctx, AppDbContext db, IslemKaydedici log) =>
        {
            if (i.Kalemler is null || i.Kalemler.Count == 0 || i.Kalemler.Any(k => k.Miktar <= 0))
                return Results.Problem("En az bir ürün ve geçerli miktar giriniz.", statusCode: 400);
            if (await db.Haneler.FindAsync(i.HaneId) is not { Aktif: true })
                return Results.Problem("Hane bulunamadı.", statusCode: 400);
            var personel = await db.Kullanicilar.FindAsync(i.AtananPersonelId);
            if (personel is not { Aktif: true, Rol: Rol.SahaPersoneli })
                return Results.Problem("Seçilen kişi aktif saha personeli değil.", statusCode: 400);

            // Stok yeterli mi? (açık görevlerde ayrılmış miktarlar da hesaba katılır)
            var kalemler = i.Kalemler.GroupBy(k => k.UrunId).Select(x => new GorevKalemIstegi(x.Key, x.Sum(y => y.Miktar))).ToList();
            var urunIdler = kalemler.Select(k => k.UrunId).ToList();
            var urunler = await db.Urunler.Where(u => urunIdler.Contains(u.Id)).ToDictionaryAsync(u => u.Id);
            var ayrilmis = await db.GorevKalemleri
                .Where(k => urunIdler.Contains(k.UrunId) && db.Gorevler.Any(gv => gv.Id == k.GorevId && Acik.Contains(gv.Durum)))
                .GroupBy(k => k.UrunId).Select(x => new { x.Key, Toplam = x.Sum(y => y.Miktar) })
                .ToDictionaryAsync(x => x.Key, x => x.Toplam);

            var yetersiz = new List<string>();
            foreach (var k in kalemler)
            {
                if (!urunler.TryGetValue(k.UrunId, out var u) || !u.Aktif)
                    return Results.Problem("Listede bulunamayan bir ürün var.", statusCode: 400);
                var kullanilabilir = u.StokMiktari - ayrilmis.GetValueOrDefault(k.UrunId);
                if (k.Miktar > kullanilabilir) yetersiz.Add($"{u.Ad}: depoda kullanılabilir {kullanilabilir:0.##} {u.Birim}");
            }
            if (yetersiz.Count > 0)
                return Results.Problem("Stok yetersiz — " + string.Join("; ", yetersiz), statusCode: 409);

            var gorev = new Gorev
            {
                HaneId = i.HaneId, AtananPersonelId = i.AtananPersonelId, OlusturanId = ctx.User.Id(), Not = i.Not,
                Kalemler = kalemler.Select(k => new GorevKalemi { UrunId = k.UrunId, Miktar = k.Miktar }).ToList(),
            };
            db.Gorevler.Add(gorev);
            await db.SaveChangesAsync();
            log.Ekle("Olusturdu", "Gorev", gorev.Id, $"{gorev.GorevNo} → {personel.AdSoyad}");
            db.Bildirimler.Add(new Bildirim
            {
                KullaniciId = personel.Id, Tur = "Gorev", Baslik = $"Yeni teslimat görevi · {gorev.GorevNo}",
                Metin = "Görevlerim ekranından ayrıntılara bakıp üstlenebilirsiniz.", IlgiliId = gorev.Id
            });
            await db.SaveChangesAsync();

            var mukerrer = await HaneDepoEndpoints.MukerrerAsync(db, i.HaneId, 30);
            return Results.Ok(new { gorev.Id, gorevNo = gorev.GorevNo, mukerrerUyari = mukerrer });
        }).RequireAuthorization("GorevYonetim");

        // Pano ve liste. ?durum=Tamamlandi&tarih=2026-11-28
        g.MapGet("/", async (GorevDurumu? durum, Guid? personelId, DateOnly? tarih, AppDbContext db) =>
        {
            var q = db.Gorevler.AsQueryable();
            if (durum is not null) q = q.Where(x => x.Durum == durum);
            if (personelId is not null) q = q.Where(x => x.AtananPersonelId == personelId);
            if (tarih is not null)
            {
                var bas = Turkiye.GunBaslangiciUtc(tarih.Value);
                var son = bas.AddDays(1);
                q = q.Where(x => (x.OlusturmaTarihi >= bas && x.OlusturmaTarihi < son) || (x.TamamlanmaTarihi >= bas && x.TamamlanmaTarihi < son));
            }
            return await Listele(q.OrderByDescending(x => x.Sira).Take(300));
        }).RequireAuthorization("Ofis");

        // ---------- El terminali ----------
        g.MapGet("/benim", async (HttpContext ctx, AppDbContext db) =>
        {
            var ben = ctx.User.Id();
            var bugun = Turkiye.GunBaslangiciUtc(Turkiye.Bugun());
            var q = db.Gorevler.Where(x => x.AtananPersonelId == ben &&
                (Acik.Contains(x.Durum) || (x.Durum == GorevDurumu.Tamamlandi && x.TamamlanmaTarihi >= bugun)));
            return await Listele(q.OrderBy(x => x.Durum == GorevDurumu.Tamamlandi).ThenBy(x => x.Sira));
        });

        g.MapGet("/{id:guid}", async (Guid id, HttpContext ctx, AppDbContext db) =>
        {
            var gorev = await db.Gorevler
                .Include(x => x.Hane).Include(x => x.AtananPersonel)
                .Include(x => x.Kalemler).ThenInclude(k => k.Urun)
                .Include(x => x.Medyalar)
                .AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id);
            if (gorev is null) return Results.NotFound();
            if (!Yetkili(ctx, gorev)) return Results.Forbid();
            return Results.Ok(Detay(gorev));
        });

        g.MapPost("/{id:guid}/ustlen", (Guid id, HttpContext ctx, AppDbContext db, IslemKaydedici log) =>
            DurumDegistir(id, ctx, db, log, GorevDurumu.Atandi, GorevDurumu.Ustlenildi, x => x.UstlenmeTarihi = DateTime.UtcNow));

        g.MapPost("/{id:guid}/basla", (Guid id, HttpContext ctx, AppDbContext db, IslemKaydedici log) =>
            DurumDegistir(id, ctx, db, log, GorevDurumu.Ustlenildi, GorevDurumu.Basladi, x => x.BaslamaTarihi = DateTime.UtcNow));

        // Fotoğraf / video / imza yükleme. istemciId: telefonun ürettiği kimlik; aynı dosya iki kez gelirse tekrar kaydedilmez.
        g.MapPost("/{id:guid}/medya", async (Guid id, [FromForm] MedyaTipi tip, [FromForm] Guid? istemciId,
            [FromForm] DateTime? cekimTarihi, IFormFile dosya, HttpContext ctx, AppDbContext db, MedyaDeposu depo, CancellationToken ct) =>
        {
            var gorev = await db.Gorevler.FindAsync([id], ct);
            if (gorev is null) return Results.NotFound();
            if (gorev.AtananPersonelId != ctx.User.Id()) return Results.Forbid();
            if (istemciId is not null && await db.GorevMedyalari.FindAsync([istemciId.Value], ct) is { } mevcut)
                return mevcut.GorevId == id ? Results.Ok(new { mevcut.Id, mevcut.Tip }) : Results.Conflict();
            if (gorev.Durum != GorevDurumu.Basladi)
                return Results.Problem("Medya yalnızca başlamış göreve eklenebilir.", statusCode: 409);

            var (maxBayt, turler) = MedyaDeposu.Kurallar[tip];
            if (!turler.Contains(dosya.ContentType)) return Results.Problem($"Bu dosya türü kabul edilmiyor: {dosya.ContentType}", statusCode: 415);
            if (dosya.Length == 0 || dosya.Length > maxBayt) return Results.Problem($"Dosya en fazla {maxBayt / 1024 / 1024} MB olabilir.", statusCode: 413);
            var adet = await db.GorevMedyalari.CountAsync(m => m.GorevId == id && m.Tip == tip, ct);
            var sinir = tip switch { MedyaTipi.Foto => 5, MedyaTipi.Video => 2, _ => 3 };
            if (adet >= sinir) return Results.Problem($"Bu görev için en fazla {sinir} {tip} yüklenebilir.", statusCode: 409);

            var yol = await depo.KaydetAsync(id, dosya, ct);
            var m = new GorevMedya
            {
                Id = istemciId ?? Guid.NewGuid(), GorevId = id, Tip = tip, DosyaYolu = yol, IcerikTipi = dosya.ContentType,
                Boyut = dosya.Length, CekimTarihi = cekimTarihi?.ToUniversalTime(), YukleyenId = ctx.User.Id(),
            };
            db.GorevMedyalari.Add(m);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { m.Id, m.Tip });
        }).DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(80 * 1024 * 1024));

        // Teslimatı bitir: imza + en az 1 foto + konum + KVKK onayı zorunlu. Stok otomatik düşer.
        g.MapPost("/{id:guid}/tamamla", async (Guid id, TamamlaIstegi i, HttpContext ctx, AppDbContext db, IslemKaydedici log) =>
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            // Aynı anda iki kez "bitir" gelirse ikincisi bekler, stok iki kez düşmez
            await db.Database.ExecuteSqlInterpolatedAsync($@"SELECT 1 FROM ""Gorevler"" WHERE ""Id"" = {id} FOR UPDATE");
            var gorev = await db.Gorevler.Include(x => x.Kalemler).Include(x => x.Medyalar).FirstOrDefaultAsync(x => x.Id == id);
            if (gorev is null) return Results.NotFound();
            if (gorev.AtananPersonelId != ctx.User.Id()) return Results.Forbid();
            if (gorev.Durum == GorevDurumu.Tamamlandi) return Results.Ok(new { gorev.Id, gorev.Durum }); // çevrimdışı tekrar gönderim
            if (gorev.Durum != GorevDurumu.Basladi) return Results.Problem("Görev başlatılmamış.", statusCode: 409);

            var eksik = new List<string>();
            if (!gorev.Medyalar.Any(m => m.Tip == MedyaTipi.Imza)) eksik.Add("imza");
            if (!gorev.Medyalar.Any(m => m.Tip == MedyaTipi.Foto)) eksik.Add("en az 1 fotoğraf");
            if (!i.KvkkOnay) eksik.Add("KVKK onayı");
            if (string.IsNullOrWhiteSpace(i.TeslimAlanAdSoyad)) eksik.Add("teslim alan ad soyad");
            if (i.Enlem is < -90 or > 90 || i.Boylam is < -180 or > 180 || (i.Enlem == 0 && i.Boylam == 0)) eksik.Add("konum");
            if (eksik.Count > 0) return Results.Problem("Eksik: " + string.Join(", ", eksik), statusCode: 400);

            var verilmeyen = i.TeslimEdilmeyenKalemler ?? new();
            foreach (var k in gorev.Kalemler)
            {
                k.TeslimEdildi = !verilmeyen.Contains(k.Id);
                if (!k.TeslimEdildi) continue;
                await db.Urunler.Where(u => u.Id == k.UrunId)
                    .ExecuteUpdateAsync(s => s.SetProperty(u => u.StokMiktari, u => u.StokMiktari - k.Miktar));
                db.StokHareketleri.Add(new StokHareketi
                {
                    UrunId = k.UrunId, Miktar = -k.Miktar, Tip = StokHareketTipi.Cikis, GorevId = gorev.Id,
                    KullaniciId = ctx.User.Id(), Aciklama = $"Teslimat {gorev.GorevNo}", FisNo = gorev.GorevNo
                });
            }

            gorev.Durum = GorevDurumu.Tamamlandi;
            gorev.TamamlanmaTarihi = DateTime.UtcNow;
            gorev.TeslimAlanAdSoyad = i.TeslimAlanAdSoyad.Trim();
            gorev.TeslimKvkkOnay = true;
            gorev.TeslimEnlem = i.Enlem; gorev.TeslimBoylam = i.Boylam;
            gorev.TeslimKonumHassasiyetMetre = i.HassasiyetMetre;
            gorev.TeslimCihazSaati = i.CihazSaati?.ToUniversalTime();
            log.Ekle("Tamamladi", "Gorev", gorev.Id, gorev.GorevNo);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok(new { gorev.Id, gorev.Durum });
        });

        g.MapPost("/{id:guid}/iptal", async (Guid id, IptalIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var gorev = await db.Gorevler.FindAsync(id);
            if (gorev is null) return Results.NotFound();
            if (!Acik.Contains(gorev.Durum)) return Results.Problem("Bu görev iptal edilemez.", statusCode: 409);
            gorev.Durum = GorevDurumu.Iptal; gorev.IptalNedeni = i.Neden;
            log.Ekle("IptalEtti", "Gorev", gorev.Id, i.Neden);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("GorevYonetim");

        g.MapPost("/{id:guid}/yeniden-ata", async (Guid id, YenidenAtaIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var gorev = await db.Gorevler.FindAsync(id);
            if (gorev is null) return Results.NotFound();
            if (gorev.Durum is not (GorevDurumu.Atandi or GorevDurumu.Ustlenildi))
                return Results.Problem("Başlamış görev başkasına aktarılamaz.", statusCode: 409);
            if (await db.Kullanicilar.FindAsync(i.PersonelId) is not { Aktif: true, Rol: Rol.SahaPersoneli } p)
                return Results.Problem("Seçilen kişi aktif saha personeli değil.", statusCode: 400);
            gorev.AtananPersonelId = p.Id; gorev.Durum = GorevDurumu.Atandi; gorev.UstlenmeTarihi = null;
            log.Ekle("YenidenAtadi", "Gorev", gorev.Id, p.AdSoyad);
            db.Bildirimler.Add(new Bildirim
            {
                KullaniciId = p.Id, Tur = "Gorev", Baslik = $"Size aktarılan görev · {gorev.GorevNo}",
                Metin = "Görevlerim ekranından ayrıntılara bakıp üstlenebilirsiniz.", IlgiliId = gorev.Id
            });
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("GorevYonetim");

        // Medya dosyasını getir (ofis veya görevin sahibi)
        app.MapGet("/api/medya/{id:guid}", async (Guid id, HttpContext ctx, AppDbContext db, MedyaDeposu depo, IslemKaydedici log) =>
        {
            var m = await db.GorevMedyalari.FindAsync(id);
            if (m is null) return Results.NotFound();
            var gorev = await db.Gorevler.FindAsync(m.GorevId);
            if (gorev is null || !Yetkili(ctx, gorev)) return Results.Forbid();
            var yol = depo.TamYol(m.DosyaYolu);
            if (!File.Exists(yol)) return Results.NotFound();
            log.Ekle("Goruntuledi", "GorevMedya", m.Id);
            await db.SaveChangesAsync();
            return Results.File(yol, m.IcerikTipi, enableRangeProcessing: true);
        }).RequireAuthorization().WithTags("Saha görevleri");
    }

    private static bool Yetkili(HttpContext ctx, Gorev g) =>
        ctx.User.OfisRoluMu() || g.AtananPersonelId == ctx.User.Id();

    private static async Task<IResult> DurumDegistir(Guid id, HttpContext ctx, AppDbContext db, IslemKaydedici log,
        GorevDurumu beklenen, GorevDurumu yeni, Action<Gorev> ek)
    {
        var gorev = await db.Gorevler.FindAsync(id);
        if (gorev is null) return Results.NotFound();
        if (gorev.AtananPersonelId != ctx.User.Id()) return Results.Forbid();
        if (gorev.Durum == yeni) return Results.Ok(new { gorev.Id, gorev.Durum }); // tekrar gönderim
        if (gorev.Durum != beklenen) return Results.Problem($"Görev şu an '{gorev.Durum}' durumunda.", statusCode: 409);
        gorev.Durum = yeni;
        ek(gorev);
        log.Ekle(yeni.ToString(), "Gorev", gorev.Id);
        await db.SaveChangesAsync();
        return Results.Ok(new { gorev.Id, gorev.Durum });
    }

    private static async Task<object> Listele(IQueryable<Gorev> q) => await q.Select(x => new
    {
        x.Id, GorevNo = "GT-" + x.Sira, x.Durum, x.Not, x.OlusturmaTarihi, x.UstlenmeTarihi, x.BaslamaTarihi, x.TamamlanmaTarihi,
        Hane = new { x.Hane!.Id, x.Hane.DosyaNo, x.Hane.Adres, x.Hane.Mahalle, x.Hane.Ilce, x.Hane.Telefon, x.Hane.Enlem, x.Hane.Boylam },
        Personel = new { x.AtananPersonel!.Id, x.AtananPersonel.AdSoyad },
        Kalemler = x.Kalemler.Select(k => new { k.Id, k.UrunId, k.Urun!.Ad, k.Urun.Birim, k.Miktar, k.TeslimEdildi }),
        FotoSayisi = x.Medyalar.Count(m => m.Tip == MedyaTipi.Foto),
        VideoSayisi = x.Medyalar.Count(m => m.Tip == MedyaTipi.Video),
        ImzaVar = x.Medyalar.Any(m => m.Tip == MedyaTipi.Imza),
    }).AsSplitQuery().ToListAsync();

    private static object Detay(Gorev x) => new
    {
        x.Id, x.GorevNo, x.Durum, x.Not, x.OlusturmaTarihi, x.UstlenmeTarihi, x.BaslamaTarihi, x.TamamlanmaTarihi, x.IptalNedeni,
        Hane = x.Hane, Personel = new { x.AtananPersonel!.Id, x.AtananPersonel.AdSoyad, x.AtananPersonel.Telefon },
        Kalemler = x.Kalemler.Select(k => new { k.Id, k.UrunId, k.Urun!.Ad, k.Urun.Birim, k.Miktar, k.TeslimEdildi }),
        Teslim = x.Durum == GorevDurumu.Tamamlandi ? new
        {
            x.TeslimAlanAdSoyad, x.TeslimKvkkOnay, x.TeslimEnlem, x.TeslimBoylam, x.TeslimKonumHassasiyetMetre, x.TeslimCihazSaati
        } : null,
        Medyalar = x.Medyalar.OrderBy(m => m.YuklemeTarihi).Select(m => new { m.Id, m.Tip, m.IcerikTipi, m.Boyut, m.CekimTarihi, Adres = $"/api/medya/{m.Id}" }),
    };
}

public static class Turkiye
{
    private static readonly TimeZoneInfo Bolge = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    public static TimeZoneInfo Saat => Bolge;
    public static DateOnly Bugun() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Bolge));
    public static DateTime GunBaslangiciUtc(DateOnly gun) =>
        TimeZoneInfo.ConvertTimeToUtc(gun.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), Bolge);
}
