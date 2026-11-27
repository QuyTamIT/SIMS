using SIMS.Application.Common;
using SIMS.Application.Transfers;
using SIMS.Application.Academics;
using System.Globalization;

namespace SIMS.Application.Workflows;

public interface IWorkflowReports
{
    Task<TransferTable> GradesAsync(WorkflowActor actor, EnrollmentQuery query, CancellationToken ct = default);
}
public sealed class WorkflowReports(IWorkflowStore store, IAcademicTransactions transactions) : IWorkflowReports
{
    public async Task<TransferTable> GradesAsync(WorkflowActor actor, EnrollmentQuery query, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        var result = new List<IReadOnlyList<string>>(); var page = 1;
        do
        {
            var data = await store.ListAsync(actor, query with { Page = page, PageSize = 50 }, ct);
            if (data.Page.Total > 5000) throw new ManagementInputException("Báo cáo tối đa 5.000 dòng; thu hẹp bộ lọc.");
            result.AddRange(data.Page.Rows.Select(r => (IReadOnlyList<string>)new[] { r.StudentCode, r.StudentName ?? "", r.CourseCode, r.Course, r.Semester,
                r.Grade?.ToString("R", CultureInfo.InvariantCulture) ?? "", r.IsDeleted ? "Đã hủy" : "Chưa hủy" }));
            if (page >= data.Page.Pages) break; page++;
        } while (page <= 100);
        await tx.CommitAsync(ct);
        return new(new[] { "StudentCode", "StudentName", "CourseCode", "CourseTitle", "Semester", "Grade", "Status" }, result);
    }
}
