using System.Data.Common;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using SIMS.Persistence;
using SIMS.Persistence.Identity;
using SIMS.Web.Controllers;
using SIMS.Application.Academics;
using SIMS.Application.Dashboards;
using SIMS.Application.Notifications;
using SIMS.DatabaseConnectionTest;
using SIMS.Application.Students;
using SIMS.Persistence.Faculties;

namespace SIMS.AuthenticationTests;

internal sealed class TestApplication(string environment = "Development", string? connection = null, bool live = false)
    : WebApplicationFactory<HomeController>
{
    internal TestUserStore Store { get; } = new();
    internal RejectConnections ConnectionGuard { get; } = new();
    internal ReadOnlyCommandGuard ReadGuard { get; } = new();
    internal DashboardTestData Data { get; } = new();
    internal bool FailDashboardQueries { get; set; }
    internal bool StudentFixtures { get; set; }
    internal bool RealIdentity { get; set; }
    internal bool FailStudentStore { get; set; }
    internal bool UseRealEmailSender { get; set; }
    internal RecordingTestEmailSender EmailInbox { get; } = new();
    internal FacultyTestControl FacultyTransactions { get; } = new();
    private readonly string _databaseName = Guid.NewGuid().ToString();
    private int _sensitiveLogCount;
    internal bool SensitiveLogDetected => Volatile.Read(ref _sensitiveLogCount) != 0;
    internal System.Collections.Concurrent.ConcurrentBag<string> AdditionalSecrets { get; } = new();
    internal Action<IServiceCollection>? ExtraServices { get; set; }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment).UseContentRoot(FindWebContentRoot());
        builder.UseSetting("hostBuilder:reloadConfigOnChange", "false");
        if (connection is not null)
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", connection);
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection }));
        }
        builder.ConfigureLogging(logging => logging.ClearProviders().AddProvider(
            new LogProbe(text =>
            {
                var secrets = new[] { Store.Password, Store.User.PasswordHash, Store.User.Email,
                    live ? Environment.GetEnvironmentVariable("SIMS_TEST_EMAIL") : null,
                    live ? Environment.GetEnvironmentVariable("SIMS_TEST_PASSWORD") : null };
                if (secrets.Concat(AdditionalSecrets).Any(secret => !string.IsNullOrEmpty(secret) && text.Contains(secret, StringComparison.OrdinalIgnoreCase)))
                    Interlocked.Increment(ref _sensitiveLogCount);
            })));
        builder.ConfigureTestServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.AddSingleton<IStartupFilter, LoopbackTestRequests>();
            if (live)
            {
                ProbeServices.AddReadOnlySafety(services, ReadGuard);
                return;
            }
            if(!RealIdentity){services.RemoveAll<IUserStore<AppUser>>();
            services.AddSingleton<IUserStore<AppUser>>(Store);
            services.RemoveAll<IRoleStore<IdentityRole>>();
            services.AddSingleton<IRoleStore<IdentityRole>, TestRoleStore>();}
            if (FailDashboardQueries)
                services.AddScoped<IDashboardQueries>(_ => new FailingDashboardQueries(Store.Password));
            if (FailStudentStore)
                services.AddScoped<IStudentStore>(_ => new FailingStudentStore(Store.Password));
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.AddScoped<IFacultyTransactionFactory>(provider => new FacultyTestTransactions(provider.GetRequiredService<ApplicationDbContext>(), FacultyTransactions));
            services.AddDbContext<ApplicationDbContext>(options => options
                .UseInMemoryDatabase(_databaseName)
                .AddInterceptors(ConnectionGuard));
            if (!UseRealEmailSender)
            {
                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender>(EmailInbox);
            }
            ExtraServices?.Invoke(services);
        });
    }
    private static string FindWebContentRoot()
    {
        // Visual Studio testhost starts in the output folder, not the solution directory.
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var candidate = Path.Combine(folder.FullName, "Frontend", "SIMS.Web");
            if (File.Exists(Path.Combine(candidate, "SIMS.Web.csproj")))
                return candidate;
        }

        var fromWorkingDirectory = Path.GetFullPath("Frontend/SIMS.Web");
        if (File.Exists(Path.Combine(fromWorkingDirectory, "SIMS.Web.csproj")))
            return fromWorkingDirectory;

        throw new DirectoryNotFoundException("SIMS.Web source directory was not found for the test host.");
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        if (!live)
        {
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Data.Seed(db, Store.User.Id);
            if(RealIdentity)
            {
                if(db.Database.ProviderName!="Microsoft.EntityFrameworkCore.InMemory")throw new InvalidOperationException("Real Identity fixtures require InMemory.");
                var manager=scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();var roleManager=scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                foreach(var name in new[]{"Administrator","Student","Faculty"})if(!roleManager.CreateAsync(new IdentityRole(name)).GetAwaiter().GetResult().Succeeded)throw new InvalidOperationException("Role fixture failed.");
                var user=new AppUser{Id=Store.User.Id,UserName=Store.User.Email,Email=Store.User.Email,FirstName=Store.User.FirstName,LastName=Store.User.LastName,IsActive=true};
                if(!manager.CreateAsync(user,Store.Password).GetAwaiter().GetResult().Succeeded)throw new InvalidOperationException("Identity fixture failed.");
                foreach(var name in Store.Roles)if(!manager.AddToRoleAsync(user,name).GetAwaiter().GetResult().Succeeded)throw new InvalidOperationException("Identity role fixture failed.");
            }
            else if (StudentFixtures)
            {
                if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.InMemory") throw new InvalidOperationException("Student fixtures require InMemory.");
                db.Users.Add(Store.User);
                foreach (var roleName in Store.Roles)
                {
                    var role = new IdentityRole(roleName) { Id = "fixture-" + roleName };
                    db.Roles.Add(role); db.UserRoles.Add(new IdentityUserRole<string> { UserId = Store.User.Id, RoleId = role.Id });
                }
                db.SaveChanges(); db.ChangeTracker.Clear();
            }
        }
        return host;
    }
    internal HttpClient Client(string scheme = "https") => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false, BaseAddress = new Uri($"{scheme}://localhost")
    });
}

