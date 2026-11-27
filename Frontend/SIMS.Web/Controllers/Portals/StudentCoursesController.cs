using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Portals;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Student)]
[Route("Student/Courses")]
public sealed class StudentCoursesController(IAcademicPortalQueries queries, UserManager<AppUser> users, ILogger<StudentCoursesController> logger)
    : DashboardControllerBase(users, logger)
{
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] PortalQuery query, CancellationToken ct) => RenderDashboard(DashboardRoutes.Student,
        () => queries.GetStudentCoursesAsync(CurrentUserId, query, ct), "~/Views/AcademicPortal/Index.cshtml", ManagementSection.StudentCourses);
    [HttpGet("{id:guid}")]
    public Task<IActionResult> Details([FromRoute] Guid id, int page = 1, CancellationToken ct = default) => RenderDashboard(DashboardRoutes.Student,
        () => queries.GetStudentCourseAsync(CurrentUserId, id, page, ct), "~/Views/AcademicPortal/Details.cshtml", ManagementSection.StudentCourses);
}
