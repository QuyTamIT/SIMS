using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SIMS.Application.Courses;
using SIMS.Application.Common;

namespace SIMS.Web.Models.Academics;

public sealed class TeachingBatchLine
{
    public bool Selected { get; set; }
    public Guid CourseId { get; set; }
    [StringLength(64)] public string? ExpectedUpdatedAt { get; set; }
}
public sealed class TeachingBatchForm
{
    public Guid? FacultyId { get; set; }
    public bool Clear { get; set; }
    public bool ReplaceExisting { get; set; }
    public bool Confirm { get; set; }
    public List<TeachingBatchLine> Items { get; set; } = [];
}
public sealed record TeachingBatchPage(PageResult<CourseRow> Courses, CourseQuery Query, IReadOnlyList<DepartmentOption> Departments, IReadOnlyList<AcademicReference> Faculties);
