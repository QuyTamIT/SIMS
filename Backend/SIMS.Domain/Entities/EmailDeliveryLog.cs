using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

public enum EmailNotificationKind
{
    AccountApprovalAndActivation = 1,
    ActivationResend = 2,
    AccountRequestRejected = 3,
    PasswordResetLink = 4
}

public enum EmailDeliveryStatus
{
    Pending = 0,
    Sent = 1,
    Failed = 2
}

/// <summary>
/// Safe audit record of an outbound account notification email.
/// Never persists raw HTML bodies, activation links, reset links, tokens, or passwords.
/// </summary>
public class EmailDeliveryLog : BaseEntity
{
    public EmailNotificationKind NotificationKind { get; set; }

    public EmailDeliveryStatus Status { get; set; } = EmailDeliveryStatus.Pending;

    public required string RecipientEmail { get; set; }

    public required string NormalizedRecipientEmail { get; set; }

    public required string Subject { get; set; }

    public required string Provider { get; set; }

    public string? ExternalMessageId { get; set; }

    public string? FailureCode { get; set; }

    public string? FailureReason { get; set; }

    public string? TargetUserId { get; set; }

    public Guid? AccessRequestId { get; set; }

    public Guid? PasswordResetRequestId { get; set; }

    public string? TriggeredByUserId { get; set; }

    public string? TriggeredByDisplay { get; set; }

    public int AttemptNumber { get; set; } = 1;

    public string? IdempotencyKey { get; set; }

    public DateTime? SentAt { get; set; }
}
