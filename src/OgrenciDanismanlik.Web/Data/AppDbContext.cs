using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Data;

/// <summary>
/// Veritabanı bağlamı (Entity Framework Core - Code First).
/// Tablo ayarları (uzunluk, index, ilişki) Data/Configurations klasöründeki
/// sınıflarda, her tablo için ayrı dosyada tutulur.
///
/// Yeni alan eklemek için: Entity sınıfına property ekleyin, ardından
///   dotnet ef migrations add AlanAdi --project src/OgrenciDanismanlik.Web
/// komutunu çalıştırın. Uygulama açılışta migration'ları otomatik uygular.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Advisor> Advisors => Set<Advisor>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<AdvisorAssignment> AdvisorAssignments => Set<AdvisorAssignment>();
    public DbSet<AdvisorNote> AdvisorNotes => Set<AdvisorNote>();
    public DbSet<StudentPersonalInfo> StudentPersonalInfos => Set<StudentPersonalInfo>();
    public DbSet<StudentHealthInfo> StudentHealthInfos => Set<StudentHealthInfo>();
    public DbSet<StudentParent> StudentParents => Set<StudentParent>();
    public DbSet<StudentFamilyInfo> StudentFamilyInfos => Set<StudentFamilyInfo>();
    public DbSet<ObisSyncLog> ObisSyncLogs => Set<ObisSyncLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Bu projedeki tüm IEntityTypeConfiguration sınıflarını otomatik uygular.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Para / not ortalaması gibi tüm decimal alanlar için varsayılan hassasiyet.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SetTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        SetTimestamps();
        return base.SaveChanges();
    }

    /// <summary>Eklenen kayıtlara CreatedAt, güncellenen kayıtlara UpdatedAt yazar.</summary>
    private void SetTimestamps()
    {
        var now = DateTime.Now;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreatedAt = now;
            else if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = now;
        }
    }
}
