using System.Globalization;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record BagisciIstegi(string Ad, bool KurumMu, string? Telefon, string? Eposta, string? Notlar, bool Aktif = true);

public static class BagisciRaporEndpoints
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static void Map(WebApplication app)
    {
        // ---------- Bağışçılar ----------
        var g = app.MapGroup("/api/bagiscilar").WithTags("Bağışçılar").RequireAuthorization("Depo");

        g.MapGet("/", async (string? ara, AppDbContext db) =>
        {
            var q = db.Bagiscilar.Where(x => x.Aktif);
            if (!string.IsNullOrWhiteSpace(ara)) q = q.Where(x => EF.Functions.ILike(x.Ad, $"%{ara.Trim()}%"));
            return await q.OrderBy(x => x.Ad).Take(500).Select(x => new
            {
                x.Id, x.Ad, x.KurumMu, x.Telefon, x.Eposta, x.Notlar, x.Aktif, x.OlusturmaTarihi,
                BagisSayisi = db.StokHareketleri.Count(h => h.BagisciId == x.Id),
                SonBagis = db.StokHareketleri.Where(h => h.BagisciId == x.Id).Max(h => (DateTime?)h.Tarih),
            }).ToListAsync();
        });

        g.MapPost("/", async (BagisciIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            if (string.IsNullOrWhiteSpace(i.Ad)) return Results.Problem("Bağışçı adını yazın.", statusCode: 400);
            var b = new Bagisci();
            Uygula(b, i);
            db.Bagiscilar.Add(b);
            log.Ekle("Olusturdu", "Bagisci", b.Id, b.Ad);
            await db.SaveChangesAsync();
            return Results.Ok(b);
        });

        g.MapPut("/{id:guid}", async (Guid id, BagisciIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var b = await db.Bagiscilar.FindAsync(id);
            if (b is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(i.Ad)) return Results.Problem("Bağışçı adını yazın.", statusCode: 400);
            Uygula(b, i);
            log.Ekle("Guncelledi", "Bagisci", b.Id);
            await db.SaveChangesAsync();
            return Results.Ok(b);
        });

        // Bağışın etkisi: bağışlanan ürünler bu dönemde kaç haneye ulaştı + hazır teşekkür mesajı
        g.MapGet("/{id:guid}/etki", async (Guid id, int? gun, AppDbContext db) =>
        {
            var b = await db.Bagiscilar.FindAsync(id);
            if (b is null) return Results.NotFound();
            var sinir = DateTime.UtcNow.AddDays(-Math.Clamp(gun ?? 30, 1, 366));

            var bagislar = await db.StokHareketleri
                .Where(h => h.BagisciId == id && h.Tarih >= sinir)
                .OrderBy(h => h.Tarih)
                .Select(h => new { h.UrunId, Urun = h.Urun!.Ad, h.Urun.Birim, h.Miktar, h.Tarih, h.Aciklama })
                .ToListAsync();

            var etki = new List<object>();
            var toplamHane = new HashSet<Guid>();
            foreach (var grup in bagislar.GroupBy(x => new { x.UrunId, x.Urun, x.Birim }))
            {
                var ilk = grup.Min(x => x.Tarih);
                // Bağışın depoya girdiği andan sonra bu ürünün teslim edildiği haneler
                var teslimler = await db.GorevKalemleri
                    .Where(k => k.UrunId == grup.Key.UrunId && k.TeslimEdildi)
                    .Join(db.Gorevler.Where(gv => gv.Durum == GorevDurumu.Tamamlandi && gv.TamamlanmaTarihi >= ilk),
                        k => k.GorevId, gv => gv.Id, (k, gv) => new { gv.HaneId, k.Miktar })
                    .ToListAsync();
                var haneler = teslimler.Select(t => t.HaneId).Distinct().ToList();
                haneler.ForEach(h => toplamHane.Add(h));
                etki.Add(new
                {
                    grup.Key.Urun, grup.Key.Birim,
                    Bagislanan = grup.Sum(x => x.Miktar),
                    DagitilanToplam = teslimler.Sum(t => t.Miktar),
                    HaneSayisi = haneler.Count,
                });
            }

            var mesaj = MesajOlustur(b, bagislar.Select(x => (x.Urun, x.Birim, x.Miktar)).ToList(), etki, toplamHane.Count, gun ?? 30);
            return Results.Ok(new { bagisci = b, bagislar, etki, toplamHane = toplamHane.Count, mesaj });
        });

        // ---------- Aylık şeffaflık raporu ----------
        app.MapGet("/api/raporlar/aylik", async (int yil, int ay, AppDbContext db) =>
        {
            if (ay is < 1 or > 12 || yil is < 2024 or > 2100) return Results.Problem("Dönem geçersiz.", statusCode: 400);
            var bas = Turkiye.GunBaslangiciUtc(new DateOnly(yil, ay, 1));
            var son = Turkiye.GunBaslangiciUtc(new DateOnly(yil, ay, 1).AddMonths(1));

            var teslimler = await db.Gorevler
                .Where(x => x.Durum == GorevDurumu.Tamamlandi && x.TamamlanmaTarihi >= bas && x.TamamlanmaTarihi < son)
                .Select(x => new
                {
                    x.HaneId, x.AtananPersonelId, x.OlusturmaTarihi, x.UstlenmeTarihi, x.BaslamaTarihi, x.TamamlanmaTarihi,
                    x.Hane!.KisiSayisi, x.Hane.Mahalle,
                    Kalemler = x.Kalemler.Where(k => k.TeslimEdildi).Select(k => new { k.Urun!.Ad, k.Urun.Birim, k.Miktar })
                }).ToListAsync();

            var haneler = teslimler.GroupBy(t => t.HaneId).Select(gr => gr.First()).ToList();
            var urunler = teslimler.SelectMany(t => t.Kalemler).GroupBy(k => new { k.Ad, k.Birim })
                .Select(gr => new { gr.Key.Ad, gr.Key.Birim, Miktar = gr.Sum(k => k.Miktar) })
                .OrderByDescending(x => x.Miktar).ToList();
            var mahalleler = haneler.GroupBy(h => string.IsNullOrWhiteSpace(h.Mahalle) ? "Belirtilmemiş" : h.Mahalle!)
                .Select(gr => new { Mahalle = gr.Key, HaneSayisi = gr.Count() }).OrderByDescending(x => x.HaneSayisi).ToList();

            // Saha emeği: üstlenmeden teslime kadar geçen süre (görev başına en fazla 8 saat sayılır)
            var sahaSaati = teslimler.Sum(t =>
            {
                var bas2 = t.UstlenmeTarihi ?? t.BaslamaTarihi ?? t.OlusturmaTarihi;
                return Math.Clamp((t.TamamlanmaTarihi!.Value - bas2).TotalHours, 0, 8);
            });
            var ortalamaTeslimSaat = teslimler.Count == 0 ? 0 :
                teslimler.Average(t => (t.TamamlanmaTarihi!.Value - t.OlusturmaTarihi).TotalHours);

            var bagisGirisleri = await db.StokHareketleri.Where(h => h.BagisciId != null && h.Tarih >= bas && h.Tarih < son)
                .Select(h => h.BagisciId).ToListAsync();
            var cagrilar = await db.Cagrilar.Where(c => c.OlusturmaTarihi >= bas && c.OlusturmaTarihi < son)
                .Select(c => new
                {
                    c.Tip, c.HedefSayisi,
                    Gelen = c.Yanitlar.Count(y => y.Durum == YanitDurumu.Geliyorum || y.Durum == YanitDurumu.Yolda || y.Durum == YanitDurumu.Vardim)
                }).ToListAsync();

            return Results.Ok(new
            {
                donem = new DateTime(yil, ay, 1).ToString("MMMM yyyy", Tr),
                teslimatSayisi = teslimler.Count,
                haneSayisi = haneler.Count,
                ulasilanKisi = haneler.Sum(h => h.KisiSayisi),
                gorevAlanPersonel = teslimler.Select(t => t.AtananPersonelId).Distinct().Count(),
                sahaSaati = Math.Round(sahaSaati, 1),
                ortalamaTeslimSaat = Math.Round(ortalamaTeslimSaat, 1),
                aktifGonullu = await db.Kullanicilar.CountAsync(k => k.Aktif && k.Rol == Rol.SahaPersoneli),
                yeniGonullu = await db.Kullanicilar.CountAsync(k => k.Rol == Rol.SahaPersoneli && k.OlusturmaTarihi >= bas && k.OlusturmaTarihi < son),
                bagisGirisSayisi = bagisGirisleri.Count,
                bagisciSayisi = bagisGirisleri.Distinct().Count(),
                kanCagrisi = cagrilar.Count(c => c.Tip == CagriTipi.KanBagisi),
                afetCagrisi = cagrilar.Count(c => c.Tip == CagriTipi.Afet),
                cagriyaGelen = cagrilar.Sum(c => c.Gelen),
                urunler, mahalleler,
            });
        }).RequireAuthorization("Ofis").WithTags("Raporlar");
    }

    private static void Uygula(Bagisci b, BagisciIstegi i)
    {
        b.Ad = i.Ad.Trim(); b.KurumMu = i.KurumMu; b.Telefon = i.Telefon?.Trim(); b.Eposta = i.Eposta?.Trim();
        b.Notlar = i.Notlar; b.Aktif = i.Aktif;
    }

    private static string MesajOlustur(Bagisci b, List<(string Urun, string Birim, decimal Miktar)> bagislar, List<object> etki, int haneSayisi, int gun)
    {
        var hitap = b.KurumMu ? $"Değerli {b.Ad} yetkilileri" : $"Sayın {b.Ad}";
        if (bagislar.Count == 0)
            return $"{hitap},\nTürk Kızılay Adana Çukurova Şubesi'ne verdiğiniz destek için teşekkür ederiz.\n\nkizilaycukurovagonullu.com.tr";
        var liste = string.Join(", ", bagislar.GroupBy(x => (x.Urun, x.Birim))
            .Select(gr => $"{gr.Sum(x => x.Miktar).ToString("0.##", Tr)} {gr.Key.Birim} {gr.Key.Urun.ToLower(Tr)}"));
        var donem = gun <= 31 ? "son bir ayda" : $"son {gun} günde";
        var etkiCumlesi = haneSayisi > 0
            ? $"Bağışınızın da katkısıyla bu ürünler {donem} {haneSayisi} ihtiyaç sahibi haneye, imzalı ve kayıt altında teslim edildi."
            : "Bağışınız depomuza ulaştı; ihtiyaç sahibi hanelere teslim edildikçe sizi bilgilendireceğiz.";
        return $"{hitap},\nTürk Kızılay Adana Çukurova Şubesi'ne bağışladığınız {liste} için çok teşekkür ederiz. " +
               $"{etkiCumlesi}\nİyiliğiniz için minnettarız.\n\nTürk Kızılay Adana Çukurova Şubesi\nkizilaycukurovagonullu.com.tr";
    }
}
