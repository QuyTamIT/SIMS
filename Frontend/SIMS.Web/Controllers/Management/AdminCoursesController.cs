using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Courses;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Models.Academics;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Administrator)]
[Route("Admin/Courses")]
[AutoValidateAntiforgeryToken]
public sealed partial class AdminCoursesController(ICourseManagementService courses, ITeachingAssignmentService assignments, UserManager<AppUser> users, ILogger<AdminCoursesController> logger)
    : AdminAcademicControllerBase(users, logger, ManagementSection.Courses)
{
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] CourseQuery query, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid) return Notice(400, "Bộ lọc không hợp lệ", "Kiểm tra lại bộ lọc môn học.");
        var page = await courses.GetListAsync(query, ct);
        return View(new CourseList(query with { Page = page.Number }, page, await courses.GetDepartmentsAsync(ct), await courses.ReferencesAsync("faculty", null, currentId: query.FacultyId, ct: ct)));
    });
    [HttpGet("{id:guid}")]
    public Task<IActionResult> Details([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Render(async () =>
    {
        var row = await courses.GetDetailsAsync(id, ct); ViewData["ReturnUrl"] = Back(returnUrl); return row is null ? Missing() : View(row);
    });
    [HttpGet("References")]
    public Task<IActionResult> References(string kind, string? query, Guid? exceptId, Guid? currentId, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid) return Notice(400, "Yêu cầu không hợp lệ", "Tham chiếu không hợp lệ.");
        return Json(await courses.ReferencesAsync(kind, query, exceptId, currentId, ct));
    });
    [HttpGet("Create")]
    public Task<IActionResult> Create(string? returnUrl, CancellationToken ct) => Render(async () =>
    {
        var model = new CourseForm { ReturnUrl = Back(returnUrl) }; await Options(model, ct); return View("Form", model);
    });
    [HttpGet("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, string? returnUrl, CancellationToken ct) => Render(async () =>
    {
        var row = await courses.GetDetailsAsync(id, ct); if (row is null) return Missing(); if (row.IsDeleted) return ConflictNotice();
        var model = new CourseForm
        {
            Code = row.Code,
            Title = row.Title,
            Description = row.Description,
            Credits = row.Credits,
            DepartmentId = row.DepartmentId,
            PrerequisiteCourseId = row.PrerequisiteCourseId,
            ExpectedUpdatedAt = row.UpdatedAt?.ToString("O"),
            Original = row,
            ReturnUrl = Back(returnUrl)
        };
        await Options(model, ct); return View("Form", model);
    });
    private async Task Options(CourseForm model, CancellationToken ct)
    {
        model.Departments = await courses.GetDepartmentsAsync(ct); model.ReturnUrl = Back(model.ReturnUrl);
        model.Prerequisites = await courses.ReferencesAsync("prerequisite", null, model.Original?.Id, model.PrerequisiteCourseId, ct);
    }
}
