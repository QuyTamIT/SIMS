using SIMS.Application.Academics;
using SIMS.Application.Common;
using SIMS.Application.Notifications;
using SIMS.Domain.Entities;

namespace SIMS.Application.Accounts;

public sealed record PasswordRecoverySubmission(
    string Email,
    string? AcademicCode = null,
    string? Note = null);

public enum RecoverySubmitOutcome
{
    Accepted,
    InvalidFormat
}

public sealed record PasswordRecoverySubmitResult(
    RecoverySubmitOutcome Outcome,
    IReadOnlyDictionary<string, string>? Errors = null);

public sealed record PasswordResetQuery(
    string? Search = null,
    string Status = "pending",
    int Page = 1);

public sealed record PasswordResetCounts(
    int Total,
    int Pending,
    int Completed,
    int Rejected);

public sealed record PasswordResetRequestRow(
    Guid Id,
    string Email,
    string? AcademicCode,
    string? MatchedUserId,
    string? MatchedDisplayName,
    PasswordResetRequestStatus Status,
    PasswordResetVerificationStatus VerificationStatus,
    string? VerificationSummary,
    int SubmissionCount,
    DateTime CreatedAt,
    DateTime LastSubmittedAt,
    DateTime? ReviewedAt,
    string? ReviewedByDisplay,
    string? RejectionReason,
    string Version,
    EmailDeliveryStatus? LastEmailStatus = null,
    DateTime? LastEmailAt = null,
    string? LastEmailFailureReason = null);

public sealed record PasswordResetEligibility(
    bool AccountFound,
    bool AccountActive,
    bool HasExistingPassword,
    bool NotAdministrator,
    bool AcademicCodeMatches,
    bool CanIssueReset,
    string? TargetUserId,
    string? TargetDisplayName,
    IReadOnlyList<string> TargetRoles,
    string? LinkedProfileLabel,
    string Summary,
    IReadOnlyList<VerificationCheckItem> Checks);

public sealed record PasswordResetEventRow(
    Guid Id,
    string EventType,
    string? ActorDisplay,
    string Summary,
    string? Detail,
    DateTime OccurredAt);

public sealed record PasswordResetRequestDetails(
    PasswordResetRequestRow Request,
    string? Note,
    string? VerifiedByDisplay,
    DateTime? VerifiedAt,
    PasswordResetEligibility Eligibility,
    IReadOnlyList<PasswordResetEventRow> Events,
    IReadOnlyList<AccessRequestAuditRow> AuditHistory,
    IReadOnlyList<EmailDeliverySummary>? EmailDeliveries = null);

public sealed record ApprovePasswordResetCommand(
    Guid RequestId,
    string ExpectedVersion,
    string AdminPassword,
    string? PublicOrigin = null);

public sealed record RejectPasswordResetCommand(
    Guid RequestId,
    string ExpectedVersion,
    string Reason);

public sealed record PasswordResetIssueResult(
    AcademicOutcome Outcome,
    string? Message = null,
    PasswordSetup? Link = null,
    IReadOnlyDictionary<string, string>? Errors = null,
    EmailDispatchResult? EmailResult = null);

public sealed record ChangePasswordCommand(
    string UserId,
    string CurrentPassword,
    string NewPassword);

public sealed record ChangePasswordResult(
    bool Succeeded,
    string? Message = null,
    IReadOnlyDictionary<string, string>? Errors = null);

public sealed record CompleteResetResult(
    bool Succeeded,
    string? Message = null,
    IReadOnlyDictionary<string, string>? Errors = null);

public interface IPasswordRecoveryService
{
    Task<PasswordRecoverySubmitResult> SubmitRequestAsync(PasswordRecoverySubmission input, CancellationToken ct = default);
    Task<PasswordResetCounts> CountsAsync(string actor, CancellationToken ct = default);
    Task<PageResult<PasswordResetRequestRow>> ListAsync(string actor, PasswordResetQuery query, CancellationToken ct = default);
    Task<PasswordResetRequestDetails?> DetailsAsync(string actor, Guid id, CancellationToken ct = default);
    Task<AccessActionResult> VerifyAsync(string actor, Guid id, string expectedVersion, CancellationToken ct = default);
    Task<PasswordResetIssueResult> ApproveAndIssueLinkAsync(string actor, ApprovePasswordResetCommand command, CancellationToken ct = default);
    Task<AccessActionResult> RejectAsync(string actor, RejectPasswordResetCommand command, CancellationToken ct = default);
    Task<PasswordResetIssueResult> IssueDirectResetAsync(string actor, string targetUserId, string version, string adminPassword, CancellationToken ct = default);
    Task<PasswordResetIssueResult> IssueDirectResetAsync(string actor, string targetUserId, string version, string adminPassword, string? publicOrigin, CancellationToken ct = default);
    Task<CompleteResetResult> CompleteResetAsync(string userId, string token, string newPassword, CancellationToken ct = default);
    Task<ChangePasswordResult> ChangePasswordAsync(ChangePasswordCommand command, CancellationToken ct = default);
}
