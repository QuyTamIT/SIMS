using Microsoft.EntityFrameworkCore;
using SIMS.Application.Faculties;
using SIMS.Domain.Entities;
using SIMS.Application.Common;

namespace SIMS.Persistence.Faculties;

public sealed partial class FacultyStore
{
    public Task<Faculty?> FindAsync(Guid id, CancellationToken cancellationToken) => db.Faculties.AsNoTracking().SingleOrDefaultAsync(f => f.Id == id, cancellationToken);
    public Task<bool> CodeExistsAsync(string code, Guid? except, CancellationToken cancellationToken)
        => db.Faculties.AsNoTracking().AnyAsync(f => f.Id != except && f.FacultyId.Trim() == code.Trim(), cancellationToken);
    public Task<bool> DepartmentExistsAsync(Guid id, bool activeOnly, CancellationToken cancellationToken)
        => db.Departments.AsNoTracking().AnyAsync(d => d.Id == id && (!activeOnly || !d.IsDeleted), cancellationToken);
    public Task<bool> CanLinkAsync(string userId, Guid? except, CancellationToken cancellationToken)
        => db.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.IsActive &&
            db.UserRoles.Any(ur => ur.UserId == user.Id && db.Roles.Any(role => role.Id == ur.RoleId && role.Name == "Faculty")) &&
            !db.Faculties.Any(f => f.UserId == userId && f.Id != except), cancellationToken);
    public async Task AddAsync(Faculty faculty, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        if (await CodeExistsAsync(faculty.FacultyId, null, cancellationToken) ||
            (faculty.UserId != null && !await CanLinkAsync(faculty.UserId, null, cancellationToken)))
            throw new ManagementInputException("Mã hoặc liên kết tài khoản đã thay đổi. Tải lại form trước khi tạo hồ sơ.");
        if (!await DepartmentExistsAsync(faculty.DepartmentId, true, cancellationToken))
            throw new ManagementInputException("Khoa đã thay đổi hoặc không khả dụng; hãy tải lại form trước khi tạo hồ sơ.");
        db.Faculties.Add(faculty); await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
    public async Task<bool> SaveEditAsync(Faculty faculty, DateTime? expectedUpdatedAt, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        var current = await db.Faculties.AsNoTracking().Where(f => f.Id == faculty.Id).Select(f => new{f.DepartmentId,f.UserId,f.IsDeleted}).SingleOrDefaultAsync(cancellationToken);
        if(current==null||current.IsDeleted||await CodeExistsAsync(faculty.FacultyId,faculty.Id,cancellationToken)||
            (faculty.UserId!=null&&current.UserId!=faculty.UserId&&!await CanLinkAsync(faculty.UserId,faculty.Id,cancellationToken)))return false;
        if (current.DepartmentId != faculty.DepartmentId && !await DepartmentExistsAsync(faculty.DepartmentId, true, cancellationToken)) return false;
        var entry = db.Faculties.Attach(faculty);
        entry.Property(f => f.Title).IsModified = true; entry.Property(f => f.HireDate).IsModified = true;
        entry.Property(f => f.DepartmentId).IsModified = true; entry.Property(f => f.UserId).IsModified = true;
        entry.Property(f => f.UpdatedAt).IsModified = true; entry.Property(f => f.UpdatedAt).OriginalValue = expectedUpdatedAt;
        try { await db.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
    }
    public async Task<FacultyOutcome> ChangeStateAsync(Guid id, bool deleted, DateTime? expectedUpdatedAt, DateTime nextVersion, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        var faculty = await db.Faculties.SingleOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (faculty is null) return FacultyOutcome.Missing;
        if (faculty.IsDeleted == deleted) return FacultyOutcome.Unchanged;
        if (faculty.UpdatedAt != expectedUpdatedAt) return FacultyOutcome.Conflict;
        if (!deleted && (!await DepartmentExistsAsync(faculty.DepartmentId, true, cancellationToken) ||
            await CodeExistsAsync(faculty.FacultyId, id, cancellationToken) ||
            (faculty.UserId != null && !await CanLinkAsync(faculty.UserId, id, cancellationToken)))) return FacultyOutcome.Conflict;
        // This predicate and SaveChanges share Serializable isolation; never clear assignments to delete a profile.
        if (deleted && await db.Courses.AsNoTracking().AnyAsync(c => c.AssignedFacultyId == id && !c.IsDeleted, cancellationToken))
            return FacultyOutcome.AssignedCourses;
        faculty.IsDeleted = deleted; faculty.UpdatedAt = nextVersion;
        db.Entry(faculty).Property(f => f.UpdatedAt).OriginalValue = expectedUpdatedAt;
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return FacultyOutcome.Conflict; }
        await transaction.CommitAsync(cancellationToken);
        return FacultyOutcome.Saved;
    }
}
