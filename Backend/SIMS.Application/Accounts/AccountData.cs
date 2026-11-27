using SIMS.Application.Common;
using SIMS.Application.Academics;

namespace SIMS.Application.Accounts;

public sealed record AccountQuery(string? Search = null, string Role = "all", string Status = "all", string Linked = "all", int Page = 1);
public sealed record AccountRow(string Id, string? Email, string Name, bool Active, string Version, IReadOnlyList<string> Roles, IReadOnlyList<string> Profiles, bool HasPassword);
public sealed record AccountCreate(string Email, string FirstName, string LastName, string Role, Guid? ProfileId);
public sealed record AccountLink(string Role, Guid ProfileId, string Version);
public sealed record AccountCreated(AcademicResult Result, string? UserId = null);
public sealed record PasswordSetup(string UserId, string Token);
public interface IAccountManagement
{
    Task<PageResult<AccountRow>> ListAsync(string actor, AccountQuery query, CancellationToken ct = default);
    Task<AccountRow?> DetailsAsync(string actor, string id, CancellationToken ct = default);
    Task<IReadOnlyList<SIMS.Application.Courses.AcademicReference>> ProfilesAsync(string actor, string role, string? search, CancellationToken ct = default, Guid? currentId = null);
    Task<AccountCreated> CreateAsync(string actor, AccountCreate input, CancellationToken ct = default);
    Task<AcademicResult> LinkAsync(string actor, string id, AccountLink input, CancellationToken ct = default);
    Task<AcademicResult> SetActiveAsync(string actor, string id, bool active, string version, CancellationToken ct = default);
    Task<PasswordSetup?> IssueSetupAsync(string actor, string id, string version, CancellationToken ct = default);
    Task<bool> SetFirstPasswordAsync(string id, string token, string password, CancellationToken ct = default);
}
