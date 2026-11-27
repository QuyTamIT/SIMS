using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Transfers;
using SIMS.Application.Workflows;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

[Authorize, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AcademicWorkspaceController(IWorkQueueQueries queue, IWorkflowReports reports, UserManager<AppUser> users, ILogger<AcademicWorkspaceController> logger) : DashboardControllerBase(users, logger)
{
    private bool Allowed(string role) => (role is "Administrator" or "Faculty" or "Student") && User.IsInRole(role);
    [HttpGet("WorkQueue/{role}")]
    public Task<IActionResult> WorkQueue(string role, CancellationToken ct) => !Allowed(role) ? Task.FromResult<IActionResult>(Forbid()) : RenderDashboard(role, () => queue.GetAsync(new(CurrentUserId, role), ct), "~/Views/Workflows/WorkQueue.cshtml", ManagementSection.WorkQueue);
    [HttpGet("Reports/{role}/Grades")]
    public async Task<IActionResult> Export(string role, [FromQuery] EnrollmentQuery query, string format = "xlsx", CancellationToken ct = default)
    {
        if (!Allowed(role)) return Forbid(); if (!ModelState.IsValid || format is not ("csv" or "xlsx")) return BadRequest();
        try
        {
            var table = await reports.GradesAsync(new(CurrentUserId, role), query, ct);
            return format == "xlsx" ? File(AcademicWorkbook.Write(table), AcademicWorkbook.ContentType, "sims-grades.xlsx") : File(AcademicCsv.Write(new[]{table.Headers}.Concat(table.Rows)), "text/csv; charset=utf-8", "sims-grades.csv");
        }
        catch (SIMS.Application.Common.ManagementInputException) { return BadRequest("Bộ lọc không hợp lệ hoặc báo cáo vượt 5.000 dòng. Thu hẹp bộ lọc và thử lại."); }
    }
}
