using Microsoft.EntityFrameworkCore;
using SIMS.Application.Dashboards;

namespace SIMS.Persistence.Dashboards;

public sealed class AdminStudentDashboardQueries(ApplicationDbContext db) : IAdminStudentDashboardQueries
{
    public async Task<AdminAnalyticsData> GetAdminAnalyticsAsync(CancellationToken ct = default)
    {
        var enrollments = db.Enrollments.AsNoTracking().Where(e => !e.IsDeleted &&
            e.Student != null && !e.Student.IsDeleted && e.Course != null && !e.Course.IsDeleted &&
            e.Semester != null && !e.Semester.IsDeleted);
        // One aggregate query keeps the donut numerator and denominator in the same read.
        var active = await enrollments.Where(e => e.Semester!.IsActive).GroupBy(_ => 1)
            .Select(group => new { Total = group.LongCount(), Graded = group.LongCount(e => e.Grade.HasValue) })
            .SingleOrDefaultAsync(ct);
        var pending = await enrollments.LongCountAsync(e => !e.Grade.HasValue, ct);
        var unassigned = await db.Courses.AsNoTracking().LongCountAsync(c => !c.IsDeleted &&
            (c.AssignedFacultyId == null || c.AssignedFaculty == null || c.AssignedFaculty.IsDeleted), ct);
        // Match the existing account screen's Linked=no and Status=active filters exactly.
        var unlinked = db.Users.AsNoTracking().Where(u => u.IsActive &&
            !db.Students.Any(p => p.UserId == u.Id) && !db.Faculties.Any(p => p.UserId == u.Id));
        var studentAccounts = await unlinked.LongCountAsync(u => db.UserRoles.Any(ur => ur.UserId == u.Id &&
            db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Student")), ct);
        var facultyAccounts = await unlinked.LongCountAsync(u => db.UserRoles.Any(ur => ur.UserId == u.Id &&
            db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Faculty")), ct);
        var terms = await db.Semesters.AsNoTracking().Where(s => !s.IsDeleted && s.IsActive)
            .OrderByDescending(s => s.StartDate).ThenBy(s => s.Id).Select(s => s.Name).ToListAsync(ct);
        return new(active?.Total ?? 0, active?.Graded ?? 0, pending, unassigned, studentAccounts, facultyAccounts, terms);
    }

    public async Task<StudentGpaData?> GetLatestStudentGpaAsync(string userId, Guid studentId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("Authenticated user required.", nameof(userId));
        var today = DateTime.UtcNow.Date;
        var activeStart = await db.Semesters.AsNoTracking().Where(s => !s.IsDeleted && s.IsActive)
            .MinAsync(s => (DateTime?)s.StartDate, ct);
        var result = await db.AcademicRecords.AsNoTracking().Where(r => !r.IsDeleted && r.StudentId == studentId &&
                r.Student != null && !r.Student.IsDeleted && r.Student.UserId == userId &&
                r.Semester != null && !r.Semester.IsDeleted && (r.Semester.IsActive || r.Semester.StartDate <= today))
            .OrderByDescending(r => r.Semester!.StartDate).ThenBy(r => r.Id)
            .Select(r => new StudentGpaData(r.Semester!.Name, r.Semester.StartDate, r.Semester.IsActive,
                r.GPA, r.CPA, r.AcademicStatus, false)).FirstOrDefaultAsync(ct);
        return result is null ? null : result with
        {
            IsPreviousSemester = !result.IsActive && activeStart.HasValue && result.StartDate < activeStart.Value
        };
    }
}
