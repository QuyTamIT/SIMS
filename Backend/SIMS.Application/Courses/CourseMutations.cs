using SIMS.Application.Academics;
using SIMS.Domain.Entities;

namespace SIMS.Application.Courses;

public sealed partial class CourseManagementService
{
    public async Task<AcademicResult> SaveAsync(Guid? id, CourseInput input, DateTime? expected, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        var old = id.HasValue ? await store.FindAsync(id.Value, ct) : null;
        if (id.HasValue && old is null) return new(AcademicOutcome.Missing);
        if (old != null && (old.IsDeleted || old.UpdatedAt != expected)) return new(AcademicOutcome.Conflict, id);
        var key = id ?? Guid.NewGuid(); var errors = await Validate(input, old, key, ct); var code = old?.Code ?? input.Code?.Trim() ?? "";
        if (await store.CodeExistsAsync(code, id, ct)) errors["Code"] = "Mã môn đã được sử dụng, kể cả môn đã xóa mềm.";
        if (errors.Count > 0) return new(AcademicOutcome.Invalid, id, errors);
        var title = input.Title == old?.Title ? old!.Title : input.Title!.Trim();
        var description = input.Description == old?.Description && old != null ? old.Description : input.Description?.Trim() ?? "";
        if (old != null && old.Title == title && old.Description == description && old.Credits == input.Credits && old.DepartmentId == input.DepartmentId && old.PrerequisiteCourseId == input.PrerequisiteCourseId)
            return new(AcademicOutcome.Unchanged, id);
        var row = old ?? new Course { Id = key, Code = code, Title = title, Description = description, CreatedAt = DateTime.UtcNow };
        row.Title = title; row.Description = description; row.Credits = input.Credits!.Value; row.DepartmentId = input.DepartmentId!.Value; row.PrerequisiteCourseId = input.PrerequisiteCourseId;
        if (old != null) row.UpdatedAt = AcademicValidation.NextVersion(old.UpdatedAt);
        if (!await store.SaveAsync(row, old is null, expected, CourseWriteKind.Profile, ct)) return new(AcademicOutcome.Conflict, id);
        await tx.CommitAsync(ct); return new(AcademicOutcome.Saved, row.Id);
    }
    public async Task<AcademicResult> SetDeletedAsync(Guid id, bool deleted, DateTime? expected, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct); var row = await store.FindAsync(id, ct);
        if (row is null) return new(AcademicOutcome.Missing);
        if (row.IsDeleted == deleted) return new(AcademicOutcome.Unchanged, id);
        if (row.UpdatedAt != expected) return new(AcademicOutcome.Conflict, id);
        if (deleted && await store.HasActiveReferencesAsync(id, ct)) return new(AcademicOutcome.Related, id, new Dictionary<string, string> { { "", "Chưa thể xóa: còn đăng ký hoặc môn chưa xóa phụ thuộc tiên quyết. Dữ liệu liên quan được giữ nguyên." } });
        if (!deleted)
        {
            var errors = new Dictionary<string, string>();
            if (await store.CodeExistsAsync(row.Code, id, ct)) errors["Code"] = "Mã môn xung đột; chưa thể khôi phục.";
            if (!await store.DepartmentExistsAsync(row.DepartmentId, true, ct)) errors["DepartmentId"] = "Khoa không khả dụng; chưa thể khôi phục.";
            if (!PrerequisiteGraph.IsValid(id, row.PrerequisiteCourseId, await store.GetGraphAsync(ct))) errors["PrerequisiteCourseId"] = "Quan hệ tiên quyết không hợp lệ; cần xử lý trước khi khôi phục.";
            if (row.AssignedFacultyId.HasValue && !await store.FacultyAvailableAsync(row.AssignedFacultyId.Value, ct)) errors["AssignedFacultyId"] = "Giảng viên không khả dụng; hãy gỡ phân công hoặc khôi phục điều kiện liên quan trước.";
            if (errors.Count > 0) return new(AcademicOutcome.Invalid, id, errors);
        }
        row.IsDeleted = deleted; row.UpdatedAt = AcademicValidation.NextVersion(row.UpdatedAt);
        if (!await store.SaveAsync(row, false, expected, CourseWriteKind.State, ct)) return new(AcademicOutcome.Conflict, id);
        await tx.CommitAsync(ct); return new(AcademicOutcome.Saved, id);
    }
}
