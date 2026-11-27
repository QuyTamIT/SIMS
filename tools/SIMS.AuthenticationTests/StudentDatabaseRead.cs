using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SIMS.Application.Students;
using SIMS.DatabaseConnectionTest;
using SIMS.Persistence;

namespace SIMS.AuthenticationTests;

internal static class StudentDatabaseRead
{
    internal static async Task<int> Run()
    {
        var guard = new ReadOnlyCommandGuard(); object result; var success = false;
        try
        {
            var config = new ConfigurationBuilder().SetBasePath(Path.GetFullPath("Frontend/SIMS.Web"))
                .AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json").AddEnvironmentVariables().Build();
            var connection = new SqlConnectionStringBuilder(config.GetConnectionString("DefaultConnection"));
            if (!Environment.MachineName.Equals("QUYTAMMM", StringComparison.OrdinalIgnoreCase) || !connection.IntegratedSecurity ||
                connection.DataSource != @"QUYTAMMM\QUYTAM" || connection.InitialCatalog != "SIMSDb" || connection.UserID.Length != 0 || connection.Password.Length != 0 ||
                connection.Encrypt == SqlConnectionEncryptOption.Optional) throw new InvalidOperationException("UnapprovedReadTarget");
            connection.ApplicationIntent = ApplicationIntent.ReadOnly; connection.ApplicationName = "SIMS.StudentReadOnlyTest"; connection.ConnectTimeout = 10;
            var effective = new ConfigurationBuilder().AddConfiguration(config).AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection.ConnectionString }).Build();
            var services = new ServiceCollection(); services.AddLogging(logging => logging.ClearProviders()); services.AddPersistence(effective);
            ProbeServices.AddReadOnlySafety(services, guard);
            using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var target = await db.Database.SqlQueryRaw<DashboardTarget>("SELECT CONVERT(nvarchar(128), SERVERPROPERTY('MachineName')) AS [Machine], " +
                "CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')) AS [Instance], CONVERT(nvarchar(128), DB_NAME()) AS [Database]").SingleAsync();
            if (target.Machine != "QUYTAMMM" || target.Instance != "QUYTAM" || target.Database != "SIMSDb") throw new InvalidOperationException("ObservedReadTargetMismatch");
            var service = scope.ServiceProvider.GetRequiredService<IStudentManagementService>();
            var page = await service.GetListAsync(new(Status: "all")); var detailsChecked = 0; var enrollmentRows = 0; var resultRows = 0;
            foreach (var sort in new[] { "code", "name", "email", "department", "enrollment" })
            {
                await service.GetListAsync(new(Sort: sort)); await service.GetListAsync(new(Sort: sort, Descending: true));
            }
            foreach (var row in page.Rows)
            {
                var detail = (await service.GetDetailsAsync(row.Id))!; detailsChecked++; enrollmentRows += detail.Enrollments.Rows.Count; resultRows += detail.Results.Rows.Count;
            }
            foreach (var search in new[] { "__nonmatching_read_probe__", "%_[" }) await service.GetListAsync(new(Search: search));
            var departments = await service.GetDepartmentsAsync();
            foreach (var department in departments.Take(20)) await service.GetListAsync(new(DepartmentId: department.Id));
            await service.FindAccountsAsync("__nonmatching_read_probe__");
            var tracked = db.ChangeTracker.Entries().Count(); success = tracked == 0 && guard.BlockedCommands == 0;
            result = new { Status = success ? "PASS" : "FAIL", Mode = "student-database-read", TargetVerified = true, Students = page.Total,
                DetailsChecked = detailsChecked, EnrollmentRows = enrollmentRows, ResultRows = resultRows, Departments = departments.Count,
                ReadCommands = guard.AllowedReads, BlockedCommands = guard.BlockedCommands, TrackedEntities = tracked,
                WritesTested = false, AuthenticationTested = false, ObservedUtc = DateTimeOffset.UtcNow };
        }
        catch (Exception error) { result = new { Status = "FAIL", Mode = "student-database-read", FailureType = error.GetType().Name, ReadCommands = guard.AllowedReads, BlockedCommands = guard.BlockedCommands }; }
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }); Directory.CreateDirectory("tools/SIMS.AuthenticationTests/obj");
        await File.WriteAllTextAsync("tools/SIMS.AuthenticationTests/obj/latest-student-database-read-result.json", json); Console.WriteLine(json);
        return success ? 0 : 1;
    }
}
