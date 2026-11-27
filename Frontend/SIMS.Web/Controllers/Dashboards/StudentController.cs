using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Web.Security;
using SIMS.Application.Dashboards;
using Microsoft.AspNetCore.Identity;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Student)]
[Route("Student")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentController(IDashboardQueries queries, IAdminStudentDashboardQueries analytics,
    UserManager<AppUser> users, ILogger<StudentController> logger)
    : DashboardControllerBase(users, logger)
{
    [HttpGet("Dashboard")]
    public Task<IActionResult> Dashboard(CancellationToken cancellationToken)
        => RenderDashboard(DashboardRoutes.Student, async () =>
        {
            var data = await queries.GetStudentAsync(CurrentUserId, cancellationToken);
            var gpa = data.State == ProfileState.Ready && data.Profile is not null
                ? await analytics.GetLatestStudentGpaAsync(CurrentUserId, data.Profile.Id, cancellationToken) : null;
            ViewData["StudentHub"] = new StudentHubViewModel(gpa);
            return data; // Preserve the shared controller's profile-state handling.
        });

    [HttpGet("Profile")]
    public Task<IActionResult> Profile(CancellationToken cancellationToken)
        => RenderDashboard(DashboardRoutes.Student, () => queries.GetStudentAsync(CurrentUserId, cancellationToken),
            "Profile", ManagementSection.Profile);

    [HttpGet("Settings")]
    public Task<IActionResult> Settings(CancellationToken cancellationToken)
        => RenderDashboard(DashboardRoutes.Student, () => queries.GetStudentAsync(CurrentUserId, cancellationToken),
            "Settings", ManagementSection.Settings);
}
