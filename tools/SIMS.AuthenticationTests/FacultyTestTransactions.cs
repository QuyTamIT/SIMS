using Microsoft.EntityFrameworkCore.Storage;
using SIMS.Persistence;
using SIMS.Persistence.Faculties;

namespace SIMS.AuthenticationTests;

internal sealed class FacultyTestControl
{
    internal Action<ApplicationDbContext>? BeforeBegin { get; set; }
    internal int Begun { get; set; }
    internal int Committed { get; set; }
}

// No ignored EF warnings: only the external transaction boundary is replaced in RAM tests.
internal sealed class FacultyTestTransactions(ApplicationDbContext db, FacultyTestControl control) : IFacultyTransactionFactory
{
    public Task<IDbContextTransaction> BeginAsync(CancellationToken cancellationToken)
    {
        if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.InMemory") throw new InvalidOperationException("Test transaction boundary requires InMemory.");
        control.BeforeBegin?.Invoke(db); control.Begun++;
        return Task.FromResult<IDbContextTransaction>(new Transaction(control));
    }
    private sealed class Transaction(FacultyTestControl control) : IDbContextTransaction
    {
        public Guid TransactionId { get; } = Guid.NewGuid();
        public void Commit() => control.Committed++;
        public Task CommitAsync(CancellationToken cancellationToken = default) { Commit(); return Task.CompletedTask; }
        public void Rollback() { }
        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
