using SIMS.Application.Common;
namespace SIMS.Application.Students;

public interface IStudentQueries
{
    Task<PageResult<StudentSummary>> GetListAsync(StudentListQuery query, CancellationToken cancellationToken = default);
    Task<StudentDetails?> GetDetailsAsync(Guid id, int enrollmentPage = 1, int resultPage = 1, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DepartmentOption>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IdentityAccountOption>> FindAccountsAsync(string? query, CancellationToken cancellationToken = default);
}

public interface IStudentManagementService : IStudentQueries
{
    Task<IReadOnlyDictionary<string,string>> ValidateCreateAsync(CreateStudentCommand command,CancellationToken cancellationToken=default);
    Task<StudentMutationResult> CreateAsync(CreateStudentCommand command, CancellationToken cancellationToken = default);
    Task<StudentMutationResult> EditAsync(Guid id, EditStudentCommand command, CancellationToken cancellationToken = default);
    Task<StudentMutationResult> SetDeletedAsync(Guid id, bool deleted, DateTime? expectedUpdatedAt, CancellationToken cancellationToken = default);
}

public interface IStudentStore : IStudentQueries
{
    Task<SIMS.Domain.Entities.Student?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(string code, Guid? except, CancellationToken cancellationToken);
    Task<bool> DepartmentExistsAsync(Guid id, bool activeOnly, CancellationToken cancellationToken);
    Task<bool> CanLinkAsync(string userId, Guid? except, CancellationToken cancellationToken);
    Task AddAsync(SIMS.Domain.Entities.Student student, CancellationToken cancellationToken);
    Task<bool> SaveAsync(SIMS.Domain.Entities.Student student, DateTime? expectedUpdatedAt, CancellationToken cancellationToken);
}
