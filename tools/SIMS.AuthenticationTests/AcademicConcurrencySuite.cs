using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Courses;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.AcademicManagementSuite;
using static SIMS.AuthenticationTests.StudentMutationSuite;

namespace SIMS.AuthenticationTests;

internal static class AcademicConcurrencySuite
{
    internal static async Task Run()
    {
        await Check("Course versions advance across requests when stored version is ahead of wall clock", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var row = db.Courses.Single(c => c.Code == "OWN-1"); var initial = DateTime.UtcNow.AddDays(1); row.UpdatedAt = initial; db.SaveChanges(); db.ChangeTracker.Clear();
            var fields = CourseManagementSuite.Fields(db); fields["Title"] = "First update";
            Expect((await Post(client, $"/Admin/Courses/{row.Id}/Edit", fields)).StatusCode == HttpStatusCode.Redirect, "First update failed.");
            var first = db.Courses.AsNoTracking().Single(c => c.Id == row.Id).UpdatedAt;
            fields = CourseManagementSuite.Fields(db); fields["Title"] = "Second update"; await Post(client, $"/Admin/Courses/{row.Id}/Edit", fields);
            var second = db.Courses.AsNoTracking().Single(c => c.Id == row.Id).UpdatedAt;
            Expect(first > initial && second > first, "Version went backwards and could reuse a stale timestamp.");
        });
        foreach (var faculty in new[] { false, true })
            foreach (var restore in new[] { false, true })
                await Check($"7A/7B Department recheck at write boundary faculty={faculty} restore={restore}", async app =>
                {
                    using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var department = new Department { Id = Guid.NewGuid(), Code = "GUARD", Name = "Guard department", Description = "Synthetic" }; db.Departments.Add(department);
                    var id = Guid.NewGuid();
                    if (restore)
                    {
                        if (faculty) db.Faculties.Add(new Faculty { Id = id, FacultyId = "RESTORE-GUARD", Title = "Synthetic", DepartmentId = department.Id, IsDeleted = true });
                        else db.Students.Add(new Student { Id = id, StudentId = "RESTORE-GUARD", Address = "Synthetic", DepartmentId = department.Id, IsDeleted = true });
                    }
                    db.SaveChanges(); db.ChangeTracker.Clear();
                    app.FacultyTransactions.BeforeBegin = _ =>
                    {
                        using var writer = app.Services.CreateScope(); var other = writer.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                        other.Departments.Single(d => d.Id == department.Id).IsDeleted = true; other.SaveChanges();
                    };
                    var module = faculty ? "Faculties" : "Students";
                    var fields = restore ? new Dictionary<string, string>() : faculty ? FacultyMutationSuite.Fields(db) : StudentMutationSuite.Fields(db);
                    fields["DepartmentId"] = department.Id.ToString();
                    var response = await Post(client, $"/Admin/{module}/" + (restore ? $"{id}/Restore" : "Create"), fields);
                    var invalidActive = faculty ? db.Faculties.AsNoTracking().Any(f => f.DepartmentId == department.Id && !f.IsDeleted) : db.Students.AsNoTracking().Any(s => s.DepartmentId == department.Id && !s.IsDeleted);
                    Expect(db.Departments.AsNoTracking().Single(d => d.Id == department.Id).IsDeleted && !invalidActive && response.StatusCode != HttpStatusCode.Redirect, "Related profile write skipped its atomic Department guard.");
                });
        await Check("Department new child after confirmation is checked in transaction", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await Post(client, "/Admin/Departments/Create", DepartmentMutationSuite.Fields()); var id = db.Departments.AsNoTracking().Single(d => d.Code == "NEW-DEPT").Id;
            app.FacultyTransactions.BeforeBegin = context => { context.Students.Add(new Student { Id = Guid.NewGuid(), StudentId = "NEW-CHILD", Address = "Synthetic", DepartmentId = id }); context.SaveChanges(); context.ChangeTracker.Clear(); };
            Expect((await Post(client, $"/Admin/Departments/{id}/Delete", new())).StatusCode == HttpStatusCode.Conflict && !db.Departments.AsNoTracking().Single(d => d.Id == id).IsDeleted, "Department ignored interleaved child.");
        });
        await Check("Course graph is checked after interleaved prerequisite update", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var a = db.Courses.AsNoTracking().Single(c => c.Code == "OWN-1"); var b = db.Courses.AsNoTracking().Single(c => c.Code == "OWN-2");
            app.FacultyTransactions.BeforeBegin = context => { context.Courses.Single(c => c.Id == b.Id).PrerequisiteCourseId = a.Id; context.SaveChanges(); context.ChangeTracker.Clear(); };
            var fields = CourseManagementSuite.Fields(db); fields["PrerequisiteCourseId"] = b.Id.ToString();
            await Post(client, $"/Admin/Courses/{a.Id}/Edit", fields);
            Expect(db.Courses.AsNoTracking().Single(c => c.Id == a.Id).PrerequisiteCourseId == null, "Interleaved graph cycle was saved.");
        });
        await Check("Assignment rechecks Faculty deletion inside write boundary", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); await Post(client, "/Admin/Courses/Create", CourseManagementSuite.Fields(db)); var id = db.Courses.AsNoTracking().Single(c => c.Code == "NEW-COURSE").Id;
            app.FacultyTransactions.BeforeBegin = context => { context.Faculties.Single(f => f.Id == app.Data.FacultyId).IsDeleted = true; context.SaveChanges(); context.ChangeTracker.Clear(); };
            await Post(client, $"/Admin/Courses/{id}/Assignment", new() { ["AssignedFacultyId"] = app.Data.FacultyId.ToString() });
            Expect(db.Courses.AsNoTracking().Single(c => c.Id == id).AssignedFacultyId == null, "Assigned deleted Faculty after preflight.");
        });
        await Check("Course EF token catches competing context and stale forms preserve input", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var store = scope.ServiceProvider.GetRequiredService<ICourseStore>(); var id = db.Courses.Where(c => c.Code == "OWN-1").Select(c => c.Id).First();
            var old = (await store.FindAsync(id, default))!;
            using (var competing = app.Services.CreateScope()) { var other = competing.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var winner = other.Courses.Single(c => c.Id == id); winner.Title = "Winner"; winner.UpdatedAt = DateTime.UtcNow; await other.SaveChangesAsync(); }
            old.Title = "Stale"; old.UpdatedAt = DateTime.UtcNow.AddTicks(1); Expect(!await store.SaveAsync(old, false, null, CourseWriteKind.Profile, default), "EF concurrency predicate missing."); db.ChangeTracker.Clear();
            var fields = CourseManagementSuite.Fields(db); fields["ExpectedUpdatedAt"] = ""; fields["Title"] = "Retained input"; var response = await Post(client, $"/Admin/Courses/{id}/Edit", fields);
            Expect(response.StatusCode == HttpStatusCode.Conflict && (await response.Content.ReadAsStringAsync()).Contains("Retained input") && db.Courses.AsNoTracking().Single(c => c.Id == id).Title == "Winner", "Stale edit overwrote or lost input.");
        });
        await Check("Academic transaction failure is safe and no-op does not change timestamps", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var id = db.Courses.First(c => c.Code == "OWN-1").Id;
            await Post(client, $"/Admin/Courses/{id}/Restore", new()); Expect(db.Courses.AsNoTracking().Single(c => c.Id == id).UpdatedAt == null, "No-op changed timestamp.");
            app.FacultyTransactions.BeforeBegin = _ => throw new InvalidOperationException(app.Store.Password);
            var response = await Post(client, $"/Admin/Courses/{id}/Delete", new()); Expect(response.StatusCode == HttpStatusCode.InternalServerError && !(await response.Content.ReadAsStringAsync()).Contains(app.Store.Password) && !db.Courses.AsNoTracking().Single(c => c.Id == id).IsDeleted, "Transaction failure leaked or changed state.");
        });
    }
}
