using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SIMS.Application.Accounts;
using SIMS.Application.Academics;
using SIMS.Application.Notifications;
using SIMS.Domain.Entities;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Models.Accounts;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator"), AutoValidateAntiforgeryToken, Route("Admin/Accounts")]
public sealed class AdminAccountsController(
    IAccountManagement accounts,
    IAccountAccessRequestService accessRequests,
    IPasswordRecoveryService recovery,
    IAccountNotificationService notifications,
    IOptions<EmailOptions> emailOptions,
    IHostEnvironment environment,
    UserManager<AppUser> users,
    ILogger<AdminAccountsController> logger) : AdminAcademicControllerBase(users, logger, ManagementSection.Accounts)
{
    private string CurrentOrigin() => PublicOriginResolver.Resolve(Request, emailOptions.Value, environment);
    private string? HandoffUrl(string? relativeLink) => relativeLink is null ? null : CurrentOrigin() + relativeLink;
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] AccountQuery query, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid) return BadRequest();
        var accessCounts = await accessRequests.CountsAsync(CurrentUserId, ct);
        var resetCounts = await recovery.CountsAsync(CurrentUserId, ct);
        return View(new AccountList(query, await accounts.ListAsync(CurrentUserId, query, ct), accessCounts.Pending, resetCounts.Pending));
    });

    [HttpGet("Requests")]
    public Task<IActionResult> Requests([FromQuery] AccessRequestQuery query, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid) return BadRequest();
        var counts = await accessRequests.CountsAsync(CurrentUserId, ct);
        var resetCounts = await recovery.CountsAsync(CurrentUserId, ct);
        var page = await accessRequests.ListAsync(CurrentUserId, query, ct);
        var departments = await accessRequests.ActiveDepartmentsAsync(ct);
        return View("Requests", new AccountAccessRequestList(query, page, counts, departments, resetCounts.Pending));
    });

    [HttpGet("PasswordRequests")]
    public Task<IActionResult> PasswordRequests([FromQuery] PasswordResetQuery query, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid) return BadRequest();
        var counts = await recovery.CountsAsync(CurrentUserId, ct);
        var accessCounts = await accessRequests.CountsAsync(CurrentUserId, ct);
        var page = await recovery.ListAsync(CurrentUserId, query, ct);
        return View("PasswordRequests", new PasswordResetRequestList(query, page, counts, accessCounts.Pending));
    });

    [HttpGet("PasswordRequests/{id:guid}")]
    public Task<IActionResult> PasswordRequestDetails(Guid id, CancellationToken ct) => Render(() => PasswordReviewView(id, null, null, null, ct));

    [HttpPost("PasswordRequests/{id:guid}/Verify")]
    public Task<IActionResult> VerifyPasswordRequest(Guid id, [FromForm] string expectedVersion, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid || expectedVersion?.Length > 64) return BadRequest();
        var result = await recovery.VerifyAsync(CurrentUserId, id, expectedVersion ?? "", ct);
        if (result.Outcome == AcademicOutcome.Missing) return Missing();
        if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged)
        {
            TempData["ManagementSuccess"] = result.Message ?? "Đã xác minh yêu cầu khôi phục mật khẩu.";
            return RedirectToAction(nameof(PasswordRequestDetails), new { id });
        }

        Response.StatusCode = result.Outcome == AcademicOutcome.Conflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
        if (result.Outcome == AcademicOutcome.Conflict) ViewData["ReloadManagement"] = Url.Action(nameof(PasswordRequestDetails), new { id });
        if (!string.IsNullOrEmpty(result.Message)) ModelState.AddModelError("", result.Message);
        return await PasswordReviewView(id, null, null, null, ct);
    });

    [HttpPost("PasswordRequests/{id:guid}/Approve")]
    public Task<IActionResult> ApprovePasswordRequest(Guid id, ApprovePasswordResetForm form, CancellationToken ct) => Render(async () =>
    {
        var rawPassword = form.AdminPassword;
        form.AdminPassword = ""; // Never echo AdminPassword back in HTML.
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return await PasswordReviewView(id, form, null, null, ct);
        }

        var result = await recovery.ApproveAndIssueLinkAsync(CurrentUserId, new(id, form.ExpectedVersion, rawPassword, CurrentOrigin()), ct);
        if (result.Outcome == AcademicOutcome.Missing) return Missing();
        if (result.Outcome == AcademicOutcome.Saved && result.Link != null)
        {
            // Fragment is never sent as URL query or persisted in TempData cookies.
            var resetLink = "/Account/ResetPassword#userId=" + Uri.EscapeDataString(result.Link.UserId) + "&token=" + Uri.EscapeDataString(result.Link.Token);
            if (result.EmailResult?.Outcome == EmailDispatchOutcome.Failed)
                ViewData["EmailDeliveryWarning"] = result.Message;
            else
                ViewData["PasswordResetIssued"] = result.Message;
            return await PasswordReviewView(id, null, null, resetLink, ct);
        }

        Response.StatusCode = result.Outcome == AcademicOutcome.Conflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
        if (result.Outcome == AcademicOutcome.Conflict) ViewData["ReloadManagement"] = Url.Action(nameof(PasswordRequestDetails), new { id });
        if (result.Errors != null)
        {
            foreach (var (field, message) in result.Errors) ModelState.AddModelError(field, message);
        }
        else if (!string.IsNullOrEmpty(result.Message)) ModelState.AddModelError("", result.Message);

        return await PasswordReviewView(id, form, null, null, ct);
    });

    [HttpPost("PasswordRequests/{id:guid}/Reject")]
    public Task<IActionResult> RejectPasswordRequest(Guid id, RejectPasswordResetForm form, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return await PasswordReviewView(id, null, form, null, ct);
        }

        var result = await recovery.RejectAsync(CurrentUserId, new(id, form.ExpectedVersion, form.Reason), ct);
        if (result.Outcome == AcademicOutcome.Missing) return Missing();
        if (result.Outcome == AcademicOutcome.Saved)
        {
            TempData["ManagementSuccess"] = result.Message ?? "Đã từ chối yêu cầu khôi phục mật khẩu.";
            return RedirectToAction(nameof(PasswordRequestDetails), new { id });
        }

        Response.StatusCode = result.Outcome == AcademicOutcome.Conflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
        if (result.Outcome == AcademicOutcome.Conflict) ViewData["ReloadManagement"] = Url.Action(nameof(PasswordRequestDetails), new { id });
        if (result.Errors != null)
        {
            foreach (var (field, message) in result.Errors) ModelState.AddModelError(field, message);
        }
        else if (!string.IsNullOrEmpty(result.Message)) ModelState.AddModelError("", result.Message);

        return await PasswordReviewView(id, null, form, null, ct);
    });

    private async Task<IActionResult> PasswordReviewView(
        Guid id,
        ApprovePasswordResetForm? approveOverride,
        RejectPasswordResetForm? rejectOverride,
        string? resetLink,
        CancellationToken ct)
    {
        var details = await recovery.DetailsAsync(CurrentUserId, id, ct);
        if (details == null) return Missing();

        var accessCounts = await accessRequests.CountsAsync(CurrentUserId, ct);
        var resetCounts = await recovery.CountsAsync(CurrentUserId, ct);
        var version = details.Request.Version;

        var approveForm = approveOverride ?? new ApprovePasswordResetForm { ExpectedVersion = version };
        approveForm.ExpectedVersion = version;

        var rejectForm = rejectOverride ?? new RejectPasswordResetForm { ExpectedVersion = version };
        rejectForm.ExpectedVersion = version;

        return View("PasswordRequestDetails", new PasswordResetReviewViewModel(
            details, approveForm, rejectForm, accessCounts.Pending, resetCounts.Pending, HandoffUrl(resetLink)));
    }

    [HttpGet("Requests/{id:guid}")]
    public Task<IActionResult> RequestDetails(Guid id, CancellationToken ct) => Render(() => RequestReviewView(id, null, null, ct));

    [HttpPost("Requests/{id:guid}/Verify")]
    public Task<IActionResult> VerifyRequest(Guid id, [FromForm] string expectedVersion, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid || expectedVersion?.Length > 64) return BadRequest();
        var result = await accessRequests.VerifyAsync(CurrentUserId, id, expectedVersion ?? "", ct);
        return await FinishRequestAction(id, result, null, null, ct);
    });

    [HttpPost("Requests/{id:guid}/Approve")]
    public Task<IActionResult> ApproveRequest(Guid id, ApproveAccessRequestForm form, CancellationToken ct) => Render(async () =>
    {
        var rawPassword = form.AdminPassword;
        form.AdminPassword = ""; // Never echo administrator passwords back in rendered HTML.
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return await RequestReviewView(id, form, null, ct);
        }

        var result = await accessRequests.ApproveAsync(
            CurrentUserId,
            new(id, form.ExpectedVersion, rawPassword, form.FirstName, form.LastName, CurrentOrigin()),
            ct);
        return await FinishRequestAction(id, result, form, null, ct);
    });

    [HttpPost("Requests/{id:guid}/Reject")]
    public Task<IActionResult> RejectRequest(Guid id, RejectAccessRequestForm form, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return await RequestReviewView(id, null, form, ct);
        }

        var result = await accessRequests.RejectAsync(
            CurrentUserId,
            new(id, form.ExpectedVersion, form.Reason, CurrentOrigin()),
            ct);
        return await FinishRequestAction(id, result, null, form, ct);
    });

    [HttpPost("Requests/{id:guid}/ResendActivation"), EnableRateLimiting("password-mutation")]
    public Task<IActionResult> ResendActivationFromRequest(Guid id, CancellationToken ct) => Render(async () =>
    {
        var details = await accessRequests.DetailsAsync(CurrentUserId, id, ct);
        if (details == null) return Missing();
        if (details.Request.Status != AccountAccessRequestStatus.Approved || string.IsNullOrEmpty(details.Request.CreatedUserId))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            ModelState.AddModelError("", "Chỉ hỗ trợ gửi lại email kích hoạt cho yêu cầu đã phê duyệt và có tài khoản.");
            return await RequestReviewView(id, null, null, ct);
        }

        var res = await notifications.ResendActivationEmailAsync(CurrentUserId, details.Request.CreatedUserId, id, CurrentOrigin(), ct);
        if (res.Outcome == EmailDispatchOutcome.Sent)
        {
            TempData["ManagementSuccess"] = res.Message;
            return RedirectToAction(nameof(RequestDetails), new { id });
        }

        if (res.Outcome == EmailDispatchOutcome.Failed)
        {
            ViewData["EmailDeliveryWarning"] = res.Message;
            ViewData["ManualFallbackSetupLink"] = HandoffUrl(res.FallbackRelativeLink);
            return await RequestReviewView(id, null, null, ct);
        }

        Response.StatusCode = res.Outcome is EmailDispatchOutcome.CooldownActive or EmailDispatchOutcome.RateLimitExceeded
            ? StatusCodes.Status429TooManyRequests
            : StatusCodes.Status400BadRequest;
        ModelState.AddModelError("", res.Message);
        return await RequestReviewView(id, null, null, ct);
    });

    [HttpPost("Requests/{id:guid}/ResendRejection"), EnableRateLimiting("password-mutation")]
    public Task<IActionResult> ResendRejectionEmail(Guid id, CancellationToken ct) => Render(async () =>
    {
        var res = await accessRequests.RetryRejectionEmailAsync(CurrentUserId, id, CurrentOrigin(), ct);
        if (res.Outcome is EmailDispatchOutcome.Sent or EmailDispatchOutcome.DuplicateSuppressed)
        {
            TempData["ManagementSuccess"] = res.Message;
            return RedirectToAction(nameof(RequestDetails), new { id });
        }

        if (res.Outcome == EmailDispatchOutcome.Failed)
        {
            TempData["ManagementWarning"] = res.Message;
            return RedirectToAction(nameof(RequestDetails), new { id });
        }

        Response.StatusCode = res.Outcome is EmailDispatchOutcome.CooldownActive or EmailDispatchOutcome.RateLimitExceeded
            ? StatusCodes.Status429TooManyRequests
            : StatusCodes.Status400BadRequest;
        ModelState.AddModelError("", res.Message);
        return await RequestReviewView(id, null, null, ct);
    });

    private async Task<IActionResult> RequestReviewView(
        Guid id,
        ApproveAccessRequestForm? approveOverride,
        RejectAccessRequestForm? rejectOverride,
        CancellationToken ct)
    {
        var details = await accessRequests.DetailsAsync(CurrentUserId, id, ct);
        if (details == null) return Missing();

        var version = details.Request.Version;
        var approveForm = approveOverride ?? new ApproveAccessRequestForm
        {
            ExpectedVersion = version,
            FirstName = details.Verification.SuggestedFirstName,
            LastName = details.Verification.SuggestedLastName
        };
        approveForm.ExpectedVersion = version;

        var rejectForm = rejectOverride ?? new RejectAccessRequestForm
        {
            ExpectedVersion = version
        };
        rejectForm.ExpectedVersion = version;

        return View("RequestDetails", new AccountAccessRequestReviewViewModel(details, approveForm, rejectForm));
    }

    private async Task<IActionResult> FinishRequestAction(
        Guid id,
        AccessActionResult result,
        ApproveAccessRequestForm? approveForm,
        RejectAccessRequestForm? rejectForm,
        CancellationToken ct)
    {
        if (result.Outcome == AcademicOutcome.Missing) return Missing();
        if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged)
        {
            if (result.EmailResult?.Outcome == EmailDispatchOutcome.Failed)
                TempData["ManagementWarning"] = result.Message ?? "Thao tác đã lưu, nhưng gửi email thông báo thất bại.";
            else
                TempData["ManagementSuccess"] = result.Message ?? "Đã xử lý yêu cầu cấp tài khoản.";
            return RedirectToAction(nameof(RequestDetails), new { id });
        }

        Response.StatusCode = result.Outcome == AcademicOutcome.Conflict
            ? StatusCodes.Status409Conflict
            : StatusCodes.Status400BadRequest;
        if (result.Outcome == AcademicOutcome.Conflict)
            ViewData["ReloadManagement"] = Url.Action(nameof(RequestDetails), new { id });

        if (result.Errors != null)
        {
            foreach (var (field, message) in result.Errors)
                ModelState.AddModelError(field, message);
        }
        else if (!string.IsNullOrEmpty(result.Message))
        {
            ModelState.AddModelError("", result.Message);
        }

        return await RequestReviewView(id, approveForm, rejectForm, ct);
    }
    [HttpGet("Create")] public Task<IActionResult> Create(string role = "Student", CancellationToken ct = default, Guid? profileId = null) => Render(async () => { if (!ModelState.IsValid) return BadRequest(); var m = new AccountForm { Role = role, ProfileId = profileId }; m.Profiles = await accounts.ProfilesAsync(CurrentUserId, role, null, ct, profileId); return View(m); });
    [HttpGet("Profiles")] public Task<IActionResult> Profiles(string kind, string? query, CancellationToken ct) => Render(async () => Json(await accounts.ProfilesAsync(CurrentUserId, kind, query, ct)));
    [HttpPost("Create")]
    public Task<IActionResult> Create(AccountForm m, CancellationToken ct) => Render(async () =>
    {
        if (ModelState.IsValid) { var result = await accounts.CreateAsync(CurrentUserId, new(m.Email, m.FirstName, m.LastName, m.Role, m.ProfileId), ct); if (result.Result.Outcome == AcademicOutcome.Saved) { TempData["ManagementSuccess"] = "Đã tạo tài khoản chưa có mật khẩu. Cấp liên kết thiết lập riêng cho chủ tài khoản."; return RedirectToAction(nameof(Details), new { id = result.UserId }); } Errors(result.Result); }
        if (m.Role is "Student" or "Faculty") m.Profiles = await accounts.ProfilesAsync(CurrentUserId, m.Role, null, ct, m.ProfileId); return View(m);
    });
    private async Task<IActionResult> DetailView(string id, string? setup, string? reset, CancellationToken ct)
    {
        var account = await accounts.DetailsAsync(CurrentUserId, id, ct);
        if (account == null) return Missing();
        var deliveries = await notifications.GetForUserAsync(id, ct);
        return View("Details", new AccountDetails(
            account,
            await accounts.ProfilesAsync(CurrentUserId, "Student", null, ct),
            await accounts.ProfilesAsync(CurrentUserId, "Faculty", null, ct),
            HandoffUrl(setup),
            HandoffUrl(reset),
            deliveries));
    }
    [HttpGet("{id}/Details")] public Task<IActionResult> Details(string id, CancellationToken ct) => Render(() => DetailView(id, null, null, ct));
    [HttpPost("{id}/Link")]
    public Task<IActionResult> Link(string id, [FromForm] string role, [FromForm] Guid profileId, [FromForm] string version, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid || id.Length > 450 || version?.Length > 64) return BadRequest(); var result = await accounts.LinkAsync(CurrentUserId, id, new(role, profileId, version ?? ""), ct); return await Finish(id, result, ct);
    });
    [HttpPost("{id}/State")]
    public Task<IActionResult> State(string id, [FromForm] bool active, [FromForm] string version, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid || id.Length > 450 || version?.Length > 64) return BadRequest(); return await Finish(id, await accounts.SetActiveAsync(CurrentUserId, id, active, version ?? "", ct), ct);
    });
    [HttpPost("{id}/Setup")]
    public Task<IActionResult> Setup(string id, [FromForm] string version, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid || id.Length > 450 || version?.Length > 64) return BadRequest(); var setup = await accounts.IssueSetupAsync(CurrentUserId, id, version ?? "", ct);
        if (setup == null) { ModelState.AddModelError("", "Chỉ cấp liên kết cho tài khoản hoạt động chưa có mật khẩu; tải lại nếu phiên bản đã thay đổi."); Response.StatusCode = 409; }
        // Fragment is never sent as a URL to the server or stored in TempData cookies.
        var link = setup == null ? null : "/Account/SetPassword#userId=" + Uri.EscapeDataString(setup.UserId) + "&token=" + Uri.EscapeDataString(setup.Token); return await DetailView(id, link, null, ct);
    });
    [HttpPost("{id}/ResendActivation"), EnableRateLimiting("password-mutation")]
    public Task<IActionResult> ResendActivation(string id, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid || id.Length > 450) return BadRequest();
        var res = await notifications.ResendActivationEmailAsync(CurrentUserId, id, null, CurrentOrigin(), ct);
        if (res.Outcome == EmailDispatchOutcome.Sent)
        {
            TempData["ManagementSuccess"] = res.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        if (res.Outcome == EmailDispatchOutcome.Failed)
        {
            ViewData["EmailDeliveryWarning"] = res.Message;
            return await DetailView(id, res.FallbackRelativeLink, null, ct);
        }

        Response.StatusCode = res.Outcome is EmailDispatchOutcome.CooldownActive or EmailDispatchOutcome.RateLimitExceeded
            ? StatusCodes.Status429TooManyRequests
            : StatusCodes.Status400BadRequest;
        ModelState.AddModelError("", res.Message);
        return await DetailView(id, null, null, ct);
    });
    [HttpPost("{id}/ResetPassword")]
    public Task<IActionResult> ResetPassword(string id, [FromForm] string version, [FromForm] string adminPassword, CancellationToken ct) => Render(async () =>
    {
        if (id.Length > 450 || version?.Length > 64 || adminPassword?.Length > 128) return BadRequest();
        var issued = await recovery.IssueDirectResetAsync(CurrentUserId, id, version ?? "", adminPassword ?? "", CurrentOrigin(), ct);
        if (issued.Outcome == AcademicOutcome.Missing) return Missing();
        if (issued.Outcome == AcademicOutcome.Saved && issued.Link != null)
        {
            var resetLink = "/Account/ResetPassword#userId=" + Uri.EscapeDataString(issued.Link.UserId) + "&token=" + Uri.EscapeDataString(issued.Link.Token);
            if (issued.EmailResult?.Outcome == EmailDispatchOutcome.Failed)
                ViewData["EmailDeliveryWarning"] = issued.Message;
            else
                ViewData["PasswordResetIssued"] = issued.Message;
            return await DetailView(id, null, resetLink, ct);
        }

        Response.StatusCode = issued.Outcome == AcademicOutcome.Conflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
        if (issued.Errors != null)
        {
            foreach (var (field, message) in issued.Errors) ModelState.AddModelError(field, message);
        }
        else if (!string.IsNullOrEmpty(issued.Message)) ModelState.AddModelError("", issued.Message);
        return await DetailView(id, null, null, ct);
    });
    private async Task<IActionResult> Finish(string id, AcademicResult result, CancellationToken ct) { if (result.Outcome == AcademicOutcome.Missing) return Missing(); if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged) { TempData["ManagementSuccess"] = "Đã cập nhật tài khoản."; return RedirectToAction(nameof(Details), new { id }); } if (result.Outcome == AcademicOutcome.Conflict) Response.StatusCode = 409; Errors(result); return await DetailView(id, null, null, ct); }
}
