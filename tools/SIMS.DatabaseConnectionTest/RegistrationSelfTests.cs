using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;

namespace SIMS.DatabaseConnectionTest;

internal static class RegistrationSelfTests
{
    internal static bool Run()
    {
        // No tracked changes or live connection string: neither SaveChanges call can write data.
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Server=offline.invalid;Database=SIMSDb;Integrated Security=True;Encrypt=True;"
            }).Build();
        var guard = new ReadOnlyCommandGuard();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPersistence(configuration);
        ProbeServices.AddReadOnlySafety(services, guard);
        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var core = db.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()!;
        var interceptors = core.Interceptors?.ToArray() ?? Array.Empty<IInterceptor>();
        var cases = new (string Name, Func<bool> Verify)[]
        {
            ("Production SQL Server options preserved", () =>
                db.Database.ProviderName == "Microsoft.EntityFrameworkCore.SqlServer" &&
                db.Database.GetDbConnection().DataSource == "offline.invalid"),
            ("NoTracking active on resolved context", () =>
                db.ChangeTracker.QueryTrackingBehavior == QueryTrackingBehavior.NoTracking),
            ("Actual command guard registered", () => interceptors.Contains(guard)),
            ("SaveChanges guard registered", () => interceptors.OfType<RejectSaveChanges>().Count() == 1),
            ("EF warnings throw", () => core.WarningsConfiguration.DefaultBehavior == WarningBehavior.Throw),
            ("Sensitive logging disabled", () => !core.IsSensitiveDataLoggingEnabled),
            ("SaveChanges rejected before database access", () => RejectsSave(() => db.SaveChanges())),
            ("SaveChangesAsync rejected before database access", () =>
                RejectsSave(() => db.SaveChangesAsync().GetAwaiter().GetResult()))
        };
        var failures = 0;
        foreach (var (name, verify) in cases)
        {
            if (verify()) continue;
            failures++;
            Console.WriteLine($"FAIL: {name}");
        }
        Console.WriteLine($"Read-only registration self-tests: {cases.Length - failures}/{cases.Length} passed; no database used.");
        return failures == 0;
    }

    private static bool RejectsSave(Func<int> save)
    {
        try { save(); return false; }
        catch (InvalidOperationException error)
        {
            return error.Message == "SaveChanges is forbidden in this probe.";
        }
    }
}
