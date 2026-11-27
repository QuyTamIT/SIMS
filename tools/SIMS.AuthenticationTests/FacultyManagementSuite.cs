using System.Net;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class FacultyManagementSuite
{
    internal static async Task<int> Run()
    {
        await Check("Faculty admin routes render with no-store", async app =>
        {
            using var client = await Administrator(app);
            foreach (var path in Paths(app))
            {
                var response = await client.GetAsync(path);
                Expect(response.StatusCode == HttpStatusCode.OK && response.Headers.CacheControl?.NoStore == true, "Faculty screen missing or cached.");
            }
        });
        await Check("Faculty anonymous routes challenge Login", async app =>
        {
            using var client = app.Client();
            foreach (var path in Paths(app)) Expect((await client.GetAsync(path)).StatusCode == HttpStatusCode.Redirect, "Anonymous Faculty management access.");
        });
        foreach (var role in new[] { "Student", "Faculty" })
            await Check("Faculty direct GET POST lookup denies " + role, async app =>
            {
                DashboardAuthorizationSuite.SetRoles(app, role); using var client = app.Client();
                await Login(client, app.Store.User.Email!, app.Store.Password);
                foreach (var path in Paths(app)) Expect((await client.GetAsync(path)).StatusCode == HttpStatusCode.Forbidden, "Non-admin GET access.");
                foreach (var suffix in new[] { "Create", app.Data.FacultyId + "/Edit", app.Data.FacultyId + "/Delete", app.Data.FacultyId + "/Restore" })
                    Expect((await client.PostAsync("/Admin/Faculties/" + suffix, new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.Forbidden, "Non-admin POST access.");
            });
        await FacultyMutationSuite.Run();
        await FacultyBoundarySuite.Run();
        await FacultyQuerySuite.Run();
        return await Complete("faculty-offline");
    }
    internal static string[] Paths(TestApplication app) => new[] { "/Admin/Faculties", "/Admin/Faculties/Create", $"/Admin/Faculties/{app.Data.FacultyId}",
        $"/Admin/Faculties/{app.Data.FacultyId}/Edit", $"/Admin/Faculties/{app.Data.FacultyId}/Delete", $"/Admin/Faculties/{app.Data.FacultyId}/Restore", "/Admin/Faculties/Accounts?query=candidate" };
    internal static async Task<HttpClient> Administrator(TestApplication app)
    {
        DashboardAuthorizationSuite.SetRoles(app, "Administrator", "Faculty"); app.StudentFixtures = true;
        var client = app.Client(); await Login(client, app.Store.User.Email!, app.Store.Password); return client;
    }
}
