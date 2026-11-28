using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Services;

/// <summary>
/// Danışman ve Bölüm Başkanı ekranlarında kullanılan ortak çok kriterli dinamik filtre modeli.
/// </summary>
public class StudentFilterModel
{
    public string? Search { get; set; }
    public string Status { get; set; } = "active"; // active, can_graduate, archived, all
    public string SortBy { get; set; } = "default"; // default, score_desc, gpa_desc
    public int? ClassYear { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int? AdvisorId { get; set; }
    public EducationType? EducationType { get; set; }
    public bool? CanGraduate { get; set; }
    public bool? FormCompleted { get; set; }

    public decimal? MinGpa { get; set; }
    public decimal? MaxGpa { get; set; }

    public int? MinScore { get; set; }
    public int? MaxScore { get; set; }

    public BloodType? BloodType { get; set; }
    public string? BirthPlace { get; set; }
    public string? FamilyCity { get; set; }
    public HousingType? HousingType { get; set; }
    public FamilyHousingType? FamilyHousingType { get; set; }
    public ParentsMaritalStatus? ParentsMaritalStatus { get; set; }

    public bool? HasOfficialDisability { get; set; }
    public bool? HasNonReportedIssue { get; set; }
    public bool? HasChronicIllness { get; set; }
    public bool? IsMartyrOrVeteranChild { get; set; }
    public bool? StayedInOrphanage { get; set; }

    /// <summary>
    /// any_grant: Herhangi bir karşılıksız burs alan (KYK veya diğer kurum)
    /// none_grant: Hiç karşılıksız burs almayan
    /// kyk_grant: KYK bursu alan
    /// other_grant: Diğer kurum/vakıflardan burs alan
    /// loan: KYK öğrenim kredisi alan
    /// </summary>
    public string? ScholarshipFilter { get; set; }
    public StudentWorkType? WorkType { get; set; }

    public int? MinStudyingSiblings { get; set; }
    public decimal? MaxFamilyIncome { get; set; }

    public int ActiveAdvancedFilterCount
    {
        get
        {
            int c = 0;
            if (AdvisorId.HasValue) c++;
            if (EducationType.HasValue) c++;
            if (CanGraduate.HasValue) c++;
            if (FormCompleted.HasValue) c++;
            if (MinGpa.HasValue) c++;
            if (MaxGpa.HasValue) c++;
            if (MinScore.HasValue) c++;
            if (MaxScore.HasValue) c++;
            if (BloodType.HasValue) c++;
            if (!string.IsNullOrWhiteSpace(BirthPlace)) c++;
            if (!string.IsNullOrWhiteSpace(FamilyCity)) c++;
            if (HousingType.HasValue) c++;
            if (FamilyHousingType.HasValue) c++;
            if (ParentsMaritalStatus.HasValue) c++;
            if (HasOfficialDisability.HasValue) c++;
            if (HasNonReportedIssue.HasValue) c++;
            if (HasChronicIllness.HasValue) c++;
            if (IsMartyrOrVeteranChild.HasValue) c++;
            if (StayedInOrphanage.HasValue) c++;
            if (!string.IsNullOrWhiteSpace(ScholarshipFilter)) c++;
            if (WorkType.HasValue) c++;
            if (MinStudyingSiblings.HasValue) c++;
            if (MaxFamilyIncome.HasValue) c++;
            return c;
        }
    }

    public bool HasAnyFilter =>
        !string.IsNullOrWhiteSpace(Search) ||
        !string.Equals(Status, "active", StringComparison.OrdinalIgnoreCase) ||
        ClassYear.HasValue ||
        ActiveAdvancedFilterCount > 0;
}

public sealed class StudentWithEvaluation
{
    public Student Student { get; set; } = null!;
    public ScholarshipEvaluationResult Evaluation { get; set; } = null!;
}

public class StudentQueryService(
    AppDbContext db,
    SystemSettingService settingService,
    ScholarshipScoringService scoringService)
{
    public async Task<(List<StudentWithEvaluation> Items, int TotalCount, SystemSetting Setting)> QueryAsync(
        StudentFilterModel filter,
        int? restrictToAdvisorId = null,
        bool paginate = false,
        CancellationToken ct = default)
    {
        var setting = await settingService.GetOrCreateAsync(ct);

        IQueryable<Student> query = db.Students
            .Include(s => s.Department).ThenInclude(d => d.Parent)
            .Include(s => s.CurrentAdvisor).ThenInclude(a => a!.User)
            .Include(s => s.PersonalInfo)
            .Include(s => s.HealthInfo)
            .Include(s => s.FamilyInfo)
            .Include(s => s.Parents)
            .Include(s => s.OtherScholarships)
            .AsNoTracking();

        if (restrictToAdvisorId.HasValue)
        {
            var advId = restrictToAdvisorId.Value;
            if (string.Equals(filter.Status, "archived", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(s => s.Status != StudentStatus.Active &&
                    (s.CurrentAdvisorId == advId || s.AdvisorAssignments.Any(a => a.AdvisorId == advId)));
            }
            else if (string.Equals(filter.Status, "all", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(s => s.CurrentAdvisorId == advId || s.AdvisorAssignments.Any(a => a.AdvisorId == advId));
            }
            else if (string.Equals(filter.Status, "can_graduate", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(s => s.CurrentAdvisorId == advId && s.Status == StudentStatus.Active && s.CanGraduate);
            }
            else
            {
                query = query.Where(s => s.CurrentAdvisorId == advId && s.Status == StudentStatus.Active);
            }
        }
        else
        {
            if (string.Equals(filter.Status, "active", StringComparison.OrdinalIgnoreCase))
                query = query.Where(s => s.Status == StudentStatus.Active);
            else if (string.Equals(filter.Status, "can_graduate", StringComparison.OrdinalIgnoreCase))
                query = query.Where(s => s.Status == StudentStatus.Active && s.CanGraduate);
            else if (string.Equals(filter.Status, "archived", StringComparison.OrdinalIgnoreCase))
                query = query.Where(s => s.Status != StudentStatus.Active);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(s =>
                s.StudentNumber.Contains(term) ||
                (s.FirstName + " " + s.LastName).Contains(term));
        }

        if (filter.ClassYear.HasValue)
            query = query.Where(s => s.ClassYear == filter.ClassYear.Value);

        if (filter.AdvisorId.HasValue)
            query = query.Where(s => s.CurrentAdvisorId == filter.AdvisorId.Value);

        if (filter.EducationType.HasValue)
            query = query.Where(s => s.EducationType == filter.EducationType.Value);

        if (filter.CanGraduate.HasValue)
            query = query.Where(s => s.CanGraduate == filter.CanGraduate.Value);

        if (filter.FormCompleted.HasValue)
            query = filter.FormCompleted.Value
                ? query.Where(s => s.FormCompletedAt != null)
                : query.Where(s => s.FormCompletedAt == null);

        if (filter.MinGpa.HasValue)
            query = query.Where(s => s.Gpa != null && s.Gpa >= filter.MinGpa.Value);

        if (filter.MaxGpa.HasValue)
            query = query.Where(s => s.Gpa != null && s.Gpa <= filter.MaxGpa.Value);

        if (filter.BloodType.HasValue)
            query = query.Where(s => s.PersonalInfo != null && s.PersonalInfo.BloodType == filter.BloodType.Value);

        if (!string.IsNullOrWhiteSpace(filter.BirthPlace))
        {
            var bp = filter.BirthPlace.Trim();
            query = query.Where(s => s.PersonalInfo != null && s.PersonalInfo.BirthPlace != null && s.PersonalInfo.BirthPlace.Contains(bp));
        }

        if (!string.IsNullOrWhiteSpace(filter.FamilyCity))
        {
            var fc = filter.FamilyCity.Trim();
            query = query.Where(s => s.FamilyInfo != null && s.FamilyInfo.FamilyCity != null && s.FamilyInfo.FamilyCity.Contains(fc));
        }

        if (filter.HousingType.HasValue)
            query = query.Where(s => s.PersonalInfo != null && s.PersonalInfo.HousingType == filter.HousingType.Value);

        if (filter.FamilyHousingType.HasValue)
            query = query.Where(s => s.FamilyInfo != null && s.FamilyInfo.FamilyHousingType == filter.FamilyHousingType.Value);

        if (filter.ParentsMaritalStatus.HasValue)
            query = query.Where(s => s.FamilyInfo != null && s.FamilyInfo.ParentsMaritalStatus == filter.ParentsMaritalStatus.Value);

        if (filter.HasOfficialDisability.HasValue)
            query = filter.HasOfficialDisability.Value
                ? query.Where(s => s.HealthInfo != null && s.HealthInfo.HasDisability)
                : query.Where(s => s.HealthInfo == null || !s.HealthInfo.HasDisability);

        if (filter.HasNonReportedIssue.HasValue)
            query = filter.HasNonReportedIssue.Value
                ? query.Where(s => s.HealthInfo != null && s.HealthInfo.HasNonReportedIssue)
                : query.Where(s => s.HealthInfo == null || !s.HealthInfo.HasNonReportedIssue);

        if (filter.HasChronicIllness.HasValue)
            query = query.Where(s => s.HealthInfo != null && s.HealthInfo.HasChronicIllness == filter.HasChronicIllness.Value);

        if (filter.IsMartyrOrVeteranChild == true)
            query = query.Where(s => s.HealthInfo != null && s.HealthInfo.IsMartyrOrVeteranChild);
        else if (filter.IsMartyrOrVeteranChild == false)
            query = query.Where(s => s.HealthInfo == null || !s.HealthInfo.IsMartyrOrVeteranChild);

        if (filter.StayedInOrphanage == true)
            query = query.Where(s => s.HealthInfo != null && s.HealthInfo.StayedInOrphanage);

        if (filter.WorkType.HasValue)
            query = query.Where(s => s.FamilyInfo != null && s.FamilyInfo.WorkType == filter.WorkType.Value);

        if (filter.MinStudyingSiblings.HasValue)
        {
            int minSib = filter.MinStudyingSiblings.Value;
            query = query.Where(s => s.FamilyInfo != null &&
                (s.FamilyInfo.SiblingsInPrimaryOrMiddleSchool +
                 s.FamilyInfo.SiblingsInHighSchool +
                 s.FamilyInfo.SiblingsInUniversityInCity +
                 s.FamilyInfo.SiblingsInUniversityOutOfCity) >= minSib);
        }

        if (filter.MaxFamilyIncome.HasValue)
            query = query.Where(s => s.FamilyInfo != null && s.FamilyInfo.FamilyMonthlyIncome != null &&
                s.FamilyInfo.FamilyMonthlyIncome <= filter.MaxFamilyIncome.Value);

        switch (filter.ScholarshipFilter)
        {
            case "any_grant":
                query = query.Where(s => (s.FamilyInfo != null && (s.FamilyInfo.ReceivesKykScholarship || s.FamilyInfo.ReceivesOtherScholarship || s.FamilyInfo.HasScholarship)) || s.OtherScholarships.Any());
                break;
            case "none_grant":
                query = query.Where(s => s.FamilyInfo != null && !s.FamilyInfo.ReceivesKykScholarship && !s.FamilyInfo.ReceivesOtherScholarship && !s.FamilyInfo.HasScholarship && !s.OtherScholarships.Any());
                break;
            case "kyk_grant":
                query = query.Where(s => s.FamilyInfo != null && s.FamilyInfo.ReceivesKykScholarship);
                break;
            case "other_grant":
                query = query.Where(s => (s.FamilyInfo != null && s.FamilyInfo.ReceivesOtherScholarship) || s.OtherScholarships.Any());
                break;
            case "loan":
                query = query.Where(s => s.FamilyInfo != null && s.FamilyInfo.HasStudentLoan);
                break;
        }

        var rawList = await query
            .OrderBy(s => s.ClassYear)
            .ThenBy(s => s.FirstName)
            .ThenBy(s => s.LastName)
            .ToListAsync(ct);

        var evaluated = rawList
            .Select(s => new StudentWithEvaluation
            {
                Student = s,
                Evaluation = scoringService.Evaluate(s, setting)
            })
            .Where(x => !filter.MinScore.HasValue || (x.Evaluation.HasData && x.Evaluation.TotalScore >= filter.MinScore.Value))
            .Where(x => !filter.MaxScore.HasValue || (x.Evaluation.HasData && x.Evaluation.TotalScore <= filter.MaxScore.Value))
            .ToList();

        evaluated = filter.SortBy switch
        {
            "score_desc" => evaluated.OrderByDescending(x => x.Evaluation.HasData ? x.Evaluation.TotalScore : -1).ThenBy(x => x.Student.FirstName).ToList(),
            "gpa_desc" => evaluated.OrderByDescending(x => x.Student.Gpa ?? -1m).ThenBy(x => x.Student.FirstName).ToList(),
            _ => evaluated
        };

        var totalCount = evaluated.Count;
        if (paginate)
        {
            var pageSize = filter.PageSize is 15 or 20 or 50 or 100 ? filter.PageSize : 20;
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            var currentPage = Math.Clamp(filter.Page < 1 ? 1 : filter.Page, 1, totalPages);
            evaluated = evaluated.Skip((currentPage - 1) * pageSize).Take(pageSize).ToList();
        }

        return (evaluated, totalCount, setting);
    }
}
