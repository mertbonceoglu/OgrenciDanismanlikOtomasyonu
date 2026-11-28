using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Areas.Admin.Models;

public class AdminDashboardViewModel
{
    public string DepartmentName { get; set; } = "Bilgisayar Mühendisliği";
    public string DepartmentCode { get; set; } = "331100";
    public SystemSetting Setting { get; set; } = new();

    public int ActiveStudentCount { get; set; }
    public int CanGraduateCount { get; set; }
    public int FormCompletedCount { get; set; }
    public int AdvisorCount { get; set; }
    public int HighNeedScholarshipCount { get; set; }
    public int SpecialConditionCount { get; set; }

    public List<ClassDistributionRow> ClassDistribution { get; set; } = [];
    public List<AdvisorSummaryRow> AdvisorSummaries { get; set; } = [];

    public int FormCompletionPercent =>
        ActiveStudentCount == 0 ? 0 : (int)Math.Round(100.0 * FormCompletedCount / ActiveStudentCount);
}

public class ClassDistributionRow
{
    public int ClassYear { get; set; }
    public int StudentCount { get; set; }
    public int FormCompletedCount { get; set; }
    public int CanGraduateCount { get; set; }
    public decimal? AverageGpa { get; set; }
    public int Percentage { get; set; }
}

public class AdvisorSummaryRow
{
    public int AdvisorId { get; set; }
    public string RegistryNumber { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? Email { get; set; }
    public int? PrimaryClassYear { get; set; }
    public int ActiveStudentCount { get; set; }
    public int CanGraduateCount { get; set; }
    public int FormCompletedCount { get; set; }
}
