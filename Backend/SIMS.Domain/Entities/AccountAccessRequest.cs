using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

public enum AccountAccessRequestStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

public enum AccountAccessVerificationStatus
{
    NotChecked = 0,
    Verified = 1,
    NeedsAttention = 2
}

/// <summary>
/// Publicly submitted request asking an administrator to verify an academic profile and provision a SIMS account.
/// </summary>
public class AccountAccessRequest : BaseEntity
{
    public required string FullName { get; set; }

    public required string Email { get; set; }

    public required string NormalizedEmail { get; set; }

    public required string RequestedRole { get; set; }

    public required string AcademicCode { get; set; }

    public required string NormalizedAcademicCode { get; set; }

    public Guid? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public string? Note { get; set; }

    public AccountAccessRequestStatus Status { get; set; } = AccountAccessRequestStatus.Pending;

    public AccountAccessVerificationStatus VerificationStatus { get; set; } = AccountAccessVerificationStatus.NotChecked;

    public DateTime? VerifiedAt { get; set; }

    public string? VerifiedByUserId { get; set; }

    public string? VerifiedByDisplay { get; set; }

    public string? VerificationSummary { get; set; }

    public string? ReviewedByUserId { get; set; }

    public string? ReviewedByDisplay { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public string? RejectionReason { get; set; }

    public string? CreatedUserId { get; set; }

    public Guid? LinkedProfileId { get; set; }

    public ICollection<AccountAccessRequestEvent> Events { get; } = new List<AccountAccessRequestEvent>();
}
