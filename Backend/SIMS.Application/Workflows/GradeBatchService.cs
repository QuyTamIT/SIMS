using SIMS.Application.Academics;

namespace SIMS.Application.Workflows;

public sealed record GradeBatchItem(Guid EnrollmentId, decimal? Grade, DateTime? ExpectedUpdatedAt);
public sealed class GradeBatchException(AcademicResult result) : Exception("The grade batch must roll back.")
{
    public AcademicResult Result { get; } = result;
}
public interface IGradeBatchService
{
    Task<AcademicResult> SaveAsync(WorkflowActor actor, Guid courseId, Guid semesterId, IReadOnlyList<GradeBatchItem> items, CancellationToken ct = default);
}

public sealed class GradeBatchService(IWorkflowStore store, IAcademicWorkflowService workflows, IAcademicTransactions transactions, GradePolicy policy) : IGradeBatchService
{
    public async Task<AcademicResult> SaveAsync(WorkflowActor actor, Guid courseId, Guid semesterId, IReadOnlyList<GradeBatchItem> items, CancellationToken ct = default)
    {
        if (items.Count is < 1 or > 50 || items.Select(i => i.EnrollmentId).Distinct().Count() != items.Count || courseId == Guid.Empty || semesterId == Guid.Empty)
            return Invalid("", "Danh sách không hợp lệ; tối đa 50 đăng ký khác nhau trong một môn và học kỳ.");
        await using var tx = await transactions.BeginAsync(ct);
        if (actor.Role is not ("Administrator" or "Faculty") || !await store.AuthorizedAsync(actor, ct)) return new(AcademicOutcome.Missing);
        // Preflight every posted row in the same transaction, including unchanged rows.
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index]; var row = await store.DetailsAsync(actor, item.EnrollmentId, ct);
            if (row == null || row.CourseId != courseId || row.SemesterId != semesterId) return new(AcademicOutcome.Missing);
            if (row.UpdatedAt != item.ExpectedUpdatedAt || row.IsDeleted || !row.RelatedAvailable || !row.SemesterActive) return new(AcademicOutcome.Conflict);
            if (item.Grade.HasValue && (!policy.AllowWrites || !policy.Accepts(item.Grade.Value)))
                return Invalid($"Items[{index}].Grade", $"Điểm từ {policy.Minimum} đến {policy.Maximum}, tối đa {policy.DecimalPlaces} chữ số thập phân; chính sách ghi điểm phải được bật.");
        }
        var changed = false;
        foreach (var item in items.Where(i => i.Grade.HasValue))
        {
            var result = await workflows.GradeAsync(actor, item.EnrollmentId, item.Grade, item.ExpectedUpdatedAt, ct);
            if (result.Outcome is not (AcademicOutcome.Saved or AcademicOutcome.Unchanged)) throw new GradeBatchException(result);
            changed |= result.Outcome == AcademicOutcome.Saved;
        }
        await tx.CommitAsync(ct); return new(changed ? AcademicOutcome.Saved : AcademicOutcome.Unchanged);
    }
    private static AcademicResult Invalid(string field, string message) => new(AcademicOutcome.Invalid, Errors: new Dictionary<string, string> { [field] = message });
}
