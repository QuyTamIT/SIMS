using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SIMS.Application.Courses;

namespace SIMS.Web.Models.Academics;

public sealed class AssignmentForm
{
    public Guid? AssignedFacultyId { get; set; }
    [StringLength(64)] public string? ExpectedUpdatedAt { get; set; }
    [StringLength(2048)] public string? ReturnUrl { get; set; }
    [BindNever, ValidateNever] public CourseRow Original { get; set; } = null!;
    [BindNever] public IReadOnlyList<AcademicReference> Faculties { get; set; } = Array.Empty<AcademicReference>();
}
