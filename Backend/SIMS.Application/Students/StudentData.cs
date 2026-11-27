using SIMS.Application.Common;
namespace SIMS.Application.Students;

public sealed record StudentListQuery(string? Search = null, Guid? DepartmentId = null, string Status = "active",
    string Sort = "code", bool Descending = false, int Page = 1, int PageSize = 20);


public sealed record StudentSummary
{
    public Guid Id { get; init; }
    public required string Code { get; init; }
    public string? Name { get; init; }
    public string? Email { get; init; }
    public string? UserId { get; init; }
    public bool AccountActive { get; init; }
    public bool StudentRole { get; init; }
    public int LinkedProfiles { get; init; }
    public Guid DepartmentId { get; init; }
    public required string Department { get; init; }
    public bool DepartmentDeleted { get; init; }
    public DateTime EnrollmentDate { get; init; }
    public bool IsDeleted { get; init; }
}

public sealed record StudentProfile(Guid Id, string Code, string? UserId, DateTime DateOfBirth, string Address,
    DateTime EnrollmentDate, Guid DepartmentId, DateTime CreatedAt, DateTime? UpdatedAt, bool IsDeleted);

public sealed record StudentEnrollment(Guid Id, string Course, string Semester, DateTime EnrollmentDate,
    double? Grade, bool RelatedUnavailable);
public sealed record StudentAcademicResult(Guid Id, string Semester, double GPA, double CPA, string Status, bool RelatedUnavailable);
public sealed record StudentDetails(StudentProfile Profile, StudentSummary Summary,
    PageResult<StudentEnrollment> Enrollments, PageResult<StudentAcademicResult> Results, int AllEnrollments, int AllResults);
