using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Academics;
using SIMS.Web.Models.Academics;

namespace SIMS.Web.Controllers;

public sealed partial class AdminCoursesController
{
    [HttpGet("{id:guid}/Assignment")]
    public Task<IActionResult> Assignment([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Render(async () =>
    {
        var row = await courses.GetDetailsAsync(id, ct); if (row is null) return Missing();
        var model = new AssignmentForm { Original = row, AssignedFacultyId = row.AssignedFacultyId, ExpectedUpdatedAt = row.UpdatedAt?.ToString("O"), ReturnUrl = Back(returnUrl) };
        model.Faculties = await courses.ReferencesAsync("faculty", null, currentId: model.AssignedFacultyId, ct: ct); return View(model);
    });
    [HttpPost("{id:guid}/Assignment")]
    public Task<IActionResult> Assignment([FromRoute] Guid id, AssignmentForm model, CancellationToken ct) => Render(async () =>
    {
        var row = await courses.GetDetailsAsync(id, ct); if (row is null) return Missing(); model.Original = row;
        var version = Version(model.ExpectedUpdatedAt);
        if (ModelState.IsValid)
        {
            var result = await assignments.AssignAsync(id, model.AssignedFacultyId, version, ct);
            if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged) return Saved(result, model.ReturnUrl);
            if (result.Outcome == AcademicOutcome.Missing) return Missing();
            if (result.Outcome == AcademicOutcome.Conflict) { Response.StatusCode = 409; ModelState.AddModelError("", "Phân công đã thay đổi hoặc môn đã xóa. Tải bản mới trước khi tiếp tục."); ViewData["ReloadManagement"] = $"/Admin/Courses/{id}/Assignment"; }
            else Errors(result);
        }
        model.ReturnUrl = Back(model.ReturnUrl); model.Faculties = await courses.ReferencesAsync("faculty", null, currentId: model.AssignedFacultyId, ct: ct); return View(model);
    });
}
