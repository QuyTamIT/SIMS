using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SIMS.DatabaseConnectionTest;
using SIMS.Persistence;

if (!GuardSelfTests.Run()) return 2;
if (!RegistrationSelfTests.Run()) return 2;
if (args.SequenceEqual(new[] { "--self-test" })) return 0;
if (args.Length > 1) return 2;

var root = args.Length == 1 ? Path.GetFullPath(args[0]) : Directory.GetCurrentDirectory();
var report = new ProbeReport();
var commandGuard = new ReadOnlyCommandGuard();
using var diagnostics = new SafeDiagnostics();
var stage = "Configuration";
try
{
    var configuration = new ConfigurationBuilder().SetBasePath(Path.Combine(root, "Frontend", "SIMS.Web"))
        .AddJsonFile("appsettings.json", optional: false)
        .AddJsonFile("appsettings.Development.json", optional: false)
        .AddEnvironmentVariables().Build();
    var connection = new SqlConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection"));
    if (!connection.IntegratedSecurity || connection.UserID.Length != 0 || connection.Password.Length != 0 ||
        !connection.DataSource.Equals(@"QUYTAMMM\QUYTAM", StringComparison.OrdinalIgnoreCase) ||
        !connection.InitialCatalog.Equals("SIMSDb", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("The probe requires the approved Windows-authenticated target.");

    // Preserve configured TLS and certificate verification; change only session/timeout options.
    connection.ApplicationIntent = ApplicationIntent.ReadOnly;
    connection.ApplicationName = "SIMS.ReadOnlyConnectionTest";
    connection.ConnectTimeout = 10;
    connection.ConnectRetryCount = 0;
    var effectiveConfiguration = new ConfigurationBuilder().AddConfiguration(configuration)
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connection.ConnectionString
        }).Build();

    var services = new ServiceCollection();
    services.AddLogging(logging => logging.ClearProviders().AddProvider(diagnostics).SetMinimumLevel(LogLevel.Warning));
    services.AddPersistence(effectiveConfiguration);
    ProbeServices.AddReadOnlySafety(services, commandGuard);
    using var provider = services.BuildServiceProvider(
        new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    await using var scope = provider.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.SetCommandTimeout(30);
    stage = "Connection";
    await db.Database.OpenConnectionAsync();
    report.Connected = true;
    try
    {
        stage = "ServerVerification";
        report.Server = await db.Database.SqlQueryRaw<ServerObservation>(
            "SELECT CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) AS [ServerName], " +
            "CONVERT(nvarchar(128), SERVERPROPERTY('MachineName')) AS [MachineName], " +
            "COALESCE(CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')), N'') AS [InstanceName], " +
            "CONVERT(nvarchar(128), DB_NAME()) AS [DatabaseName], " +
            "CONVERT(nvarchar(40), CONNECTIONPROPERTY('auth_scheme')) AS [Authentication], " +
            "CONVERT(nvarchar(40), CONNECTIONPROPERTY('net_transport')) AS [Transport], " +
            "CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) AS [MajorVersion]").SingleAsync();
        report.TargetVerified = report.Server.MachineName.Equals("QUYTAMMM", StringComparison.OrdinalIgnoreCase) &&
            report.Server.InstanceName.Equals("QUYTAM", StringComparison.OrdinalIgnoreCase) &&
            report.Server.DatabaseName.Equals("SIMSDb", StringComparison.OrdinalIgnoreCase) &&
            new[] { "NTLM", "KERBEROS", "NEGOTIATE", "DIGEST", "BASIC" }
                .Contains(report.Server.Authentication, StringComparer.OrdinalIgnoreCase);
        if (!report.TargetVerified)
            throw new InvalidOperationException("The observed server/database/authentication differs from the target.");
        if (report.Server.MajorVersion != 15)
            report.Warnings.Add("SQL Server major version differs from 15 (SQL Server 2019).");

        stage = "TableReads";
        await ProbeQueries.ReadTables(db, report);
        stage = "Relationships";
        await ProbeQueries.ReadRelationships(db, report);
        report.TrackedEntities = db.ChangeTracker.Entries().Count();
        if (report.TrackedEntities != 0)
            throw new InvalidOperationException("The probe unexpectedly tracked entities.");
        if (commandGuard.AllowedReads == 0 || commandGuard.BlockedCommands != 0)
            throw new InvalidOperationException("The read-only command guard did not observe a valid probe run.");
    }
    finally { await db.Database.CloseConnectionAsync(); }
}
catch (Exception error) { report.Errors.Add(SafeFailure.From(stage, error)); }

report.ReadCommands = commandGuard.AllowedReads;
report.BlockedCommands = commandGuard.BlockedCommands;
report.Warnings.AddRange(diagnostics.Events);
var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
var resultDirectory = Path.Combine(root, "tools", "SIMS.DatabaseConnectionTest", "obj");
Directory.CreateDirectory(resultDirectory);
await File.WriteAllTextAsync(Path.Combine(resultDirectory, "latest-result.json"), json);
Console.WriteLine(json);
return report.Success ? 0 : 1;
