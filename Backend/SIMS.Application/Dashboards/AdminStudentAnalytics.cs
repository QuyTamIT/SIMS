namespace SIMS.Application.Dashboards;

// Read models separate from Faculty dashboard contracts to keep parallel work isolated.
public sealed record AdminAnalyticsData(long ActiveEnrollments, long GradedEnrollments,
    long PendingEnrollments, long UnassignedCourses, long UnlinkedStudentAccounts,
    long UnlinkedFacultyAccounts, IReadOnlyList<string> ActiveSemesters);

public sealed record StudentGpaData(string Semester, DateTime StartDate, bool IsActive,
    double GPA, double CPA, string AcademicStatus, bool IsPreviousSemester = false);

public interface IAdminStudentDashboardQueries
{
    Task<AdminAnalyticsData> GetAdminAnalyticsAsync(CancellationToken cancellationToken = default);
    Task<StudentGpaData?> GetLatestStudentGpaAsync(string userId, Guid studentId,
        CancellationToken cancellationToken = default);
}
