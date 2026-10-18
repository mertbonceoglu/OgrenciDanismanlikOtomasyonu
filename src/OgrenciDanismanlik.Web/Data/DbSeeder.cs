using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Data;

/// <summary>
/// Uygulama açılışında çalışır:
///  1) Bekleyen migration'ları veritabanına uygular (veritabanı yoksa oluşturur).
///  2) Birim ağacı ve yönetici hesabı yoksa oluşturur.
///  3) Seed:DemoData = true ise örnek danışmanları ekler (öğrenciler OBİS senkronizasyonu ile gelir).
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        await db.Database.MigrateAsync();

        await SeedUnitsAsync(db);
        await SeedAdminAsync(db, hasher, config);

        if (config.GetValue<bool>("Seed:DemoData"))
            await SeedDemoAdvisorsAsync(db, hasher);
    }

    private static async Task SeedUnitsAsync(AppDbContext db)
    {
        if (await db.Units.AnyAsync())
            return;

        var university = new Unit { Name = "Üniversite", Type = UnitType.University };
        var faculty = new Unit { Name = "Teknoloji Fakültesi", Code = "TEK", Type = UnitType.Faculty, Parent = university };

        db.Units.AddRange(
            university,
            faculty,
            new Unit { Name = "Bilgisayar Mühendisliği", Code = "BLM", Type = UnitType.Department, Parent = faculty },
            new Unit { Name = "Yazılım Mühendisliği", Code = "YZM", Type = UnitType.Department, Parent = faculty },
            new Unit { Name = "Elektrik-Elektronik Mühendisliği", Code = "EEM", Type = UnitType.Department, Parent = faculty },
            new Unit { Name = "Mekatronik Mühendisliği", Code = "MKT", Type = UnitType.Department, Parent = faculty });

        await db.SaveChangesAsync();
    }

    private static async Task SeedAdminAsync(AppDbContext db, IPasswordHasher<User> hasher, IConfiguration config)
    {
        if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
            return;

        var admin = new User
        {
            UserName = config["Seed:AdminUserName"] ?? "admin",
            FullName = "Dekanlık Yöneticisi",
            Role = UserRole.Admin
        };
        admin.PasswordHash = hasher.HashPassword(admin, config["Seed:AdminPassword"] ?? "Admin123!");

        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }

    private static async Task SeedDemoAdvisorsAsync(AppDbContext db, IPasswordHasher<User> hasher)
    {
        if (await db.Advisors.AnyAsync())
            return;

        var blm = await db.Units.FirstAsync(u => u.Code == "BLM");
        var yzm = await db.Units.FirstAsync(u => u.Code == "YZM");

        db.Advisors.AddRange(
            CreateAdvisor(hasher, "10001", "Dr. Öğr. Üyesi", "Ali Yılmaz", "ali.yilmaz@uni.edu.tr", blm),
            CreateAdvisor(hasher, "10002", "Doç. Dr.", "Fatma Kılıç", "fatma.kilic@uni.edu.tr", blm),
            CreateAdvisor(hasher, "10003", "Prof. Dr.", "Hasan Ekinci", "hasan.ekinci@uni.edu.tr", yzm));

        await db.SaveChangesAsync();
    }

    private static Advisor CreateAdvisor(IPasswordHasher<User> hasher, string registryNumber, string title, string fullName, string email, Unit department)
    {
        var user = new User { UserName = registryNumber, FullName = fullName, Email = email, Role = UserRole.Advisor };
        user.PasswordHash = hasher.HashPassword(user, "Danisman123!");

        return new Advisor { User = user, RegistryNumber = registryNumber, Title = title, Department = department };
    }
}
