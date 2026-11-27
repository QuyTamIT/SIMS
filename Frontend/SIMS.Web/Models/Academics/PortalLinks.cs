using SIMS.Application.Portals;

namespace SIMS.Web.Models.Academics;

public static class PortalLinks
{
    public static string List(bool faculty, PortalQuery q) => (faculty ? "/Faculty/Courses" : "/Student/Courses") + QueryString.Create(new Dictionary<string, string?>
    {
        ["Search"] = q.Search,
        ["DepartmentId"] = q.DepartmentId?.ToString(),
        ["SemesterId"] = q.SemesterId?.ToString(),
        ["Sort"] = q.Sort,
        ["Descending"] = q.Descending.ToString(),
        ["Page"] = q.Page.ToString(),
        ["PageSize"] = q.PageSize.ToString()
    });
    public static string Roster(Guid id, RosterQuery q) => $"/Faculty/Courses/{id}/Students" + QueryString.Create(new Dictionary<string, string?>
    {
        ["Graded"] = q.Graded,
        ["Sort"] = q.Sort,
        ["Descending"] = q.Descending.ToString(),
        ["Search"] = q.Search,
        ["SemesterId"] = q.SemesterId?.ToString(),
        ["Page"] = q.Page.ToString(),
        ["PageSize"] = q.PageSize.ToString()
    });
}
