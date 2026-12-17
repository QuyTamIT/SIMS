using System.ComponentModel.DataAnnotations;

namespace SIMS.Web.Models;

public enum ManagementSection { None, Students, Faculties, Departments, Courses, FacultyCourses, StudentCourses, Enrollments,Grades,StudentEnrollments,StudentGrades,FacultyGrades,Registration,Accounts,Imports,WorkQueue,Profile,Settings,Semesters }
public static class ManagementNavigation
{
    public static string Path(ManagementSection section, string role = "Student") => section switch
    {
        ManagementSection.Enrollments=>"/Admin/Enrollments",ManagementSection.Grades=>"/Admin/Grades",ManagementSection.StudentEnrollments=>"/Student/Enrollments",
        ManagementSection.StudentGrades=>"/Student/Grades",ManagementSection.FacultyGrades=>"/Faculty/Grades",ManagementSection.Registration=>"/Student/Registration",ManagementSection.Accounts=>"/Admin/Accounts",ManagementSection.Imports=>"/Admin/Transfers",
        ManagementSection.Faculties => "/Admin/Faculties",
        ManagementSection.Departments => "/Admin/Departments",
        ManagementSection.Courses => "/Admin/Courses",
        ManagementSection.Semesters => "/Admin/Semesters",
        ManagementSection.FacultyCourses => "/Faculty/Courses",
        ManagementSection.StudentCourses => "/Student/Courses",
        ManagementSection.Profile => (role == "Administrator" ? "/Admin" : role == "Faculty" ? "/Faculty" : "/Student") + "/Profile",
        ManagementSection.Settings => (role == "Administrator" ? "/Admin" : role == "Faculty" ? "/Faculty" : "/Student") + "/Settings",
        _ => "/Admin/Students"
    };
    public static string Label(ManagementSection section) => section switch
    {
        ManagementSection.WorkQueue => "Việc cần chú ý",
        ManagementSection.Enrollments=>"Đăng ký học",ManagementSection.Grades=>"Điểm",ManagementSection.StudentEnrollments=>"Đăng ký của tôi",ManagementSection.StudentGrades=>"Điểm của tôi",ManagementSection.FacultyGrades=>"Nhập điểm",ManagementSection.Registration=>"Đăng ký môn",ManagementSection.Accounts=>"Tài khoản",ManagementSection.Imports=>"Import / Export",
        ManagementSection.Faculties => "Giảng viên",
        ManagementSection.Departments => "Khoa",
        ManagementSection.Courses => "Môn học",
        ManagementSection.Semesters => "Học kỳ",
        ManagementSection.FacultyCourses => "Môn phụ trách",
        ManagementSection.StudentCourses => "Môn của tôi",
        ManagementSection.Profile => "Hồ sơ của tôi",
        ManagementSection.Settings => "Cài đặt tài khoản",
        _ => "Sinh viên"
    };
}
public sealed record ManagementPagination(int Number, int Pages, Func<int, string> Link, string Label);
public sealed record ManagementNotice(string Title, string Message);
public sealed record AccountLinkViewModel(string? UserId, bool HasLinkedAccount, string? LinkedAccount, string Role, string Endpoint);
public sealed class ManagementStateRequest
{
    [StringLength(64)] public string? ExpectedUpdatedAt { get; set; }
    [StringLength(2048)] public string? ReturnUrl { get; set; }
}
