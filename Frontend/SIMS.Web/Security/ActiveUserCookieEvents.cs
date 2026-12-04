using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using SIMS.Persistence.Identity;

namespace SIMS.Web.Security;

internal sealed class ActiveUserCookieEvents(UserManager<AppUser> userManager, ILogger<ActiveUserCookieEvents> logger)
    : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        try
        {
            await SecurityStampValidator.ValidatePrincipalAsync(context);
            if (context.Principal?.Identity?.IsAuthenticated != true) return;
            var user = await userManager.GetUserAsync(context.Principal);
            if (user is not null && user.IsActive)
            {
                var stampClaim = context.Principal.FindFirst(userManager.Options.ClaimsIdentity.SecurityStampClaimType)?.Value;
                var currentStamp = userManager.SupportsUserSecurityStamp
                    ? await userManager.GetSecurityStampAsync(user)
                    : null;
                var stampValid = !userManager.SupportsUserSecurityStamp ||
                                 (!string.IsNullOrEmpty(stampClaim) && string.Equals(stampClaim, currentStamp, StringComparison.Ordinal));
                if (stampValid)
                {
                    var claimedRoles = context.Principal.FindAll(userManager.Options.ClaimsIdentity.RoleClaimType)
                        .Select(claim => claim.Value).ToHashSet(StringComparer.Ordinal);
                    if (claimedRoles.SetEquals(await userManager.GetRolesAsync(user))) return;
                }
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogWarning("Session validation could not complete. Failure type: {FailureType}", error.GetType().Name);
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
