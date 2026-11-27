using System.Net;
using System.Text.Json;

namespace SIMS.AuthenticationTests;

// Only the Login presentation states; uses the existing guarded InMemory host.
internal static class LoginSnapshots
{
    internal static async Task<int> Capture()
    {
        var folder = Path.GetFullPath(".artifacts/login-redesign/pages");
        Directory.CreateDirectory(folder);
        await using var app = new TestApplication();
        using var client = app.Client();
        var pages = new List<object>();
        using var normal = await client.GetAsync("/Account/Login?returnUrl=/Student/Courses");
        await Save("/Account/Login", normal);
        using var invalid = await AuthenticationSuite.Login(client, "invalid-email", string.Empty, "/Student/Courses");
        await Save("/Account/Login?state=invalid", invalid);
        using var support = await client.GetAsync("/Account/ForgotPassword");
        await Save("/Account/ForgotPassword", support);
        if (app.ConnectionGuard.Attempts != 0) throw new InvalidOperationException("Login UI attempted SQL.");
        await File.WriteAllTextAsync(Path.Combine(folder, "manifest.json"), JsonSerializer.Serialize(pages));
        Console.WriteLine($"Login UI: {pages.Count} real Razor states, SQL attempts: 0.");
        return 0;

        async Task Save(string route, HttpResponseMessage response)
        {
            if (response.StatusCode != HttpStatusCode.OK) throw new InvalidOperationException($"Login UI fixture failed: {route}.");
            var html = await response.Content.ReadAsStringAsync();
            if (route.StartsWith("/Account/Login") && (!html.Contains("__RequestVerificationToken") || !html.Contains("/Student/Courses")))
                throw new InvalidOperationException("Login lost antiforgery or ReturnUrl.");
            var file = pages.Count + ".html";
            await File.WriteAllTextAsync(Path.Combine(folder, file), html);
            pages.Add(new { Path = route, File = file, Csp = response.Headers.GetValues("Content-Security-Policy").Single() });
        }
    }
}
