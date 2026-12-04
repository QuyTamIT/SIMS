using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SIMS.Application.Accounts;
using SIMS.Web.Models.Accounts;

namespace SIMS.Web.Controllers;

/// <summary>
/// Dedicated password recovery completion endpoint (/Account/ResetPassword), separate from first-time setup (/Account/SetPassword).
/// </summary>
[AllowAnonymous, AutoValidateAntiforgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), Route("Account/ResetPassword")]
public sealed class PasswordResetController(IPasswordRecoveryService recovery, ILogger<PasswordResetController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View("~/Views/Account/ResetPassword.cshtml", new ResetPasswordForm());
    }

    [HttpPost, EnableRateLimiting("password-mutation"), RequestSizeLimit(16_384)]
    public async Task<IActionResult> Index(ResetPasswordForm m, CancellationToken ct)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        try
        {
            if (ModelState.IsValid)
            {
                var result = await recovery.CompleteResetAsync(m.UserId, m.Token, m.Password, ct);
                if (result.Succeeded)
                {
                    ViewData["PasswordResetDone"] = true;
                    ModelState.Clear();
                    return View("~/Views/Account/ResetPassword.cshtml", new ResetPasswordForm());
                }

                if (result.Errors != null)
                {
                    foreach (var (field, message) in result.Errors)
                        ModelState.AddModelError(field, message);
                }
                else
                {
                    ModelState.AddModelError("", result.Message ?? "Không thể đặt lại mật khẩu. Liên kết có thể không hợp lệ hoặc đã hết hạn.");
                }
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogWarning("Password reset failed. Failure type: {FailureType}", error.GetType().Name);
            ModelState.AddModelError("", "Không thể hoàn tất đặt lại mật khẩu. Vui lòng thử lại hoặc yêu cầu liên kết mới.");
        }

        // Never echo password values back in rendered HTML.
        ModelState.Remove(nameof(m.Password));
        ModelState.Remove(nameof(m.ConfirmPassword));
        m.Password = "";
        m.ConfirmPassword = "";
        Response.StatusCode = StatusCodes.Status400BadRequest;
        return View("~/Views/Account/ResetPassword.cshtml", m);
    }
}
