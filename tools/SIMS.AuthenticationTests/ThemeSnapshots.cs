using System.Net;
using System.Text.Json;

namespace SIMS.AuthenticationTests;

// Render only the theme smoke-test routes using the existing in-memory test host.
internal static class ThemeSnapshots
{
    internal static async Task<int> Capture()
    {
        var folder = Path.GetFullPath(".artifacts/theme-fix/pages");
        Directory.CreateDirectory(folder);
        await using var app = new TestApplication { StudentFixtures = true };
        app.Store.Roles.Clear();
        app.Store.Roles.Add("Student");
        using var client = app.Client();
        var pages = new List<object>();
        await Save("/");
        await Save("/Account/Login");
        if (!AuthenticationSuite.AuthCookie(await AuthenticationSuite.Login(client, app.Store.User.Email!, app.Store.Password)))
            throw new InvalidOperationException("Synthetic Student sign-in failed.");
        foreach (var route in new[] { "/Student/Dashboard", "/Student/Courses", "/Student/Registration", "/Student/Enrollments", "/Student/Grades", "/Student/Settings" })
            await Save(route);
        if (app.ConnectionGuard.Attempts != 0) throw new InvalidOperationException("Unexpected SQL connection.");
        await File.WriteAllTextAsync(Path.Combine(folder, "manifest.json"), JsonSerializer.Serialize(pages));
        Console.WriteLine($"Theme fixtures: {pages.Count} real Razor pages, in-memory Student, SQL attempts: 0.");
        return 0;

        async Task Save(string route)
        {
            using var response = await client.GetAsync(route);
            if (response.StatusCode != HttpStatusCode.OK) throw new InvalidOperationException($"Theme fixture failed: {route}, {(int)response.StatusCode}.");
            var file = pages.Count + ".html";
            await File.WriteAllTextAsync(Path.Combine(folder, file), await response.Content.ReadAsStringAsync());
            pages.Add(new { Path = route, File = file, Csp = response.Headers.GetValues("Content-Security-Policy").Single() });
        }
    }
}
