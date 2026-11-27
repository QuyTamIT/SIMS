using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SIMS.DatabaseConnectionTest;

internal sealed class ReadOnlyCommandGuard : DbCommandInterceptor
{
    public int AllowedReads { get; private set; }
    public int BlockedCommands { get; private set; }

    internal void ValidateRead(DbCommand command)
    {
        var text = command.CommandText.Trim();
        var body = text.EndsWith(';') ? text[..^1] : text;
        if (command.CommandType != CommandType.Text ||
            !Regex.IsMatch(body, @"\ASELECT\b", RegexOptions.IgnoreCase) ||
            body.Contains(';') || body.Contains("--", StringComparison.Ordinal) ||
            body.Contains("/*", StringComparison.Ordinal) ||
            Regex.IsMatch(body,
                @"\b(INSERT|UPDATE|DELETE|DROP|ALTER|TRUNCATE|MERGE|EXEC|EXECUTE|INTO|CREATE|DBCC|BACKUP|RESTORE|GRANT|REVOKE|DENY|OPENROWSET|OPENQUERY)\b",
                RegexOptions.IgnoreCase))
        {
            BlockedCommands++;
            throw new InvalidOperationException("The database probe permits SELECT commands only.");
        }

        AllowedReads++;
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        ValidateRead(command);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        ValidateRead(command);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        ValidateRead(command);
        return result;
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        ValidateRead(command);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
        => throw new InvalidOperationException("Non-query commands are forbidden in this probe.");

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("Non-query commands are forbidden in this probe.");
}

internal sealed class RejectSaveChanges : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        => throw new InvalidOperationException("SaveChanges is forbidden in this probe.");

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("SaveChanges is forbidden in this probe.");
}
