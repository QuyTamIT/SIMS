using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Faculties;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.FacultyManagementSuite;

namespace SIMS.AuthenticationTests;

internal static class FacultyQuerySuite
{
    internal static async Task Run()
    {
        await Check("Faculty search four fields and literal wildcards", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var service = scope.ServiceProvider.GetRequiredService<IFacultyManagementService>();
            foreach (var query in new[] { "SELF-FACULTY", "Offline Fixture", app.Store.User.Email! }) { var page = await service.GetListAsync(new(Search: query)); Expect(page.Total == 1 && page.Rows[0].Id == app.Data.FacultyId, "Faculty search lost linked data."); }
            Expect((await service.GetListAsync(new(Search: "Lecturer"))).Total > 0 && (await service.GetListAsync(new(Search: "%_["))).Total == 0, "Title/literal search incorrect.");
        });
        await Check("Faculty unlinked deleted profiles departments and no tracking", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var service = scope.ServiceProvider.GetRequiredService<IFacultyManagementService>();
            var dept = new Department { Id = Guid.NewGuid(), Code = "OLD", Name = "Old department", Description = "Synthetic", IsDeleted = true }; db.Departments.Add(dept);
            db.Faculties.Add(new Faculty { Id = Guid.NewGuid(), FacultyId = "UNLINKED", Title = "Synthetic", DepartmentId = dept.Id, IsDeleted = true }); db.SaveChanges(); db.ChangeTracker.Clear();
            var page = await service.GetListAsync(new(DepartmentId: dept.Id, Status: "deleted")); Expect(page.Total == 1 && page.Rows[0].Name == null && page.Rows[0].DepartmentDeleted, "Left join/filter lost profile.");
            var all = await service.GetListAsync(new(Status: "all")); var active = await service.GetListAsync(new()); var deleted = await service.GetListAsync(new(Status: "deleted"));
            Expect(all.Total == active.Total + deleted.Total && db.ChangeTracker.Entries().Count() == 0, "Status counts or tracking incorrect.");
        });
        await Check("Faculty stable six sorts bounds and assigned course paging scope", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var service = scope.ServiceProvider.GetRequiredService<IFacultyManagementService>(); var dept = db.Departments.First().Id;
            for (var i = 0; i < 27; i++) { db.Faculties.Add(new Faculty { Id = Guid.NewGuid(), FacultyId = "PAGE-" + i.ToString("D2"), Title = "Title-" + i.ToString("D2"), HireDate = new DateTime(2020, 1, 1).AddDays(i), DepartmentId = dept }); db.Courses.Add(new Course { Id = Guid.NewGuid(), Code = "OWN-PAGE-" + i.ToString("D2"), Title = "Synthetic", Description = "Synthetic", DepartmentId = dept, AssignedFacultyId = app.Data.FacultyId }); }
            db.SaveChanges(); db.ChangeTracker.Clear();
            foreach (var sort in new[] { "code", "name", "email", "title", "hireDate", "department" })
            {
                var a = await service.GetListAsync(new(Sort: sort, PageSize: 50)); var b = await service.GetListAsync(new(Sort: sort, Descending: true, PageSize: 50));
                if (sort == "code") Expect(a.Rows[0].Code == "OTHER-FACULTY" && b.Rows[0].Code == "SELF-FACULTY", "Code sort direction wrong.");
                if (sort is "name" or "email") Expect(a.Rows[^1].Id == app.Data.FacultyId && b.Rows[0].Id == app.Data.FacultyId, "NULL sort direction wrong.");
                if (sort == "hireDate") Expect(b.Rows[0].Code == "PAGE-26", "Hire date sort direction wrong.");
                var p1 = await service.GetListAsync(new(Sort: sort, PageSize: 10)); var p2 = await service.GetListAsync(new(Sort: sort, Page: 2, PageSize: 10)); Expect(!p1.Rows.Select(f => f.Id).Intersect(p2.Rows.Select(f => f.Id)).Any(), "Unstable equal-key pagination.");
            }
            var last = await service.GetListAsync(new(Page: int.MaxValue, PageSize: 10)); Expect(last.Number == last.Pages && last.Rows.Count <= 10, "Skip overflow or page bound failed.");
            var detail = (await service.GetDetailsAsync(app.Data.FacultyId, coursePage: 2))!;
            Expect(detail.Courses.Number == 2 && detail.Courses.Rows.Count <= 20 && detail.Courses.Rows.All(c => c.Code.StartsWith("OWN-")), "Course scope/page incorrect.");
        });
        await Check("Faculty course active deleted all and cross-department relations remain visible", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var service = scope.ServiceProvider.GetRequiredService<IFacultyManagementService>();
            var dept = new Department { Id = Guid.NewGuid(), Code = "OTHER", Name = "Other department", Description = "Synthetic", IsDeleted = true }; db.Departments.Add(dept);
            db.Courses.Add(new Course { Id = Guid.NewGuid(), Code = "CROSS", Title = "Synthetic", Description = "Synthetic", DepartmentId = dept.Id, AssignedFacultyId = app.Data.FacultyId }); db.SaveChanges(); db.ChangeTracker.Clear();
            var active = (await service.GetDetailsAsync(app.Data.FacultyId))!; var deleted = (await service.GetDetailsAsync(app.Data.FacultyId, "deleted"))!; var all = (await service.GetDetailsAsync(app.Data.FacultyId, "all"))!;
            Expect(all.AllCourses == active.Courses.Total + deleted.Courses.Total && active.Courses.Rows.Any(c => c.Code == "CROSS" && c.DepartmentDeleted) && all.Courses.Rows.All(c => c.Code != "FOREIGN"), "Course filter discarded existing assignment.");
            Expect(db.ChangeTracker.Entries().Count() == 0, "Faculty details tracked entities.");
        });
        await Check("Faculty lookup bounded and scoped by real role linkage", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var service = scope.ServiceProvider.GetRequiredService<IFacultyManagementService>();
            for (var i = 0; i < 25; i++) FacultyBoundarySuite.Account(db, "candidate-" + i, true, true);
            FacultyBoundarySuite.Account(db, "candidate-inactive", false, true); FacultyBoundarySuite.Account(db, "candidate-wrong-role", true, false); db.SaveChanges(); db.ChangeTracker.Clear();
            Expect((await service.FindAccountsAsync("ca")).Count == 0, "Short query fetched accounts."); var rows = await service.FindAccountsAsync("candidate");
            Expect(rows.Count == 20 && rows.All(u => u.Id != "candidate-inactive" && u.Id != "candidate-wrong-role"), "Unbounded or unsafe lookup.");
            var html = await client.GetStringAsync("/Admin/Faculties/Accounts?query=candidate"); Expect(!html.Contains("passwordHash", StringComparison.OrdinalIgnoreCase) && !html.Contains("securityStamp", StringComparison.OrdinalIgnoreCase), "Identity secrets leaked.");
        });
        await Check("Faculty invalid queries 404 encoding filters and shell navigation", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            foreach (var query in new[] { "PageSize=999", "Sort=DROP", "Status=wrong", "Page=bad", "DepartmentId=bad", "Search=" + new string('x', 129) }) Expect((await client.GetAsync("/Admin/Faculties?" + query)).StatusCode == HttpStatusCode.BadRequest, "Invalid list query accepted.");
            Expect((await client.GetAsync("/Admin/Faculties/" + Guid.NewGuid())).StatusCode == HttpStatusCode.NotFound && (await client.GetAsync($"/Admin/Faculties/{app.Data.FacultyId}?courseStatus=bad")).StatusCode == HttpStatusCode.BadRequest, "Missing/filter error status wrong.");
            db.Faculties.Single(f => f.Id == app.Data.FacultyId).Title = "<script>alert('fixture')</script>"; db.SaveChanges(); db.ChangeTracker.Clear();
            var html = await client.GetStringAsync($"/Admin/Faculties/{app.Data.FacultyId}?id={app.Data.OtherFacultyId}"); Expect(html.Contains("&lt;script&gt;") && !html.Contains("<script>alert") && html.Contains("SELF-FACULTY") && !html.Contains("FOREIGN"), "Encoding or route ID binding failed.");
            html = await client.GetStringAsync("/Admin/Faculties?Search=SELF&Sort=title&PageSize=10"); Expect(html.Contains("Search=SELF") && html.Contains("Sort=title") && html.Contains("PageSize=10") && html.Contains("/Admin/Students") && html.Contains("/Admin/Dashboard"), "Shared navigation or filter state lost.");
            html = await client.GetStringAsync("/Admin/Faculties/Create"); Expect(html.Contains("foundation.css") && html.Contains("data-account-endpoint=\"/Admin/Faculties/Accounts\"") && html.Contains("jquery.validate.unobtrusive") && html.Contains("data-val-required"), "Faculty form lacks shared UI/validation.");
        });
    }
}
