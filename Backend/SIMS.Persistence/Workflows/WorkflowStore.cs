using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.Common;
using SIMS.Application.Workflows;
using SIMS.Domain.Entities;
using SIMS.Persistence.Common;

namespace SIMS.Persistence.Workflows;

public sealed partial class WorkflowStore(ApplicationDbContext db, GradePolicy policy) : IWorkflowStore
{
    public Task<bool> AuthorizedAsync(WorkflowActor actor, CancellationToken ct) => db.Users.AsNoTracking().AnyAsync(u => u.Id == actor.UserId && u.IsActive && db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == actor.Role)), ct);
    public async Task<Guid?> StudentForUserAsync(string userId, CancellationToken ct) { var ids = await db.Students.AsNoTracking().Where(s => !s.IsDeleted && s.UserId == userId && s.Department != null && !s.Department.IsDeleted).OrderBy(s => s.Id).Select(s => s.Id).Take(2).ToListAsync(ct); return ids.Count == 1 ? ids[0] : null; }
    public Task<Student?> StudentAsync(Guid id, CancellationToken ct) => db.Students.AsNoTracking().Include(s => s.Department).SingleOrDefaultAsync(s => s.Id == id, ct);
    public Task<Course?> CourseAsync(Guid id, CancellationToken ct) => db.Courses.AsNoTracking().Include(c => c.Department).SingleOrDefaultAsync(c => c.Id == id, ct);
    public Task<Semester?> SemesterAsync(Guid id, CancellationToken ct) => db.Semesters.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id, ct);
    public Task<Enrollment?> EnrollmentAsync(Guid id, CancellationToken ct) => db.Enrollments.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, ct);
    public async Task<IReadOnlyList<Enrollment>> MatchesAsync(Guid student, Guid course, Guid semester, CancellationToken ct) => await db.Enrollments.AsNoTracking().Where(e => e.StudentId == student && e.CourseId == course && e.SemesterId == semester).OrderBy(e => e.Id).Take(2).ToListAsync(ct);
    public Task<bool> PrerequisitePassedAsync(Guid student, Guid prerequisite, DateTime before, decimal passMark, CancellationToken ct)
    {
        var threshold = (double)passMark; var date = before.Date;
        return db.Enrollments.AsNoTracking().AnyAsync(e => e.StudentId == student && e.CourseId == prerequisite && !e.IsDeleted && e.Grade.HasValue && e.Grade >= threshold && e.Semester != null && !e.Semester.IsDeleted && e.Semester.EndDate.Date < date && e.Semester.StartDate <= e.Semester.EndDate, ct);
    }
    public async Task<bool> FacultyOwnsAsync(string userId, Guid course, CancellationToken ct)
    {
        var ids = await db.Faculties.AsNoTracking().Where(f => f.UserId == userId && !f.IsDeleted && f.Department != null && !f.Department.IsDeleted).OrderBy(f => f.Id).Select(f => f.Id).Take(2).ToListAsync(ct);
        return ids.Count == 1 && await db.Courses.AsNoTracking().AnyAsync(c => c.Id == course && !c.IsDeleted && c.AssignedFacultyId == ids[0], ct);
    }
    public async Task<bool> SaveAsync(Enrollment row, bool create, DateTime? expected, double? originalGrade, string action, string actor, CancellationToken ct)
    {
        var before = create ? null : await db.Enrollments.AsNoTracking().Where(e => e.Id == row.Id).Select(e => new { e.IsDeleted, e.Grade, e.EnrollmentDate }).SingleOrDefaultAsync(ct);
        if (create) db.Enrollments.Add(row);
        else
        {
            var entry = db.Enrollments.Attach(row); entry.Property(e => e.UpdatedAt).OriginalValue = expected; entry.Property(e => e.Grade).OriginalValue = originalGrade;
            entry.Property(e => e.UpdatedAt).IsModified = true;
            if (action == "SetGrade") entry.Property(e => e.Grade).IsModified = true;
            else { entry.Property(e => e.IsDeleted).IsModified = true; if (action == "ReEnroll") entry.Property(e => e.EnrollmentDate).IsModified = true; }
        }
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = actor,
            Action = action,
            EntityName = "Enrollment",
            EntityId = row.Id.ToString(),
            CreatedAt = DateTime.UtcNow,
            Changes = JsonSerializer.Serialize(new { Before = before, After = new { row.IsDeleted, row.Grade, row.EnrollmentDate } })
        });
        try { await db.SaveChangesAsync(ct); return true; } catch (DbUpdateConcurrencyException) { return false; }
    }
    private async Task<IQueryable<Enrollment>> Scope(WorkflowActor actor, CancellationToken ct)
    {
        if (!await AuthorizedAsync(actor, ct)) throw new ManagementInputException("Tài khoản hoặc quyền không khả dụng.");
        var rows = db.Enrollments.AsNoTracking();
        if (actor.Role == "Administrator") return rows;
        if (actor.Role == "Student") { var id = await StudentForUserAsync(actor.UserId, ct); return rows.Where(e => id.HasValue && e.StudentId == id); }
        if (actor.Role == "Faculty")
        {
            var ids = await db.Faculties.AsNoTracking().Where(f => f.UserId == actor.UserId && !f.IsDeleted && f.Department != null && !f.Department.IsDeleted).OrderBy(f => f.Id).Select(f => f.Id).Take(2).ToListAsync(ct);
            if (ids.Count != 1) return rows.Where(e => false); var id = ids[0]; return rows.Where(e => !e.IsDeleted && e.Course != null && !e.Course.IsDeleted && e.Course.AssignedFacultyId == id && e.Student != null && !e.Student.IsDeleted && e.Semester != null && !e.Semester.IsDeleted && e.Semester.IsActive);
        }
        return rows.Where(e => false);
    }
    private IQueryable<EnrollmentRow> Project(IQueryable<Enrollment> rows) => from e in rows
                                                                              join u in db.Users.AsNoTracking() on e.Student!.UserId equals u.Id into users
                                                                              from u in users.DefaultIfEmpty()
                                                                              select new EnrollmentRow
                                                                              {
                                                                                  Id = e.Id,
                                                                                  StudentId = e.StudentId,
                                                                                  StudentCode = e.Student == null ? "Hồ sơ không khả dụng" : e.Student.StudentId,
                                                                                  StudentName = u == null ? null : u.FirstName + " " + u.LastName,
                                                                                  CourseId = e.CourseId,
                                                                                  CourseCode = e.Course == null ? "Môn không khả dụng" : e.Course.Code,
                                                                                  Course = e.Course == null ? "Môn không khả dụng" : e.Course.Title,
                                                                                  SemesterId = e.SemesterId,
                                                                                  Semester = e.Semester == null ? "Kỳ không khả dụng" : e.Semester.Name,
                                                                                  SemesterActive = e.Semester != null && e.Semester.IsActive && !e.Semester.IsDeleted,
                                                                                  IsDeleted = e.IsDeleted,
                                                                                  Grade = e.Grade,
                                                                                  EnrollmentDate = e.EnrollmentDate,
                                                                                  UpdatedAt = e.UpdatedAt,
                                                                                  RelatedAvailable = e.Student != null && !e.Student.IsDeleted && e.Student.Department != null && !e.Student.Department.IsDeleted &&
                                                                                  e.Course != null && !e.Course.IsDeleted && e.Course.Department != null && !e.Course.Department.IsDeleted && e.Semester != null && !e.Semester.IsDeleted
                                                                              };
    public async Task<EnrollmentPage> ListAsync(WorkflowActor actor, EnrollmentQuery q, CancellationToken ct = default)
    {
        if (q.Search?.Length > 128 || q.Status is not ("active" or "cancelled" or "all") || q.Graded is not ("all" or "yes" or "no") || q.PageSize is not (10 or 20 or 50)) throw new ManagementInputException("Bộ lọc đăng ký/điểm không hợp lệ.");
        var scoped = await Scope(actor, ct); var terms = await db.Semesters.AsNoTracking().Where(s => scoped.Any(e => e.SemesterId == s.Id)).OrderByDescending(s => s.StartDate).ThenBy(s => s.Id).Select(s => new WorkflowOption(s.Id, s.Name)).ToListAsync(ct);
        var courses = await db.Courses.AsNoTracking().Where(c => scoped.Any(e => e.CourseId == c.Id)).OrderBy(c => c.Code).ThenBy(c => c.Id).Select(c => new WorkflowOption(c.Id, c.Code + " · " + c.Title)).ToListAsync(ct);
        var departments = await db.Departments.AsNoTracking().Where(d => scoped.Any(e => e.Course != null && e.Course.DepartmentId == d.Id)).OrderBy(d => d.Code).ThenBy(d => d.Id).Select(d => new WorkflowOption(d.Id, d.Code + " · " + d.Name)).ToListAsync(ct);
        var rows = scoped; if (q.Status != "all") rows = rows.Where(e => e.IsDeleted == (q.Status == "cancelled")); if (q.Graded != "all") rows = rows.Where(e => e.Grade.HasValue == (q.Graded == "yes"));
        if (q.CourseId.HasValue) rows = rows.Where(e => e.CourseId == q.CourseId); if (q.SemesterId.HasValue) rows = rows.Where(e => e.SemesterId == q.SemesterId); if (q.DepartmentId.HasValue) rows = rows.Where(e => e.Course != null && e.Course.DepartmentId == q.DepartmentId);
        var data = Project(rows); var search = q.Search?.Trim(); if (!string.IsNullOrEmpty(search)) data = data.Where(e => e.StudentCode.Contains(search) || (e.StudentName != null && e.StudentName.Contains(search)) || e.CourseCode.Contains(search) || e.Course.Contains(search));
        var page = await QueryPaging.ReadAsync(data.OrderBy(e => e.CourseCode).ThenBy(e => e.StudentCode).ThenBy(e => e.Id), Math.Max(1, q.Page), q.PageSize, ct); return new(page, terms, q with { Page = page.Number }, courses, departments);
    }
    public async Task<EnrollmentRow?> DetailsAsync(WorkflowActor actor, Guid id, CancellationToken ct = default) => await Project(await Scope(actor, ct)).SingleOrDefaultAsync(e => e.Id == id, ct);
    public async Task<IReadOnlyList<AuditEntry>> HistoryAsync(WorkflowActor actor, Guid id, CancellationToken ct = default)
    {
        if (actor.Role is not ("Administrator" or "Faculty") || await DetailsAsync(actor, id, ct) == null) return Array.Empty<AuditEntry>();
        var key = id.ToString(); return await db.AuditLogs.AsNoTracking().Where(a => a.EntityName == "Enrollment" && a.EntityId == key && !a.IsDeleted).OrderByDescending(a => a.CreatedAt).ThenBy(a => a.Id).Take(50).Select(a => new AuditEntry(a.CreatedAt, a.Action, a.Changes)).ToListAsync(ct);
    }
}
