using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SIMS.Application.Workflows;

namespace SIMS.Web.Models.Workflows;

public sealed class GradeBatchLine
{
    public Guid EnrollmentId { get; set; }
    [StringLength(24)] public string? Grade { get; set; }
    [StringLength(64)] public string? ExpectedUpdatedAt { get; set; }
}
public sealed class GradeBatchForm
{
    public Guid CourseId { get; set; }
    public Guid SemesterId { get; set; }
    public List<GradeBatchLine> Items { get; set; } = [];
    public bool Confirm { get; set; }
    [BindNever, ValidateNever] public EnrollmentPage Data { get; set; } = null!;
    [BindNever, ValidateNever] public GradePolicy Policy { get; set; } = null!;
}
