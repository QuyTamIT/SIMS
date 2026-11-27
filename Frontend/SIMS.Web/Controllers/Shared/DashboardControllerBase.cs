using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Security;
using SIMS.Application.Dashboards;
using SIMS.Application.Common;
using SIMS.Application.Portals;

namespace SIMS.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class DashboardControllerBase(UserManager<AppUser> users, ILogger logger) : Controller
{
    protected string CurrentUserId => users.GetUserId(User) ?? string.Empty;

    protected async Task<IActionResult> RenderDashboard<T>(string role, Func<Task<T>> query, string view = "Dashboard", ManagementSection section = ManagementSection.None, bool validateQuery = true)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId)) return Challenge();
        ViewData["DashboardShell"] = new DashboardShell(role, "Tài khoản hiện tại", null, DashboardRoutes.Allowed(User), Section: section);
        try
        {
            var user = await users.GetUserAsync(User);
            if (user is null) return Challenge();
            var displayName = (user.FirstName + " " + user.LastName).Trim();
            if (string.IsNullOrWhiteSpace(displayName)) displayName = user.Email ?? "Tài khoản SIMS";
            ViewData["DashboardShell"] = new DashboardShell(role, displayName, user.Email, DashboardRoutes.Allowed(User), Section: section);
            if (validateQuery && !ModelState.IsValid) throw new ManagementInputException("Bộ lọc hoặc phân trang không hợp lệ.");
            var data = await query();
            if (data is null)
            {
                Response.StatusCode = 404;
                return View("~/Views/Shared/ManagementNotice.cshtml", new ManagementNotice("Không tìm thấy thông tin", "Thông tin không tồn tại hoặc không thuộc phạm vi tài khoản."));
            }
            var usable = data switch
            {
                StudentDashboardData student => student.State == ProfileState.Ready,
                FacultyDashboardData faculty => faculty.State == ProfileState.Ready,
                PortalCourseList portal => portal.State == ProfileState.Ready,
                _ => true
            };
            ViewData["DashboardShell"] = ((DashboardShell)ViewData["DashboardShell"]!) with { HasUsableProfile = usable };
            return View(view, data);
        }
        catch (ManagementInputException error)
        {
            Response.StatusCode = 400;
            return View("~/Views/Shared/ManagementNotice.cshtml", new ManagementNotice("Yêu cầu không hợp lệ", error.Message));
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogWarning("Dashboard read failed. Failure type: {FailureType}", error.GetType().Name);
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            return View("~/Views/Shared/DashboardUnavailable.cshtml");
        }
    }
}
