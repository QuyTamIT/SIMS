using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.AcademicManagementSuite;
using static SIMS.AuthenticationTests.StudentMutationSuite;

namespace SIMS.AuthenticationTests;

internal static class AcademicAuthorizationSuite
{
    internal static async Task Run()
    {
        foreach (var role in new[] { "anonymous", "Student", "Faculty", "Administrator" })
            await Check("Academic all Admin routes enforce server role: " + role, async app =>
            {
                HttpClient client;
                if (role == "Administrator") client = await Admin(app);
                else { DashboardAuthorizationSuite.SetRoles(app, role); client = app.Client(); if (role != "anonymous") await Login(client, app.Store.User.Email!, app.Store.Password); }
                using (client)
                {
                    using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var dept = db.Departments.First().Id; var course = db.Courses.First(c => c.Code == "OWN-1").Id;
                    var paths = new[]{"/Admin/Departments","/Admin/Departments/Create",$"/Admin/Departments/{dept}",$"/Admin/Departments/{dept}/Edit",$"/Admin/Departments/{dept}/Delete",$"/Admin/Departments/{dept}/Restore",
                        "/Admin/Courses","/Admin/Courses/Create",$"/Admin/Courses/{course}",$"/Admin/Courses/{course}/Edit",$"/Admin/Courses/{course}/Delete",$"/Admin/Courses/{course}/Restore",$"/Admin/Courses/{course}/Assignment","/Admin/Courses/References?kind=faculty"};
                    foreach (var path in paths)
                    {
                        var response = await client.GetAsync(path); var expected = role == "Administrator" ? HttpStatusCode.OK : role == "anonymous" ? HttpStatusCode.Redirect : HttpStatusCode.Forbidden;
                        Expect(response.StatusCode == expected, "Unexpected Admin GET authorization/status."); if (role == "Administrator") Expect(response.Headers.CacheControl?.NoStore == true, "Academic PII cached.");
                    }
                    foreach (var path in new[] { "/Admin/Departments/Create", $"/Admin/Departments/{dept}/Edit", $"/Admin/Departments/{dept}/Delete", $"/Admin/Departments/{dept}/Restore", "/Admin/Courses/Create", $"/Admin/Courses/{course}/Edit", $"/Admin/Courses/{course}/Delete", $"/Admin/Courses/{course}/Restore", $"/Admin/Courses/{course}/Assignment" })
                    {
                        var response = await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>()));
                        Expect(response.StatusCode == (role == "Administrator" ? HttpStatusCode.BadRequest : role == "anonymous" ? HttpStatusCode.Redirect : HttpStatusCode.Forbidden), "Unauthorized or CSRF-free Academic POST accepted.");
                    }
                }
            });
        await Check("Academic inactive revoked cookie logout and ReturnUrl are safe", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var fields = DepartmentMutationSuite.Fields(); fields["ReturnUrl"] = "https://example.invalid/";
            var response = await Post(client, "/Admin/Departments/Create", fields); Expect(response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location?.OriginalString == "/Admin/Departments", "Academic open redirect.");
            var before = db.Courses.Count(); DashboardAuthorizationSuite.SetRoles(app, "Faculty");
            Expect((await client.GetAsync("/Admin/Courses")).StatusCode == HttpStatusCode.Redirect, "Revoked Admin cookie remained usable.");
            DashboardAuthorizationSuite.SetRoles(app, "Administrator"); await Login(client, app.Store.User.Email!, app.Store.Password);
            var token = Token(await client.GetStringAsync("/Admin/Courses/Create")); app.Store.User.IsActive = false;
            var course = CourseManagementSuite.Fields(db); course["__RequestVerificationToken"] = token;
            Expect((await client.PostAsync("/Admin/Courses/Create", new FormUrlEncodedContent(course))).StatusCode == HttpStatusCode.Redirect && db.Courses.Count() == before, "Inactive cookie wrote Course.");
            app.Store.User.IsActive = true; await Login(client, app.Store.User.Email!, app.Store.Password); token = Token(await client.GetStringAsync("/Admin/Courses"));
            await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string> { { "__RequestVerificationToken", token } }));
            Expect((await client.GetAsync("/Admin/Courses")).StatusCode == HttpStatusCode.Redirect, "Logout did not protect new route.");
        });
        foreach (var role in new[] { "Student", "Faculty" })
            await Check("Portal cross-role and anonymous direct URLs: " + role, async app =>
            {
                using var client = await AcademicPortalSuite.Portal(app, role); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var id = db.Courses.First(c => c.Code == "OWN-1").Id;
                var own = role == "Faculty" ? "/Faculty/Courses" : "/Student/Courses"; var other = role == "Faculty" ? "/Student/Courses" : "/Faculty/Courses";
                Expect((await client.GetAsync(own)).Headers.CacheControl?.NoStore == true, "Portal cached personal scope.");
                Expect((await client.GetAsync(other)).StatusCode == HttpStatusCode.Forbidden, "Role crossed portal boundary.");
                using var anonymous = app.Client(); foreach (var path in new[] { "/Faculty/Courses", "/Student/Courses", $"/Faculty/Courses/{id}/Students", $"/Student/Courses/{id}" })
                    Expect((await anonymous.GetAsync(path)).StatusCode == HttpStatusCode.Redirect, "Anonymous portal access.");
            });
    }
}
