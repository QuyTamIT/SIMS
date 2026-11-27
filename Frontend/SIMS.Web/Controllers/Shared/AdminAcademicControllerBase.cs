using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Academics;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

public abstract class AdminAcademicControllerBase(UserManager<AppUser> users, ILogger logger, ManagementSection section)
    : AdminManagementControllerBase(users, logger, section)
{
    protected DateTime? Version(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        if (DateTime.TryParseExact(value, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var result)) return result;
        ModelState.AddModelError("ExpectedUpdatedAt", "Phiên bản không hợp lệ; hãy tải lại dữ liệu."); return null;
    }
    protected void Errors(AcademicResult result)
    {
        if (result.Errors != null) foreach (var (field, message) in result.Errors) ModelState.AddModelError(field, message);
    }
    protected IActionResult ConflictNotice() => Notice(409, "Dữ liệu đã thay đổi", "Hồ sơ đã thay đổi hoặc không còn phù hợp. Hãy tải lại trước khi tiếp tục.");
    protected IActionResult Saved(AcademicResult result, string? back)
    {
        TempData["ManagementSuccess"] = result.Outcome == AcademicOutcome.Unchanged ? "Không có thay đổi mới." : "Đã lưu thay đổi.";
        return LocalRedirect(Back(back));
    }
}
