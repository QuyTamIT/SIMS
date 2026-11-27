using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SIMS.Application.Common;
using SIMS.Application.Courses;

namespace SIMS.Web.Models.Academics;

public class CourseForm
{
    [Required(ErrorMessage = "Vui lòng nhập mã môn."), Display(Name = "Mã môn")] public string Code { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập tên môn."), Display(Name = "Tên môn")] public string Title { get; set; } = "";
    [Display(Name = "Mô tả")] public string? Description { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập tín chỉ."), Display(Name = "Tín chỉ")] public int? Credits { get; set; }
    [Required(ErrorMessage = "Vui lòng chọn khoa."), Display(Name = "Khoa")] public Guid? DepartmentId { get; set; }
    public Guid? PrerequisiteCourseId { get; set; }
    [StringLength(64)] public string? ExpectedUpdatedAt { get; set; }
    [StringLength(2048)] public string? ReturnUrl { get; set; }
    [BindNever] public CourseRow? Original { get; set; }
    [BindNever] public IReadOnlyList<DepartmentOption> Departments { get; set; } = Array.Empty<DepartmentOption>();
    [BindNever] public IReadOnlyList<AcademicReference> Prerequisites { get; set; } = Array.Empty<AcademicReference>();
}
public sealed record CourseList(CourseQuery Query, PageResult<CourseRow> Page, IReadOnlyList<DepartmentOption> Departments, IReadOnlyList<AcademicReference> Faculties);
public sealed record ReferencePicker(string Name, string Label, string Kind, Guid? Value, IReadOnlyList<AcademicReference> Options, Guid? ExceptId = null,string Endpoint="/Admin/Courses/References");
