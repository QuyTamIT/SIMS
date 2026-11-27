using SIMS.Application.Common;
using SIMS.Application.Academics;

namespace SIMS.Application.Departments;

public sealed partial class DepartmentManagementService(IDepartmentStore store, IAcademicTransactions transactions) : IDepartmentManagementService
{
    public Task<PageResult<DepartmentRow>> GetListAsync(DepartmentQuery query, CancellationToken ct = default)
    {
        if (query.Search?.Length > 128 || query.Status is not ("active" or "deleted" or "all") ||
            query.Sort is not ("code" or "name") || query.PageSize is not (10 or 20 or 50))
            throw new ManagementInputException("Bộ lọc khoa không hợp lệ.");
        return store.GetListAsync(query with { Search = query.Search?.Trim(), Page = Math.Max(1, query.Page) }, ct);
    }
    public Task<DepartmentRow?> GetDetailsAsync(Guid id, CancellationToken ct = default) => store.GetDetailsAsync(id, ct);
}
