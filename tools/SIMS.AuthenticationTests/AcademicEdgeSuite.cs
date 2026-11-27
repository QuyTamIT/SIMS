using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Academics;
using SIMS.Application.Courses;
using SIMS.Application.Departments;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.AcademicManagementSuite;
using static SIMS.AuthenticationTests.StudentMutationSuite;

namespace SIMS.AuthenticationTests;

internal static class AcademicEdgeSuite
{
    internal static async Task Run()
    {
        await Check("Department Restore duplicate code remains archived", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var d = NewDepartment(); d.Code = db.Departments.First().Code; d.IsDeleted = true; db.Departments.Add(d); db.SaveChanges(); db.ChangeTracker.Clear();
            Expect((await Post(client, $"/Admin/Departments/{d.Id}/Restore", new())).StatusCode == HttpStatusCode.Conflict && db.Departments.AsNoTracking().Single(row => row.Id == d.Id).IsDeleted, "Duplicate Department restored.");
        });
        foreach (var kind in new[] { "Student", "Faculty", "Course" })
            await Check("Department individually protects active relation: " + kind, async app =>
            {
                using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var d = NewDepartment(); db.Departments.Add(d);
                if (kind == "Student") db.Students.Add(new Student { Id = Guid.NewGuid(), StudentId = "ONLY-CHILD", Address = "Synthetic", DepartmentId = d.Id });
                if (kind == "Faculty") db.Faculties.Add(new Faculty { Id = Guid.NewGuid(), FacultyId = "ONLY-CHILD", Title = "Synthetic", DepartmentId = d.Id });
                if (kind == "Course") db.Courses.Add(NewCourse(d.Id)); db.SaveChanges(); db.ChangeTracker.Clear();
                Expect((await Post(client, $"/Admin/Departments/{d.Id}/Delete", new())).StatusCode == HttpStatusCode.Conflict && !db.Departments.AsNoTracking().Single(row => row.Id == d.Id).IsDeleted, "Department dropped an active relation.");
            });
        await Check("Department with archived children archives and restores without losing foreign keys", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var d = NewDepartment(); db.Departments.Add(d);
            var child = NewCourse(d.Id); child.IsDeleted = true; db.Courses.Add(child); db.SaveChanges(); db.ChangeTracker.Clear();
            Expect((await Post(client, $"/Admin/Departments/{d.Id}/Delete", new())).StatusCode == HttpStatusCode.Redirect, "Archived reference incorrectly blocked Department.");
            Expect((await Post(client, $"/Admin/Departments/{d.Id}/Restore", new())).StatusCode == HttpStatusCode.Redirect && db.Courses.AsNoTracking().Single(c => c.Id == child.Id).DepartmentId == d.Id, "Archived FK changed.");
        });
        await Check("Course dependent prerequisite gate and restore ordering preserve FK", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var dept = db.Departments.First().Id;
            var a = NewCourse(dept); var b = NewCourse(dept); b.Code = "DEPENDENT"; b.PrerequisiteCourseId = a.Id; db.Courses.AddRange(a, b); db.SaveChanges(); db.ChangeTracker.Clear();
            Expect((await Post(client, $"/Admin/Courses/{a.Id}/Delete", new())).StatusCode == HttpStatusCode.Conflict, "Prerequisite Course deleted while used.");
            await Post(client, $"/Admin/Courses/{b.Id}/Delete", new()); await Post(client, $"/Admin/Courses/{a.Id}/Delete", new());
            Expect((await Post(client, $"/Admin/Courses/{b.Id}/Restore", new())).StatusCode == HttpStatusCode.Conflict, "Restored with deleted prerequisite.");
            await Post(client, $"/Admin/Courses/{a.Id}/Restore", new());
            Expect((await Post(client, $"/Admin/Courses/{b.Id}/Restore", new())).StatusCode == HttpStatusCode.Redirect && db.Courses.AsNoTracking().Single(c => c.Id == b.Id).PrerequisiteCourseId == a.Id, "Restore prerequisite ordering or FK incorrect.");
        });
        foreach (var kind in new[] { "code", "department", "faculty", "cycle" })
            await Check("Course Restore conflicts preserve deleted state: " + kind, async app =>
            {
                using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var d = NewDepartment(); db.Departments.Add(d); var c = NewCourse(d.Id); c.IsDeleted = true;
                if (kind == "code") c.Code = "OWN-1"; if (kind == "department") d.IsDeleted = true; if (kind == "faculty") c.AssignedFacultyId = app.Data.OtherFacultyId; if (kind == "cycle") c.PrerequisiteCourseId = c.Id;
                db.Courses.Add(c); db.SaveChanges(); db.ChangeTracker.Clear(); var before = AcademicSnapshot(db);
                Expect((await Post(client, $"/Admin/Courses/{c.Id}/Restore", new())).StatusCode == HttpStatusCode.Conflict && db.Courses.AsNoTracking().Single(row => row.Id == c.Id).IsDeleted && AcademicSnapshot(db) == before, "Course restore bypassed prerequisite conflict.");
            });
        foreach (var kind in new[] { "deleted", "department", "inactive", "role", "shared" })
            await Check("Assignment eligibility rejects Faculty condition: " + kind, async app =>
            {
                using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var c = NewCourse(db.Departments.First().Id); db.Courses.Add(c);
                var f = db.Faculties.Single(row => row.Id == app.Data.FacultyId);
                if (kind == "deleted") f.IsDeleted = true;
                if (kind == "department") { var d = NewDepartment(); d.IsDeleted = true; db.Departments.Add(d); f.DepartmentId = d.Id; }
                if (kind == "inactive") db.Users.Single(u => u.Id == app.Store.User.Id).IsActive = false;
                if (kind == "role") db.UserRoles.RemoveRange(db.UserRoles.Where(r => r.UserId == app.Store.User.Id && db.Roles.Any(role => role.Id == r.RoleId && role.Name == "Faculty")));
                if (kind == "shared") db.Faculties.Add(new Faculty { Id = Guid.NewGuid(), FacultyId = "SHARED", Title = "Synthetic", DepartmentId = f.DepartmentId, UserId = f.UserId, IsDeleted = true });
                db.SaveChanges(); db.ChangeTracker.Clear(); await Post(client, $"/Admin/Courses/{c.Id}/Assignment", new() { ["AssignedFacultyId"] = f.Id.ToString() });
                Expect(db.Courses.AsNoTracking().Single(row => row.Id == c.Id).AssignedFacultyId == null, "Unsafe Faculty assignment saved.");
            });
        await Check("Academic validation is independent of MVC and legacy unchanged values survive", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var courses = scope.ServiceProvider.GetRequiredService<ICourseManagementService>(); var departments = scope.ServiceProvider.GetRequiredService<IDepartmentManagementService>();
            var input = new CourseInput("VALID", "Valid", "", 3, db.Departments.First().Id, null); var count = db.Courses.Count();
            foreach (var invalid in new[] { input with { Code = " " }, input with { Title = new string('x', 257) }, input with { Credits = 0 }, input with { DepartmentId = Guid.Empty }, input with { PrerequisiteCourseId = Guid.NewGuid() } })
                Expect((await courses.SaveAsync(null, invalid, null)).Outcome == AcademicOutcome.Invalid, "Application depends on MVC validation.");
            Expect((await departments.SaveAsync(null, new(" ", " ", ""), null)).Outcome == AcademicOutcome.Invalid && db.Courses.Count() == count, "Invalid Department or Course saved.");
            var d = NewDepartment(); d.Code = new string('d', 70); d.Name = new string('n', 140); d.Description = new string('x', 2100); db.Departments.Add(d);
            var c = NewCourse(d.Id); c.Code = new string('c', 70); c.Title = new string('t', 300); c.Description = new string('x', 4100); c.Credits = 0; db.Courses.Add(c); db.SaveChanges(); db.ChangeTracker.Clear();
            Expect((await courses.SaveAsync(c.Id, new(c.Code, c.Title, c.Description, c.Credits, c.DepartmentId, null), null)).Outcome == AcademicOutcome.Unchanged, "Legacy Course could not remain unchanged.");
            Expect((await departments.SaveAsync(d.Id, new(d.Code, d.Name, d.Description), null)).Outcome == AcademicOutcome.Unchanged, "Legacy Department could not remain unchanged.");
        });
    }
    private static Department NewDepartment() => new() { Id = Guid.NewGuid(), Code = "EDGE-DEPT", Name = "Edge department", Description = "Synthetic" };
    private static Course NewCourse(Guid department) => new() { Id = Guid.NewGuid(), Code = "EDGE-COURSE", Title = "Edge course", Description = "Synthetic", DepartmentId = department, Credits = 3 };
}
