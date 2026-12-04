using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SIMS.Application.Accounts;
using SIMS.Application.Courses;
using SIMS.Application.Notifications;

using SIMS.Application.Common;

namespace SIMS.Web.Models.Accounts;

public sealed class AccountForm
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, StringLength(128)] public string FirstName { get; set; } = "";
    [Required, StringLength(128)] public string LastName { get; set; } = "";
    [Required, RegularExpression("Student|Faculty")] public string Role { get; set; } = "Student";
    public Guid? ProfileId { get; set; }
    [BindNever] public IReadOnlyList<AcademicReference> Profiles { get; set; } = [];
}
public sealed record AccountList(AccountQuery Query, PageResult<AccountRow> Page, int PendingRequestsCount = 0, int PendingPasswordResetsCount = 0);
public sealed record AccountDetails(AccountRow Account, IReadOnlyList<AcademicReference> Students, IReadOnlyList<AcademicReference> Faculties, string? SetupLink = null, string? ResetLink = null, IReadOnlyList<EmailDeliverySummary>? EmailDeliveries = null);
public sealed class SetPasswordForm
{
    [Required, StringLength(450)] public string UserId { get; set; } = "";
    [Required, StringLength(4096)] public string Token { get; set; } = "";
    [Required, PasswordLength, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, PasswordLength, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
public sealed class ForgotPasswordForm
{
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ email tài khoản."), EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ."), StringLength(254)]
    public string Email { get; set; } = "";

    [StringLength(64, ErrorMessage = "Mã sinh viên / giảng viên tối đa 64 ký tự.")]
    public string? AcademicCode { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note { get; set; }
}
public sealed class ResetPasswordForm
{
    [Required, StringLength(450)] public string UserId { get; set; } = "";
    [Required, StringLength(4096)] public string Token { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới."), PasswordLength, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới."), PasswordLength, Compare(nameof(Password), ErrorMessage = "Xác nhận mật khẩu chưa khớp."), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}
public sealed class ChangePasswordForm
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại."), DataType(DataType.Password), StringLength(128)]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới."), PasswordLength, DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới."), PasswordLength, Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu xác nhận không khớp."), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    [StringLength(2048)]
    public string? ReturnUrl { get; set; }
}
public sealed record PasswordResetRequestList(
    PasswordResetQuery Query,
    PageResult<PasswordResetRequestRow> Page,
    PasswordResetCounts Counts,
    int PendingAccessRequestsCount = 0);
public sealed class ApprovePasswordResetForm
{
    [Required, StringLength(64)]
    public string ExpectedVersion { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu quản trị viên để xác nhận danh tính."), DataType(DataType.Password), StringLength(128)]
    public string AdminPassword { get; set; } = "";
}
public sealed class RejectPasswordResetForm
{
    [Required, StringLength(64)]
    public string ExpectedVersion { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập lý do từ chối."), StringLength(500, MinimumLength = 5, ErrorMessage = "Lý do từ chối từ 5 đến 500 ký tự.")]
    public string Reason { get; set; } = "";
}
public sealed record PasswordResetReviewViewModel(
    PasswordResetRequestDetails Details,
    ApprovePasswordResetForm ApproveForm,
    RejectPasswordResetForm RejectForm,
    int PendingAccessRequestsCount = 0,
    int PendingPasswordResetsCount = 0,
    string? ResetLink = null);
public sealed class RequestAccessForm
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên."), StringLength(128, ErrorMessage = "Họ và tên tối đa 128 ký tự.")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ email."), EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ."), StringLength(254)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn vai trò."), RegularExpression("Student|Faculty", ErrorMessage = "Vai trò chỉ hỗ trợ Student hoặc Faculty.")]
    public string RequestedRole { get; set; } = "Student";

    [Required(ErrorMessage = "Vui lòng nhập mã sinh viên hoặc mã giảng viên."), StringLength(64, MinimumLength = 2, ErrorMessage = "Mã học vụ cần từ 2 đến 64 ký tự.")]
    public string AcademicCode { get; set; } = "";

    public Guid? DepartmentId { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note { get; set; }

    [BindNever] public IReadOnlyList<DepartmentOption> Departments { get; set; } = [];
    [BindNever] public bool DepartmentRequired { get; set; }
    [BindNever] public Guid? SubmittedRequestId { get; set; }
    [BindNever] public string? SubmittedDepartmentLabel { get; set; }
}
public sealed record AccountAccessRequestList(
    AccessRequestQuery Query,
    PageResult<AccessRequestRow> Page,
    AccessRequestCounts Counts,
    IReadOnlyList<DepartmentOption> Departments,
    int PendingPasswordResetsCount = 0);
public sealed class ApproveAccessRequestForm
{
    [Required, StringLength(64)]
    public string ExpectedVersion { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu quản trị viên để xác nhận danh tính."), DataType(DataType.Password), StringLength(128)]
    public string AdminPassword { get; set; } = "";

    [StringLength(128, ErrorMessage = "Họ tối đa 128 ký tự.")]
    public string? LastName { get; set; }

    [StringLength(128, ErrorMessage = "Tên tối đa 128 ký tự.")]
    public string? FirstName { get; set; }
}
public sealed class RejectAccessRequestForm
{
    [Required, StringLength(64)]
    public string ExpectedVersion { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập lý do từ chối."), StringLength(500, MinimumLength = 5, ErrorMessage = "Lý do từ chối từ 5 đến 500 ký tự.")]
    public string Reason { get; set; } = "";
}
public sealed record AccountAccessRequestReviewViewModel(
    AccessRequestDetails Details,
    ApproveAccessRequestForm ApproveForm,
    RejectAccessRequestForm RejectForm,
    int PendingAccessRequestsCount = 0,
    int PendingPasswordResetsCount = 0);
