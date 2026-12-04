using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SIMS.Application.Accounts;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Models.Accounts;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

/// <summary>
/// Authenticated self-service password change hosted from /Admin/Settings, /Faculty/Settings and /Student/Settings.
/// </summary>
[Authorize, AutoValidateAntiforgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), Route("Account/ChangePassword")]
public sealed class ChangePasswordController(
    IPasswordRecoveryService recovery,
    UserManager<AppUser> users,
    SignInManager<AppUser> signInManager,
    ILogger<ChangePasswordController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var allowed = DashboardRoutes.Allowed(User);
        var role = ResolveRole(null, allowed);
        return LocalRedirect(SettingsPath(role));
    }

    [HttpPost, EnableRateLimiting("password-mutation"), RequestSizeLimit(16_384)]
    public async Task<IActionResult> Index(ChangePasswordForm form, CancellationToken ct)
    {
        var allowed = DashboardRoutes.Allowed(User);
        var role = ResolveRole(form.ReturnUrl, allowed);
        var targetSettingsUrl = SettingsPath(role);

        var user = await users.GetUserAsync(User);
        if (user == null || !user.IsActive) return Challenge();

        var displayName = $"{user.FirstName} {user.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(displayName)) displayName = user.Email ?? "Tài khoản SIMS";
        ViewData["DashboardShell"] = new DashboardShell(role, displayName, user.Email, allowed, Section: ManagementSection.Settings);

        var current = form.CurrentPassword;
        var next = form.NewPassword;

        // Never retain or echo password values back into HTML forms.
        ModelState.Remove(nameof(form.CurrentPassword));
        ModelState.Remove(nameof(form.NewPassword));
        ModelState.Remove(nameof(form.ConfirmPassword));
        form.CurrentPassword = "";
        form.NewPassword = "";
        form.ConfirmPassword = "";
        form.ReturnUrl = targetSettingsUrl;

        try
        {
            if (ModelState.IsValid)
            {
                var result = await recovery.ChangePasswordAsync(new(user.Id, current, next), ct);
                if (result.Succeeded)
                {
                    await signInManager.RefreshSignInAsync(user);
                    TempData["ManagementSuccess"] = "Đã đổi mật khẩu thành công. Các phiên đăng nhập cũ trên trình duyệt khác đã hết hiệu lực.";
                    return LocalRedirect(targetSettingsUrl);
                }

                if (result.Errors != null)
                {
                    foreach (var (field, message) in result.Errors)
                        ModelState.AddModelError(field, message);
                }
                else
                {
                    ModelState.AddModelError("", result.Message ?? "Không thể đổi mật khẩu.");
                }
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogWarning("Authenticated password change failed. Failure type: {FailureType}", error.GetType().Name);
            ModelState.AddModelError("", "Không xử lý được yêu cầu đổi mật khẩu. Vui lòng thử lại.");
        }

        Response.StatusCode = StatusCodes.Status400BadRequest;
        ViewData["ChangePasswordForm"] = form;
        return View("~/Views/Account/ChangePasswordSettings.cshtml");
    }

    private static string ResolveRole(string? returnUrl, IReadOnlyList<DashboardDestination> allowed)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl))
        {
            if (returnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase) && allowed.Any(d => d.Role == DashboardRoutes.Administrator))
                return DashboardRoutes.Administrator;
            if (returnUrl.StartsWith("/Faculty", StringComparison.OrdinalIgnoreCase) && allowed.Any(d => d.Role == DashboardRoutes.Faculty))
                return DashboardRoutes.Faculty;
            if (returnUrl.StartsWith("/Student", StringComparison.OrdinalIgnoreCase) && allowed.Any(d => d.Role == DashboardRoutes.Student))
                return DashboardRoutes.Student;
        }
        return allowed.FirstOrDefault()?.Role ?? DashboardRoutes.Student;
    }

    private static string SettingsPath(string role) => role switch
    {
        DashboardRoutes.Administrator => "/Admin/Settings",
        DashboardRoutes.Faculty => "/Faculty/Settings",
        _ => "/Student/Settings"
    };
}
