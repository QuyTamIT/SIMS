using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;

namespace SIMS.Web.Models.Workflows;

// Single-node ephemeral storage: owner-bound, bounded, expiring, consumed exactly once.
public sealed class TransferPreviewStore : IDisposable
{
    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 20 * 1024 * 1024 });
    private readonly object gate = new();
    public sealed record Upload(string Owner, string Kind, byte[] Bytes,IReadOnlyList<int>? SourceRows=null);
    public string Add(string owner, string kind, byte[] bytes,IReadOnlyList<int>? sourceRows=null)
    {
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        lock (gate) cache.Set(id, new Upload(owner, kind, bytes.ToArray(),sourceRows?.ToArray()), new MemoryCacheEntryOptions().SetAbsoluteExpiration(TimeSpan.FromMinutes(15)).SetSize(Math.Max(1, bytes.Length+(sourceRows?.Count??0)*4)));
        return id;
    }
    public Upload? Claim(string owner, string id)
    {
        if (id.Length != 64) return null;
        lock (gate) { if (!cache.TryGetValue<Upload>(id, out var upload) || upload?.Owner != owner) return null; cache.Remove(id); return upload; }
    }
    public void Dispose() => cache.Dispose();
}
public sealed record TransferView(SIMS.Application.Transfers.TransferPreview Preview, string? PreviewId, bool Imported = false);
