using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Courses;
using SIMS.Application.Departments;
using SIMS.Application.Portals;
using SIMS.Application.Dashboards;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.AcademicManagementSuite;

namespace SIMS.AuthenticationTests;

internal static class AcademicQuerySuite
{
    internal static async Task Run()
    {
        await Check("Academic search filters sorts stable paging and no tracking", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var courses = scope.ServiceProvider.GetRequiredService<ICourseManagementService>(); var departments = scope.ServiceProvider.GetRequiredService<IDepartmentManagementService>(); var dept = db.Departments.First().Id;
            for (var i = 0; i < 27; i++) { db.Departments.Add(new Department { Id = Guid.NewGuid(), Code = "PAGE-D-" + i.ToString("D2"), Name = "Name-" + i.ToString("D2"), Description = "Synthetic" }); db.Courses.Add(new Course { Id = Guid.NewGuid(), Code = "PAGE-C-" + i.ToString("D2"), Title = "Title-" + i.ToString("D2"), Description = "Synthetic", Credits = i + 1, DepartmentId = dept }); }
            db.SaveChanges(); db.ChangeTracker.Clear();
            foreach (var sort in new[] { "code", "title", "credits", "department", "faculty" })
            {
                var a = await courses.GetListAsync(new(Search: "PAGE-C", Sort: sort, PageSize: 10)); var b = await courses.GetListAsync(new(Search: "PAGE-C", Sort: sort, Page: 2, PageSize: 10));
                Expect(a.Total == 27 && !a.Rows.Select(c => c.Id).Intersect(b.Rows.Select(c => c.Id)).Any(), "Course paging unstable.");
                var reverse = await courses.GetListAsync(new(Search: "PAGE-C", Sort: sort, Descending: true)); if (sort is "code" or "title" or "credits") Expect(reverse.Rows[0].Credits == 27, "Course sort direction wrong.");
            }
            foreach (var sort in new[] { "code", "name" }) { var page = await departments.GetListAsync(new(Search: "PAGE-D", Sort: sort, Descending: true)); Expect(page.Total == 27 && page.Rows[0].Code == "PAGE-D-26", "Department sort/search wrong."); }
            var last = await courses.GetListAsync(new(Page: int.MaxValue, PageSize: 10)); Expect(last.Number == last.Pages, "Page overflow not clamped.");
            Expect((await courses.GetListAsync(new(Search: "%_["))).Total == 0 && (await departments.GetListAsync(new(Search: "%_["))).Total == 0, "Literal search wildcard handling wrong.");
            Expect((await courses.GetListAsync(new(DepartmentId: dept, Credits: 3, Assignment: "unassigned"))).Total == 1, "Course combined filter wrong.");
            Expect((await courses.GetListAsync(new(FacultyId: app.Data.FacultyId))).Total == 2, "Faculty GUID filter wrong.");
            Expect((await courses.GetListAsync(new(Search: app.Store.User.FirstName))).Total == 2, "Teacher Identity name search wrong.");
            Expect(db.ChangeTracker.Entries().Count() == 0, "Academic reads tracked entities.");
        });
        await Check("Academic malformed queries missing records encoding and references are safe", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            foreach (var path in new[] { "/Admin/Departments?PageSize=999", "/Admin/Departments?Sort=bad", "/Admin/Courses?Sort=DROP", "/Admin/Courses?DepartmentId=bad", "/Admin/Courses?Credits=-1", "/Admin/Courses?Assignment=bad", "/Admin/Courses/References?kind=bad" })
                Expect((await client.GetAsync(path)).StatusCode == HttpStatusCode.BadRequest, "Invalid Academic query accepted.");
            foreach (var path in new[] { "/Admin/Departments/", "/Admin/Courses/" }) Expect((await client.GetAsync(path + Guid.NewGuid())).StatusCode == HttpStatusCode.NotFound, "Missing academic row not 404.");
            var row = db.Courses.Single(c => c.Code == "OWN-1"); row.Title = "<script>fixture</script>"; db.SaveChanges(); db.ChangeTracker.Clear();
            var html = await client.GetStringAsync($"/Admin/Courses/{row.Id}?id={Guid.NewGuid()}"); Expect(html.Contains("&lt;script&gt;") && !html.Contains("<script>fixture"), "Course XSS or route binding failed.");
            html = await client.GetStringAsync("/Admin/Courses/References?kind=faculty"); Expect(!html.Contains("passwordHash", StringComparison.OrdinalIgnoreCase) && !html.Contains("securityStamp", StringComparison.OrdinalIgnoreCase), "Reference endpoint leaked Identity secrets.");
        });
        foreach (var faculty in new[] { true, false })
            await Check("Portal ambiguous profiles expose no academic rows: " + faculty, async app =>
            {
                using var client = await AcademicPortalSuite.Portal(app, faculty ? "Faculty" : "Student"); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var portal = scope.ServiceProvider.GetRequiredService<IAcademicPortalQueries>();
                if (faculty) db.Faculties.Add(new Faculty { Id = Guid.NewGuid(), FacultyId = "DUP", Title = "Synthetic", DepartmentId = db.Departments.First().Id, UserId = app.Store.User.Id });
                else db.Students.Add(new Student { Id = Guid.NewGuid(), StudentId = "DUP", Address = "Synthetic", DepartmentId = db.Departments.First().Id, UserId = app.Store.User.Id });
                db.SaveChanges(); db.ChangeTracker.Clear(); var data = faculty ? await portal.GetFacultyCoursesAsync(app.Store.User.Id, new()) : await portal.GetStudentCoursesAsync(app.Store.User.Id, new());
                Expect(data.State == ProfileState.Ambiguous && data.Page.Total == 0 && data.Semesters.Count == 0 && data.Departments.Count == 0, "Ambiguous profile loaded data.");
                var path = faculty ? "/Faculty/Courses" : "/Student/Courses"; var html = await client.GetStringAsync(path); Expect(!html.Contains("OWN-1") && !html.Contains("FOREIGN"), "Ambiguous profile HTML leaked courses.");
                Expect((await client.GetAsync(path + "?Page=bad")).StatusCode == HttpStatusCode.BadRequest, "Malformed portal query accepted.");
            });
        await Check("Roster pagination preserves enrollment grades and returns untracked rows", async app =>
        {
            using var client = await AcademicPortalSuite.Portal(app, "Faculty"); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var portal = scope.ServiceProvider.GetRequiredService<IAcademicPortalQueries>(); var id = db.Courses.First(c => c.Code == "OWN-1").Id; var term = db.Semesters.First(s => s.IsActive && !s.IsDeleted).Id;
            for (var i = 0; i < 25; i++) db.Enrollments.Add(new Enrollment { Id = Guid.NewGuid(), StudentId = app.Data.StudentId, CourseId = id, SemesterId = term, Grade = 9 }); db.SaveChanges(); db.ChangeTracker.Clear();
            var first = (await portal.GetRosterAsync(app.Store.User.Id, id, new(PageSize: 10)))!; var second = (await portal.GetRosterAsync(app.Store.User.Id, id, new(Page: 2, PageSize: 10)))!;
            Expect(first.Students.Total == 27 && first.Students.Rows.Count == 10 && !first.Students.Rows.Select(r => r.EnrollmentId).Intersect(second.Students.Rows.Select(r => r.EnrollmentId)).Any(), "Roster deduplicated records or paging unstable.");
            var expectedGrades = await db.Enrollments.AsNoTracking().Where(e => e.CourseId == id && e.SemesterId == term)
                .ToDictionaryAsync(e => e.Id, e => e.Grade);
            Expect(first.Students.Rows.Concat(second.Students.Rows).All(r => expectedGrades.TryGetValue(r.EnrollmentId, out var grade) && grade == r.Grade)
                && !db.ChangeTracker.Entries().Any(), "Roster grade differs from its scoped enrollment or the query tracked entities.");
        });
        foreach (var faculty in new[] { true, false })
            await Check("Portal unavailable Department and missing profile cannot fall back: " + faculty, async app =>
            {
                using var client = await AcademicPortalSuite.Portal(app, faculty ? "Faculty" : "Student"); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var portal = scope.ServiceProvider.GetRequiredService<IAcademicPortalQueries>();
                var department = db.Departments.First(); department.IsDeleted = true; db.SaveChanges(); db.ChangeTracker.Clear();
                var data = faculty ? await portal.GetFacultyCoursesAsync(app.Store.User.Id, new()) : await portal.GetStudentCoursesAsync(app.Store.User.Id, new());
                Expect(data.State == ProfileState.Unavailable && data.Page.Total == 0, "Unavailable Department loaded courses.");
                db.Departments.Single(d => d.Id == department.Id).IsDeleted = false;
                if (faculty) db.Faculties.Single(f => f.Id == app.Data.FacultyId).IsDeleted = true; else db.Students.Single(s => s.Id == app.Data.StudentId).IsDeleted = true;
                db.SaveChanges(); db.ChangeTracker.Clear(); data = faculty ? await portal.GetFacultyCoursesAsync(app.Store.User.Id, new()) : await portal.GetStudentCoursesAsync(app.Store.User.Id, new());
                Expect(data.State == ProfileState.Missing && data.Page.Total == 0 && data.Departments.Count == 0, "Missing profile fell back to another user.");
                var html = await client.GetStringAsync(faculty ? "/Faculty/Courses" : "/Student/Courses"); Expect(!html.Contains("FOREIGN") && !html.Contains("OWN-1"), "Missing profile leaked scoped HTML.");
            });
    }
}
