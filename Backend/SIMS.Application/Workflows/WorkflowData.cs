using SIMS.Application.Academics;
using SIMS.Application.Common;
using SIMS.Domain.Entities;

namespace SIMS.Application.Workflows;

public sealed class GradePolicy
{
    public bool AllowWrites { get; set; }
    public decimal Minimum { get; set; } = 0;
    public decimal Maximum { get; set; } = 10;
    public int DecimalPlaces { get; set; } = 2;
    public decimal PassMark { get; set; } = 5;
    public void ValidateConfiguration() { if (Minimum >= Maximum || PassMark < Minimum || PassMark > Maximum || DecimalPlaces is < 0 or > 6) throw new InvalidOperationException("Invalid GradePolicy configuration."); }
    public bool Accepts(decimal grade) => grade >= Minimum && grade <= Maximum && ((decimal.GetBits(grade)[3] >> 16) & 0x7f) <= DecimalPlaces;
}
public sealed record WorkflowActor(string UserId, string Role);
public sealed record EnrollmentQuery(string? Search = null, Guid? CourseId = null, Guid? SemesterId = null, Guid? DepartmentId = null, string Status = "active", string Graded = "all", int Page = 1, int PageSize = 20);
public sealed record EnrollmentRow
{
    public Guid Id { get; init; }
    public Guid StudentId { get; init; }
    public required string StudentCode { get; init; }
    public string? StudentName { get; init; }
    public Guid CourseId { get; init; }
    public required string CourseCode { get; init; }
    public required string Course { get; init; }
    public Guid SemesterId { get; init; }
    public required string Semester { get; init; }
    public bool SemesterActive { get; init; }
    public bool IsDeleted { get; init; }
    public double? Grade { get; init; }
    public DateTime EnrollmentDate { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public bool RelatedAvailable { get; init; }
}
public sealed record WorkflowOption(Guid Id, string Label);
public sealed record EnrollmentPage(PageResult<EnrollmentRow> Page, IReadOnlyList<WorkflowOption> Semesters, EnrollmentQuery Query, IReadOnlyList<WorkflowOption> Courses, IReadOnlyList<WorkflowOption> Departments);
public sealed record EligibleCourse(Guid Id, string Code, string Title, int Credits, string Department, string? Faculty, string? Reason);
public sealed record RegistrationPage(PageResult<EligibleCourse> Courses, IReadOnlyList<WorkflowOption> Semesters, Guid? SemesterId, string? Search, string? State)
{
    public IReadOnlyList<WorkflowOption> Departments { get; init; } = [];
    public Guid? DepartmentId { get; init; }
    public bool OnlyEligible { get; init; }
}
public sealed record AuditEntry(DateTime At, string Action, string Changes);
public interface IWorkflowQueries
{
    Task<EnrollmentPage> ListAsync(WorkflowActor actor, EnrollmentQuery query, CancellationToken ct = default);
    Task<EnrollmentRow?> DetailsAsync(WorkflowActor actor, Guid id, CancellationToken ct = default);
    Task<RegistrationPage> EligibleAsync(string userId, Guid? semesterId, string? search, int page = 1, CancellationToken ct = default, Guid? departmentId = null, bool onlyEligible = false);
    Task<IReadOnlyList<AuditEntry>> HistoryAsync(WorkflowActor actor, Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<SIMS.Application.Courses.AcademicReference>> ReferencesAsync(WorkflowActor actor, string kind, string? search, Guid? currentId = null, CancellationToken ct = default);
}
public interface IAcademicWorkflowService : IWorkflowQueries
{
    Task<AcademicResult> RegisterAsync(WorkflowActor actor, Guid? studentId, Guid courseId, Guid semesterId, CancellationToken ct = default);
    Task<AcademicResult> CancelAsync(WorkflowActor actor, Guid id, DateTime? expected, CancellationToken ct = default);
    Task<AcademicResult> GradeAsync(WorkflowActor actor, Guid id, decimal? grade, DateTime? expected, CancellationToken ct = default);
}
public interface IWorkflowStore : IWorkflowQueries
{
    Task<bool> AuthorizedAsync(WorkflowActor actor, CancellationToken ct);
    Task<Guid?> StudentForUserAsync(string userId, CancellationToken ct);
    Task<Student?> StudentAsync(Guid id, CancellationToken ct);
    Task<Course?> CourseAsync(Guid id, CancellationToken ct);
    Task<Semester?> SemesterAsync(Guid id, CancellationToken ct);
    Task<Enrollment?> EnrollmentAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Enrollment>> MatchesAsync(Guid student, Guid course, Guid semester, CancellationToken ct);
    Task<bool> PrerequisitePassedAsync(Guid student, Guid prerequisite, DateTime before, decimal passMark, CancellationToken ct);
    Task<bool> FacultyOwnsAsync(string userId, Guid course, CancellationToken ct);
    Task<bool> SaveAsync(Enrollment row, bool create, DateTime? expected, double? originalGrade, string action, string actor, CancellationToken ct);
}
