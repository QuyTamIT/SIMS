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

[Authorize(Roles = DashboardRoutes.Student), AutoValidateAntiforgeryToken, Route("Student")]
public sealed class StudentEnrollmentsController(IAcademicWorkflowService workflows, UserManager<AppUser> users, ILogger<StudentEnrollmentsController> logger) : DashboardControllerBase(users, logger)
{
    private WorkflowActor Actor => new(CurrentUserId, DashboardRoutes.Student);
    [HttpGet("Enrollments")]
    public Task<IActionResult> Index([FromQuery] EnrollmentQuery query, CancellationToken ct) { ViewData["WorkflowMode"] = "enrollments"; return RenderDashboard(DashboardRoutes.Student, () => workflows.ListAsync(Actor, query, ct), "~/Views/Workflows/Index.cshtml", ManagementSection.StudentEnrollments); }
    [HttpGet("Registration")]
    public Task<IActionResult> Registration(Guid? semesterId, string? search, int page = 1, CancellationToken ct = default, Guid? departmentId = null, bool onlyEligible = false) => RenderDashboard(DashboardRoutes.Student, () => workflows.EligibleAsync(CurrentUserId, semesterId, search, page, ct, departmentId, onlyEligible), "~/Views/Workflows/Eligible.cshtml", ManagementSection.Registration);
    [HttpPost("Registration")]
    public async Task<IActionResult> Register(RegistrationForm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(); var result = await workflows.RegisterAsync(Actor, null, model.CourseId!.Value, model.SemesterId!.Value, ct);
        TempData["WorkflowMessage"] = result.Outcome == AcademicOutcome.Saved ? "Đã đăng ký môn học." : string.Join(" ", result.Errors?.Values ?? new[] { "Đăng ký đã thay đổi; hãy tải lại." });
        return LocalRedirect("/Student/Registration" + QueryString.Create("semesterId", model.SemesterId!.Value.ToString()));
    }
    [HttpGet("Enrollments/{id:guid}/Cancel")]
    public Task<IActionResult> Cancel([FromRoute] Guid id, CancellationToken ct) => RenderDashboard(DashboardRoutes.Student, async () =>
    {
        var row = await workflows.DetailsAsync(Actor, id, ct); return row is null ? null : new AcademicConfirmation("Hủy đăng ký", row.CourseCode, "Chỉ hủy bản ghi chưa có điểm; học vụ được giữ nguyên.", row.Grade.HasValue || !row.SemesterActive ? "Không đủ điều kiện hủy." : null, row.UpdatedAt?.ToString("O"), "/Student/Enrollments");
    }, "~/Views/Shared/AcademicConfirm.cshtml", ManagementSection.StudentEnrollments);
    [HttpPost("Enrollments/{id:guid}/Cancel")]
    public async Task<IActionResult> Cancel([FromRoute] Guid id, ManagementStateRequest model, CancellationToken ct)
    {
        DateTime? version = null; if (!string.IsNullOrEmpty(model.ExpectedUpdatedAt)) { if (!DateTime.TryParseExact(model.ExpectedUpdatedAt, "O", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed)) return BadRequest(); version = parsed; }
        if (!ModelState.IsValid) return BadRequest(); var result = await workflows.CancelAsync(Actor, id, version, ct); if (result.Outcome == AcademicOutcome.Missing) return NotFound(); if (result.Outcome == AcademicOutcome.Conflict) return Conflict();
        TempData["WorkflowMessage"] = result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged ? "Đã xử lý hủy đăng ký." : string.Join(" ", result.Errors?.Values ?? Array.Empty<string>()); return LocalRedirect("/Student/Enrollments");
    }
}
