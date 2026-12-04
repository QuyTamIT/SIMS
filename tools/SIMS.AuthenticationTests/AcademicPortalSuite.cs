using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;
using SIMS.Application.Portals;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class AcademicPortalSuite
{
    internal static async Task Run()
    {
        await Check("Faculty portal owns assigned courses and filters active semester roster", async app =>
        {
            using var client = await Portal(app, "Faculty"); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var data = await scope.ServiceProvider.GetRequiredService<IAcademicPortalQueries>().GetFacultyCoursesAsync(app.Store.User.Id, new());
            Expect(data.Page.Total == 2, "Faculty query scope incorrect.");
            var html = await Html(client, "/Faculty/Courses"); Expect(html.Contains("OWN-1") && !html.Contains("FOREIGN") && !html.Contains("DELETED"), "Faculty list scope failed.");
            var own = db.Courses.First(c => c.Code == "OWN-1").Id; var other = db.Courses.First(c => c.Code == "FOREIGN").Id; var active = db.Semesters.First(s => s.IsActive && !s.IsDeleted).Id;
            html = await client.GetStringAsync($"/Faculty/Courses/{own}/Students?SemesterId={active}");
            Expect(html.Contains("SELF-STUDENT") && html.Contains("OTHER-STUDENT") && !html.Contains("Past fixture term"), "Roster omitted authorized students or included an inactive semester.");
            var roster = await scope.ServiceProvider.GetRequiredService<IAcademicPortalQueries>().GetRosterAsync(app.Store.User.Id, own, new(SemesterId: active));
            Expect(roster != null && roster.Students.Rows.Count == 2 &&
                roster.Students.Rows.Single(r => r.Code == "SELF-STUDENT").Grade == 7.5 &&
                roster.Students.Rows.Single(r => r.Code == "OTHER-STUDENT").Grade == 6,
                "Roster must expose only the assigned course grades for the selected active term.");
            Expect((await client.GetAsync($"/Faculty/Courses/{other}/Students")).StatusCode == HttpStatusCode.NotFound, "Faculty read another teacher's roster.");
            var past = db.Semesters.First(s => !s.IsActive && !s.IsDeleted).Id;
            Expect((await client.GetAsync($"/Faculty/Courses/{own}/Students?SemesterId={past}")).StatusCode == HttpStatusCode.NotFound, "Historical roster access broadened without history schema.");
        });
        await Check("Student portal shows own courses teacher and department semester filters", async app =>
        {
            using var client = await Portal(app, "Student"); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var data = await scope.ServiceProvider.GetRequiredService<IAcademicPortalQueries>().GetStudentCoursesAsync(app.Store.User.Id, new());
            Expect(data.Page.Total == 2, "Student query scope incorrect.");
            var past = db.Semesters.First(s => !s.IsActive && !s.IsDeleted).Id; var dept = db.Departments.First().Id;
            var html = await Html(client, $"/Student/Courses?DepartmentId={dept}&SemesterId={past}");
            Expect(html.Contains("OWN-1") && !html.Contains("OWN-2") && !html.Contains("FOREIGN") && WebUtility.HtmlDecode(html).Contains(app.Store.User.FirstName), "Student course semester/teacher scope failed.");
            var own = db.Courses.First(c => c.Code == "OWN-1").Id; var other = db.Courses.First(c => c.Code == "FOREIGN").Id;
            html = await client.GetStringAsync($"/Student/Courses/{own}"); Expect(!html.Contains("OTHER-STUDENT") && !html.Contains("OTHER-RESULT"), "Student course details leaked other students.");
            Expect((await client.GetAsync($"/Student/Courses/{other}")).StatusCode == HttpStatusCode.NotFound, "Student read non-enrolled Course.");
            Expect((await client.GetAsync($"/Faculty/Courses/{own}/Students")).StatusCode == HttpStatusCode.Forbidden, "Student reached roster endpoint.");
        });
        await Check("Faculty portal rechecks assignment on every request", async app =>
        {
            using var client = await Portal(app, "Faculty"); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var row = db.Courses.Single(c => c.Code == "OWN-1");
            Expect((await client.GetAsync($"/Faculty/Courses/{row.Id}/Students")).StatusCode == HttpStatusCode.OK, "Initial roster failed.");
            row.AssignedFacultyId = app.Data.OtherFacultyId; await db.SaveChangesAsync();
            Expect((await client.GetAsync($"/Faculty/Courses/{row.Id}/Students")).StatusCode == HttpStatusCode.NotFound, "Old teacher retained roster access.");
        });
    }
    internal static async Task<HttpClient> Portal(TestApplication app, string role)
    {
        DashboardAuthorizationSuite.SetRoles(app, role); app.StudentFixtures = true; var client = app.Client(); await Login(client, app.Store.User.Email!, app.Store.Password); return client;
    }
    private static async Task<string> Html(HttpClient client, string path)
    {
        var response = await client.GetAsync(path); var html = await response.Content.ReadAsStringAsync();
        var error = System.Text.RegularExpressions.Regex.Match(html, @"(?:InvalidOperationException|NullReferenceException|ArgumentException):[^\r\n<]{0,300}").Value;
        Expect(response.StatusCode == HttpStatusCode.OK, "Portal rendering returned " + response.StatusCode + "; " + error);
        return html;
    }
}
