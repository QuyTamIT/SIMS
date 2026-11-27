using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SIMS.Application.Courses;
using SIMS.Application.Workflows;

namespace SIMS.Web.Models.Workflows;

public sealed class RegistrationForm
{
    public Guid? StudentId { get; set; }
    [Required] public Guid? CourseId { get; set; }
    [Required] public Guid? SemesterId { get; set; }
    [BindNever] public IReadOnlyList<AcademicReference> Students { get; set; } = Array.Empty<AcademicReference>();
    [BindNever] public IReadOnlyList<AcademicReference> Courses { get; set; } = Array.Empty<AcademicReference>();
    [BindNever] public IReadOnlyList<AcademicReference> Semesters { get; set; } = Array.Empty<AcademicReference>();
}
public sealed class GradeForm
{
    [Required(ErrorMessage = "Vui lòng nhập điểm."), Display(Name = "Điểm")] public decimal? Grade { get; set; }
    [StringLength(64)] public string? ExpectedUpdatedAt { get; set; }
    [BindNever, ValidateNever] public EnrollmentRow Row { get; set; } = null!;
    [BindNever, ValidateNever] public GradePolicy Policy { get; set; } = null!;
    [BindNever] public IReadOnlyList<AuditEntry> History { get; set; } = Array.Empty<AuditEntry>();
}
