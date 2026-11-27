using Microsoft.Data.SqlClient;

namespace SIMS.AuthenticationTests;

internal static class StudentWriteTestTarget
{
    // Arguments name the target explicitly; the caller must first obtain its owner's approval.
    internal static SqlConnectionStringBuilder Validate(string? connectionString, string? approvedServer, string? approvedDatabase)
    {
        if (string.IsNullOrWhiteSpace(connectionString) || string.IsNullOrWhiteSpace(approvedServer) || string.IsNullOrWhiteSpace(approvedDatabase))
            throw new InvalidOperationException("NoConfirmedTestTarget");
        var connection = new SqlConnectionStringBuilder(connectionString);
        var forbidden = new[] { "SIMSDb", "master", "model", "msdb", "tempdb" };
        var localDevelopment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development" &&
            (connection.DataSource.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase) ||
             connection.DataSource.StartsWith(Environment.MachineName + "\\", StringComparison.OrdinalIgnoreCase));
        if (forbidden.Contains(connection.InitialCatalog.Trim(), StringComparer.OrdinalIgnoreCase) ||
            forbidden.Contains(approvedDatabase.Trim(), StringComparer.OrdinalIgnoreCase) ||
            !connection.DataSource.Equals(approvedServer, StringComparison.OrdinalIgnoreCase) ||
            !connection.InitialCatalog.Equals(approvedDatabase, StringComparison.OrdinalIgnoreCase) ||
            connection.AttachDBFilename.Length != 0 || !connection.IntegratedSecurity || connection.UserID.Length != 0 || connection.Password.Length != 0 ||
            connection.Encrypt == SqlConnectionEncryptOption.Optional || (connection.TrustServerCertificate && !localDevelopment))
            throw new InvalidOperationException("UnsafeOrMismatchedTestTarget");
        connection.ApplicationName = "SIMS.StudentSyntheticWriteTest"; connection.ConnectTimeout = 10;
        return connection;
    }
}
