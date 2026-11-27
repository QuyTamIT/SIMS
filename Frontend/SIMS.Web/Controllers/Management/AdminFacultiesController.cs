using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Faculties;
using SIMS.Application.Accounts;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Models.Faculties;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Administrator)]
[Route("Admin/Faculties")]
[AutoValidateAntiforgeryToken]
public sealed class AdminFacultiesController(IFacultyManagementService faculties, UserManager<AppUser> users, IProfileProvisioning provisioning, ILogger<AdminFacultiesController> logger)
    : AdminManagementControllerBase(users, logger, ManagementSection.Faculties)
{
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] FacultyListQuery query, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid) return Notice(400, "Bộ lọc không hợp lệ", "Vui lòng kiểm tra giá trị tìm kiếm và phân trang.");
        var page = await faculties.GetListAsync(query, ct);
        return View(new FacultyListViewModel(query with { Page = page.Number }, page, await faculties.GetDepartmentsAsync(ct)));
    });
    [HttpGet("{id:guid}")]
    public Task<IActionResult> Details([FromRoute] Guid id, string courseStatus = "active", int coursePage = 1, string? returnUrl = null, CancellationToken ct = default) => Render(async () =>
    {
        if (!ModelState.IsValid) return Notice(400, "Yêu cầu không hợp lệ", "Vui lòng kiểm tra bộ lọc và phân trang.");
        var data = await faculties.GetDetailsAsync(id, courseStatus, coursePage, ct); ViewData["ReturnUrl"] = Back(returnUrl); ViewData["CourseStatus"] = courseStatus;
        return data is null ? Missing() : View(data);
    });
    [HttpGet("Accounts")]
    public Task<IActionResult> Accounts(string? query, CancellationToken ct) => Render(async () => Json(await faculties.FindAccountsAsync(query, ct)));
    [HttpGet("Create")]
    public Task<IActionResult> Create(string? returnUrl, CancellationToken ct) => Render(async () =>
    {
        var model = new CreateFacultyViewModel { ReturnUrl = Back(returnUrl) }; await Options(model, null, ct); return View(model);
    });
    [HttpPost("Create")]
    public Task<IActionResult> Create(CreateFacultyViewModel model, CancellationToken ct) => Render(async () =>
    {
        if (ModelState.IsValid)
        {
            if (model.Account.Enabled)
            {
                try
                {
                    var created = await provisioning.FacultyAsync(CurrentUserId, new(model.Code, Data(model)), new(model.Account.Email!, model.Account.FirstName!, model.Account.LastName!, "Faculty", null), ct);
                    if (created.Result.Outcome == SIMS.Application.Academics.AcademicOutcome.Saved)
                    {
                        TempData["ManagementSuccess"] = "Đã tạo hồ sơ và tài khoản Faculty trong cùng giao dịch. Cấp liên kết mật khẩu riêng để hoàn tất kích hoạt.";
                        return Redirect("/Admin/Accounts/" + Uri.EscapeDataString(created.AccountId!) + "/Details");
                    }
                    if (created.Result.Errors != null) foreach (var (field, message) in created.Result.Errors) ModelState.AddModelError(field, message);
                    else ModelState.AddModelError("", "Không thể cấp tài khoản; hồ sơ chưa được tạo.");
                }
                catch (ProfileProvisionException error)
                {
                    if (error.Result.Errors != null) foreach (var (field, message) in error.Result.Errors) ModelState.AddModelError(field, message);
                    else ModelState.AddModelError("", "Không thể cấp tài khoản; hồ sơ chưa được tạo.");
                }
                await Options(model, null, ct); return View(model);
            }
            var result = await faculties.CreateAsync(new(model.Code, Data(model)), ct);
            if (result.Outcome == FacultyOutcome.Saved) return Saved(result, model.ReturnUrl);
            Errors(result);
        }
        await Options(model, null, ct); return View(model);
    });
    [HttpGet("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Render(async () =>
    {
        var data = await faculties.GetDetailsAsync(id, cancellationToken: ct); if (data is null) return Missing();
        if (data.Profile.IsDeleted) return ConflictNotice(); var row = data.Profile;
        var model = new EditFacultyViewModel
        {
            Title = row.Title,
            HireDate = row.HireDate,
            DepartmentId = row.DepartmentId,
            UserId = row.UserId,
            ExpectedUpdatedAt = row.UpdatedAt?.ToString("O"),
            ReturnUrl = Back(returnUrl)
        };
        await Options(model, data, ct); return View(model);
    });
    [HttpPost("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, EditFacultyViewModel model, CancellationToken ct) => Render(async () =>
    {
        var data = await faculties.GetDetailsAsync(id, cancellationToken: ct); if (data is null) return Missing(); if (data.Profile.IsDeleted) return ConflictNotice();
        var version = Version(model.ExpectedUpdatedAt);
        if (ModelState.IsValid)
        {
            var result = await faculties.EditAsync(id, new(Data(model), version), ct);
            if (result.Outcome is FacultyOutcome.Saved or FacultyOutcome.Unchanged) return Saved(result, model.ReturnUrl);
            if (result.Outcome == FacultyOutcome.Missing) return Missing();
            if (result.Outcome == FacultyOutcome.Conflict)
            {
                Response.StatusCode = 409; ModelState.AddModelError("", "Hồ sơ đã thay đổi ở phiên khác. Nội dung chưa lưu được giữ lại; tải bản mới trước khi tiếp tục.");
                ViewData["ReloadManagement"] = FacultyLinks.Screen(id, "Edit", Back(model.ReturnUrl));
            }
            else Errors(result);
        }
        await Options(model, data, ct); return View(model);
    });
    [HttpGet("{id:guid}/Delete")]
    public Task<IActionResult> Delete([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Confirm(id, false, returnUrl, ct);
    [HttpGet("{id:guid}/Restore")]
    public Task<IActionResult> Restore([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Confirm(id, true, returnUrl, ct);
    [HttpPost("{id:guid}/Delete")]
    public Task<IActionResult> Delete([FromRoute] Guid id, ManagementStateRequest request, CancellationToken ct) => Change(id, true, request, ct);
    [HttpPost("{id:guid}/Restore")]
    public Task<IActionResult> Restore([FromRoute] Guid id, ManagementStateRequest request, CancellationToken ct) => Change(id, false, request, ct);
    private Task<IActionResult> Confirm(Guid id, bool restore, string? back, CancellationToken ct) => Render(async () =>
    {
        var data = await faculties.GetDetailsAsync(id, cancellationToken: ct);
        return data is null ? Missing() : View("Confirm", new FacultyConfirmation(data, restore, data.Profile.UpdatedAt?.ToString("O"), Back(back)));
    });
    private Task<IActionResult> Change(Guid id, bool deleted, ManagementStateRequest request, CancellationToken ct) => Render(async () =>
    {
        var version = Version(request.ExpectedUpdatedAt); if (!ModelState.IsValid) return Notice(400, "Yêu cầu không hợp lệ", "Phiên bản hồ sơ không hợp lệ; vui lòng tải lại.");
        var result = await faculties.SetDeletedAsync(id, deleted, version, ct);
        if (result.Outcome == FacultyOutcome.Missing) return Missing(); if (result.Outcome == FacultyOutcome.Conflict) return ConflictNotice();
        if (result.Outcome is FacultyOutcome.Saved or FacultyOutcome.Unchanged)
        {
            TempData["ManagementSuccess"] = result.Outcome == FacultyOutcome.Unchanged ? "Trạng thái hồ sơ đã phù hợp; không có thay đổi mới." : deleted ? "Đã xóa mềm hồ sơ giảng viên. Phân công và học vụ giữ nguyên." : "Đã khôi phục hồ sơ giảng viên.";
            return deleted ? LocalRedirect(Back(request.ReturnUrl)) : Redirect(FacultyLinks.Screen(id, "", Back(request.ReturnUrl)));
        }
        Errors(result); if (result.Outcome == FacultyOutcome.AssignedCourses) ModelState.AddModelError("", "Không thể xóa mềm: giảng viên còn môn chưa xóa đang được phân công. Phân công được giữ nguyên.");
        var data = await faculties.GetDetailsAsync(id, cancellationToken: ct); if (data is null) return Missing(); Response.StatusCode = 409;
        return View("Confirm", new FacultyConfirmation(data, !deleted, request.ExpectedUpdatedAt, Back(request.ReturnUrl)));
    });
    private async Task Options(FacultyFormFields model, FacultyDetails? data, CancellationToken ct)
    {
        model.Departments = await faculties.GetDepartmentsAsync(ct); model.HasLinkedAccount = data?.Profile.UserId != null;
        model.LinkedAccount = data?.Summary.Name ?? "Tài khoản không khả dụng"; model.LegacyTitle = data?.Profile.Title.Length > 128;
        model.ReturnUrl = Back(model.ReturnUrl); ViewData["FacultyCode"] = data?.Profile.Code;
    }
    private IActionResult Saved(FacultyMutationResult result, string? back)
    {
        TempData["ManagementSuccess"] = result.Outcome == FacultyOutcome.Unchanged ? "Hồ sơ không có thay đổi mới." : "Đã lưu hồ sơ giảng viên.";
        return Redirect(FacultyLinks.Screen(result.Id!.Value, "", Back(back)));
    }
    private void Errors(FacultyMutationResult result) { if (result.Errors != null) foreach (var (field, message) in result.Errors) ModelState.AddModelError(field, message); }
    private IActionResult ConflictNotice() => Notice(409, "Hồ sơ đã thay đổi", "Hồ sơ đã thay đổi hoặc đã xóa mềm; hãy tải lại dữ liệu trước khi tiếp tục.");
    private DateTime? Version(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        if (DateTime.TryParseExact(value, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var version)) return version;
        ModelState.AddModelError("ExpectedUpdatedAt", "Phiên bản hồ sơ không hợp lệ; vui lòng tải lại."); return null;
    }
    private static FacultyWriteData Data(FacultyFormFields model) => new(model.Title, model.HireDate, model.DepartmentId, model.UserId);
}
