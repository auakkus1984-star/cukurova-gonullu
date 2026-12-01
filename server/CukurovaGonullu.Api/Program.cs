using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Endpoints;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// ---- Veritabanı ----
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(cfg.GetConnectionString("Veritabani")
        ?? throw new InvalidOperationException("ConnectionStrings__Veritabani tanımlı değil.")));

// ---- Kimlik doğrulama (JWT) ----
var jwt = cfg.GetSection("Jwt").Get<JwtAyarlari>() ?? new JwtAyarlari();
if (jwt.Anahtar.Length < 32)
    throw new InvalidOperationException("Jwt__Anahtar en az 32 karakter olmalı (.env dosyasına bakın).");
builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton<TokenServisi>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt.Yayinci,
        ValidAudience = jwt.Yayinci,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Anahtar)),
        ClockSkew = TimeSpan.FromMinutes(2),
        RoleClaimType = System.Security.Claims.ClaimTypes.Role,
        NameClaimType = System.Security.Claims.ClaimTypes.Name,
    };
});

static string[] R(params Rol[] r) => r.Select(x => x.ToString()).ToArray();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Yonetici", p => p.RequireRole(R(Rol.Admin, Rol.Baskan)))
    .AddPolicy("GorevYonetim", p => p.RequireRole(R(Rol.Admin, Rol.Baskan, Rol.Sekreter)))
    .AddPolicy("Depo", p => p.RequireRole(R(Rol.Admin, Rol.Baskan, Rol.Sekreter, Rol.DepoSorumlusu)))
    .AddPolicy("Ofis", p => p.RequireRole(R(Rol.Admin, Rol.Baskan, Rol.Sekreter, Rol.DepoSorumlusu, Rol.Sayman)))
    .AddPolicy("Muhasebe", p => p.RequireRole(R(Rol.Admin, Rol.Baskan, Rol.Sekreter, Rol.Sayman)))
    .AddPolicy("MaliOnay", p => p.RequireRole(R(Rol.Admin, Rol.Baskan)));

// ---- Kötüye kullanıma karşı istek sınırı ----
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    static string Ip(HttpContext h) => h.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor";
    o.AddPolicy("giris", h => RateLimitPartition.GetFixedWindowLimiter(Ip(h),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(5) }));
    o.AddPolicy("vitrin", h => RateLimitPartition.GetFixedWindowLimiter(Ip(h),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("mesaj", h => RateLimitPartition.GetFixedWindowLimiter(Ip(h),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1) }));
    o.AddPolicy("basvuru", h => RateLimitPartition.GetFixedWindowLimiter(Ip(h),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1) }));
});

// ---- Diğer servisler ----
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IslemKaydedici>();
builder.Services.AddSingleton<EpostaServisi>();
builder.Services.AddSingleton<MedyaDeposu>();
builder.Services.AddSingleton<MicrosoftPosta>();
builder.Services.AddSingleton<WebPushServisi>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<WebPushServisi>()); // iPhone/web anlık bildirimleri
builder.Services.AddHostedService<OzelGunTaslakServisi>(); // özel günlerden önce izin yazısı taslağı
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    o.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear(); // yalnızca Nginx arkasında, iç ağda çalışır
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
if (cfg.GetValue("Swagger:Acik", false))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseDefaultFiles();
var icerikTurleri = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
icerikTurleri.Mappings[".webmanifest"] = "application/manifest+json";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = icerikTurleri,
    // Uygulama ve panel dosyaları her açılışta güncel mi diye sorulsun (güncellemeler anında gelsin)
    OnPrepareResponse = c =>
    {
        var yol = c.Context.Request.Path.Value ?? "";
        if (yol.StartsWith("/uygulama/") || yol.StartsWith("/panel/") || yol == "/" || yol.EndsWith(".html"))
            c.Context.Response.Headers.CacheControl = "no-cache";
    },
}); // logo.png, favicon.ico, ikon-512.png, /uygulama (iPhone web uygulaması), /panel
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

KullaniciEndpoints.Map(app);
WebPushEndpoints.Map(app);
PaylasimEndpoints.Map(app);
KurumsalEndpoints.Map(app);
SosyalFormEndpoints.Map(app);
EpostaEndpoints.Map(app);
BasvuruEndpoints.Map(app);
HaneDepoEndpoints.Map(app);
GorevEndpoints.Map(app);
PanoEndpoints.Map(app);
CagriEndpoints.Map(app);
BagisciRaporEndpoints.Map(app);
ToplantiEndpoints.Map(app);
YaziEndpoints.Map(app);
AyarEndpoints.Map(app);
EvrakEndpoints.Map(app);
MuhasebeEndpoints.Map(app);
RaporEkEndpoints.Map(app);

await Baslangic.HazirlaAsync(app.Services);
app.Run();
