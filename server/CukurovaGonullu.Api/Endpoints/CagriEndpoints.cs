using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record CagriIstegi(CagriTipi Tip, string Baslik, string? Aciklama, string? AlanKanGrubu, string? Yer, double? Enlem, double? Boylam);
public record YanitIstegi(YanitDurumu Durum, string? Not, double? Enlem, double? Boylam);

/// <summary>Kan grubu uyumu (eritrosit / tam kan): hangi gruplar hangi hastaya verebilir.</summary>
public static class KanUyumu
{
    public static readonly string[] Gruplar = ["0-", "0+", "A-", "A+", "B-", "B+", "AB-", "AB+"];

    private static readonly Dictionary<string, string[]> VerebilecekGruplar = new()
    {
        ["0-"] = ["0-"],
        ["0+"] = ["0-", "0+"],
        ["A-"] = ["0-", "A-"],
        ["A+"] = ["0-", "0+", "A-", "A+"],
        ["B-"] = ["0-", "B-"],
        ["B+"] = ["0-", "0+", "B-", "B+"],
        ["AB-"] = ["0-", "A-", "B-", "AB-"],
        ["AB+"] = ["0-", "0+", "A-", "A+", "B-", "B+", "AB-", "AB+"],
    };

    /// <summary>"A Rh+", "a rh pozitif", "O-" gibi yazımları "A+", "0-" biçimine çevirir. Tanınmazsa null.</summary>
    public static string? Normallestir(string? g)
    {
        if (string.IsNullOrWhiteSpace(g)) return null;
        var s = g.ToUpperInvariant()
            .Replace("POZİTİF", "+").Replace("POZITIF", "+").Replace("NEGATİF", "-").Replace("NEGATIF", "-")
            .Replace("RH", "").Replace(" ", "").Replace("O", "0");
        return Gruplar.Contains(s) ? s : null;
    }

    public static string[] Uygunlar(string alanGrup) => VerebilecekGruplar.TryGetValue(alanGrup, out var v) ? v : [];
}

public static class CagriEndpoints
{
    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/cagrilar").WithTags("Çağrılar (kan bağışı, afet)").RequireAuthorization();

        // Yeni çağrı: hedef gönüllülere bildirim oluşturur
        g.MapPost("/", async (CagriIstegi i, HttpContext ctx, AppDbContext db, IslemKaydedici log) =>
        {
            if (string.IsNullOrWhiteSpace(i.Baslik)) return Results.Problem("Başlık yazın.", statusCode: 400);
            var c = new Cagri
            {
                Tip = i.Tip, Baslik = i.Baslik.Trim(), Aciklama = i.Aciklama?.Trim(), Yer = i.Yer?.Trim(),
                Enlem = i.Enlem, Boylam = i.Boylam, OlusturanId = ctx.User.Id(),
            };

            var hedef = db.Kullanicilar.Where(k => k.Aktif && k.Rol == Rol.SahaPersoneli);
            if (i.Tip == CagriTipi.KanBagisi)
            {
                var alan = KanUyumu.Normallestir(i.AlanKanGrubu);
                if (alan is null) return Results.Problem("Hastanın kan grubunu seçin.", statusCode: 400);
                c.AlanKanGrubu = alan;
                c.UygunKanGruplari = KanUyumu.Uygunlar(alan).ToList();
                var uygun = c.UygunKanGruplari;
                hedef = hedef.Where(k => k.KanGrubu != null && uygun.Contains(k.KanGrubu));
            }
            var kisiler = await hedef.Select(k => k.Id).ToListAsync();
            c.HedefSayisi = kisiler.Count;
            db.Cagrilar.Add(c);

            var (tur, baslik) = i.Tip == CagriTipi.KanBagisi
                ? ("KanBagisi", $"Acil kan ihtiyacı · {c.AlanKanGrubu}")
                : ("Afet", "Acil toplanma çağrısı");
            var metin = c.Baslik + (string.IsNullOrEmpty(c.Yer) ? "" : $" · {c.Yer}") + (string.IsNullOrEmpty(c.Aciklama) ? "" : $"\n{c.Aciklama}");
            db.Bildirimler.AddRange(kisiler.Select(k => new Bildirim { KullaniciId = k, Tur = tur, Baslik = baslik, Metin = metin, IlgiliId = c.Id }));

            log.Ekle("CagriActi", "Cagri", c.Id, $"{c.Tip} · {c.HedefSayisi} kişi");
            await db.SaveChangesAsync();
            return Results.Ok(new { c.Id, c.HedefSayisi, c.UygunKanGruplari });
        }).RequireAuthorization("GorevYonetim");

