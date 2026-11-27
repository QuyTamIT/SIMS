using System.Net;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class AcademicManagementSuite
{
    internal static async Task<int> Run()
    {
        await Check("Department list renders for Administrator without cache", async app =>
        {
            using var client = await Admin(app);
            var response = await client.GetAsync("/Admin/Departments");
            Expect(response.StatusCode == HttpStatusCode.OK && response.Headers.CacheControl?.NoStore == true, "Department route missing or cached.");
        });
        await Check("Department anonymous request challenges Login", async app =>
        {
            using var client = app.Client();
            Expect((await client.GetAsync("/Admin/Departments")).StatusCode == HttpStatusCode.Redirect, "Anonymous Department access was not challenged.");
        });
        foreach (var role in new[] { "Student", "Faculty" })
            await Check("Department management denies " + role, async app =>
            {
                DashboardAuthorizationSuite.SetRoles(app, role); using var client = app.Client();
                await Login(client, app.Store.User.Email!, app.Store.Password);
                Expect((await client.GetAsync("/Admin/Departments")).StatusCode == HttpStatusCode.Forbidden, "Non-admin can read Department management.");
            });
        await DepartmentMutationSuite.Run();
        await CourseManagementSuite.Run();
        await TeachingAssignmentSuite.Run();
        await AcademicPortalSuite.Run();
        await AcademicAuthorizationSuite.Run();
        await AcademicConcurrencySuite.Run();
        await AcademicQuerySuite.Run();
        await AcademicEdgeSuite.Run();
        return await Complete("academic-offline");
    }
    internal static async Task<HttpClient> Admin(TestApplication app)
    {
        DashboardAuthorizationSuite.SetRoles(app, "Administrator", "Faculty", "Student"); app.StudentFixtures = true;
        var client = app.Client(); await Login(client, app.Store.User.Email!, app.Store.Password); return client;
    }
}
