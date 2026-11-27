using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Academics;
using SIMS.Application.Workflows;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Models.Workflows;

namespace SIMS.Web.Controllers;

[AutoValidateAntiforgeryToken]
public abstract class WorkflowGradesControllerBase(IAcademicWorkflowService workflows, GradePolicy policy, UserManager<AppUser> users, ILogger logger, string role, ManagementSection section)
    : DashboardControllerBase(users, logger)
{
    private WorkflowActor Actor => new(CurrentUserId, role);
    private string Root => ManagementNavigation.Path(section);
    [HttpGet("Batch")]
    public Task<IActionResult> Batch(Guid? courseId, Guid? semesterId, int page = 1, CancellationToken ct = default) => RenderDashboard(role, async () =>
    {
        var data = await workflows.ListAsync(Actor, new(CourseId: courseId, SemesterId: semesterId, Page: page, PageSize: 50), ct);
        return new GradeBatchForm { CourseId = courseId ?? Guid.Empty, SemesterId = semesterId ?? Guid.Empty, Data = data, Policy = policy,
            Items = courseId.HasValue && semesterId.HasValue ? data.Page.Rows.Select(r => new GradeBatchLine { EnrollmentId = r.Id, ExpectedUpdatedAt = r.UpdatedAt?.ToString("O") }).ToList() : [] };
    }, "~/Views/Workflows/GradeBatch.cshtml", section);

    [HttpPost("Batch")]
    public Task<IActionResult> Batch(GradeBatchForm model, [FromServices] IGradeBatchService batches, CancellationToken ct) => RenderDashboard(role, async () =>
    {
        if (!model.Confirm) ModelState.AddModelError("Confirm", "Xác nhận thay đổi điểm trước khi lưu.");
        var items = new List<GradeBatchItem>();
        if (model.Items.Count is < 1 or > 50) ModelState.AddModelError("", "Chọn từ 1 đến 50 đăng ký.");
        for (var index = 0; index < model.Items.Count; index++)
        {
            var item = model.Items[index]; decimal? grade = null;
            if (!string.IsNullOrWhiteSpace(item.Grade))
            {
                if (decimal.TryParse(item.Grade, System.Globalization.NumberStyles.AllowDecimalPoint | System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out var parsedGrade)) grade = parsedGrade;
                else ModelState.AddModelError($"Items[{index}].Grade", "Điểm dùng dấu chấm thập phân; không dùng dấu phẩy, phân cách hàng nghìn hoặc số mũ.");
            }
            DateTime? version = null;
            if (!string.IsNullOrEmpty(item.ExpectedUpdatedAt))
            {
                if (DateTime.TryParseExact(item.ExpectedUpdatedAt, "O", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed)) version = parsed;
                else ModelState.AddModelError("", "Phiên bản đăng ký không hợp lệ.");
            }
            items.Add(new(item.EnrollmentId, grade, version));
        }
        if (ModelState.IsValid)
        {
            AcademicResult result;
            try { result = await batches.SaveAsync(Actor, model.CourseId, model.SemesterId, items, ct); }
            catch (GradeBatchException error) { result = error.Result; }
            if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged)
            {
                TempData["ManagementSuccess"] = result.Outcome == AcademicOutcome.Saved ? "Đã lưu điểm trong cùng giao dịch; không tính lại GPA/CPA." : "Không có điểm mới được thay đổi.";
                ViewData["BatchFinished"] = true;
            }
            else
            {
                Response.StatusCode = result.Outcome == AcademicOutcome.Invalid ? 400 : 409;
                ModelState.AddModelError("", "Chưa lưu danh sách. Kiểm tra dữ liệu và tải lại nếu phân công hoặc đăng ký đã thay đổi.");
                if (result.Errors != null) foreach (var (key, message) in result.Errors) ModelState.AddModelError(key, message);
                if (result.Outcome != AcademicOutcome.Invalid) ViewData["BatchFinished"] = true;
            }
        }
        // Never reflect tampered identifiers or names from a POST back as authorized rows.
        model.Data = await workflows.ListAsync(Actor, new(CourseId: model.CourseId, SemesterId: model.SemesterId, PageSize: 50), ct);
        var visible = new List<EnrollmentRow>();
        foreach (var item in model.Items.Take(50))
        {
            var row = await workflows.DetailsAsync(Actor, item.EnrollmentId, ct);
            if (row != null && row.CourseId == model.CourseId && row.SemesterId == model.SemesterId) visible.Add(row);
        }
        model.Data = model.Data with { Page = new(visible, visible.Count, 1, 50) }; model.Policy = policy;
        return model;
    }, "~/Views/Workflows/GradeBatch.cshtml", section, validateQuery: false);
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] EnrollmentQuery query, CancellationToken ct) { ViewData["WorkflowMode"] = "grades"; return RenderDashboard(role, () => workflows.ListAsync(Actor, query, ct), "~/Views/Workflows/Index.cshtml", section); }
    [HttpGet("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, CancellationToken ct) => RenderDashboard(role, async () =>
    {
        var row = await workflows.DetailsAsync(Actor, id, ct); if (row is null) return null;
        return new GradeForm { Row = row, Policy = policy, ExpectedUpdatedAt = row.UpdatedAt?.ToString("O"), History = await workflows.HistoryAsync(Actor, id, ct) };
    }, "~/Views/Workflows/Grade.cshtml", section);
    [HttpPost("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, GradeForm model, CancellationToken ct) => RenderDashboard(role, async () =>
    {
        var row = await workflows.DetailsAsync(Actor, id, ct); if (row is null) return null;
        DateTime? version = null; if (!string.IsNullOrEmpty(model.ExpectedUpdatedAt))
        {
            if (DateTime.TryParseExact(model.ExpectedUpdatedAt, "O", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed)) version = parsed;
            else ModelState.AddModelError("ExpectedUpdatedAt", "Phiên bản không hợp lệ.");
        }
        if (ModelState.IsValid)
        {
            var result = await workflows.GradeAsync(Actor, id, model.Grade, version, ct);
            if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged) { TempData["ManagementSuccess"] = "Đã xử lý điểm; GPA/CPA không thay đổi."; ViewData["GradeSaved"] = true; }
            else { if (result.Outcome == AcademicOutcome.Missing) return null; if (result.Outcome == AcademicOutcome.Conflict) { Response.StatusCode = 409; ModelState.AddModelError("", "Điểm đã thay đổi ở phiên khác; tải lại trước khi tiếp tục."); ViewData["ReloadManagement"] = Root + "/" + id + "/Edit"; } if (result.Errors != null) foreach (var (key, error) in result.Errors) ModelState.AddModelError(key, error); }
        }
        model.Row = (await workflows.DetailsAsync(Actor, id, ct))!; model.Policy = policy; model.History = await workflows.HistoryAsync(Actor, id, ct); return model;
    }, "~/Views/Workflows/Grade.cshtml", section, validateQuery: false);
}
