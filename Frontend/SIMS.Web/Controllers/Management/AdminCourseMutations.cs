using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Academics;
using SIMS.Application.Courses;
using SIMS.Web.Models;
using SIMS.Web.Models.Academics;

namespace SIMS.Web.Controllers;

public sealed partial class AdminCoursesController
{
    [HttpPost("Create")]
    public Task<IActionResult> Create(CourseForm model, CancellationToken ct) => Save(null, model, ct);
    [HttpPost("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, CourseForm model, CancellationToken ct) => Save(id, model, ct);
    private Task<IActionResult> Save(Guid? id, CourseForm model, CancellationToken ct) => Render(async () =>
    {
        if (id.HasValue) { model.Original = await courses.GetDetailsAsync(id.Value, ct); if (model.Original is null) return Missing(); if (model.Original.IsDeleted) return ConflictNotice(); }
        var version = Version(model.ExpectedUpdatedAt);
        if (ModelState.IsValid)
        {
            var result = await courses.SaveAsync(id, new(model.Code, model.Title, model.Description, model.Credits, model.DepartmentId, model.PrerequisiteCourseId), version, ct);
            if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged) return Saved(result, model.ReturnUrl);
            if (result.Outcome == AcademicOutcome.Missing) return Missing();
            if (result.Outcome == AcademicOutcome.Conflict) { Response.StatusCode = 409; ModelState.AddModelError("", "Môn đã thay đổi. Nội dung chưa lưu được giữ lại; hãy tải bản mới."); ViewData["ReloadManagement"] = $"/Admin/Courses/{id}/Edit"; }
            else Errors(result);
        }
        await Options(model, ct); return View("Form", model);
    });
    [HttpGet("{id:guid}/Delete")]
    public Task<IActionResult> Delete([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Confirm(id, false, returnUrl, ct);
    [HttpGet("{id:guid}/Restore")]
    public Task<IActionResult> Restore([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Confirm(id, true, returnUrl, ct);
    private Task<IActionResult> Confirm(Guid id, bool restore, string? back, CancellationToken ct) => Render(async () =>
    {
        var row = await courses.GetDetailsAsync(id, ct); return row is null ? Missing() : View("~/Views/Shared/AcademicConfirm.cshtml", Confirmation(row, restore, Back(back)));
    });
    [HttpPost("{id:guid}/Delete")]
    public Task<IActionResult> Delete([FromRoute] Guid id, ManagementStateRequest model, CancellationToken ct) => Change(id, true, model, ct);
    [HttpPost("{id:guid}/Restore")]
    public Task<IActionResult> Restore([FromRoute] Guid id, ManagementStateRequest model, CancellationToken ct) => Change(id, false, model, ct);
    private Task<IActionResult> Change(Guid id, bool deleted, ManagementStateRequest model, CancellationToken ct) => Render(async () =>
    {
        var version = Version(model.ExpectedUpdatedAt); if (!ModelState.IsValid) return Notice(400, "Yêu cầu không hợp lệ", "Tải lại trang xác nhận.");
        var result = await courses.SetDeletedAsync(id, deleted, version, ct);
        if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged) return Saved(result, model.ReturnUrl);
        if (result.Outcome == AcademicOutcome.Missing) return Missing(); if (result.Outcome == AcademicOutcome.Conflict) return ConflictNotice();
        Errors(result); var row = await courses.GetDetailsAsync(id, ct); Response.StatusCode = 409;
        return row is null ? Missing() : View("~/Views/Shared/AcademicConfirm.cshtml", Confirmation(row, !deleted, Back(model.ReturnUrl)));
    });
    private static AcademicConfirmation Confirmation(CourseRow row, bool restore, string back) => new(restore ? "Khôi phục môn" : "Xóa mềm môn", row.Code,
        "Đăng ký, điểm và phân công đã lưu giữ nguyên. Không xóa dữ liệu liên quan.", !restore && !row.IsDeleted && (row.Enrollments + row.Dependents) > 0 ? "Còn đăng ký hoặc môn phụ thuộc chưa xóa; chưa thể xóa mềm." : null, row.UpdatedAt?.ToString("O"), back);
}
