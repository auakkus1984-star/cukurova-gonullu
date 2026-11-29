using System.Globalization;
using System.Security.Cryptography;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record SaatIstegi(Guid KullaniciId, DateOnly Tarih, decimal Saat, string Tur, string Aciklama);
public record BelgeIstegi(Guid KullaniciId, int Yil);

/// <summary>Grafik serileri, denetim izi, gönüllü saatleri / teşekkür belgesi ve yıllık faaliyet raporu.</summary>
public static class RaporEkEndpoints
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static void Map(WebApplication app)
    {
        // ======================= Muhasebe: haftalık / aylık / yıllık seri =======================
        app.MapGet("/api/muhasebe/seri", async (string? periyot, AppDbContext db) =>
        {
            var bugun = Turkiye.Bugun();
            var kovalar = new List<(string Etiket, DateOnly Bas, DateOnly Bit)>();
            switch (periyot)
            {
                case "hafta":
                    var pazartesi = bugun.AddDays(-(((int)bugun.DayOfWeek + 6) % 7));
                    for (var i = 11; i >= 0; i--)
                    {
                        var b = pazartesi.AddDays(-7 * i);
                        kovalar.Add(($"{b:dd.MM}", b, b.AddDays(6)));
                    }
                    break;
                case "yil":
                    for (var y = bugun.Year - 4; y <= bugun.Year; y++)
                        kovalar.Add((y.ToString(), new DateOnly(y, 1, 1), new DateOnly(y, 12, 31)));
                    break;
                default:
                    var ay = new DateOnly(bugun.Year, bugun.Month, 1);
                    for (var i = 11; i >= 0; i--)
                    {
                        var b = ay.AddMonths(-i);
                        kovalar.Add((b.ToString("MMM yy", Tr), b, b.AddMonths(1).AddDays(-1)));
                    }
                    break;
            }
            var bas = kovalar[0].Bas;
            var kayitlar = await db.MaliKayitlar.Where(k => !k.Iptal && k.Tarih >= bas && k.Tur != KayitTuru.Virman)
                .Select(k => new { k.Tarih, k.Tur, k.Tutar }).ToListAsync();
            return kovalar.Select(k => new
            {
                k.Etiket, Baslangic = k.Bas, Bitis = k.Bit,
                Gelir = kayitlar.Where(x => x.Tur == KayitTuru.Gelir && x.Tarih >= k.Bas && x.Tarih <= k.Bit).Sum(x => x.Tutar),
                Gider = kayitlar.Where(x => x.Tur == KayitTuru.Gider && x.Tarih >= k.Bas && x.Tarih <= k.Bit).Sum(x => x.Tutar),
            });
        }).RequireAuthorization("Muhasebe").WithTags("Muhasebe");

        // ======================= Denetim izi =======================
        var d = app.MapGroup("/api/islem-kayitlari").WithTags("Denetim izi").RequireAuthorization("Yonetici");

        d.MapGet("/", async (DateOnly? baslangic, DateOnly? bitis, Guid? kullaniciId, string? varlik, string? ara, int? sayfa, AppDbContext db) =>
        {
            var q = db.IslemKayitlari.AsQueryable();
            if (baslangic is { } b) { var u = Turkiye.GunBaslangiciUtc(b); q = q.Where(x => x.Tarih >= u); }
            if (bitis is { } t) { var u = Turkiye.GunBaslangiciUtc(t.AddDays(1)); q = q.Where(x => x.Tarih < u); }
            if (kullaniciId is not null) q = q.Where(x => x.KullaniciId == kullaniciId);
            if (!string.IsNullOrWhiteSpace(varlik)) q = q.Where(x => x.Varlik == varlik);
            if (!string.IsNullOrWhiteSpace(ara))
            {
                var a = $"%{ara.Trim()}%";
                q = q.Where(x => EF.Functions.ILike(x.Islem, a) || (x.Detay != null && EF.Functions.ILike(x.Detay, a)) || (x.VarlikId != null && EF.Functions.ILike(x.VarlikId, a)));
            }
            var toplam = await q.CountAsync();
            var s = Math.Max(1, sayfa ?? 1);
            var liste = await q.OrderByDescending(x => x.Id).Skip((s - 1) * 500).Take(500)
                .GroupJoin(db.Kullanicilar, x => x.KullaniciId, k => k.Id, (x, ks) => new { x, ks })
                .SelectMany(z => z.ks.DefaultIfEmpty(), (z, k) => new
                {
                    z.x.Id, z.x.Tarih, z.x.Islem, z.x.Varlik, z.x.VarlikId, z.x.Detay, z.x.IpAdresi, z.x.KullaniciId,
                    Kullanici = k != null ? k.AdSoyad : "Sistem / ziyaretçi",
                }).ToListAsync();
            return new { Toplam = toplam, Sayfa = s, Kayitlar = liste.OrderByDescending(x => x.Id) };
        });

        d.MapGet("/secenekler", async (AppDbContext db) => new
        {
            Varliklar = await db.IslemKayitlari.Select(x => x.Varlik).Distinct().OrderBy(x => x).ToListAsync(),
            Kullanicilar = await db.Kullanicilar.OrderBy(k => k.AdSoyad).Select(k => new { k.Id, k.AdSoyad }).ToListAsync(),
        });

        // ======================= Gönüllü saatleri =======================
        var g = app.MapGroup("/api/gonullu-saatleri").WithTags("Gönüllü saatleri").RequireAuthorization("Ofis");

        g.MapGet("/", async (int? yil, AppDbContext db) =>
        {
            var y = yil ?? Turkiye.Bugun().Year;
            return await SiralamaAsync(db, new DateOnly(y, 1, 1), new DateOnly(y, 12, 31));
        });

        g.MapGet("/{kullaniciId:guid}", async (Guid kullaniciId, int? yil, AppDbContext db) =>
        {
            var y = yil ?? Turkiye.Bugun().Year;
            return await AyrintiAsync(db, kullaniciId, new DateOnly(y, 1, 1), new DateOnly(y, 12, 31));
        });

        g.MapPost("/", async (SaatIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            if (i.Saat <= 0 || i.Saat > 24) return Results.Problem("Saat 0 ile 24 arasında olmalı.", statusCode: 400);
            if (string.IsNullOrWhiteSpace(i.Aciklama)) return Results.Problem("Ne iş yapıldığını kısaca yazın.", statusCode: 400);
            if (await db.Kullanicilar.FindAsync(i.KullaniciId) is null) return Results.Problem("Gönüllü bulunamadı.", statusCode: 400);
            var s = new GonulluSaati
            {
                KullaniciId = i.KullaniciId, Tarih = i.Tarih, Saat = Math.Round(i.Saat, 2),
                Tur = string.IsNullOrWhiteSpace(i.Tur) ? "Etkinlik" : i.Tur.Trim(), Aciklama = i.Aciklama.Trim(), GirenId = h.User.Id(),
            };
            db.GonulluSaatleri.Add(s);
            log.Ekle("SaatEkledi", "GonulluSaati", s.Id, $"{s.Saat} saat · {s.Aciklama}");
            await db.SaveChangesAsync();
            return Results.Ok(new { s.Id });
        }).RequireAuthorization("GorevYonetim");

        g.MapDelete("/{id:guid}", async (Guid id, AppDbContext db, IslemKaydedici log) =>
        {
            var s = await db.GonulluSaatleri.FindAsync(id);
            if (s is null) return Results.NotFound();
            db.GonulluSaatleri.Remove(s);
            log.Ekle("SaatSildi", "GonulluSaati", id, $"{s.Saat} saat · {s.Aciklama}");
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("GorevYonetim");

        // ======================= Teşekkür belgesi =======================
        app.MapPost("/api/belgeler", async (BelgeIstegi i, HttpContext h, AppDbContext db, IConfiguration cfg, IslemKaydedici log) =>
        {
            var k = await db.Kullanicilar.FindAsync(i.KullaniciId);
            if (k is null) return Results.NotFound();
            var sira = await SiralamaAsync(db, new DateOnly(i.Yil, 1, 1), new DateOnly(i.Yil, 12, 31), i.KullaniciId);
            var s = sira.FirstOrDefault();
            var b = new TesekkurBelgesi
            {
                Kod = YeniKod(), KullaniciId = k.Id, AdSoyad = k.AdSoyad, Yil = i.Yil,
                Saat = s?.Toplam ?? 0, TeslimatSayisi = s?.TeslimatSayisi ?? 0, CagriKatilim = s?.CagriKatilim ?? 0, OlusturanId = h.User.Id(),
            };
            db.TesekkurBelgeleri.Add(b);
            log.Ekle("BelgeVerdi", "TesekkurBelgesi", b.Id, $"{b.AdSoyad} {b.Yil} · {b.Kod}");
            await db.SaveChangesAsync();
            return Results.Ok(new
            {
                b.Kod, b.AdSoyad, b.Yil, b.Saat, b.TeslimatSayisi, b.CagriKatilim, b.OlusturmaTarihi,
                Baskan = YaziEndpoints.Baskan(cfg),
                DogrulamaAdresi = $"https://api.kizilaycukurovagonullu.com.tr/dogrula/{b.Kod}",
            });
        }).RequireAuthorization("GorevYonetim").WithTags("Gönüllü saatleri");

        // Herkese açık doğrulama: belgenin üzerindeki kod
        app.MapGet("/dogrula/{kod}", async (string kod, AppDbContext db) =>
        {
            var b = await db.TesekkurBelgeleri.FirstOrDefaultAsync(x => x.Kod == kod.Trim().ToUpperInvariant());
            var govde = b is null
                ? "<div class='k kotu'><h1>Belge bulunamadı</h1><p>Bu doğrulama koduna ait bir teşekkür belgesi kaydı yok. Kodu kontrol edin.</p></div>"
                : $"<div class='k'><div class='t'>✓</div><h1>Belge geçerlidir</h1><p><b>{System.Net.WebUtility.HtmlEncode(b.AdSoyad)}</b>, Türk Kızılay Adana Çukurova Şubesi'nde " +
                  $"<b>{b.Yil}</b> yılında <b>{b.Saat.ToString("0.#", Tr)} saat</b> gönüllü hizmet vermiştir.</p>" +
                  $"<p class='s'>Belge kodu {b.Kod} · Düzenlenme {b.OlusturmaTarihi.AddHours(3):dd.MM.yyyy}</p></div>";
            var html = "<!DOCTYPE html><html lang='tr'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>" +
                       "<title>Belge doğrulama · Kızılay Çukurova</title><style>body{margin:0;font-family:system-ui,Segoe UI,sans-serif;background:#F5F3F1;color:#1F1A1B}" +
                       "header{background:#B3122B;color:#fff;padding:22px;text-align:center}header b{display:block;font-size:20px}" +
                       ".k{max-width:520px;margin:28px auto;background:#fff;border-radius:16px;padding:26px;box-shadow:0 4px 18px rgba(0,0,0,.07);text-align:center}" +
                       ".t{width:72px;height:72px;border-radius:50%;background:#E3F3E9;color:#1E7B45;font-size:40px;display:grid;place-items:center;margin:0 auto 12px}" +
                       ".kotu h1{color:#B3122B}.s{color:#6E6466;font-size:13px}</style></head><body><header><b>TÜRK KIZILAY</b>Adana Çukurova Şubesi · Belge doğrulama</header>" +
                       govde + "</body></html>";
            return Results.Content(html, "text/html; charset=utf-8");
        }).AllowAnonymous().RequireRateLimiting("basvuru").ExcludeFromDescription();

        // ======================= Yıllık faaliyet raporu =======================
        app.MapGet("/api/faaliyet-raporu", async (DateOnly baslangic, DateOnly bitis, AppDbContext db) =>
        {
            if (bitis < baslangic) return Results.Problem("Bitiş tarihi başlangıçtan önce olamaz.", statusCode: 400);
            var bU = Turkiye.GunBaslangiciUtc(baslangic);
            var sU = Turkiye.GunBaslangiciUtc(bitis.AddDays(1));

            // Gönüllüler
            var sahaAktif = await db.Kullanicilar.CountAsync(k => k.Aktif && k.Rol == Rol.SahaPersoneli);
            var yeniGonullu = await db.Kullanicilar.CountAsync(k => k.Rol == Rol.SahaPersoneli && k.OlusturmaTarihi >= bU && k.OlusturmaTarihi < sU);
            var basvurular = await db.Basvurular.Where(x => x.BasvuruTarihi >= bU && x.BasvuruTarihi < sU).GroupBy(x => x.Durum)
                .Select(gr => new { gr.Key, Adet = gr.Count() }).ToListAsync();
            var saatler = await SiralamaAsync(db, baslangic, bitis);

            // Saha teslimatları
            var teslimatlar = await db.Gorevler.Where(x => x.Durum == GorevDurumu.Tamamlandi && x.TamamlanmaTarihi >= bU && x.TamamlanmaTarihi < sU)
                .Select(x => new { x.HaneId, x.TamamlanmaTarihi, Kisi = x.Hane!.KisiSayisi }).ToListAsync();
            var haneler = teslimatlar.GroupBy(x => x.HaneId).Select(gr => gr.First()).ToList();
            var dagitilan = await db.GorevKalemleri
                .Where(k => k.TeslimEdildi && db.Gorevler.Any(x => x.Id == k.GorevId && x.Durum == GorevDurumu.Tamamlandi && x.TamamlanmaTarihi >= bU && x.TamamlanmaTarihi < sU))
                .GroupBy(k => new { k.Urun!.Ad, k.Urun.Birim })
                .Select(gr => new { gr.Key.Ad, gr.Key.Birim, Miktar = gr.Sum(k => k.Miktar) })
                .OrderByDescending(x => x.Miktar).Take(12).ToListAsync();

            // Depo ve bağışlar
            var stok = await db.StokHareketleri.Where(x => x.Tarih >= bU && x.Tarih < sU).GroupBy(x => x.Tip)
                .Select(gr => new { gr.Key, Adet = gr.Count() }).ToListAsync();
            var ayniBagis = await db.StokHareketleri.CountAsync(x => x.Tarih >= bU && x.Tarih < sU && x.Tip == StokHareketTipi.Giris && x.BagisciId != null);
            var yeniBagisci = await db.Bagiscilar.CountAsync(x => x.OlusturmaTarihi >= bU && x.OlusturmaTarihi < sU);

            // Çağrılar
            var cagrilar = await db.Cagrilar.Where(x => x.OlusturmaTarihi >= bU && x.OlusturmaTarihi < sU).Select(x => new { x.Id, x.Tip }).ToListAsync();
            var cagriIdler = cagrilar.Select(x => x.Id).ToList();
            var yanitlar = await db.CagriYanitlari.Where(x => cagriIdler.Contains(x.CagriId)).GroupBy(x => x.Durum)
                .Select(gr => new { gr.Key, Adet = gr.Count() }).ToListAsync();

            // Mali özet
            var mali = await db.MaliKayitlar.Where(x => !x.Iptal && x.Tarih >= baslangic && x.Tarih <= bitis && x.Tur != KayitTuru.Virman)
                .Select(x => new { x.Tarih, x.Tur, x.Tutar }).ToListAsync();
            var makbuz = await db.BagisMakbuzlari.Where(x => !x.Iptal && x.Tarih >= baslangic && x.Tarih <= bitis)
                .GroupBy(x => 1).Select(gr => new { Adet = gr.Count(), Toplam = gr.Sum(x => x.Tutar) }).FirstOrDefaultAsync();
            var aidat = await db.UyeAidatlari.Where(x => !x.Iptal && x.OdemeTarihi >= baslangic && x.OdemeTarihi <= bitis).SumAsync(x => (decimal?)x.Tutar) ?? 0;

            // Kurumsal
            var toplantilar = await db.Toplantilar.Where(x => x.Tarih >= bU && x.Tarih < sU).GroupBy(x => x.Tur)
                .Select(gr => new { gr.Key, Adet = gr.Count() }).ToListAsync();
            var yazilar = await db.ResmiYazilar.CountAsync(x => x.OlusturmaTarihi >= bU && x.OlusturmaTarihi < sU);
            var evrak = await db.Evraklar.Where(x => x.KayitTarihi >= bU && x.KayitTarihi < sU).GroupBy(x => x.Yon)
                .Select(gr => new { gr.Key, Adet = gr.Count() }).ToListAsync();

            // Aylara göre (teslimat sayısı, gelir, gider)
            var aylar = new List<object>();
            for (var a = new DateOnly(baslangic.Year, baslangic.Month, 1); a <= bitis; a = a.AddMonths(1))
            {
                var son = a.AddMonths(1).AddDays(-1);
                var aB = Turkiye.GunBaslangiciUtc(a); var aS = Turkiye.GunBaslangiciUtc(son.AddDays(1));
                aylar.Add(new
                {
                    Etiket = a.ToString("MMM yy", Tr),
                    Teslimat = teslimatlar.Count(x => x.TamamlanmaTarihi >= aB && x.TamamlanmaTarihi < aS),
                    Gelir = mali.Where(x => x.Tur == KayitTuru.Gelir && x.Tarih >= a && x.Tarih <= son).Sum(x => x.Tutar),
                    Gider = mali.Where(x => x.Tur == KayitTuru.Gider && x.Tarih >= a && x.Tarih <= son).Sum(x => x.Tutar),
                });
            }

            return Results.Ok(new
            {
                Baslangic = baslangic, Bitis = bitis,
                Gonullu = new
                {
                    AktifSaha = sahaAktif, Yeni = yeniGonullu,
                    Basvuru = basvurular.Sum(x => x.Adet),
                    BasvuruOnay = basvurular.Where(x => x.Key == BasvuruDurumu.Onaylandi).Sum(x => x.Adet),
                    ToplamSaat = saatler.Sum(x => x.Toplam),
                    HizmetVeren = saatler.Count(x => x.Toplam > 0),
                    EnEmektar = saatler.Where(x => x.Toplam > 0).Take(10).Select(x => new { x.AdSoyad, x.Toplam, x.TeslimatSayisi, x.CagriKatilim }),
                },
                Saha = new
                {
                    Teslimat = teslimatlar.Count, Hane = haneler.Count, Kisi = haneler.Sum(x => x.Kisi),
                    Dagitilan = dagitilan,
                },
                Depo = new
                {
                    Giris = stok.Where(x => x.Key == StokHareketTipi.Giris).Sum(x => x.Adet),
                    Cikis = stok.Where(x => x.Key == StokHareketTipi.Cikis).Sum(x => x.Adet),
                    Sayim = stok.Where(x => x.Key == StokHareketTipi.Sayim).Sum(x => x.Adet),
                    AyniBagis = ayniBagis, YeniBagisci = yeniBagisci,
                },
                Cagri = new
                {
                    Kan = cagrilar.Count(x => x.Tip == CagriTipi.KanBagisi), Afet = cagrilar.Count(x => x.Tip == CagriTipi.Afet),
                    Geliyorum = yanitlar.Where(x => x.Key is YanitDurumu.Geliyorum or YanitDurumu.Yolda or YanitDurumu.Vardim).Sum(x => x.Adet),
                    Vardim = yanitlar.Where(x => x.Key == YanitDurumu.Vardim).Sum(x => x.Adet),
                },
                Mali = new
                {
                    Gelir = mali.Where(x => x.Tur == KayitTuru.Gelir).Sum(x => x.Tutar),
                    Gider = mali.Where(x => x.Tur == KayitTuru.Gider).Sum(x => x.Tutar),
                    MakbuzAdet = makbuz?.Adet ?? 0, MakbuzToplam = makbuz?.Toplam ?? 0, Aidat = aidat,
                },
                Kurumsal = new
                {
                    Toplanti = toplantilar.Sum(x => x.Adet),
                    ToplantiTurleri = toplantilar.Select(x => new { Tur = x.Key.ToString(), x.Adet }),
                    ResmiYazi = yazilar,
                    GelenEvrak = evrak.Where(x => x.Key == EvrakYonu.Gelen).Sum(x => x.Adet),
                    GidenEvrak = evrak.Where(x => x.Key == EvrakYonu.Giden).Sum(x => x.Adet),
                },
                Aylar = aylar,
            });
        }).RequireAuthorization("Muhasebe").WithTags("Raporlar");
    }

    // ------------------------------------------------------------------ yardımcılar
    public record SaatSatiri(Guid KullaniciId, string AdSoyad, string? KartNo, int TeslimatSayisi, decimal TeslimatSaat,
        int CagriKatilim, decimal CagriSaat, decimal ManuelSaat, decimal Toplam);

    /// <summary>Teslimat süresini çeyrek saate yuvarlar (en az yarım, en fazla 8 saat sayılır).</summary>
    private static decimal TeslimatSuresi(DateTime? bas, DateTime bitis)
    {
        var dk = bas is null ? 60 : (bitis - bas.Value).TotalMinutes;
        var saat = Math.Round((decimal)dk / 60m * 4m, MidpointRounding.AwayFromZero) / 4m;
        return Math.Clamp(saat, 0.5m, 8m);
    }

    private const decimal KanSaati = 1m, AfetSaati = 3m;

    public static async Task<List<SaatSatiri>> SiralamaAsync(AppDbContext db, DateOnly bas, DateOnly bit, Guid? tekKisi = null)
    {
        var bU = Turkiye.GunBaslangiciUtc(bas);
        var sU = Turkiye.GunBaslangiciUtc(bit.AddDays(1));
        var gorevler = await db.Gorevler.Where(x => x.Durum == GorevDurumu.Tamamlandi && x.TamamlanmaTarihi >= bU && x.TamamlanmaTarihi < sU
                                                    && (tekKisi == null || x.AtananPersonelId == tekKisi))
            .Select(x => new { x.AtananPersonelId, Bas = x.BaslamaTarihi ?? x.UstlenmeTarihi, Bit = x.TamamlanmaTarihi!.Value }).ToListAsync();
        var vardim = await db.CagriYanitlari.Where(x => x.Durum == YanitDurumu.Vardim && x.Tarih >= bU && x.Tarih < sU && (tekKisi == null || x.KullaniciId == tekKisi))
            .Join(db.Cagrilar, y => y.CagriId, c => c.Id, (y, c) => new { y.KullaniciId, y.CagriId, c.Tip }).ToListAsync();
        var manuel = await db.GonulluSaatleri.Where(x => x.Tarih >= bas && x.Tarih <= bit && (tekKisi == null || x.KullaniciId == tekKisi))
            .GroupBy(x => x.KullaniciId).Select(gr => new { gr.Key, Saat = gr.Sum(x => x.Saat) }).ToListAsync();
        var kisiler = await db.Kullanicilar.Where(k => tekKisi == null || k.Id == tekKisi)
            .Select(k => new { k.Id, k.AdSoyad, k.KartNo, k.Rol, k.Aktif }).ToListAsync();

        var sonuc = new List<SaatSatiri>();
        foreach (var k in kisiler)
        {
            var g = gorevler.Where(x => x.AtananPersonelId == k.Id).ToList();
            var c = vardim.Where(x => x.KullaniciId == k.Id).DistinctBy(x => x.CagriId).ToList();
            var ts = g.Sum(x => TeslimatSuresi(x.Bas, x.Bit));
            var cs = c.Sum(x => x.Tip == CagriTipi.Afet ? AfetSaati : KanSaati);
            var ms = manuel.FirstOrDefault(x => x.Key == k.Id)?.Saat ?? 0;
            var toplam = ts + cs + ms;
            // Listede: aktif saha gönüllüleri her zaman, diğerleri yalnızca saati varsa
            if (tekKisi == null && toplam == 0 && !(k.Rol == Rol.SahaPersoneli && k.Aktif)) continue;
            sonuc.Add(new SaatSatiri(k.Id, k.AdSoyad, k.KartNo, g.Count, ts, c.Count, cs, ms, toplam));
        }
        return sonuc.OrderByDescending(x => x.Toplam).ThenBy(x => x.AdSoyad).ToList();
    }

    private static async Task<object> AyrintiAsync(AppDbContext db, Guid kisi, DateOnly bas, DateOnly bit)
    {
        var bU = Turkiye.GunBaslangiciUtc(bas);
        var sU = Turkiye.GunBaslangiciUtc(bit.AddDays(1));
        var satirlar = new List<(DateTime Tarih, string Tur, string Aciklama, decimal Saat, Guid? ManuelId)>();
        var gorevler = await db.Gorevler.Where(x => x.AtananPersonelId == kisi && x.Durum == GorevDurumu.Tamamlandi && x.TamamlanmaTarihi >= bU && x.TamamlanmaTarihi < sU)
            .Select(x => new { x.Sira, Bas = x.BaslamaTarihi ?? x.UstlenmeTarihi, Bit = x.TamamlanmaTarihi!.Value, x.Hane!.Mahalle }).ToListAsync();
        satirlar.AddRange(gorevler.Select(x => (x.Bit, "Teslimat", $"GT-{x.Sira} teslimat{(x.Mahalle is null ? "" : " · " + x.Mahalle)}", TeslimatSuresi(x.Bas, x.Bit), (Guid?)null)));
        var cagrilar = await db.CagriYanitlari.Where(x => x.KullaniciId == kisi && x.Durum == YanitDurumu.Vardim && x.Tarih >= bU && x.Tarih < sU)
            .Join(db.Cagrilar, y => y.CagriId, c => c.Id, (y, c) => new { y.Tarih, y.CagriId, c.Tip, c.Baslik }).ToListAsync();
        satirlar.AddRange(cagrilar.DistinctBy(x => x.CagriId).Select(x => (x.Tarih, x.Tip == CagriTipi.Afet ? "Afet çağrısı" : "Kan bağışı",
            x.Baslik, x.Tip == CagriTipi.Afet ? AfetSaati : KanSaati, (Guid?)null)));
        var manuel = await db.GonulluSaatleri.Where(x => x.KullaniciId == kisi && x.Tarih >= bas && x.Tarih <= bit).ToListAsync();
        satirlar.AddRange(manuel.Select(x => (Turkiye.GunBaslangiciUtc(x.Tarih).AddHours(12), x.Tur, x.Aciklama, x.Saat, (Guid?)x.Id)));
        return satirlar.OrderByDescending(x => x.Tarih).Select(x => new
        {
            x.Tarih, x.Tur, x.Aciklama, x.Saat, Otomatik = x.ManuelId is null, x.ManuelId,
        });
    }

    private static string YeniKod()
    {
        const string harf = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var b = RandomNumberGenerator.GetBytes(8);
        var k = new string(b.Select(x => harf[x % harf.Length]).ToArray());
        return $"{k[..4]}-{k[4..]}";
    }
}
