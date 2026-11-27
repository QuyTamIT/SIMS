using Microsoft.EntityFrameworkCore;
using SIMS.Application.Common;
using SIMS.Application.Workflows;
using SIMS.Persistence.Common;

namespace SIMS.Persistence.Workflows;

public sealed partial class WorkflowStore
{
    public async Task<RegistrationPage> EligibleAsync(string userId, Guid? semesterId, string? search, int page = 1, CancellationToken ct = default, Guid? departmentId = null, bool onlyEligible = false)
    {
        if (search?.Length > 128 || departmentId == Guid.Empty) throw new ManagementInputException("Từ khóa tối đa 128 ký tự; chọn khoa hợp lệ.");
        var actor = new WorkflowActor(userId, "Student"); if (!await AuthorizedAsync(actor, ct)) throw new ManagementInputException("Tài khoản không khả dụng.");
        var student = await StudentForUserAsync(userId, ct);
        var terms = await db.Semesters.AsNoTracking().Where(s => !s.IsDeleted && s.IsActive).OrderByDescending(s => s.StartDate).ThenBy(s => s.Id).Select(s => new WorkflowOption(s.Id, s.Name)).ToListAsync(ct);
        semesterId ??= terms.FirstOrDefault()?.Id;
        var term = semesterId.HasValue ? await SemesterAsync(semesterId.Value, ct) : null;
        if (student is null || term is null || term.IsDeleted || !term.IsActive) return new(new PageResult<EligibleCourse>(Array.Empty<EligibleCourse>(), 0, 1, 20), terms, semesterId, search, student is null ? "Hồ sơ sinh viên không khả dụng hoặc không duy nhất." : "Chưa có học kỳ đang hoạt động phù hợp.");
        var threshold = (double)policy.PassMark; var before = term.StartDate.Date; var key = student.Value;
        var courses = db.Courses.AsNoTracking().Where(c => !c.IsDeleted && c.Department != null && !c.Department.IsDeleted);
        var departments = await db.Departments.AsNoTracking().Where(d => courses.Any(c => c.DepartmentId == d.Id)).OrderBy(d => d.Name).ThenBy(d => d.Id).Select(d => new WorkflowOption(d.Id, d.Name)).ToListAsync(ct);
        if (departmentId.HasValue) courses = courses.Where(c => c.DepartmentId == departmentId);
        var text = search?.Trim(); if (!string.IsNullOrEmpty(text)) courses = courses.Where(c => c.Code.Contains(text) || c.Title.Contains(text));
        var data = from c in courses
                   join f in db.Faculties.AsNoTracking() on c.AssignedFacultyId equals f.Id into faculties
                   from f in faculties.DefaultIfEmpty()
                   join u in db.Users.AsNoTracking() on (f == null ? null : f.UserId) equals u.Id into users
                   from u in users.DefaultIfEmpty()
                   select new
                   {
                       c.Id,
                       c.Code,
                       c.Title,
                       c.Credits,
                       c.PrerequisiteCourseId,
                       Department = c.Department!.Name,
                       Faculty = u == null || !u.IsActive || f == null || f.IsDeleted ? null : u.FirstName + " " + u.LastName,
                       Duplicate = db.Enrollments.Count(e => e.StudentId == key && e.CourseId == c.Id && e.SemesterId == semesterId),
                       Existing = db.Enrollments.Any(e => e.StudentId == key && e.CourseId == c.Id && e.SemesterId == semesterId && (!e.IsDeleted || e.Grade.HasValue)),
                       Passed = c.PrerequisiteCourseId == null || db.Enrollments.Any(e => e.StudentId == key && e.CourseId == c.PrerequisiteCourseId && !e.IsDeleted && e.Grade >= threshold && e.Semester != null && !e.Semester.IsDeleted && e.Semester.EndDate.Date < before && e.Semester.StartDate <= e.Semester.EndDate)
                   };
        var enabled = policy.AllowWrites;
        if (onlyEligible) data = data.Where(c => c.Duplicate <= 1 && !c.Existing && (enabled || c.PrerequisiteCourseId == null) && c.Passed);
        var rows = data.OrderBy(c => c.Code).ThenBy(c => c.Id).Select(c => new EligibleCourse(c.Id, c.Code, c.Title, c.Credits, c.Department, c.Faculty, c.Duplicate > 1 ? "Bản ghi trùng cần quản trị kiểm tra" : c.Existing ? "Đã đăng ký hoặc có kết quả" : !enabled && c.PrerequisiteCourseId != null ? "Chưa bật chính sách tiên quyết" : !c.Passed ? "Chưa đạt tiên quyết ở học kỳ trước" : null));
        return new(await QueryPaging.ReadAsync(rows, Math.Max(1, page), 20, ct), terms, semesterId, search, null) { Departments = departments, DepartmentId = departmentId, OnlyEligible = onlyEligible };
    }
}
