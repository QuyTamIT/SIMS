using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace SIMS.Persistence.Faculties;

// Persistence boundary: tests replace transactions only, never the assignment-gate implementation.
public interface IFacultyTransactionFactory
{
    Task<IDbContextTransaction> BeginAsync(CancellationToken cancellationToken);
}
public sealed class FacultyTransactionFactory(ApplicationDbContext db) : IFacultyTransactionFactory
{
    public Task<IDbContextTransaction> BeginAsync(CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is not { } current)
            return db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (current.GetDbTransaction().IsolationLevel != IsolationLevel.Serializable)
            throw new InvalidOperationException("An existing management transaction must use Serializable isolation.");
        return Task.FromResult<IDbContextTransaction>(new BorrowedTransaction(current.TransactionId));
    }
    // A caller-owned transaction (e.g. a confirmed SQL test rollback) retains commit/rollback ownership.
    private sealed class BorrowedTransaction(Guid id) : IDbContextTransaction
    {
        public Guid TransactionId => id;
        public void Commit() { }
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Rollback() => throw new InvalidOperationException("Rollback belongs to the transaction owner.");
        public Task RollbackAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Rollback belongs to the transaction owner.");
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
