using Microsoft.EntityFrameworkCore;
using SIMS.Application.Courses;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Courses;

public sealed partial class CourseStore
{
    public Task<Course?> FindAsync(Guid id, CancellationToken ct) => db.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);
    public Task<bool> CodeExistsAsync(string code, Guid? except, CancellationToken ct) => db.Courses.AsNoTracking().AnyAsync(c => c.Id != except && c.Code.Trim() == code.Trim(), ct);
    public Task<bool> DepartmentExistsAsync(Guid id, bool activeOnly, CancellationToken ct) => db.Departments.AsNoTracking().AnyAsync(d => d.Id == id && (!activeOnly || !d.IsDeleted), ct);
    public async Task<IReadOnlyList<PrerequisiteLink>> GetGraphAsync(CancellationToken ct)
        => await db.Courses.AsNoTracking().Select(c => new PrerequisiteLink(c.Id, c.PrerequisiteCourseId, c.IsDeleted)).ToListAsync(ct);
    public async Task<bool> HasActiveReferencesAsync(Guid id, CancellationToken ct)
        => await db.Enrollments.AsNoTracking().AnyAsync(e => e.CourseId == id && !e.IsDeleted, ct) || await db.Courses.AsNoTracking().AnyAsync(c => c.PrerequisiteCourseId == id && !c.IsDeleted, ct);
    public async Task<bool> SaveAsync(Course row, bool create, DateTime? expected, CourseWriteKind kind, CancellationToken ct)
    {
        if (create) db.Courses.Add(row);
        else
        {
            var entry = db.Courses.Attach(row);
            if (kind == CourseWriteKind.State) entry.Property(c => c.IsDeleted).IsModified = true;
            else if (kind == CourseWriteKind.Assignment) entry.Property(c => c.AssignedFacultyId).IsModified = true;
            else
            {
                entry.Property(c => c.Title).IsModified = true; entry.Property(c => c.Description).IsModified = true;
                entry.Property(c => c.Credits).IsModified = true; entry.Property(c => c.DepartmentId).IsModified = true; entry.Property(c => c.PrerequisiteCourseId).IsModified = true;
            }
            entry.Property(c => c.UpdatedAt).IsModified = true; entry.Property(c => c.UpdatedAt).OriginalValue = expected;
        }
        try { await db.SaveChangesAsync(ct); return true; } catch (DbUpdateConcurrencyException) { return false; }
    }
}
