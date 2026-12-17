using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SIMS.AuthenticationTests;

internal static class AuthenticationSuite
{
    private const string FailureMessage = "Không thể đăng nhập. Vui lòng kiểm tra thông tin đăng nhập hoặc liên hệ quản trị viên.";
    private static readonly List<object> Results = new();
    private static int _failures;

    internal static async Task<int> Run()
    {
        await Check("Login form, token and cache policy", async app =>
        {
            using var client = app.Client();
            var response = await client.GetAsync("/Account/Login");
            Expect(response.StatusCode == HttpStatusCode.OK, "GET Login must return 200.");
            var html = await response.Content.ReadAsStringAsync();
            Expect(Token(html).Length > 0 && html.Contains("autocomplete=\"current-password\""), "Login form is incomplete.");
            Expect(response.Headers.CacheControl?.NoStore == true, "Login response must not be cached.");
        });
        await Check("Required and Email validation", async app =>
        {
            using var client = app.Client();
            var response = await Login(client, "invalid-email", string.Empty);
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Expect(response.StatusCode == HttpStatusCode.OK && html.Contains("Email không hợp lệ.") &&
                html.Contains("Vui lòng nhập mật khẩu."), "Server validation did not reject invalid fields.");
            Expect(!AuthCookie(response), "Invalid input must not issue an auth cookie.");
        });
        await Check("Email lookup, Identity password and session cookie", async app =>
        {
            using var client = app.Client();
            var response = await Login(client, app.Store.User.Email!, app.Store.Password);
            Expect(response.StatusCode == HttpStatusCode.Redirect && AuthCookie(response), "Valid credentials did not sign in.");
            var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("SIMS.Auth="));
            Expect(cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase) && cookie.Contains("samesite=lax", StringComparison.OrdinalIgnoreCase) &&
                cookie.Contains("secure", StringComparison.OrdinalIgnoreCase) && !cookie.Contains("expires=", StringComparison.OrdinalIgnoreCase), "Cookie policy is unsafe.");
            Expect((await client.GetStringAsync("/")).Contains("/Account/Logout"), "Cookie did not authenticate the next request.");
        });
        foreach (var scenario in new[] { "unknown", "wrong-password", "inactive", "locked", "two-factor", "lookup-error" })
        {
            await Check("Generic failure: " + scenario, async app =>
            {
                using var client = app.Client();
                app.Store.User.IsActive = scenario != "inactive";
                app.Store.User.LockoutEnd = scenario == "locked" ? DateTimeOffset.UtcNow.AddMinutes(5) : null;
                app.Store.User.TwoFactorEnabled = scenario == "two-factor";
                app.Store.ThrowOnLookup = scenario == "lookup-error";
                var response = await Login(client, scenario == "unknown" ? "unknown@example.invalid" : app.Store.User.Email!,
                    scenario == "wrong-password" ? app.Store.Password + "wrong" : app.Store.Password);
                var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
                Expect(response.StatusCode == HttpStatusCode.OK && html.Contains(FailureMessage) && !AuthCookie(response), "A rejected sign-in was not handled safely.");
                Expect(!html.Contains(app.Store.Password, StringComparison.Ordinal), "Password was reflected in HTML.");
            });
        }
        await Check("Identity lockout after five synthetic failures", async app =>
        {
            using var client = app.Client();
            for (var attempt = 0; attempt < 5; attempt++)
                await Login(client, app.Store.User.Email!, app.Store.Password + "wrong");
            Expect(app.Store.User.LockoutEnd > DateTimeOffset.UtcNow, "Identity lockout was not applied.");
            Expect(!AuthCookie(await Login(client, app.Store.User.Email!, app.Store.Password)), "Locked user received a cookie.");
        });
        foreach (var destination in new[] { "/Home/Privacy", "https://example.invalid/", "//example.invalid/", "/\\example.invalid/" })
        {
            await Check("ReturnUrl: " + destination, async app =>
            {
                using var client = app.Client();
                var response = await Login(client, app.Store.User.Email!, app.Store.Password, destination);
                var expected = destination == "/Home/Privacy" ? destination : "/Student/Dashboard";
                Expect(response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location?.OriginalString == expected, "Unsafe or incorrect redirect.");
            });
        }
        await Check("Login CSRF rejection", async app =>
        {
            using var client = app.Client();
            var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
                { ["Email"] = app.Store.User.Email!, ["Password"] = app.Store.Password }));
            Expect(response.StatusCode == HttpStatusCode.BadRequest && !AuthCookie(response), "Login without CSRF token was accepted.");
        });
        await Check("Logout POST, CSRF, cookie expiry and anonymous next request", async app =>
        {
            using var client = app.Client();
            await Login(client, app.Store.User.Email!, app.Store.Password);
            Expect((await client.GetAsync("/Account/Logout")).StatusCode == HttpStatusCode.MethodNotAllowed, "GET Logout was accepted.");
            Expect((await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.BadRequest,
                "Logout without CSRF token was accepted.");
            var home = await client.GetStringAsync("/");
            var response = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
                { ["__RequestVerificationToken"] = Token(home) }));
            Expect(response.StatusCode == HttpStatusCode.Redirect && AuthCookie(response), "Logout did not expire the auth cookie.");
            Expect(!(await client.GetStringAsync("/")).Contains("/Account/Logout"), "Logout left the client authenticated.");
        });

        await SecuritySuite.Run();
        await DashboardAuthorizationSuite.Run();
        await DashboardQuerySuite.Run();
        await DashboardRenderingSuite.Run();
        return await Complete("offline");
    }

    internal static async Task<int> Complete(string mode)
    {
        if (CollectedChecks.Value is not null)
            return 0;

        Directory.CreateDirectory("tools/SIMS.AuthenticationTests/obj");
        await File.WriteAllTextAsync($"tools/SIMS.AuthenticationTests/obj/latest-{mode}-result.json", JsonSerializer.Serialize(
            new { Mode = mode, Passed = Results.Count - _failures, Failed = _failures, Checks = Results },
            new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"{mode} tests: {Results.Count - _failures}/{Results.Count} passed.");
        return _failures == 0 ? 0 : 1;
    }

    internal static async Task Check(string name, Func<TestApplication, Task> test,
        string environment = "Development", string? connection = null)
    {
        var check = new OfflineCheck(name, test, environment, connection);
        if (CollectedChecks.Value is { } collected)
        {
            collected.Add(check);
            return;
        }
        try
        {
            await RunOfflineCheckAsync(check);
            Console.WriteLine("PASS: " + name);
            Results.Add(new { Name = name, Status = "PASS" });
        }
        catch (Exception error)
        {
            _failures++;
            var detail = error is TestAssertionException ? error.Message : error.GetType().Name;
            Console.WriteLine($"FAIL: {name} ({detail}).");
            Results.Add(new { Name = name, Status = "FAIL", Detail = detail });
        }
    }

    internal sealed record OfflineCheck(
        string Name, Func<TestApplication, Task> Test, string Environment, string? Connection);

    // Discovery records the same checks as the CLI, without creating a host or running assertions.
    private static readonly AsyncLocal<List<OfflineCheck>?> CollectedChecks = new();

    internal static async Task<IReadOnlyList<OfflineCheck>> CollectPhase8ChecksAsync()
    {
        var previous = CollectedChecks.Value;
        var checks = new List<OfflineCheck>();
        CollectedChecks.Value = checks;
        try
        {
            await Phase8Suite.Run();
            return checks.AsReadOnly();
        }
        finally
        {
            CollectedChecks.Value = previous;
        }
    }

    internal static async Task RunOfflineCheckAsync(OfflineCheck check)
    {
        await using var app = new TestApplication(check.Environment, check.Connection);
        await check.Test(app);
        Expect(app.ConnectionGuard.Attempts == 0, "Offline test attempted a database connection.");
        Expect(!app.SensitiveLogDetected, "Sensitive data was found in captured logs.");
    }

    internal static async Task<HttpResponseMessage> Login(HttpClient client, string email, string password, string? returnUrl = null)
    {
        var html = await client.GetStringAsync("/Account/Login");
        return await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email, ["Password"] = password, ["ReturnUrl"] = returnUrl ?? string.Empty,
            ["__RequestVerificationToken"] = Token(html)
        }));
    }

    internal static string Token(string html) => WebUtility.HtmlDecode(Regex.Match(html,
        "<input(?=[^>]*name=\"__RequestVerificationToken\")[^>]*value=\"([^\"]+)\"").Groups[1].Value);
    internal static bool AuthCookie(HttpResponseMessage response) => response.Headers.TryGetValues("Set-Cookie", out var values) &&
        values.Any(value => value.StartsWith("SIMS.Auth=", StringComparison.Ordinal));
    internal static void Expect(bool condition, string message)
    {
        if (!condition) throw new TestAssertionException(message);
    }
}

internal sealed class TestAssertionException(string message) : Exception(message);
