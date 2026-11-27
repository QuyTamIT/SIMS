using Microsoft.AspNetCore.Identity;
using SIMS.Application.Accounts;

namespace SIMS.Persistence.Identity;

// Identity's built-in validator handles minimum length/complexity; add the missing upper bound.
public sealed class MaximumPasswordLengthValidator(AccountPasswordPolicy policy) : IPasswordValidator<AppUser>
{
    public Task<IdentityResult> ValidateAsync(UserManager<AppUser> manager, AppUser user, string? password)
        => Task.FromResult(password?.Length > policy.MaximumLength
            ? IdentityResult.Failed(new IdentityError { Code = "PasswordTooLong", Description = $"Mật khẩu tối đa {policy.MaximumLength} ký tự." })
            : IdentityResult.Success);
}
