using SIMS.Application.Common;
using SIMS.Application.Academics;
using SIMS.Domain.Entities;

namespace SIMS.Application.Courses;

public sealed record CourseQuery(string? Search = null, Guid? DepartmentId = null, int? Credits = null, Guid? FacultyId = null,
    string Assignment = "all", string Status = "active", string Sort = "code", bool Descending = false, int Page = 1, int PageSize = 20);
public sealed record CourseRow
{
    public Guid Id { get; init; }
    public required string Code { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public int Credits { get; init; }
    public Guid DepartmentId { get; init; }
    public required string Department { get; init; }
    public bool DepartmentDeleted { get; init; }
    public Guid? PrerequisiteCourseId { get; init; }
    public string? Prerequisite { get; init; }
    public bool PrerequisiteDeleted { get; init; }
    public Guid? AssignedFacultyId { get; init; }
    public string? FacultyCode { get; init; }
    public string? FacultyName { get; init; }
    public bool FacultyUnavailable { get; init; }
    public bool IsDeleted { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public int Enrollments { get; init; }
    public int Dependents { get; init; }
    public int AllEnrollments { get; init; }
}
public sealed record CourseInput(string? Code, string? Title, string? Description, int? Credits, Guid? DepartmentId, Guid? PrerequisiteCourseId);
public sealed record PrerequisiteLink(Guid Id, Guid? Parent, bool IsDeleted);
public sealed record AcademicReference
{
    public Guid Id { get; init; }
    public required string Label { get; init; }
    public bool Available { get; init; } = true;
}
public enum CourseWriteKind { Profile, State, Assignment }
public interface ICourseQueries
{
    Task<PageResult<CourseRow>> GetListAsync(CourseQuery query, CancellationToken ct = default);
    Task<CourseRow?> GetDetailsAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<DepartmentOption>> GetDepartmentsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AcademicReference>> ReferencesAsync(string kind, string? query, Guid? exceptId = null, Guid? currentId = null, CancellationToken ct = default);
}
public interface ICourseManagementService : ICourseQueries
{
    Task<AcademicResult> SaveAsync(Guid? id, CourseInput input, DateTime? expected, CancellationToken ct = default);
    Task<AcademicResult> SetDeletedAsync(Guid id, bool deleted, DateTime? expected, CancellationToken ct = default);
}
public interface ITeachingAssignmentService
{
    Task<AcademicResult> AssignAsync(Guid courseId, Guid? facultyId, DateTime? expected, CancellationToken ct = default);
}
public interface ICourseStore : ICourseQueries
{
    Task<Course?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> CodeExistsAsync(string code, Guid? except, CancellationToken ct);
    Task<bool> DepartmentExistsAsync(Guid id, bool activeOnly, CancellationToken ct);
    Task<bool> FacultyAvailableAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PrerequisiteLink>> GetGraphAsync(CancellationToken ct);
    Task<bool> HasActiveReferencesAsync(Guid id, CancellationToken ct);
    Task<bool> SaveAsync(Course row, bool create, DateTime? expected, CourseWriteKind kind, CancellationToken ct);
}
