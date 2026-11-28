namespace OgrenciDanismanlik.Web.Integrations.Obis;

/// <summary>
/// Bağımsız Okul / OBİS Web Servisleri sözleşmesi:
///  1) Danışman sicil no -> İç içe öğrenci listesi (6 temel alan)
///  2) 6 haneli bölüm kodu -> İç içe danışman listesi
///  3) Kurumsal e-posta + şifre -> True/False kimlik doğrulama
/// </summary>
public interface IObisClient
{
    Task<IReadOnlyList<ObisStudent>> GetStudentsByAdvisorAsync(string registryNumber, CancellationToken ct = default);
    Task<IReadOnlyList<ObisAdvisor>> GetAdvisorsByDepartmentAsync(string departmentCode, CancellationToken ct = default);
    Task<ObisStudent?> GetStudentAsync(string studentNumber, CancellationToken ct = default);
    Task<ObisAuthResult> VerifyCredentialsAsync(string email, string password, CancellationToken ct = default);
    Task<ObisAcademicCalendar?> GetAcademicCalendarAsync(CancellationToken ct = default);
}
