using Microsoft.EntityFrameworkCore;
using SIMS.Application.Common;
using SIMS.Application.Courses;
using SIMS.Persistence.Common;

namespace SIMS.Persistence.Courses;

public sealed partial class CourseStore(ApplicationDbContext db) : ICourseStore
{
    private IQueryable<CourseRow> Rows =>
        from c in db.Courses.AsNoTracking()
        join f in db.Faculties.AsNoTracking() on c.AssignedFacultyId equals f.Id into faculties
        from f in faculties.DefaultIfEmpty()
        join u in db.Users.AsNoTracking() on (f == null ? null : f.UserId) equals u.Id into users
        from u in users.DefaultIfEmpty()
        select new CourseRow
        {
            Id = c.Id,
            Code = c.Code,
            Title = c.Title,
            Description = c.Description,
            Credits = c.Credits,
            DepartmentId = c.DepartmentId,
            Department = c.Department == null ? "Khoa không khả dụng" : c.Department.Name,
            DepartmentDeleted = c.Department == null || c.Department.IsDeleted,
            PrerequisiteCourseId = c.PrerequisiteCourseId,
            Prerequisite = c.PrerequisiteCourse == null ? null : c.PrerequisiteCourse.Code,
            PrerequisiteDeleted = c.PrerequisiteCourseId != null && (c.PrerequisiteCourse == null || c.PrerequisiteCourse.IsDeleted),
            AssignedFacultyId = c.AssignedFacultyId,
            FacultyCode = f == null ? null : f.FacultyId,
            FacultyName = u == null ? null : u.FirstName + " " + u.LastName,
            FacultyUnavailable = c.AssignedFacultyId != null && (f == null || f.IsDeleted || f.Department == null || f.Department.IsDeleted ||
                (f.UserId != null && (u == null || !u.IsActive || !db.UserRoles.Any(ur => ur.UserId == f.UserId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Faculty")) || db.Faculties.Count(other => other.UserId == f.UserId) > 1))),
            IsDeleted = c.IsDeleted,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt,
            Enrollments = c.Enrollments.Count(e => !e.IsDeleted),
            AllEnrollments = c.Enrollments.Count,
            Dependents = c.DependentCourses.Count(d => !d.IsDeleted)
        };
    public async Task<PageResult<CourseRow>> GetListAsync(CourseQuery q, CancellationToken ct = default)
    {
        var rows = Rows;
        if (q.Status != "all") rows = rows.Where(c => c.IsDeleted == (q.Status == "deleted"));
        if (q.DepartmentId.HasValue) rows = rows.Where(c => c.DepartmentId == q.DepartmentId);
        if (q.Credits.HasValue) rows = rows.Where(c => c.Credits == q.Credits);
        if (q.FacultyId.HasValue) rows = rows.Where(c => c.AssignedFacultyId == q.FacultyId);
        if (q.Assignment != "all") rows = rows.Where(c => (c.AssignedFacultyId != null) == (q.Assignment == "assigned"));
        if (!string.IsNullOrEmpty(q.Search)) rows = rows.Where(c => c.Code.Contains(q.Search) || c.Title.Contains(q.Search) || (c.FacultyName != null && c.FacultyName.Contains(q.Search)));
        var sorted = (q.Sort, q.Descending) switch
        {
            ("title", false) => rows.OrderBy(c => c.Title),
            ("title", true) => rows.OrderByDescending(c => c.Title),
            ("credits", false) => rows.OrderBy(c => c.Credits),
            ("credits", true) => rows.OrderByDescending(c => c.Credits),
            ("department", false) => rows.OrderBy(c => c.Department),
            ("department", true) => rows.OrderByDescending(c => c.Department),
            ("faculty", false) => rows.OrderBy(c => c.FacultyName),
            ("faculty", true) => rows.OrderByDescending(c => c.FacultyName),
            (_, true) => rows.OrderByDescending(c => c.Code),
            _ => rows.OrderBy(c => c.Code)
        };
        return await QueryPaging.ReadAsync(sorted.ThenBy(c => c.Id), q.Page, q.PageSize, ct);
    }
    public Task<CourseRow?> GetDetailsAsync(Guid id, CancellationToken ct = default) => Rows.SingleOrDefaultAsync(c => c.Id == id, ct);
    public async Task<IReadOnlyList<DepartmentOption>> GetDepartmentsAsync(CancellationToken ct = default)
        => await db.Departments.AsNoTracking().OrderBy(d => d.Name).ThenBy(d => d.Id).Select(d => new DepartmentOption(d.Id, d.Name, d.IsDeleted)).ToListAsync(ct);
}
