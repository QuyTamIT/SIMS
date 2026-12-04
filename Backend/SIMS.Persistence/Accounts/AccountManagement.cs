using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.Accounts;
using SIMS.Application.Academics;
using SIMS.Application.Common;
using SIMS.Application.Courses;
using SIMS.Domain.Entities;
using SIMS.Persistence.Common;
using SIMS.Persistence.Identity;

namespace SIMS.Persistence.Accounts;

public sealed partial class AccountManagement(ApplicationDbContext db, UserManager<AppUser> users, RoleManager<IdentityRole> roles, IAcademicTransactions transactions, AccountPasswordPolicy passwordPolicy) : IAccountManagement
{
    private async Task RequireAdmin(string actor, CancellationToken ct)
    {
        if (!await db.Users.AsNoTracking().AnyAsync(u => u.Id == actor && u.IsActive && db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Administrator")), ct)) throw new ManagementInputException("Không có quyền quản lý tài khoản.");
    }
    private async Task<AccountRow> Row(AppUser user, CancellationToken ct)
    {
        var names = await users.GetRolesAsync(user);
        var profiles = await db.Students.AsNoTracking().Where(p => p.UserId == user.Id).Select(p => "Student: " + p.StudentId + (p.IsDeleted ? " (đã ẩn)" : "")).ToListAsync(ct);
        profiles.AddRange(await db.Faculties.AsNoTracking().Where(p => p.UserId == user.Id).Select(p => "Faculty: " + p.FacultyId + (p.IsDeleted ? " (đã ẩn)" : "")).ToListAsync(ct));
        return new(user.Id, user.Email, (user.FirstName + " " + user.LastName).Trim(), user.IsActive, user.ConcurrencyStamp ?? "", names.ToArray(), profiles, await users.HasPasswordAsync(user));
    }
    public async Task<PageResult<AccountRow>> ListAsync(string actor, AccountQuery q, CancellationToken ct = default)
    {
        await RequireAdmin(actor, ct);
        if (q.Search?.Length > 128 || q.Role is not ("all" or "Administrator" or "Student" or "Faculty") || q.Status is not ("all" or "active" or "disabled") || q.Linked is not ("all" or "yes" or "no")) throw new ManagementInputException("Bộ lọc tài khoản không hợp lệ.");
        var rows = db.Users.AsNoTracking(); var search = q.Search?.Trim(); if (!string.IsNullOrEmpty(search)) rows = rows.Where(u => (u.Email != null && u.Email.Contains(search)) || (u.FirstName + " " + u.LastName).Contains(search));
        if (q.Role != "all") rows = rows.Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == q.Role)));
        if (q.Status != "all") rows = rows.Where(u => u.IsActive == (q.Status == "active"));
        if (q.Linked != "all") rows = rows.Where(u => (db.Students.Any(p => p.UserId == u.Id) || db.Faculties.Any(p => p.UserId == u.Id)) == (q.Linked == "yes"));
        var page = await QueryPaging.ReadAsync(rows.OrderBy(u => u.Email).ThenBy(u => u.Id), Math.Max(1, q.Page), 20, ct);
        var ids = page.Rows.Select(u => u.Id).ToArray();
        var roleLinks = await (from ur in db.UserRoles.AsNoTracking() join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id where ids.Contains(ur.UserId) select new { ur.UserId, Name = r.Name ?? "" }).ToListAsync(ct);
        var studentLinks = await db.Students.AsNoTracking().Where(p => p.UserId != null && ids.Contains(p.UserId)).Select(p => new { p.UserId, Label = "Student: " + p.StudentId + (p.IsDeleted ? " (đã ẩn)" : "") }).ToListAsync(ct);
        var facultyLinks = await db.Faculties.AsNoTracking().Where(p => p.UserId != null && ids.Contains(p.UserId)).Select(p => new { p.UserId, Label = "Faculty: " + p.FacultyId + (p.IsDeleted ? " (đã ẩn)" : "") }).ToListAsync(ct);
        var result = new List<AccountRow>(); foreach (var u in page.Rows) result.Add(new(u.Id, u.Email, (u.FirstName + " " + u.LastName).Trim(), u.IsActive, u.ConcurrencyStamp ?? "", roleLinks.Where(r => r.UserId == u.Id).Select(r => r.Name).ToArray(), studentLinks.Where(p => p.UserId == u.Id).Select(p => p.Label).Concat(facultyLinks.Where(p => p.UserId == u.Id).Select(p => p.Label)).ToArray(), await users.HasPasswordAsync(u)));
        return new(result, page.Total, page.Number, page.Size);
    }
    public async Task<AccountRow?> DetailsAsync(string actor, string id, CancellationToken ct = default) { await RequireAdmin(actor, ct); var user = id.Length <= 450 ? await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, ct) : null; return user == null ? null : await Row(user, ct); }
    public async Task<IReadOnlyList<AcademicReference>> ProfilesAsync(string actor, string role, string? search, CancellationToken ct = default, Guid? currentId = null)
    {
        await RequireAdmin(actor, ct); if (search?.Length > 128) throw new ManagementInputException("Từ khóa quá dài.");
        var query = role switch
        {
            "Student" => db.Students.AsNoTracking().Where(p => p.UserId == null && !p.IsDeleted && p.Department != null && !p.Department.IsDeleted).Select(p => new AcademicReference { Id = p.Id, Label = p.StudentId }),
            "Faculty" => db.Faculties.AsNoTracking().Where(p => p.UserId == null && !p.IsDeleted && p.Department != null && !p.Department.IsDeleted).Select(p => new AcademicReference { Id = p.Id, Label = p.FacultyId }),
            _ => throw new ManagementInputException("Vai trò không hợp lệ.")
        };
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(p => p.Label.Contains(search.Trim()) || p.Id == currentId);
        return await query.OrderByDescending(p => p.Id == currentId).ThenBy(p => p.Label).ThenBy(p => p.Id).Take(50).ToListAsync(ct);
    }
    private static AcademicResult Invalid(string message) => new(AcademicOutcome.Invalid, Errors: new Dictionary<string, string> { { "", message } });
    private static bool ManagedRole(string role) => role is "Student" or "Faculty";
    private async Task<bool> Linkable(string id, string role, Guid profile, CancellationToken ct) => role == "Student"
        ? !await db.Students.AnyAsync(p => p.UserId == id, ct) && await db.Students.AnyAsync(p => p.Id == profile && p.UserId == null && !p.IsDeleted && p.Department != null && !p.Department.IsDeleted, ct)
        : !await db.Faculties.AnyAsync(p => p.UserId == id, ct) && await db.Faculties.AnyAsync(p => p.Id == profile && p.UserId == null && !p.IsDeleted && p.Department != null && !p.Department.IsDeleted, ct);
    private async Task Attach(string id, string role, Guid profile, CancellationToken ct)
    {
        if (role == "Student") { var p = await db.Students.SingleAsync(p => p.Id == profile, ct); p.UserId = id; p.UpdatedAt = AcademicValidation.NextVersion(p.UpdatedAt); }
        else { var p = await db.Faculties.SingleAsync(p => p.Id == profile, ct); p.UserId = id; p.UpdatedAt = AcademicValidation.NextVersion(p.UpdatedAt); }
        await db.SaveChangesAsync(ct);
    }
    public async Task<AccountCreated> CreateAsync(string actor, AccountCreate input, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct); await RequireAdmin(actor, ct);
        var email = input.Email.Trim(); var first = input.FirstName.Trim(); var last = input.LastName.Trim();
        if (!ManagedRole(input.Role) || !await roles.RoleExistsAsync(input.Role) || email.Length > 254 || !new EmailAddressAttribute().IsValid(email) || first.Length is < 1 or > 128 || last.Length is < 1 or > 128) return new(Invalid("Thông tin tài khoản không hợp lệ hoặc vai trò chưa tồn tại."));
        if (await users.FindByEmailAsync(email) != null || await users.FindByNameAsync(email) != null) return new(Invalid("Email đã được sử dụng."));
        var user = new AppUser { UserName = email, Email = email, FirstName = first, LastName = last, IsActive = true, CreatedAt = DateTime.UtcNow };
        if (input.ProfileId.HasValue && !await Linkable(user.Id, input.Role, input.ProfileId.Value, ct)) return new(Invalid("Hồ sơ không còn có thể liên kết."));
        var created = await users.CreateAsync(user); if (!created.Succeeded) return new(Invalid("Không thể tạo tài khoản; kiểm tra email và tên."));
        // Any later failure must unwind the outer transaction, including the already-created Identity row.
        if (!(await users.AddToRoleAsync(user, input.Role)).Succeeded) throw new InvalidOperationException("Identity role assignment failed.");
        if (input.ProfileId.HasValue) await Attach(user.Id, input.Role, input.ProfileId.Value, ct);
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = actor,
            Action = "CreateAccount",
            EntityName = "AppUser",
            EntityId = user.Id,
            CreatedAt = DateTime.UtcNow,
            Changes = JsonSerializer.Serialize(new { Email = email, input.Role, input.ProfileId, HasInitialPassword = false })
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct); return new(new(AcademicOutcome.Saved), user.Id);
    }
    public async Task<AcademicResult> LinkAsync(string actor, string id, AccountLink input, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct); await RequireAdmin(actor, ct); var user = await users.FindByIdAsync(id);
        if (user == null) return new(AcademicOutcome.Missing);
        if (user.ConcurrencyStamp != input.Version) return new(AcademicOutcome.Conflict);
        if (!user.IsActive || !ManagedRole(input.Role) || await users.IsInRoleAsync(user, "Administrator") || !await roles.RoleExistsAsync(input.Role) || !await Linkable(id, input.Role, input.ProfileId, ct)) return Invalid("Không thể liên kết: kiểm tra hồ sơ, vai trò và trạng thái tài khoản.");
        if (!await users.IsInRoleAsync(user, input.Role) && !(await users.AddToRoleAsync(user, input.Role)).Succeeded) throw new InvalidOperationException("Identity role assignment failed.");
        await Attach(id, input.Role, input.ProfileId, ct);
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) throw new InvalidOperationException("Identity stamp update failed.");
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = actor,
            Action = "LinkAccountProfile",
            EntityName = "AppUser",
            EntityId = id,
            CreatedAt = DateTime.UtcNow,
            Changes = JsonSerializer.Serialize(new { input.Role, input.ProfileId })
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct); return new(AcademicOutcome.Saved);
    }
    public async Task<AcademicResult> SetActiveAsync(string actor, string id, bool active, string version, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct); await RequireAdmin(actor, ct); var user = await users.FindByIdAsync(id); if (user == null) return new(AcademicOutcome.Missing);
        if (user.ConcurrencyStamp != version) return new(AcademicOutcome.Conflict);
        if (id == actor || await users.IsInRoleAsync(user, "Administrator")) return Invalid("Tài khoản quản trị được bảo vệ; không thay đổi trạng thái ở chức năng này.");
        if (user.IsActive == active) return new(AcademicOutcome.Unchanged); user.IsActive = active;
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) throw new InvalidOperationException("Identity status update failed.");
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = actor,
            Action = "SetAccountActive",
            EntityName = "AppUser",
            EntityId = id,
            CreatedAt = DateTime.UtcNow,
            Changes = JsonSerializer.Serialize(new { PreviousActive = !active, IsActive = active })
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct); return new(AcademicOutcome.Saved);
    }
}
