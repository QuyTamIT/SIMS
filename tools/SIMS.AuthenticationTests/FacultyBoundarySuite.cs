using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Faculties;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using SIMS.Persistence.Identity;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.FacultyManagementSuite;
using static SIMS.AuthenticationTests.FacultyMutationSuite;
using static SIMS.AuthenticationTests.StudentMutationSuite;

namespace SIMS.AuthenticationTests;

internal static class FacultyBoundarySuite
{
    internal static async Task Run()
    {
        await Check("Faculty assignment added after GET is checked inside write transaction", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var id = await NewProfile(client, db); var path = $"/Admin/Faculties/{id}/Delete"; var html = await client.GetStringAsync(path);
            var begunBefore = app.FacultyTransactions.Begun; var commitsBefore = app.FacultyTransactions.Committed;
            app.FacultyTransactions.BeforeBegin = context =>
            {
                context.Courses.Add(new Course { Id = Guid.NewGuid(), Code = "INTERLEAVED", Title = "Synthetic", Description = "Synthetic", DepartmentId = context.Departments.First().Id, AssignedFacultyId = id });
                context.SaveChanges(); context.ChangeTracker.Clear();
            };
            var response = await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string> { { "__RequestVerificationToken", Token(html) }, { "ExpectedUpdatedAt", Hidden(html, "ExpectedUpdatedAt") } }));
            Expect(response.StatusCode == HttpStatusCode.Conflict && app.FacultyTransactions.Begun == begunBefore + 1 && app.FacultyTransactions.Committed == commitsBefore &&
                !db.Faculties.AsNoTracking().Single(f => f.Id == id).IsDeleted && db.Courses.Any(c => c.Code == "INTERLEAVED" && c.AssignedFacultyId == id), "Assignment gate relied on GET or changed the new assignment.");
        });
        await Check("Faculty deleted courses retain FK through delete restore and active restored assignments", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var id = await NewProfile(client, db);
            var course = new Course { Id = Guid.NewGuid(), Code = "HISTORY", Title = "Synthetic", Description = "Synthetic", DepartmentId = db.Departments.First().Id, AssignedFacultyId = id, IsDeleted = true };
            db.Courses.Add(course); db.SaveChanges(); db.ChangeTracker.Clear(); var snapshot = Snapshot(db);
            await Post(client, $"/Admin/Faculties/{id}/Delete", new());
            Expect(db.Faculties.AsNoTracking().Single(f => f.Id == id).IsDeleted && Snapshot(db) == snapshot, "Deleted course blocked delete or was modified.");
            // An external writer assigns an active course while the profile is deleted; Restore must preserve it.
            db.Courses.Single(c => c.Id == course.Id).IsDeleted = false; db.SaveChanges(); db.ChangeTracker.Clear(); snapshot = Snapshot(db);
            Expect((await Post(client, $"/Admin/Faculties/{id}/Restore", new())).StatusCode == HttpStatusCode.Redirect && Snapshot(db) == snapshot, "Restore incorrectly removed active assignment.");
        });
        await Check("Faculty assignment gate includes courses whose department is deleted", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Departments.Single().IsDeleted = true; db.SaveChanges(); db.ChangeTracker.Clear();
            Expect((await Post(client, $"/Admin/Faculties/{app.Data.FacultyId}/Delete", new())).StatusCode == HttpStatusCode.Conflict, "Unavailable department hid an assigned course.");
        });
        foreach (var fault in new[] { "code", "department", "user", "shared" })
            await Check("Faculty Restore rejects conflict: " + fault, async app =>
            {
                using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var id = await NewProfile(client, db);
                var user = Account(db, "restore-user", true, true); db.Faculties.Single(f => f.Id == id).UserId = user.Id; db.SaveChanges(); db.ChangeTracker.Clear();
                await Post(client, $"/Admin/Faculties/{id}/Delete", new());
                if (fault == "code") { var other = db.Faculties.Single(f => f.Id == app.Data.OtherFacultyId); other.FacultyId = "NEW-FACULTY"; other.IsDeleted = true; }
                if (fault == "department") db.Departments.Single().IsDeleted = true;
                if (fault == "user") db.Users.Single(u => u.Id == user.Id).IsActive = false;
                if (fault == "shared") db.Faculties.Single(f => f.Id == app.Data.OtherFacultyId).UserId = user.Id;
                db.SaveChanges(); db.ChangeTracker.Clear(); var snapshot = Snapshot(db);
                Expect((await Post(client, $"/Admin/Faculties/{id}/Restore", new())).StatusCode == HttpStatusCode.Conflict && db.Faculties.AsNoTracking().Single(f => f.Id == id).IsDeleted && Snapshot(db) == snapshot, "Restore conflict changed state or relations.");
            });
        foreach (var fault in new[] { "inactive", "wrong-role", "linked-deleted", "relink", "detach" })
            await Check("Faculty rejects unsafe Identity link: " + fault, async app =>
            {
                using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var user = Account(db, "candidate", fault != "inactive", fault != "wrong-role");
                if (fault == "linked-deleted") db.Faculties.Add(new Faculty { Id = Guid.NewGuid(), FacultyId = "OLD", Title = "Synthetic", DepartmentId = db.Departments.First().Id, UserId = user.Id, IsDeleted = true });
                db.SaveChanges(); db.ChangeTracker.Clear(); var fields = FacultyMutationSuite.Fields(db); fields["UserId"] = fault == "detach" ? "" : user.Id;
                var path = fault is "relink" or "detach" ? $"/Admin/Faculties/{app.Data.FacultyId}/Edit" : "/Admin/Faculties/Create";
                Expect((await Post(client, path, fields)).StatusCode == HttpStatusCode.OK && db.Faculties.AsNoTracking().Single(f => f.Id == app.Data.FacultyId).UserId == app.Store.User.Id, "Unsafe link persisted.");
            });
        await Check("Faculty first link accepts dual-role user with Student profile and no Identity writes", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var user = Account(db, "dual-role", true, true);
            db.Roles.Add(new IdentityRole("Student") { Id = "student-test" }); db.UserRoles.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = "student-test" });
            db.Students.Add(new Student { Id = Guid.NewGuid(), StudentId = "DUAL", Address = "Synthetic", DepartmentId = db.Departments.First().Id, UserId = user.Id }); db.SaveChanges(); db.ChangeTracker.Clear();
            var count = db.Users.Count(); var fields = FacultyMutationSuite.Fields(db); fields["UserId"] = user.Id;
            Expect((await Post(client, "/Admin/Faculties/Create", fields)).StatusCode == HttpStatusCode.Redirect && db.Users.Count() == count && db.Faculties.Any(f => f.UserId == user.Id), "Dual-role/Student profile linking rejected or Identity created.");
        });
        await Check("Faculty Edit first linking and legacy dates title department survive", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var id = await NewProfile(client, db); var user = Account(db, "link-edit", true, true);
            var row = db.Faculties.Single(f => f.Id == id); row.Title = new string('T', 150); row.FacultyId = new string('C', 70); row.HireDate = new DateTime(2030, 2, 3, 12, 30, 0); db.Departments.Single().IsDeleted = true; db.SaveChanges(); db.ChangeTracker.Clear();
            var fields = new Dictionary<string, string> { { "Title", row.Title }, { "HireDate", "2030-02-03" }, { "DepartmentId", row.DepartmentId.ToString() }, { "UserId", user.Id }, { "ReturnUrl", "https://example.invalid" } };
            var response = await Post(client, $"/Admin/Faculties/{id}/Edit", fields); var after = db.Faculties.AsNoTracking().Single(f => f.Id == id);
            Expect(response.StatusCode == HttpStatusCode.Redirect && !response.Headers.Location!.OriginalString.Contains("example.invalid") && after.HireDate.Hour == 12 && after.Title.Length == 150 && after.FacultyId.Length == 70 && after.UserId == user.Id, "Legacy edit truncated data or shifted date.");
        });
        await Check("Faculty stale version and no-op cannot overwrite state", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var id = await NewProfile(client, db); var path = $"/Admin/Faculties/{id}/Edit"; var fields = FacultyMutationSuite.Fields(db); fields["Title"] = "First writer";
            await Post(client, path, fields); fields["Title"] = "Stale writer";
            var stale = await Post(client, path, fields);
            Expect(stale.StatusCode == HttpStatusCode.Conflict && (await stale.Content.ReadAsStringAsync()).Contains("Stale writer") && db.Faculties.AsNoTracking().Single(f => f.Id == id).Title == "First writer", "Stale edit lost input or overwrote row.");
            fields["ExpectedUpdatedAt"] = "bad-token"; Expect((await Post(client, path, fields)).StatusCode == HttpStatusCode.OK, "Bad version was accepted.");
            await Post(client, $"/Admin/Faculties/{id}/Delete", new()); var version = db.Faculties.AsNoTracking().Single(f => f.Id == id).UpdatedAt;
            await Post(client, $"/Admin/Faculties/{id}/Delete", new()); Expect(db.Faculties.AsNoTracking().Single(f => f.Id == id).UpdatedAt == version, "No-op changed timestamp.");
            Expect((await client.GetAsync(path)).StatusCode == HttpStatusCode.Conflict, "Deleted faculty edit allowed.");
        });
        await Check("Faculty EF expected timestamp rejects competing edit without overwriting", async app =>
        {
            using var client = await Administrator(app);
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var store = scope.ServiceProvider.GetRequiredService<IFacultyStore>();
            var id = await NewProfile(client, db);
            var old = (await store.FindAsync(id, default))!;
            using (var competing = app.Services.CreateScope())
            {
                var other = competing.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var fresh = other.Faculties.Single(f => f.Id == id);
                fresh.Title = "Competing saved title"; fresh.UpdatedAt = DateTime.UtcNow;
                await other.SaveChangesAsync();
            }
            old.Title = "Stale title"; old.UpdatedAt = DateTime.UtcNow.AddTicks(1);
            Expect(!await store.SaveEditAsync(old, null, default), "EF concurrency predicate was not enforced.");
            Expect(db.Faculties.AsNoTracking().Single(f => f.Id == id).Title == "Competing saved title", "Stale edit overwrote the winner.");
        });
        await Check("Faculty delete rechecks timestamp inside transaction after service preflight", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var id = await NewProfile(client, db);
            var commitsBefore = app.FacultyTransactions.Committed;
            app.FacultyTransactions.BeforeBegin = context =>
            {
                var fresh = context.Faculties.Single(f => f.Id == id); fresh.Title = "Concurrent title"; fresh.UpdatedAt = DateTime.UtcNow;
                context.SaveChanges(); context.ChangeTracker.Clear();
            };
            var response = await Post(client, $"/Admin/Faculties/{id}/Delete", new());
            var row = db.Faculties.AsNoTracking().Single(f => f.Id == id);
            Expect(response.StatusCode == HttpStatusCode.Conflict && !row.IsDeleted && row.Title == "Concurrent title" && app.FacultyTransactions.Committed == commitsBefore, "Delete ignored a post-preflight change.");
        });
        await Check("Faculty application validation is independent of MVC", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var service = scope.ServiceProvider.GetRequiredService<IFacultyManagementService>();
            var valid = new FacultyWriteData("Synthetic", new DateTime(2030, 1, 1), db.Departments.First().Id, null); var count = db.Faculties.Count();
            foreach (var data in new[] { valid with { Title = " " }, valid with { Title = new string('x', 129) }, valid with { HireDate = DateTime.MinValue }, valid with { DepartmentId = Guid.Empty }, valid with { UserId = new string('u', 451) } })
                Expect((await service.CreateAsync(new("INVALID", data))).Outcome == FacultyOutcome.Invalid, "Application relies on MVC validation.");
            Expect((await service.CreateAsync(new(new string('c', 65), valid))).Outcome == FacultyOutcome.Invalid && db.Faculties.Count() == count, "Application allowed invalid code.");
        });
        await Check("Faculty transaction failure stays safe and does not report success", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var id = await NewProfile(client, db); var before = Snapshot(db);
            app.FacultyTransactions.BeforeBegin = _ => throw new InvalidOperationException(app.Store.Password);
            var response = await Post(client, $"/Admin/Faculties/{id}/Delete", new());
            Expect(response.StatusCode == HttpStatusCode.InternalServerError && !(await response.Content.ReadAsStringAsync()).Contains(app.Store.Password) && !db.Faculties.AsNoTracking().Single(f => f.Id == id).IsDeleted && Snapshot(db) == before, "Transaction failure leaked or changed state.");
        });
        await Check("Faculty cookie role revocation inactive and wrong CSRF cannot write", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var count = db.Faculties.Count(); var fields = FacultyMutationSuite.Fields(db); fields["__RequestVerificationToken"] = "bad";
            Expect((await client.PostAsync("/Admin/Faculties/Create", new FormUrlEncodedContent(fields))).StatusCode == HttpStatusCode.BadRequest, "Bad CSRF accepted.");
            DashboardAuthorizationSuite.SetRoles(app, "Faculty"); Expect((await client.GetAsync("/Admin/Faculties")).StatusCode == HttpStatusCode.Redirect, "Revoked role cookie accepted.");
            DashboardAuthorizationSuite.SetRoles(app, "Administrator", "Faculty"); await Login(client, app.Store.User.Email!, app.Store.Password); fields["__RequestVerificationToken"] = Token(await client.GetStringAsync("/Admin/Faculties/Create")); app.Store.User.IsActive = false;
            Expect((await client.PostAsync("/Admin/Faculties/Create", new FormUrlEncodedContent(fields))).StatusCode == HttpStatusCode.Redirect && db.Faculties.Count() == count, "Inactive cookie wrote Faculty.");
        });
    }
    internal static async Task<Guid> NewProfile(HttpClient client, ApplicationDbContext db) { Expect((await Post(client, "/Admin/Faculties/Create", FacultyMutationSuite.Fields(db))).StatusCode == HttpStatusCode.Redirect, "Setup profile failed."); return db.Faculties.AsNoTracking().Single(f => f.FacultyId == "NEW-FACULTY").Id; }
    internal static AppUser Account(ApplicationDbContext db, string id, bool active, bool facultyRole)
    {
        var user = new AppUser { Id = id, FirstName = "Candidate", LastName = id, UserName = id, Email = id + "@example.invalid", IsActive = active }; db.Users.Add(user);
        if (facultyRole) db.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = db.Roles.Single(r => r.Name == "Faculty").Id }); return user;
    }
}
