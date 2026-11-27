using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SIMS.Application.Faculties;
using SIMS.DatabaseConnectionTest;
using SIMS.Persistence;

namespace SIMS.AuthenticationTests;

internal static class FacultyDatabaseRead
{
    internal static async Task<int> Run()
    {
        var guard = new ReadOnlyCommandGuard();
        object result;
        var success = false;
        var stage = "configuration";
        try
        {
            var config = new ConfigurationBuilder().SetBasePath(Path.GetFullPath("Frontend/SIMS.Web"))
                .AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json").AddEnvironmentVariables().Build();
            var connection = new SqlConnectionStringBuilder(config.GetConnectionString("DefaultConnection"));
            if (!Environment.MachineName.Equals("QUYTAMMM", StringComparison.OrdinalIgnoreCase) || !connection.IntegratedSecurity ||
                connection.DataSource != @"QUYTAMMM\QUYTAM" || connection.InitialCatalog != "SIMSDb" ||
                connection.UserID.Length != 0 || connection.Password.Length != 0 || connection.Encrypt == SqlConnectionEncryptOption.Optional)
                throw new InvalidOperationException("UnapprovedReadTarget");
            connection.ApplicationIntent = ApplicationIntent.ReadOnly;
            connection.ApplicationName = "SIMS.FacultyReadOnlyTest";
            connection.ConnectTimeout = 10;
            var effective = new ConfigurationBuilder().AddConfiguration(config).AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection.ConnectionString }).Build();
            var services = new ServiceCollection();
            services.AddLogging(logging => logging.ClearProviders());
            services.AddPersistence(effective);
            // ApplicationIntent alone does not prevent writes: enforce both command and SaveChanges guards.
            ProbeServices.AddReadOnlySafety(services, guard);
            using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            stage = "target";
            var target = await db.Database.SqlQueryRaw<DashboardTarget>(
                "SELECT CONVERT(nvarchar(128), SERVERPROPERTY('MachineName')) AS [Machine], " +
                "CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')) AS [Instance], CONVERT(nvarchar(128), DB_NAME()) AS [Database]").SingleAsync();
            if (target.Machine != "QUYTAMMM" || target.Instance != "QUYTAM" || target.Database != "SIMSDb")
                throw new InvalidOperationException("ObservedReadTargetMismatch");
            stage = "faculty-queries";
            var service = scope.ServiceProvider.GetRequiredService<IFacultyManagementService>();
            var store = scope.ServiceProvider.GetRequiredService<IFacultyStore>();
            var all = await service.GetListAsync(new(Status: "all", PageSize: 50));
            var active = await service.GetListAsync(new());
            var deleted = await service.GetListAsync(new(Status: "deleted"));
            foreach (var sort in new[] { "code", "name", "email", "title", "hireDate", "department" })
            {
                await service.GetListAsync(new(Sort: sort));
                await service.GetListAsync(new(Sort: sort, Descending: true));
            }
            var profiles = 0;
            var assignedCourses = 0;
            var matching = all.Total == active.Total + deleted.Total;
            for (var pageNumber = 1; pageNumber <= all.Pages; pageNumber++)
            {
                var page = pageNumber == 1 ? all : await service.GetListAsync(new(Status: "all", PageSize: 50, Page: pageNumber));
                foreach (var row in page.Rows)
                {
                    matching &= await store.CodeExistsAsync(row.Code, null, default);
                    await store.CodeExistsAsync(row.Code, row.Id, default);
                    await store.DepartmentExistsAsync(row.DepartmentId, true, default);
                    if (row.UserId != null) await store.CanLinkAsync(row.UserId, row.Id, default);
                    var detail = await service.GetDetailsAsync(row.Id, "all");
                    if (detail is null) throw new InvalidOperationException("MissingFacultyDetail");
                    var activeCourses = (await service.GetDetailsAsync(row.Id))!.Courses.Total;
                    var deletedCourses = (await service.GetDetailsAsync(row.Id, "deleted"))!.Courses.Total;
                    matching &= detail.AllCourses == activeCourses + deletedCourses && row.ActiveCourses == activeCourses;
                    profiles++;
                    assignedCourses += detail.AllCourses;
                }
            }
            foreach (var search in new[] { "__nonmatching_read_probe__", "%_[" }) await service.GetListAsync(new(Search: search));
            var departments = await service.GetDepartmentsAsync();
            foreach (var department in departments) await service.GetListAsync(new(DepartmentId: department.Id, Status: "all"));
            await service.FindAccountsAsync("__nonmatching_read_probe__");
            var tracked = db.ChangeTracker.Entries().Count();
            success = matching && profiles == all.Total && tracked == 0 && guard.AllowedReads > 0 && guard.BlockedCommands == 0;
            result = new
            {
                Status = success ? "PASS" : "FAIL",
                Mode = "faculty-database-read",
                TargetVerified = true,
                Faculties = all.Total,
                Active = active.Total,
                Deleted = deleted.Total,
                ProfilesChecked = profiles,
                AssignedCourses = assignedCourses,
                Departments = departments.Count,
                CountsMatch = matching,
                ReadCommands = guard.AllowedReads,
                BlockedCommands = guard.BlockedCommands,
                TrackedEntities = tracked,
                WritesTested = false,
                AuthenticationTested = false,
                ObservedUtc = DateTimeOffset.UtcNow
            };
        }
        catch (Exception error)
        {
            // Aggregate diagnostics only; never emit SQL text, connection strings, accounts or exception messages.
            result = new
            {
                Status = "FAIL",
                Mode = "faculty-database-read",
                Stage = stage,
                FailureType = error.GetType().Name,
                SqlNumber = error is SqlException sql ? (int?)sql.Number : null,
                ReadCommands = guard.AllowedReads,
                BlockedCommands = guard.BlockedCommands
            };
        }
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory("tools/SIMS.AuthenticationTests/obj");
        await File.WriteAllTextAsync("tools/SIMS.AuthenticationTests/obj/latest-faculty-database-read-result.json", json);
        Console.WriteLine(json);
        return success ? 0 : 1;
    }
}
