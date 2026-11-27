using System.Net;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class StudentManagementSuite
{
    internal static async Task<int> Run()
    {
        await Check("Student admin read screens and no-store", async app =>
        {
            using var client = await Administrator(app);
            foreach (var path in Paths(app))
            {
                var response = await client.GetAsync(path);
                Expect(response.StatusCode == HttpStatusCode.OK, "Admin screen missing: " + path.Split('?')[0]);
                Expect(response.Headers.CacheControl?.NoStore == true, "Student PII must not be cached.");
            }
        });
        await Check("Student routes challenge anonymous users", async app =>
        {
            using var client = app.Client();
            foreach (var path in Paths(app))
                Expect((await client.GetAsync(path)).StatusCode == HttpStatusCode.Redirect, "Anonymous direct URL was not challenged.");
        });
        foreach (var role in new[] { "Student", "Faculty" })
            await Check("Student management denies direct GET and POST to " + role, async app =>
            {
                DashboardAuthorizationSuite.SetRoles(app, role);
                using var client = app.Client();
                await Login(client, app.Store.User.Email!, app.Store.Password);
                foreach (var path in Paths(app))
                    Expect((await client.GetAsync(path)).StatusCode == HttpStatusCode.Forbidden, "Role accessed an administrative URL.");
                foreach (var action in new[] { "Create", app.Data.StudentId + "/Edit", app.Data.StudentId + "/Delete", app.Data.StudentId + "/Restore" })
                    Expect((await client.PostAsync("/Admin/Students/" + action, new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.Forbidden,
                        "Role accessed an administrative POST.");
            });
        await StudentMutationSuite.Run();
        await StudentQuerySuite.Run();
        await StudentBoundarySuite.Run();
        return await Complete("student-offline");
    }

    internal static string[] Paths(TestApplication app) => new[] { "/Admin/Students", "/Admin/Students/Create",
        $"/Admin/Students/{app.Data.StudentId}", $"/Admin/Students/{app.Data.StudentId}/Edit",
        $"/Admin/Students/{app.Data.StudentId}/Delete", $"/Admin/Students/{app.Data.StudentId}/Restore", "/Admin/Students/Accounts?query=synthetic" };

    internal static async Task<HttpClient> Administrator(TestApplication app)
    {
        DashboardAuthorizationSuite.SetRoles(app, "Administrator", "Student");
        app.StudentFixtures = true;
        var client = app.Client();
        await Login(client, app.Store.User.Email!, app.Store.Password);
        return client;
    }
}
