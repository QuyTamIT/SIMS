using Microsoft.Data.SqlClient;

namespace SIMS.Web.Security;

internal static class SqlConnectionPolicy
{
    internal static void Validate(IConfiguration configuration, IHostEnvironment environment)
    {
        const string failure = "The configured SQL target, authentication or TLS policy is not permitted.";
        SqlConnectionStringBuilder connection;
        try { connection = new(configuration.GetConnectionString("DefaultConnection")); }
        catch (ArgumentException) { throw new InvalidOperationException(failure); }

        var localTarget = Environment.MachineName.Equals("QUYTAMMM", StringComparison.OrdinalIgnoreCase);
        if (!connection.DataSource.Equals(@"QUYTAMMM\QUYTAM", StringComparison.OrdinalIgnoreCase) ||
            !connection.InitialCatalog.Equals("SIMSDb", StringComparison.OrdinalIgnoreCase) ||
            !connection.IntegratedSecurity || connection.UserID.Length != 0 || connection.Password.Length != 0 ||
            connection.Encrypt == SqlConnectionEncryptOption.Optional ||
            (connection.TrustServerCertificate && (!environment.IsDevelopment() || !localTarget)))
            throw new InvalidOperationException(failure);
    }
}
