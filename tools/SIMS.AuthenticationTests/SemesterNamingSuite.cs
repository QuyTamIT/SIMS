using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Semesters;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class SemesterNamingSuite
{
    internal static async Task<int> Run()
    {
        await Check("All four seasons use a canonical label and reject invalid inputs", _ =>
        {
            foreach (var season in new[] { "Spring", "Summer", "Fall", "Winter" })
                Expect(SemesterNaming.CreateName(season.ToLowerInvariant(), 2026) == $"{season} 2026", "Season label mismatch.");
            Expect(SemesterNaming.CreateName("Autumn", 2026) is null &&
                   SemesterNaming.CreateName("Fall", 1899) is null &&
                   SemesterNaming.CreateName("Fall", 10000) is null, "An unsupported season or year was accepted.");
            return Task.CompletedTask;
        });

        await Check("Semester naming is admin-only, antiforgery-protected and rejects stale or duplicate names", async app =>
        {
            foreach (var role in new[] { "Faculty", "Student" })
            {
                using var client = await AcademicPortalSuite.Portal(app, role);
                var denied = await client.GetAsync("/Admin/Semesters");
                Expect(denied.StatusCode == HttpStatusCode.Forbidden, $"Expected 403 for {role}, got {denied.StatusCode}.");
            }
            using var admin = await AcademicManagementSuite.Admin(app);
            Guid id;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var terms = await db.Semesters.Where(t => !t.IsDeleted).OrderBy(t => t.StartDate).ToListAsync();
                terms[0].Name = "Fall 2026";
                id = terms[1].Id;
                await db.SaveChangesAsync();
            }
            var endpoint = $"/Admin/Semesters/{id}/Rename";
            Expect((await admin.PostAsync(endpoint, new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode ==
                HttpStatusCode.BadRequest, "A request without an antiforgery token was accepted.");
            var html = await admin.GetStringAsync("/Admin/Semesters");
            async Task<HttpStatusCode> TryRename(string name) =>
                (await admin.PostAsync(endpoint, new FormUrlEncodedContent(Fields(html, name)))).StatusCode;
            Expect(await TryRename("stale snapshot") == HttpStatusCode.Conflict, "A stale rename was accepted.");
            Expect(await TryRename("Active fixture term") == HttpStatusCode.Conflict, "A duplicate name was accepted.");
        });

        await Check("Admin rename keeps the same term and grade on all three role screens", async app =>
        {
            using var admin = await AcademicManagementSuite.Admin(app);
            Guid enrollmentId;
            Guid semesterId;
            DateTime start;
            DateTime end;
            double? grade;
            string before;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var enrollment = await db.Enrollments.Include(e => e.Semester).Include(e => e.Course)
                    .SingleAsync(e => e.StudentId == app.Data.StudentId && e.Grade == 7.5 &&
                        e.Semester!.IsActive && !e.Semester.IsDeleted && e.Course!.AssignedFacultyId == app.Data.FacultyId);
                enrollmentId = enrollment.Id;
                semesterId = enrollment.SemesterId;
                start = enrollment.Semester!.StartDate;
                end = enrollment.Semester.EndDate;
                grade = enrollment.Grade;
                before = StudentMutationSuite.AcademicSnapshot(db);
            }
            var html = await admin.GetStringAsync("/Admin/Semesters");
            foreach (var season in SemesterNaming.Seasons)
                Expect(html.Contains($"value=\"{season}\"", StringComparison.Ordinal), "A season is missing from the Admin form.");
            var response = await admin.PostAsync($"/Admin/Semesters/{semesterId}/Rename",
                new FormUrlEncodedContent(Fields(html, "Active fixture term")));
            Expect(response.StatusCode == HttpStatusCode.Redirect, "The Admin rename did not complete.");
            async Task CheckView(HttpClient client, string path)
            {
                var result = await client.GetAsync(path);
                Expect(result.StatusCode == HttpStatusCode.OK, $"{path} returned {result.StatusCode}.");
                var view = await result.Content.ReadAsStringAsync();
                Expect(view.Contains("Fall 2026", StringComparison.Ordinal), $"{path} did not show the common semester name.");
                Expect(!view.Contains("Active fixture term", StringComparison.Ordinal), $"{path} still shows the old name.");
            }
            await CheckView(admin, "/Admin/Semesters");
            await CheckView(admin, $"/Admin/Grades/{enrollmentId}/Edit");
            using var faculty = await AcademicPortalSuite.Portal(app, "Faculty");
            await CheckView(faculty, $"/Faculty/Grades/{enrollmentId}/Edit");
            using var student = await AcademicPortalSuite.Portal(app, "Student");
            await CheckView(student, "/Student/Grades");
            await CheckView(student, "/Student/Registration");
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var term = await db.Semesters.SingleAsync(item => item.Id == semesterId);
                var enrollment = await db.Enrollments.SingleAsync(item => item.Id == enrollmentId);
                Expect(term.Name == "Fall 2026" && term.StartDate == start && term.EndDate == end && term.IsActive, "Rename changed term metadata.");
                Expect(enrollment.SemesterId == semesterId && enrollment.Grade == grade &&
                       StudentMutationSuite.AcademicSnapshot(db) == before, "Rename changed enrollment or academic records.");
            }
        });
        return await Complete("semester-naming-offline");
    }

    private static Dictionary<string, string> Fields(string html, string expectedName) => new()
    {
        ["__RequestVerificationToken"] = Token(html),
        ["expectedName"] = expectedName,
        ["season"] = "Fall",
        ["year"] = "2026"
    };
}
