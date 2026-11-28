using OgrenciDanismanlik.MockObisApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<MockStore>();

var app = builder.Build();

// Bilgi / Sağlık ucu
app.MapGet("/", (MockStore store) => Results.Ok(new
{
    service = "Selçuk Üniversitesi Teknoloji Fakültesi - Bağımsız OBİS Mock Web Servisi",
    departmentCode = MockStore.DepartmentCode,
    departmentName = MockStore.DepartmentName,
    advisorCount = store.Advisors.Count,
    studentCount = store.Students.Count,
    endpoints = new[]
    {
        "GET  /api/advisors/{registryNumber}/students  (1. Servis: Sicil no ile iç içe öğrenci listesi)",
        "GET  /api/departments/{departmentCode}/advisors (2. Servis: 6 haneli bölüm kodu ile danışman listesi)",
        "POST /api/auth/verify                           (3. Servis: True/False kimlik doğrulama)",
        "GET  /api/students/{studentNumber}              (Tekil öğrenci özeti)",
        "GET  /api/academic-calendar/current             (Öğretim yılı ve dönem tarihleri)"
    }
}));

// 1. Web Servisi: Danışman sicil numarası (4-5 hane) gönderildiğinde
// öğrenci numaralarının altında iç içe 6 temel bilgi döner.
app.MapGet("/api/advisors/{registryNumber}/students", (string registryNumber, MockStore store) =>
{
    var sicil = registryNumber.Trim();
    if (!store.Advisors.ContainsKey(sicil))
        return Results.NotFound(new { message = $"'{sicil}' sicil numaralı danışman bulunamadı." });

    var nestedStudents = store.Students
        .Where(kv => string.Equals(kv.Value.AdvisorRegistryNumber, sicil, StringComparison.OrdinalIgnoreCase))
        .OrderBy(kv => kv.Key)
        .ToDictionary(kv => kv.Key, kv => kv.Value.Data);

    return Results.Ok(new
    {
        advisorRegistryNumber = sicil,
        count = nestedStudents.Count,
        students = nestedStudents
    });
});

// 2. Web Servisi: 6 haneli bölüm kodu gönderildiğinde bölümdeki hocaların sicil numaraları
// ve her sicilin altında iç içe danışman bilgileri döner.
app.MapGet("/api/departments/{departmentCode}/advisors", (string departmentCode, MockStore store) =>
{
    var code = departmentCode.Trim();
    var nestedAdvisors = store.Advisors
        .Where(kv => string.Equals(kv.Value.DepartmentCode, code, StringComparison.OrdinalIgnoreCase))
        .OrderBy(kv => kv.Key)
        .ToDictionary(kv => kv.Key, kv => kv.Value);

    return Results.Ok(new
    {
        departmentCode = code,
        departmentHeadEmail = MockStore.DepartmentHeadEmail,
        departmentHeadName = $"{MockStore.DepartmentHeadTitle} {MockStore.DepartmentHeadName}",
        count = nestedAdvisors.Count,
        advisors = nestedAdvisors
    });
});

// 3. Web Servisi: Kurumsal e-posta ve şifre doğrulama (Şifre asla dışarı sızdırılmaz, rol dönülmez, sadece true/false döner)
app.MapPost("/api/auth/verify", (AuthVerifyRequest request, MockStore store) =>
{
    var result = store.VerifyCredentials(request.Email ?? request.UserName, request.Password);
    return Results.Ok(result);
});

// Tekil öğrenci bilgisi (pasif/mezun kontrolü ve anlık giriş tamamlama için)
app.MapGet("/api/students/{studentNumber}", (string studentNumber, MockStore store) =>
{
    var no = studentNumber.Trim();
    if (!store.Students.TryGetValue(no, out var entry))
        return Results.NotFound();

    return Results.Ok(new
    {
        studentNumber = no,
        advisorRegistryNumber = entry.AdvisorRegistryNumber,
        data = entry.Data
    });
});

// Öğretim yılı ve dönem tarihleri
app.MapGet("/api/academic-calendar/current", (MockStore store) =>
    Results.Ok(store.CurrentCalendar));

app.Run();
