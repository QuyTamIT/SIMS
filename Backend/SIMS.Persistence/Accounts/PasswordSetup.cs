using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using SIMS.Application.Accounts;

namespace SIMS.Persistence.Accounts;

public sealed partial class AccountManagement
{
    public async Task<PasswordSetup?> IssueSetupAsync(string actor, string id, string version, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct); await RequireAdmin(actor, ct); var user = await users.FindByIdAsync(id);
        if (user == null || !user.IsActive || user.ConcurrencyStamp != version || await users.HasPasswordAsync(user) || await users.IsInRoleAsync(user, "Administrator")) return null;
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) throw new InvalidOperationException("Identity stamp update failed.");
        var token = await users.GeneratePasswordResetTokenAsync(user); await tx.CommitAsync(ct);
        return new(user.Id, WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token)));
    }
    public async Task<bool> SetFirstPasswordAsync(string id, string token, string password, CancellationToken ct = default)
    {
        if (id.Length is < 1 or > 450 || token.Length is < 1 or > 4096 || !passwordPolicy.AcceptsLength(password)) return false;
        string decoded; try { decoded = new UTF8Encoding(false, true).GetString(WebEncoders.Base64UrlDecode(token)); } catch (Exception error) when (error is FormatException or DecoderFallbackException) { return false; }
        await using var tx = await transactions.BeginAsync(ct); var user = await users.FindByIdAsync(id);
        if (user == null || !user.IsActive || await users.HasPasswordAsync(user) || await users.IsInRoleAsync(user, "Administrator")) return false;
        // Identity owns hashing, password validators, token expiry and security stamp invalidation.
        var result = await users.ResetPasswordAsync(user, decoded, password); if (!result.Succeeded) return false;
        await tx.CommitAsync(ct); return true;
    }
}
