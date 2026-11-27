using Microsoft.EntityFrameworkCore;
using SIMS.Application.Dashboards;
using SIMS.Application.Portals;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Portals;

public sealed partial class AcademicPortalQueries(ApplicationDbContext db) : IAcademicPortalQueries
{
    private sealed record Owner(Guid Id, bool Available);
    private sealed record Scope(ProfileState State, IQueryable<Course> Courses, IQueryable<Enrollment> Enrollments);
    private async Task<Scope> Prepare(string userId, bool faculty, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("Authenticated user required.", nameof(userId));
        var owners = faculty
            ? await db.Faculties.AsNoTracking().Where(f => f.UserId == userId && !f.IsDeleted).OrderBy(f => f.Id).Take(2).Select(f => new Owner(f.Id, f.Department != null && !f.Department.IsDeleted)).ToListAsync(ct)
            : await db.Students.AsNoTracking().Where(s => s.UserId == userId && !s.IsDeleted).OrderBy(s => s.Id).Take(2).Select(s => new Owner(s.Id, s.Department != null && !s.Department.IsDeleted)).ToListAsync(ct);
        var state = owners.Count switch { 0 => ProfileState.Missing, > 1 => ProfileState.Ambiguous, _ => owners[0].Available ? ProfileState.Ready : ProfileState.Unavailable };
        var courses = db.Courses.AsNoTracking().Where(c => !c.IsDeleted);
        var enrollments = db.Enrollments.AsNoTracking().Where(e => !e.IsDeleted && e.Student != null && !e.Student.IsDeleted && e.Semester != null && !e.Semester.IsDeleted);
        if (state != ProfileState.Ready) return new(state, courses.Where(c => false), enrollments.Where(e => false));
        var id = owners[0].Id;
        if (faculty)
        {
            courses = courses.Where(c => c.AssignedFacultyId == id && c.AssignedFaculty != null && !c.AssignedFaculty.IsDeleted && c.AssignedFaculty.UserId == userId);
            // Current-assignment schema cannot prove historical teaching rights. Keep the existing active-term boundary.
            enrollments = enrollments.Where(e => e.Semester!.IsActive && courses.Any(c => c.Id == e.CourseId));
        }
        else
        {
            enrollments = enrollments.Where(e => e.StudentId == id && e.Student!.UserId == userId);
            courses = courses.Where(c => enrollments.Any(e => e.CourseId == c.Id));
        }
        return new(state, courses, enrollments);
    }
    private IQueryable<PortalCourse> CourseRows(IQueryable<Course> courses) =>
        from c in courses
        join f in db.Faculties.AsNoTracking() on c.AssignedFacultyId equals f.Id into faculties
        from f in faculties.DefaultIfEmpty()
        join u in db.Users.AsNoTracking() on (f == null ? null : f.UserId) equals u.Id into users
        from u in users.DefaultIfEmpty()
        select new PortalCourse
        {
            Id = c.Id,
            Code = c.Code,
            Title = c.Title,
            Description = c.Description,
            Credits = c.Credits,
            DepartmentId = c.DepartmentId,
            Department = c.Department == null || c.Department.IsDeleted ? "Khoa không khả dụng" : c.Department.Name,
            Prerequisite = c.PrerequisiteCourse == null ? null : c.PrerequisiteCourse.Code,
            Assigned = c.AssignedFacultyId != null,
            FacultyName = u == null ? null : u.FirstName + " " + u.LastName,
            FacultyUnavailable = c.AssignedFacultyId != null && (f == null || f.IsDeleted || u == null || !u.IsActive)
        };
    private async Task<IReadOnlyList<SemesterOption>> Semesters(IQueryable<Enrollment> enrollments, CancellationToken ct)
        => await db.Semesters.AsNoTracking().Where(s => enrollments.Any(e => e.SemesterId == s.Id)).OrderByDescending(s => s.StartDate).ThenBy(s => s.Id)
            .Select(s => new SemesterOption(s.Id, s.Name, s.IsActive)).ToListAsync(ct);
}
