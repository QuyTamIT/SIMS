using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SIMS.Application.Departments;

namespace SIMS.Web.Models.Academics;

public sealed class DepartmentForm
{
    [Required(ErrorMessage = "Vui lòng nhập mã khoa."), Display(Name = "Mã khoa")] public string Code { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập tên khoa."), Display(Name = "Tên khoa")] public string Name { get; set; } = "";
    [Display(Name = "Mô tả")] public string? Description { get; set; }
    [StringLength(64)] public string? ExpectedUpdatedAt { get; set; }
    [StringLength(2048)] public string? ReturnUrl { get; set; }
    [BindNever] public DepartmentRow? Original { get; set; }
}
public sealed record AcademicConfirmation(string Title, string Code, string Description, string? BlockReason, string? ExpectedUpdatedAt, string ReturnUrl);
