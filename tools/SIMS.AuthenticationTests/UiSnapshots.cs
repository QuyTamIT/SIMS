using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;

namespace SIMS.AuthenticationTests;

// Render real MVC views with existing synthetic InMemory fixtures, never the user's SQL/session.
internal static class UiSnapshots
{
    internal static async Task<int> Capture(bool premium = false)
    {
        var folder = Path.GetFullPath(premium ? ".artifacts/premium-ui/pages" : ".artifacts/ui-recovery/pages");
        Directory.CreateDirectory(folder);
        var pages = new List<object>();
        foreach (var role in new[] { "Administrator", "Faculty", "Student" })
        {
            await using var app = new TestApplication { StudentFixtures = true };
            app.Store.Roles.Clear();
            app.Store.Roles.Add(role);
            using var client = app.Client();
            if (role == "Administrator")
                foreach (var path in new[] { "/", "/Account/Login", "/Account/SetPassword" }) await Save(path);
            if (!AuthenticationSuite.AuthCookie(await AuthenticationSuite.Login(client, app.Store.User.Email!, app.Store.Password)))
                throw new InvalidOperationException("Synthetic sign-in failed.");
            var prefix = role == "Administrator" ? "/Admin" : "/" + role;
            var routes = new List<string> { prefix + "/Dashboard", prefix + "/Settings", prefix + "/Profile", "/WorkQueue/" + role };
            routes.AddRange(role switch
            {
                "Administrator" => new[] { "/Admin/Students", "/Admin/Students/Create", "/Admin/Courses", "/Admin/Courses/Assignments", "/Admin/Transfers", "/Admin/Accounts/Create" },
                "Faculty" => new[] { "/Faculty/Courses", "/Faculty/Grades" },
                _ => new[] { "/Student/Courses", "/Student/Registration", "/Student/Enrollments", "/Student/Grades" }
            });
            if (premium && role == "Administrator") routes.Add($"/Admin/Students/{app.Data.StudentId}/Delete");
            if (premium && role == "Student")
            {
                using var scope = app.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var enrollment = await db.Enrollments.Where(e => e.StudentId == app.Data.StudentId && e.Grade == null).Select(e => e.Id).SingleAsync();
                routes.Add($"/Student/Enrollments/{enrollment}/Cancel");
            }
            if (role == "Faculty")
            {
                using var scope = app.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var course = await db.Courses.Where(c => c.Code == "OWN-2").Select(c => c.Id).SingleAsync();
                var semester = await db.Semesters.Where(s => s.Name == "Active fixture term").Select(s => s.Id).SingleAsync();
                routes.Add($"/Faculty/Grades/Batch?courseId={course}&semesterId={semester}");
            }
            foreach (var path in routes) await Save(path);
            if (premium && role == "Student")
            {
                // Exercise real TempData feedback using only the isolated InMemory provider.
                using var scope = app.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.InMemory") throw new InvalidOperationException("Unsafe feedback fixture.");
                var cancel = routes.Single(path => path.EndsWith("/Cancel", StringComparison.Ordinal));
                var html = await client.GetStringAsync(cancel);
                using var result = await client.PostAsync(cancel, new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = AuthenticationSuite.Token(html)
                }));
                if (result.StatusCode != HttpStatusCode.Redirect) throw new InvalidOperationException("InMemory feedback fixture failed.");
                await Save("/Student/Enrollments", "/__fixtures/student-feedback");
            }
            if (app.ConnectionGuard.Attempts != 0) throw new InvalidOperationException("SQL connection attempted.");

            async Task Save(string path, string? fixturePath = null)
            {
                using var response = await client.GetAsync(path);
                if (response.StatusCode != HttpStatusCode.OK) throw new InvalidOperationException($"UI fixture returned {(int)response.StatusCode}: {path}");
                var file = pages.Count + ".html";
                await File.WriteAllTextAsync(Path.Combine(folder, file), await response.Content.ReadAsStringAsync());
                var csp = response.Headers.GetValues("Content-Security-Policy").Single();
                pages.Add(new { Path = fixturePath ?? path, File = file, Csp = csp });
            }
        }
        await File.WriteAllTextAsync(Path.Combine(folder, "manifest.json"), JsonSerializer.Serialize(pages));
        Console.WriteLine($"Captured {pages.Count} Razor pages using synthetic InMemory fixtures; SQL attempts: 0.");
        return 0;
    }
}
