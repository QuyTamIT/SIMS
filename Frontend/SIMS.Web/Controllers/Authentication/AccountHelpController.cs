using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SIMS.Web.Controllers;

// Informational entry points only: no account lookup, submission or automatic recovery.
[AllowAnonymous, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), Route("Account")]
public sealed class AccountHelpController : Controller
{
    [HttpGet("ForgotPassword")]
    public IActionResult ForgotPassword() => View("~/Views/Account/ForgotPassword.cshtml");

    [HttpGet("RequestAccess")]
    public IActionResult RequestAccess() => View("~/Views/Account/RequestAccess.cshtml");

    [HttpGet("Activation")]
    public IActionResult Activation() => View("~/Views/Account/Activation.cshtml");
}
