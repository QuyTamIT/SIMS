using System.Net;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class UiFoundationSuite
{
    internal static async Task<int> Run()
    {
        await Check("SIMS login has branded shell without scaffold navigation", async app =>
        {
            using var client = app.Client(); var html = await client.GetStringAsync("/Account/Login");
            Expect(html.Contains("auth-layout") && html.Contains("foundation.css") && html.Contains("sims-brand") &&
                !html.Contains("SIMS.Web") && !html[..html.IndexOf("<main", StringComparison.Ordinal)].Contains("/Home/Privacy") && Token(html).Length > 0 &&
                html.Contains("autocomplete=\"username\"") && html.Contains("autocomplete=\"current-password\""), "Login foundation or security form contract missing.");
        });
        await Check("SIMS public home privacy and denied pages shed template copy", async app =>
        {
            using var client = app.Client();
            foreach (var path in new[] { "/", "/Home/Privacy", "/Account/AccessDenied" })
            {
                var response = await client.GetAsync(path); var html = await response.Content.ReadAsStringAsync();
                Expect(html.Contains("foundation.css") && html.Contains("sims-brand") && !html.Contains("SIMS.Web") &&
                    !html.Contains("building Web apps") && !html.Contains("Use this page to detail"), "Scaffold copy remains on a public page.");
                Expect(response.StatusCode == (path.Contains("AccessDenied") ? HttpStatusCode.Forbidden : HttpStatusCode.OK), "Public status behavior changed.");
            }
        });
        foreach (var (role, path) in DashboardAuthorizationSuite.Destinations)
            await Check("SIMS shared role shell and navigation: " + role, async app =>
            {
                DashboardAuthorizationSuite.SetRoles(app, role); using var client = app.Client();
                await Login(client, app.Store.User.Email!, app.Store.Password);
                var html = WebUtility.HtmlDecode(await client.GetStringAsync(path));
                Expect(html.Contains("foundation.css") && html.Contains("sims-brand") && html.Contains("dashboard-sidebar") &&
                    html.Contains("/Account/Logout") && !html.Contains("section-eyebrow"), "Shared UI contract missing.");
                DashboardRenderingSuite.AssertNavigation(html,role);
                if (role != "Administrator") Expect(html.Contains("OWN-1") && !html.Contains("FOREIGN"), "Visual changes leaked another user's rows.");
            });
        await Check("SIMS Student forms keep validation and management navigation", async app =>
        {
            using var client = await StudentManagementSuite.Administrator(app);
            var html = await client.GetStringAsync("/Admin/Students/Create");
            Expect(html.Contains("foundation.css") && html.Contains("jquery.validate.unobtrusive") && html.Contains("data-val-required") &&
                html.Contains("/Admin/Dashboard") && Token(html).Length > 0 && html.Contains("data-student-form"), "Management form contract changed.");
        });
        await Check("SIMS role chooser and Logout preserve available destinations", async app =>
        {
            DashboardAuthorizationSuite.SetRoles(app, "Administrator", "Student"); using var client = app.Client();
            await Login(client, app.Store.User.Email!, app.Store.Password);
            var html = await client.GetStringAsync("/Dashboard");
            Expect(html.Contains("/Admin/Dashboard") && html.Contains("/Student/Dashboard") && !html.Contains("/Faculty/Dashboard") && html.Contains("workspace-choice"), "Role choices changed or are not usable.");
            var response = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = Token(html) }));
            Expect(response.StatusCode == HttpStatusCode.Redirect && (await client.GetAsync("/Admin/Dashboard")).StatusCode == HttpStatusCode.Redirect, "Logout/navigation regression.");
        });
        return await Complete("ui-foundation");
    }
}
