using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Departments;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Administrator)]
[Route("Admin/Departments")]
[AutoValidateAntiforgeryToken]
public sealed partial class AdminDepartmentsController(IDepartmentManagementService departments, UserManager<AppUser> users, ILogger<AdminDepartmentsController> logger)
    : AdminAcademicControllerBase(users, logger, ManagementSection.Departments)
{
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] DepartmentQuery query, CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid) return Notice(400, "Bộ lọc không hợp lệ", "Kiểm tra lại giá trị tìm kiếm và phân trang.");
        var page = await departments.GetListAsync(query, ct);
        return View(new Models.Academics.DepartmentList(query with { Page = page.Number }, page));
    });
}
