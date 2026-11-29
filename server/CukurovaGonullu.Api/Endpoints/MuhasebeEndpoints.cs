using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record HesapIstegi(string Ad, HesapTuru Tur, string? BankaAdi, string? Iban, decimal AcilisBakiyesi, DateOnly AcilisTarihi, bool Aktif = true);
public record KategoriIstegi(string Ad, KayitTuru Tur, bool Aktif = true);
public record MaliKayitIstegi(DateOnly Tarih, KayitTuru Tur, Guid HesapId, Guid? KarsiHesapId, Guid? KategoriId, decimal Tutar,
    string Aciklama, string? BelgeNo, string? KarsiTaraf, Guid? BagisciId, Guid? UyeId);
public record IptalNedeniIstegi(string Neden);
public record TopluOnayIstegi(List<Guid> Idler);
public record MakbuzIstegi(DateOnly Tarih, string BagisciAdi, bool KurumMu, string? KimlikNo, string? Adres, string? Telefon,
    decimal Tutar, OdemeSekli OdemeSekli, string? Aciklama, Guid HesapId, Guid? BagisciId);
public record AidatTutarIstegi(int Yil, decimal Tutar);
public record AidatIstegi(Guid UyeId, int Yil, decimal Tutar, DateOnly OdemeTarihi, OdemeSekli OdemeSekli, Guid HesapId);
public record EkstreSatiri(DateOnly Tarih, string Aciklama, decimal Tutar, Guid? KategoriId, string Anahtar, string? KarsiTaraf);
public record EkstreIstegi(Guid HesapId, List<EkstreSatiri> Satirlar);

/// <summary>Şube içi mali takip: kasa/banka, gelir-gider, bağış makbuzu, üye aidatı, ekstre aktarma, raporlar.</summary>
public static class MuhasebeEndpoints
{
    public const string BagisKategorisi = "Bağış (nakdi)";
    public const string AidatKategorisi = "Üye aidatı";

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/muhasebe").WithTags("Muhasebe").RequireAuthorization("Muhasebe");

        // ---------------- Hesaplar ----------------
        g.MapGet("/hesaplar", async (AppDbContext db) => await HesaplarAsync(db, null));

        g.MapPost("/hesaplar", async (HesapIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            if (string.IsNullOrWhiteSpace(i.Ad)) return Results.Problem("Hesap adını yazın.", statusCode: 400);
            var h = new MaliHesap();
            HesapUygula(h, i);
            db.MaliHesaplar.Add(h);
            log.Ekle("Olusturdu", "MaliHesap", h.Id, h.Ad);
            await db.SaveChangesAsync();
            return Results.Ok(h);
        }).RequireAuthorization("MaliOnay");

        g.MapPut("/hesaplar/{id:guid}", async (Guid id, HesapIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var h = await db.MaliHesaplar.FindAsync(id);
            if (h is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(i.Ad)) return Results.Problem("Hesap adını yazın.", statusCode: 400);
            if (h.AcilisBakiyesi != i.AcilisBakiyesi) log.Ekle("AcilisDegisti", "MaliHesap", h.Id, $"{h.AcilisBakiyesi:0.00} → {i.AcilisBakiyesi:0.00}");
            HesapUygula(h, i);
            await db.SaveChangesAsync();
            return Results.Ok(h);
        }).RequireAuthorization("MaliOnay");

        // ---------------- Kategoriler ----------------
        g.MapGet("/kategoriler", async (AppDbContext db) =>
            await db.MaliKategoriler.OrderBy(x => x.Tur).ThenBy(x => x.Ad).ToListAsync());

