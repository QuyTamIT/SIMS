using SIMS.Application.Common;

namespace SIMS.Application.Faculties;

public sealed record FacultyListQuery(string? Search = null, Guid? DepartmentId = null, string Status = "active",
    string Sort = "code", bool Descending = false, int Page = 1, int PageSize = 20);
public sealed record FacultySummary
{
    public Guid Id { get; init; }
    public required string Code { get; init; }
    public string? Name { get; init; }
    public string? Email { get; init; }
    public string? UserId { get; init; }
    public bool AccountActive { get; init; }
    public bool FacultyRole { get; init; }
    public int LinkedProfiles { get; init; }
    public required string Title { get; init; }
    public DateTime HireDate { get; init; }
    public Guid DepartmentId { get; init; }
    public required string Department { get; init; }
    public bool DepartmentDeleted { get; init; }
    public bool IsDeleted { get; init; }
    public int ActiveCourses { get; init; }
}
public sealed record FacultyProfile(Guid Id, string Code, string Title, DateTime HireDate, Guid DepartmentId,
    string? UserId, bool IsDeleted, DateTime CreatedAt, DateTime? UpdatedAt);
public sealed record AssignedFacultyCourse(Guid Id, string Code, string Title, int Credits, string Department, bool DepartmentDeleted, bool IsDeleted);
public sealed record FacultyDetails(FacultyProfile Profile, FacultySummary Summary, PageResult<AssignedFacultyCourse> Courses, int AllCourses);
public sealed record FacultyWriteData(string? Title, DateTime? HireDate, Guid? DepartmentId, string? UserId);
public sealed record CreateFacultyCommand(string? Code, FacultyWriteData Data);
public sealed record EditFacultyCommand(FacultyWriteData Data, DateTime? ExpectedUpdatedAt);
public enum FacultyOutcome { Saved, Unchanged, Invalid, Missing, Conflict, AssignedCourses }
public sealed record FacultyMutationResult(FacultyOutcome Outcome, Guid? Id = null, IReadOnlyDictionary<string, string>? Errors = null);
