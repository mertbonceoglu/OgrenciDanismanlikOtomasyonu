using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.BackgroundJobs;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure.Filters;
using OgrenciDanismanlik.Web.Integrations.Obis;
using OgrenciDanismanlik.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- MVC ----------
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<MustChangePasswordFilter>();
});
builder.Services.AddHttpContextAccessor();

// ---------- Veritabanı ----------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------- Kimlik doğrulama (cookie) ----------
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "OgrenciDanismanlik.Auth";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

// ---------- Uygulama servisleri ----------
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ObisSyncService>();
builder.Services.Configure<KvkkOptions>(builder.Configuration.GetSection(KvkkOptions.SectionName));

// ---------- OBİS entegrasyonu ----------
var obisSection = builder.Configuration.GetSection(ObisOptions.SectionName);
builder.Services.Configure<ObisOptions>(obisSection);
var obisOptions = obisSection.Get<ObisOptions>() ?? new ObisOptions();

if (obisOptions.UseMock)
{
    builder.Services.AddSingleton<IObisClient, MockObisClient>();
}
else
{
    builder.Services.AddHttpClient<IObisClient, HttpObisClient>(client =>
    {
        client.BaseAddress = new Uri(obisOptions.BaseUrl!.TrimEnd('/') + "/");
        if (!string.IsNullOrEmpty(obisOptions.ApiKey))
            client.DefaultRequestHeaders.Add("X-Api-Key", obisOptions.ApiKey);
    });
}
builder.Services.AddHostedService<ObisSyncBackgroundService>();

var app = builder.Build();

// ---------- Veritabanı hazırlığı (migration + başlangıç verileri) ----------
await DbSeeder.SeedAsync(app.Services);

// ---------- HTTP pipeline ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Tarih, para ve sayı biçimleri Türkçe olsun.
var turkish = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkish),
    SupportedCultures = [turkish],
    SupportedUICultures = [turkish]
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Rol bazlı alanlar: /Admin/..., /Advisor/..., /Student/...
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
