using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.AcademicManagementSuite;
using static SIMS.AuthenticationTests.StudentMutationSuite;

namespace SIMS.AuthenticationTests;

internal static class TeachingAssignmentSuite
{
    internal static async Task Run()
    {
        await Check("Assignment set change clear use existing Faculty and preserve academic data", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var academic = AcademicSnapshot(db);
            await Post(client, "/Admin/Courses/Create", CourseManagementSuite.Fields(db)); var id = db.Courses.AsNoTracking().Single(c => c.Code == "NEW-COURSE").Id;
            var other = db.Faculties.Single(f => f.Id == app.Data.OtherFacultyId); other.UserId = null; db.SaveChanges(); db.ChangeTracker.Clear();
            foreach (var faculty in new[] { app.Data.FacultyId.ToString(), app.Data.OtherFacultyId.ToString(), "" })
            {
                var response = await Post(client, $"/Admin/Courses/{id}/Assignment", new() { ["AssignedFacultyId"] = faculty });
                Expect(response.StatusCode == HttpStatusCode.Redirect, "Assignment transition failed: " + response.StatusCode + "; server-only Original validation error=" + (await response.Content.ReadAsStringAsync()).Contains("Original field is required"));
                Expect(db.Courses.AsNoTracking().Single(c => c.Id == id).AssignedFacultyId == (faculty.Length == 0 ? (Guid?)null : Guid.Parse(faculty)), "Assignment did not persist requested target.");
            }
            Expect(AcademicSnapshot(db) == academic, "Assignment changed enrollments or grades.");
        });
        await Check("Assignment rejects invalid Faculty stale token CSRF and archived assign but permits cleanup", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await Post(client, "/Admin/Courses/Create", CourseManagementSuite.Fields(db)); var id = db.Courses.AsNoTracking().Single(c => c.Code == "NEW-COURSE").Id; var path = $"/Admin/Courses/{id}/Assignment";
            await Post(client, path, new() { ["AssignedFacultyId"] = Guid.NewGuid().ToString() }); Expect(db.Courses.AsNoTracking().Single(c => c.Id == id).AssignedFacultyId == null, "Missing Faculty accepted.");
            await Post(client, path, new() { ["AssignedFacultyId"] = app.Data.FacultyId.ToString() });
            Expect((await Post(client, path, new() { ["AssignedFacultyId"] = "", ["ExpectedUpdatedAt"] = "" })).StatusCode == HttpStatusCode.Conflict, "Stale assignment overwrote newer data.");
            Expect((await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.BadRequest, "Assignment CSRF accepted.");
            await Post(client, $"/Admin/Courses/{id}/Delete", new());
            Expect((await Post(client, path, new() { ["AssignedFacultyId"] = app.Data.OtherFacultyId.ToString() })).StatusCode == HttpStatusCode.Conflict, "Archived Course assigned.");
            Expect((await Post(client, path, new() { ["AssignedFacultyId"] = "" })).StatusCode == HttpStatusCode.Redirect && db.Courses.AsNoTracking().Single(c => c.Id == id).AssignedFacultyId == null, "Archived assignment cleanup blocked.");
        });
    }
}
