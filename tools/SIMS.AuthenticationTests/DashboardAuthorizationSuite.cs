using System.Net;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class DashboardAuthorizationSuite
{
    internal static readonly (string Role, string Path)[] Destinations =
        { ("Administrator", "/Admin/Dashboard"), ("Faculty", "/Faculty/Dashboard"), ("Student", "/Student/Dashboard") };

    internal static async Task Run()
    {
        foreach (var (role, path) in Destinations)
        {
            await Check("Anonymous dashboard challenge: " + role, async app =>
            {
                using var client = app.Client();
                var response = await client.GetAsync(path);
                Expect(response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location!.OriginalString.Contains("/Account/Login?ReturnUrl="),
                    "Anonymous dashboard must challenge to Login.");
            });
            await Check("Role redirect and dashboard: " + role, async app =>
            {
                SetRoles(app, role);
                using var client = app.Client();
                var response = await Login(client, app.Store.User.Email!, app.Store.Password);
                Expect(response.Headers.Location?.OriginalString == path, "Login must route directly to the granted dashboard.");
                var dashboard = await client.GetAsync(path);
                Expect(dashboard.StatusCode == HttpStatusCode.OK, "Granted dashboard must return 200.");
                Expect(dashboard.Headers.CacheControl?.NoStore == true, "Dashboard must not be cached.");
                foreach (var (_, otherPath) in Destinations.Where(item => item.Path != path))
                {
                    var forbidden = await client.GetAsync(otherPath);
                    Expect(forbidden.StatusCode == HttpStatusCode.Forbidden && (await forbidden.Content.ReadAsStringAsync()).Contains("403"),
                        "Direct cross-role access must return a friendly 403.");
                    Expect(forbidden.Headers.CacheControl?.NoStore == true, "Forbidden responses must not be cached.");
                }
            });
        }
        await Check("Multiple roles chooser contains only granted destinations", async app =>
        {
            SetRoles(app, "Administrator", "Student", "UnsupportedRole");
            using var client = app.Client();
            Expect((await Login(client, app.Store.User.Email!, app.Store.Password)).Headers.Location?.OriginalString == "/Dashboard", "Multiple roles require a chooser.");
            var html = await client.GetStringAsync("/Dashboard");
            Expect(html.Contains("/Admin/Dashboard") && html.Contains("/Student/Dashboard") && !html.Contains("/Faculty/Dashboard"),
                "Chooser must expose only granted dashboards.");
            Expect((await client.GetAsync("/Faculty/Dashboard")).StatusCode == HttpStatusCode.Forbidden, "Chooser must not grant a missing role.");
        });
        foreach (var roles in new[] { Array.Empty<string>(), new[] { "UnsupportedRole" } })
        {
            await Check("No supported role denies dashboard: " + roles.Length, async app =>
            {
                SetRoles(app, roles);
                using var client = app.Client();
                Expect((await Login(client, app.Store.User.Email!, app.Store.Password)).Headers.Location?.OriginalString == "/Account/AccessDenied", "No role must not receive a default dashboard.");
                Expect((await client.GetAsync("/Dashboard")).StatusCode == HttpStatusCode.Forbidden, "No-role dispatcher must return 403.");
            });
        }
        await Check("ReturnUrl cannot bypass dashboard authorization", async app =>
        {
            using var client = app.Client();
            var response = await Login(client, app.Store.User.Email!, app.Store.Password, "/Admin/Dashboard");
            Expect(response.Headers.Location?.OriginalString == "/Admin/Dashboard", "Local ReturnUrl should be checked by the destination endpoint.");
            Expect((await client.GetAsync("/Admin/Dashboard")).StatusCode == HttpStatusCode.Forbidden, "ReturnUrl bypassed authorization.");
        });
        await Check("Role change rejects the existing cookie", async app =>
        {
            using var client = app.Client();
            await Login(client, app.Store.User.Email!, app.Store.Password);
            app.Store.Roles.Clear();
            var response = await client.GetAsync("/Student/Dashboard");
            Expect(response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location!.OriginalString.Contains("/Account/Login"), "Revoked role left a usable cookie.");
        });
        await Check("Logout protects subsequent direct dashboard access", async app =>
        {
            using var client = app.Client();
            await Login(client, app.Store.User.Email!, app.Store.Password);
            var home = await client.GetStringAsync("/");
            await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = Token(home) }));
            Expect((await client.GetAsync("/Student/Dashboard")).StatusCode == HttpStatusCode.Redirect, "Logged-out browser could access dashboard.");
        });
    }

    internal static void SetRoles(TestApplication app, params string[] roles)
    {
        app.Store.Roles.Clear();
        app.Store.Roles.AddRange(roles);
    }
}
