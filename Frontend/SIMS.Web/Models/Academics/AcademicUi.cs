using SIMS.Application.Common;
using SIMS.Application.Departments;
using SIMS.Application.Courses;

namespace SIMS.Web.Models.Academics;

public sealed record DepartmentList(DepartmentQuery Query, PageResult<DepartmentRow> Page);
public static class AcademicDisplay
{
    public static string Faculty(bool assigned, string? name, string? code = null)
        => !assigned ? "Chưa phân công" : !string.IsNullOrWhiteSpace(name) ? name.Trim() : !string.IsNullOrWhiteSpace(code) ? code : "Chưa có tên từ tài khoản liên kết";
}
public static class AcademicLinks
{
    public static string Screen(string module, Guid? id, string action, string? back = null) => "/Admin/" + module + (id.HasValue ? "/" + id : "") + (action.Length > 0 ? "/" + action : "") + QueryString.Create("ReturnUrl", back ?? "");
    public static string Courses(CourseQuery q) => "/Admin/Courses" + QueryString.Create(new Dictionary<string, string?>
    {
        ["Search"] = q.Search,
        ["DepartmentId"] = q.DepartmentId?.ToString(),
        ["FacultyId"] = q.FacultyId?.ToString(),
        ["Credits"] = q.Credits?.ToString(),
        ["Assignment"] = q.Assignment,
        ["Status"] = q.Status,
        ["Sort"] = q.Sort,
        ["Descending"] = q.Descending.ToString(),
        ["Page"] = q.Page.ToString(),
        ["PageSize"] = q.PageSize.ToString()
    });
    public static string Departments(DepartmentQuery q) => "/Admin/Departments" + QueryString.Create(new Dictionary<string, string?>
    {
        ["Search"] = q.Search,
        ["Status"] = q.Status,
        ["Sort"] = q.Sort,
        ["Descending"] = q.Descending.ToString(),
        ["Page"] = q.Page.ToString(),
        ["PageSize"] = q.PageSize.ToString()
    });
}
