using System.ComponentModel;
using Microsoft.Data.SqlClient;

namespace SIMS.DatabaseConnectionTest;

internal sealed class ProbeReport
{
    public DateTimeOffset StartedUtc { get; } = DateTimeOffset.UtcNow;
    public bool Connected { get; set; }
    public ServerObservation? Server { get; set; }
    public bool TargetVerified { get; set; }
    public List<TableRead> Tables { get; } = new[]
    {
        "Students", "Faculties", "Departments", "Courses", "Semesters", "Enrollments",
        "AcademicRecords", "AspNetUsers", "AspNetRoles"
    }.Select(name => new TableRead { Table = name }).ToList();
    public List<CheckResult> Checks { get; } = new();
    public List<SafeFailure> Errors { get; } = new();
    public List<string> Warnings { get; } = new();
    public int ReadCommands { get; set; }
    public int BlockedCommands { get; set; }
    public int TrackedEntities { get; set; }
    public bool Success => Connected && TargetVerified && Errors.Count == 0 &&
        Tables.All(table => table.Status == "PASS") && Checks.All(check => check.Invalid == 0);
}

internal sealed class TableRead
{
    public required string Table { get; init; }
    public string Status { get; set; } = "NOT_RUN";
    public long? TotalRows { get; set; }
    public int? RowsRead { get; set; }
}

internal sealed record CheckResult(string Name, int RowsRead, long Invalid);

internal sealed record SafeFailure(string Stage, string Category, string ExceptionType, int? SqlNumber, int? NativeCode)
{
    internal static SafeFailure From(string stage, Exception error)
    {
        var sql = Find<SqlException>(error);
        var native = Find<Win32Exception>(error)?.NativeErrorCode;
        var category = sql?.Number switch
        {
            18456 or 18452 => "WindowsAuthenticationRejected",
            4060 => "DatabaseUnavailableOrAccessDenied",
            207 or 208 => "MissingTableOrColumn",
            229 => "ReadPermissionDenied",
            245 or 8114 or 8115 => "DataTypeOrConversionMismatch",
            -2 => "Timeout",
            _ => "ConnectionOrQueryFailure"
        };
        if (sql?.Number == -2146893019 || native == -2146893019)
            category = "TlsCertificateChainNotTrusted";
        else if (sql?.Number == -2146893022 || native == -2146893022)
            category = "TlsOrWindowsPrincipalMismatch";
        else if (native is 5 or 10013)
            category = "OperatingSystemAccessDenied";
        else if (sql is null && error is InvalidOperationException)
            category = "ConfigurationOrValidationFailure";
        else if (error is System.Data.SqlTypes.SqlNullValueException or InvalidCastException)
            category = "NullabilityOrTypeMismatch";

        // Never persist exception messages, connection strings, SQL text or row values.
        return new(stage, category, error.GetType().Name, sql?.Number, native);
    }

    private static T? Find<T>(Exception error) where T : Exception
    {
        for (Exception? current = error; current is not null; current = current.InnerException)
            if (current is T match)
                return match;
        return null;
    }
}

public sealed class ServerObservation
{
    public string ServerName { get; set; } = "";
    public string MachineName { get; set; } = "";
    public string InstanceName { get; set; } = "";
    public string DatabaseName { get; set; } = "";
    public string Authentication { get; set; } = "";
    public string Transport { get; set; } = "";
    public int MajorVersion { get; set; }
}
