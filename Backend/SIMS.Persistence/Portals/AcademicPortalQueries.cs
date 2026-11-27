using Microsoft.EntityFrameworkCore;
using SIMS.Application.Common;
using SIMS.Application.Dashboards;
using SIMS.Application.Portals;
using SIMS.Persistence.Common;

namespace SIMS.Persistence.Portals;

public sealed partial class AcademicPortalQueries
{
    public Task<PortalCourseList> GetFacultyCoursesAsync(string userId, PortalQuery query, CancellationToken ct = default) => GetCourses(userId, true, query, ct);
    public Task<PortalCourseList> GetStudentCoursesAsync(string userId, PortalQuery query, CancellationToken ct = default) => GetCourses(userId, false, query, ct);
    private async Task<PortalCourseList> GetCourses(string userId, bool faculty, PortalQuery query, CancellationToken ct)
    {
        PortalQueryRules.Validate(query); query = query with { Search = query.Search?.Trim(), Page = Math.Max(1, query.Page) };
        var scope = await Prepare(userId, faculty, ct);
        if (scope.State != ProfileState.Ready) return new(scope.State, new PageResult<PortalCourse>(Array.Empty<PortalCourse>(), 0, 1, query.PageSize), Array.Empty<DepartmentOption>(), Array.Empty<SemesterOption>(), query, faculty);
        var departments = await db.Departments.AsNoTracking().Where(d => scope.Courses.Any(c => c.DepartmentId == d.Id)).OrderBy(d => d.Name).ThenBy(d => d.Id).Select(d => new DepartmentOption(d.Id, d.Name, d.IsDeleted)).ToListAsync(ct);
        var semesters = await Semesters(scope.Enrollments.Where(e => scope.Courses.Any(c => c.Id == e.CourseId)), ct);
        var courses = scope.Courses;
        if (query.SemesterId.HasValue) courses = courses.Where(c => scope.Enrollments.Any(e => e.CourseId == c.Id && e.SemesterId == query.SemesterId));
        if (query.DepartmentId.HasValue) courses = courses.Where(c => c.DepartmentId == query.DepartmentId);
        var rows = CourseRows(courses);
        if (!string.IsNullOrEmpty(query.Search)) rows = rows.Where(c => c.Code.Contains(query.Search) || c.Title.Contains(query.Search) || (c.FacultyName != null && c.FacultyName.Contains(query.Search)));
        var sorted = (query.Sort, query.Descending) switch
        {
            ("title", false) => rows.OrderBy(c => c.Title),
            ("title", true) => rows.OrderByDescending(c => c.Title),
            ("credits", false) => rows.OrderBy(c => c.Credits),
            ("credits", true) => rows.OrderByDescending(c => c.Credits),
            (_, true) => rows.OrderByDescending(c => c.Code),
            _ => rows.OrderBy(c => c.Code)
        };
        var page = await QueryPaging.ReadAsync(sorted.ThenBy(c => c.Id), query.Page, query.PageSize, ct);
        return new(scope.State, page, departments, semesters, query with { Page = page.Number }, faculty);
    }
    public async Task<FacultyRoster?> GetRosterAsync(string userId, Guid courseId, RosterQuery query, CancellationToken ct = default)
    {
        PortalQueryRules.Validate(new(Search: query.Search, SemesterId: query.SemesterId, PageSize: query.PageSize));
        if (query.Graded is not ("all" or "yes" or "no") || query.Sort is not ("code" or "name" or "grade")) throw new ManagementInputException("Bộ lọc danh sách sinh viên không hợp lệ.");
        var scope = await Prepare(userId, true, ct); if (scope.State != ProfileState.Ready) return null;
        var course = await CourseRows(scope.Courses).SingleOrDefaultAsync(c => c.Id == courseId, ct); if (course is null) return null;
        if (query.SemesterId.HasValue && !await db.Semesters.AsNoTracking().AnyAsync(s => s.Id == query.SemesterId && !s.IsDeleted && s.IsActive, ct)) return null;
        var enrollments = scope.Enrollments.Where(e => e.CourseId == courseId);
        var semesters = await Semesters(enrollments, ct);
        if (query.SemesterId.HasValue) enrollments = enrollments.Where(e => e.SemesterId == query.SemesterId);
        if (query.Graded != "all") enrollments = enrollments.Where(e => e.Grade.HasValue == (query.Graded == "yes"));
        var rows = from e in enrollments
                   join u in db.Users.AsNoTracking() on e.Student!.UserId equals u.Id into users
                   from u in users.DefaultIfEmpty()
                   select new RosterStudent { EnrollmentId = e.Id, Code = e.Student!.StudentId, Name = u == null ? null : u.FirstName + " " + u.LastName, Semester = e.Semester!.Name, EnrollmentDate = e.EnrollmentDate, Grade = e.Grade };
        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search)) rows = rows.Where(e => e.Code.Contains(search) || (e.Name != null && e.Name.Contains(search)));
        var sorted = (query.Sort, query.Descending) switch { ("name",false)=>rows.OrderBy(e=>e.Name), ("name",true)=>rows.OrderByDescending(e=>e.Name), ("grade",false)=>rows.OrderBy(e=>e.Grade), ("grade",true)=>rows.OrderByDescending(e=>e.Grade), (_,true)=>rows.OrderByDescending(e=>e.Code), _=>rows.OrderBy(e=>e.Code) };
        var page = await QueryPaging.ReadAsync(sorted.ThenBy(e => e.EnrollmentId), Math.Max(1, query.Page), query.PageSize, ct);
        return new(course, page, semesters, query with { Page = page.Number });
    }
    public async Task<StudentCourseInfo?> GetStudentCourseAsync(string userId, Guid courseId, int page = 1, CancellationToken ct = default)
    {
        var scope = await Prepare(userId, false, ct); if (scope.State != ProfileState.Ready) return null;
        var course = await CourseRows(scope.Courses).SingleOrDefaultAsync(c => c.Id == courseId, ct); if (course is null) return null;
        var rows = scope.Enrollments.Where(e => e.CourseId == courseId).OrderByDescending(e => e.Semester!.StartDate).ThenBy(e => e.Id)
            .Select(e => new OwnCourseEnrollment(e.Semester!.Name, e.EnrollmentDate));
        return new(course, await QueryPaging.ReadAsync(rows, Math.Max(1, page), 20, ct));
    }
}
