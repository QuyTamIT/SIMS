using SIMS.Application.Common;
using SIMS.Application.Workflows;
namespace SIMS.Web.Models.Workflows;
public sealed record TransferExportOptions(IReadOnlyList<DepartmentOption> Departments,IReadOnlyList<WorkflowOption> Courses,IReadOnlyList<WorkflowOption> Semesters);
