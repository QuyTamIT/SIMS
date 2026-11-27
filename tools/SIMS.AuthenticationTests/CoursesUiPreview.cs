using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace SIMS.AuthenticationTests;

// GET-only browser bridge to the existing guarded InMemory MVC test host.
// This never signs into SQL or changes production authentication/startup.
internal static class CoursesUiPreview
{
    internal static async Task<int> Run()
    {
        await using var app = new TestApplication { StudentFixtures = true };
        app.Store.Roles.Clear();
        app.Store.Roles.Add("Administrator");
        using var client = app.Client();
        using var login = await AuthenticationSuite.Login(client, app.Store.User.Email!, app.Store.Password);
        if (!AuthenticationSuite.AuthCookie(login)) throw new InvalidOperationException("InMemory sign-in failed.");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:5194");
        await using var bridge = builder.Build();
        bridge.Run(async context =>
        {
            var path = context.Request.Path.Value ?? "/";
            var allowed = path.StartsWith("/Admin/Courses", StringComparison.Ordinal) ||
                new[] { "/css/", "/js/", "/lib/", "/fonts/", "/images/" }.Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal));
            if (!HttpMethods.IsGet(context.Request.Method) || !allowed)
            {
                context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
                return;
            }
            using var response = await client.GetAsync(path + context.Request.QueryString, context.RequestAborted);
            if (app.ConnectionGuard.Attempts != 0) throw new InvalidOperationException("Preview attempted SQL.");
            context.Response.StatusCode = (int)response.StatusCode;
            foreach (var header in response.Headers.Concat(response.Content.Headers))
                if (header.Key is not "Transfer-Encoding" and not "Set-Cookie" and not "Content-Length")
                    context.Response.Headers[header.Key] = header.Value.ToArray();
            await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        });
        Console.WriteLine("Courses UI preview: http://127.0.0.1:5194/Admin/Courses; existing InMemory fixtures; GET only; SQL attempts: 0.");
        Console.WriteLine($"Courses UI existing fixture FacultyId: {app.Data.FacultyId}");
        await bridge.RunAsync();
        return 0;
    }
}
