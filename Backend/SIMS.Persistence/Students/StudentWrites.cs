using Microsoft.EntityFrameworkCore;
using SIMS.Domain.Entities;
using SIMS.Application.Common;

namespace SIMS.Persistence.Students;

public sealed partial class StudentStore
{
    public Task<Student?> FindAsync(Guid id, CancellationToken cancellationToken)
        => db.Students.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
    public Task<bool> CodeExistsAsync(string code, Guid? except, CancellationToken cancellationToken)
        => db.Students.AsNoTracking().AnyAsync(row => row.Id != except && row.StudentId.Trim() == code.Trim(), cancellationToken);
    public Task<bool> DepartmentExistsAsync(Guid id, bool activeOnly, CancellationToken cancellationToken)
        => db.Departments.AsNoTracking().AnyAsync(row => row.Id == id && (!activeOnly || !row.IsDeleted), cancellationToken);
    public Task<bool> CanLinkAsync(string userId, Guid? except, CancellationToken cancellationToken)
        => db.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.IsActive &&
            db.UserRoles.Any(ur => ur.UserId == user.Id && db.Roles.Any(role => role.Id == ur.RoleId && role.Name == "Student")) &&
            !db.Students.Any(student => student.UserId == userId && student.Id != except), cancellationToken);
    public async Task AddAsync(Student student, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        if (await CodeExistsAsync(student.StudentId, null, cancellationToken) ||
            (student.UserId != null && !await CanLinkAsync(student.UserId, null, cancellationToken)))
            throw new ManagementInputException("Mã hoặc liên kết tài khoản đã thay đổi. Tải lại form trước khi tạo hồ sơ.");
        if (!await DepartmentExistsAsync(student.DepartmentId, true, cancellationToken))
            throw new ManagementInputException("Khoa đã thay đổi hoặc không khả dụng; hãy tải lại form trước khi tạo hồ sơ.");
        db.Students.Add(student);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
    public async Task<bool> SaveAsync(Student student, DateTime? expectedUpdatedAt, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        var current = await db.Students.AsNoTracking().Where(s => s.Id == student.Id).Select(s => new { s.DepartmentId, s.IsDeleted, s.UserId }).SingleOrDefaultAsync(cancellationToken);
        if (!student.IsDeleted && (await CodeExistsAsync(student.StudentId, student.Id, cancellationToken) ||
            (student.UserId != null && (current?.UserId != student.UserId || current.IsDeleted) && !await CanLinkAsync(student.UserId, student.Id, cancellationToken)))) return false;
        var activatingLink = !student.IsDeleted && (current == null || current.IsDeleted || current.DepartmentId != student.DepartmentId);
        if (activatingLink && !await DepartmentExistsAsync(student.DepartmentId, true, cancellationToken)) return false;
        db.Entry(student).Property(row => row.UpdatedAt).OriginalValue = expectedUpdatedAt;
        try { await db.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
    }
}
