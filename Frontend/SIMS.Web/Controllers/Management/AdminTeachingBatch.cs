using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Courses;
using SIMS.Application.Academics;
using SIMS.Web.Models.Academics;

namespace SIMS.Web.Controllers;

public sealed partial class AdminCoursesController
{
    [HttpGet("Assignments")]
    public Task<IActionResult> Assignments(string? search, Guid? departmentId, int page = 1, CancellationToken ct = default) => Render(async () =>
    {
        if (!ModelState.IsValid) return BadRequest(); var query = new CourseQuery(Search: search, DepartmentId: departmentId, Page: page, PageSize: 50);
        return View("Assignments", new TeachingBatchPage(await courses.GetListAsync(query, ct), query, await courses.GetDepartmentsAsync(ct), await courses.ReferencesAsync("faculty", null, ct: ct)));
    });
    [HttpPost("Assignments")]
    public Task<IActionResult> Assignments(TeachingBatchForm model, [FromServices] ITeachingBatchService batches, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid || !model.Confirm || model.Items.Count > 50 || (!model.Clear && !model.FacultyId.HasValue) || (model.Clear && model.FacultyId.HasValue)) return Notice(400, "Chưa thể phân công", "Chọn giảng viên hoặc gỡ phân công, chọn môn và xác nhận. Không chọn đồng thời giảng viên và gỡ phân công.");
        var items = new List<TeachingBatchItem>();
        foreach (var item in model.Items.Where(i => i.Selected))
        {
            DateTime? version = null;
            if (!string.IsNullOrEmpty(item.ExpectedUpdatedAt))
            {
                if (!DateTime.TryParseExact(item.ExpectedUpdatedAt, "O", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed)) return BadRequest();
                version = parsed;
            }
            items.Add(new(item.CourseId, version));
        }
        AcademicResult result;
        try { result = await batches.AssignAsync(CurrentUserId, items, model.Clear ? null : model.FacultyId, model.ReplaceExisting, ct); }
        catch (TeachingBatchException error) { result = error.Result; }
        if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged) { TempData["ManagementSuccess"] = result.Outcome == AcademicOutcome.Saved ? "Đã cập nhật phân công trong cùng giao dịch. Đăng ký và điểm được giữ nguyên." : "Phân công đã phù hợp; không có thay đổi mới."; return RedirectToAction(nameof(Assignments)); }
        return Notice(409, "Chưa lưu phân công", string.Join(" ", result.Errors?.Values ?? new[] { "Môn, giảng viên hoặc phiên bản đã thay đổi. Tải lại danh sách trước khi tiếp tục." }));
    });
}
