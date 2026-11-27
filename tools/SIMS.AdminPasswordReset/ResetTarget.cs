using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using SIMS.Persistence;

namespace SIMS.AdminPasswordReset;

internal static class ResetTarget
{
    internal const string Server = @"QUYTAMMM\QUYTAM";
    internal const string Database = "SIMSDb";
    internal const string AdminEmail = "admin@sims.com";
    internal const string Confirmation = "RESET " + Server + "/" + Database + " 3 DEMO ACCOUNTS";
    internal const string UnlockConfirmation = "UNLOCK " + AdminEmail + " ON " + Server + "/" + Database;
    internal static IReadOnlyList<DemoAccount> Accounts { get; } = Array.AsReadOnly(new[]
    {
        new DemoAccount(AdminEmail, "Administrator"),
        new DemoAccount("faculty@sims.com", "Faculty"),
        new DemoAccount("student@sims.com", "Student")
    });

    internal static (ResetMode Mode, InputPromptMode PromptMode) RequireDevelopment(string[] args)
    {
        var promptMode = InputPromptMode.Auto;
        var modeSet = false;
        var mode = ResetMode.ResetPasswords;

        foreach (var arg in args)
        {
            switch (arg)
            {
                case "--check":
                    if (modeSet) throw new ResetRefused("Chỉ được chỉ định một chế độ thao tác.");
                    mode = ResetMode.Check;
                    modeSet = true;
                    break;
                case "--unlock-admin":
                    if (modeSet) throw new ResetRefused("Chỉ được chỉ định một chế độ thao tác.");
                    mode = ResetMode.UnlockAdminAndReset;
                    modeSet = true;
                    break;
                case "--verify-password":
                    if (modeSet) throw new ResetRefused("Chỉ được chỉ định một chế độ thao tác.");
                    mode = ResetMode.VerifyPassword;
                    modeSet = true;
                    break;
                case "--test-input":
                    if (modeSet) throw new ResetRefused("Chỉ được chỉ định một chế độ thao tác.");
                    mode = ResetMode.TestInput;
                    modeSet = true;
                    break;
                case "--dialog":
                    promptMode = InputPromptMode.DialogOnly;
                    break;
                case "--terminal":
                    promptMode = InputPromptMode.TerminalOnly;
                    break;
                default:
                    throw new ResetRefused($"Tham số không hợp lệ: {arg}. Chỉ nhận --check, --unlock-admin, --verify-password, --test-input, --dialog, --terminal; không nhận email hoặc mật khẩu.");
            }
        }

        if (mode == ResetMode.TestInput)
        {
            return (mode, promptMode);
        }

        if (!OperatingSystem.IsWindows() ||
            !Environment.MachineName.Equals("QUYTAMMM", StringComparison.OrdinalIgnoreCase))
            throw new ResetRefused("Công cụ chỉ chạy local trên máy Windows QUYTAMMM.");

        var dotnet = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
        var aspnet = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        if (!string.Equals(dotnet, "Development", StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrEmpty(aspnet) && !aspnet.Equals("Development", StringComparison.OrdinalIgnoreCase)))
            throw new ResetRefused("Chỉ cho phép DOTNET_ENVIRONMENT=Development; ASPNETCORE_ENVIRONMENT nếu có cũng phải là Development.");
        if (mode != ResetMode.Check && (Console.IsInputRedirected || Console.IsOutputRedirected || Console.IsErrorRedirected))
            throw new ResetRefused("Hãy chạy trong terminal tương tác, không pipe hoặc redirect input/output.");
        return (mode, promptMode);
    }

    internal static async Task RequireConnectedDatabase(ApplicationDbContext db)
    {
        await db.Database.OpenConnectionAsync();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')), DB_NAME()";
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync() || reader.IsDBNull(0) || reader.IsDBNull(1) ||
            !reader.GetString(0).Equals(Server, StringComparison.OrdinalIgnoreCase) ||
            !reader.GetString(1).Equals(Database, StringComparison.OrdinalIgnoreCase))
            throw new ResetRefused("Kết nối thực tế không đúng QUYTAMMM\\QUYTAM/SIMSDb; dừng trước khi ghi.");
    }

    internal static void ValidateConnection(IConfiguration configuration)
    {
        var value = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(value)) throw new ResetRefused("Thiếu cấu hình kết nối Development.");
        var connection = new SqlConnectionStringBuilder(value);
        if (!connection.DataSource.Equals(Server, StringComparison.OrdinalIgnoreCase) ||
            !connection.InitialCatalog.Equals(Database, StringComparison.OrdinalIgnoreCase) ||
            !connection.IntegratedSecurity || connection.UserID.Length != 0 || connection.Password.Length != 0 ||
            connection.Authentication != SqlAuthenticationMethod.NotSpecified ||
            connection.Encrypt == SqlConnectionEncryptOption.Optional ||
            connection.AttachDBFilename.Length != 0 || connection.FailoverPartner.Length != 0 || connection.UserInstance)
            throw new ResetRefused("Cấu hình bị từ chối: chỉ QUYTAMMM\\QUYTAM/SIMSDb, Windows Authentication và Encrypt=True. Không nhận SQL password, attach file hoặc failover target.");
        // TrustServerCertificate is accepted only after the Development/local-machine gates above.
    }
}

internal sealed class ResetRefused(string message) : Exception(message);
internal sealed record DemoAccount(string Email, string Role);
internal enum ResetMode { ResetPasswords, Check, UnlockAdminAndReset, VerifyPassword, TestInput }
