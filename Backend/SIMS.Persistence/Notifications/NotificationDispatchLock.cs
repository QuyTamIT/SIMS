using System.Collections.Concurrent;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace SIMS.Persistence.Notifications;

internal static class NotificationDispatchLock
{
    // The SQL Server session spans the throttle check, token rotation, transport and history write.
    // Closing this non-pooled session releases its lock, including on a worker disconnect.
    internal static async Task<IAsyncDisposable?> TryAcquireAsync(ApplicationDbContext db, string resource, CancellationToken ct)
    {
        if (!db.Database.IsSqlServer())
            return LocalLease.TryAcquire(resource);

        var settings = new SqlConnectionStringBuilder(db.Database.GetConnectionString()) { Pooling = false, Enlist = false };
        var session = new SqlConnection(settings.ConnectionString);
        try
        {
            await session.OpenAsync(ct);
            using var command = session.CreateCommand();
            command.CommandText = "DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource=@key, " +
                "@LockMode='Exclusive', @LockOwner='Session', @LockTimeout=0; SELECT @r;";
            command.Parameters.Add("@key", SqlDbType.NVarChar, 255).Value = resource;
            var result = (int)(await command.ExecuteScalarAsync(ct))!;
            if (result >= 0) return session;
            if (result != -1) throw new InvalidOperationException($"Could not acquire notification lock ({result}).");
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
        await session.DisposeAsync();
        return null;
    }

    // The single-process InMemory and SQLite fixtures have no SQL Server lock manager.
    private sealed class LocalLease(string key) : IAsyncDisposable
    {
        private static readonly ConcurrentDictionary<string, byte> Active = new();
        internal static LocalLease? TryAcquire(string key) => Active.TryAdd(key, 0) ? new(key) : null;
        public ValueTask DisposeAsync()
        {
            Active.TryRemove(key, out _);
            return ValueTask.CompletedTask;
        }
    }
}
