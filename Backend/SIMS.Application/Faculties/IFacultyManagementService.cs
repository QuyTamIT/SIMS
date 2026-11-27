using SIMS.Application.Common;
using SIMS.Domain.Entities;

namespace SIMS.Application.Faculties;

public interface IFacultyQueries
{
    Task<PageResult<FacultySummary>> GetListAsync(FacultyListQuery query, CancellationToken cancellationToken = default);
    Task<FacultyDetails?> GetDetailsAsync(Guid id, string courseStatus = "active", int coursePage = 1, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DepartmentOption>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IdentityAccountOption>> FindAccountsAsync(string? query, CancellationToken cancellationToken = default);
}
public interface IFacultyManagementService : IFacultyQueries
{
    Task<IReadOnlyDictionary<string,string>> ValidateCreateAsync(CreateFacultyCommand command,CancellationToken cancellationToken=default);
    Task<FacultyMutationResult> CreateAsync(CreateFacultyCommand command, CancellationToken cancellationToken = default);
    Task<FacultyMutationResult> EditAsync(Guid id, EditFacultyCommand command, CancellationToken cancellationToken = default);
    Task<FacultyMutationResult> SetDeletedAsync(Guid id, bool deleted, DateTime? expectedUpdatedAt, CancellationToken cancellationToken = default);
}
public interface IFacultyStore : IFacultyQueries
{
    Task<Faculty?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(string code, Guid? except, CancellationToken cancellationToken);
    Task<bool> DepartmentExistsAsync(Guid id, bool activeOnly, CancellationToken cancellationToken);
    Task<bool> CanLinkAsync(string userId, Guid? except, CancellationToken cancellationToken);
    Task AddAsync(Faculty faculty, CancellationToken cancellationToken);
    Task<bool> SaveEditAsync(Faculty faculty, DateTime? expectedUpdatedAt, CancellationToken cancellationToken);
    Task<FacultyOutcome> ChangeStateAsync(Guid id, bool deleted, DateTime? expectedUpdatedAt, DateTime nextVersion, CancellationToken cancellationToken);
}
