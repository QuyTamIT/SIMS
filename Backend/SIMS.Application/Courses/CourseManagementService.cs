using SIMS.Application.Academics;
using SIMS.Application.Common;

namespace SIMS.Application.Courses;

public sealed partial class CourseManagementService(ICourseStore store, IAcademicTransactions transactions) : ICourseManagementService
{
    public Task<PageResult<CourseRow>> GetListAsync(CourseQuery q, CancellationToken ct = default)
    {
        if (q.Search?.Length > 128 || q.DepartmentId == Guid.Empty || q.FacultyId == Guid.Empty || q.Credits < 0 ||
            q.Assignment is not ("all" or "assigned" or "unassigned") || q.Status is not ("active" or "deleted" or "all") ||
            q.Sort is not ("code" or "title" or "credits" or "department" or "faculty") || q.PageSize is not (10 or 20 or 50))
            throw new ManagementInputException("Bộ lọc môn học không hợp lệ.");
        return store.GetListAsync(q with { Search = q.Search?.Trim(), Page = Math.Max(1, q.Page) }, ct);
    }
    public Task<CourseRow?> GetDetailsAsync(Guid id, CancellationToken ct = default) => store.GetDetailsAsync(id, ct);
    public Task<IReadOnlyList<DepartmentOption>> GetDepartmentsAsync(CancellationToken ct = default) => store.GetDepartmentsAsync(ct);
    public Task<IReadOnlyList<AcademicReference>> ReferencesAsync(string kind, string? query, Guid? exceptId = null, Guid? currentId = null, CancellationToken ct = default)
    {
        if (kind is not ("faculty" or "prerequisite") || query?.Length > 128) throw new ManagementInputException("Tìm kiếm tham chiếu không hợp lệ.");
        return store.ReferencesAsync(kind, query?.Trim(), exceptId, currentId, ct);
    }
    private async Task<Dictionary<string, string>> Validate(CourseInput input, SIMS.Domain.Entities.Course? old, Guid id, CancellationToken ct)
    {
        var errors = new Dictionary<string, string>();
        if (old is null) AcademicValidation.Text(errors, "Code", input.Code, 64);
        AcademicValidation.Text(errors, "Title", input.Title, 256, old?.Title);
        AcademicValidation.Text(errors, "Description", input.Description, 4000, old?.Description, false);
        if (input.Credits is null || (input.Credits != old?.Credits && input.Credits <= 0)) errors["Credits"] = "Tín chỉ mới hoặc thay đổi phải lớn hơn 0.";
        if (input.DepartmentId is null || input.DepartmentId == Guid.Empty || !await store.DepartmentExistsAsync(input.DepartmentId.Value, input.DepartmentId != old?.DepartmentId, ct))
            errors["DepartmentId"] = "Khoa không tồn tại hoặc không khả dụng.";
        if (!PrerequisiteGraph.IsValid(id, input.PrerequisiteCourseId, await store.GetGraphAsync(ct)))
            errors["PrerequisiteCourseId"] = "Môn tiên quyết không khả dụng, tự tham chiếu hoặc tạo chu trình. Hãy chọn lại hoặc bỏ môn tiên quyết.";
        return errors;
    }
}
