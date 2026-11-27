using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountController(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    ILogger<AccountController> logger) : Controller
{
    private const string LoginFailure =
        "Không thể đăng nhập. Vui lòng kiểm tra thông tin đăng nhập hoặc liên hệ quản trị viên.";

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(DashboardRoutes.LandingFor(User.Claims.Where(claim => claim.Type == userManager.Options.ClaimsIdentity.RoleClaimType).Select(claim => claim.Value)));

        return View(new LoginViewModel { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");

        if (ModelState.IsValid)
        {
            try
            {
                var user = await userManager.FindByEmailAsync(model.Email.Trim());
                if (user is not null)
                {
                    var result = await signInManager.PasswordSignInAsync(
                        user, model.Password, isPersistent: false, lockoutOnFailure: true);
                    if (result.Succeeded)
                    {
                        if (Url.IsLocalUrl(model.ReturnUrl))
                            return LocalRedirect(model.ReturnUrl!);
                        return LocalRedirect(DashboardRoutes.LandingFor(await userManager.GetRolesAsync(user)));
                    }
                }
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // Never pass the exception, credentials or user identifiers to the logger.
                logger.LogWarning("Sign-in could not complete. Failure type: {FailureType}", error.GetType().Name);
            }

            ModelState.AddModelError(string.Empty, LoginFailure);
        }

        model.Password = string.Empty;
        ModelState.SetModelValue(nameof(model.Password), rawValue: null, attemptedValue: null);
        return View(model);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
