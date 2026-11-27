using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.AcademicManagementSuite;
using static SIMS.AuthenticationTests.StudentMutationSuite;

namespace SIMS.AuthenticationTests;

internal static class CourseManagementSuite
{
    internal static async Task Run()
    {
        await Check("Course CRUD and state transitions preserve enrollments", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var academic = AcademicSnapshot(db);
            var fields = Fields(db); fields["AssignedFacultyId"] = app.Data.FacultyId.ToString(); fields["IsDeleted"] = "true";
            Expect((await Post(client, "/Admin/Courses/Create", fields)).StatusCode == HttpStatusCode.Redirect, "Create Course failed.");
            var row = db.Courses.AsNoTracking().Single(c => c.Code == "NEW-COURSE"); Expect(row.AssignedFacultyId == null && !row.IsDeleted, "Course form bypassed assignment use case.");
            fields = Fields(db); fields["Title"] = "Changed course"; fields["Code"] = "FORGED";
            Expect((await Post(client, $"/Admin/Courses/{row.Id}/Edit", fields)).StatusCode == HttpStatusCode.Redirect, "Edit Course failed.");
            Expect(db.Courses.AsNoTracking().Single(c => c.Id == row.Id).Code == "NEW-COURSE", "Course code changed.");
            Expect((await Post(client, $"/Admin/Courses/{row.Id}/Delete", new())).StatusCode == HttpStatusCode.Redirect, "Course archive failed.");
            Expect((await Post(client, $"/Admin/Courses/{row.Id}/Restore", new())).StatusCode == HttpStatusCode.Redirect && AcademicSnapshot(db) == academic, "Course restore changed academics.");
        });
        await Check("Course prerequisites reject self cycle missing and deleted parent", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var a = db.Courses.AsNoTracking().Single(c => c.Code == "OWN-1"); var b = db.Courses.AsNoTracking().Single(c => c.Code == "OWN-2");
            var fields = Fields(db); fields["Title"] = a.Title; fields["PrerequisiteCourseId"] = a.Id.ToString();
            Expect((await Post(client, $"/Admin/Courses/{a.Id}/Edit", fields)).StatusCode == HttpStatusCode.OK && db.Courses.AsNoTracking().Single(c => c.Id == a.Id).PrerequisiteCourseId == null, "Self prerequisite saved.");
            fields["PrerequisiteCourseId"] = b.Id.ToString(); await Post(client, $"/Admin/Courses/{a.Id}/Edit", fields);
            fields["PrerequisiteCourseId"] = a.Id.ToString(); await Post(client, $"/Admin/Courses/{b.Id}/Edit", fields);
            Expect(db.Courses.AsNoTracking().Single(c => c.Id == b.Id).PrerequisiteCourseId == null, "Two-course cycle saved.");
            foreach (var invalid in new[] { Guid.NewGuid(), db.Courses.Single(c => c.Code == "DELETED").Id }) { fields["PrerequisiteCourseId"] = invalid.ToString(); await Post(client, $"/Admin/Courses/{b.Id}/Edit", fields); Expect(db.Courses.AsNoTracking().Single(c => c.Id == b.Id).PrerequisiteCourseId == null, "Invalid prerequisite saved."); }
        });
        await Check("Course validation duplicate and relationships block unsafe writes", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var count = db.Courses.Count();
            foreach (var invalid in new[] { "credits", "department", "code", "title" }) { var fields = Fields(db); if (invalid == "credits") fields["Credits"] = "0"; if (invalid == "department") fields["DepartmentId"] = Guid.NewGuid().ToString(); if (invalid == "code") fields["Code"] = " DELETED "; if (invalid == "title") fields["Title"] = " "; await Post(client, "/Admin/Courses/Create", fields); }
            Expect(db.Courses.Count() == count, "Invalid or duplicate Course saved.");
            var id = db.Courses.First(c => c.Code == "OWN-1").Id; Expect((await Post(client, $"/Admin/Courses/{id}/Delete", new())).StatusCode == HttpStatusCode.Conflict && !db.Courses.AsNoTracking().Single(c => c.Id == id).IsDeleted, "Enrollment Course was archived.");
        });
    }
    internal static Dictionary<string, string> Fields(ApplicationDbContext db) => new() { ["Code"] = " NEW-COURSE ", ["Title"] = "New course", ["Description"] = "Synthetic", ["Credits"] = "3", ["DepartmentId"] = db.Departments.First(d => !d.IsDeleted).Id.ToString() };
}
