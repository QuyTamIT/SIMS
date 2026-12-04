using SIMS.Application.Academics;
using SIMS.Application.Common;
using SIMS.Application.Notifications;
using SIMS.Domain.Entities;

namespace SIMS.Application.Accounts;

public sealed record AccountAccessSubmission(
    string FullName,
    string Email,
    string RequestedRole,
    string AcademicCode,
    Guid? DepartmentId,
    string? Note);

public enum AccessSubmitOutcome
{
    Created,
    InvalidInput,
    DuplicatePending
}

public sealed record AccessSubmitResult(
    AccessSubmitOutcome Outcome,
    Guid? RequestId = null,
    IReadOnlyDictionary<string, string>? Errors = null);

public sealed record AccessRequestQuery(
    string? Search = null,
    string Status = "pending",
    string Role = "all",
    Guid? DepartmentId = null,
    int Page = 1);

public sealed record AccessRequestCounts(
    int Total,
    int Pending,
    int Approved,
    int Rejected);

public sealed record AccessRequestRow(
    Guid Id,
    string FullName,
    string Email,
    string RequestedRole,
    string AcademicCode,
    Guid? DepartmentId,
    string? DepartmentCode,
    string? DepartmentName,
    AccountAccessRequestStatus Status,
    AccountAccessVerificationStatus VerificationStatus,
    string? VerificationSummary,
    DateTime CreatedAt,
    DateTime? ReviewedAt,
    string? ReviewedByDisplay,
    string? RejectionReason,
    string? CreatedUserId,
    Guid? LinkedProfileId,
    string Version,
    EmailDeliveryStatus? LastEmailStatus = null,
    DateTime? LastEmailAt = null,
    string? LastEmailFailureReason = null);

public sealed record VerificationCheckItem(
    string Key,
    string Label,
    bool Passed,
    string Detail);

public sealed record AccessRequestVerification(
    bool ProfileFound,
    bool ProfileActiveAndDepartmentValid,
    bool DepartmentMatches,
    bool ProfileUnlinked,
    bool EmailAvailable,
    bool HasValidNameSplit,
    bool CanApprove,
    Guid? MatchedProfileId,
    string? MatchedCode,
    Guid? MatchedDepartmentId,
    string? MatchedDepartmentCode,
    string? MatchedDepartmentName,
    string? ExistingAccountEmail,
    string SuggestedFirstName,
    string SuggestedLastName,
    string Summary,
    IReadOnlyList<VerificationCheckItem> Checks);

public sealed record AccessRequestEventRow(
    Guid Id,
    string EventType,
    string? ActorDisplay,
    string Summary,
    string? Detail,
    DateTime OccurredAt);

public sealed record AccessRequestAuditRow(
    Guid Id,
    string Action,
    string ActorDisplay,
    DateTime CreatedAt,
    string Summary);

public sealed record AccessRequestDetails(
    AccessRequestRow Request,
    string? Note,
    string? VerifiedByDisplay,
    DateTime? VerifiedAt,
    AccessRequestVerification Verification,
    IReadOnlyList<AccessRequestEventRow> Events,
    IReadOnlyList<AccessRequestAuditRow> AuditHistory,
    IReadOnlyList<EmailDeliverySummary>? EmailDeliveries = null,
    bool TargetAccountHasPassword = false,
    bool TargetAccountActive = false);

public sealed record ApproveAccessRequestCommand(
    Guid RequestId,
    string ExpectedVersion,
    string AdminPassword,
    string? FirstName = null,
    string? LastName = null,
    string? PublicOrigin = null);

public sealed record RejectAccessRequestCommand(
    Guid RequestId,
    string ExpectedVersion,
    string Reason,
    string? PublicOrigin = null);

public sealed record AccessActionResult(
    AcademicOutcome Outcome,
    string? Message = null,
    string? CreatedUserId = null,
    IReadOnlyDictionary<string, string>? Errors = null,
    EmailDispatchResult? EmailResult = null);

public interface IAccountAccessRequestService
{
    Task<IReadOnlyList<DepartmentOption>> ActiveDepartmentsAsync(CancellationToken ct = default);
    Task<AccessSubmitResult> SubmitAsync(AccountAccessSubmission input, CancellationToken ct = default);
    Task<AccessRequestCounts> CountsAsync(string actor, CancellationToken ct = default);
    Task<PageResult<AccessRequestRow>> ListAsync(string actor, AccessRequestQuery query, CancellationToken ct = default);
    Task<AccessRequestDetails?> DetailsAsync(string actor, Guid id, CancellationToken ct = default);
    Task<AccessActionResult> VerifyAsync(string actor, Guid id, string expectedVersion, CancellationToken ct = default);
    Task<AccessActionResult> ApproveAsync(string actor, ApproveAccessRequestCommand command, CancellationToken ct = default);
    Task<AccessActionResult> RejectAsync(string actor, RejectAccessRequestCommand command, CancellationToken ct = default);
    Task<EmailDispatchResult> RetryRejectionEmailAsync(string actor, Guid id, string publicOrigin, CancellationToken ct = default);
}

public static class AccessRequestFormatting
{
    public static string CollapseWhitespace(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        return string.Join(' ', value.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    public static bool TrySplitVietnameseFullName(string? fullName, out string firstName, out string lastName)
    {
        var normalized = CollapseWhitespace(fullName);
        var parts = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            firstName = "";
            lastName = "";
            return false;
        }

        // Store leading words in FirstName and trailing token in LastName so (FirstName + " " + LastName) preserves natural display order.
        firstName = string.Join(' ', parts[..^1]);
        lastName = parts[^1];
        return firstName.Length is >= 1 and <= 128 && lastName.Length is >= 1 and <= 128;
    }
}
