using Microsoft.EntityFrameworkCore;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Departments;

public sealed partial class DepartmentStore
{
    public Task<Department?> FindAsync(Guid id, CancellationToken ct) => db.Departments.AsNoTracking().SingleOrDefaultAsync(d => d.Id == id, ct);
    public Task<bool> CodeExistsAsync(string code, Guid? except, CancellationToken ct)
        => db.Departments.AsNoTracking().AnyAsync(d => d.Id != except && d.Code.Trim() == code.Trim(), ct);
    public async Task<bool> HasActiveReferencesAsync(Guid id, CancellationToken ct)
        => await db.Students.AsNoTracking().AnyAsync(s => s.DepartmentId == id && !s.IsDeleted, ct) ||
           await db.Faculties.AsNoTracking().AnyAsync(f => f.DepartmentId == id && !f.IsDeleted, ct) ||
           await db.Courses.AsNoTracking().AnyAsync(c => c.DepartmentId == id && !c.IsDeleted, ct);
    public async Task<bool> SaveAsync(Department row, bool create, DateTime? expected, bool stateOnly, CancellationToken ct)
    {
        if (create) db.Departments.Add(row);
        else
        {
            var entry = db.Departments.Attach(row);
            if (stateOnly) entry.Property(d => d.IsDeleted).IsModified = true;
            else { entry.Property(d => d.Name).IsModified = true; entry.Property(d => d.Description).IsModified = true; }
            entry.Property(d => d.UpdatedAt).IsModified = true; entry.Property(d => d.UpdatedAt).OriginalValue = expected;
        }
        try { await db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
    }
}
