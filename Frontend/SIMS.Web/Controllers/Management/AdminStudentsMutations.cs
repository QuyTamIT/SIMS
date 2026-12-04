using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Students;
using SIMS.Web.Models.Students;
using SIMS.Web.Models;
using SIMS.Application.Accounts;
using SIMS.Application.Academics;

namespace SIMS.Web.Controllers;

public sealed partial class AdminStudentsController
{
    [HttpPost("Create")]
    public Task<IActionResult> Create(CreateStudentViewModel model, CancellationToken cancellationToken) => Render(async () =>
    {
        if (ModelState.IsValid)
        {
            if (model.Account.Enabled)
            {
                try
                {
                    var provisioned = await provisioning.StudentAsync(CurrentUserId, new(model.Code, WriteData(model)), new(model.Account.Email!, model.Account.FirstName!, model.Account.LastName!, "Student", null), cancellationToken);
                    if (provisioned.Result.Outcome == AcademicOutcome.Saved)
                    {
                        TempData["ManagementSuccess"] = "Đã tạo hồ sơ và tài khoản sinh viên. Hãy cấp liên kết đặt mật khẩu để hoàn tất kích hoạt.";
                        return Redirect("/Admin/Accounts/" + Uri.EscapeDataString(provisioned.AccountId!) + "/Details");
                    }
                    if (provisioned.Result.Errors != null) foreach (var (key, message) in provisioned.Result.Errors) ModelState.AddModelError(key, StudentMessage(message));
                    else ModelState.AddModelError("", "Chưa thể cấp tài khoản. Vui lòng kiểm tra thông tin và thử lại.");
                }
                catch (ProfileProvisionException error)
                {
                    if (error.Result.Errors != null) foreach (var (key, message) in error.Result.Errors) ModelState.AddModelError(key, StudentMessage(message));
                    else ModelState.AddModelError("", "Chưa thể cấp tài khoản. Vui lòng kiểm tra thông tin và thử lại.");
                }
                await Options(model, null, cancellationToken); return View(model);
            }
            var result = await students.CreateAsync(new(model.Code, WriteData(model)), cancellationToken);
            if (result.Outcome == StudentOutcome.Saved) return Success(result, model.ReturnUrl);
            AddErrors(result);
        }
        await Options(model, null, cancellationToken);
        return View(model);
    });

