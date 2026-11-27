using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SIMS.Persistence;

namespace SIMS.DatabaseConnectionTest;

internal static class ProbeServices
{
    internal static void AddReadOnlySafety(IServiceCollection services, ReadOnlyCommandGuard commandGuard)
    {
        // EF Core 8 keeps the first AddDbContext options factory. Decorate that factory
        // so the probe preserves AddPersistence's provider and also activates its guards.
        var productionFactory = services.Single(descriptor =>
            descriptor.ServiceType == typeof(DbContextOptions<ApplicationDbContext>)).ImplementationFactory
            ?? throw new InvalidOperationException("The production DbContext options factory is required.");
        services.Replace(ServiceDescriptor.Scoped<DbContextOptions<ApplicationDbContext>>(provider =>
            new DbContextOptionsBuilder<ApplicationDbContext>(
                    (DbContextOptions<ApplicationDbContext>)productionFactory(provider))
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .AddInterceptors(commandGuard, new RejectSaveChanges())
                .ConfigureWarnings(warnings => warnings.Default(WarningBehavior.Throw))
                .Options));
    }
}
