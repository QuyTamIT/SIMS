using System.Globalization;
using SIMS.Web.Security;

namespace SIMS.Web.Models;

public sealed record DashboardShell(string Role, string Name, string? Email, IReadOnlyList<DashboardDestination> Destinations, bool HasUsableProfile = true, ManagementSection Section = ManagementSection.None);
public sealed record MetricCard(string Label, string Value, string Detail, string Icon);
public sealed record DashboardNavItem(string Label, string? Href, string Icon, bool Active = false);

public static class DashboardDisplay
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
    public static string Count(long value) => value.ToString("N0", Vietnamese);
    public static string Score(double? value) => value?.ToString("0.##", Vietnamese) ?? "Chưa có điểm";
    public static string Date(DateTime value) => value == default ? "—" : value.ToString("dd/MM/yyyy", Vietnamese);
    public static string Initials(string name) => string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .TakeLast(2).Select(part => part[0]).DefaultIfEmpty('S')).ToUpperInvariant();
    public static string NavigationLabel(string label, string role) => label switch
    {
        "Dashboard" => "Tổng quan", "Students" => "Sinh viên", "Faculties" => "Giảng viên",
        "Departments" => "Khoa", "Courses" => role == DashboardRoutes.Student ? "Môn học của tôi" : "Môn học",
        "Enrollments" => "Đăng ký học", "Grade Management" => "Quản lý điểm", "Semesters" => "Học kỳ",
        "User Management" => "Tài khoản", "Import / Export" => "Nhập / xuất dữ liệu",
        "My Courses" => "Môn phụ trách", "Course Registration" => "Đăng ký môn học",
        "My Enrollments" => "Đăng ký của tôi", "Academic Results" => "Kết quả học tập",
        "Attention" => "Việc cần chú ý", "My Profile" => "Hồ sơ của tôi", "Settings" => "Cài đặt",
        _ => label
    };
    public static IReadOnlyList<DashboardNavItem> Navigation(string role, ManagementSection section = ManagementSection.None)
    {
        if (role == DashboardRoutes.Student)
            return new DashboardNavItem[]
            {
                new("Dashboard", "/Student/Dashboard", "overview", section == ManagementSection.None),
                new("Course Registration", "/Student/Registration", "register", section == ManagementSection.Registration),
                new("Courses", "/Student/Courses", "courses", section == ManagementSection.StudentCourses),
                new("My Enrollments", "/Student/Enrollments", "records", section == ManagementSection.StudentEnrollments),
                new("Academic Results", "/Student/Grades", "results", section == ManagementSection.StudentGrades),
                new("Attention", "/WorkQueue/Student", "attention", section == ManagementSection.WorkQueue),
                new("My Profile", "/Student/Profile", "profile", section == ManagementSection.Profile),
                new("Settings", "/Student/Settings", "settings", section == ManagementSection.Settings)
            };
        var dashboard = DashboardRoutes.Destinations.Single(d => d.Role == role).Path;
        var items = new List<DashboardNavItem> { new("Dashboard", dashboard, "overview", section == ManagementSection.None) };
        if (role == DashboardRoutes.Administrator)
        {
            items.Add(new("Students", "/Admin/Students", "people", section == ManagementSection.Students));
            items.Add(new("Faculties", "/Admin/Faculties", "people", section == ManagementSection.Faculties));
            items.Add(new("Departments", "/Admin/Departments", "building", section == ManagementSection.Departments));
            items.Add(new("Courses", "/Admin/Courses", "courses", section == ManagementSection.Courses));
            items.Add(new("Semesters", "/Admin/Semesters", "records", section == ManagementSection.Semesters));
            items.Add(new("Enrollments", "/Admin/Enrollments", "records", section == ManagementSection.Enrollments));
            items.Add(new("Grade Management", "/Admin/Grades", "records", section == ManagementSection.Grades));
            items.Add(new("User Management", "/Admin/Accounts", "people", section == ManagementSection.Accounts));
            items.Add(new("Import / Export", "/Admin/Transfers", "records", section == ManagementSection.Imports));
        }
        else if (role == DashboardRoutes.Faculty)
            items.AddRange(new[] { new DashboardNavItem("My Courses", "/Faculty/Courses", "courses",section == ManagementSection.FacultyCourses),
                new("Grade Management", "/Faculty/Grades", "records",section == ManagementSection.FacultyGrades) });
        var prefix = role == DashboardRoutes.Administrator ? "/Admin" : "/Faculty";
        items.Add(new("My Profile", prefix + "/Profile", "profile", section == ManagementSection.Profile));
        items.Add(new("Settings", prefix + "/Settings", "settings", section == ManagementSection.Settings));
        return items;
    }
}
