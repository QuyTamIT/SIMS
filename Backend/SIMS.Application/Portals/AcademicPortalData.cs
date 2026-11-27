using SIMS.Application.Common;
using SIMS.Application.Dashboards;

namespace SIMS.Application.Portals;

public sealed record PortalQuery(string? Search = null, Guid? DepartmentId = null, Guid? SemesterId = null, string Sort = "code", bool Descending = false, int Page = 1, int PageSize = 20);
public sealed record RosterQuery(string? Search = null, Guid? SemesterId = null, int Page = 1, int PageSize = 20, string Graded = "all", string Sort = "code", bool Descending = false);
public sealed record SemesterOption(Guid Id, string Name, bool Active);
public sealed record PortalCourse
{
    public Guid Id { get; init; }
    public required string Code { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public int Credits { get; init; }
    public Guid DepartmentId { get; init; }
    public required string Department { get; init; }
    public string? Prerequisite { get; init; }
    public string? FacultyName { get; init; }
    public bool Assigned { get; init; }
    public bool FacultyUnavailable { get; init; }
}
public sealed record PortalCourseList(ProfileState State, PageResult<PortalCourse> Page, IReadOnlyList<DepartmentOption> Departments, IReadOnlyList<SemesterOption> Semesters, PortalQuery Query, bool Faculty);
public sealed record RosterStudent
{
    public double? Grade { get; init; }
    public Guid EnrollmentId { get; init; }
    public required string Code { get; init; }
    public string? Name { get; init; }
    public required string Semester { get; init; }
    public DateTime EnrollmentDate { get; init; }
}
public sealed record FacultyRoster(PortalCourse Course, PageResult<RosterStudent> Students, IReadOnlyList<SemesterOption> Semesters, RosterQuery Query);
public sealed record OwnCourseEnrollment(string Semester, DateTime EnrollmentDate);
public sealed record StudentCourseInfo(PortalCourse Course, PageResult<OwnCourseEnrollment> Enrollments);
public interface IAcademicPortalQueries
{
    Task<PortalCourseList> GetFacultyCoursesAsync(string userId, PortalQuery query, CancellationToken ct = default);
    Task<PortalCourseList> GetStudentCoursesAsync(string userId, PortalQuery query, CancellationToken ct = default);
    Task<FacultyRoster?> GetRosterAsync(string userId, Guid courseId, RosterQuery query, CancellationToken ct = default);
    Task<StudentCourseInfo?> GetStudentCourseAsync(string userId, Guid courseId, int page = 1, CancellationToken ct = default);
}
public static class PortalQueryRules
{
    public static void Validate(PortalQuery query)
    {
        if (query.Search?.Length > 128 || query.DepartmentId == Guid.Empty || query.SemesterId == Guid.Empty ||
            query.Sort is not ("code" or "title" or "credits") || query.PageSize is not (10 or 20 or 50))
            throw new ManagementInputException("Bộ lọc môn của tôi không hợp lệ.");
    }
}
