using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Areas.Admin.Models;

public class AdminDashboardViewModel
{
    public int ActiveStudentCount { get; set; }
    public int AdvisorCount { get; set; }
    public int FormCompletedCount { get; set; }
    public int DepartmentCount { get; set; }
    public bool IsObisMock { get; set; }
    public List<ObisSyncLog> RecentSyncs { get; set; } = [];

    public int FormCompletionPercent =>
        ActiveStudentCount == 0 ? 0 : (int)Math.Round(100.0 * FormCompletedCount / ActiveStudentCount);
}
