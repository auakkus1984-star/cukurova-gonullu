using System.Net;
using System.Text.Json.Nodes;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record EpostaEki(string Ad, string? Tip, string IcerikBase64);
public record EpostaGonderIstegi(string Tur, string? MesajId, List<string>? Kime, List<string>? Bilgi, string? Konu, string? Govde, List<EpostaEki>? Ekler);

/// <summary>
/// Kurum maili (Microsoft 365 / Outlook): gelen-giden kutusu, okuma, yanıtlama, iletme ve
/// tek tıkla "gelen evrak" kaydı. Yalnızca kurucu, başkan, sekreter; her erişim denetim izine yazılır. Ay Yazılım
/// </summary>
public static class EpostaEndpoints
{
    private static readonly HashSet<string> Klasorler = ["inbox", "sentitems", "drafts", "deleteditems", "junkemail", "archive"];
    private const string Secim = "id,subject,from,toRecipients,ccRecipients,receivedDateTime,sentDateTime,isRead,hasAttachments,bodyPreview,importance";

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/eposta").RequireAuthorization("GorevYonetim").WithTags("Kurum maili");

        g.MapGet("/durum", async (HttpContext h, AppDbContext db, MicrosoftPosta ms) =>
        {
            var ben = h.User.Id();
            var liste = await db.EpostaBaglantilari.Where(b => b.KullaniciId == ben || b.SubeKutusu)
                .OrderByDescending(b => b.KullaniciId == ben).ThenBy(b => b.Eposta)
                .Select(b => new { b.Id, b.Eposta, b.AdSoyad, b.SubeKutusu, Benim = b.KullaniciId == ben, b.OlusturmaTarihi, b.SonKullanim })
                .ToListAsync();
            return Results.Ok(new { ms.Etkin, ms.DonusAdresi, Baglantilar = liste });
        });

        g.MapGet("/ms/baslat", (HttpContext h, MicrosoftPosta ms) => ms.Etkin
            ? Results.Ok(new { Adres = ms.BaslatAdresi(h.User.Id()) })
            : Results.Problem("Microsoft bağlantısı henüz ayarlanmamış (sunucuda MicrosoftGraph ayarları boş).", statusCode: 503));

        // Microsoft'un geri döndüğü adres: oturum çerezi yok, kullanıcı "state" ile eşleşir.
        app.MapGet("/api/eposta/ms/donus", async (string? code, string? state, string? error, string? error_description,
            AppDbContext db, MicrosoftPosta ms, ILoggerFactory lf, CancellationToken ct) =>
        {
            static IResult Don(string sonuc) => Results.Redirect("/panel/#/eposta/" + Uri.EscapeDataString(sonuc));
            var d = ms.DurumAl(state);
            if (d is null) return Don("hata:Bağlantı isteğinin süresi doldu, lütfen tekrar deneyin.");
            if (!string.IsNullOrEmpty(error))
                return Don("hata:" + (error == "access_denied" && string.IsNullOrEmpty(error_description)
                    ? "Microsoft girişinde izin verilmedi." : MicrosoftPosta.MicrosoftHataMetni(error_description ?? error)));
            if (string.IsNullOrEmpty(code)) return Don("hata:Microsoft'tan kod gelmedi.");
            try
            {
                var (erisim, yenileme, sure) = await ms.KodTakasAsync(code, d.Value.Dogrulayici, ct);
                if (yenileme.Length == 0) return Don("hata:Microsoft kalıcı erişim vermedi (offline_access izni eksik).");
                var me = await ms.JsonAsync(erisim, HttpMethod.Get, "/me?$select=displayName,mail,userPrincipalName", null, ct);
                var eposta = (me?["mail"]?.GetValue<string>() ?? me?["userPrincipalName"]?.GetValue<string>() ?? "").Trim().ToLowerInvariant();
                if (eposta.Length == 0) return Don("hata:Hesabın e-posta adresi okunamadı.");
                var b = await db.EpostaBaglantilari.FirstOrDefaultAsync(x => x.KullaniciId == d.Value.Kid && x.Eposta == eposta, ct);
                if (b is null) db.EpostaBaglantilari.Add(b = new EpostaBaglanti { KullaniciId = d.Value.Kid, Eposta = eposta });
                b.AdSoyad = me?["displayName"]?.GetValue<string>();
                b.YenilemeSifreli = ms.Sifrele(yenileme);
                b.SonKullanim = DateTime.UtcNow;
                db.IslemKayitlari.Add(new IslemKaydi { KullaniciId = d.Value.Kid, Islem = "Baglandi", Varlik = "Eposta", VarlikId = b.Id.ToString(), Detay = eposta });
                await db.SaveChangesAsync(ct);
                ms.Hatirla(b.Id, erisim, sure);
                return Don("ok:" + b.Id);
            }
            catch (Exception ex) when (ex is GraphHatasi or BaglantiSuresiDolduException or HttpRequestException)
            {
                lf.CreateLogger("Eposta").LogWarning("Microsoft bağlantısı kurulamadı: {Mesaj}", ex.Message);
                return Don("hata:" + ex.Message);
            }
        }).AllowAnonymous().WithTags("Kurum maili");

