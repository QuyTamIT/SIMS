using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SIMS.Application.Accounts;

namespace SIMS.Web.Models.Accounts;

[AttributeUsage(AttributeTargets.Property)]
public sealed class PasswordLengthAttribute : ValidationAttribute, IClientModelValidator
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        var policy = (AccountPasswordPolicy?)context.GetService(typeof(AccountPasswordPolicy))
            ?? throw new InvalidOperationException("Account password policy must be registered.");
        return value is not string text || policy.AcceptsLength(text) ? ValidationResult.Success : new(Message(policy));
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        var policy = context.ActionContext.HttpContext.RequestServices.GetRequiredService<AccountPasswordPolicy>();
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-length", Message(policy));
        context.Attributes.TryAdd("data-val-length-min", policy.MinimumLength.ToString(CultureInfo.InvariantCulture));
        context.Attributes.TryAdd("data-val-length-max", policy.MaximumLength.ToString(CultureInfo.InvariantCulture));
    }

    private static string Message(AccountPasswordPolicy policy) => $"Mật khẩu từ {policy.MinimumLength} đến {policy.MaximumLength} ký tự.";
}
