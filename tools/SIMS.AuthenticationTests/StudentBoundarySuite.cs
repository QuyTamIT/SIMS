using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Students;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.StudentManagementSuite;
using static SIMS.AuthenticationTests.StudentMutationSuite;

namespace SIMS.AuthenticationTests;

internal static class StudentBoundarySuite
{
    internal static async Task Run()
    {
        await Check("Student service enforces validation independently of MVC", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var service = scope.ServiceProvider.GetRequiredService<IStudentManagementService>();
            var valid = new StudentWriteData(new DateTime(2001, 2, 3), "Synthetic", new DateTime(2020, 9, 1), db.Departments.First().Id, null);
            var count = db.Students.Count();
            foreach (var data in new[] { valid with { DateOfBirth = null }, valid with { Address = " " }, valid with { DepartmentId = Guid.Empty },
                valid with { EnrollmentDate = new DateTime(1990, 1, 1) }, valid with { UserId = new string('u', 451) } })
                Expect((await service.CreateAsync(new("UNIT-INVALID", data))).Outcome == StudentOutcome.Invalid, "Application relies on MVC validation.");
            Expect((await service.CreateAsync(new(new string('S', 65), valid))).Outcome == StudentOutcome.Invalid && db.Students.Count() == count,
                "Service accepted invalid code or persisted invalid input.");
        });
        await Check("Student SQL write target guard rejects original unsafe and unconfirmed targets without connecting", _ =>
        {
            var rejected = new[] {
                ("Server=HOST;Database=SIMSDb;Integrated Security=True;Encrypt=True", "HOST", "SIMSDb"),
                ("Server=HOST;Database=simsdb;Integrated Security=True;Encrypt=True", "HOST", "simsdb"),
                ("Server=HOST;Database=master;Integrated Security=True;Encrypt=True", "HOST", "master"),
                ("Server=remote-fixture.example.invalid;Database=SafeTest;Integrated Security=True;Encrypt=True;TrustServerCertificate=True", "remote-fixture.example.invalid", "SafeTest"),
                ("Server=HOST;Database=SafeTest;Integrated Security=True;Encrypt=True", "OTHER", "SafeTest"),
                ("Server=HOST;Database=SafeTest;Integrated Security=True;Encrypt=True", "HOST", "OTHER"),
                ("Server=HOST;Database=SafeTest;User Id=fixture-user;Password=invalid-configuration;Encrypt=True", "HOST", "SafeTest"),
                ("Server=HOST;Database=SafeTest;Integrated Security=True;Encrypt=False", "HOST", "SafeTest"),
                ("Server=HOST;Database=SafeTest;Integrated Security=True;Encrypt=True;AttachDbFilename=fixture.mdf", "HOST", "SafeTest"),
                ("Server=HOST;Database=SafeTest;Integrated Security=True;Encrypt=True", "", "")
            };
            foreach(var (connection, server, database) in rejected)
            {
                var refused = false;
                try { StudentWriteTestTarget.Validate(connection, server, database); } catch (InvalidOperationException) { refused = true; }
                Expect(refused, "Unsafe test target passed preflight.");
            }
            Expect(StudentWriteTestTarget.Validate("Server=HOST;Database=SafeTest;Integrated Security=True;Encrypt=True", "HOST", "SafeTest").InitialCatalog == "SafeTest", "Exact isolated target was rejected.");
            return Task.CompletedTask;
        });
        await Check("Student first account link uses eligible existing user without changing Identity", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var candidate = StudentQuerySuite.Account(db, "candidate-valid", true, true); db.SaveChanges(); db.ChangeTracker.Clear();
            var fields = Fields(db); fields["UserId"] = candidate.Id;
            Expect((await Post(client, "/Admin/Students/Create", fields)).StatusCode == HttpStatusCode.Redirect, "Eligible user link failed.");
            var row = db.Students.AsNoTracking().Single(student => student.StudentId == "NEW-01");
            Expect(row.UserId == candidate.Id && db.Users.Count() == 2 && db.UserRoles.Count(ur => ur.UserId == candidate.Id) == 1, "Link created or changed an Identity account.");
            fields["Code"] = "ANOTHER";
            Expect((await Post(client, "/Admin/Students/Create", fields)).StatusCode == HttpStatusCode.OK, "Already linked user accepted.");
            var created = db.Students.Single(student => student.Id == row.Id); created.IsDeleted = true; db.SaveChanges(); db.ChangeTracker.Clear();
            Expect((await Post(client, "/Admin/Students/Create", fields)).StatusCode == HttpStatusCode.OK, "Deleted profile's user was reused.");
        });
        foreach (var mode in new[] { "disabled", "wrong-role", "relink", "detach" })
            await Check("Student rejects unsafe account selection: " + mode, async app =>
            {
                using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var candidate = StudentQuerySuite.Account(db, "candidate-unsafe", mode != "disabled", mode != "wrong-role"); db.SaveChanges(); db.ChangeTracker.Clear();
                var fields = Fields(db); fields["UserId"] = mode == "detach" ? "" : candidate.Id;
                var path = mode is "relink" or "detach" ? $"/Admin/Students/{app.Data.StudentId}/Edit" : "/Admin/Students/Create";
                Expect((await Post(client, path, fields)).StatusCode == HttpStatusCode.OK, "Unsafe account selection was not rejected.");
                Expect(db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId).UserId == app.Store.User.Id && !db.Students.Any(row => row.UserId == candidate.Id), "Rejected account selection was persisted.");
            });
        await Check("Student edit can link an unlinked existing profile and preserve calendar dates", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var candidate = StudentQuerySuite.Account(db, "candidate-edit", true, true);
            var row = db.Students.Single(student => student.Id == app.Data.StudentId); row.UserId = null;
            row.DateOfBirth = new DateTime(2001, 2, 3, 12, 30, 0); row.EnrollmentDate = new DateTime(2020, 9, 1, 10, 0, 0);
            db.SaveChanges(); db.ChangeTracker.Clear();
            var fields = Fields(db); fields["UserId"] = candidate.Id;
            Expect((await Post(client, $"/Admin/Students/{row.Id}/Edit", fields)).StatusCode == HttpStatusCode.Redirect, "First edit link failed.");
            var after = db.Students.AsNoTracking().Single(student => student.Id == row.Id);
            Expect(after.UserId == candidate.Id && after.DateOfBirth.Hour == 12 && after.EnrollmentDate.Hour == 10, "Unchanged calendar dates lost legacy time components.");
        });
        await Check("Student stale edit and malformed version cannot overwrite newer data", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var fields = Fields(db); fields["UserId"] = app.Store.User.Id; fields["Address"] = "First writer";
            var path = $"/Admin/Students/{app.Data.StudentId}/Edit";
            Expect((await Post(client, path, fields)).StatusCode == HttpStatusCode.Redirect, "First edit failed.");
            fields["Address"] = "Stale writer"; // Reuse the original NULL token, not the new GET token.
            Expect((await Post(client, path, fields)).StatusCode == HttpStatusCode.Conflict, "Stale edit overwrote the row.");
            fields["ExpectedUpdatedAt"] = "malformed";
            Expect((await Post(client, path, fields)).StatusCode == HttpStatusCode.OK, "Invalid version was not a form error.");
            Expect(db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId).Address == "First writer", "Rejected write modified the row.");
        });
        await Check("Student optimistic token catches competing context save in test provider", async app =>
        {
            using var client = await Administrator(app); using var firstScope = app.Services.CreateScope(); using var secondScope = app.Services.CreateScope();
            var firstStore = firstScope.ServiceProvider.GetRequiredService<IStudentStore>(); var secondStore = secondScope.ServiceProvider.GetRequiredService<IStudentStore>();
            var first = (await firstStore.FindAsync(app.Data.StudentId, default))!; var second = (await secondStore.FindAsync(app.Data.StudentId, default))!;
            var version = first.UpdatedAt; first.Address = "First"; first.UpdatedAt = DateTime.UtcNow;
            Expect(await firstStore.SaveAsync(first, version, default), "First save failed.");
            second.Address = "Second"; second.UpdatedAt = DateTime.UtcNow.AddSeconds(1);
            Expect(!await secondStore.SaveAsync(second, version, default), "Competing context bypassed concurrency token.");
        });
        foreach (var conflict in new[] { "code", "department", "inactive-user", "shared-user" })
            await Check("Student restore conflict retains deleted state and academics: " + conflict, async app =>
            {
                using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var path = $"/Admin/Students/{app.Data.StudentId}"; var before = AcademicSnapshot(db);
                await Post(client, path + "/Delete", new());
                if (conflict == "code") db.Students.Single(row => row.Id == app.Data.OtherStudentId).StudentId = "SELF-STUDENT";
                if (conflict == "department") db.Departments.Single().IsDeleted = true;
                if (conflict == "inactive-user") db.Users.Single().IsActive = false;
                if (conflict == "shared-user") db.Students.Single(row => row.Id == app.Data.OtherStudentId).UserId = app.Store.User.Id;
                db.SaveChanges(); db.ChangeTracker.Clear();
                Expect((await Post(client, path + "/Restore", new())).StatusCode == HttpStatusCode.Conflict, "Restore conflict accepted.");
                Expect(db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId).IsDeleted && AcademicSnapshot(db) == before, "Failed restore changed state or children.");
            });
        await Check("Student delete restore no-op preserves timestamps and edit-deleted is blocked", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var path = $"/Admin/Students/{app.Data.StudentId}";
            await Post(client, path + "/Delete", new());
            var version = db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId).UpdatedAt;
            await Post(client, path + "/Delete", new());
            Expect(db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId).UpdatedAt == version, "Delete no-op updated timestamp.");
            Expect((await client.GetAsync(path + "/Edit")).StatusCode == HttpStatusCode.Conflict, "Deleted profile can be edited.");
            await Post(client, path + "/Restore", new());
            version = db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId).UpdatedAt;
            await Post(client, path + "/Restore", new());
            Expect(db.Students.AsNoTracking().Single(row => row.Id == app.Data.StudentId).UpdatedAt == version, "Restore no-op updated timestamp.");
        });
        await Check("Student legacy values and deleted unchanged department remain editable", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var row = db.Students.Single(student => student.Id == app.Data.StudentId); row.Address = new string('x', 1200); row.StudentId = new string('S', 70);
            db.Departments.Single().IsDeleted = true; db.SaveChanges(); db.ChangeTracker.Clear();
            var fields = FieldsForLegacy(row); fields["ReturnUrl"] = "https://example.invalid/";
            var response = await Post(client, $"/Admin/Students/{row.Id}/Edit", fields);
            Expect(response.StatusCode == HttpStatusCode.Redirect && !response.Headers.Location!.OriginalString.Contains("example.invalid"), "Legacy edit or local return URL failed.");
            var after = db.Students.AsNoTracking().Single(student => student.Id == row.Id);
            Expect(after.Address.Length == 1200 && after.StudentId.Length == 70, "Legacy values were truncated.");
            var create = new Dictionary<string, string>(fields) { ["Code"] = "NEW-DELETED-DEPT", ["Address"] = "Synthetic" };
            Expect((await Post(client, "/Admin/Students/Create", create)).StatusCode == HttpStatusCode.OK, "New profile accepted deleted department.");
        });
        await Check("Student save and read faults return safe errors without data changes", async app =>
        {
            app.FailStudentStore = true;
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var count = db.Students.Count();
            Expect((await client.GetAsync("/Admin/Students")).StatusCode == HttpStatusCode.InternalServerError, "Read failure became empty-success.");
            var fields = Fields(db); fields["__RequestVerificationToken"] = Token(await client.GetStringAsync("/"));
            var response = await client.PostAsync("/Admin/Students/Create", new FormUrlEncodedContent(fields));
            var html = await response.Content.ReadAsStringAsync();
            Expect(response.StatusCode == HttpStatusCode.InternalServerError && !html.Contains(app.Store.Password) && db.Students.Count() == count, "Store fault leaked or reported success.");
        });
        await Check("Student revoked role inactive cookie and invalid CSRF cannot write", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var count = db.Students.Count(); var fields = Fields(db); fields["__RequestVerificationToken"] = "invalid-token";
            Expect((await client.PostAsync("/Admin/Students/Create", new FormUrlEncodedContent(fields))).StatusCode == HttpStatusCode.BadRequest, "Invalid CSRF accepted.");
            DashboardAuthorizationSuite.SetRoles(app, "Student");
            Expect((await client.GetAsync("/Admin/Students")).StatusCode == HttpStatusCode.Redirect, "Revoked cookie kept access.");
            DashboardAuthorizationSuite.SetRoles(app, "Administrator", "Student"); await Login(client, app.Store.User.Email!, app.Store.Password);
            fields["__RequestVerificationToken"] = Token(await client.GetStringAsync("/Admin/Students/Create")); app.Store.User.IsActive = false;
            Expect((await client.PostAsync("/Admin/Students/Create", new FormUrlEncodedContent(fields))).StatusCode == HttpStatusCode.Redirect && db.Students.Count() == count, "Inactive cookie wrote a profile.");
        });
    }

    private static Dictionary<string, string> FieldsForLegacy(Student row) => new()
    {
        ["Address"] = row.Address, ["DateOfBirth"] = "2001-02-03", ["EnrollmentDate"] = "2020-09-01", ["DepartmentId"] = row.DepartmentId.ToString(), ["UserId"] = row.UserId ?? ""
    };
}
