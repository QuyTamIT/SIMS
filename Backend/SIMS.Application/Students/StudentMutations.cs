using SIMS.Domain.Entities;

namespace SIMS.Application.Students;

public sealed partial class StudentManagementService
{
    public async Task<StudentMutationResult> CreateAsync(CreateStudentCommand command, CancellationToken cancellationToken = default)
    {
        var errors = await ValidateCreateAsync(command, cancellationToken);
        var code = command.Code?.Trim() ?? string.Empty;
        if (errors.Count > 0) return new(StudentOutcome.Invalid, Errors: errors);
        var data = command.Data;
        var student = new Student { Id = Guid.NewGuid(), StudentId = code, DateOfBirth = data.DateOfBirth!.Value.Date,
            Address = data.Address!.Trim(), EnrollmentDate = data.EnrollmentDate!.Value.Date, DepartmentId = data.DepartmentId!.Value,
            UserId = OptionalUser(data.UserId), CreatedAt = DateTime.UtcNow, UpdatedAt = null, IsDeleted = false };
        await store.AddAsync(student, cancellationToken);
        return new(StudentOutcome.Saved, student.Id);
    }

    public async Task<StudentMutationResult> EditAsync(Guid id, EditStudentCommand command, CancellationToken cancellationToken = default)
    {
        var student = await store.FindAsync(id, cancellationToken);
        if (student is null) return new(StudentOutcome.Missing);
        if (student.IsDeleted || student.UpdatedAt != command.ExpectedUpdatedAt) return new(StudentOutcome.Conflict, id);
        var errors = await Validate(command.Data, student, cancellationToken);
        if (await store.CodeExistsAsync(student.StudentId, id, cancellationToken)) errors["Code"] = "Mã sinh viên đang xung đột với hồ sơ khác. Cần xử lý dữ liệu ngoài module này.";
        if (errors.Count > 0) return new(StudentOutcome.Invalid, id, errors);
        var data = command.Data;
        var address = data.Address == student.Address ? student.Address : data.Address!.Trim();
        var userId = OptionalUser(data.UserId);
        var dateOfBirth = data.DateOfBirth!.Value.Date;
        var enrollmentDate = data.EnrollmentDate!.Value.Date;
        if (student.DateOfBirth.Date == dateOfBirth && student.EnrollmentDate.Date == enrollmentDate &&
            student.Address == address && student.DepartmentId == data.DepartmentId && student.UserId == userId)
            return new(StudentOutcome.Unchanged, id);
        // Preserve legacy time components when the calendar date was not edited.
        if (student.DateOfBirth.Date != dateOfBirth) student.DateOfBirth = dateOfBirth;
        if (student.EnrollmentDate.Date != enrollmentDate) student.EnrollmentDate = enrollmentDate;
        student.Address = address; student.DepartmentId = data.DepartmentId!.Value; student.UserId = userId;
        student.UpdatedAt = NextVersion(student.UpdatedAt);
        return new(await store.SaveAsync(student, command.ExpectedUpdatedAt, cancellationToken) ? StudentOutcome.Saved : StudentOutcome.Conflict, id);
    }

    public async Task<StudentMutationResult> SetDeletedAsync(Guid id, bool deleted, DateTime? expectedUpdatedAt, CancellationToken cancellationToken = default)
    {
        var student = await store.FindAsync(id, cancellationToken);
        if (student is null) return new(StudentOutcome.Missing);
        if (student.IsDeleted == deleted) return new(StudentOutcome.Unchanged, id);
        if (student.UpdatedAt != expectedUpdatedAt) return new(StudentOutcome.Conflict, id);
        if (!deleted)
        {
            var errors = new Dictionary<string, string>();
            if (await store.CodeExistsAsync(student.StudentId, id, cancellationToken)) errors["Code"] = "Mã sinh viên đã được sử dụng bởi hồ sơ khác; chưa thể khôi phục.";
            if (!await store.DepartmentExistsAsync(student.DepartmentId, true, cancellationToken)) errors["DepartmentId"] = "Khoa không khả dụng; chưa thể khôi phục.";
            if (student.UserId != null && !await store.CanLinkAsync(student.UserId, id, cancellationToken)) errors["UserId"] = "Tài khoản không khả dụng hoặc đã liên kết hồ sơ khác; chưa thể khôi phục.";
            if (errors.Count > 0) return new(StudentOutcome.Invalid, id, errors);
        }
        student.IsDeleted = deleted; student.UpdatedAt = NextVersion(student.UpdatedAt);
        return new(await store.SaveAsync(student, expectedUpdatedAt, cancellationToken) ? StudentOutcome.Saved : StudentOutcome.Conflict, id);
    }

    public async Task<IReadOnlyDictionary<string,string>> ValidateCreateAsync(CreateStudentCommand command, CancellationToken cancellationToken=default)
    {
        var errors = await Validate(command.Data, null, cancellationToken);
        var code = command.Code?.Trim() ?? string.Empty;
        if (code.Length is < 1 or > 64) errors["Code"] = "Mã sinh viên phải có từ 1 đến 64 ký tự.";
        else if (await store.CodeExistsAsync(code, null, cancellationToken)) errors["Code"] = "Mã sinh viên đã được sử dụng, kể cả hồ sơ đã xóa mềm.";
        return errors;
    }
    private async Task<Dictionary<string, string>> Validate(StudentWriteData data, Student? current, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();
        if (data.DateOfBirth is null || data.DateOfBirth.Value == default || data.DateOfBirth.Value.Date > DateTime.Today)
            errors["DateOfBirth"] = "Ngày sinh bắt buộc và không được sau ngày hiện tại.";
        if (data.EnrollmentDate is null || data.EnrollmentDate.Value == default ||
            (data.DateOfBirth.HasValue && data.EnrollmentDate.Value.Date < data.DateOfBirth.Value.Date))
            errors["EnrollmentDate"] = "Ngày nhập học bắt buộc và không được trước ngày sinh.";
        if (string.IsNullOrWhiteSpace(data.Address) || (data.Address != current?.Address && data.Address.Trim().Length > 1000))
            errors["Address"] = "Địa chỉ bắt buộc, tối đa 1000 ký tự khi tạo hoặc thay đổi.";
        if (data.DepartmentId is null || data.DepartmentId == Guid.Empty || !await store.DepartmentExistsAsync(data.DepartmentId.Value,
                current?.DepartmentId != data.DepartmentId, cancellationToken))
            errors["DepartmentId"] = "Vui lòng chọn khoa tồn tại và còn khả dụng.";
        var userId = OptionalUser(data.UserId);
        if (current?.UserId != null && userId != current.UserId) errors["UserId"] = "Không được chuyển hoặc tách tài khoản đã liên kết.";
        else if (userId?.Length > 450 || (userId != null && current?.UserId != userId && !await store.CanLinkAsync(userId, current?.Id, cancellationToken)))
            errors["UserId"] = "Tài khoản phải hoạt động, có role Student và chưa liên kết hồ sơ khác (kể cả đã xóa).";
        return errors;
    }

    private static string? OptionalUser(string? userId) => string.IsNullOrWhiteSpace(userId) ? null : userId.Trim();
    private static DateTime NextVersion(DateTime? current)
    {
        var now = DateTime.UtcNow;
        return now == current ? now.AddTicks(1) : now;
    }
}
