using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SIMS.Persistence.Identity;

public sealed class PasswordRecoveryTokenProviderOptions : DataProtectionTokenProviderOptions
{
    public PasswordRecoveryTokenProviderOptions()
    {
        Name = PasswordRecoveryTokenProvider.ProviderName;
        TokenLifespan = TimeSpan.FromMinutes(30);
    }
}

/// <summary>
/// Isolated ASP.NET Identity DataProtector token provider for password recovery links so recovery tokens
/// are cryptographically distinct from first-time account setup tokens.
/// </summary>
public sealed class PasswordRecoveryTokenProvider(
    IDataProtectionProvider dataProtectionProvider,
    IOptions<PasswordRecoveryTokenProviderOptions> options,
    ILogger<DataProtectorTokenProvider<AppUser>> logger)
    : DataProtectorTokenProvider<AppUser>(dataProtectionProvider, options, logger)
{
    public const string ProviderName = "SimPasswordRecovery";
    public const string Purpose = "PasswordRecoveryReset";
}
