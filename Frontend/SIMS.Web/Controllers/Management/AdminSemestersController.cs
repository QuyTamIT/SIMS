using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Semesters;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Administrator)]
[AutoValidateAntiforgeryToken]
[Route("Admin/Semesters")]
public sealed class AdminSemestersController(
    ISemesterNamingStore semesters, UserManager<AppUser> users, ILogger<AdminSemestersController> logger)
    : AdminManagementControllerBase(users, logger, ManagementSection.Semesters)
{
    [HttpGet("")]
    public Task<IActionResult> Index(CancellationToken ct) =>
        Render(async () => View(await semesters.ListAsync(ct)));

    [HttpPost("{id:guid}/Rename")]
    public Task<IActionResult> Rename(
        [FromRoute] Guid id,
        [FromForm, Required, StringLength(256)] string expectedName,
        [FromForm, Required, StringLength(12)] string season,
        [FromForm, Range(1900, 9999)] int year,
        CancellationToken ct) => Render(async () =>
    {
        if (!ModelState.IsValid)
            return Notice(400, "Tên học kỳ không hợp lệ", "Chọn Spring, Summer, Fall hoặc Winter và nhập năm từ 1900 đến 9999.");

        var result = await semesters.RenameAsync(id, expectedName, season, year, ct);
        if (result == SemesterRenameResult.Saved)
        {
            TempData["SemesterNamingSuccess"] = "Đã cập nhật tên học kỳ cho cả ba vai trò.";
            return RedirectToAction(nameof(Index));
        }

        return result switch
        {
            SemesterRenameResult.Missing => Missing(),
            SemesterRenameResult.Conflict => Notice(409, "Học kỳ vừa thay đổi", "Tải lại danh sách trước khi lưu tên mới."),
            SemesterRenameResult.Duplicate => Notice(409, "Tên học kỳ đã tồn tại", "Chọn mùa hoặc năm khác."),
            _ => Notice(400, "Tên học kỳ không hợp lệ", "Chọn Spring, Summer, Fall hoặc Winter và nhập năm hợp lệ.")
        };
    });
}
