using Microsoft.EntityFrameworkCore;
using SIMS.Application.Dashboards;

namespace SIMS.Persistence.Dashboards;

public sealed class DashboardQueries(ApplicationDbContext db) : IDashboardQueries
{
    public const int RowLimit = 20;

    public async Task<AdminDashboardData> GetAdminAsync(CancellationToken cancellationToken = default)
    {
        var students = await db.Students.AsNoTracking().LongCountAsync(row => !row.IsDeleted, cancellationToken);
        var faculties = await db.Faculties.AsNoTracking().LongCountAsync(row => !row.IsDeleted, cancellationToken);
        var courses = await db.Courses.AsNoTracking().LongCountAsync(row => !row.IsDeleted, cancellationToken);
        var departments = await db.Departments.AsNoTracking().LongCountAsync(row => !row.IsDeleted, cancellationToken);
        var rows = await db.Departments.AsNoTracking().Where(row => !row.IsDeleted)
            .OrderBy(row => row.Code).ThenBy(row => row.Id).Take(RowLimit)
            .Select(row => new DepartmentSummary(row.Code, row.Name,
                row.Students.LongCount(child => !child.IsDeleted),
                row.Faculties.LongCount(child => !child.IsDeleted),
                row.Courses.LongCount(child => !child.IsDeleted))).ToListAsync(cancellationToken);
        return new(students, faculties, courses, departments, rows);
    }

    public async Task<StudentDashboardData> GetStudentAsync(string userId, CancellationToken cancellationToken = default)
    {
        RequireUser(userId);
        var profiles = await db.Students.AsNoTracking().Where(row => row.UserId == userId && !row.IsDeleted)
            .OrderBy(row => row.Id).Take(2).Select(row => new ProfileData(row.Id, row.StudentId,
                row.Department != null && !row.Department.IsDeleted ? row.Department.Name : null, row.EnrollmentDate, null))
            .ToListAsync(cancellationToken);
        var state = Resolve(profiles);
        if (state != ProfileState.Ready) return new(state, null, 0, 0, 0, Array.Empty<EnrollmentData>(), Array.Empty<AcademicResultData>());
        var profile = profiles[0]; // Exactly one owner-linked usable profile, checked above.
        var enrollments = db.Enrollments.AsNoTracking().Where(row => !row.IsDeleted && row.StudentId == profile.Id &&
            row.Student != null && !row.Student.IsDeleted && row.Student.UserId == userId &&
            row.Course != null && !row.Course.IsDeleted && row.Semester != null && !row.Semester.IsDeleted);
        var records = db.AcademicRecords.AsNoTracking().Where(row => !row.IsDeleted && row.StudentId == profile.Id &&
            row.Student != null && !row.Student.IsDeleted && row.Student.UserId == userId && row.Semester != null && !row.Semester.IsDeleted);
        var courses = await enrollments.Select(row => row.CourseId).Distinct().LongCountAsync(cancellationToken);
        var enrollmentCount = await enrollments.LongCountAsync(cancellationToken);
        var recordCount = await records.LongCountAsync(cancellationToken);
        // Aggregate the full owned scope, independently of the bounded preview below.
        var activeEnrollments = enrollments.Where(row => row.Semester!.IsActive);
        var summary = new StudentStudySummary(
            await activeEnrollments.LongCountAsync(cancellationToken),
            await activeEnrollments.SumAsync(row => (long?)row.Course!.Credits, cancellationToken) ?? 0,
            await activeEnrollments.LongCountAsync(row => row.Grade == null, cancellationToken),
            await db.Semesters.AsNoTracking().Where(row => !row.IsDeleted && row.IsActive)
                .OrderByDescending(row => row.StartDate).ThenBy(row => row.Id)
                .Select(row => row.Name).Take(RowLimit).ToListAsync(cancellationToken));
        var enrollmentRows = await enrollments.OrderByDescending(row => row.Semester!.IsActive)
            .ThenByDescending(row => row.Semester!.StartDate).ThenByDescending(row => row.EnrollmentDate)
            .ThenBy(row => row.Course!.Code).ThenBy(row => row.Id).Take(RowLimit)
            .Select(row => new EnrollmentData(row.Course!.Code, row.Course.Title, row.Course.Credits,
                row.Semester!.Name, row.Semester.IsActive, row.EnrollmentDate, row.Grade)).ToListAsync(cancellationToken);
        var resultRows = await records.OrderByDescending(row => row.Semester!.StartDate).ThenBy(row => row.Id).Take(RowLimit)
            .Select(row => new AcademicResultData(row.Semester!.Name, row.GPA, row.CPA, row.AcademicStatus)).ToListAsync(cancellationToken);
        return new(state, profile, courses, enrollmentCount, recordCount, enrollmentRows, resultRows) { StudySummary = summary };
    }

