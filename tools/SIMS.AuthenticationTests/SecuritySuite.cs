using System.Net;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class SecuritySuite
{
    internal const string TrustedConnection =
        "Server=QUYTAMMM\\QUYTAM;Database=SIMSDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=False;";

    internal static async Task Run()
    {
        await Check("Live host registers read-only guards before any SQL access", async _ =>
        {
            await using var live = new TestApplication(live: true);
            using var scope = live.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var core = db.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()!;
            Expect(core.Interceptors!.Contains(live.ReadGuard), "Live command guard was not registered.");
            var rejected = false;
            try { db.SaveChanges(); }
            catch (InvalidOperationException error) { rejected = error.Message == "SaveChanges is forbidden in this probe."; }
            Expect(rejected && live.ReadGuard.AllowedReads == 0, "Live SaveChanges guard did not reject an offline save attempt.");
        });
        await Check("Development HTTP loopback cookie and login", async app =>
        {
            using var client = app.Client("http");
            var response = await Login(client, app.Store.User.Email!, app.Store.Password);
            Expect(response.StatusCode == HttpStatusCode.Redirect && AuthCookie(response), "Local Development HTTP login failed.");
            var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("SIMS.Auth="));
            Expect(!cookie.Contains("; secure", StringComparison.OrdinalIgnoreCase), "HTTP loopback cookie must match the Development transport.");
            Expect((await client.GetStringAsync("/")).Contains("/Account/Logout"), "Development cookie did not authenticate.");
        });
        await Check("Development rejects HTTP from a remote peer despite forwarded headers", async app =>
        {
            using var client = app.Client("http");
            client.DefaultRequestHeaders.Add("X-Test-RemoteAddress", "203.0.113.8");
            client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
            Expect((await client.GetAsync("/Account/Login")).StatusCode == HttpStatusCode.Forbidden, "Remote HTTP was not rejected.");
        });
        await Check("Development HTTP rejects non-local Host", async app =>
        {
            using var client = app.Client("http");
            client.DefaultRequestHeaders.Host = "example.invalid";
            Expect((await client.GetAsync("/Account/Login")).StatusCode == HttpStatusCode.Forbidden, "Non-local HTTP Host was accepted.");
        });
        await Check("Production rejects HTTP including localhost", async app =>
        {
            using var client = app.Client("http");
            Expect((await client.GetAsync("/Account/Login")).StatusCode == HttpStatusCode.Forbidden, "Production accepted HTTP.");
        }, "Production", TrustedConnection);
        await Check("Production HTTPS issues only Secure HttpOnly SameSite cookies", async app =>
        {
            using var client = app.Client();
            var response = await Login(client, app.Store.User.Email!, app.Store.Password);
            Expect(response.StatusCode == HttpStatusCode.Redirect && AuthCookie(response), "Production HTTPS login failed.");
            Expect(response.Headers.GetValues("Set-Cookie").Where(value => value.StartsWith("SIMS.")).All(value =>
                value.Contains("; secure", StringComparison.OrdinalIgnoreCase) && value.Contains("httponly", StringComparison.OrdinalIgnoreCase)),
                "Production issued an unsafe cookie.");
        }, "Production", TrustedConnection);

        foreach (var (name, environment, connection) in new[]
        {
            ("Production rejects TrustServerCertificate", "Production", TrustedConnection.Replace("TrustServerCertificate=False", "TrustServerCertificate=True")),
            ("Staging rejects TrustServerCertificate", "Staging", TrustedConnection.Replace("TrustServerCertificate=False", "TrustServerCertificate=True")),
            ("Production rejects Encrypt=False", "Production", TrustedConnection.Replace("Encrypt=True", "Encrypt=False")),
            ("Development rejects a remote SQL target", "Development", TrustedConnection.Replace("QUYTAMMM\\QUYTAM", "remote.invalid")),
            ("SQL Authentication is rejected", "Development", TrustedConnection.Replace("Integrated Security=True", "Integrated Security=False"))
        })
        {
            await Check(name, app =>
            {
                var rejected = false;
                try { using var client = app.Client(); }
                catch (InvalidOperationException error) { rejected = error.Message == "The configured SQL target, authentication or TLS policy is not permitted."; }
                Expect(rejected, "Unsafe SQL configuration was not rejected at startup.");
                return Task.CompletedTask;
            }, environment, connection);
        }
        await Check("Login rate limit rejects the eleventh request", async app =>
        {
            using var client = app.Client();
            HttpResponseMessage? response = null;
            for (var attempt = 0; attempt < 11; attempt++)
            {
                response?.Dispose();
                response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>()));
            }
            using (response)
                Expect(response?.StatusCode == HttpStatusCode.TooManyRequests, "Login rate limit did not reject excess requests.");
        });
        await Check("Disabled user cannot reuse an existing cookie", async app =>
        {
            using var client = app.Client();
            Expect(AuthCookie(await Login(client, app.Store.User.Email!, app.Store.Password)), "Fixture login failed.");
            app.Store.User.IsActive = false;
            Expect(!(await client.GetStringAsync("/")).Contains("/Account/Logout"), "Disabled user retained an authenticated session.");
        });
        await Check("Invalid CSRF token is rejected", async app =>
        {
            using var client = app.Client();
            await client.GetAsync("/Account/Login");
            var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
                { ["Email"] = app.Store.User.Email!, ["Password"] = app.Store.Password, ["__RequestVerificationToken"] = "invalid-token" }));
            Expect(response.StatusCode == HttpStatusCode.BadRequest && !AuthCookie(response), "Invalid CSRF token was accepted.");
        });
        await Check("Password length validation avoids password checking", async app =>
        {
            using var client = app.Client();
            var response = await Login(client, app.Store.User.Email!, new string('x', 1025));
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Expect(html.Contains("Mật khẩu không được vượt quá 1024 ký tự.") && app.Store.User.AccessFailedCount == 0 && !AuthCookie(response),
                "Oversized password bypassed validation.");
        });
    }
}
