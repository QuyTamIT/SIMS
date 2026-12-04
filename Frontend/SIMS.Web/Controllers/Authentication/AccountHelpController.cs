using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SIMS.Application.Accounts;
using SIMS.Web.Models.Accounts;

namespace SIMS.Web.Controllers;

// Activation stays informational; RequestAccess and ForgotPassword store verified-free pending requests without enumeration.
[AllowAnonymous, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), Route("Account")]
public sealed class AccountHelpController(
    IAccountAccessRequestService accessRequests,
    IPasswordRecoveryService recovery) : Controller
{
    [HttpGet("ForgotPassword")]
    public IActionResult ForgotPassword() => View("~/Views/Account/ForgotPassword.cshtml", new ForgotPasswordForm());

    [HttpPost("ForgotPassword"), ValidateAntiForgeryToken, EnableRateLimiting("forgot-password"), RequestSizeLimit(16_384)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordForm m, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View("~/Views/Account/ForgotPassword.cshtml", m);
        }

        var result = await recovery.SubmitRequestAsync(new(m.Email, m.AcademicCode, m.Note), ct);
        if (result.Outcome == RecoverySubmitOutcome.InvalidFormat)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            if (result.Errors != null)
            {
                foreach (var (field, message) in result.Errors)
                    ModelState.AddModelError(field, message);
            }
            return View("~/Views/Account/ForgotPassword.cshtml", m);
        }

        // Generic response regardless of whether account exists, is locked, disabled or already pending.
        ViewData["RecoverySubmitted"] = true;
        ModelState.Clear();
        return View("~/Views/Account/ForgotPassword.cshtml", new ForgotPasswordForm());
    }

    [HttpGet("RequestAccess")]
    public async Task<IActionResult> RequestAccess(CancellationToken ct)
    {
        var departments = await accessRequests.ActiveDepartmentsAsync(ct);
        return View("~/Views/Account/RequestAccess.cshtml", new RequestAccessForm
        {
            Departments = departments,
            DepartmentRequired = departments.Count > 0
        });
    }

    [HttpPost("RequestAccess"), ValidateAntiForgeryToken, EnableRateLimiting("request-access"), RequestSizeLimit(16_384)]
    public async Task<IActionResult> RequestAccess(RequestAccessForm m, CancellationToken ct)
    {
        var departments = await accessRequests.ActiveDepartmentsAsync(ct);
        m.Departments = departments;
        m.DepartmentRequired = departments.Count > 0;

        if (m.DepartmentRequired && !m.DepartmentId.HasValue)
            ModelState.AddModelError(nameof(m.DepartmentId), "Vui lòng chọn khoa / đơn vị thuộc hồ sơ của bạn.");

        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View("~/Views/Account/RequestAccess.cshtml", m);
        }

        var result = await accessRequests.SubmitAsync(
            new(m.FullName, m.Email, m.RequestedRole, m.AcademicCode, m.DepartmentId, m.Note),
            ct);

        if (result.Outcome == AccessSubmitOutcome.Created)
        {
            ViewData["RequestSubmitted"] = true;
            m.SubmittedRequestId = result.RequestId;
            m.SubmittedDepartmentLabel = departments.FirstOrDefault(d => d.Id == m.DepartmentId)?.Name;
            return View("~/Views/Account/RequestAccess.cshtml", m);
        }

        Response.StatusCode = result.Outcome == AccessSubmitOutcome.DuplicatePending
            ? StatusCodes.Status409Conflict
            : StatusCodes.Status400BadRequest;

        if (result.Errors != null)
        {
            foreach (var (field, message) in result.Errors)
                ModelState.AddModelError(field, message);
        }

        return View("~/Views/Account/RequestAccess.cshtml", m);
    }

    [HttpGet("Activation")]
    public IActionResult Activation() => View("~/Views/Account/Activation.cshtml");
}
