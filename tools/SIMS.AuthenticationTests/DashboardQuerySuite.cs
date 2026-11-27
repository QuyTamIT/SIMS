using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Dashboards;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class DashboardQuerySuite
{
    internal static async Task Run()
    {
        await Check("Dashboard admin aggregates exclude deleted records", async app =>
        {
            using var scope = app.Services.CreateScope();
            var data = await scope.ServiceProvider.GetRequiredService<IDashboardQueries>().GetAdminAsync();
            Expect(data.Students == 2 && data.Faculties == 2 && data.Courses == 3 && data.Departments == 1, "Admin aggregates are incorrect.");
        });
        await Check("Student queries isolate identity and preserve historical stored results", async app =>
        {
            using var scope = app.Services.CreateScope();
            var data = await scope.ServiceProvider.GetRequiredService<IDashboardQueries>().GetStudentAsync(app.Store.User.Id);
            Expect(data.State == ProfileState.Ready && data.Profile?.Code == "SELF-STUDENT", "Wrong student profile.");
            Expect(data.Enrollments == 3 && data.Courses == 2 && data.EnrollmentRows.All(row => row.Code.StartsWith("OWN-")), "Student data leaked or soft-delete filters failed.");
            Expect(data.EnrollmentRows.Any(row => row.Grade is null) && data.EnrollmentRows.Any(row => !row.ActiveSemester), "Null grade or history was lost.");
            Expect(data.ResultRows.Count == 1 && data.ResultRows[0].GPA == 2.75 && data.ResultRows[0].CPA == 3.12, "Stored results were recalculated or leaked.");
            Expect(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().ChangeTracker.Entries().Count() == 0, "Read queries tracked entities.");
        });
        await Check("Faculty queries use assignments and distinct students in active terms", async app =>
        {
            using var scope = app.Services.CreateScope();
            var data = await scope.ServiceProvider.GetRequiredService<IDashboardQueries>().GetFacultyAsync(app.Store.User.Id);
            Expect(data.State == ProfileState.Ready && data.Profile?.Code == "SELF-FACULTY", "Wrong faculty profile.");
            Expect(data.Courses == 2 && data.Enrollments == 3 && data.Students == 2, "Assignment scope, term filter or distinct count is incorrect.");
            Expect(data.CourseRows.All(row => row.Code.StartsWith("OWN-")) && data.SemesterRows.Sum(row => row.Graded) == 2, "Faculty saw foreign or deleted course data.");
        });
        await Check("Missing profiles never fall back to other users", async app =>
        {
            using var scope = app.Services.CreateScope();
            var queries = scope.ServiceProvider.GetRequiredService<IDashboardQueries>();
            var student = await queries.GetStudentAsync("unlinked-user");
            var faculty = await queries.GetFacultyAsync("unlinked-user");
            Expect(student.State == ProfileState.Missing && student.EnrollmentRows.Count == 0 && faculty.State == ProfileState.Missing && faculty.CourseRows.Count == 0,
                "Missing profiles used fallback data.");
        });
        await Check("Ambiguous profiles do not load academic data", async app =>
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var department = db.Departments.Single().Id;
            db.Students.Add(new Student { Id = Guid.NewGuid(), StudentId = "DUPLICATE", UserId = app.Store.User.Id, Address = "Synthetic", DepartmentId = department });
            db.Faculties.Add(new Faculty { Id = Guid.NewGuid(), FacultyId = "DUPLICATE", UserId = app.Store.User.Id, Title = "Synthetic", DepartmentId = department });
            db.SaveChanges(); db.ChangeTracker.Clear();
            var queries = scope.ServiceProvider.GetRequiredService<IDashboardQueries>();
            var student = await queries.GetStudentAsync(app.Store.User.Id);
            var faculty = await queries.GetFacultyAsync(app.Store.User.Id);
            Expect(student.State == ProfileState.Ambiguous && student.EnrollmentRows.Count == 0 &&
                faculty.State == ProfileState.Ambiguous && faculty.CourseRows.Count == 0, "Ambiguous profiles were silently selected.");
        });
        await Check("Deleted related student is excluded from faculty totals", async app =>
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Students.Single(row => row.Id == app.Data.OtherStudentId).IsDeleted = true;
            db.SaveChanges(); db.ChangeTracker.Clear();
            var data = await scope.ServiceProvider.GetRequiredService<IDashboardQueries>().GetFacultyAsync(app.Store.User.Id);
            Expect(data.Students == 1 && data.Enrollments == 2, "Faculty totals included a deleted student.");
        });
        await Check("Unusable department blocks academic reads for both profiles", async app =>
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Departments.Single().IsDeleted = true; db.SaveChanges(); db.ChangeTracker.Clear();
            var queries = scope.ServiceProvider.GetRequiredService<IDashboardQueries>();
            Expect((await queries.GetStudentAsync(app.Store.User.Id)).State == ProfileState.Unavailable &&
                (await queries.GetFacultyAsync(app.Store.User.Id)).State == ProfileState.Unavailable, "Unusable profiles loaded academic data.");
        });
        await Check("Unassigned faculty course produces a real empty state", async app =>
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            foreach (var course in db.Courses.Where(row => row.AssignedFacultyId == app.Data.FacultyId)) course.AssignedFacultyId = null;
            db.SaveChanges(); db.ChangeTracker.Clear();
            var data = await scope.ServiceProvider.GetRequiredService<IDashboardQueries>().GetFacultyAsync(app.Store.User.Id);
            Expect(data.State == ProfileState.Ready && data.Courses == 0 && data.CourseRows.Count == 0 && data.SemesterRows.Count == 0, "Unassigned faculty used other courses.");
        });
        await Check("Bounded rows preserve complete counts and duplicate stored records", async app =>
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var enrollment = db.Enrollments.Single(row => row.StudentId == app.Data.StudentId && row.Course!.Code == "OWN-1" && row.Semester!.IsActive && !row.Semester.IsDeleted);
            for (var index = 0; index < 25; index++)
                db.Enrollments.Add(new Enrollment { Id = Guid.NewGuid(), StudentId = app.Data.StudentId, CourseId = enrollment.CourseId, SemesterId = enrollment.SemesterId });
            var record = db.AcademicRecords.Single(row => row.StudentId == app.Data.StudentId);
            db.AcademicRecords.Add(new AcademicRecord { Id = Guid.NewGuid(), StudentId = record.StudentId, SemesterId = record.SemesterId, GPA = 3.9, CPA = 3.8, AcademicStatus = "Another stored result" });
            db.SaveChanges(); db.ChangeTracker.Clear();
            var data = await scope.ServiceProvider.GetRequiredService<IDashboardQueries>().GetStudentAsync(app.Store.User.Id);
            Expect(data.Enrollments == 28 && data.EnrollmentRows.Count == 20 && data.ResultRows.Count == 2 && data.ResultRows.Any(row => row.GPA == 3.9),
                "Bounded query changed totals or picked an arbitrary official result.");
        });
    }
}
