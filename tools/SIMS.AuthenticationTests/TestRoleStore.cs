using Microsoft.AspNetCore.Identity;

namespace SIMS.AuthenticationTests;

internal sealed class TestRoleStore : IRoleStore<IdentityRole>
{
    private static readonly string[] Names = { "Administrator", "Faculty", "Student", "UnsupportedRole" };
    public void Dispose() { }
    public Task<IdentityRole?> FindByNameAsync(string name, CancellationToken ct) => Task.FromResult(
        Names.Where(role => role.Equals(name, StringComparison.OrdinalIgnoreCase))
            .Select(role => new IdentityRole(role) { Id = role, NormalizedName = role.ToUpperInvariant() }).SingleOrDefault());
    public Task<IdentityRole?> FindByIdAsync(string id, CancellationToken ct) => FindByNameAsync(id, ct);
    public Task<string> GetRoleIdAsync(IdentityRole role, CancellationToken ct) => Task.FromResult(role.Id);
    public Task<string?> GetRoleNameAsync(IdentityRole role, CancellationToken ct) => Task.FromResult(role.Name);
    public Task<string?> GetNormalizedRoleNameAsync(IdentityRole role, CancellationToken ct) => Task.FromResult(role.NormalizedName);
    public Task SetRoleNameAsync(IdentityRole role, string? value, CancellationToken ct) => throw new NotSupportedException();
    public Task SetNormalizedRoleNameAsync(IdentityRole role, string? value, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> CreateAsync(IdentityRole role, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> UpdateAsync(IdentityRole role, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> DeleteAsync(IdentityRole role, CancellationToken ct) => throw new NotSupportedException();
}
