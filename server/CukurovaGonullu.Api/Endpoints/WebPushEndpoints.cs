using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record WebAbonelikAnahtarlari(string? P256dh, string? Auth);
public record WebAbonelikIstegi(string? Endpoint, WebAbonelikAnahtarlari? Keys);

/// <summary>iPhone / tarayıcı uygulamasının anlık bildirim aboneliği.</summary>
public static class WebPushEndpoints
{
    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/web-bildirim").WithTags("Web bildirimleri");

        g.MapGet("/anahtar", async (AppDbContext db, WebPushServisi s) => Results.Ok(new { anahtar = await s.GenelAnahtarAsync(db) }))
            .AllowAnonymous();

        g.MapPost("/abonelik", async (WebAbonelikIstegi i, HttpContext h, AppDbContext db) =>
        {
            if (i.Endpoint is not { Length: > 10 and < 1000 } ep || !Uri.TryCreate(ep, UriKind.Absolute, out var u) || u.Scheme != "https"
                || i.Keys?.P256dh is not { Length: > 20 and < 200 } p || i.Keys.Auth is not { Length: > 10 and < 100 } a)
                return Results.Problem("Abonelik bilgisi geçersiz.", statusCode: 400);
            var kid = h.User.Id();
            var w = await db.WebAbonelikler.FirstOrDefaultAsync(x => x.Endpoint == ep);
            if (w is null) db.WebAbonelikler.Add(new WebAbonelik { KullaniciId = kid, Endpoint = ep, P256dh = p, Auth = a });
            else { w.KullaniciId = kid; w.P256dh = p; w.Auth = a; }
            // Kişi başına en fazla 5 cihaz
            var fazla = await db.WebAbonelikler.Where(x => x.KullaniciId == kid && x.Endpoint != ep)
                .OrderByDescending(x => x.OlusturmaTarihi).Skip(4).ToListAsync();
            db.WebAbonelikler.RemoveRange(fazla);
            await db.SaveChangesAsync();
            return Results.Ok(new { tamam = true });
        }).RequireAuthorization();

        // Çıkış yapınca: endpoint adresi yalnızca o telefonda bilindiği için oturum gerekmez
        g.MapPost("/abonelik-sil", async (WebAbonelikIstegi i, AppDbContext db) =>
        {
            if (!string.IsNullOrEmpty(i.Endpoint))
                await db.WebAbonelikler.Where(x => x.Endpoint == i.Endpoint).ExecuteDeleteAsync();
            return Results.Ok();
        }).AllowAnonymous().RequireRateLimiting("giris");
    }
}
