using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.FacultyManagementSuite;
using static SIMS.AuthenticationTests.StudentMutationSuite;

namespace SIMS.AuthenticationTests;

internal static class FacultyMutationSuite
{
    internal static async Task Run()
    {
        await Check("Faculty create only profile with immutable server keys", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var fields = Fields(db); fields["Id"] = app.Data.FacultyId.ToString(); fields["IsDeleted"] = "true"; fields["CreatedAt"] = "1990-01-01";
            var users = db.Users.Count();
            Expect((await Post(client, "/Admin/Faculties/Create", fields)).StatusCode == HttpStatusCode.Redirect, "Faculty create failed.");
            var row = db.Faculties.AsNoTracking().Single(f => f.FacultyId == "NEW-FACULTY");
            Expect(row.Id != app.Data.FacultyId && !row.IsDeleted && row.UserId == null && row.CreatedAt.Year >= 2026 && row.UpdatedAt == null && db.Users.Count() == users,
                "Faculty create accepted protected fields or created Identity.");
        });
        foreach (var deleted in new[] { false, true })
            await Check("Faculty duplicate includes deleted=" + deleted, async app =>
            {
                using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var row = db.Faculties.Single(f => f.Id == app.Data.OtherFacultyId); row.IsDeleted = deleted; db.SaveChanges(); db.ChangeTracker.Clear();
                var fields = Fields(db); fields["Code"] = " " + row.FacultyId + " "; var count = db.Faculties.Count();
                var response = await Post(client, "/Admin/Faculties/Create", fields);
                Expect(response.StatusCode == HttpStatusCode.OK && db.Faculties.Count() == count && WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()).Contains("Mã giảng viên đã được sử dụng"), "Duplicate faculty accepted.");
            });
        await Check("Faculty rejects invalid fields references and account", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var count = db.Faculties.Count();
            foreach (var invalid in new[] { "code", "title", "date", "department", "user" })
            {
                var fields = Fields(db);
                if (invalid == "code") fields["Code"] = " "; if (invalid == "title") fields["Title"] = new string('x', 129);
                if (invalid == "date") fields["HireDate"] = ""; if (invalid == "department") fields["DepartmentId"] = Guid.NewGuid().ToString();
                if (invalid == "user") fields["UserId"] = "not-found";
                Expect((await Post(client, "/Admin/Faculties/Create", fields)).StatusCode == HttpStatusCode.OK, "Invalid Faculty input not redisplayed.");
            }
            Expect(db.Faculties.Count() == count, "Invalid profile persisted.");
        });
        await Check("Faculty edit allowlist keeps code account assignments and academics", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var snapshot = Snapshot(db); var fields = Fields(db); fields["UserId"] = app.Store.User.Id; fields["Title"] = "Updated title";
            fields["Id"] = app.Data.OtherFacultyId.ToString(); fields["FacultyId"] = "FORGED"; fields["Code"] = "FORGED"; fields["IsDeleted"] = "true"; fields["AssignedCourses[0].AssignedFacultyId"] = Guid.NewGuid().ToString();
            Expect((await Post(client, $"/Admin/Faculties/{app.Data.FacultyId}/Edit", fields)).StatusCode == HttpStatusCode.Redirect, "Valid faculty edit failed.");
            var row = db.Faculties.AsNoTracking().Single(f => f.Id == app.Data.FacultyId);
            Expect(row.Title == "Updated title" && row.FacultyId == "SELF-FACULTY" && row.UserId == app.Store.User.Id && !row.IsDeleted && Snapshot(db) == snapshot, "Faculty edit overposted relationships.");
        });
        await Check("Faculty active assignment blocks delete without changing relations", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var snapshot = Snapshot(db);
            var response = await Post(client, $"/Admin/Faculties/{app.Data.FacultyId}/Delete", new());
            Expect(response.StatusCode == HttpStatusCode.Conflict && !db.Faculties.AsNoTracking().Single(f => f.Id == app.Data.FacultyId).IsDeleted && Snapshot(db) == snapshot, "Assigned Faculty was deleted or course was changed.");
        });
        await Check("Faculty unassigned delete restore preserves all course academic data", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await Post(client, "/Admin/Faculties/Create", Fields(db)); var id = db.Faculties.AsNoTracking().Single(f => f.FacultyId == "NEW-FACULTY").Id; var snapshot = Snapshot(db);
            Expect((await Post(client, $"/Admin/Faculties/{id}/Delete", new())).StatusCode == HttpStatusCode.Redirect && db.Faculties.AsNoTracking().Single(f => f.Id == id).IsDeleted, "Unassigned delete failed.");
            Expect((await Post(client, $"/Admin/Faculties/{id}/Restore", new())).StatusCode == HttpStatusCode.Redirect && !db.Faculties.AsNoTracking().Single(f => f.Id == id).IsDeleted && Snapshot(db) == snapshot, "Restore lost assignments/data.");
        });
        await Check("Faculty CSRF and confirmation GET safety", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            foreach (var suffix in new[] { "Create", app.Data.FacultyId + "/Edit", app.Data.FacultyId + "/Delete", app.Data.FacultyId + "/Restore" })
                Expect((await client.PostAsync("/Admin/Faculties/" + suffix, new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.BadRequest, "Faculty POST missing CSRF accepted.");
            var before = db.Faculties.AsNoTracking().Single(f => f.Id == app.Data.FacultyId).UpdatedAt;
            await client.GetAsync($"/Admin/Faculties/{app.Data.FacultyId}/Delete"); await client.GetAsync($"/Admin/Faculties/{app.Data.FacultyId}/Restore");
            Expect(db.Faculties.AsNoTracking().Single(f => f.Id == app.Data.FacultyId).UpdatedAt == before, "GET mutated Faculty.");
        });
    }
    internal static Dictionary<string, string> Fields(ApplicationDbContext db) => new() { ["Code"] = " NEW-FACULTY ", ["Title"] = "Thạc sĩ", ["HireDate"] = "2030-02-03", ["DepartmentId"] = db.Departments.First(f => !f.IsDeleted).Id.ToString() };
    internal static string Snapshot(ApplicationDbContext db) => System.Text.Json.JsonSerializer.Serialize(new
    {
        Courses = db.Courses.AsNoTracking().OrderBy(c => c.Id).Select(c => new { c.Id, c.AssignedFacultyId, c.DepartmentId, c.Code, c.Title, c.Description, c.Credits, c.PrerequisiteCourseId, c.IsDeleted, c.CreatedAt, c.UpdatedAt }).ToArray(),
        Academics = AcademicSnapshot(db)
    });
}
