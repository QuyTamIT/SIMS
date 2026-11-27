using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SIMS.Application.Common;
using SIMS.Application.Faculties;

namespace SIMS.Web.Models.Faculties;

public class FacultyFormFields
{
    [Required(ErrorMessage = "Vui lòng nhập học vị / chức danh."), Display(Name = "Học vị / chức danh (Title)")]
    public string Title { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập ngày tuyển dụng."), DataType(DataType.Date), Display(Name = "Ngày tuyển dụng")]
    public DateTime? HireDate { get; set; }
    [Required(ErrorMessage = "Vui lòng chọn khoa."), Display(Name = "Khoa")]
    public Guid? DepartmentId { get; set; }
    [StringLength(450)] public string? UserId { get; set; }
    [StringLength(2048)] public string? ReturnUrl { get; set; }
    [BindNever] public IReadOnlyList<DepartmentOption> Departments { get; set; } = Array.Empty<DepartmentOption>();
    [BindNever] public bool HasLinkedAccount { get; set; }
    [BindNever] public string? LinkedAccount { get; set; }
    [BindNever] public bool LegacyTitle { get; set; }
}
public sealed class CreateFacultyViewModel : FacultyFormFields
{
    public SIMS.Web.Models.Accounts.AccountProvisionFields Account{get;set;}=new();
    [Required(ErrorMessage = "Vui lòng nhập mã giảng viên."), StringLength(64), Display(Name = "Mã giảng viên")]
    public string Code { get; set; } = string.Empty;
}
public sealed class EditFacultyViewModel : FacultyFormFields
{
    [StringLength(64)] public string? ExpectedUpdatedAt { get; set; }
}
public sealed record FacultyListViewModel(FacultyListQuery Query, PageResult<FacultySummary> Page, IReadOnlyList<DepartmentOption> Departments);
public sealed record FacultyConfirmation(FacultyDetails Faculty, bool Restore, string? ExpectedUpdatedAt, string ReturnUrl);
public static class FacultyLinks
{
    public static string List(FacultyListQuery query) => "/Admin/Faculties" + QueryString.Create(new Dictionary<string, string?> {
        ["Search"]=query.Search, ["DepartmentId"]=query.DepartmentId?.ToString(), ["Status"]=query.Status, ["Sort"]=query.Sort,
        ["Descending"]=query.Descending.ToString(), ["Page"]=query.Page.ToString(), ["PageSize"]=query.PageSize.ToString()
    });
    public static string Screen(Guid id, string action, string? back) => "/Admin/Faculties/" + id + (action.Length == 0 ? "" : "/" + action) + QueryString.Create("ReturnUrl", back ?? "");
}
