using SIMS.Application.Academics;
using SIMS.Application.Workflows;

namespace SIMS.Application.Courses;

public sealed record TeachingBatchItem(Guid CourseId, DateTime? ExpectedUpdatedAt);
public sealed class TeachingBatchException(AcademicResult result) : Exception("The teaching assignment batch must roll back.")
{
    public AcademicResult Result { get; } = result;
}
public interface ITeachingBatchService
{
    Task<AcademicResult> AssignAsync(string actor, IReadOnlyList<TeachingBatchItem> items, Guid? facultyId, bool replaceExisting, CancellationToken ct = default);
}
public sealed class TeachingBatchService(ICourseStore courses, ITeachingAssignmentService assignments, IAcademicTransactions transactions, IWorkflowStore access) : ITeachingBatchService
{
    public async Task<AcademicResult> AssignAsync(string actor, IReadOnlyList<TeachingBatchItem> items, Guid? facultyId, bool replaceExisting, CancellationToken ct = default)
    {
        if (items.Count is < 1 or > 50 || items.Select(i => i.CourseId).Distinct().Count() != items.Count || items.Any(i => i.CourseId == Guid.Empty) || facultyId == Guid.Empty) return Invalid("Chọn từ 1 đến 50 môn khác nhau và giảng viên hợp lệ.");
        await using var tx = await transactions.BeginAsync(ct);
        if (!await access.AuthorizedAsync(new(actor, "Administrator"), ct)) return new(AcademicOutcome.Missing);
        if (facultyId.HasValue && !await courses.FacultyAvailableAsync(facultyId.Value, ct)) return Invalid("Giảng viên không còn khả dụng.");
        foreach (var item in items)
        {
            var course = await courses.FindAsync(item.CourseId, ct);
            if (course == null) return new(AcademicOutcome.Missing);
            if (course.IsDeleted || course.UpdatedAt != item.ExpectedUpdatedAt) return new(AcademicOutcome.Conflict);
            if (course.AssignedFacultyId.HasValue && course.AssignedFacultyId != facultyId && !replaceExisting) return Invalid("Có môn đã được phân công. Chỉ bật thay thế/gỡ phân công hiện có khi đã kiểm tra.");
            if (facultyId.HasValue && !await courses.DepartmentExistsAsync(course.DepartmentId, true, ct)) return Invalid("Khoa của môn không còn khả dụng.");
        }
        var changed = false;
        foreach (var item in items)
        {
            var result = await assignments.AssignAsync(item.CourseId, facultyId, item.ExpectedUpdatedAt, ct);
            if (result.Outcome is not (AcademicOutcome.Saved or AcademicOutcome.Unchanged)) throw new TeachingBatchException(result);
            changed |= result.Outcome == AcademicOutcome.Saved;
        }
        await tx.CommitAsync(ct); return new(changed ? AcademicOutcome.Saved : AcademicOutcome.Unchanged);
    }
    private static AcademicResult Invalid(string message) => new(AcademicOutcome.Invalid, Errors: new Dictionary<string,string> { [""] = message });
}