        g.MapGet("/{bid:guid}/mesajlar", (Guid bid, string? klasor, string? ara, int? sayfa, HttpContext h, AppDbContext db, MicrosoftPosta ms, CancellationToken ct) =>
            Calistir(bid, h, db, ms, async (b, tok) =>
            {
                klasor = Klasorler.Contains(klasor ?? "") ? klasor! : "inbox";
                var tarih = klasor is "sentitems" or "drafts" ? "sentDateTime" : "receivedDateTime";
                string yol;
                if (!string.IsNullOrWhiteSpace(ara))
                {
                    var q = ara.Trim().Replace("\"", "");
                    if (q.Length > 100) q = q[..100];
                    yol = $"/me/mailFolders/{klasor}/messages?$top=50&$select={Secim}&$search=\"{Uri.EscapeDataString(q)}\"";
                }
                else
                {
                    var s = Math.Clamp(sayfa ?? 0, 0, 400);
                    yol = $"/me/mailFolders/{klasor}/messages?$top=30&$skip={s * 30}&$select={Secim}&$orderby={tarih}%20desc";
                }
                var j = await ms.JsonAsync(tok, HttpMethod.Get, yol, null, ct);
                var kutu = await ms.JsonAsync(tok, HttpMethod.Get, $"/me/mailFolders/{klasor}?$select=unreadItemCount,totalItemCount", null, ct);
                var liste = (j?["value"] as JsonArray ?? []).Select(m => Ozet(m!)).ToList();
                return Results.Ok(new
                {
                    Mesajlar = liste, DahaVar = j?["@odata.nextLink"] is not null && string.IsNullOrWhiteSpace(ara),
                    Okunmamis = kutu?["unreadItemCount"]?.GetValue<int>() ?? 0, Toplam = kutu?["totalItemCount"]?.GetValue<int>() ?? 0,
                });
            }, ct));

        g.MapGet("/{bid:guid}/mesajlar/{mid}", (Guid bid, string mid, HttpContext h, AppDbContext db, MicrosoftPosta ms, IslemKaydedici log, CancellationToken ct) =>
            Calistir(bid, h, db, ms, async (b, tok) =>
            {
                var m = await ms.JsonAsync(tok, HttpMethod.Get,
                    $"/me/messages/{Esc(mid)}?$select={Secim},body,replyTo&$expand=attachments($select=id,name,contentType,size,isInline)", null, ct)
                    ?? throw new GraphHatasi(404, "İleti bulunamadı.");
                if (m["isRead"]?.GetValue<bool>() == false)
                    using (await ms.IstekAsync(tok, HttpMethod.Patch, $"/me/messages/{Esc(mid)}", new { isRead = true }, ct, sessizHata: true)) { }
                log.Ekle("Okudu", "Eposta", b.Id, Kisalt(m["subject"]?.GetValue<string>(), 180));
                await db.SaveChangesAsync(ct);
                var ekler = (m["attachments"] as JsonArray ?? []).Select(a => new
                {
                    Id = a!["id"]!.GetValue<string>(), Ad = a["name"]?.GetValue<string>() ?? "ek",
                    Tip = a["contentType"]?.GetValue<string>(), Boyut = a["size"]?.GetValue<long>() ?? 0,
                    Satirici = a["isInline"]?.GetValue<bool>() ?? false,
                    Dosya = a["@odata.type"]?.GetValue<string>() == "#microsoft.graph.fileAttachment",
                }).ToList();
                return Results.Ok(new
                {
                    Ozet = Ozet(m), Bilgi = Adresler(m["ccRecipients"]),
                    GovdeTipi = m["body"]?["contentType"]?.GetValue<string>() ?? "text",
                    Govde = m["body"]?["content"]?.GetValue<string>() ?? "", Ekler = ekler,
                });
            }, ct));

