using SIMS.Application.Common;
using SIMS.Application.Students;
using SIMS.Domain.Entities;

namespace SIMS.AuthenticationTests;

internal sealed class FailingStudentStore(string secret) : IStudentStore
{
    private Exception Failure() => new InvalidOperationException(secret);
    public Task<PageResult<StudentSummary>> GetListAsync(StudentListQuery query, CancellationToken cancellationToken = default) => throw Failure();
    public Task<StudentDetails?> GetDetailsAsync(Guid id, int enrollmentPage = 1, int resultPage = 1, CancellationToken cancellationToken = default) => throw Failure();
    public Task<IReadOnlyList<DepartmentOption>> GetDepartmentsAsync(CancellationToken cancellationToken = default) => throw Failure();
    public Task<IReadOnlyList<IdentityAccountOption>> FindAccountsAsync(string? query, CancellationToken cancellationToken = default) => throw Failure();
    public Task<Student?> FindAsync(Guid id, CancellationToken cancellationToken) => throw Failure();
    public Task<bool> CodeExistsAsync(string code, Guid? except, CancellationToken cancellationToken) => throw Failure();
    public Task<bool> DepartmentExistsAsync(Guid id, bool activeOnly, CancellationToken cancellationToken) => throw Failure();
    public Task<bool> CanLinkAsync(string userId, Guid? except, CancellationToken cancellationToken) => throw Failure();
    public Task AddAsync(Student student, CancellationToken cancellationToken) => throw Failure();
    public Task<bool> SaveAsync(Student student, DateTime? expectedUpdatedAt, CancellationToken cancellationToken) => throw Failure();
}
