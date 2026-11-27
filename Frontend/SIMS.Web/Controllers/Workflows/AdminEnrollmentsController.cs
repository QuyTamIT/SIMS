using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Academics;
using SIMS.Application.Workflows;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Models.Academics;
using SIMS.Web.Models.Workflows;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Administrator), AutoValidateAntiforgeryToken, Route("Admin/Enrollments")]
public sealed class AdminEnrollmentsController(IAcademicWorkflowService workflows, UserManager<AppUser> users, ILogger<AdminEnrollmentsController> logger)
    : AdminAcademicControllerBase(users, logger, ManagementSection.Enrollments)
{
    private WorkflowActor Actor => new(CurrentUserId, "Administrator");
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] EnrollmentQuery query, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid) return Notice(400, "Bộ lọc không hợp lệ", "Kiểm tra lại bộ lọc."); ViewData["WorkflowMode"] = "enrollments"; return View("~/Views/Workflows/Index.cshtml", await workflows.ListAsync(Actor, query, ct));
    });
    [HttpGet("References")]
    public Task<IActionResult> References(string kind, string? query, Guid? currentId, CancellationToken ct) => Render(async () => Json(await workflows.ReferencesAsync(Actor, kind, query, currentId, ct)));
    [HttpGet("Create")]
    public Task<IActionResult> Create(CancellationToken ct) => Render(async () => { var model = new RegistrationForm(); await Options(model, ct); return View("~/Views/Workflows/Register.cshtml", model); });
    [HttpPost("Create")]
    public Task<IActionResult> Create(RegistrationForm model, CancellationToken ct) => Render(async () =>
    {
        if (model.StudentId is null) ModelState.AddModelError("StudentId", "Chọn sinh viên.");
        if (ModelState.IsValid) { var result = await workflows.RegisterAsync(Actor, model.StudentId, model.CourseId!.Value, model.SemesterId!.Value, ct); if (result.Outcome == AcademicOutcome.Saved) return Saved(result, null); Errors(result); }
        await Options(model, ct); return View("~/Views/Workflows/Register.cshtml", model);
    });
    private async Task Options(RegistrationForm m, CancellationToken ct) { m.Students = await workflows.ReferencesAsync(Actor, "students", null, m.StudentId, ct); m.Courses = await workflows.ReferencesAsync(Actor, "courses", null, m.CourseId, ct); m.Semesters = await workflows.ReferencesAsync(Actor, "semesters", null, m.SemesterId, ct); }
    [HttpGet("{id:guid}/Cancel")]
    public Task<IActionResult> Cancel([FromRoute] Guid id, CancellationToken ct) => Render(async () =>
    {
        var row = await workflows.DetailsAsync(Actor, id, ct); return row is null ? Missing() : View("~/Views/Shared/AcademicConfirm.cshtml", new AcademicConfirmation("Hủy đăng ký", row.StudentCode + " · " + row.CourseCode, "Bản ghi được xóa mềm và lưu audit, không xóa điểm/học vụ.", row.Grade.HasValue || !row.SemesterActive ? "Chỉ hủy bản ghi chưa có điểm ở kỳ hoạt động." : null, row.UpdatedAt?.ToString("O"), "/Admin/Enrollments"));
    });
    [HttpPost("{id:guid}/Cancel")]
    public Task<IActionResult> Cancel([FromRoute] Guid id, ManagementStateRequest model, CancellationToken ct) => Render(async () =>
    {
        var version = Version(model.ExpectedUpdatedAt); if (!ModelState.IsValid) return Notice(400, "Yêu cầu không hợp lệ", "Tải lại trang xác nhận."); var result = await workflows.CancelAsync(Actor, id, version, ct);
        if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged) return Saved(result, null); if (result.Outcome == AcademicOutcome.Missing) return Missing(); if (result.Outcome == AcademicOutcome.Conflict) return ConflictNotice(); Errors(result); return Notice(409, "Chưa thể hủy", string.Join(" ", result.Errors?.Values ?? Array.Empty<string>()));
    });
}
