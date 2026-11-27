using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.StudentManagementSuite;

namespace SIMS.AuthenticationTests;

internal static class StudentMutationSuite
{
    internal static async Task Run()
    {
        await Check("Student create stores only allowed profile fields", async app =>
        {
            using var client = await Administrator(app);
            using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var users = db.Users.Count(); var before = db.Students.Count();
            var fields = Fields(db); fields["Code"] = " NEW-01 "; fields["Id"] = app.Data.StudentId.ToString();
            fields["IsDeleted"] = "true"; fields["CreatedAt"] = "1990-01-01";
            var response = await Post(client, "/Admin/Students/Create", fields);
            Expect(response.StatusCode == HttpStatusCode.Redirect, "Valid create failed.");
            var created = db.Students.AsNoTracking().Single(row => row.StudentId == "NEW-01");
            Expect(db.Students.Count() == before + 1 && db.Users.Count() == users && created.Id != app.Data.StudentId &&
                !created.IsDeleted && created.CreatedAt.Year >= 2026 && created.UpdatedAt == null && created.UserId == null, "Create accepted overposting or changed Identity.");
        });
        foreach (var deleted in new[] { false, true })
            await Check("Student duplicate code includes deleted=" + deleted, async app =>
            {
                using var client = await Administrator(app);
                using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var existing = db.Students.Single(row => row.Id == app.Data.OtherStudentId); existing.IsDeleted = deleted; db.SaveChanges();
                var fields = Fields(db); fields["Code"] = " " + existing.StudentId + " "; var before = db.Students.Count();
                var response = await Post(client, "/Admin/Students/Create", fields);
                Expect(response.StatusCode == HttpStatusCode.OK && WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()).Contains("Mã sinh viên đã được sử dụng"), "Duplicate code was not a validation error.");
                Expect(db.Students.Count() == before, "Duplicate created an extra row.");
            });
        await Check("Student create rejects required dates and invalid references", async app =>
        {
            using var client = await Administrator(app);
            using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var before = db.Students.Count();
            foreach (var mutation in new[] { "empty", "future", "order", "department", "address", "account" })
            {
                var fields = Fields(db);
                if (mutation == "empty") { fields["Code"] = " "; fields["Address"] = " "; fields["DateOfBirth"] = ""; }
                if (mutation == "future") fields["DateOfBirth"] = "9999-01-01";
                if (mutation == "order") fields["EnrollmentDate"] = "1990-01-01";
                if (mutation == "department") fields["DepartmentId"] = Guid.NewGuid().ToString();
                if (mutation == "address") fields["Address"] = new string('x', 1001);
                if (mutation == "account") fields["UserId"] = "missing-account";
                Expect((await Post(client, "/Admin/Students/Create", fields)).StatusCode == HttpStatusCode.OK, "Invalid input was not redisplayed safely: " + mutation);
            }
            Expect(db.Students.Count() == before, "Invalid data was persisted.");
        });
        await Check("Student edit allowlist preserves code key account and academic graph", async app =>
        {
            using var client = await Administrator(app);
            using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var before = AcademicSnapshot(db); var original = db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId);
            var fields = Fields(db); fields["UserId"] = original.UserId!; fields["Address"] = "Updated synthetic address";
            fields["StudentId"] = "FORGED"; fields["Code"] = "FORGED"; fields["Id"] = app.Data.OtherStudentId.ToString();
            fields["IsDeleted"] = "true"; fields["AcademicRecords[0].GPA"] = "99";
            var response = await Post(client, $"/Admin/Students/{original.Id}/Edit", fields);
            Expect(response.StatusCode == HttpStatusCode.Redirect, "Valid edit failed.");
            var row = db.Students.AsNoTracking().Single(row => row.Id == original.Id);
            Expect(row.Address == fields["Address"] && row.StudentId == original.StudentId && row.UserId == original.UserId && !row.IsDeleted &&
                row.CreatedAt == original.CreatedAt && row.UpdatedAt != null && AcademicSnapshot(db) == before, "Edit changed protected fields or academic data.");
        });
        await Check("Student delete restore preserves all child rows and dashboard scope", async app =>
        {
            using var client = await Administrator(app);
            using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var before = AcademicSnapshot(db); var rowCount = db.Students.Count();
            var path = $"/Admin/Students/{app.Data.StudentId}";
            Expect((await Post(client, path + "/Delete", new())).StatusCode == HttpStatusCode.Redirect, "Soft delete failed.");
            Expect(db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId).IsDeleted, "Student was not soft deleted.");
            var dashboard = scope.ServiceProvider.GetRequiredService<SIMS.Application.Dashboards.IDashboardQueries>();
            Expect((await dashboard.GetStudentAsync(app.Store.User.Id)).EnrollmentRows.Count == 0, "Deleted profile still exposes academics.");
            Expect((await Post(client, path + "/Restore", new())).StatusCode == HttpStatusCode.Redirect, "Restore failed.");
            Expect(!db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId).IsDeleted && db.Students.Count() == rowCount &&
                AcademicSnapshot(db) == before && (await dashboard.GetStudentAsync(app.Store.User.Id)).EnrollmentRows.Count > 0,
                "Restore lost data or failed to restore visibility.");
        });
        await Check("Student POST requires antiforgery and GET confirmations do not write", async app =>
        {
            using var client = await Administrator(app);
            using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var original = db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId);
            foreach (var action in new[] { "Create", app.Data.StudentId + "/Edit", app.Data.StudentId + "/Delete", app.Data.StudentId + "/Restore" })
                Expect((await client.PostAsync("/Admin/Students/" + action, new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.BadRequest, "Missing token was accepted.");
            await client.GetAsync($"/Admin/Students/{original.Id}/Delete"); await client.GetAsync($"/Admin/Students/{original.Id}/Restore");
            var after = db.Students.AsNoTracking().Single(row => row.Id == original.Id);
            Expect(after.IsDeleted == original.IsDeleted && after.UpdatedAt == original.UpdatedAt, "GET confirmation mutated profile.");
        });
    }

    internal static Dictionary<string, string> Fields(ApplicationDbContext db) => new()
    {
        ["Code"] = "NEW-01", ["Address"] = "Synthetic address", ["DateOfBirth"] = "2001-02-03",
        ["EnrollmentDate"] = "2020-09-01", ["DepartmentId"] = db.Departments.First(row => !row.IsDeleted).Id.ToString()
    };
    internal static async Task<HttpResponseMessage> Post(HttpClient client, string path, Dictionary<string, string> fields)
    {
        var html = await client.GetStringAsync(path);
        fields["__RequestVerificationToken"] = Token(html);
        if (!fields.ContainsKey("ExpectedUpdatedAt")) fields["ExpectedUpdatedAt"] = Hidden(html, "ExpectedUpdatedAt");
        return await client.PostAsync(path, new FormUrlEncodedContent(fields));
    }
    internal static string Hidden(string html, string name) => WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Match(html,
        "<input(?=[^>]*name=\"" + name + "\")[^>]*value=\"([^\"]*)\"").Groups[1].Value);
    internal static string AcademicSnapshot(ApplicationDbContext db, Guid? studentId = null) => JsonSerializer.Serialize(new
    {
        Enrollments = db.Enrollments.AsNoTracking().Where(row => !studentId.HasValue || row.StudentId == studentId).OrderBy(row => row.Id).Select(row => new { row.Id, row.StudentId, row.CourseId, row.SemesterId, row.Grade, row.EnrollmentDate, row.CreatedAt, row.UpdatedAt, row.IsDeleted }).ToArray(),
        Records = db.AcademicRecords.AsNoTracking().Where(row => !studentId.HasValue || row.StudentId == studentId).OrderBy(row => row.Id).Select(row => new { row.Id, row.StudentId, row.SemesterId, row.GPA, row.CPA, row.AcademicStatus, row.CreatedAt, row.UpdatedAt, row.IsDeleted }).ToArray()
    });
}
