using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Areas.Student.Models;

public class StudentDashboardViewModel
{
    public string FullName { get; set; } = "";
    public string StudentNumber { get; set; } = "";
    public string FacultyName { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public int ClassYear { get; set; }
    public EducationType EducationType { get; set; }
    public decimal? Gpa { get; set; }
    public bool CanGraduate { get; set; }
    public string? AdvisorName { get; set; }
    public string? AdvisorEmail { get; set; }
    public string? PhotoPath { get; set; }
    public DateTime? FormCompletedAt { get; set; }
    public DateTime? LastUpdatedAt { get; set; }
    public SystemSetting Setting { get; set; } = new();

    public List<StudentAnnouncementItem> Announcements { get; set; } = [];
}

public class StudentAnnouncementItem
{
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public bool IsPersonal { get; set; }
    public DateTime CreatedAt { get; set; }
}
