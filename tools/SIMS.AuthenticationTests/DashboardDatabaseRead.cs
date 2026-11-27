using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SIMS.Application.Dashboards;
using SIMS.DatabaseConnectionTest;
using SIMS.Persistence;

namespace SIMS.AuthenticationTests;

internal static class DashboardDatabaseRead
{
    internal static async Task<int> Run()
    {
        var guard = new ReadOnlyCommandGuard();
        var states = new List<ProfileState>();
        var studentRows = 0; var facultyRows = 0;
        object result;
        var success = false;
        try
        {
            var config = new ConfigurationBuilder().SetBasePath(Path.GetFullPath("Frontend/SIMS.Web"))
                .AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json").AddEnvironmentVariables().Build();
            var connection = new SqlConnectionStringBuilder(config.GetConnectionString("DefaultConnection"));
            if (!Environment.MachineName.Equals("QUYTAMMM", StringComparison.OrdinalIgnoreCase) || !connection.IntegratedSecurity ||
                connection.DataSource != @"QUYTAMMM\QUYTAM" || connection.InitialCatalog != "SIMSDb" ||
                connection.UserID.Length != 0 || connection.Password.Length != 0 || connection.Encrypt == SqlConnectionEncryptOption.Optional)
                throw new InvalidOperationException("Only the approved local Windows-authenticated database is permitted.");
            connection.ApplicationIntent = ApplicationIntent.ReadOnly;
            connection.ApplicationName = "SIMS.DashboardReadOnlyTest";
            connection.ConnectTimeout = 10;
            var effective = new ConfigurationBuilder().AddConfiguration(config).AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection.ConnectionString }).Build();
            var services = new ServiceCollection();
            services.AddLogging(logging => logging.ClearProviders());
            services.AddPersistence(effective);
            ProbeServices.AddReadOnlySafety(services, guard);
            using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var target = await db.Database.SqlQueryRaw<DashboardTarget>(
                "SELECT CONVERT(nvarchar(128), SERVERPROPERTY('MachineName')) AS [Machine], " +
                "CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')) AS [Instance], CONVERT(nvarchar(128), DB_NAME()) AS [Database]").SingleAsync();
            if (target.Machine != "QUYTAMMM" || target.Instance != "QUYTAM" || target.Database != "SIMSDb")
                throw new InvalidOperationException("Observed database target differs from the approved target.");
            var queries = scope.ServiceProvider.GetRequiredService<IDashboardQueries>();
            var admin = await queries.GetAdminAsync();
            var roleNames = await db.Roles.AsNoTracking().Select(row => row.Name).ToListAsync();
            var supportedRoles = roleNames.Count(name => SIMS.Web.Security.DashboardRoutes.Destinations.Any(item => item.Role == name));
            var studentUsers = await db.Students.AsNoTracking().Where(row => !row.IsDeleted && row.UserId != null)
                .Select(row => row.UserId!).Distinct().OrderBy(id => id).Take(20).ToListAsync();
            var facultyUsers = await db.Faculties.AsNoTracking().Where(row => !row.IsDeleted && row.UserId != null)
                .Select(row => row.UserId!).Distinct().OrderBy(id => id).Take(20).ToListAsync();
            foreach (var id in studentUsers)
            {
                var data = await queries.GetStudentAsync(id);
                states.Add(data.State); studentRows += data.EnrollmentRows.Count + data.ResultRows.Count;
            }
            foreach (var id in facultyUsers)
            {
                var data = await queries.GetFacultyAsync(id);
                states.Add(data.State); facultyRows += data.CourseRows.Count + data.SemesterRows.Count;
            }
            var tracked = db.ChangeTracker.Entries().Count();
            success = guard.AllowedReads > 0 && guard.BlockedCommands == 0 && tracked == 0 && supportedRoles == 3;
            result = new { Success = success, Mode = "database-read", TargetVerified = true,
                AdminCounts = new { admin.Students, admin.Faculties, admin.Courses, admin.Departments },
                StudentUsersChecked = studentUsers.Count, FacultyUsersChecked = facultyUsers.Count,
                SupportedRolesFound = supportedRoles,
                ReadyProfiles = states.Count(state => state == ProfileState.Ready), StudentRows = studentRows, FacultyRows = facultyRows,
                ReadCommands = guard.AllowedReads, BlockedCommands = guard.BlockedCommands, TrackedEntities = tracked,
                AuthenticationTested = false, ObservedUtc = DateTimeOffset.UtcNow };
        }
        catch (Exception error)
        {
            result = new { Success = false, Mode = "database-read", ExceptionType = error.GetType().Name,
                SqlNumber = error is SqlException sql ? (int?)sql.Number : null, ReadCommands = guard.AllowedReads, BlockedCommands = guard.BlockedCommands };
        }
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory("tools/SIMS.AuthenticationTests/obj");
        await File.WriteAllTextAsync("tools/SIMS.AuthenticationTests/obj/latest-database-read-result.json", json);
        Console.WriteLine(json);
        return success ? 0 : 1;
    }
}

public sealed class DashboardTarget
{
    public string Machine { get; set; } = "";
    public string Instance { get; set; } = "";
    public string Database { get; set; } = "";
}
