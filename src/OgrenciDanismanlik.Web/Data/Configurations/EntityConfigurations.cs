using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Data.Configurations;

public class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(50);
        builder.HasIndex(x => x.Code).IsUnique().HasFilter("[Code] IS NOT NULL");

        builder.HasOne(x => x.Parent)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(x => x.UserName).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => x.UserName).IsUnique();
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(150);
        builder.HasIndex(x => x.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
    }
}

public class AdvisorConfiguration : IEntityTypeConfiguration<Advisor>
{
    public void Configure(EntityTypeBuilder<Advisor> builder)
    {
        builder.Property(x => x.RegistryNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => x.RegistryNumber).IsUnique();
        builder.Property(x => x.Title).HasMaxLength(50);
        builder.Ignore(x => x.DisplayName);

        builder.HasOne(x => x.User)
            .WithOne(x => x.Advisor)
            .HasForeignKey<Advisor>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Department)
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.Property(x => x.StudentNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => x.StudentNumber).IsUnique();
        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Gpa).HasPrecision(4, 2);
        builder.Property(x => x.CanGraduate).HasDefaultValue(false);
        builder.Property(x => x.KvkkVersion).HasMaxLength(20);
        builder.Ignore(x => x.FullName);

        builder.HasOne(x => x.User)
            .WithOne(x => x.Student)
            .HasForeignKey<Student>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Department)
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CurrentAdvisor)
            .WithMany(x => x.Students)
            .HasForeignKey(x => x.CurrentAdvisorId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.PersonalInfo).WithOne(x => x.Student)
            .HasForeignKey<StudentPersonalInfo>(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.HealthInfo).WithOne(x => x.Student)
            .HasForeignKey<StudentHealthInfo>(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.FamilyInfo).WithOne(x => x.Student)
            .HasForeignKey<StudentFamilyInfo>(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Parents).WithOne(x => x.Student)
            .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.OtherScholarships).WithOne(x => x.Student)
            .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class AdvisorAssignmentConfiguration : IEntityTypeConfiguration<AdvisorAssignment>
{
    public void Configure(EntityTypeBuilder<AdvisorAssignment> builder)
    {
        builder.HasOne(x => x.Student)
            .WithMany(x => x.AdvisorAssignments)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Advisor)
            .WithMany()
            .HasForeignKey(x => x.AdvisorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AdvisorNoteConfiguration : IEntityTypeConfiguration<AdvisorNote>
{
    public void Configure(EntityTypeBuilder<AdvisorNote> builder)
    {
        builder.Property(x => x.AuthorName).HasMaxLength(200).HasDefaultValue("");
        builder.Property(x => x.Subject).HasMaxLength(200).HasDefaultValue("");
        builder.Property(x => x.Content).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.MeetingDate).HasDefaultValueSql("GETDATE()");
        builder.Property(x => x.Category).HasDefaultValue(AdvisorNoteCategory.General).HasSentinel((AdvisorNoteCategory)0);

        builder.HasOne(x => x.Student)
            .WithMany(x => x.Notes)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Author)
            .WithMany()
            .HasForeignKey(x => x.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StudentPersonalInfoConfiguration : IEntityTypeConfiguration<StudentPersonalInfo>
{
    public void Configure(EntityTypeBuilder<StudentPersonalInfo> builder)
    {
        builder.Property(x => x.PhotoPath).HasMaxLength(300);
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.Email).HasMaxLength(150);
        builder.Property(x => x.BirthPlace).HasMaxLength(100);
        builder.Property(x => x.HousingTypeOther).HasMaxLength(150);
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.PreviousSchool).HasMaxLength(200);
    }
}

public class StudentHealthInfoConfiguration : IEntityTypeConfiguration<StudentHealthInfo>
{
    public void Configure(EntityTypeBuilder<StudentHealthInfo> builder)
    {
        builder.Property(x => x.DisabilityDescription).HasMaxLength(300);
        builder.Property(x => x.HasNonReportedIssue).HasDefaultValue(false);
        builder.Property(x => x.NonReportedIssueDescription).HasMaxLength(500);
        builder.Property(x => x.ChronicIllnessDescription).HasMaxLength(300);
        builder.Property(x => x.IsDisasterVictim).HasDefaultValue(false);
        builder.Property(x => x.IsNationalAthlete).HasDefaultValue(false);
    }
}

public class StudentParentConfiguration : IEntityTypeConfiguration<StudentParent>
{
    public void Configure(EntityTypeBuilder<StudentParent> builder)
    {
        builder.HasIndex(x => new { x.StudentId, x.ParentType }).IsUnique();
        builder.Property(x => x.FullName).HasMaxLength(150);
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.Occupation).HasMaxLength(100);
        builder.Property(x => x.Workplace).HasMaxLength(200);
    }
}

public class StudentFamilyInfoConfiguration : IEntityTypeConfiguration<StudentFamilyInfo>
{
    public void Configure(EntityTypeBuilder<StudentFamilyInfo> builder)
    {
        builder.Property(x => x.FamilyCity).HasMaxLength(80);
        builder.Property(x => x.FamilyAddress).HasMaxLength(500);
        builder.Property(x => x.FamilyPhone).HasMaxLength(20);
        builder.Property(x => x.DisabledSiblingNote).HasMaxLength(200);
        builder.Property(x => x.ReceivesKykScholarship).HasDefaultValue(false);
        builder.Property(x => x.ReceivesOtherScholarship).HasDefaultValue(false);
        builder.Property(x => x.WorkType).HasDefaultValue(StudentWorkType.None).HasSentinel((StudentWorkType)(-1));
    }
}

public class StudentScholarshipConfiguration : IEntityTypeConfiguration<StudentScholarship>
{
    public void Configure(EntityTypeBuilder<StudentScholarship> builder)
    {
        builder.Property(x => x.InstitutionName).HasMaxLength(200).IsRequired();
    }
}

public class ObisSyncLogConfiguration : IEntityTypeConfiguration<ObisSyncLog>
{
    public void Configure(EntityTypeBuilder<ObisSyncLog> builder)
    {
        builder.Property(x => x.TriggeredBy).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ErrorMessage).HasMaxLength(2000);
    }
}

public class AdvisorAnnouncementConfiguration : IEntityTypeConfiguration<AdvisorAnnouncement>
{
    public void Configure(EntityTypeBuilder<AdvisorAnnouncement> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Content).HasMaxLength(2000).IsRequired();

        builder.HasOne(x => x.Advisor)
            .WithMany()
            .HasForeignKey(x => x.AdvisorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TargetStudent)
            .WithMany()
            .HasForeignKey(x => x.TargetStudentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.Property(x => x.AcademicYear).HasMaxLength(30).IsRequired();
        builder.Property(x => x.SemesterName).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ActiveDepartmentCode).HasMaxLength(20).IsRequired();
    }
}
