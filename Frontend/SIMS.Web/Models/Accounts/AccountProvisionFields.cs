using System.ComponentModel.DataAnnotations;
namespace SIMS.Web.Models.Accounts;

public sealed class AccountProvisionFields:IValidatableObject
{
    public bool Enabled{get;set;}
    [StringLength(254)] public string? Email{get;set;}
    [StringLength(128)] public string? FirstName{get;set;}
    [StringLength(128)] public string? LastName{get;set;}
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if(!Enabled)yield break;
        if(string.IsNullOrWhiteSpace(Email)||!new EmailAddressAttribute().IsValid(Email.Trim()))yield return new("Nhập email hợp lệ để cấp tài khoản.",[nameof(Email)]);
        if(string.IsNullOrWhiteSpace(FirstName))yield return new("Nhập tên để cấp tài khoản.",[nameof(FirstName)]);
        if(string.IsNullOrWhiteSpace(LastName))yield return new("Nhập họ để cấp tài khoản.",[nameof(LastName)]);
    }
}
