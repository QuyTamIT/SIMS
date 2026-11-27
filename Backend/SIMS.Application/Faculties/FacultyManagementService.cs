using SIMS.Application.Common;
using SIMS.Domain.Entities;

namespace SIMS.Application.Faculties;

public sealed class FacultyManagementService(IFacultyStore store) : IFacultyManagementService
{
    public Task<PageResult<FacultySummary>> GetListAsync(FacultyListQuery query, CancellationToken cancellationToken = default)
    {
        if (query.Search?.Length > 128 || query.DepartmentId == Guid.Empty || !ValidStatus(query.Status) ||
            query.Sort is not ("code" or "name" or "email" or "title" or "hireDate" or "department") || query.PageSize is not (10 or 20 or 50))
            throw new ManagementInputException("Bộ lọc, sắp xếp hoặc kích thước trang không hợp lệ.");
        return store.GetListAsync(query with { Search = query.Search?.Trim(), Page = Math.Max(1, query.Page) }, cancellationToken);
    }
    public Task<FacultyDetails?> GetDetailsAsync(Guid id, string courseStatus = "active", int coursePage = 1, CancellationToken cancellationToken = default)
    {
        if (!ValidStatus(courseStatus)) throw new ManagementInputException("Bộ lọc môn phụ trách không hợp lệ.");
        return store.GetDetailsAsync(id, courseStatus, Math.Max(1, coursePage), cancellationToken);
    }
    public Task<IReadOnlyList<DepartmentOption>> GetDepartmentsAsync(CancellationToken cancellationToken = default) => store.GetDepartmentsAsync(cancellationToken);
    public Task<IReadOnlyList<IdentityAccountOption>> FindAccountsAsync(string? query, CancellationToken cancellationToken = default)
    {
        if (query?.Length > 128) throw new ManagementInputException("Từ khóa tìm tài khoản tối đa 128 ký tự.");
        return string.IsNullOrWhiteSpace(query) || query.Trim().Length < 3
            ? Task.FromResult<IReadOnlyList<IdentityAccountOption>>(Array.Empty<IdentityAccountOption>()) : store.FindAccountsAsync(query.Trim(), cancellationToken);
    }
    public async Task<FacultyMutationResult> CreateAsync(CreateFacultyCommand command, CancellationToken cancellationToken = default)
    {
        var errors = await ValidateCreateAsync(command, cancellationToken);
        var code = command.Code?.Trim() ?? string.Empty;
        if (errors.Count > 0) return new(FacultyOutcome.Invalid, Errors: errors);
        var data = command.Data;
        var faculty = new Faculty { Id = Guid.NewGuid(), FacultyId = code, Title = data.Title!.Trim(), HireDate = data.HireDate!.Value.Date,
            DepartmentId = data.DepartmentId!.Value, UserId = OptionalUser(data.UserId), CreatedAt = DateTime.UtcNow, UpdatedAt = null, IsDeleted = false };
        await store.AddAsync(faculty, cancellationToken); return new(FacultyOutcome.Saved, faculty.Id);
    }
    public async Task<FacultyMutationResult> EditAsync(Guid id, EditFacultyCommand command, CancellationToken cancellationToken = default)
    {
        var faculty = await store.FindAsync(id, cancellationToken);
        if (faculty is null) return new(FacultyOutcome.Missing);
        if (faculty.IsDeleted || faculty.UpdatedAt != command.ExpectedUpdatedAt) return new(FacultyOutcome.Conflict, id);
        var errors = await Validate(command.Data, faculty, cancellationToken);
        if (await store.CodeExistsAsync(faculty.FacultyId, id, cancellationToken)) errors["Code"] = "Mã giảng viên đang xung đột với hồ sơ khác.";
        if (errors.Count > 0) return new(FacultyOutcome.Invalid, id, errors);
        var data = command.Data; var title = data.Title == faculty.Title ? faculty.Title : data.Title!.Trim(); var userId = OptionalUser(data.UserId);
        var date = data.HireDate!.Value.Date;
        if (title == faculty.Title && date == faculty.HireDate.Date && data.DepartmentId == faculty.DepartmentId && userId == faculty.UserId)
            return new(FacultyOutcome.Unchanged, id);
        faculty.Title = title; if (date != faculty.HireDate.Date) faculty.HireDate = date;
        faculty.DepartmentId = data.DepartmentId!.Value; faculty.UserId = userId; faculty.UpdatedAt = NextVersion(faculty.UpdatedAt);
        return new(await store.SaveEditAsync(faculty, command.ExpectedUpdatedAt, cancellationToken) ? FacultyOutcome.Saved : FacultyOutcome.Conflict, id);
    }
    public async Task<FacultyMutationResult> SetDeletedAsync(Guid id, bool deleted, DateTime? expectedUpdatedAt, CancellationToken cancellationToken = default)
    {
        var faculty = await store.FindAsync(id, cancellationToken);
        if (faculty is null) return new(FacultyOutcome.Missing);
        if (faculty.IsDeleted == deleted) return new(FacultyOutcome.Unchanged, id);
        if (faculty.UpdatedAt != expectedUpdatedAt) return new(FacultyOutcome.Conflict, id);
        if (!deleted)
        {
            var errors = new Dictionary<string, string>();
            if (await store.CodeExistsAsync(faculty.FacultyId, id, cancellationToken)) errors["Code"] = "Mã giảng viên đã được sử dụng bởi hồ sơ khác; chưa thể khôi phục.";
            if (!await store.DepartmentExistsAsync(faculty.DepartmentId, true, cancellationToken)) errors["DepartmentId"] = "Khoa không khả dụng; chưa thể khôi phục.";
            if (faculty.UserId != null && !await store.CanLinkAsync(faculty.UserId, id, cancellationToken)) errors["UserId"] = "Tài khoản không khả dụng hoặc đã gắn hồ sơ khác; chưa thể khôi phục.";
            if (errors.Count > 0) return new(FacultyOutcome.Invalid, id, errors);
        }
        return new(await store.ChangeStateAsync(id, deleted, expectedUpdatedAt, NextVersion(expectedUpdatedAt), cancellationToken), id);
    }
    public async Task<IReadOnlyDictionary<string,string>> ValidateCreateAsync(CreateFacultyCommand command, CancellationToken cancellationToken=default)
    {
        var errors = await Validate(command.Data, null, cancellationToken); var code = command.Code?.Trim() ?? string.Empty;
        if (code.Length is < 1 or > 64) errors["Code"] = "Mã giảng viên phải có từ 1 đến 64 ký tự.";
        else if (await store.CodeExistsAsync(code, null, cancellationToken)) errors["Code"] = "Mã giảng viên đã được sử dụng, kể cả hồ sơ đã xóa mềm.";
        return errors;
    }
    private async Task<Dictionary<string, string>> Validate(FacultyWriteData data, Faculty? current, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(data.Title) || (data.Title != current?.Title && data.Title.Trim().Length > 128)) errors["Title"] = "Học vị / chức danh bắt buộc, tối đa 128 ký tự khi tạo hoặc thay đổi.";
        if (data.HireDate is null || data.HireDate.Value.Date == default) errors["HireDate"] = "Vui lòng nhập ngày tuyển dụng hợp lệ.";
        if (data.DepartmentId is null || data.DepartmentId == Guid.Empty || !await store.DepartmentExistsAsync(data.DepartmentId.Value, data.DepartmentId != current?.DepartmentId, cancellationToken))
            errors["DepartmentId"] = "Vui lòng chọn khoa tồn tại và còn khả dụng.";
        var userId = OptionalUser(data.UserId);
        if (current?.UserId != null && userId != current.UserId) errors["UserId"] = "Không được chuyển hoặc tách tài khoản đã liên kết.";
        else if (userId?.Length > 450 || (userId != null && current?.UserId != userId && !await store.CanLinkAsync(userId, current?.Id, cancellationToken)))
            errors["UserId"] = "Tài khoản phải hoạt động, có role Faculty và chưa gắn hồ sơ giảng viên khác (kể cả đã xóa).";
        return errors;
    }
    private static bool ValidStatus(string? value) => value is "active" or "deleted" or "all";
    private static string? OptionalUser(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static DateTime NextVersion(DateTime? previous) { var now = DateTime.UtcNow; return now == previous ? now.AddTicks(1) : now; }
}
