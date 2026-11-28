using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Areas.Advisor.Models;

public class AdvisorDashboardViewModel
{
    public string AdvisorName { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public SystemSetting Setting { get; set; } = new();

    public int ActiveStudentCount { get; set; }
    public int FormCompletedCount { get; set; }
    public int CanGraduateCount { get; set; }
    public int MeetingCount { get; set; }

    public List<AdvisorClassCountRow> ClassCounts { get; set; } = [];
    public List<AdvisorRecentMeetingRow> RecentMeetings { get; set; } = [];
}

public class AdvisorClassCountRow
{
    public int ClassYear { get; set; }
    public int StudentCount { get; set; }
    public int FormCompletedCount { get; set; }
}

public class AdvisorRecentMeetingRow
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string StudentNumber { get; set; } = "";
    public string Subject { get; set; } = "";
    public DateTime MeetingDate { get; set; }
}