    [HttpPost("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, EditStudentViewModel model, CancellationToken cancellationToken) => Render(async () =>
    {
        var data = await students.GetDetailsAsync(id, cancellationToken: cancellationToken);
        if (data is null) return Missing();
        if (data.Profile.IsDeleted) return ConflictNotice();
        var version = ParseVersion(model.ExpectedUpdatedAt);
        if (ModelState.IsValid)
        {
            var result = await students.EditAsync(id, new(WriteData(model), version), cancellationToken);
            if (result.Outcome is StudentOutcome.Saved or StudentOutcome.Unchanged) return Success(result, model.ReturnUrl);
            if (result.Outcome == StudentOutcome.Missing) return Missing();
            if (result.Outcome == StudentOutcome.Conflict)
            {
                Response.StatusCode = 409;
                ModelState.AddModelError(string.Empty, "Hồ sơ đã thay đổi ở phiên khác. Nội dung bạn nhập được giữ ở đây; tải bản mới trước khi tiếp tục.");
                ViewData["ReloadManagement"] = StudentLinks.Screen(id, "Edit", Back(model.ReturnUrl));
                await Options(model, data, cancellationToken);
                return View(model);
            }
            AddErrors(result);
        }
        await Options(model, data, cancellationToken);
        return View(model);
    });

    [HttpPost("{id:guid}/Delete")]
    public Task<IActionResult> Delete([FromRoute] Guid id, ManagementStateRequest request, CancellationToken cancellationToken)
        => ChangeState(id, true, request, cancellationToken);
    [HttpPost("{id:guid}/Restore")]
    public Task<IActionResult> Restore([FromRoute] Guid id, ManagementStateRequest request, CancellationToken cancellationToken)
        => ChangeState(id, false, request, cancellationToken);

    private Task<IActionResult> ChangeState(Guid id, bool deleted, ManagementStateRequest request, CancellationToken cancellationToken) => Render(async () =>
    {
        var version = ParseVersion(request.ExpectedUpdatedAt);
        if (!ModelState.IsValid) return Notice(400, "Yêu cầu không hợp lệ", "Phiên bản hồ sơ hoặc đường dẫn không hợp lệ. Vui lòng tải lại.");
        var result = await students.SetDeletedAsync(id, deleted, version, cancellationToken);
        if (result.Outcome == StudentOutcome.Missing) return Missing();
        if (result.Outcome == StudentOutcome.Conflict) return ConflictNotice();
        if (result.Outcome is StudentOutcome.Saved or StudentOutcome.Unchanged)
        {
            TempData["ManagementSuccess"] = result.Outcome == StudentOutcome.Unchanged ? "Trạng thái hồ sơ đã phù hợp; không có thay đổi mới." : deleted ? "Đã xóa hồ sơ. Dữ liệu học tập được giữ nguyên." : "Đã khôi phục hồ sơ.";
            return deleted ? LocalRedirect(Back(request.ReturnUrl)) : Redirect(StudentLinks.Screen(id, "", Back(request.ReturnUrl)));
        }
        AddErrors(result);
        var data = await students.GetDetailsAsync(id, cancellationToken: cancellationToken);
        if (data is null) return Missing();
        Response.StatusCode = 409;
        return View("Confirm", new StudentConfirmation(data, !deleted, request.ExpectedUpdatedAt, Back(request.ReturnUrl)));
    });

    private IActionResult Success(StudentMutationResult result, string? returnUrl)
    {
        TempData["ManagementSuccess"] = result.Outcome == StudentOutcome.Unchanged ? "Hồ sơ không có thay đổi mới." : "Đã lưu hồ sơ sinh viên.";
        return Redirect(StudentLinks.Screen(result.Id!.Value, "", Back(returnUrl)));
    }
    private IActionResult ConflictNotice() => Notice(409, "Hồ sơ đã thay đổi", "Hồ sơ đã bị sửa hoặc xóa ở phiên khác. Vui lòng tải lại dữ liệu trước khi tiếp tục; thay đổi chưa được ghi đè.");
    private void AddErrors(StudentMutationResult result)
    {
        if (result.Errors is not null) foreach (var (field, message) in result.Errors) ModelState.AddModelError(field, StudentMessage(message));
    }
    // Translate messages at the MVC boundary. The application still owns validation.
    private static string StudentMessage(string message) => message switch
    {
        "Mã sinh viên đã được sử dụng, kể cả hồ sơ đã xóa mềm." =>
            "Mã sinh viên đã được sử dụng. Vui lòng chọn mã khác.",
        "Tài khoản phải hoạt động, có role Student và chưa liên kết hồ sơ khác (kể cả đã xóa)." =>
            "Chọn tài khoản sinh viên đang hoạt động và chưa liên kết với hồ sơ khác.",
        "Mã sinh viên đang xung đột với hồ sơ khác. Cần xử lý dữ liệu ngoài module này." =>
            "Mã sinh viên trùng với hồ sơ khác. Hãy kiểm tra hai hồ sơ trước khi tiếp tục.",
        _ => message
    };

    private DateTime? ParseVersion(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        if (DateTime.TryParseExact(value, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var version)) return version;
        ModelState.AddModelError("ExpectedUpdatedAt", "Phiên bản hồ sơ không hợp lệ; vui lòng tải lại trang.");
        return null;
    }
    private static StudentWriteData WriteData(StudentFormFields fields)
        => new(fields.DateOfBirth, fields.Address, fields.EnrollmentDate, fields.DepartmentId, fields.UserId);
}
