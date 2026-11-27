using SIMS.Application.Common;
namespace SIMS.Application.Students;

public sealed partial class StudentManagementService(IStudentStore store) : IStudentManagementService
{
    public Task<PageResult<StudentSummary>> GetListAsync(StudentListQuery query, CancellationToken cancellationToken = default)
    {
        if (query.Search?.Length > 128 || query.DepartmentId == Guid.Empty ||
            query.Status is not ("active" or "deleted" or "all") ||
            query.Sort is not ("code" or "name" or "email" or "department" or "enrollment") || query.PageSize is not (10 or 20 or 50))
            throw new ManagementInputException("Bộ lọc, sắp xếp hoặc kích thước trang không hợp lệ.");
        return store.GetListAsync(query with { Search = query.Search?.Trim(), Page = Math.Max(1, query.Page) }, cancellationToken);
    }

    public Task<StudentDetails?> GetDetailsAsync(Guid id, int enrollmentPage = 1, int resultPage = 1, CancellationToken cancellationToken = default)
        => store.GetDetailsAsync(id, Math.Max(1, enrollmentPage), Math.Max(1, resultPage), cancellationToken);

    public Task<IReadOnlyList<DepartmentOption>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
        => store.GetDepartmentsAsync(cancellationToken);

    public Task<IReadOnlyList<IdentityAccountOption>> FindAccountsAsync(string? query, CancellationToken cancellationToken = default)
    {
        if (query?.Length > 128) throw new ManagementInputException("Từ khóa tìm tài khoản tối đa 128 ký tự.");
        return string.IsNullOrWhiteSpace(query) || query.Trim().Length < 3
            ? Task.FromResult<IReadOnlyList<IdentityAccountOption>>(Array.Empty<IdentityAccountOption>())
            : store.FindAccountsAsync(query.Trim(), cancellationToken);
    }
}
