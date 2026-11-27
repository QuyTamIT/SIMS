namespace SIMS.Application.Dashboards;

public enum ProfileState { Ready, Missing, Ambiguous, Unavailable }
public sealed record ProfileData(Guid Id, string Code, string? Department, DateTime Joined, string? Title = null);
public sealed record DepartmentSummary(string Code, string Name, long Students, long Faculties, long Courses);
public sealed record AdminDashboardData(long Students, long Faculties, long Courses, long Departments,
    IReadOnlyList<DepartmentSummary> DepartmentRows);
public sealed record AssignedCourseData(string Code, string Title, int Credits, string? Department);
public sealed record CourseEnrollmentSummary(string Course, string Semester, long Enrollments, long Students, long Graded);
public sealed record FacultyTeachingCourse(
    Guid CourseId,
    string Code,
    string Title,
    int Credits,
    string? Department,
    Guid? SemesterId,
    string? SemesterName,
    long Enrollments,
    long Students,
    long Graded,
    long Ungraded,
    double ProgressPercent);
public sealed record FacultyGradingQueueItem(
    Guid CourseId,
    string CourseCode,
    string CourseTitle,
    Guid SemesterId,
    string SemesterName,
    long UngradedCount,
    long TotalCount);
public sealed record FacultyDashboardData(ProfileState State, ProfileData? Profile, long Courses, long Students,
    long Enrollments, IReadOnlyList<AssignedCourseData> CourseRows, IReadOnlyList<CourseEnrollmentSummary> SemesterRows)
{
    public long UngradedEnrollments { get; init; }
    public IReadOnlyList<FacultyTeachingCourse> TeachingCourses { get; init; } = Array.Empty<FacultyTeachingCourse>();
    public IReadOnlyList<FacultyGradingQueueItem> GradingQueue { get; init; } = Array.Empty<FacultyGradingQueueItem>();
}
public sealed record EnrollmentData(string Code, string Course, int Credits, string Semester, bool ActiveSemester,
    DateTime EnrolledAt, double? Grade);
public sealed record AcademicResultData(string Semester, double GPA, double CPA, string Status);
public sealed record StudentDashboardData(ProfileState State, ProfileData? Profile, long Courses, long Enrollments,
    long AcademicRecords, IReadOnlyList<EnrollmentData> EnrollmentRows, IReadOnlyList<AcademicResultData> ResultRows)
{
    public StudentStudySummary? StudySummary { get; init; }
}
public sealed record StudentStudySummary(long ActiveEnrollments, long ActiveCredits, long PendingGrades,
    IReadOnlyList<string> ActiveSemesters);
