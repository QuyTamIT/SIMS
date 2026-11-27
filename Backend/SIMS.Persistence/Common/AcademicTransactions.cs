using Microsoft.EntityFrameworkCore.Storage;
using SIMS.Application.Academics;
using SIMS.Persistence.Faculties;

namespace SIMS.Persistence.Common;

// Reuse the existing Serializable transaction boundary; tests replace only that boundary in RAM.
public sealed class AcademicTransactions(IFacultyTransactionFactory factory) : IAcademicTransactions
{
    public async Task<IAcademicTransaction> BeginAsync(CancellationToken ct) => new Transaction(await factory.BeginAsync(ct));
    private sealed class Transaction(IDbContextTransaction inner) : IAcademicTransaction
    {
        public Task CommitAsync(CancellationToken ct) => inner.CommitAsync(ct);
        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
