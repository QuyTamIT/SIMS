using SIMS.Application.Common;
using SIMS.Application.Academics;
using SIMS.Domain.Entities;

namespace SIMS.Application.Departments;

public sealed record DepartmentQuery(string? Search = null, string Status = "active", string Sort = "code",
    bool Descending = false, int Page = 1, int PageSize = 20);
public sealed record DepartmentRow
{
    public Guid Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public bool IsDeleted { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public int Students { get; init; }
    public int Faculties { get; init; }
    public int Courses { get; init; }
    public int AllReferences { get; init; }
}
public interface IDepartmentQueries
{
    Task<PageResult<DepartmentRow>> GetListAsync(DepartmentQuery query, CancellationToken ct = default);
    Task<DepartmentRow?> GetDetailsAsync(Guid id, CancellationToken ct = default);
}
public sealed record DepartmentInput(string? Code, string? Name, string? Description);
public interface IDepartmentManagementService : IDepartmentQueries
{
    Task<AcademicResult> SaveAsync(Guid? id, DepartmentInput input, DateTime? expected, CancellationToken ct = default);
    Task<AcademicResult> SetDeletedAsync(Guid id, bool deleted, DateTime? expected, CancellationToken ct = default);
}
public interface IDepartmentStore : IDepartmentQueries
{
    Task<Department?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> CodeExistsAsync(string code, Guid? except, CancellationToken ct);
    Task<bool> HasActiveReferencesAsync(Guid id, CancellationToken ct);
    Task<bool> SaveAsync(Department row, bool create, DateTime? expected, bool stateOnly, CancellationToken ct);
}
