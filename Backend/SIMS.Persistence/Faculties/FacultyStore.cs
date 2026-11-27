using Microsoft.EntityFrameworkCore;
using SIMS.Application.Common;
using SIMS.Application.Faculties;
using SIMS.Persistence.Common;

namespace SIMS.Persistence.Faculties;

public sealed partial class FacultyStore(ApplicationDbContext db, IFacultyTransactionFactory transactions) : IFacultyStore
{
    private IQueryable<FacultySummary> Summaries =>
        from faculty in db.Faculties.AsNoTracking()
        join account in db.Users.AsNoTracking() on faculty.UserId equals account.Id into accounts
        from account in accounts.DefaultIfEmpty()
        join department in db.Departments.AsNoTracking() on faculty.DepartmentId equals department.Id into departments
        from department in departments.DefaultIfEmpty()
        select new FacultySummary {
            Id = faculty.Id, Code = faculty.FacultyId, Title = faculty.Title, HireDate = faculty.HireDate, UserId = faculty.UserId,
            Name = account == null ? null : account.FirstName + " " + account.LastName, Email = account == null ? null : account.Email,
            AccountActive = account != null && account.IsActive,
            FacultyRole = db.UserRoles.Any(ur => ur.UserId == faculty.UserId && db.Roles.Any(role => role.Id == ur.RoleId && role.Name == "Faculty")),
            LinkedProfiles = faculty.UserId == null ? 0 : db.Faculties.Count(other => other.UserId == faculty.UserId),
            DepartmentId = faculty.DepartmentId, Department = department == null ? "Khoa không khả dụng" : department.Name,
            DepartmentDeleted = department == null || department.IsDeleted, IsDeleted = faculty.IsDeleted,
            ActiveCourses = db.Courses.Count(course => course.AssignedFacultyId == faculty.Id && !course.IsDeleted)
        };
    public async Task<PageResult<FacultySummary>> GetListAsync(FacultyListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = Summaries;
        if (query.Status != "all") rows = rows.Where(f => f.IsDeleted == (query.Status == "deleted"));
        if (query.DepartmentId is { } department) rows = rows.Where(f => f.DepartmentId == department);
        if (!string.IsNullOrEmpty(query.Search)) rows = rows.Where(f => f.Code.Contains(query.Search) || f.Title.Contains(query.Search) ||
            (f.Name != null && f.Name.Contains(query.Search)) || (f.Email != null && f.Email.Contains(query.Search)));
        var ordered = (query.Sort, query.Descending) switch {
            ("name", false) => rows.OrderBy(f => f.Name), ("name", true) => rows.OrderByDescending(f => f.Name),
            ("email", false) => rows.OrderBy(f => f.Email), ("email", true) => rows.OrderByDescending(f => f.Email),
            ("title", false) => rows.OrderBy(f => f.Title), ("title", true) => rows.OrderByDescending(f => f.Title),
            ("hireDate", false) => rows.OrderBy(f => f.HireDate), ("hireDate", true) => rows.OrderByDescending(f => f.HireDate),
            ("department", false) => rows.OrderBy(f => f.Department), ("department", true) => rows.OrderByDescending(f => f.Department),
            (_, true) => rows.OrderByDescending(f => f.Code), _ => rows.OrderBy(f => f.Code)
        };
        return await QueryPaging.ReadAsync(ordered.ThenBy(f => f.Id), query.Page, query.PageSize, cancellationToken);
    }
    public async Task<FacultyDetails?> GetDetailsAsync(Guid id, string courseStatus = "active", int coursePage = 1, CancellationToken cancellationToken = default)
    {
        var profile = await db.Faculties.AsNoTracking().Where(f => f.Id == id).Select(f => new FacultyProfile(f.Id, f.FacultyId, f.Title, f.HireDate, f.DepartmentId, f.UserId, f.IsDeleted, f.CreatedAt, f.UpdatedAt)).SingleOrDefaultAsync(cancellationToken);
        if (profile is null) return null;
        var summary = await Summaries.SingleAsync(f => f.Id == id, cancellationToken);
        var courses = db.Courses.AsNoTracking().Where(c => c.AssignedFacultyId == id);
        var total = await courses.CountAsync(cancellationToken);
        if (courseStatus != "all") courses = courses.Where(c => c.IsDeleted == (courseStatus == "deleted"));
        var rows = courses.OrderBy(c => c.Code).ThenBy(c => c.Id).Select(c => new AssignedFacultyCourse(c.Id, c.Code, c.Title, c.Credits,
            c.Department == null ? "Khoa không khả dụng" : c.Department.Name, c.Department == null || c.Department.IsDeleted, c.IsDeleted));
        return new(profile, summary, await QueryPaging.ReadAsync(rows, coursePage, 20, cancellationToken), total);
    }
    public async Task<IReadOnlyList<DepartmentOption>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
        => await db.Departments.AsNoTracking().OrderBy(d => d.Name).ThenBy(d => d.Id).Select(d => new DepartmentOption(d.Id, d.Name, d.IsDeleted)).ToListAsync(cancellationToken);
    public async Task<IReadOnlyList<IdentityAccountOption>> FindAccountsAsync(string? query, CancellationToken cancellationToken = default)
        => await db.Users.AsNoTracking().Where(user => user.IsActive &&
                db.UserRoles.Any(ur => ur.UserId == user.Id && db.Roles.Any(role => role.Id == ur.RoleId && role.Name == "Faculty")) &&
                !db.Faculties.Any(f => f.UserId == user.Id) && ((user.FirstName + " " + user.LastName).Contains(query!) || (user.Email != null && user.Email.Contains(query!))))
            .OrderBy(user => user.Email).ThenBy(user => user.Id).Take(20).Select(user => new IdentityAccountOption(user.Id, user.FirstName + " " + user.LastName, user.Email)).ToListAsync(cancellationToken);
}
