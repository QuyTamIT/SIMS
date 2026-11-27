using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using SIMS.Persistence.Identity;

namespace SIMS.AuthenticationTests;

// Synthetic data in memory; never uses SQL, seed users or password-reset APIs.
internal sealed class TestUserStore : IUserPasswordStore<AppUser>, IUserEmailStore<AppUser>,
    IUserLockoutStore<AppUser>, IUserSecurityStampStore<AppUser>, IUserTwoFactorStore<AppUser>, IUserRoleStore<AppUser>
{
    internal List<string> Roles { get; } = new() { "Student" };
    internal string Password { get; } = RandomNumberGenerator.GetHexString(32) + "!aA1";
    internal AppUser User { get; } = new()
    {
        Id = "offline-user", UserName = "different-from-email", NormalizedUserName = "DIFFERENT-FROM-EMAIL",
        Email = "fixture@example.invalid", NormalizedEmail = "FIXTURE@EXAMPLE.INVALID", EmailConfirmed = true,
        FirstName = "Offline", LastName = "Fixture", IsActive = true, LockoutEnabled = true,
        SecurityStamp = Guid.NewGuid().ToString()
    };
    internal bool ThrowOnLookup { get; set; }
    internal TestUserStore() => User.PasswordHash = new PasswordHasher<AppUser>().HashPassword(User, Password);
    public void Dispose() { }
    public Task<IdentityResult> CreateAsync(AppUser user, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> DeleteAsync(AppUser user, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> UpdateAsync(AppUser user, CancellationToken ct) => Task.FromResult(IdentityResult.Success);
    public Task<string> GetUserIdAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.Id);
    public Task<string?> GetUserNameAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.UserName);
    public Task SetUserNameAsync(AppUser user, string? value, CancellationToken ct) { user.UserName = value; return Task.CompletedTask; }
    public Task<string?> GetNormalizedUserNameAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.NormalizedUserName);
    public Task SetNormalizedUserNameAsync(AppUser user, string? value, CancellationToken ct) { user.NormalizedUserName = value; return Task.CompletedTask; }
    public Task<AppUser?> FindByIdAsync(string id, CancellationToken ct) => Task.FromResult(id == User.Id ? User : null);
    public Task<AppUser?> FindByNameAsync(string name, CancellationToken ct) => Task.FromResult(name == User.NormalizedUserName ? User : null);
    public Task SetPasswordHashAsync(AppUser user, string? value, CancellationToken ct) { user.PasswordHash = value; return Task.CompletedTask; }
    public Task<string?> GetPasswordHashAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.PasswordHash);
    public Task<bool> HasPasswordAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.PasswordHash is not null);
    public Task SetEmailAsync(AppUser user, string? value, CancellationToken ct) { user.Email = value; return Task.CompletedTask; }
    public Task<string?> GetEmailAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.Email);
    public Task<bool> GetEmailConfirmedAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.EmailConfirmed);
    public Task SetEmailConfirmedAsync(AppUser user, bool value, CancellationToken ct) { user.EmailConfirmed = value; return Task.CompletedTask; }
    public Task<string?> GetNormalizedEmailAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.NormalizedEmail);
    public Task SetNormalizedEmailAsync(AppUser user, string? value, CancellationToken ct) { user.NormalizedEmail = value; return Task.CompletedTask; }
    public Task<AppUser?> FindByEmailAsync(string email, CancellationToken ct)
    {
        if (ThrowOnLookup) throw new InvalidOperationException(Password);
        return Task.FromResult(email == User.NormalizedEmail ? User : null);
    }
    public Task<DateTimeOffset?> GetLockoutEndDateAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.LockoutEnd);
    public Task SetLockoutEndDateAsync(AppUser user, DateTimeOffset? value, CancellationToken ct) { user.LockoutEnd = value; return Task.CompletedTask; }
    public Task<int> IncrementAccessFailedCountAsync(AppUser user, CancellationToken ct) => Task.FromResult(++user.AccessFailedCount);
    public Task ResetAccessFailedCountAsync(AppUser user, CancellationToken ct) { user.AccessFailedCount = 0; return Task.CompletedTask; }
    public Task<int> GetAccessFailedCountAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.AccessFailedCount);
    public Task<bool> GetLockoutEnabledAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.LockoutEnabled);
    public Task SetLockoutEnabledAsync(AppUser user, bool value, CancellationToken ct) { user.LockoutEnabled = value; return Task.CompletedTask; }
    public Task SetSecurityStampAsync(AppUser user, string value, CancellationToken ct) { user.SecurityStamp = value; return Task.CompletedTask; }
    public Task<string?> GetSecurityStampAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.SecurityStamp);
    public Task SetTwoFactorEnabledAsync(AppUser user, bool value, CancellationToken ct) { user.TwoFactorEnabled = value; return Task.CompletedTask; }
    public Task<bool> GetTwoFactorEnabledAsync(AppUser user, CancellationToken ct) => Task.FromResult(user.TwoFactorEnabled);
    public Task<IList<string>> GetRolesAsync(AppUser user, CancellationToken ct) => Task.FromResult<IList<string>>(Roles.ToList());
    public Task<bool> IsInRoleAsync(AppUser user, string role, CancellationToken ct) => Task.FromResult(Roles.Contains(role, StringComparer.OrdinalIgnoreCase));
    public Task AddToRoleAsync(AppUser user, string role, CancellationToken ct) => throw new NotSupportedException();
    public Task RemoveFromRoleAsync(AppUser user, string role, CancellationToken ct) => throw new NotSupportedException();
    public Task<IList<AppUser>> GetUsersInRoleAsync(string role, CancellationToken ct) =>
        Task.FromResult<IList<AppUser>>(Roles.Contains(role, StringComparer.OrdinalIgnoreCase) ? new[] { User } : Array.Empty<AppUser>());
}