        g.MapGet("/", async (bool? acik, AppDbContext db) =>
        {
            var q = db.Cagrilar.AsQueryable();
            if (acik == true) q = q.Where(x => x.Durum == CagriDurumu.Acik);
            return await q.OrderByDescending(x => x.OlusturmaTarihi).Take(100).Select(x => new
            {
                x.Id, x.Tip, x.Baslik, x.Aciklama, x.AlanKanGrubu, x.UygunKanGruplari, x.Yer, x.Durum, x.HedefSayisi,
                x.OlusturmaTarihi, x.KapanisTarihi,
                Geliyor = x.Yanitlar.Count(y => y.Durum == YanitDurumu.Geliyorum || y.Durum == YanitDurumu.Yolda),
                Vardi = x.Yanitlar.Count(y => y.Durum == YanitDurumu.Vardim),
                Gelemiyor = x.Yanitlar.Count(y => y.Durum == YanitDurumu.Gelemiyorum),
            }).ToListAsync();
        }).RequireAuthorization("Ofis");

        g.MapGet("/{id:guid}", async (Guid id, AppDbContext db) =>
        {
            var c = await db.Cagrilar.FindAsync(id);
            if (c is null) return Results.NotFound();
            var yanitlar = await db.CagriYanitlari.Where(y => y.CagriId == id).OrderBy(y => y.Durum).ThenBy(y => y.Tarih)
                .Select(y => new { y.Id, y.Durum, y.Not, y.Enlem, y.Boylam, y.Tarih, y.Kullanici!.AdSoyad, y.Kullanici.Telefon, y.Kullanici.KanGrubu })
                .ToListAsync();
            return Results.Ok(new { cagri = c, yanitlar });
        }).RequireAuthorization("Ofis");

        g.MapPost("/{id:guid}/kapat", async (Guid id, AppDbContext db, IslemKaydedici log) =>
        {
            var c = await db.Cagrilar.FindAsync(id);
            if (c is null) return Results.NotFound();
            if (c.Durum == CagriDurumu.Kapandi) return Results.NoContent();
            c.Durum = CagriDurumu.Kapandi; c.KapanisTarihi = DateTime.UtcNow;
            log.Ekle("CagriKapatti", "Cagri", c.Id);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("GorevYonetim");

        // ---------- Telefon (gönüllü) ----------
        g.MapGet("/benim", async (HttpContext ctx, AppDbContext db) =>
        {
            var ben = ctx.User.Id();
            var ids = db.Bildirimler.Where(b => b.KullaniciId == ben && b.IlgiliId != null).Select(b => b.IlgiliId!.Value);
            return await db.Cagrilar.Where(c => c.Durum == CagriDurumu.Acik && ids.Contains(c.Id))
                .OrderByDescending(c => c.OlusturmaTarihi)
                .Select(c => new
                {
                    c.Id, c.Tip, c.Baslik, c.Aciklama, c.AlanKanGrubu, c.Yer, c.Enlem, c.Boylam, c.OlusturmaTarihi,
                    Yanitim = c.Yanitlar.Where(y => y.KullaniciId == ben).Select(y => (YanitDurumu?)y.Durum).FirstOrDefault()
                }).ToListAsync();
        });

        g.MapPost("/{id:guid}/yanit", async (Guid id, YanitIstegi i, HttpContext ctx, AppDbContext db) =>
        {
            var ben = ctx.User.Id();
            var c = await db.Cagrilar.FindAsync(id);
            if (c is null) return Results.NotFound();
            if (c.Durum != CagriDurumu.Acik) return Results.Problem("Bu çağrı kapandı. Teşekkür ederiz.", statusCode: 409);
            if (!await db.Bildirimler.AnyAsync(b => b.KullaniciId == ben && b.IlgiliId == id)) return Results.Forbid();

            var y = await db.CagriYanitlari.FirstOrDefaultAsync(x => x.CagriId == id && x.KullaniciId == ben);
            if (y is null)
            {
                y = new CagriYaniti { CagriId = id, KullaniciId = ben };
                db.CagriYanitlari.Add(y);
            }
            y.Durum = i.Durum; y.Not = i.Not; y.Enlem = i.Enlem; y.Boylam = i.Boylam; y.Tarih = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(new { y.Id, y.Durum });
        });

        // ---------- Bildirimler (APK çeker) ----------
        var bg = app.MapGroup("/api/bildirimler").WithTags("Bildirimler").RequireAuthorization();
        bg.MapGet("/benim", async (HttpContext ctx, AppDbContext db) =>
        {
            var ben = ctx.User.Id();
            return await db.Bildirimler.Where(x => x.KullaniciId == ben).OrderByDescending(x => x.Tarih).Take(50).ToListAsync();
        });
        bg.MapPost("/{id:guid}/okundu", async (Guid id, HttpContext ctx, AppDbContext db) =>
        {
            var x = await db.Bildirimler.FindAsync(id);
            if (x is null || x.KullaniciId != ctx.User.Id()) return Results.NotFound();
            x.Okundu = true;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }
}
