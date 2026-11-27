using Microsoft.EntityFrameworkCore;
using SIMS.Application.Common;

namespace SIMS.Persistence.Common;

internal static class QueryPaging
{
    internal static async Task<PageResult<T>> ReadAsync<T>(IQueryable<T> rows, int number, int size, CancellationToken cancellationToken)
    {
        var total = await rows.CountAsync(cancellationToken);
        number = Math.Clamp(number, 1, Math.Max(1, (int)Math.Ceiling(total / (double)size)));
        return new(await rows.Skip((number - 1) * size).Take(size).ToListAsync(cancellationToken), total, number, size);
    }
}