        g.MapPost("/kategoriler", async (KategoriIstegi i, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(i.Ad) || i.Tur == KayitTuru.Virman) return Results.Problem("Kalem adı ve türü (gelir/gider) gerekli.", statusCode: 400);
            if (await db.MaliKategoriler.AnyAsync(x => x.Ad == i.Ad.Trim() && x.Tur == i.Tur)) return Results.Problem("Bu kalem zaten var.", statusCode: 409);
            var k = new MaliKategori { Ad = i.Ad.Trim(), Tur = i.Tur, Aktif = i.Aktif };
            db.MaliKategoriler.Add(k);
            await db.SaveChangesAsync();
            return Results.Ok(k);
        });

        g.MapPut("/kategoriler/{id:guid}", async (Guid id, KategoriIstegi i, AppDbContext db) =>
        {
            var k = await db.MaliKategoriler.FindAsync(id);
            if (k is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(i.Ad)) return Results.Problem("Kalem adını yazın.", statusCode: 400);
            k.Ad = i.Ad.Trim(); k.Aktif = i.Aktif;
            await db.SaveChangesAsync();
            return Results.Ok(k);
        });

        // ---------------- Kayıtlar ----------------
        g.MapGet("/kayitlar", async (DateOnly? baslangic, DateOnly? bitis, Guid? hesapId, Guid? kategoriId, KayitTuru? tur,
            string? ara, bool? onaysiz, bool? iptaller, AppDbContext db) =>
        {
            var q = db.MaliKayitlar.AsQueryable();
            if (iptaller != true) q = q.Where(x => !x.Iptal);
            if (baslangic is not null) q = q.Where(x => x.Tarih >= baslangic);
            if (bitis is not null) q = q.Where(x => x.Tarih <= bitis);
            if (hesapId is not null) q = q.Where(x => x.HesapId == hesapId || x.KarsiHesapId == hesapId);
            if (kategoriId is not null) q = q.Where(x => x.KategoriId == kategoriId);
            if (tur is not null) q = q.Where(x => x.Tur == tur);
            if (onaysiz == true) q = q.Where(x => !x.Onayli);
            if (!string.IsNullOrWhiteSpace(ara))
            {
                var a = $"%{ara.Trim()}%";
                q = q.Where(x => EF.Functions.ILike(x.Aciklama, a) || (x.KarsiTaraf != null && EF.Functions.ILike(x.KarsiTaraf, a))
                    || (x.BelgeNo != null && EF.Functions.ILike(x.BelgeNo, a)));
            }
            return await q.OrderByDescending(x => x.Tarih).ThenByDescending(x => x.OlusturmaTarihi).Take(2000)
                .Select(x => new
                {
                    x.Id, x.Tarih, x.Tur, x.HesapId, Hesap = x.Hesap!.Ad, x.KarsiHesapId, KarsiHesap = x.KarsiHesap != null ? x.KarsiHesap.Ad : null,
                    x.KategoriId, Kategori = x.Kategori != null ? x.Kategori.Ad : null, x.Tutar, x.Aciklama, x.BelgeNo, x.KarsiTaraf,
                    x.BagisciId, x.UyeId, x.MakbuzId, x.AidatId, x.Onayli, x.OnayTarihi, x.Iptal, x.IptalNedeni,
                    BelgeVar = x.BelgeYolu != null, Otomatik = x.MakbuzId != null || x.AidatId != null,
                }).ToListAsync();
        });

        g.MapPost("/kayitlar", async (MaliKayitIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            if (await KayitDogrulaAsync(i, db) is { } hata) return Results.Problem(hata, statusCode: 400);
            var k = new MaliKayit { OlusturanId = h.User.Id() };
            KayitUygula(k, i);
            db.MaliKayitlar.Add(k);
            log.Ekle("Olusturdu", "MaliKayit", k.Id, $"{k.Tur} {k.Tutar:0.00} ₺");
            await db.SaveChangesAsync();
            return Results.Ok(new { k.Id });
        });

        g.MapPut("/kayitlar/{id:guid}", async (Guid id, MaliKayitIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var k = await db.MaliKayitlar.FindAsync(id);
            if (k is null) return Results.NotFound();
            if (k.Iptal) return Results.Problem("İptal edilmiş kayıt değiştirilemez.", statusCode: 409);
            if (k.MakbuzId is not null || k.AidatId is not null) return Results.Problem("Makbuz veya aidattan gelen kayıt buradan değiştirilemez; makbuzu/aidatı iptal edin.", statusCode: 409);
            if (k.Onayli && !OnayYetkilisi(h)) return Results.Problem("Onaylanmış kaydı yalnızca başkan veya yönetici değiştirebilir.", statusCode: 403);
            if (await KayitDogrulaAsync(i, db) is { } hata) return Results.Problem(hata, statusCode: 400);
            log.Ekle("Guncelledi", "MaliKayit", k.Id, $"{k.Tur} {k.Tutar:0.00} → {i.Tur} {i.Tutar:0.00}");
            KayitUygula(k, i);
            if (!OnayYetkilisi(h)) { k.Onayli = false; k.OnaylayanId = null; k.OnayTarihi = null; }
            await db.SaveChangesAsync();
            return Results.Ok(new { k.Id });
        });

        g.MapPost("/kayitlar/onayla", async (TopluOnayIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var liste = await db.MaliKayitlar.Where(x => i.Idler.Contains(x.Id) && !x.Onayli && !x.Iptal).ToListAsync();
            foreach (var k in liste) { k.Onayli = true; k.OnaylayanId = h.User.Id(); k.OnayTarihi = DateTime.UtcNow; }
            log.Ekle("Onayladi", "MaliKayit", null, $"{liste.Count} kayıt");
            await db.SaveChangesAsync();
            return Results.Ok(new { onaylanan = liste.Count });
        }).RequireAuthorization("MaliOnay");

        g.MapPost("/kayitlar/{id:guid}/iptal", async (Guid id, IptalNedeniIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var k = await db.MaliKayitlar.FindAsync(id);
            if (k is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(i.Neden)) return Results.Problem("İptal nedenini yazın.", statusCode: 400);
            if (k.MakbuzId is not null || k.AidatId is not null) return Results.Problem("Bu kayıt makbuz/aidattan geliyor; makbuzu veya aidatı iptal edin.", statusCode: 409);
            if (k.Onayli && !OnayYetkilisi(h)) return Results.Problem("Onaylanmış kaydı yalnızca başkan veya yönetici iptal edebilir.", statusCode: 403);
            k.Iptal = true; k.IptalNedeni = i.Neden.Trim();
            log.Ekle("IptalEtti", "MaliKayit", k.Id, i.Neden);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        g.MapPost("/kayitlar/{id:guid}/belge", async (Guid id, IFormFile dosya, AppDbContext db, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct) =>
        {
            var k = await db.MaliKayitlar.FindAsync([id], ct);
            if (k is null) return Results.NotFound();
            if (!ToplantiEndpoints.TaramaTurleri.Contains(dosya.ContentType)) return Results.Problem("PDF, JPG veya PNG yükleyin.", statusCode: 415);
            if (dosya.Length is 0 or > 25 * 1024 * 1024) return Results.Problem("Dosya en fazla 25 MB olabilir.", statusCode: 413);
            depo.Sil(k.BelgeYolu);
            k.BelgeYolu = await depo.KaydetAsync(id, dosya, ct);
            k.BelgeTipi = dosya.ContentType;
            log.Ekle("BelgeEkledi", "MaliKayit", id);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).DisableAntiforgery();

        g.MapGet("/kayitlar/{id:guid}/belge", async (Guid id, AppDbContext db, MedyaDeposu depo) =>
        {
            var k = await db.MaliKayitlar.FindAsync(id);
            if (k?.BelgeYolu is null) return Results.NotFound();
            var yol = depo.TamYol(k.BelgeYolu);
            return File.Exists(yol) ? Results.File(yol, k.BelgeTipi ?? "application/octet-stream") : Results.NotFound();
        });

        // ---------------- Bağış makbuzu ----------------
        g.MapGet("/makbuzlar", async (int? yil, AppDbContext db) =>
        {
            var y = yil ?? Turkiye.Bugun().Year;
            var liste = await db.BagisMakbuzlari.Where(x => x.Yil == y).OrderByDescending(x => x.Sira).ToListAsync();
            return liste.Select(MakbuzDetay);
        });

        g.MapGet("/makbuzlar/{id:guid}", async (Guid id, AppDbContext db) =>
            await db.BagisMakbuzlari.FindAsync(id) is { } m ? Results.Ok(MakbuzDetay(m)) : Results.NotFound());

        g.MapPost("/makbuzlar", async (MakbuzIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            if (string.IsNullOrWhiteSpace(i.BagisciAdi)) return Results.Problem("Bağışçının adını yazın.", statusCode: 400);
            if (i.Tutar <= 0) return Results.Problem("Tutar sıfırdan büyük olmalı.", statusCode: 400);
            if (i.KimlikNo is { Length: > 0 } tc && tc.Length == 11 && !TcKimlik.Gecerli(tc)) return Results.Problem("T.C. kimlik numarası geçersiz.", statusCode: 400);
            if (await db.MaliHesaplar.FindAsync(i.HesapId) is not { Aktif: true }) return Results.Problem("Geçerli bir kasa/banka hesabı seçin.", statusCode: 400);

            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(4208)");

            // Bağışçı listesinde yoksa ekle; böylece bağışçı modülündeki teşekkür/etki raporuna da girer
            var bagisciId = i.BagisciId;
            if (bagisciId is null)
            {
                var ad = i.BagisciAdi.Trim();
                var mevcut = await db.Bagiscilar.FirstOrDefaultAsync(b => b.Ad.ToLower() == ad.ToLower());
                if (mevcut is null)
                {
                    mevcut = new Bagisci { Ad = ad, KurumMu = i.KurumMu, Telefon = Bos(i.Telefon) };
                    db.Bagiscilar.Add(mevcut);
                }
                bagisciId = mevcut.Id;
            }

            var m = new BagisMakbuzu
            {
                Tarih = i.Tarih, BagisciAdi = i.BagisciAdi.Trim(), KimlikNo = Bos(i.KimlikNo), Adres = Bos(i.Adres), Telefon = Bos(i.Telefon),
                Tutar = Math.Round(i.Tutar, 2), OdemeSekli = i.OdemeSekli, Aciklama = Bos(i.Aciklama), HesapId = i.HesapId,
                BagisciId = bagisciId, OlusturanId = h.User.Id(), Yil = i.Tarih.Year,
            };
            m.Sira = (await db.BagisMakbuzlari.Where(x => x.Yil == m.Yil).MaxAsync(x => (int?)x.Sira) ?? 0) + 1;
            var kat = await KategoriBulAsync(db, BagisKategorisi, KayitTuru.Gelir);
            var k = new MaliKayit
            {
                Tarih = m.Tarih, Tur = KayitTuru.Gelir, HesapId = m.HesapId, KategoriId = kat.Id, Tutar = m.Tutar,
                Aciklama = "Bağış" + (m.Aciklama is null ? "" : $" — {m.Aciklama}"), BelgeNo = m.MakbuzNo, KarsiTaraf = m.BagisciAdi,
                BagisciId = bagisciId, MakbuzId = m.Id, OlusturanId = m.OlusturanId,
            };
            m.KayitId = k.Id;
            db.BagisMakbuzlari.Add(m);
            db.MaliKayitlar.Add(k);
            log.Ekle("MakbuzKesti", "BagisMakbuzu", m.Id, $"{m.MakbuzNo} {m.Tutar:0.00} ₺");
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok(MakbuzDetay(m));
        });

        g.MapPost("/makbuzlar/{id:guid}/iptal", async (Guid id, IptalNedeniIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var m = await db.BagisMakbuzlari.FindAsync(id);
            if (m is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(i.Neden)) return Results.Problem("İptal nedenini yazın.", statusCode: 400);
            var k = m.KayitId is null ? null : await db.MaliKayitlar.FindAsync(m.KayitId);
            if (k is { Onayli: true } && !OnayYetkilisi(h)) return Results.Problem("Onaylanmış makbuzu yalnızca başkan veya yönetici iptal edebilir.", statusCode: 403);
            m.Iptal = true; m.IptalNedeni = i.Neden.Trim();
            if (k is not null) { k.Iptal = true; k.IptalNedeni = $"Makbuz iptali: {i.Neden.Trim()}"; }
            log.Ekle("MakbuzIptal", "BagisMakbuzu", m.Id, $"{m.MakbuzNo}: {i.Neden}");
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        g.MapGet("/bagiscilar", async (AppDbContext db) =>
            await db.Bagiscilar.Where(b => b.Aktif).OrderBy(b => b.Ad).Select(b => new { b.Id, b.Ad, b.KurumMu, b.Telefon }).ToListAsync());

        // ---------------- Üye aidatları ----------------
        g.MapGet("/aidatlar", async (int? yil, AppDbContext db) =>
        {
            var y = yil ?? Turkiye.Bugun().Year;
            var tutar = await AidatTutariAsync(db, y);
            var uyeler = await db.Uyeler.Where(u => u.Aktif).OrderBy(u => u.AdSoyad).ToListAsync();
            var odemeler = await db.UyeAidatlari.Where(a => a.Yil == y && !a.Iptal).ToListAsync();
            return new
            {
                Yil = y, Tutar = tutar,
                Uyeler = uyeler.Select(u =>
                {
                    var o = odemeler.Where(a => a.UyeId == u.Id).ToList();
                    var odenen = o.Sum(a => a.Tutar);
                    return new
                    {
                        UyeId = u.Id, u.AdSoyad, u.UyeNo, u.Telefon, Odenen = odenen, Kalan = Math.Max(0, tutar - odenen),
                        SonOdeme = o.Max(a => (DateOnly?)a.OdemeTarihi),
                        Odemeler = o.OrderBy(a => a.OdemeTarihi).Select(a => new { a.Id, a.Tutar, a.OdemeTarihi, a.OdemeSekli }),
                    };
                }),
                ToplamTahsil = odemeler.Sum(a => a.Tutar),
                Beklenen = tutar * uyeler.Count,
            };
        });

        g.MapPut("/aidatlar/tutar", async (AidatTutarIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            if (i.Tutar < 0 || i.Yil < 2000) return Results.Problem("Geçersiz tutar.", statusCode: 400);
            var anahtar = $"aidat-{i.Yil}";
            var a = await db.Ayarlar.FindAsync(anahtar);
            if (a is null) { a = new Ayar { Anahtar = anahtar }; db.Ayarlar.Add(a); }
            a.Deger = i.Tutar.ToString(System.Globalization.CultureInfo.InvariantCulture);
            a.GuncellemeTarihi = DateTime.UtcNow;
            log.Ekle("AidatTutari", "Ayar", null, $"{i.Yil}: {i.Tutar:0.00} ₺");
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("MaliOnay");

        g.MapPost("/aidatlar", async (AidatIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            if (i.Tutar <= 0) return Results.Problem("Tutar sıfırdan büyük olmalı.", statusCode: 400);
            var uye = await db.Uyeler.FindAsync(i.UyeId);
            if (uye is null) return Results.Problem("Üye bulunamadı.", statusCode: 400);
            if (await db.MaliHesaplar.FindAsync(i.HesapId) is not { Aktif: true }) return Results.Problem("Geçerli bir kasa/banka hesabı seçin.", statusCode: 400);
            var kat = await KategoriBulAsync(db, AidatKategorisi, KayitTuru.Gelir);
            var a = new UyeAidati { UyeId = i.UyeId, Yil = i.Yil, Tutar = Math.Round(i.Tutar, 2), OdemeTarihi = i.OdemeTarihi, OdemeSekli = i.OdemeSekli, HesapId = i.HesapId };
            var k = new MaliKayit
            {
                Tarih = i.OdemeTarihi, Tur = KayitTuru.Gelir, HesapId = i.HesapId, KategoriId = kat.Id, Tutar = a.Tutar,
                Aciklama = $"{i.Yil} yılı üye aidatı", KarsiTaraf = uye.AdSoyad, UyeId = uye.Id, AidatId = a.Id, OlusturanId = h.User.Id(),
            };
            a.KayitId = k.Id;
            db.UyeAidatlari.Add(a);
            db.MaliKayitlar.Add(k);
            log.Ekle("AidatTahsil", "UyeAidati", a.Id, $"{uye.AdSoyad} {i.Yil} {a.Tutar:0.00} ₺");
            await db.SaveChangesAsync();
            return Results.Ok(new { a.Id });
        });

        g.MapPost("/aidatlar/{id:guid}/iptal", async (Guid id, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var a = await db.UyeAidatlari.FindAsync(id);
            if (a is null) return Results.NotFound();
            var k = a.KayitId is null ? null : await db.MaliKayitlar.FindAsync(a.KayitId);
            if (k is { Onayli: true } && !OnayYetkilisi(h)) return Results.Problem("Onaylanmış ödemeyi yalnızca başkan veya yönetici iptal edebilir.", statusCode: 403);
            a.Iptal = true;
            if (k is not null) { k.Iptal = true; k.IptalNedeni = "Aidat ödemesi iptal edildi"; }
            log.Ekle("AidatIptal", "UyeAidati", a.Id);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // ---------------- Banka ekstresi aktarma ----------------
        g.MapPost("/ekstre", async (EkstreIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            if (await db.MaliHesaplar.FindAsync(i.HesapId) is not { Aktif: true } hesap) return Results.Problem("Hesap bulunamadı.", statusCode: 400);
            var anahtarlar = i.Satirlar.Select(s => s.Anahtar).ToList();
            var mevcut = (await db.MaliKayitlar.Where(k => k.HesapId == i.HesapId && k.EkstreAnahtari != null && anahtarlar.Contains(k.EkstreAnahtari))
                .Select(k => k.EkstreAnahtari!).ToListAsync()).ToHashSet();
            var kategoriler = await db.MaliKategoriler.ToDictionaryAsync(k => k.Id);
            int eklenen = 0, atlanan = 0;
            foreach (var s in i.Satirlar)
            {
                if (s.Tutar == 0 || mevcut.Contains(s.Anahtar)) { atlanan++; continue; }
                var tur = s.Tutar > 0 ? KayitTuru.Gelir : KayitTuru.Gider;
                var katId = s.KategoriId is { } kid && kategoriler.TryGetValue(kid, out var kt) && kt.Tur == tur ? kid : (Guid?)null;
                db.MaliKayitlar.Add(new MaliKayit
                {
                    Tarih = s.Tarih, Tur = tur, HesapId = hesap.Id, KategoriId = katId, Tutar = Math.Abs(Math.Round(s.Tutar, 2)),
                    Aciklama = s.Aciklama.Trim(), KarsiTaraf = Bos(s.KarsiTaraf), EkstreAnahtari = s.Anahtar, OlusturanId = h.User.Id(),
                });
                mevcut.Add(s.Anahtar);
                eklenen++;
            }
            log.Ekle("EkstreAktardi", "MaliHesap", hesap.Id, $"{eklenen} eklendi, {atlanan} atlandı");
            await db.SaveChangesAsync();
            return Results.Ok(new { eklenen, atlanan });
        });

        // ---------------- Özet ve rapor ----------------
        g.MapGet("/ozet", async (AppDbContext db) =>
        {
            var bugun = Turkiye.Bugun();
            var ayBasi = new DateOnly(bugun.Year, bugun.Month, 1);
            var buAy = db.MaliKayitlar.Where(x => !x.Iptal && x.Tarih >= ayBasi && x.Tarih <= bugun);
            var hesaplar = await HesaplarAsync(db, null);
            return new
            {
                Hesaplar = hesaplar,
                ToplamBakiye = hesaplar.Where(x => x.Aktif).Sum(x => x.Bakiye),
                BuAyGelir = await buAy.Where(x => x.Tur == KayitTuru.Gelir).SumAsync(x => (decimal?)x.Tutar) ?? 0,
                BuAyGider = await buAy.Where(x => x.Tur == KayitTuru.Gider).SumAsync(x => (decimal?)x.Tutar) ?? 0,
                OnayBekleyen = await db.MaliKayitlar.CountAsync(x => !x.Iptal && !x.Onayli),
                KategorisizKayit = await db.MaliKayitlar.CountAsync(x => !x.Iptal && x.Tur != KayitTuru.Virman && x.KategoriId == null),
                BuYilMakbuz = await db.BagisMakbuzlari.CountAsync(x => x.Yil == bugun.Year && !x.Iptal),
            };
        });

        g.MapGet("/rapor", async (DateOnly baslangic, DateOnly bitis, AppDbContext db) =>
        {
            if (bitis < baslangic) return Results.Problem("Bitiş tarihi başlangıçtan önce olamaz.", statusCode: 400);
            var donem = await db.MaliKayitlar.Where(x => !x.Iptal && x.Tarih >= baslangic && x.Tarih <= bitis)
                .Select(x => new { x.Tur, x.Tutar, x.Tarih, Kategori = x.Kategori != null ? x.Kategori.Ad : null }).ToListAsync();
            object Kalemler(KayitTuru t) => donem.Where(x => x.Tur == t)
                .GroupBy(x => x.Kategori ?? "Sınıflandırılmamış")
                .Select(gr => new { Kalem = gr.Key, Tutar = gr.Sum(x => x.Tutar), Adet = gr.Count() })
                .OrderByDescending(x => x.Tutar).ToList();
            var aylik = donem.Where(x => x.Tur != KayitTuru.Virman).GroupBy(x => new { x.Tarih.Year, x.Tarih.Month })
                .OrderBy(gr => gr.Key.Year).ThenBy(gr => gr.Key.Month)
                .Select(gr => new
                {
                    Ay = $"{gr.Key.Year}-{gr.Key.Month:D2}",
                    Gelir = gr.Where(x => x.Tur == KayitTuru.Gelir).Sum(x => x.Tutar),
                    Gider = gr.Where(x => x.Tur == KayitTuru.Gider).Sum(x => x.Tutar),
                }).ToList();
            var acilis = await HesaplarAsync(db, baslangic.AddDays(-1));
            var kapanis = await HesaplarAsync(db, bitis);
            return Results.Ok(new
            {
                Baslangic = baslangic, Bitis = bitis,
                ToplamGelir = donem.Where(x => x.Tur == KayitTuru.Gelir).Sum(x => x.Tutar),
                ToplamGider = donem.Where(x => x.Tur == KayitTuru.Gider).Sum(x => x.Tutar),
                Gelirler = Kalemler(KayitTuru.Gelir),
                Giderler = Kalemler(KayitTuru.Gider),
                Aylik = aylik,
                Hesaplar = kapanis.Select(k => new
                {
                    k.Id, k.Ad, k.Tur, Acilis = acilis.FirstOrDefault(a => a.Id == k.Id)?.Bakiye ?? 0, Kapanis = k.Bakiye,
                }),
                OnaysizKayit = await db.MaliKayitlar.CountAsync(x => !x.Iptal && !x.Onayli && x.Tarih >= baslangic && x.Tarih <= bitis),
            });
        });
    }

    // ---------------- Yardımcılar ----------------
    public record HesapBakiye(Guid Id, string Ad, HesapTuru Tur, string? BankaAdi, string? Iban, decimal AcilisBakiyesi, DateOnly AcilisTarihi, bool Aktif, decimal Bakiye);

    /// <summary>Hesap bakiyeleri; tarih verilirse o günün sonundaki bakiye.</summary>
    public static async Task<List<HesapBakiye>> HesaplarAsync(AppDbContext db, DateOnly? tarih)
    {
        var hesaplar = await db.MaliHesaplar.OrderBy(h => h.Tur).ThenBy(h => h.Ad).ToListAsync();
        var q = db.MaliKayitlar.Where(k => !k.Iptal);
        if (tarih is not null) q = q.Where(k => k.Tarih <= tarih);
        var giren = await q.Where(k => k.Tur == KayitTuru.Gelir).GroupBy(k => k.HesapId).Select(gr => new { gr.Key, T = gr.Sum(k => k.Tutar) }).ToDictionaryAsync(x => x.Key, x => x.T);
        var cikan = await q.Where(k => k.Tur == KayitTuru.Gider || k.Tur == KayitTuru.Virman).GroupBy(k => k.HesapId).Select(gr => new { gr.Key, T = gr.Sum(k => k.Tutar) }).ToDictionaryAsync(x => x.Key, x => x.T);
        var virmanGiren = await q.Where(k => k.Tur == KayitTuru.Virman && k.KarsiHesapId != null).GroupBy(k => k.KarsiHesapId!.Value).Select(gr => new { gr.Key, T = gr.Sum(k => k.Tutar) }).ToDictionaryAsync(x => x.Key, x => x.T);
        return hesaplar.Select(h =>
        {
            var acilis = tarih is null || h.AcilisTarihi <= tarih ? h.AcilisBakiyesi : 0;
            var bakiye = acilis + giren.GetValueOrDefault(h.Id) + virmanGiren.GetValueOrDefault(h.Id) - cikan.GetValueOrDefault(h.Id);
            return new HesapBakiye(h.Id, h.Ad, h.Tur, h.BankaAdi, h.Iban, h.AcilisBakiyesi, h.AcilisTarihi, h.Aktif, bakiye);
        }).ToList();
    }

    private static bool OnayYetkilisi(HttpContext h) => h.User.IsInRole(nameof(Rol.Admin)) || h.User.IsInRole(nameof(Rol.Baskan));

    private static string? Bos(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static void HesapUygula(MaliHesap h, HesapIstegi i)
    {
        h.Ad = i.Ad.Trim(); h.Tur = i.Tur; h.BankaAdi = Bos(i.BankaAdi);
        h.Iban = Bos(i.Iban)?.Replace(" ", "").ToUpperInvariant();
        h.AcilisBakiyesi = Math.Round(i.AcilisBakiyesi, 2); h.AcilisTarihi = i.AcilisTarihi; h.Aktif = i.Aktif;
    }

    private static async Task<string?> KayitDogrulaAsync(MaliKayitIstegi i, AppDbContext db)
    {
        if (i.Tutar <= 0) return "Tutar sıfırdan büyük olmalı.";
        if (string.IsNullOrWhiteSpace(i.Aciklama)) return "Açıklama yazın.";
        if (await db.MaliHesaplar.FindAsync(i.HesapId) is null) return "Kasa/banka hesabını seçin.";
        if (i.Tur == KayitTuru.Virman)
        {
            if (i.KarsiHesapId is null || i.KarsiHesapId == i.HesapId) return "Virmanda paranın gideceği farklı bir hesap seçin.";
            if (await db.MaliHesaplar.FindAsync(i.KarsiHesapId) is null) return "Karşı hesap bulunamadı.";
        }
        else if (i.KategoriId is not null && await db.MaliKategoriler.FindAsync(i.KategoriId) is { } k && k.Tur != i.Tur)
            return "Seçilen kalem bu kayıt türüne uymuyor.";
        if (i.Tarih > Turkiye.Bugun().AddDays(1)) return "İleri tarihli kayıt girilemez.";
        return null;
    }

    private static void KayitUygula(MaliKayit k, MaliKayitIstegi i)
    {
        k.Tarih = i.Tarih; k.Tur = i.Tur; k.HesapId = i.HesapId; k.Tutar = Math.Round(i.Tutar, 2);
        k.KarsiHesapId = i.Tur == KayitTuru.Virman ? i.KarsiHesapId : null;
        k.KategoriId = i.Tur == KayitTuru.Virman ? null : i.KategoriId;
        k.Aciklama = i.Aciklama.Trim(); k.BelgeNo = Bos(i.BelgeNo); k.KarsiTaraf = Bos(i.KarsiTaraf);
        k.BagisciId = i.BagisciId; k.UyeId = i.UyeId;
    }

    private static async Task<MaliKategori> KategoriBulAsync(AppDbContext db, string ad, KayitTuru tur)
    {
        var k = await db.MaliKategoriler.FirstOrDefaultAsync(x => x.Ad == ad && x.Tur == tur);
        if (k is not null) return k;
        k = new MaliKategori { Ad = ad, Tur = tur };
        db.MaliKategoriler.Add(k);
        return k;
    }

    private static async Task<decimal> AidatTutariAsync(AppDbContext db, int yil)
    {
        var a = await db.Ayarlar.FindAsync($"aidat-{yil}");
        return a is not null && decimal.TryParse(a.Deger, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var t) ? t : 0;
    }

    private static object MakbuzDetay(BagisMakbuzu m) => new
    {
        m.Id, m.MakbuzNo, m.Yil, m.Sira, m.Tarih, m.BagisciAdi, m.KimlikNo, m.Adres, m.Telefon, m.Tutar, m.OdemeSekli,
        m.Aciklama, m.HesapId, m.KayitId, m.BagisciId, m.Iptal, m.IptalNedeni, m.OlusturmaTarihi,
    };

    /// <summary>İlk açılışta temel hesap ve gelir/gider kalemlerini oluşturur.</summary>
    public static async Task VarsayilanlariOlusturAsync(AppDbContext db)
    {
        if (!await db.MaliHesaplar.AnyAsync())
            db.MaliHesaplar.Add(new MaliHesap { Ad = "Şube Kasası", Tur = HesapTuru.Kasa, AcilisTarihi = new DateOnly(Turkiye.Bugun().Year, 1, 1) });
        if (!await db.MaliKategoriler.AnyAsync())
        {
            string[] gelir = [BagisKategorisi, AidatKategorisi, "Kampanya / etkinlik geliri", "Kira geliri", "Faiz / banka geliri", "Genel Merkez aktarımı", "Diğer gelir"];
            string[] gider = ["Kira", "Elektrik · su · doğalgaz", "İnternet · telefon", "Personel", "Yakıt · ulaşım", "Yardım malzemesi alımı",
                "Kırtasiye · büro", "Bakım · onarım", "Temsil · ağırlama", "Banka masrafı", "Vergi · harç", "Diğer gider"];
            db.MaliKategoriler.AddRange(gelir.Select(a => new MaliKategori { Ad = a, Tur = KayitTuru.Gelir }));
            db.MaliKategoriler.AddRange(gider.Select(a => new MaliKategori { Ad = a, Tur = KayitTuru.Gider }));
        }
        await db.SaveChangesAsync();
    }
}
