using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Portals;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Faculty)]
[Route("Faculty/Courses")]
public sealed class FacultyCoursesController(IAcademicPortalQueries queries, UserManager<AppUser> users, ILogger<FacultyCoursesController> logger)
    : DashboardControllerBase(users, logger)
{
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] PortalQuery query, CancellationToken ct) => RenderDashboard(DashboardRoutes.Faculty,
        () => queries.GetFacultyCoursesAsync(CurrentUserId, query, ct), "~/Views/AcademicPortal/Index.cshtml", ManagementSection.FacultyCourses);
    [HttpGet("{id:guid}/Students")]
    public Task<IActionResult> Students([FromRoute] Guid id, [FromQuery] RosterQuery query, CancellationToken ct) => RenderDashboard(DashboardRoutes.Faculty,
        () => queries.GetRosterAsync(CurrentUserId, id, query, ct), "~/Views/AcademicPortal/Roster.cshtml", ManagementSection.FacultyCourses);
}
