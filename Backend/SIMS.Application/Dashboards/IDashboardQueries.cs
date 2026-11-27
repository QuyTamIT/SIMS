namespace SIMS.Application.Dashboards;

public interface IDashboardQueries
{
    Task<AdminDashboardData> GetAdminAsync(CancellationToken cancellationToken = default);
    Task<FacultyDashboardData> GetFacultyAsync(string userId, CancellationToken cancellationToken = default);
    Task<StudentDashboardData> GetStudentAsync(string userId, CancellationToken cancellationToken = default);
}
