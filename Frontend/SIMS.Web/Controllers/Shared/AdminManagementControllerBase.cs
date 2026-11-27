using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Common;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class AdminManagementControllerBase(UserManager<AppUser> users, ILogger logger, ManagementSection section) : Controller
{
    protected string CurrentUserId=>users.GetUserId(User)??"";
    protected string Back(string? url) => url?.Length <= 2048 && Url.IsLocalUrl(url) ? url : ManagementNavigation.Path(section);
    protected IActionResult Missing() => Notice(404, "Không tìm thấy hồ sơ", "Hồ sơ không tồn tại hoặc đường dẫn không hợp lệ.");
    protected IActionResult Notice(int status, string title, string message)
    {
        Response.StatusCode = status; return View("~/Views/Shared/ManagementNotice.cshtml", new ManagementNotice(title, message));
    }
    protected async Task<IActionResult> Render(Func<Task<IActionResult>> action)
    {
        ViewData["DashboardShell"] = new DashboardShell(DashboardRoutes.Administrator, "Quản trị viên", null, DashboardRoutes.Allowed(User), Section: section);
        try
        {
            var account = await users.GetUserAsync(User); if (account is null) return Challenge();
            ViewData["DashboardShell"] = new DashboardShell(DashboardRoutes.Administrator, (account.FirstName + " " + account.LastName).Trim(), account.Email, DashboardRoutes.Allowed(User), Section: section);
            return await action();
        }
        catch (ManagementInputException error) { return Notice(400, "Yêu cầu không hợp lệ", error.Message); }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogWarning("Management operation failed. Failure type: {FailureType}", error.GetType().Name);
            return Notice(500, "Không xử lý được yêu cầu", "Dữ liệu chưa được xác nhận lưu. Vui lòng tải lại hoặc thử sau.");
        }
    }
}
