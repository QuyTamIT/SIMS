using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Academics;
using SIMS.Application.Workflows;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Models.Faculties;
using SIMS.Web.Models.Workflows;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize(Roles = DashboardRoutes.Administrator), Route("Admin/Grades")]
public sealed class AdminGradesController(IAcademicWorkflowService workflows, GradePolicy policy, UserManager<AppUser> users, ILogger<AdminGradesController> logger)
    : WorkflowGradesControllerBase(workflows, policy, users, logger, DashboardRoutes.Administrator, ManagementSection.Grades);

[Authorize(Roles = DashboardRoutes.Faculty), Route("Faculty/Grades"), AutoValidateAntiforgeryToken]
public sealed class FacultyGradesController(IAcademicWorkflowService workflows, GradePolicy policy, UserManager<AppUser> users, ILogger<FacultyGradesController> logger)
    : DashboardControllerBase(users, logger)
{
    private WorkflowActor Actor => new(CurrentUserId, DashboardRoutes.Faculty);
    private const string Root = "/Faculty/Grades";

    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] EnrollmentQuery query, [FromQuery] string? tab, CancellationToken ct) => RenderDashboard(DashboardRoutes.Faculty, async () =>
    {
        var effectiveTab = tab == "history" ? "history" : "entry";
        var effectiveQuery = effectiveTab == "history" && query.Graded == "all"
            ? query with { Graded = "yes" }
            : query;

        var data = await workflows.ListAsync(Actor, effectiveQuery, ct);

        // Calculate actual totals for graded and ungraded within current filter scope
        var gradedResult = await workflows.ListAsync(Actor, effectiveQuery with { Graded = "yes", Page = 1, PageSize = 10 }, ct);
        var ungradedResult = await workflows.ListAsync(Actor, effectiveQuery with { Graded = "no", Page = 1, PageSize = 10 }, ct);
        var gradedCount = (long)gradedResult.Page.Total;
        var ungradedCount = (long)ungradedResult.Page.Total;
        var totalCount = gradedCount + ungradedCount;
        var progressRate = totalCount > 0 ? Math.Round((double)gradedCount * 100.0 / totalCount, 1) : 0.0;

        var selectedCourseName = query.CourseId.HasValue
            ? data.Courses.FirstOrDefault(c => c.Id == query.CourseId.Value)?.Label
            : null;
        var selectedSemesterName = query.SemesterId.HasValue
            ? data.Semesters.FirstOrDefault(s => s.Id == query.SemesterId.Value)?.Label
            : null;

        var batchItems = query.CourseId.HasValue && query.SemesterId.HasValue
            ? data.Page.Rows.Select(r => new GradeBatchLine
            {
                EnrollmentId = r.Id,
                ExpectedUpdatedAt = r.UpdatedAt?.ToString("O"),
                Grade = r.Grade?.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
            }).ToList()
            : new List<GradeBatchLine>();

        var historyRows = effectiveTab == "history"
            ? data.Page.Rows
            : data.Page.Rows.Where(r => r.Grade.HasValue).ToList();

        return new FacultyGradebookViewModel
        {
            Data = data,
            Policy = policy,
            ActiveTab = effectiveTab,
            TotalCount = totalCount,
            GradedCount = gradedCount,
            UngradedCount = ungradedCount,
            ProgressRate = progressRate,
            SelectedCourseId = query.CourseId,
            SelectedSemesterId = query.SemesterId,
            SelectedCourseName = selectedCourseName,
            SelectedSemesterName = selectedSemesterName,
            BatchItems = batchItems,
            HistoryRows = historyRows
        };
    }, "~/Views/Faculty/Grades/Gradebook.cshtml", ManagementSection.FacultyGrades);

    [HttpGet("Batch")]
    public Task<IActionResult> Batch(Guid? courseId, Guid? semesterId, int page = 1, CancellationToken ct = default)
        => Index(new(CourseId: courseId, SemesterId: semesterId, Page: page, PageSize: 50), "entry", ct);

    [HttpPost("Batch")]
    public Task<IActionResult> Batch(GradeBatchForm model, [FromServices] IGradeBatchService batches, CancellationToken ct) => RenderDashboard(DashboardRoutes.Faculty, async () =>
    {
        if (!model.Confirm) ModelState.AddModelError("Confirm", "Vui lòng xác nhận thay đổi điểm trước khi lưu.");
        var items = new List<GradeBatchItem>();
        if (model.Items.Count is < 1 or > 50) ModelState.AddModelError("", "Chọn từ 1 đến 50 đăng ký để nhập điểm.");
        for (var index = 0; index < model.Items.Count; index++)
        {
            var item = model.Items[index];
            decimal? grade = null;
            if (!string.IsNullOrWhiteSpace(item.Grade))
            {
                if (decimal.TryParse(item.Grade, System.Globalization.NumberStyles.AllowDecimalPoint | System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out var parsedGrade))
                    grade = parsedGrade;
                else
                    ModelState.AddModelError($"Items[{index}].Grade", "Điểm dùng dấu chấm thập phân; không dùng dấu phẩy, phân cách hàng nghìn hoặc số mũ.");
            }
            DateTime? version = null;
            if (!string.IsNullOrEmpty(item.ExpectedUpdatedAt))
            {
                if (DateTime.TryParseExact(item.ExpectedUpdatedAt, "O", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed))
                    version = parsed;
                else
                    ModelState.AddModelError("", "Phiên bản đăng ký không hợp lệ.");
            }
            items.Add(new(item.EnrollmentId, grade, version));
        }

        if (ModelState.IsValid)
        {
            AcademicResult result;
            try { result = await batches.SaveAsync(Actor, model.CourseId, model.SemesterId, items, ct); }
            catch (GradeBatchException error) { result = error.Result; }

            if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged)
            {
                TempData["ManagementSuccess"] = result.Outcome == AcademicOutcome.Saved
                    ? "Đã lưu bảng điểm thành công trong cùng giao dịch."
                    : "Không có điểm mới nào được thay đổi.";
                ViewData["BatchFinished"] = true;
            }
            else
            {
                Response.StatusCode = result.Outcome == AcademicOutcome.Invalid ? 400 : 409;
                ModelState.AddModelError("", "Chưa lưu danh sách. Kiểm tra dữ liệu và tải lại nếu phân công hoặc đăng ký đã thay đổi.");
                if (result.Errors != null) foreach (var (key, message) in result.Errors) ModelState.AddModelError(key, message);
                if (result.Outcome != AcademicOutcome.Invalid) ViewData["BatchFinished"] = true;
            }
        }

        var data = await workflows.ListAsync(Actor, new(CourseId: model.CourseId, SemesterId: model.SemesterId, PageSize: 50), ct);
        var gradedResult = await workflows.ListAsync(Actor, new(CourseId: model.CourseId, SemesterId: model.SemesterId, Graded: "yes", Page: 1, PageSize: 1), ct);
        var ungradedResult = await workflows.ListAsync(Actor, new(CourseId: model.CourseId, SemesterId: model.SemesterId, Graded: "no", Page: 1, PageSize: 1), ct);
        var gradedCount = (long)gradedResult.Page.Total;
        var ungradedCount = (long)ungradedResult.Page.Total;
        var totalCount = gradedCount + ungradedCount;
        var progressRate = totalCount > 0 ? Math.Round((double)gradedCount * 100.0 / totalCount, 1) : 0.0;

        return new FacultyGradebookViewModel
        {
            Data = data,
            Policy = policy,
            ActiveTab = "entry",
            TotalCount = totalCount,
            GradedCount = gradedCount,
            UngradedCount = ungradedCount,
            ProgressRate = progressRate,
            SelectedCourseId = model.CourseId,
            SelectedSemesterId = model.SemesterId,
            SelectedCourseName = data.Courses.FirstOrDefault(c => c.Id == model.CourseId)?.Label,
            SelectedSemesterName = data.Semesters.FirstOrDefault(s => s.Id == model.SemesterId)?.Label,
            BatchItems = model.Items,
            HistoryRows = data.Page.Rows.Where(r => r.Grade.HasValue).ToList()
        };
    }, "~/Views/Faculty/Grades/Gradebook.cshtml", ManagementSection.FacultyGrades, validateQuery: false);

    [HttpGet("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, CancellationToken ct) => RenderDashboard(DashboardRoutes.Faculty, async () =>
    {
        var row = await workflows.DetailsAsync(Actor, id, ct);
        if (row is null) return null;
        var history = await workflows.HistoryAsync(Actor, id, ct);
        return new GradeForm
        {
            Row = row,
            Policy = policy,
            ExpectedUpdatedAt = row.UpdatedAt?.ToString("O"),
            History = history,
            Grade = row.Grade.HasValue ? (decimal?)row.Grade.Value : null
        };
    }, "~/Views/Faculty/Grades/Edit.cshtml", ManagementSection.FacultyGrades);

    [HttpPost("{id:guid}/Edit")]
    public Task<IActionResult> Edit([FromRoute] Guid id, GradeForm model, CancellationToken ct) => RenderDashboard(DashboardRoutes.Faculty, async () =>
    {
        var row = await workflows.DetailsAsync(Actor, id, ct);
        if (row is null) return null;
        DateTime? version = null;
        if (!string.IsNullOrEmpty(model.ExpectedUpdatedAt))
        {
            if (DateTime.TryParseExact(model.ExpectedUpdatedAt, "O", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed))
                version = parsed;
            else
                ModelState.AddModelError("ExpectedUpdatedAt", "Phiên bản không hợp lệ.");
        }
        if (ModelState.IsValid)
        {
            var result = await workflows.GradeAsync(Actor, id, model.Grade, version, ct);
            if (result.Outcome is AcademicOutcome.Saved or AcademicOutcome.Unchanged)
            {
                TempData["ManagementSuccess"] = "Đã lưu điểm thành công.";
                ViewData["GradeSaved"] = true;
            }
            else
            {
                if (result.Outcome == AcademicOutcome.Missing) return null;
                if (result.Outcome == AcademicOutcome.Conflict)
                {
                    Response.StatusCode = 409;
                    ModelState.AddModelError("", "Điểm đã thay đổi ở phiên khác; tải lại trước khi tiếp tục.");
                    ViewData["ReloadManagement"] = Root + "/" + id + "/Edit";
                }
                if (result.Errors != null)
                {
                    foreach (var (key, error) in result.Errors) ModelState.AddModelError(key, error);
                }
            }
        }
        model.Row = (await workflows.DetailsAsync(Actor, id, ct))!;
        model.Policy = policy;
        model.History = await workflows.HistoryAsync(Actor, id, ct);
        return model;
    }, "~/Views/Faculty/Grades/Edit.cshtml", ManagementSection.FacultyGrades, validateQuery: false);
}


[Authorize(Roles = DashboardRoutes.Student), Route("Student/Grades")]
public sealed class StudentGradesController(IAcademicWorkflowService workflows, UserManager<AppUser> users, ILogger<StudentGradesController> logger) : DashboardControllerBase(users, logger)
{
    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] EnrollmentQuery query, CancellationToken ct)
    {
        ViewData["WorkflowMode"] = "grades"; return RenderDashboard(DashboardRoutes.Student,
        () => workflows.ListAsync(new(CurrentUserId, DashboardRoutes.Student), query, ct), "~/Views/Workflows/Index.cshtml", ManagementSection.StudentGrades);
    }
}
