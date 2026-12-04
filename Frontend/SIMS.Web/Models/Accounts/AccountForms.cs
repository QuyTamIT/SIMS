using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SIMS.Application.Accounts;
using SIMS.Application.Courses;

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
public sealed record AccountList(AccountQuery Query, PageResult<AccountRow> Page, int PendingRequestsCount = 0);
public sealed record AccountDetails(AccountRow Account, IReadOnlyList<AcademicReference> Students, IReadOnlyList<AcademicReference> Faculties, string? SetupLink = null);
public sealed class SetPasswordForm
{
    [Required, StringLength(450)] public string UserId { get; set; } = "";
    [Required, StringLength(4096)] public string Token { get; set; } = "";
    [Required, PasswordLength, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, PasswordLength, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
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
    IReadOnlyList<DepartmentOption> Departments);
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
    RejectAccessRequestForm RejectForm);
