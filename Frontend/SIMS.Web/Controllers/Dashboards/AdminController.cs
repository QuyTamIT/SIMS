using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Web.Security;
using SIMS.Application.Dashboards;
using Microsoft.AspNetCore.Identity;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Administrator)]
[Route("Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminController(IDashboardQueries queries, IAdminStudentDashboardQueries analytics,
    UserManager<AppUser> users, ILogger<AdminController> logger)
    : DashboardControllerBase(users, logger)
{
    [HttpGet("Dashboard")]
    public Task<IActionResult> Dashboard(CancellationToken cancellationToken)
        => RenderDashboard(DashboardRoutes.Administrator, async () => new AdminSystemViewModel(
            await queries.GetAdminAsync(cancellationToken), await analytics.GetAdminAnalyticsAsync(cancellationToken)));

    [HttpGet("Profile")]
    public Task<IActionResult> Profile()
        => RenderDashboard(DashboardRoutes.Administrator, () => Task.FromResult(true), "Profile", ManagementSection.Profile);

    [HttpGet("Settings")]
    public Task<IActionResult> Settings()
        => RenderDashboard(DashboardRoutes.Administrator, () => Task.FromResult(true), "Settings", ManagementSection.Settings);
}
