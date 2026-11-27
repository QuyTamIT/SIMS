using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Academics;
using SIMS.Application.Departments;
using SIMS.Web.Models;
using SIMS.Web.Models.Academics;

namespace SIMS.Web.Controllers;

public sealed partial class AdminDepartmentsController
{
    [HttpGet("{id:guid}")]
    public Task<IActionResult> Details([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Render(async () =>
    {
        var row = await departments.GetDetailsAsync(id, ct); ViewData["ReturnUrl"] = Back(returnUrl);
        return row is null ? Missing() : View(row);
    });
    [HttpGet("Create")]
    public Task<IActionResult> Create(string? returnUrl) => Render(() => Task.FromResult<IActionResult>(View("Form", new DepartmentForm { ReturnUrl = Back(returnUrl) })));
    [HttpGet("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Render(async () =>
    {
        var row = await departments.GetDetailsAsync(id, ct); if (row is null) return Missing(); if (row.IsDeleted) return ConflictNotice();
        return View("Form", new DepartmentForm { Code = row.Code, Name = row.Name, Description = row.Description, ExpectedUpdatedAt = row.UpdatedAt?.ToString("O"), ReturnUrl = Back(returnUrl), Original = row });
    });
    [HttpPost("Create")]
    public Task<IActionResult> Create(DepartmentForm model, CancellationToken ct) => Save(null, model, ct);
    [HttpPost("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, DepartmentForm model, CancellationToken ct) => Save(id, model, ct);
    private Task<IActionResult> Save(Guid? id, DepartmentForm model, CancellationToken ct) => Render(async () =>
    {
        if (id.HasValue) { model.Original = await departments.GetDetailsAsync(id.Value, ct); if (model.Original is null) return Missing(); if (model.Original.IsDeleted) return ConflictNotice(); }
        var version = Version(model.ExpectedUpdatedAt);
        if (ModelState.IsValid)
        {
            var result = await departments.SaveAsync(id, new(model.Code, model.Name, model.Description), version, ct);
            if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged) return Saved(result, model.ReturnUrl);
            if (result.Outcome == AcademicOutcome.Missing) return Missing();
            if (result.Outcome == AcademicOutcome.Conflict) { Response.StatusCode = 409; ModelState.AddModelError("", "Dữ liệu đã thay đổi. Nội dung chưa lưu được giữ lại; hãy tải bản mới."); ViewData["ReloadManagement"] = $"/Admin/Departments/{id}/Edit"; }
            else Errors(result);
        }
        model.ReturnUrl = Back(model.ReturnUrl); return View("Form", model);
    });
    [HttpGet("{id:guid}/Delete")]
    public Task<IActionResult> Delete([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Confirm(id, false, returnUrl, ct);
    [HttpGet("{id:guid}/Restore")]
    public Task<IActionResult> Restore([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Confirm(id, true, returnUrl, ct);
    private Task<IActionResult> Confirm(Guid id, bool restore, string? back, CancellationToken ct) => Render(async () =>
    {
        var row = await departments.GetDetailsAsync(id, ct); return row is null ? Missing() : View("~/Views/Shared/AcademicConfirm.cshtml", Confirmation(row, restore, Back(back)));
    });
    [HttpPost("{id:guid}/Delete")]
    public Task<IActionResult> Delete([FromRoute] Guid id, ManagementStateRequest model, CancellationToken ct) => Change(id, true, model, ct);
    [HttpPost("{id:guid}/Restore")]
    public Task<IActionResult> Restore([FromRoute] Guid id, ManagementStateRequest model, CancellationToken ct) => Change(id, false, model, ct);
    private Task<IActionResult> Change(Guid id, bool deleted, ManagementStateRequest model, CancellationToken ct) => Render(async () =>
    {
        var version = Version(model.ExpectedUpdatedAt); if (!ModelState.IsValid) return Notice(400, "Yêu cầu không hợp lệ", "Tải lại trang xác nhận.");
        var result = await departments.SetDeletedAsync(id, deleted, version, ct);
        if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged) return Saved(result, model.ReturnUrl);
        if (result.Outcome == AcademicOutcome.Missing) return Missing(); if (result.Outcome == AcademicOutcome.Conflict) return ConflictNotice();
        Errors(result); var row = await departments.GetDetailsAsync(id, ct); Response.StatusCode = 409;
        return row is null ? Missing() : View("~/Views/Shared/AcademicConfirm.cshtml", Confirmation(row, !deleted, Back(model.ReturnUrl)));
    });
    private static AcademicConfirmation Confirmation(DepartmentRow row, bool restore, string back) => new(
        restore ? "Khôi phục khoa" : "Xóa mềm khoa", row.Code, "Hồ sơ sinh viên, giảng viên, môn học và dữ liệu học tập được giữ nguyên.",
        !restore && !row.IsDeleted && (row.Students + row.Faculties + row.Courses) > 0 ? "Khoa còn hồ sơ hoặc môn chưa xóa; chưa thể xóa mềm." : null, row.UpdatedAt?.ToString("O"), back);
}
