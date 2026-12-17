using System.Data;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.Semesters;

namespace SIMS.Persistence.Semesters;

internal sealed class SemesterNamingStore(ApplicationDbContext db) : ISemesterNamingStore
{
    public async Task<IReadOnlyList<SemesterNamingRow>> ListAsync(CancellationToken ct) =>
        await db.Semesters.AsNoTracking().Where(term => !term.IsDeleted)
            .OrderByDescending(term => term.StartDate).ThenBy(term => term.Id)
            .Select(term => new SemesterNamingRow(term.Id, term.Name, term.StartDate, term.EndDate, term.IsActive))
            .ToListAsync(ct);

    public async Task<SemesterRenameResult> RenameAsync(Guid id, string expectedName, string season, int year, CancellationToken ct)
    {
        var name = SemesterNaming.CreateName(season, year);
        if (name is null) return SemesterRenameResult.Invalid;

        // Serialize duplicate and stale-name checks with the write on SQL Server.
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        var term = await db.Semesters.SingleOrDefaultAsync(item => item.Id == id && !item.IsDeleted, ct);
        if (term is null) return SemesterRenameResult.Missing;
        if (!string.Equals(term.Name, expectedName, StringComparison.Ordinal)) return SemesterRenameResult.Conflict;
        if (term.Name == name) return SemesterRenameResult.Saved;
        if (await db.Semesters.AnyAsync(item => item.Id != id && !item.IsDeleted && item.Name == name, ct))
            return SemesterRenameResult.Duplicate;

        term.Name = name;
        term.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return SemesterRenameResult.Saved;
    }
}
