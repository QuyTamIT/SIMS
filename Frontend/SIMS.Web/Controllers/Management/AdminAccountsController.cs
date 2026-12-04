using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Accounts;
using SIMS.Application.Academics;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Models.Accounts;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator"), AutoValidateAntiforgeryToken, Route("Admin/Accounts")]
public sealed class AdminAccountsController(
    IAccountManagement accounts,
    IAccountAccessRequestService accessRequests,
    UserManager<AppUser> users,
    ILogger<AdminAccountsController> logger) : AdminAcademicControllerBase(users, logger, ManagementSection.Accounts)
{
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] AccountQuery query, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid) return BadRequest();
        var counts = await accessRequests.CountsAsync(CurrentUserId, ct);
        return View(new AccountList(query, await accounts.ListAsync(CurrentUserId, query, ct), counts.Pending));
    });

    [HttpGet("Requests")]
    public Task<IActionResult> Requests([FromQuery] AccessRequestQuery query, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid) return BadRequest();
        var counts = await accessRequests.CountsAsync(CurrentUserId, ct);
        var page = await accessRequests.ListAsync(CurrentUserId, query, ct);
        var departments = await accessRequests.ActiveDepartmentsAsync(ct);
        return View("Requests", new AccountAccessRequestList(query, page, counts, departments));
    });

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
            new(id, form.ExpectedVersion, rawPassword, form.FirstName, form.LastName),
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
            new(id, form.ExpectedVersion, form.Reason),
            ct);
        return await FinishRequestAction(id, result, null, form, ct);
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
    private async Task<IActionResult> DetailView(string id, string? setup, CancellationToken ct) { var account = await accounts.DetailsAsync(CurrentUserId, id, ct); return account == null ? Missing() : View("Details", new AccountDetails(account, await accounts.ProfilesAsync(CurrentUserId, "Student", null, ct), await accounts.ProfilesAsync(CurrentUserId, "Faculty", null, ct), setup)); }
    [HttpGet("{id}/Details")] public Task<IActionResult> Details(string id, CancellationToken ct) => Render(() => DetailView(id, null, ct));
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
        var link = setup == null ? null : "/Account/SetPassword#userId=" + Uri.EscapeDataString(setup.UserId) + "&token=" + Uri.EscapeDataString(setup.Token); return await DetailView(id, link, ct);
    });
    private async Task<IActionResult> Finish(string id, AcademicResult result, CancellationToken ct) { if (result.Outcome == AcademicOutcome.Missing) return Missing(); if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged) { TempData["ManagementSuccess"] = "Đã cập nhật tài khoản."; return RedirectToAction(nameof(Details), new { id }); } if (result.Outcome == AcademicOutcome.Conflict) Response.StatusCode = 409; Errors(result); return await DetailView(id, null, ct); }
}
