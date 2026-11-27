using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class DashboardRenderingSuite
{
    internal static void AssertNavigation(string html,string role)
    {
        foreach(var item in SIMS.Web.Models.DashboardDisplay.Navigation(role))
            if(item.Href==null)Expect(html.Contains("Chưa triển khai")&&html.Contains("aria-disabled=\"true\""),"Planned navigation is not marked.");
            else Expect(html.Contains("href=\""+item.Href+"\""),"Implemented navigation is missing: "+item.Href);
    }
    internal static async Task Run()
    {
        foreach (var (role, path) in DashboardAuthorizationSuite.Destinations)
        {
            await Check("Rendered scoped dashboard and shared shell: " + role, async app =>
            {
                DashboardAuthorizationSuite.SetRoles(app, role);
                using var client = app.Client();
                await Login(client, app.Store.User.Email!, app.Store.Password);
                var html = WebUtility.HtmlDecode(await client.GetStringAsync(path + "?userId=other-user&role=Administrator"));
                Expect(html.Contains("data-dashboard-role=\"" + role + "\"") && html.Contains("dashboard.css") &&
                    html.Contains("dashboard-sidebar") && html.Contains("aria-current=\"page\"") && html.Contains("/Account/Logout"), "Dashboard shell is incomplete.");
                AssertNavigation(html,role);
                if (role != "Administrator")
                    Expect(html.Contains("OWN-1") && !html.Contains("FOREIGN") && !html.Contains("OTHER-RESULT") && !html.Contains("OTHER-STUDENT"),
                        "Rendered dashboard ignored ownership or query-string spoofing.");
            });
        }
        await Check("Missing profile renders empty state without academic data", async app =>
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Students.Single(row => row.Id == app.Data.StudentId).IsDeleted = true;
            db.SaveChanges(); db.ChangeTracker.Clear();
            using var client = app.Client();
            await Login(client, app.Store.User.Email!, app.Store.Password);
            var html = WebUtility.HtmlDecode(await client.GetStringAsync("/Student/Dashboard"));
            Expect(html.Contains("Chưa có hồ sơ liên kết") && !html.Contains("OWN-1"), "Missing profile did not render safely.");
        });
        await Check("Dashboard query failure returns safe 500 rather than fake metrics", async app =>
        {
            app.FailDashboardQueries = true;
            DashboardAuthorizationSuite.SetRoles(app, "Administrator");
            using var client = app.Client();
            await Login(client, app.Store.User.Email!, app.Store.Password);
            var response = await client.GetAsync("/Admin/Dashboard");
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Expect(response.StatusCode == HttpStatusCode.InternalServerError && html.Contains("Không tải được dữ liệu") &&
                !html.Contains(app.Store.Password), "Query failure leaked details or rendered fake totals.");
        });
    }
}
