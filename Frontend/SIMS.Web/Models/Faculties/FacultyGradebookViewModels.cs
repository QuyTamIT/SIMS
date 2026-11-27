using SIMS.Application.Workflows;
using SIMS.Web.Models.Workflows;

namespace SIMS.Web.Models.Faculties;

public sealed class FacultyGradebookViewModel
{
    public required EnrollmentPage Data { get; init; }
    public required GradePolicy Policy { get; init; }
    public string ActiveTab { get; init; } = "entry"; // "entry" or "history"
    public long TotalCount { get; init; }
    public long GradedCount { get; init; }
    public long UngradedCount { get; init; }
    public double ProgressRate { get; init; }
    public Guid? SelectedCourseId { get; init; }
    public Guid? SelectedSemesterId { get; init; }
    public string? SelectedCourseName { get; init; }
    public string? SelectedSemesterName { get; init; }
    public List<GradeBatchLine> BatchItems { get; init; } = [];
    public IReadOnlyList<EnrollmentRow> HistoryRows { get; init; } = [];
    public bool CanBatchSave => SelectedCourseId.HasValue && SelectedSemesterId.HasValue && Policy.AllowWrites && BatchItems.Count > 0;
}

public sealed class FacultyGradeDetailViewModel
{
    public required EnrollmentRow Row { get; init; }
    public required GradePolicy Policy { get; init; }
    public string? ExpectedUpdatedAt { get; init; }
    public IReadOnlyList<AuditEntry> History { get; init; } = [];
    public decimal? Grade { get; set; }
    public bool Enabled { get; init; }
}

