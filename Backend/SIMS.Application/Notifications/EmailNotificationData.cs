using SIMS.Application.Academics;
using SIMS.Domain.Entities;

namespace SIMS.Application.Notifications;

public sealed class EmailSmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public bool UseStartTls { get; set; } = true;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 15;
}

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string Provider { get; set; } = "Disabled";
    public string PublicBaseUrl { get; set; } = "";
    public string FromEmail { get; set; } = "no-reply@sims.edu.vn";
    public string FromName { get; set; } = "Cổng thông tin SIMS";
    public string ReplyToEmail { get; set; } = "";
    public string PickupDirectory { get; set; } = ".artifacts/dev-emails";
    public int CooldownSeconds { get; set; } = 60;
    public int MaxResendsPerHour { get; set; } = 5;
    public EmailSmtpOptions Smtp { get; set; } = new();
}

public sealed record EmailMessage(
    string ToEmail,
    string ToName,
    string Subject,
    string HtmlBody,
    string TextBody);

public sealed record EmailSendResult(
    bool Succeeded,
    string Provider,
    string? ExternalMessageId = null,
    string? ErrorCode = null,
    string? ErrorSummary = null)
{
    public static EmailSendResult Sent(string provider, string? messageId = null)
        => new(true, provider, messageId);

    public static EmailSendResult Failed(string provider, string errorCode, string errorSummary)
        => new(false, provider, null, errorCode, errorSummary);
}

public interface IEmailSender
{
    string ProviderName { get; }
    Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken ct = default);
}

public sealed record AccountActivationEmailModel(
    string FullName,
    string Email,
    string Role,
    string AcademicCode,
    string? DepartmentName,
    string ActivationUrl,
    int ExpiresMinutes,
    bool IsResend);

public sealed record AccountRejectedEmailModel(
    string FullName,
    string Email,
    string Role,
    string AcademicCode,
    string RejectionReason,
    string RequestAccessUrl);

public sealed record PasswordResetEmailModel(
    string FullName,
    string Email,
    string ResetUrl,
    int ExpiresMinutes);

public interface IAccountEmailTemplateRenderer
{
    EmailMessage RenderApprovalAndActivation(AccountActivationEmailModel model);
    EmailMessage RenderActivationResend(AccountActivationEmailModel model);
    EmailMessage RenderAccountRequestRejected(AccountRejectedEmailModel model);
    EmailMessage RenderPasswordResetLink(PasswordResetEmailModel model);
}

public sealed record EmailDeliverySummary(
    Guid Id,
    EmailNotificationKind NotificationKind,
    EmailDeliveryStatus Status,
    string RecipientEmail,
    string Subject,
    string Provider,
    string? FailureCode,
    string? FailureReason,
    int AttemptNumber,
    string? TriggeredByDisplay,
    DateTime CreatedAt,
    DateTime? SentAt);

public enum EmailDispatchOutcome
{
    Sent,
    Failed,
    CooldownActive,
    RateLimitExceeded,
    InvalidState,
    DuplicateSuppressed
}

public sealed record EmailDispatchResult(
    EmailDispatchOutcome Outcome,
    string Message,
    EmailDeliverySummary? Delivery = null,
    string? FallbackRelativeLink = null,
    int RetryAfterSeconds = 0);

public interface IAccountNotificationService
{
    Task<EmailDispatchResult> SendApprovalActivationEmailAsync(
        string actorId,
        string actorDisplay,
        Guid accessRequestId,
        string userId,
        string encodedToken,
        string recipientEmail,
        string fullName,
        string role,
        string academicCode,
        string? departmentName,
        string publicOrigin,
        CancellationToken ct = default);

    Task<EmailDispatchResult> SendAccountRejectedEmailAsync(
        string actorId,
        string actorDisplay,
        Guid accessRequestId,
        string recipientEmail,
        string fullName,
        string role,
        string academicCode,
        string rejectionReason,
        string publicOrigin,
        bool isManualRetry = false,
        CancellationToken ct = default);

    Task<EmailDispatchResult> SendPasswordResetEmailAsync(
        string actorId,
        string actorDisplay,
        Guid? passwordResetRequestId,
        string userId,
        string encodedToken,
        string recipientEmail,
        string fullName,
        string publicOrigin,
        CancellationToken ct = default);

    Task<EmailDispatchResult> ResendActivationEmailAsync(
        string actorId,
        string targetUserId,
        Guid? accessRequestId,
        string publicOrigin,
        CancellationToken ct = default);

    Task<IReadOnlyList<EmailDeliverySummary>> GetForAccessRequestAsync(
        Guid accessRequestId,
        string? createdUserId,
        CancellationToken ct = default);

    Task<IReadOnlyList<EmailDeliverySummary>> GetForPasswordRequestAsync(
        Guid passwordResetRequestId,
        string? matchedUserId,
        CancellationToken ct = default);

    Task<IReadOnlyList<EmailDeliverySummary>> GetForUserAsync(
        string userId,
        CancellationToken ct = default);
}
