using SIMS.Application.Academics;
using SIMS.Application.Common;
using SIMS.Domain.Entities;

namespace SIMS.Application.Workflows;

public sealed class AcademicWorkflowService(IWorkflowStore store, IAcademicTransactions transactions, GradePolicy policy) : IAcademicWorkflowService
{
    public Task<EnrollmentPage> ListAsync(WorkflowActor actor, EnrollmentQuery query, CancellationToken ct = default) => store.ListAsync(actor, query, ct);
    public Task<EnrollmentRow?> DetailsAsync(WorkflowActor actor, Guid id, CancellationToken ct = default) => store.DetailsAsync(actor, id, ct);
    public Task<RegistrationPage> EligibleAsync(string userId, Guid? semesterId, string? search, int page = 1, CancellationToken ct = default, Guid? departmentId = null, bool onlyEligible = false) => store.EligibleAsync(userId, semesterId, search, page, ct, departmentId, onlyEligible);
    public Task<IReadOnlyList<AuditEntry>> HistoryAsync(WorkflowActor actor, Guid id, CancellationToken ct = default) => store.HistoryAsync(actor, id, ct);
    public Task<IReadOnlyList<SIMS.Application.Courses.AcademicReference>> ReferencesAsync(WorkflowActor actor, string kind, string? search, Guid? currentId = null, CancellationToken ct = default) => store.ReferencesAsync(actor, kind, search, currentId, ct);
    public async Task<AcademicResult> RegisterAsync(WorkflowActor actor, Guid? studentId, Guid courseId, Guid semesterId, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        if (actor.Role is not ("Student" or "Administrator") || !await store.AuthorizedAsync(actor, ct)) return Denied();
        if (actor.Role == "Student") studentId = await store.StudentForUserAsync(actor.UserId, ct);
        if (studentId is null) return Invalid("StudentId", "Hồ sơ sinh viên không khả dụng hoặc không duy nhất.");
        var student = await store.StudentAsync(studentId.Value, ct); var course = await store.CourseAsync(courseId, ct); var semester = await store.SemesterAsync(semesterId, ct);
        if (student is null || student.IsDeleted || student.Department == null || student.Department.IsDeleted) return Invalid("StudentId", "Sinh viên hoặc khoa không khả dụng.");
        if (course is null || course.IsDeleted || course.Department == null || course.Department.IsDeleted) return Invalid("CourseId", "Môn hoặc khoa không khả dụng.");
        if (semester is null || semester.IsDeleted || !semester.IsActive) return Invalid("SemesterId", "Học kỳ không cho phép đăng ký.");
        if (course.PrerequisiteCourseId.HasValue && !policy.AllowWrites) return Invalid("CourseId", "Chưa bật chính sách đạt tiên quyết cho môi trường này.");
        if (course.PrerequisiteCourseId.HasValue && !await store.PrerequisitePassedAsync(student.Id, course.PrerequisiteCourseId.Value, semester.StartDate, policy.PassMark, ct))
            return Invalid("CourseId", $"Chưa hoàn thành môn tiên quyết ở kỳ trước với điểm từ {policy.PassMark}.");
        var matches = await store.MatchesAsync(student.Id, courseId, semesterId, ct);
        if (matches.Count > 1) return Invalid("CourseId", "Có nhiều bản ghi đăng ký trùng; cần quản trị kiểm tra, không tự gộp.");
        if (matches.Count == 1 && (!matches[0].IsDeleted || matches[0].Grade.HasValue)) return Invalid("CourseId", "Đã đăng ký hoặc đã có kết quả; không tạo lại hay ghi đè.");
        var row = matches.SingleOrDefault() ?? new Enrollment { Id = Guid.NewGuid(), StudentId = student.Id, CourseId = courseId, SemesterId = semesterId, CreatedAt = DateTime.UtcNow };
        var expected = row.UpdatedAt; row.IsDeleted = false; row.EnrollmentDate = DateTime.UtcNow; row.UpdatedAt = AcademicValidation.NextVersion(expected);
        if (!await store.SaveAsync(row, matches.Count == 0, expected, row.Grade, matches.Count == 0 ? "Enroll" : "ReEnroll", actor.UserId, ct)) return new(AcademicOutcome.Conflict);
        await tx.CommitAsync(ct); return new(AcademicOutcome.Saved, row.Id);
    }
    public async Task<AcademicResult> CancelAsync(WorkflowActor actor, Guid id, DateTime? expected, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct); if (!await store.AuthorizedAsync(actor, ct)) return Denied();
        var row = await store.EnrollmentAsync(id, ct); if (row is null) return new(AcademicOutcome.Missing);
        if (actor.Role == "Student" && await store.StudentForUserAsync(actor.UserId, ct) != row.StudentId) return new(AcademicOutcome.Missing);
        if (actor.Role is not ("Student" or "Administrator")) return Denied();
        if (row.IsDeleted) return new(AcademicOutcome.Unchanged, id);
        if (row.UpdatedAt != expected) return new(AcademicOutcome.Conflict, id);
        var semester = await store.SemesterAsync(row.SemesterId, ct);
        if (semester is null || semester.IsDeleted || !semester.IsActive || row.Grade.HasValue) return Invalid("", "Chỉ hủy đăng ký chưa có điểm trong học kỳ đang hoạt động.");
        row.IsDeleted = true; row.UpdatedAt = AcademicValidation.NextVersion(expected);
        if (!await store.SaveAsync(row, false, expected, row.Grade, "CancelEnrollment", actor.UserId, ct)) return new(AcademicOutcome.Conflict, id);
        await tx.CommitAsync(ct); return new(AcademicOutcome.Saved, id);
    }
    public async Task<AcademicResult> GradeAsync(WorkflowActor actor, Guid id, decimal? grade, DateTime? expected, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct); if (!await store.AuthorizedAsync(actor, ct) || actor.Role is not ("Administrator" or "Faculty")) return Denied();
        var row = await store.EnrollmentAsync(id, ct); if (row is null) return new(AcademicOutcome.Missing);
        if (actor.Role == "Faculty" && !await store.FacultyOwnsAsync(actor.UserId, row.CourseId, ct)) return new(AcademicOutcome.Missing);
        if (row.IsDeleted || row.UpdatedAt != expected) return new(AcademicOutcome.Conflict, id);
        var semester = await store.SemesterAsync(row.SemesterId, ct); var student = await store.StudentAsync(row.StudentId, ct); var course = await store.CourseAsync(row.CourseId, ct);
        if (semester is null || semester.IsDeleted || !semester.IsActive || student is null || student.IsDeleted || course is null || course.IsDeleted ||
            student.Department == null || student.Department.IsDeleted || course.Department == null || course.Department.IsDeleted)
            return Invalid("", "Bản ghi, khoa hoặc học kỳ không cho phép sửa điểm.");
        var old = row.Grade; if (grade.HasValue && old == (double)grade.Value) return new(AcademicOutcome.Unchanged, id);
        if (!policy.AllowWrites) return Invalid("Grade", "Chính sách điểm chưa được xác nhận/bật cho môi trường này.");
        if (grade is null || !policy.Accepts(grade.Value)) return Invalid("Grade", $"Điểm từ {policy.Minimum} đến {policy.Maximum}, tối đa {policy.DecimalPlaces} chữ số thập phân; không tự làm tròn.");
        row.Grade = (double)grade.Value; row.UpdatedAt = AcademicValidation.NextVersion(expected);
        if (!await store.SaveAsync(row, false, expected, old, "SetGrade", actor.UserId, ct)) return new(AcademicOutcome.Conflict, id);
        await tx.CommitAsync(ct); return new(AcademicOutcome.Saved, id);
    }
    private static AcademicResult Invalid(string key, string error) => new(AcademicOutcome.Invalid, Errors: new Dictionary<string, string> { { key, error } });
    private static AcademicResult Denied() => new(AcademicOutcome.Invalid, Errors: new Dictionary<string, string> { { "", "Không có quyền thực hiện thao tác." } });
}