    public async Task<FacultyDashboardData> GetFacultyAsync(string userId, CancellationToken cancellationToken = default)
    {
        RequireUser(userId);
        var profiles = await db.Faculties.AsNoTracking().Where(row => row.UserId == userId && !row.IsDeleted)
            .OrderBy(row => row.Id).Take(2).Select(row => new ProfileData(row.Id, row.FacultyId,
                row.Department != null && !row.Department.IsDeleted ? row.Department.Name : null, row.HireDate, row.Title))
            .ToListAsync(cancellationToken);
        var state = Resolve(profiles);
        if (state != ProfileState.Ready) return new(state, null, 0, 0, 0, Array.Empty<AssignedCourseData>(), Array.Empty<CourseEnrollmentSummary>());
        var profile = profiles[0];
        var courses = db.Courses.AsNoTracking().Where(row => !row.IsDeleted && row.AssignedFacultyId == profile.Id &&
            row.AssignedFaculty != null && !row.AssignedFaculty.IsDeleted && row.AssignedFaculty.UserId == userId);
        var enrollments = db.Enrollments.AsNoTracking().Where(row => !row.IsDeleted &&
            row.Student != null && !row.Student.IsDeleted && row.Semester != null && !row.Semester.IsDeleted && row.Semester.IsActive &&
            courses.Any(course => course.Id == row.CourseId));
        var courseCount = await courses.LongCountAsync(cancellationToken);
        var studentCount = await enrollments.Select(row => row.StudentId).Distinct().LongCountAsync(cancellationToken);
        var enrollmentCount = await enrollments.LongCountAsync(cancellationToken);
        var ungradedCount = await enrollments.LongCountAsync(row => row.Grade == null, cancellationToken);

        var courseEntities = await courses.OrderBy(row => row.Code).ThenBy(row => row.Id).Take(RowLimit)
            .Select(row => new {
                row.Id,
                row.Code,
                row.Title,
                row.Credits,
                Department = row.Department != null && !row.Department.IsDeleted ? row.Department.Name : null
            }).ToListAsync(cancellationToken);

        var enrollmentGroups = await enrollments.GroupBy(row => new { row.CourseId, Code = row.Course!.Code, Title = row.Course!.Title, row.SemesterId, Semester = row.Semester!.Name })
            .Select(group => new {
                group.Key.CourseId,
                group.Key.Code,
                group.Key.Title,
                group.Key.SemesterId,
                group.Key.Semester,
                Total = group.LongCount(),
                Students = group.Select(row => row.StudentId).Distinct().LongCount(),
                Graded = group.LongCount(row => row.Grade != null),
                Ungraded = group.LongCount(row => row.Grade == null)
            }).ToListAsync(cancellationToken);

        var queueItems = enrollmentGroups
            .Where(g => g.Ungraded > 0)
            .OrderByDescending(g => g.Ungraded)
            .ThenBy(g => g.Code)
            .Select(g => new FacultyGradingQueueItem(
                g.CourseId,
                g.Code,
                g.Title,
                g.SemesterId,
                g.Semester,
                g.Ungraded,
                g.Total))
            .ToList();

        var teachingCourses = new List<FacultyTeachingCourse>();
        foreach (var c in courseEntities)
        {
            var matching = enrollmentGroups.Where(g => g.CourseId == c.Id).ToList();
            var enrollCount = matching.Sum(m => m.Total);
            var studCount = matching.Sum(m => m.Students);
            var gradCount = matching.Sum(m => m.Graded);
            var ungradCount = matching.Sum(m => m.Ungraded);
            var progress = enrollCount > 0 ? Math.Round((double)gradCount * 100.0 / enrollCount, 1) : 0.0;
            var semId = matching.Count > 0 ? (Guid?)matching[0].SemesterId : null;
            var semName = matching.Count > 0 ? matching[0].Semester : null;
            teachingCourses.Add(new FacultyTeachingCourse(
                c.Id,
                c.Code,
                c.Title,
                c.Credits,
                c.Department,
                semId,
                semName,
                enrollCount,
                studCount,
                gradCount,
                ungradCount,
                progress));
        }

        var courseRows = courseEntities.Select(c => new AssignedCourseData(c.Code, c.Title, c.Credits, c.Department)).ToList();
        var semesterRows = enrollmentGroups.OrderBy(g => g.Code).ThenBy(g => g.Semester).Take(RowLimit)
            .Select(g => new CourseEnrollmentSummary(g.Code, g.Semester, g.Total, g.Students, g.Graded)).ToList();

        return new(state, profile, courseCount, studentCount, enrollmentCount, courseRows, semesterRows)
        {
            UngradedEnrollments = ungradedCount,
            TeachingCourses = teachingCourses,
            GradingQueue = queueItems
        };
    }

    private static ProfileState Resolve(IReadOnlyList<ProfileData> profiles) => profiles.Count switch
    {
        0 => ProfileState.Missing,
        > 1 => ProfileState.Ambiguous,
        _ => profiles[0].Department is null ? ProfileState.Unavailable : ProfileState.Ready
    };

    private static void RequireUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("An authenticated user ID is required.", nameof(userId));
    }
}
