using SIMS.Application.Academics;

namespace SIMS.Application.Courses;

public sealed class TeachingAssignmentService(ICourseStore store, IAcademicTransactions transactions) : ITeachingAssignmentService
{
    public async Task<AcademicResult> AssignAsync(Guid courseId, Guid? facultyId, DateTime? expected, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        var course = await store.FindAsync(courseId, ct);
        if (course is null) return new(AcademicOutcome.Missing);
        if (course.UpdatedAt != expected) return new(AcademicOutcome.Conflict, courseId);
        if (course.AssignedFacultyId == facultyId) return new(AcademicOutcome.Unchanged, courseId);
        // Clearing a legacy/deleted Course assignment is allowed; assigning requires all live prerequisites.
        if (facultyId.HasValue)
        {
            if (course.IsDeleted) return new(AcademicOutcome.Conflict, courseId);
            if (!await store.DepartmentExistsAsync(course.DepartmentId, true, ct) || !await store.FacultyAvailableAsync(facultyId.Value, ct))
                return new(AcademicOutcome.Invalid, courseId, new Dictionary<string, string> { { "AssignedFacultyId", "Khoa hoặc giảng viên không khả dụng. Kiểm tra hồ sơ, tài khoản và Faculty role nếu đã liên kết." } });
        }
        course.AssignedFacultyId = facultyId; course.UpdatedAt = AcademicValidation.NextVersion(course.UpdatedAt);
        if (!await store.SaveAsync(course, false, expected, CourseWriteKind.Assignment, ct)) return new(AcademicOutcome.Conflict, courseId);
        await tx.CommitAsync(ct); return new(AcademicOutcome.Saved, courseId);
    }
}
