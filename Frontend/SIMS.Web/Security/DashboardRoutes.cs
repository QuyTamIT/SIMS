using System.Security.Claims;

namespace SIMS.Web.Security;

public sealed record DashboardDestination(string Role, string Path, string Label);

public static class DashboardRoutes
{
    public const string Administrator = "Administrator";
    public const string Faculty = "Faculty";
    public const string Student = "Student";
    public static IReadOnlyList<DashboardDestination> Destinations { get; } = new[]
    {
        new DashboardDestination(Administrator, "/Admin/Dashboard", "Quản trị viên"),
        new DashboardDestination(Faculty, "/Faculty/Dashboard", "Giảng viên"),
        new DashboardDestination(Student, "/Student/Dashboard", "Sinh viên")
    };

    public static IReadOnlyList<DashboardDestination> Allowed(ClaimsPrincipal user)
        => Destinations.Where(destination => user.IsInRole(destination.Role)).ToArray();

    public static string LandingFor(IEnumerable<string> roles)
    {
        var granted = roles.ToHashSet(StringComparer.Ordinal);
        var destinations = Destinations.Where(destination => granted.Contains(destination.Role)).ToArray();
        return destinations.Length switch { 0 => "/Account/AccessDenied", 1 => destinations[0].Path, _ => "/Dashboard" };
    }
}
