using Microsoft.EntityFrameworkCore;
using SIMS.Application.Common;
using SIMS.Application.Departments;
using SIMS.Persistence.Common;

namespace SIMS.Persistence.Departments;

public sealed partial class DepartmentStore(ApplicationDbContext db) : IDepartmentStore
{
    private IQueryable<DepartmentRow> Rows => db.Departments.AsNoTracking().Select(d => new DepartmentRow
    {
        Id = d.Id,
        Code = d.Code,
        Name = d.Name,
        Description = d.Description,
        IsDeleted = d.IsDeleted,
        CreatedAt = d.CreatedAt,
        UpdatedAt = d.UpdatedAt,
        Students = d.Students.Count(s => !s.IsDeleted),
        Faculties = d.Faculties.Count(f => !f.IsDeleted),
        Courses = d.Courses.Count(c => !c.IsDeleted),
        AllReferences = d.Students.Count + d.Faculties.Count + d.Courses.Count
    });
    public async Task<PageResult<DepartmentRow>> GetListAsync(DepartmentQuery query, CancellationToken ct = default)
    {
        var rows = Rows;
        if (query.Status != "all") rows = rows.Where(d => d.IsDeleted == (query.Status == "deleted"));
        if (!string.IsNullOrEmpty(query.Search)) rows = rows.Where(d => d.Code.Contains(query.Search) || d.Name.Contains(query.Search));
        var sorted = (query.Sort, query.Descending) switch
        {
            ("name", false) => rows.OrderBy(d => d.Name),
            ("name", true) => rows.OrderByDescending(d => d.Name),
            (_, true) => rows.OrderByDescending(d => d.Code),
            _ => rows.OrderBy(d => d.Code)
        };
        return await QueryPaging.ReadAsync(sorted.ThenBy(d => d.Id), query.Page, query.PageSize, ct);
    }
    public Task<DepartmentRow?> GetDetailsAsync(Guid id, CancellationToken ct = default) => Rows.SingleOrDefaultAsync(d => d.Id == id, ct);
}