        g.MapGet("/{bid:guid}/mesajlar/{mid}/ekler/{aid}", (Guid bid, string mid, string aid, HttpContext h, AppDbContext db, MicrosoftPosta ms, IslemKaydedici log, CancellationToken ct) =>
            Calistir(bid, h, db, ms, async (b, tok) =>
            {
                var a = await ms.JsonAsync(tok, HttpMethod.Get, $"/me/messages/{Esc(mid)}/attachments/{Esc(aid)}", null, ct);
                if (a?["contentBytes"]?.GetValue<string>() is not { } b64) return Results.Problem("Bu ek indirilemeyen türde (ör. iletilmiş ileti).", statusCode: 415);
                var ad = a["name"]?.GetValue<string>() ?? "ek";
                log.Ekle("EkIndirdi", "Eposta", b.Id, Kisalt(ad, 180));
                await db.SaveChangesAsync(ct);
                return Results.File(Convert.FromBase64String(b64), a["contentType"]?.GetValue<string>() ?? "application/octet-stream", ad);
            }, ct));

        g.MapPost("/{bid:guid}/gonder", (Guid bid, EpostaGonderIstegi i, HttpContext h, AppDbContext db, MicrosoftPosta ms, IslemKaydedici log, CancellationToken ct) =>
            Calistir(bid, h, db, ms, async (b, tok) =>
            {
                var tur = (i.Tur ?? "yeni").ToLowerInvariant();
                var kime = Temizle(i.Kime); var bilgi = Temizle(i.Bilgi);
                if (kime is null || bilgi is null) return Results.Problem("Geçersiz e-posta adresi var.", statusCode: 400);
                if (tur is "yeni" or "ilet" && kime.Count == 0) return Results.Problem("En az bir alıcı yazın.", statusCode: 400);
                if (tur == "yeni" && string.IsNullOrWhiteSpace(i.Konu)) return Results.Problem("Konu boş olamaz.", statusCode: 400);
                if (kime.Count + bilgi.Count > 50) return Results.Problem("En fazla 50 alıcı.", statusCode: 400);
                var ekler = new List<object>();
                long toplam = 0;
                foreach (var e in i.Ekler ?? [])
                {
                    byte[] veri;
                    try { veri = Convert.FromBase64String(e.IcerikBase64); } catch { return Results.Problem("Ek okunamadı.", statusCode: 400); }
                    toplam += veri.Length;
                    ekler.Add(new JsonObject
                    {
                        ["@odata.type"] = "#microsoft.graph.fileAttachment", ["name"] = Kisalt(Path.GetFileName(e.Ad), 150),
                        ["contentType"] = string.IsNullOrWhiteSpace(e.Tip) ? "application/octet-stream" : e.Tip, ["contentBytes"] = e.IcerikBase64,
                    });
                }
                if (toplam > 3 * 1024 * 1024) return Results.Problem("Ekler toplamı en fazla 3 MB olabilir.", statusCode: 413);
                var html = MetinHtml(i.Govde ?? "");
                static JsonArray Alicilar(List<string> l) => new(l.Select(a => (JsonNode)new JsonObject { ["emailAddress"] = new JsonObject { ["address"] = a } }).ToArray());

                if (tur == "yeni")
                {
                    var mesaj = new JsonObject
                    {
                        ["subject"] = Kisalt(i.Konu!.Trim(), 250), ["body"] = new JsonObject { ["contentType"] = "HTML", ["content"] = html },
                        ["toRecipients"] = Alicilar(kime), ["ccRecipients"] = Alicilar(bilgi),
                        ["attachments"] = new JsonArray(ekler.Select(x => (JsonNode)x).ToArray()),
                    };
                    using (await ms.IstekAsync(tok, HttpMethod.Post, "/me/sendMail", new JsonObject { ["message"] = mesaj, ["saveToSentItems"] = true }, ct)) { }
                }
                else
                {
                    if (string.IsNullOrEmpty(i.MesajId)) return Results.Problem("Yanıtlanacak ileti seçilmedi.", statusCode: 400);
                    var islem = tur switch { "yanitla" => "createReply", "tumunu" => "createReplyAll", "ilet" => "createForward", _ => null };
                    if (islem is null) return Results.Problem("Bilinmeyen gönderim türü.", statusCode: 400);
                    var taslak = await ms.JsonAsync(tok, HttpMethod.Post, $"/me/messages/{Esc(i.MesajId)}/{islem}", new JsonObject(), ct)
                                 ?? throw new GraphHatasi(500, "Taslak oluşturulamadı.");
                    var tid = Esc(taslak["id"]!.GetValue<string>());
                    try
                    {
                        var eski = taslak["body"]?["content"]?.GetValue<string>() ?? "";
                        var yama = new JsonObject { ["body"] = new JsonObject { ["contentType"] = "HTML", ["content"] = GovdeyeEkle(eski, html) } };
                        if (kime.Count > 0) yama["toRecipients"] = Alicilar(kime);
                        if (bilgi.Count > 0 || tur == "tumunu") yama["ccRecipients"] = Alicilar(bilgi);
                        if (!string.IsNullOrWhiteSpace(i.Konu)) yama["subject"] = Kisalt(i.Konu.Trim(), 250);
                        using (await ms.IstekAsync(tok, HttpMethod.Patch, $"/me/messages/{tid}", yama, ct)) { }
                        foreach (var e in ekler)
                            using (await ms.IstekAsync(tok, HttpMethod.Post, $"/me/messages/{tid}/attachments", e, ct)) { }
                        using (await ms.IstekAsync(tok, HttpMethod.Post, $"/me/messages/{tid}/send", new JsonObject(), ct)) { }
                    }
                    catch
                    {
                        using (await ms.IstekAsync(tok, HttpMethod.Delete, $"/me/messages/{tid}", null, CancellationToken.None, sessizHata: true)) { }
                        throw;
                    }
                }
                log.Ekle("Gonderdi", "Eposta", b.Id, Kisalt($"{tur}: {i.Konu} → {string.Join(", ", kime)}", 300));
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { Tamam = true });
            }, ct));

        g.MapPost("/{bid:guid}/mesajlar/{mid}/evrak", (Guid bid, string mid, HttpContext h, AppDbContext db, MicrosoftPosta ms, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct) =>
            Calistir(bid, h, db, ms, async (b, tok) =>
            {
                var onceki = await db.IslemKayitlari.Where(x => x.Varlik == "EpostaEvrak" && x.Detay == mid).Select(x => x.VarlikId).FirstOrDefaultAsync(ct);
                if (onceki is not null && Guid.TryParse(onceki, out var oid) && await db.Evraklar.FindAsync([oid], ct) is { } eskiEvrak)
                    return Results.Ok(new { eskiEvrak.Id, eskiEvrak.KayitNo, Zaten = true });

                var m = await ms.JsonAsync(tok, HttpMethod.Get,
                    $"/me/messages/{Esc(mid)}?$select={Secim}&$expand=attachments($select=id,name,contentType,size,isInline)", null, ct)
                    ?? throw new GraphHatasi(404, "İleti bulunamadı.");
                var mime = await ms.BaytAsync(tok, $"/me/messages/{Esc(mid)}/$value", ct);
                var gonderen = m["from"]?["emailAddress"];
                var ad = gonderen?["name"]?.GetValue<string>(); var adres = gonderen?["address"]?.GetValue<string>() ?? "";
                var alindi = m["receivedDateTime"]?.GetValue<DateTime>() ?? DateTime.UtcNow;
                var x = new Evrak
                {
                    Yon = EvrakYonu.Gelen, OlusturanId = h.User.Id(), TeslimSekli = "E-posta",
                    Kurum = Kisalt(string.IsNullOrWhiteSpace(ad) || ad == adres ? adres : $"{ad} <{adres}>", 200),
                    Konu = Kisalt(string.IsNullOrWhiteSpace(m["subject"]?.GetValue<string>()) ? "(konusuz e-posta)" : m["subject"]!.GetValue<string>(), 300),
                    Ozet = Kisalt(m["bodyPreview"]?.GetValue<string>(), 1000),
                    BelgeTarihi = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(alindi.ToUniversalTime(), Turkiye.Saat)),
                    Ivedilik = m["importance"]?.GetValue<string>() == "high" ? Ivedilik.Ivedi : Ivedilik.Normal,
                };
                var yollar = new List<string>();
                try
                {
                    yollar.Add(await depo.BaytKaydetAsync(x.Id, mime, ".eml", ct));
                    x.Ekler.Add(new EvrakEki { EvrakId = x.Id, Ad = "e-posta.eml", IcerikTipi = "message/rfc822", Boyut = mime.Length, YukleyenId = h.User.Id(), DosyaYolu = yollar[^1] });
                    foreach (var a in (m["attachments"] as JsonArray ?? []).Take(19))
                    {
                        if (a!["@odata.type"]?.GetValue<string>() != "#microsoft.graph.fileAttachment" || a["isInline"]?.GetValue<bool>() == true) continue;
                        var tam = await ms.JsonAsync(tok, HttpMethod.Get, $"/me/messages/{Esc(mid)}/attachments/{Esc(a["id"]!.GetValue<string>())}", null, ct);
                        if (tam?["contentBytes"]?.GetValue<string>() is not { } b64) continue;
                        var veri = Convert.FromBase64String(b64);
                        var dosyaAdi = Kisalt(Path.GetFileName(a["name"]?.GetValue<string>() ?? "ek"), 150);
                        yollar.Add(await depo.BaytKaydetAsync(x.Id, veri, Path.GetExtension(dosyaAdi), ct));
                        x.Ekler.Add(new EvrakEki { EvrakId = x.Id, Ad = dosyaAdi, IcerikTipi = a["contentType"]?.GetValue<string>() ?? "application/octet-stream", Boyut = veri.Length, YukleyenId = h.User.Id(), DosyaYolu = yollar[^1] });
                    }

                    await using var tx = await db.Database.BeginTransactionAsync(ct);
                    await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(4207)", ct);
                    x.Yil = Turkiye.Bugun().Year;
                    x.Sira = (await db.Evraklar.Where(e => e.Yon == x.Yon && e.Yil == x.Yil).MaxAsync(e => (int?)e.Sira, ct) ?? 0) + 1;
                    db.Evraklar.Add(x);
                    log.Ekle("Olusturdu", "Evrak", x.Id, x.KayitNo);
                    db.IslemKayitlari.Add(new IslemKaydi { KullaniciId = h.User.Id(), Islem = "EvrakaKaydetti", Varlik = "EpostaEvrak", VarlikId = x.Id.ToString(), Detay = mid });
                    await db.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);
                }
                catch
                {
                    foreach (var y in yollar) depo.Sil(y);
                    throw;
                }
                return Results.Ok(new { x.Id, x.KayitNo, Zaten = false });
            }, ct));

        g.MapPost("/baglantilar/{bid:guid}/sube", async (Guid bid, bool acik, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var b = await db.EpostaBaglantilari.FindAsync(bid);
            if (b is null) return Results.NotFound();
            if (b.KullaniciId != h.User.Id() && !Yonetici(h)) return Results.Forbid();
            b.SubeKutusu = acik;
            log.Ekle(acik ? "SubeyeActi" : "SubedenKapatti", "Eposta", b.Id, b.Eposta);
            await db.SaveChangesAsync();
            return Results.Ok(new { b.Id, b.SubeKutusu });
        });

        g.MapDelete("/baglantilar/{bid:guid}", async (Guid bid, HttpContext h, AppDbContext db, MicrosoftPosta ms, IslemKaydedici log) =>
        {
            var b = await db.EpostaBaglantilari.FindAsync(bid);
            if (b is null) return Results.NotFound();
            if (b.KullaniciId != h.User.Id() && !Yonetici(h)) return Results.Forbid();
            db.EpostaBaglantilari.Remove(b);
            ms.Unut(b.Id);
            log.Ekle("BaglantiKaldirdi", "Eposta", b.Id, b.Eposta);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    // ---------------- yardımcılar ----------------

    private static bool Yonetici(HttpContext h) => h.User.IsInRole(nameof(Rol.Admin)) || h.User.IsInRole(nameof(Rol.Baskan));

    private static async Task<IResult> Calistir(Guid bid, HttpContext h, AppDbContext db, MicrosoftPosta ms, Func<EpostaBaglanti, string, Task<IResult>> is_, CancellationToken ct)
    {
        if (!ms.Etkin) return Results.Problem("Microsoft bağlantısı sunucuda ayarlanmamış.", statusCode: 503);
        var ben = h.User.Id();
        var b = await db.EpostaBaglantilari.AsNoTracking().FirstOrDefaultAsync(x => x.Id == bid && (x.KullaniciId == ben || x.SubeKutusu), ct);
        if (b is null) return Results.Problem("Bu posta kutusuna erişiminiz yok.", statusCode: 404);
        try { return await is_(b, await ms.ErisimAsync(b, ct)); }
        catch (BaglantiSuresiDolduException ex) { ms.Unut(b.Id); return Results.Problem(ex.Message, statusCode: 409, title: "yeniden-baglan"); }
        catch (GraphHatasi ex) { return Results.Problem("Microsoft: " + ex.Message, statusCode: ex.Kod is 404 or 403 or 429 ? ex.Kod : 502); }
        catch (HttpRequestException) { return Results.Problem("Microsoft sunucularına ulaşılamadı, biraz sonra tekrar deneyin.", statusCode: 502); }
    }

    private static object Ozet(JsonNode m) => new
    {
        Id = m["id"]?.GetValue<string>(),
        Konu = m["subject"]?.GetValue<string>() ?? "",
        Kimden = Adres(m["from"]),
        Kime = Adresler(m["toRecipients"]),
        Tarih = m["receivedDateTime"]?.GetValue<DateTime>() ?? m["sentDateTime"]?.GetValue<DateTime>(),
        Okundu = m["isRead"]?.GetValue<bool>() ?? true,
        EkVar = m["hasAttachments"]?.GetValue<bool>() ?? false,
        Onizleme = Kisalt(m["bodyPreview"]?.GetValue<string>(), 200),
        Onemli = m["importance"]?.GetValue<string>() == "high",
    };

    private static object? Adres(JsonNode? n) => n?["emailAddress"] is { } e
        ? new { Ad = e["name"]?.GetValue<string>(), Eposta = e["address"]?.GetValue<string>() } : null;

    private static List<object?> Adresler(JsonNode? n) => (n as JsonArray ?? []).Select(Adres).Where(x => x is not null).ToList();

    private static List<string>? Temizle(List<string>? l)
    {
        var s = new List<string>();
        foreach (var a in (l ?? []).SelectMany(x => (x ?? "").Split([',', ';'], StringSplitOptions.RemoveEmptyEntries)))
        {
            var t = a.Trim();
            if (t.Length == 0) continue;
            if (t.Length > 200 || !System.Text.RegularExpressions.Regex.IsMatch(t, @"^[^@\s<>""]+@[^@\s<>""]+\.[^@\s<>""]+$")) return null;
            if (!s.Contains(t, StringComparer.OrdinalIgnoreCase)) s.Add(t);
        }
        return s;
    }

    private static string MetinHtml(string metin) =>
        "<div style=\"font-family:Calibri,Arial,sans-serif;font-size:11pt\">" +
        WebUtility.HtmlEncode(metin.Replace("\r\n", "\n")).Replace("\n", "<br>") + "</div>";

    private static string GovdeyeEkle(string eski, string yeni)
    {
        var i = eski.IndexOf("<body", StringComparison.OrdinalIgnoreCase);
        if (i < 0) return yeni + "<br>" + eski;
        var son = eski.IndexOf('>', i);
        return son < 0 ? yeni + eski : eski[..(son + 1)] + yeni + "<br>" + eski[(son + 1)..];
    }

    private static string Esc(string id) => Uri.EscapeDataString(id);

    private static string Kisalt(string? s, int n) => s is null ? "" : s.Length <= n ? s : s[..n];
}
