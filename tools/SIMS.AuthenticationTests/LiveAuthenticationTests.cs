using System.Net;
using System.Text.Json;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence.Identity;
using SIMS.Web.Security;

namespace SIMS.AuthenticationTests;

internal static class LiveAuthenticationTests
{
    internal static async Task<int> Run()
    {
        var email = Environment.GetEnvironmentVariable("SIMS_TEST_EMAIL");
        var password = Environment.GetEnvironmentVariable("SIMS_TEST_PASSWORD");
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            Console.WriteLine("SKIP: live Login/Logout requires SIMS_TEST_EMAIL and SIMS_TEST_PASSWORD; no database login attempted.");
            await Save("SKIP", "MissingCredentials", false);
            return 3;
        }

        try
        {
            // Real EF Identity stores; exactly one submitted credential attempt, no guesses or resets.
            await using var app = new TestApplication(live: true);
            using var client = app.Client();
            using var login = await Login(client, email, password);
            Expect(login.StatusCode == HttpStatusCode.Redirect && AuthCookie(login), "Live Login did not establish a session.");
            using var scope = app.Services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = await users.FindByEmailAsync(email.Trim());
            Expect(user is not null, "Live user could not be resolved.");
            var roles = await users.GetRolesAsync(user!);
            var granted = DashboardRoutes.Destinations.Where(item => roles.Contains(item.Role, StringComparer.Ordinal)).ToArray();
            foreach (var destination in DashboardRoutes.Destinations)
            {
                using var dashboard = await client.GetAsync(destination.Path);
                var expected = granted.Contains(destination) ? HttpStatusCode.OK : HttpStatusCode.Forbidden;
                Expect(dashboard.StatusCode == expected, "Live dashboard authorization did not match the assigned roles.");
            }
            var home = await client.GetStringAsync("/");
            Expect(home.Contains("/Account/Logout"), "Live session was not authenticated on the next request.");
            using var logout = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
                { ["__RequestVerificationToken"] = Token(home) }));
            Expect(logout.StatusCode == HttpStatusCode.Redirect, "Live Logout did not complete.");
            Expect(!(await client.GetStringAsync("/")).Contains("/Account/Logout"), "Live client remained authenticated after Logout.");
            Expect(!app.SensitiveLogDetected, "Sensitive data was detected in captured logs.");
            Expect(app.ReadGuard.AllowedReads > 0 && app.ReadGuard.BlockedCommands == 0, "Live read-only guard did not observe a safe run.");
            await Save("PASS", null, true, granted.Select(item => item.Role).ToArray());
            Console.WriteLine("PASS: live Login, granted dashboard authorization, Logout and anonymous next request.");
            return 0;
        }
        catch (Exception error)
        {
            await Save("FAIL", error.GetType().Name, true);
            Console.WriteLine($"FAIL: live Login/Logout ({error.GetType().Name}); no credentials or exception details printed.");
            return 1;
        }
    }

    private static async Task Save(string status, string? reason, bool attempted, string[]? verifiedRoles = null)
    {
        Directory.CreateDirectory("tools/SIMS.AuthenticationTests/obj");
        await File.WriteAllTextAsync("tools/SIMS.AuthenticationTests/obj/latest-live-result.json",
            JsonSerializer.Serialize(new { Status = status, Reason = reason, Attempted = attempted, VerifiedRoles = verifiedRoles ?? Array.Empty<string>(), StartedUtc = DateTimeOffset.UtcNow }));
    }
}
