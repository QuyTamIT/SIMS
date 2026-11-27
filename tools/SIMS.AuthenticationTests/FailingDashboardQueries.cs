using SIMS.Application.Dashboards;

namespace SIMS.AuthenticationTests;

internal sealed class FailingDashboardQueries(string sensitiveDetail) : IDashboardQueries
{
    public Task<AdminDashboardData> GetAdminAsync(CancellationToken ct = default) => throw new InvalidOperationException(sensitiveDetail);
    public Task<FacultyDashboardData> GetFacultyAsync(string userId, CancellationToken ct = default) => throw new InvalidOperationException(sensitiveDetail);
    public Task<StudentDashboardData> GetStudentAsync(string userId, CancellationToken ct = default) => throw new InvalidOperationException(sensitiveDetail);
}
