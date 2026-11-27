using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SIMS.Application.Accounts;
using SIMS.Application.Courses;

namespace SIMS.Web.Models.Accounts;

public sealed class AccountForm
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, StringLength(128)] public string FirstName { get; set; } = "";
    [Required, StringLength(128)] public string LastName { get; set; } = "";
    [Required, RegularExpression("Student|Faculty")] public string Role { get; set; } = "Student";
    public Guid? ProfileId { get; set; }
    [BindNever] public IReadOnlyList<AcademicReference> Profiles { get; set; } = [];
}
public sealed record AccountList(AccountQuery Query, SIMS.Application.Common.PageResult<AccountRow> Page);
public sealed record AccountDetails(AccountRow Account, IReadOnlyList<AcademicReference> Students, IReadOnlyList<AcademicReference> Faculties, string? SetupLink = null);
public sealed class SetPasswordForm
{
    [Required, StringLength(450)] public string UserId { get; set; } = "";
    [Required, StringLength(4096)] public string Token { get; set; } = "";
    [Required, PasswordLength, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, PasswordLength, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
