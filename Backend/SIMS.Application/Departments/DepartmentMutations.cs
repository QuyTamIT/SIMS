using SIMS.Application.Academics;
using SIMS.Domain.Entities;

namespace SIMS.Application.Departments;

public sealed partial class DepartmentManagementService
{
    public async Task<AcademicResult> SaveAsync(Guid? id, DepartmentInput input, DateTime? expected, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        var old = id.HasValue ? await store.FindAsync(id.Value, ct) : null;
        if (id.HasValue && old is null) return new(AcademicOutcome.Missing);
        if (old is not null && (old.IsDeleted || old.UpdatedAt != expected)) return new(AcademicOutcome.Conflict, id);
        var errors = new Dictionary<string, string>();
        var code = old?.Code ?? input.Code?.Trim() ?? "";
        if (old is null) AcademicValidation.Text(errors, "Code", code, 64);
        AcademicValidation.Text(errors, "Name", input.Name, 128, old?.Name);
        AcademicValidation.Text(errors, "Description", input.Description, 2000, old?.Description, false);
        if (await store.CodeExistsAsync(code, id, ct)) errors["Code"] = "Mã khoa đã được sử dụng, kể cả khoa đã xóa mềm.";
        if (errors.Count > 0) return new(AcademicOutcome.Invalid, id, errors);
        var name = input.Name == old?.Name ? old!.Name : input.Name!.Trim();
        var description = input.Description == old?.Description && old != null ? old.Description : input.Description?.Trim() ?? "";
        if (old != null && old.Name == name && old.Description == description) return new(AcademicOutcome.Unchanged, id);
        var row = old ?? new Department { Id = Guid.NewGuid(), Code = code, Name = name, Description = description, CreatedAt = DateTime.UtcNow };
        row.Name = name; row.Description = description;
        if (old != null) row.UpdatedAt = AcademicValidation.NextVersion(old.UpdatedAt);
        if (!await store.SaveAsync(row, old is null, expected, false, ct)) return new(AcademicOutcome.Conflict, id);
        await tx.CommitAsync(ct); return new(AcademicOutcome.Saved, row.Id);
    }
    public async Task<AcademicResult> SetDeletedAsync(Guid id, bool deleted, DateTime? expected, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        var row = await store.FindAsync(id, ct);
        if (row is null) return new(AcademicOutcome.Missing);
        if (row.IsDeleted == deleted) return new(AcademicOutcome.Unchanged, id);
        if (row.UpdatedAt != expected) return new(AcademicOutcome.Conflict, id);
        if (deleted && await store.HasActiveReferencesAsync(id, ct)) return new(AcademicOutcome.Related, id,
            new Dictionary<string, string> { { "", "Chưa thể xóa: khoa còn sinh viên, giảng viên hoặc môn học chưa xóa. Không tự di chuyển hay xóa hồ sơ liên quan." } });
        if (!deleted && await store.CodeExistsAsync(row.Code, id, ct)) return new(AcademicOutcome.Invalid, id,
            new Dictionary<string, string> { { "Code", "Mã khoa xung đột; chưa thể khôi phục." } });
        row.IsDeleted = deleted; row.UpdatedAt = AcademicValidation.NextVersion(row.UpdatedAt);
        if (!await store.SaveAsync(row, false, expected, true, ct)) return new(AcademicOutcome.Conflict, id);
        await tx.CommitAsync(ct); return new(AcademicOutcome.Saved, id);
    }
}
