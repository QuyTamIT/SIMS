using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SIMS.Application.Courses;
using SIMS.Application.Departments;
using SIMS.Application.Portals;
using SIMS.DatabaseConnectionTest;
using SIMS.Persistence;

namespace SIMS.AuthenticationTests;

internal static class AcademicDatabaseRead
{
    internal static async Task<int> Run()
    {
        var guard = new ReadOnlyCommandGuard(); object result; var success = false; var stage = "configuration";
        try
        {
            var config = new ConfigurationBuilder().SetBasePath(Path.GetFullPath("Frontend/SIMS.Web")).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json").AddEnvironmentVariables().Build();
            var connection = new SqlConnectionStringBuilder(config.GetConnectionString("DefaultConnection"));
            if (!Environment.MachineName.Equals("QUYTAMMM", StringComparison.OrdinalIgnoreCase) || !connection.IntegratedSecurity ||
                connection.DataSource != @"QUYTAMMM\QUYTAM" || connection.InitialCatalog != "SIMSDb" || connection.UserID.Length != 0 || connection.Password.Length != 0 || connection.Encrypt == SqlConnectionEncryptOption.Optional)
                throw new InvalidOperationException("UnapprovedReadTarget");
            connection.ApplicationIntent = ApplicationIntent.ReadOnly; connection.ApplicationName = "SIMS.AcademicReadOnlyTest"; connection.ConnectTimeout = 10;
            var effective = new ConfigurationBuilder().AddConfiguration(config).AddInMemoryCollection(new Dictionary<string, string?> { { "ConnectionStrings:DefaultConnection", connection.ConnectionString } }).Build();
            var services = new ServiceCollection(); services.AddLogging(logging => logging.ClearProviders()); services.AddPersistence(effective);
            ProbeServices.AddReadOnlySafety(services, guard);
            using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            stage = "target";
            var target = await db.Database.SqlQueryRaw<DashboardTarget>("SELECT CONVERT(nvarchar(128), SERVERPROPERTY('MachineName')) AS [Machine], CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')) AS [Instance], CONVERT(nvarchar(128), DB_NAME()) AS [Database]").SingleAsync();
            if (target.Machine != "QUYTAMMM" || target.Instance != "QUYTAM" || target.Database != "SIMSDb") throw new InvalidOperationException("ObservedReadTargetMismatch");
            var departments = scope.ServiceProvider.GetRequiredService<IDepartmentManagementService>(); var courses = scope.ServiceProvider.GetRequiredService<ICourseManagementService>();
            var store = scope.ServiceProvider.GetRequiredService<ICourseStore>(); var portal = scope.ServiceProvider.GetRequiredService<IAcademicPortalQueries>();
            stage = "departments";
            var departmentPage = await departments.GetListAsync(new(Status: "all", PageSize: 50));
            foreach (var status in new[] { "active", "deleted", "all" }) await departments.GetListAsync(new(Status: status));
            foreach (var sort in new[] { "code", "name" }) { await departments.GetListAsync(new(Sort: sort)); await departments.GetListAsync(new(Sort: sort, Descending: true)); }
            foreach (var d in departmentPage.Rows) await departments.GetDetailsAsync(d.Id);
            stage = "course-list-details";
            var coursePage = await courses.GetListAsync(new(Status: "all", PageSize: 50)); var assigned = 0; var enrollments = 0; var details = 0;
            foreach (var status in new[] { "active", "deleted", "all" }) await courses.GetListAsync(new(Status: status));
            foreach (var sort in new[] { "code", "title", "credits", "department", "faculty" }) { await courses.GetListAsync(new(Sort: sort)); await courses.GetListAsync(new(Sort: sort, Descending: true)); }
            for (var number = 1; number <= coursePage.Pages; number++)
            {
                var page = number == 1 ? coursePage : await courses.GetListAsync(new(Status: "all", PageSize: 50, Page: number));
                foreach (var c in page.Rows)
                {
                    var row = (await courses.GetDetailsAsync(c.Id))!; details++; enrollments += row.AllEnrollments; if (row.AssignedFacultyId.HasValue) assigned++;
                    await courses.GetListAsync(new(DepartmentId: c.DepartmentId, Credits: c.Credits, FacultyId: c.AssignedFacultyId));
                    await store.CodeExistsAsync(c.Code, c.Id, default); await store.DepartmentExistsAsync(c.DepartmentId, true, default);
                    if (c.AssignedFacultyId.HasValue) await store.FacultyAvailableAsync(c.AssignedFacultyId.Value, default);
                }
            }
            foreach (var search in new[] { "__nonmatching_read_probe__", "%_[" }) { await courses.GetListAsync(new(Search: search)); await departments.GetListAsync(new(Search: search)); }
            foreach (var state in new[] { "assigned", "unassigned" }) await courses.GetListAsync(new(Assignment: state));
            stage = "references";
            await courses.GetDepartmentsAsync();
            foreach (var kind in new[] { "faculty", "prerequisite" }) { await courses.ReferencesAsync(kind, null); await courses.ReferencesAsync(kind, "__nonmatching_read_probe__"); }
            var graph = await store.GetGraphAsync(default); var invalidGraphs = graph.Count(node => !PrerequisiteGraph.IsValid(node.Id, node.Parent, graph));
            stage = "profile-probes";
            var facultyUsers = await db.Faculties.AsNoTracking().Where(f => !f.IsDeleted && f.UserId != null).Select(f => f.UserId!).Distinct().OrderBy(id => id).Take(50).ToListAsync();
            var studentUsers = await db.Students.AsNoTracking().Where(s => !s.IsDeleted && s.UserId != null).Select(s => s.UserId!).Distinct().OrderBy(id => id).Take(50).ToListAsync();
            stage = "faculty-portal"; var rosterRows = 0; var facultyCourses = 0;
            foreach (var user in facultyUsers)
            {
                var data = await portal.GetFacultyCoursesAsync(user, new()); facultyCourses += data.Page.Total;
                foreach (var row in data.Page.Rows)
                {
                    var roster = await portal.GetRosterAsync(user, row.Id, new()); rosterRows += roster?.Students.Total ?? 0;
                    if (roster != null) foreach (var term in roster.Semesters) await portal.GetRosterAsync(user, row.Id, new(SemesterId: term.Id));
                }
                foreach (var term in data.Semesters) await portal.GetFacultyCoursesAsync(user, new(SemesterId: term.Id));
            }
            stage = "student-portal"; var ownRegistrations = 0; var studentCourses = 0;
            foreach (var user in studentUsers)
            {
                var data = await portal.GetStudentCoursesAsync(user, new()); studentCourses += data.Page.Total;
                foreach (var row in data.Page.Rows) ownRegistrations += (await portal.GetStudentCourseAsync(user, row.Id))?.Enrollments.Total ?? 0;
                foreach (var term in data.Semesters) await portal.GetStudentCoursesAsync(user, new(SemesterId: term.Id));
                foreach (var department in data.Departments) await portal.GetStudentCoursesAsync(user, new(DepartmentId: department.Id));
            }
            var tracked = db.ChangeTracker.Entries().Count(); success = tracked == 0 && guard.BlockedCommands == 0 && guard.AllowedReads > 0 && details == coursePage.Total;
            result = new
            {
                Status = success ? "PASS" : "FAIL",
                Mode = "academic-database-read",
                TargetVerified = true,
                Departments = departmentPage.Total,
                Courses = coursePage.Total,
                CourseDetails = details,
                AssignedCourses = assigned,
                EnrollmentReferences = enrollments,
                InvalidPrerequisiteGraphs = invalidGraphs,
                FacultyUsers = facultyUsers.Count,
                FacultyCourseRows = facultyCourses,
                RosterRows = rosterRows,
                StudentUsers = studentUsers.Count,
                StudentCourseRows = studentCourses,
                OwnRegistrationRows = ownRegistrations,
                ReadCommands = guard.AllowedReads,
                BlockedCommands = guard.BlockedCommands,
                TrackedEntities = tracked,
                WritesTested = false,
                AuthenticationTested = false,
                ObservedUtc = DateTimeOffset.UtcNow
            };
        }
        catch (Exception error)
        {
            result = new
            {
                Status = "FAIL",
                Mode = "academic-database-read",
                Stage = stage,
                FailureType = error.GetType().Name,
                SqlNumber = error is SqlException sql ? (int?)sql.Number : null,
                TranslationFailure = error.Message.Contains("could not be translated", StringComparison.OrdinalIgnoreCase),
                ReadCommands = guard.AllowedReads,
                BlockedCommands = guard.BlockedCommands
            };
        }
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }); Directory.CreateDirectory("tools/SIMS.AuthenticationTests/obj");
        await File.WriteAllTextAsync("tools/SIMS.AuthenticationTests/obj/latest-academic-database-read-result.json", json); Console.WriteLine(json); return success ? 0 : 1;
    }
}
