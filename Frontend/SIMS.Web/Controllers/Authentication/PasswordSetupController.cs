using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SIMS.Application.Accounts;
using SIMS.Web.Models.Accounts;

namespace SIMS.Web.Controllers;

[AllowAnonymous, AutoValidateAntiforgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), Route("Account/SetPassword")]
public sealed class PasswordSetupController(IAccountManagement accounts, ILogger<PasswordSetupController> logger) : Controller
{
    [HttpGet] public IActionResult Index() { Response.Headers["Referrer-Policy"] = "no-referrer"; return View("~/Views/Account/SetPassword.cshtml", new SetPasswordForm()); }
    [HttpPost, EnableRateLimiting("login")]
    public async Task<IActionResult> Index(SetPasswordForm m, CancellationToken ct)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        try { if (ModelState.IsValid && await accounts.SetFirstPasswordAsync(m.UserId, m.Token, m.Password, ct)) { ViewData["PasswordSet"] = true; ModelState.Clear(); return View("~/Views/Account/SetPassword.cshtml", new SetPasswordForm()); } }
        catch (Exception error) when (error is not OperationCanceledException) { logger.LogWarning("Password setup failed. Failure type: {FailureType}", error.GetType().Name); }
        // Never redisplay password values, even when the model binder retained attempted values.
        ModelState.Remove(nameof(m.Password)); ModelState.Remove(nameof(m.ConfirmPassword)); m.Password = ""; m.ConfirmPassword = "";
        ModelState.AddModelError("", "Không thể thiết lập mật khẩu. Liên kết có thể không hợp lệ/hết hạn hoặc mật khẩu chưa đạt yêu cầu hiển thị trên trang."); return View("~/Views/Account/SetPassword.cshtml", m);
    }
}
