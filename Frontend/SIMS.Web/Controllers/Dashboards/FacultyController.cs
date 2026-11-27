using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Web.Security;
using SIMS.Application.Dashboards;
using Microsoft.AspNetCore.Identity;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Faculty)]
[Route("Faculty")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class FacultyController(IDashboardQueries queries, UserManager<AppUser> users, ILogger<FacultyController> logger)
    : DashboardControllerBase(users, logger)
{
    [HttpGet("Dashboard")]
    public Task<IActionResult> Dashboard(CancellationToken cancellationToken)
        => RenderDashboard(DashboardRoutes.Faculty, () => queries.GetFacultyAsync(CurrentUserId, cancellationToken));

    [HttpGet("Profile")]
    public Task<IActionResult> Profile(CancellationToken cancellationToken)
        => RenderDashboard(DashboardRoutes.Faculty, () => queries.GetFacultyAsync(CurrentUserId, cancellationToken), "Profile", ManagementSection.Profile);

    [HttpGet("Settings")]
    public Task<IActionResult> Settings(CancellationToken cancellationToken)
        => RenderDashboard(DashboardRoutes.Faculty, () => queries.GetFacultyAsync(CurrentUserId, cancellationToken), "Settings", ManagementSection.Settings);
}
