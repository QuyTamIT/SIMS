using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Students;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using SIMS.Persistence.Identity;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.StudentManagementSuite;

namespace SIMS.AuthenticationTests;

internal static class StudentQuerySuite
{
    internal static async Task Run()
    {
        await Check("Student list searches code linked full name and email literally", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IStudentManagementService>();
            foreach (var search in new[] { "SELF-STUDENT", "Offline Fixture", app.Store.User.Email! })
            {
                var page = await service.GetListAsync(new(Search: search));
                Expect(page.Total == 1 && page.Rows.Single().Id == app.Data.StudentId, "Search did not scope all three fields correctly.");
            }
            Expect((await service.GetListAsync(new(Search: "%_["))).Total == 0, "Search treated literal characters as wildcards.");
        });
        await Check("Student list filters deleted department and unlinked profiles", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var service = scope.ServiceProvider.GetRequiredService<IStudentManagementService>();
            var department = new Department { Id = Guid.NewGuid(), Name = "Deleted fixture department", Code = "OLD", Description = "Synthetic", IsDeleted = true };
            db.Departments.Add(department);
            var student = new Student { Id = Guid.NewGuid(), StudentId = "UNLINKED", DepartmentId = department.Id, Address = "Synthetic" };
            db.Students.Add(student); db.SaveChanges(); db.ChangeTracker.Clear();
            var page = await service.GetListAsync(new(DepartmentId: department.Id));
            Expect(page.Total == 1 && page.Rows[0].UserId == null && page.Rows[0].DepartmentDeleted, "Left joins or department filter lost unlinked profile.");
            var active = await service.GetListAsync(new()); var all = await service.GetListAsync(new(Status: "all")); var deleted = await service.GetListAsync(new(Status: "deleted"));
            Expect(all.Total == active.Total + deleted.Total && deleted.Rows.All(row => row.IsDeleted), "Status filter is incorrect.");
            Expect((await service.GetListAsync(new(DepartmentId: Guid.NewGuid()))).Total == 0, "Unknown filter used fallback.");
            Expect(db.ChangeTracker.Entries().Count() == 0, "Read projections tracked entities.");
        });
        await Check("Student sorts stable pagination bounded pages and independent academic pages", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var service = scope.ServiceProvider.GetRequiredService<IStudentManagementService>();
            var department = db.Departments.First().Id;
            var firstDepartment = new Department { Id = Guid.NewGuid(), Code = "AAA", Name = "AAA Fixture", Description = "Synthetic" };
            var lastDepartment = new Department { Id = Guid.NewGuid(), Code = "ZZZ", Name = "ZZZ Fixture", Description = "Synthetic" };
            db.Departments.AddRange(firstDepartment, lastDepartment);
            for (var i = 0; i < 32; i++) db.Students.Add(new Student { Id = Guid.NewGuid(), StudentId = "PAGE-" + i.ToString("D2"),
                DepartmentId = i % 2 == 0 ? firstDepartment.Id : lastDepartment.Id, Address = "Synthetic", EnrollmentDate = new DateTime(2020, 1, 1).AddDays(i) });
            var example = db.Enrollments.First(row => row.StudentId == app.Data.StudentId);
            for (var i = 0; i < 25; i++)
            {
                db.Enrollments.Add(new Enrollment { Id = Guid.NewGuid(), StudentId = app.Data.StudentId, CourseId = example.CourseId, SemesterId = example.SemesterId });
                db.AcademicRecords.Add(new AcademicRecord { Id = Guid.NewGuid(), StudentId = app.Data.StudentId, SemesterId = example.SemesterId, GPA = 2.2, CPA = 3.3, AcademicStatus = "Synthetic" });
            }
            db.SaveChanges(); db.ChangeTracker.Clear();
            foreach (var sort in new[] { "code", "name", "email", "department", "enrollment" })
            {
                var ascending = await service.GetListAsync(new(Sort: sort, PageSize: 50));
                var descending = await service.GetListAsync(new(Sort: sort, Descending: true, PageSize: 50));
                Expect(ascending.Total == descending.Total && ascending.Rows.Select(row => row.Id).Distinct().Count() == ascending.Total, "Sort lost or duplicated rows.");
                if (sort == "code") Expect(ascending.Rows[0].Code == "OTHER-STUDENT" && descending.Rows[0].Code == "SELF-STUDENT", "Code direction is incorrect.");
                if (sort is "name" or "email") Expect(ascending.Rows[^1].Id == app.Data.StudentId && descending.Rows[0].Id == app.Data.StudentId, "Nullable name/email direction is incorrect.");
                if (sort == "department") Expect(ascending.Rows[0].Department == "AAA Fixture" && descending.Rows[0].Department == "ZZZ Fixture", "Department direction is incorrect.");
                if (sort == "enrollment") Expect(descending.Rows[0].Code == "PAGE-31" && ascending.Rows[0].EnrollmentDate == default, "Date direction is incorrect.");
                var first = await service.GetListAsync(new(Sort: sort, PageSize: 10));
                var second = await service.GetListAsync(new(Sort: sort, Page: 2, PageSize: 10));
                Expect(!first.Rows.Select(row => row.Id).Intersect(second.Rows.Select(row => row.Id)).Any(), "Pagination is unstable across equal keys.");
            }
            var last = await service.GetListAsync(new(Page: int.MaxValue, PageSize: 10));
            Expect(last.Number == last.Pages && last.Rows.Count <= 10, "Page clamping or Skip overflow failed.");
            var detail = (await service.GetDetailsAsync(app.Data.StudentId, 2, 2))!;
            Expect(detail.Enrollments.Number == 2 && detail.Results.Number == 2 && detail.Enrollments.Rows.Count <= 20 && detail.Results.Rows.Count <= 20 &&
                detail.Results.Rows.All(row => row.Status != "OTHER-RESULT"), "Academic paging lost ownership or bounds.");
            Expect(db.ChangeTracker.Entries().Count() == 0, "Read queries tracked rows.");
        });
        await Check("Student bad query empty state 404 and route ID resist spoofing", async app =>
        {
            using var client = await Administrator(app);
            foreach (var query in new[] { "PageSize=500", "Sort=DROP", "Status=bad", "Page=not-a-number", "DepartmentId=bad", "Search=" + new string('x', 129) })
                Expect((await client.GetAsync("/Admin/Students?" + query)).StatusCode == HttpStatusCode.BadRequest, "Bad list query accepted.");
            Expect((await client.GetAsync("/Admin/Students/" + Guid.NewGuid())).StatusCode == HttpStatusCode.NotFound, "Missing profile is not a friendly 404.");
            var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/Admin/Students/{app.Data.StudentId}?id={app.Data.OtherStudentId}"));
            Expect(html.Contains("SELF-STUDENT") && !html.Contains("OTHER-RESULT"), "Query ID overrode route ID.");
            html = WebUtility.HtmlDecode(await client.GetStringAsync("/Admin/Students?Search=nomatchingfixture"));
            Expect(html.Contains("Chưa có hồ sơ phù hợp"), "Missing filtered empty state.");
        });
        await Check("Student lookup is bounded excludes disabled wrong-role and linked-deleted users", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            for (var i = 0; i < 25; i++) Account(db, "candidate-" + i, true, true);
            Account(db, "candidate-inactive", false, true); Account(db, "candidate-faculty", true, false);
            var linked = Account(db, "candidate-linked", true, true);
            db.Students.Add(new Student { Id = Guid.NewGuid(), StudentId = "LINKED-DELETED", UserId = linked.Id, DepartmentId = db.Departments.First().Id, Address = "Synthetic", IsDeleted = true });
            db.SaveChanges(); db.ChangeTracker.Clear();
            var service = scope.ServiceProvider.GetRequiredService<IStudentManagementService>();
            Expect((await service.FindAccountsAsync("ca")).Count == 0, "Lookup fetched users on a short query.");
            var accounts = await service.FindAccountsAsync("candidate");
            Expect(accounts.Count == 20 && accounts.All(row => row.Id != "candidate-inactive" && row.Id != "candidate-faculty" && row.Id != linked.Id), "Unsafe or unbounded account options.");
            var response = await client.GetAsync("/Admin/Students/Accounts?query=candidate"); var html = await response.Content.ReadAsStringAsync();
            Expect(!html.Contains("passwordHash", StringComparison.OrdinalIgnoreCase) && !html.Contains("securityStamp", StringComparison.OrdinalIgnoreCase), "Identity secrets in lookup DTO.");
        });
        await Check("Student rendering encodes data retains filters and client validation assets", async app =>
        {
            using var client = await Administrator(app); using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Students.Single(row => row.Id == app.Data.StudentId).Address = "<script>alert('fixture')</script>"; db.SaveChanges(); db.ChangeTracker.Clear();
            var html = await client.GetStringAsync("/Admin/Students/" + app.Data.StudentId);
            Expect(html.Contains("&lt;script&gt;") && !html.Contains("<script>alert('fixture')"), "Razor failed to encode profile data.");
            html = await client.GetStringAsync("/Admin/Students?Search=SELF&Sort=name&Descending=true&PageSize=10");
            Expect(html.Contains("Sort=name") && html.Contains("PageSize=10") && html.Contains("Search=SELF") && html.Contains("/Admin/Dashboard"), "Navigation lost filters or dashboard target.");
            html = await client.GetStringAsync("/Admin/Students/Create");
            Expect(html.Contains("jquery.validate.unobtrusive") && html.Contains("students.js") && html.Contains("data-val-required") && html.Contains("account-search"), "Form client validation or account lookup missing.");
        });
    }

    internal static AppUser Account(ApplicationDbContext db, string id, bool active, bool studentRole)
    {
        var user = new AppUser { Id = id, FirstName = "Candidate", LastName = id, Email = id + "@example.invalid", UserName = id, IsActive = active };
        db.Users.Add(user);
        if (studentRole) db.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = db.Roles.Single(role => role.Name == "Student").Id });
        return user;
    }
}
