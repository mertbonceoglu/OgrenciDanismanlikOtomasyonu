using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Areas.Advisor.Models;

public class AdvisorDashboardViewModel
{
    public string AdvisorName { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public string? Search { get; set; }
    public List<AdvisorStudentRow> Students { get; set; } = [];
    public List<ReminderRow> UpcomingReminders { get; set; } = [];

    public int TotalCount => Students.Count;
    public int FormCompletedCount => Students.Count(s => s.FormCompleted);
    public int FormPendingCount => TotalCount - FormCompletedCount;
}

public class AdvisorStudentRow
{
    public int Id { get; set; }
    public string StudentNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public int ClassYear { get; set; }
    public EducationType EducationType { get; set; }
    public decimal? Gpa { get; set; }
    public bool FormCompleted { get; set; }
    public string? PhotoPath { get; set; }
}

public class ReminderRow
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime ReminderDate { get; set; }
}
