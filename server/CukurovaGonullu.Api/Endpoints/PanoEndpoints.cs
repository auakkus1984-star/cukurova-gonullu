using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public static class PanoEndpoints
{
    private static object? _vitrin;
    private static DateTime _vitrinZamani;

    public static void Map(WebApplication app)
    {
        // Başkanın ana ekranı: masaüstü 15 saniyede bir yeniler
        app.MapGet("/api/pano", async (AppDbContext db) =>
        {
            var bugun = Turkiye.GunBaslangiciUtc(Turkiye.Bugun());
            var yarin = bugun.AddDays(1);
            var trBugun = Turkiye.Bugun();
            var ayBasi = Turkiye.GunBaslangiciUtc(new DateOnly(trBugun.Year, trBugun.Month, 1));
            var acik = new[] { GorevDurumu.Atandi, GorevDurumu.Ustlenildi, GorevDurumu.Basladi };

            var aktifGonullu = await db.Kullanicilar.CountAsync(x => x.Aktif && x.Rol == Rol.SahaPersoneli);
            var ayBasindanBeriGonullu = await db.Kullanicilar.CountAsync(x => x.Rol == Rol.SahaPersoneli && x.OlusturmaTarihi >= ayBasi);
            var bugunGorev = await db.Gorevler.CountAsync(x => x.Durum != GorevDurumu.Iptal &&
                (acik.Contains(x.Durum) || (x.TamamlanmaTarihi >= bugun && x.TamamlanmaTarihi < yarin)));
            var bugunTamamlanan = await db.Gorevler.CountAsync(x => x.Durum == GorevDurumu.Tamamlandi && x.TamamlanmaTarihi >= bugun && x.TamamlanmaTarihi < yarin);
            var buAyTeslimat = await db.Gorevler.CountAsync(x => x.Durum == GorevDurumu.Tamamlandi && x.TamamlanmaTarihi >= ayBasi);
            var bekleyenBasvuru = await db.Basvurular.CountAsync(x => x.Durum == BasvuruDurumu.Bekliyor);

            var kritikUrunler = await db.Urunler.Where(x => x.Aktif && x.StokMiktari <= x.KritikSeviye)
                .OrderBy(x => x.KritikSeviye == 0 ? 1 : x.StokMiktari / x.KritikSeviye)
                .Select(x => new { x.Id, x.Ad, x.Birim, x.StokMiktari, x.KritikSeviye }).Take(10).ToListAsync();

            var canliGorevler = await db.Gorevler
                .Where(x => acik.Contains(x.Durum) || (x.Durum == GorevDurumu.Tamamlandi && x.TamamlanmaTarihi >= bugun))
                .OrderBy(x => x.Durum == GorevDurumu.Tamamlandi).ThenByDescending(x => x.Sira).Take(30)
                .Select(x => new
                {
                    x.Id, GorevNo = "GT-" + x.Sira, x.Durum, Personel = x.AtananPersonel!.AdSoyad,
                    x.Hane!.Mahalle, x.Hane.Ilce,
                    Ozet = string.Join(", ", x.Kalemler.Select(k => k.Urun!.Ad))
                }).ToListAsync();

            var sonTamamlananlar = await db.Gorevler
                .Where(x => x.Durum == GorevDurumu.Tamamlandi)
                .OrderByDescending(x => x.TamamlanmaTarihi).Take(5)
                .Select(x => new
                {
                    x.Id, GorevNo = "GT-" + x.Sira, x.TamamlanmaTarihi, Personel = x.AtananPersonel!.AdSoyad, x.Hane!.Mahalle,
                    Ozet = string.Join(", ", x.Kalemler.Select(k => k.Urun!.Ad)),
                    FotoSayisi = x.Medyalar.Count(m => m.Tip == MedyaTipi.Foto),
                    VideoSayisi = x.Medyalar.Count(m => m.Tip == MedyaTipi.Video),
                    ImzaVar = x.Medyalar.Any(m => m.Tip == MedyaTipi.Imza),
                    KonumVar = x.TeslimEnlem != null,
                }).ToListAsync();

            var bekleyenBasvurular = await db.Basvurular.Where(x => x.Durum == BasvuruDurumu.Bekliyor)
                .OrderBy(x => x.BasvuruTarihi).Take(5)
                .Select(x => new { x.Id, x.AdSoyad, x.Yetenekler, x.Musaitlik }).ToListAsync();

            return new
            {
                ozet = new { aktifGonullu, ayBasindanBeriGonullu, bugunGorev, bugunTamamlanan, buAyTeslimat, kritikStok = kritikUrunler.Count, bekleyenBasvuru },
                canliGorevler, sonTamamlananlar, kritikUrunler, bekleyenBasvurular,
                sunucuSaati = DateTime.UtcNow,
            };
        }).RequireAuthorization("Ofis").WithTags("Pano");

        // Vitrin (herkese açık): yalnızca toplam rakamlar, kişisel veri yok. 10 dakikada bir hesaplanır.
        app.MapGet("/api/vitrin", async (AppDbContext db) =>
        {
            if (_vitrin is { } v && DateTime.UtcNow - _vitrinZamani < TimeSpan.FromMinutes(10)) return v;
            var yil = Turkiye.Bugun().Year;
            var yilBasi = Turkiye.GunBaslangiciUtc(new DateOnly(yil, 1, 1));
            var teslimatlar = db.Gorevler.Where(x => x.Durum == GorevDurumu.Tamamlandi);
            var saatler = await RaporEkEndpoints.SiralamaAsync(db, new DateOnly(yil, 1, 1), Turkiye.Bugun());
            _vitrin = new
            {
                gonullu = await db.Kullanicilar.CountAsync(x => x.Aktif && x.Rol == Rol.SahaPersoneli),
                teslimat = await teslimatlar.CountAsync(),
                hane = await teslimatlar.Select(x => x.HaneId).Distinct().CountAsync(),
                buYilTeslimat = await teslimatlar.CountAsync(x => x.TamamlanmaTarihi >= yilBasi),
                buYilSaat = Math.Round(saatler.Sum(x => x.Toplam)),
                kanCagrisi = await db.Cagrilar.CountAsync(x => x.Tip == CagriTipi.KanBagisi),
                yil,
            };
            _vitrinZamani = DateTime.UtcNow;
            return _vitrin;
        }).AllowAnonymous().RequireRateLimiting("vitrin").WithTags("Vitrin");

        app.MapGet("/saglik", () => Results.Ok(new { durum = "ayakta", saat = DateTime.UtcNow })).AllowAnonymous().ExcludeFromDescription();
    }
}
