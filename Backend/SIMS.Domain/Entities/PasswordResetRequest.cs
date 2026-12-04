using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

public enum PasswordResetRequestStatus
{
    Pending = 0,
    Completed = 1,
    Rejected = 2
}

public enum PasswordResetVerificationStatus
{
    NotChecked = 0,
    Eligible = 1,
    Ineligible = 2
}

/// <summary>
/// Publicly submitted password recovery request queued for administrator verification and manual single-use reset link issuance.
/// Plaintext passwords and reset tokens are never persisted on this entity.
/// </summary>
public class PasswordResetRequest : BaseEntity
{
    public required string Email { get; set; }

    public required string NormalizedEmail { get; set; }

    public string? AcademicCode { get; set; }

    public string? NormalizedAcademicCode { get; set; }

    public string? Note { get; set; }

    public string? MatchedUserId { get; set; }

    public PasswordResetRequestStatus Status { get; set; } = PasswordResetRequestStatus.Pending;

    public PasswordResetVerificationStatus VerificationStatus { get; set; } = PasswordResetVerificationStatus.NotChecked;

    public DateTime? VerifiedAt { get; set; }

    public string? VerifiedByUserId { get; set; }

    public string? VerifiedByDisplay { get; set; }

    public string? VerificationSummary { get; set; }

    public string? ReviewedByUserId { get; set; }

    public string? ReviewedByDisplay { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public string? RejectionReason { get; set; }

    public int SubmissionCount { get; set; } = 1;

    public DateTime LastSubmittedAt { get; set; }

    public ICollection<PasswordResetRequestEvent> Events { get; } = new List<PasswordResetRequestEvent>();
}
