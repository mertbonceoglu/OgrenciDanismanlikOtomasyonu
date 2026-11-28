using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.BackgroundJobs;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Integrations.Obis;
using OgrenciDanismanlik.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- MVC ----------
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

// ---------- Reverse Proxy / Sub-path (tf.selcuk.edu.tr/danismanlik) ----------
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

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
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ObisSyncService>();
builder.Services.AddScoped<SystemSettingService>();
builder.Services.AddScoped<ScholarshipScoringService>();
builder.Services.AddScoped<StudentQueryService>();
builder.Services.AddScoped<ExcelExportService>();
builder.Services.AddScoped<StudentFormPdfService>();
builder.Services.Configure<KvkkOptions>(builder.Configuration.GetSection(KvkkOptions.SectionName));

// ---------- OBİS Web Servis entegrasyonu ----------
var obisSection = builder.Configuration.GetSection(ObisOptions.SectionName);
builder.Services.Configure<ObisOptions>(obisSection);
var obisOptions = obisSection.Get<ObisOptions>() ?? new ObisOptions();

builder.Services.AddSingleton<MockObisClient>();

if (obisOptions.UseMock)
{
    builder.Services.AddSingleton<IObisClient>(sp => sp.GetRequiredService<MockObisClient>());
}
else
{
    var baseUrl = string.IsNullOrWhiteSpace(obisOptions.BaseUrl)
        ? "http://localhost:5174"
        : obisOptions.BaseUrl;

    builder.Services.AddHttpClient<IObisClient, HttpObisClient>(client =>
    {
        client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(3);
        if (!string.IsNullOrEmpty(obisOptions.ApiKey))
            client.DefaultRequestHeaders.Add("X-Api-Key", obisOptions.ApiKey);
    });
}
builder.Services.AddHostedService<ObisSyncBackgroundService>();

var app = builder.Build();

// ---------- Veritabanı hazırlığı ----------
await DbSeeder.SeedAsync(app.Services);

// ---------- HTTP pipeline ----------
app.UseForwardedHeaders();

var pathBase = builder.Configuration["PathBase"];
if (!string.IsNullOrWhiteSpace(pathBase))
    app.UsePathBase(pathBase);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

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

// ---------- Canlı Gösterim Amaçlı 3 Okul/OBİS JSON Web Servisi Ucu ----------
app.MapGet("/api", () => Results.Ok(new
{
    service = "Selçuk Üniversitesi Teknoloji Fakültesi - OBİS / SSO Web Servisleri",
    departmentCode = MockObisClient.DepartmentCode,
    departmentName = MockObisClient.DepartmentName,
    endpoints = new[]
    {
        "GET  /danismanlik/api/advisors/{registryNumber}/students  (1. Servis: Sicil no ile iç içe öğrenci listesi)",
        "GET  /danismanlik/api/departments/{departmentCode}/advisors (2. Servis: 6 haneli bölüm kodu ile danışman listesi)",
        "POST /danismanlik/api/auth/verify                           (3. Servis: True/False kimlik doğrulama)"
    }
})).AllowAnonymous();

app.MapGet("/api/advisors/{registryNumber}/students", async (string registryNumber, MockObisClient obis) =>
{
    var sicil = registryNumber.Trim();
    var students = await obis.GetStudentsByAdvisorAsync(sicil);
    if (students.Count == 0)
        return Results.NotFound(new { message = $"'{sicil}' sicil numaralı danışman bulunamadı." });

    var nested = students.ToDictionary(
        s => s.StudentNumber,
        s => new
        {
            s.FullName,
            s.Faculty,
            s.Department,
            s.DepartmentCode,
            s.ClassYear,
            s.Gpa,
            s.AcademicStatus,
            s.CanGraduate,
            s.EducationType
        });

    return Results.Ok(new
    {
        advisorRegistryNumber = sicil,
        count = nested.Count,
        students = nested
    });
}).AllowAnonymous();

app.MapGet("/api/departments/{departmentCode}/advisors", async (string departmentCode, MockObisClient obis) =>
{
    var code = departmentCode.Trim();
    var advisors = await obis.GetAdvisorsByDepartmentAsync(code);
    var nested = advisors.ToDictionary(
        a => a.RegistryNumber,
        a => new
        {
            a.Title,
            a.FullName,
            a.Email,
            a.DepartmentCode,
            departmentName = MockObisClient.DepartmentName,
            facultyName = MockObisClient.FacultyName,
            a.IsActive
        });

    return Results.Ok(new
    {
        departmentCode = code,
        departmentHeadEmail = MockObisClient.DepartmentHeadEmail,
        departmentHeadName = "Prof. Dr. Kemal Özkan",
        count = nested.Count,
        advisors = nested
    });
}).AllowAnonymous();

app.MapPost("/api/auth/verify", async (ObisVerifyApiRequest req, MockObisClient obis) =>
{
    var res = await obis.VerifyCredentialsAsync(req.Email ?? req.UserName ?? "", req.Password ?? "");
    return Results.Ok(new { isAuthenticated = res.IsAuthenticated });
}).AllowAnonymous();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

internal sealed record ObisVerifyApiRequest(string? Email, string? UserName, string? Password);
