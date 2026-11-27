using SIMS.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Students;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Models.Students;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Administrator)]
[Route("Admin/Students")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed partial class AdminStudentsController(IStudentManagementService students, UserManager<AppUser> users,SIMS.Application.Accounts.IProfileProvisioning provisioning,
    ILogger<AdminStudentsController> logger) : AdminManagementControllerBase(users, logger, ManagementSection.Students)
{
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] StudentListQuery query, CancellationToken cancellationToken) => Render(async () =>
    {
        if (!ModelState.IsValid) return Notice(400, "Bộ lọc không hợp lệ", "Vui lòng kiểm tra giá trị bộ lọc và phân trang.");
        var page = await students.GetListAsync(query, cancellationToken);
        return View(new StudentListViewModel(query with { Page = page.Number }, page, await students.GetDepartmentsAsync(cancellationToken)));
    });

    [HttpGet("{id:guid}")]
    public Task<IActionResult> Details([FromRoute] Guid id, int enrollmentPage, int resultPage, string? returnUrl, CancellationToken cancellationToken) => Render(async () =>
    {
        if (!ModelState.IsValid) return Notice(400, "Yêu cầu không hợp lệ", "Vui lòng kiểm tra đường dẫn hoặc phân trang.");
        var data = await students.GetDetailsAsync(id, enrollmentPage, resultPage, cancellationToken);
        ViewData["ReturnUrl"] = Back(returnUrl);
        return data is null ? Missing() : View(data);
    });

    [HttpGet("Create")]
    public Task<IActionResult> Create(string? returnUrl, CancellationToken cancellationToken) => Render(async () =>
    {
        var model = new CreateStudentViewModel { ReturnUrl = Back(returnUrl) };
        await Options(model, null, cancellationToken);
        return View(model);
    });

    [HttpGet("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, string? returnUrl, CancellationToken cancellationToken) => Render(async () =>
    {
        var data = await students.GetDetailsAsync(id, cancellationToken: cancellationToken);
        if (data is null) return Missing();
        if (data.Profile.IsDeleted) return Notice(409, "Hồ sơ đã xóa mềm", "Hãy khôi phục hồ sơ trước khi chỉnh sửa.");
        var row = data.Profile;
        var model = new EditStudentViewModel
        {
            DateOfBirth = row.DateOfBirth,
            Address = row.Address,
            EnrollmentDate = row.EnrollmentDate,
            DepartmentId = row.DepartmentId,
            UserId = row.UserId,
            ExpectedUpdatedAt = row.UpdatedAt?.ToString("O"),
            ReturnUrl = Back(returnUrl)
        };
        await Options(model, data, cancellationToken);
        return View(model);
    });

    [HttpGet("{id:guid}/Delete")]
    public Task<IActionResult> Delete([FromRoute] Guid id, string? returnUrl, CancellationToken cancellationToken) => Confirm(id, false, returnUrl, cancellationToken);
    [HttpGet("{id:guid}/Restore")]
    public Task<IActionResult> Restore([FromRoute] Guid id, string? returnUrl, CancellationToken cancellationToken) => Confirm(id, true, returnUrl, cancellationToken);

    [HttpGet("Accounts")]
    public Task<IActionResult> Accounts(string? query, CancellationToken cancellationToken) => Render(async () =>
        Json(await students.FindAccountsAsync(query, cancellationToken)));

    private Task<IActionResult> Confirm(Guid id, bool restore, string? returnUrl, CancellationToken cancellationToken) => Render(async () =>
    {
        var data = await students.GetDetailsAsync(id, cancellationToken: cancellationToken);
        return data is null ? Missing() : View("Confirm", new StudentConfirmation(data, restore, data.Profile.UpdatedAt?.ToString("O"), Back(returnUrl)));
    });

    private async Task Options(StudentFormFields model, StudentDetails? data, CancellationToken cancellationToken)
    {
        model.Departments = await students.GetDepartmentsAsync(cancellationToken);
        model.HasLinkedAccount = data?.Profile.UserId is not null;
        model.LinkedAccount = data?.Summary.Name ?? "Tài khoản không khả dụng";
        model.LegacyAddress = data?.Profile.Address.Length > 1000;
        ViewData["StudentCode"] = data?.Profile.Code;
        model.ReturnUrl = Back(model.ReturnUrl);
    }

}