internal sealed class LoopbackTestRequests : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, run) =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(
                context.Request.Headers["X-Test-RemoteAddress"].FirstOrDefault() ?? "127.0.0.1");
            return run(context);
        });
        next(app);
    };
}

internal sealed class RejectConnections : DbConnectionInterceptor
{
    internal int Attempts { get; private set; }
    public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData data, InterceptionResult result)
    {
        Attempts++;
        throw new InvalidOperationException("Offline authentication tests cannot open database connections.");
    }
    public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection, ConnectionEventData data,
        InterceptionResult result, CancellationToken cancellationToken = default)
    {
        ConnectionOpening(connection, data, result);
        return ValueTask.FromResult(result);
    }
}

internal sealed class LogProbe(Action<string> inspect) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new ProbeLogger(inspect);
    public void Dispose() { }
    private sealed class ProbeLogger(Action<string> inspect) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => inspect(formatter(state, exception));
    }
}

internal sealed class RecordingTestEmailSender : IEmailSender
{
    private readonly List<EmailMessage> _messages = new();
    private readonly object _gate = new();

    public string ProviderName => "Mock";
    internal bool FailAll { get; set; }
    internal string FailureCode { get; set; } = "TEST_EMAIL_FAILURE";
    internal string FailureReason { get; set; } = "Mô phỏng lỗi gửi SMTP trong kiểm thử.";

    internal IReadOnlyList<EmailMessage> Messages
    {
        get { lock (_gate) return _messages.ToArray(); }
    }

    public Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        if (FailAll)
            return Task.FromResult(EmailSendResult.Failed(ProviderName, FailureCode, FailureReason));

        lock (_gate)
            _messages.Add(message);

        return Task.FromResult(EmailSendResult.Sent(ProviderName, $"<mock-{Guid.NewGuid():N}@sims.test>"));
    }
}
