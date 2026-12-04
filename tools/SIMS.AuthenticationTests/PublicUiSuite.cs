using System.Net;
using System.Text.RegularExpressions;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class PublicUiSuite
{
    internal static async Task<int> Run()
    {
        await Check("Public homepage has complete information architecture", async app =>
        {
            using var client = app.Client();
            var html = await client.GetStringAsync("/");
            foreach (var section in new[] { "hero", "platform-facts", "roles", "features", "how-it-works", "account-support" })
                Expect(html.Contains("id=\"" + section + "\""), "Homepage section missing: " + section);
            Expect(Regex.Matches(html, "<h1(?:\\s|>)").Count == 1 && html.Contains("public.css") &&
                html.Contains("public-footer") && html.Contains("/Account/RequestAccess"), "Public page landmarks/navigation missing.");
            Expect(!html.Contains(app.Store.User.Email!) && !html.Contains("SELF-STUDENT") && !html.Contains("SIMS.Web"), "Public page leaked records/scaffold copy.");
        });
        {
            const string path = "/Account/Activation";
            await Check("Account support GET is truthful and anonymous: " + path, async app =>
            {
                using var client = app.Client();
                var response = await client.GetAsync(path);
                var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
                Expect(response.StatusCode == HttpStatusCode.OK && response.Headers.CacheControl?.NoStore == true, "Support page not available/no-store.");
                Expect(html.Contains("quản trị viên") && html.Contains("/Account/Login") && html.Contains("auth-frame") &&
                    !html.Contains("type=\"email\"") && !html.Contains("/Account/Register"), "Support page implies public registration or collects account data.");
                Expect((await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.MethodNotAllowed, "Informational page accepted writes.");
            });
        }
        await Check("Public ForgotPassword and ResetPassword enforce anti-forgery, no-store and no secret leaks", async app =>
        {
            using var client = app.Client();
            var forgotRes = await client.GetAsync("/Account/ForgotPassword");
            var forgotHtml = WebUtility.HtmlDecode(await forgotRes.Content.ReadAsStringAsync());
            Expect(forgotRes.StatusCode == HttpStatusCode.OK && forgotRes.Headers.CacheControl?.NoStore == true, "ForgotPassword not available.");
            Expect(forgotHtml.Contains("data-forgot-password-form") && Token(forgotHtml).Length > 0 &&
                forgotHtml.Contains("name=\"Email\"") && !forgotHtml.Contains("style=\""), "ForgotPassword form invalid.");
            Expect((await client.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.BadRequest,
                "ForgotPassword accepted POST without CSRF.");

            var resetRes = await client.GetAsync("/Account/ResetPassword");
            var resetHtml = WebUtility.HtmlDecode(await resetRes.Content.ReadAsStringAsync());
            Expect(resetRes.StatusCode == HttpStatusCode.OK && resetRes.Headers.CacheControl?.NoStore == true, "ResetPassword not available.");
            Expect(resetHtml.Contains("data-reset-missing") && resetHtml.Contains("data-reset-password-form") &&
                resetHtml.Contains("password-reset.js") && Token(resetHtml).Length > 0 &&
                resetHtml.Contains("autocomplete=\"new-password\"") && !resetHtml.Contains("style=\""), "ResetPassword form contract invalid.");
            Expect((await client.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.BadRequest,
                "ResetPassword accepted POST without CSRF.");
        });
        await Check("Public RequestAccess renders verified-free online request form and validates CSRF", async app =>
        {
            using var client = app.Client();
            var response = await client.GetAsync("/Account/RequestAccess");
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Expect(response.StatusCode == HttpStatusCode.OK && response.Headers.CacheControl?.NoStore == true, "RequestAccess not available/no-store.");
            Expect(html.Contains("request-access.css") && html.Contains("data-request-access-form") && Token(html).Length > 0 &&
                html.Contains("name=\"FullName\"") && html.Contains("name=\"Email\"") && html.Contains("name=\"AcademicCode\"") &&
                html.Contains("name=\"RequestedRole\"") && html.Contains("name=\"DepartmentId\"") && !html.Contains("style=\"") &&
                !html.Contains("/Account/Register") && !html.Contains(app.Store.User.Email!) && !html.Contains("SELF-STUDENT"),
                "RequestAccess form contract invalid or leaked data.");
            Expect((await client.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.BadRequest,
                "RequestAccess accepted POST without anti-forgery token.");
        });
        await Check("Support pages do not enumerate or echo user/role query input", async app =>
        {
            using var client = app.Client();
            var html = await client.GetStringAsync("/Account/RequestAccess?email=" + Uri.EscapeDataString(app.Store.User.Email!) + "&role=Administrator");
            Expect(!html.Contains(app.Store.User.Email!) && !html.Contains("value=\"Administrator\"") &&
                (await client.GetAsync("/Account/Register")).StatusCode == HttpStatusCode.NotFound, "Account lookup or self-registration exposed.");
        });
        await Check("Login entry links preserve validation, CSRF and local ReturnUrl", async app =>
        {
            using var client = app.Client();
            var html = await client.GetStringAsync("/Account/Login?returnUrl=%2FStudent%2FGrades");
            Expect(html.Contains("/Account/ForgotPassword") && html.Contains("/Account/RequestAccess") && html.Contains("/Account/Activation") &&
                Token(html).Length > 0 && html.Contains("autocomplete=\"current-password\"") && html.Contains("data-password-toggle") &&
                WebUtility.HtmlDecode(html).Contains("/Student/Grades"), "Login navigation/security fields changed.");
        });
        await Check("Authenticated homepage and logout retain the existing role flow", async app =>
        {
            using var client = app.Client();
            Expect(AuthCookie(await Login(client, app.Store.User.Email!, app.Store.Password)), "Login regression.");
            var html = await client.GetStringAsync("/");
            Expect(html.Contains("href=\"/Dashboard\"") && html.Contains("/Account/Logout"), "Authenticated primary action missing.");
            var response = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = Token(html) }));
            Expect(response.StatusCode == HttpStatusCode.Redirect && (await client.GetAsync("/Student/Dashboard")).StatusCode == HttpStatusCode.Redirect, "Logout no longer protects the workspace.");
        });
        await Check("Password setup has explicit missing-link state and secure form contract", async app =>
        {
            using var client = app.Client();
            var response = await client.GetAsync("/Account/SetPassword"); var html = await response.Content.ReadAsStringAsync();
            Expect(response.StatusCode == HttpStatusCode.OK && html.Contains("auth-frame") && html.Contains("data-setup-missing") &&
                html.Contains("data-password-setup-form") && html.Contains("password-setup.js") && Token(html).Length > 0 &&
                html.Contains("autocomplete=\"new-password\"") && !html.Contains("style=\""), $"Setup state/secure form missing: status={(int)response.StatusCode}, frame={html.Contains("auth-frame")}, missing={html.Contains("data-setup-missing")}, form={html.Contains("data-password-setup-form")}, script={html.Contains("password-setup.js")}, token={Token(html).Length>0}, autocomplete={html.Contains("autocomplete=\"new-password\"")}, inlineStyle={html.Contains("style=\"")}.");
        });
        return await Complete("public-ui-offline");
    }
}
