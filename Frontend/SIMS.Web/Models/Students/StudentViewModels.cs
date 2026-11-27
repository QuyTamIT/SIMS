using SIMS.Application.Common;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SIMS.Application.Students;

namespace SIMS.Web.Models.Students;

public class StudentFormFields
{
    [Required(ErrorMessage = "Vui lòng nhập ngày sinh."), DataType(DataType.Date), Display(Name = "Ngày sinh")]
    public DateTime? DateOfBirth { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ."), Display(Name = "Địa chỉ")]
    public string Address { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập ngày nhập học."), DataType(DataType.Date), Display(Name = "Ngày nhập học")]
    public DateTime? EnrollmentDate { get; set; }
    [Required(ErrorMessage = "Vui lòng chọn khoa."), Display(Name = "Khoa")]
    public Guid? DepartmentId { get; set; }
    [StringLength(450, ErrorMessage = "Tài khoản không hợp lệ.")]
    public string? UserId { get; set; }
    [StringLength(2048)] public string? ReturnUrl { get; set; }
    [BindNever] public IReadOnlyList<DepartmentOption> Departments { get; set; } = Array.Empty<DepartmentOption>();
    [BindNever] public string? LinkedAccount { get; set; }
    [BindNever] public bool HasLinkedAccount { get; set; }
    [BindNever] public bool LegacyAddress { get; set; }
}

public sealed class CreateStudentViewModel : StudentFormFields
{
    public SIMS.Web.Models.Accounts.AccountProvisionFields Account{get;set;}=new();
    [Required(ErrorMessage = "Vui lòng nhập mã sinh viên."), StringLength(64, ErrorMessage = "Mã sinh viên tối đa 64 ký tự."), Display(Name = "Mã sinh viên")]
    public string Code { get; set; } = string.Empty;
}

public sealed class EditStudentViewModel : StudentFormFields
{
    [StringLength(64)] public string? ExpectedUpdatedAt { get; set; }
}
public sealed record StudentListViewModel(StudentListQuery Query, PageResult<StudentSummary> Page, IReadOnlyList<DepartmentOption> Departments);
public sealed record StudentConfirmation(StudentDetails Student, bool Restore, string? ExpectedUpdatedAt, string ReturnUrl);

public static class StudentLinks
{
    public static string List(StudentListQuery query) => "/Admin/Students" + QueryString.Create(new Dictionary<string, string?>
    {
        ["Search"] = query.Search, ["DepartmentId"] = query.DepartmentId?.ToString(), ["Status"] = query.Status,
        ["Sort"] = query.Sort, ["Descending"] = query.Descending.ToString(), ["Page"] = query.Page.ToString(), ["PageSize"] = query.PageSize.ToString()
    });
    public static string Screen(Guid id, string action, string? returnUrl) => "/Admin/Students/" + id +
        (string.IsNullOrEmpty(action) ? "" : "/" + action) + QueryString.Create("ReturnUrl", returnUrl ?? string.Empty);
}
