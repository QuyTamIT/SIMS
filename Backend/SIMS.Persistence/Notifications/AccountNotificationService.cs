using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SIMS.Application.Accounts;
using SIMS.Application.Academics;
using SIMS.Application.Notifications;
using SIMS.Domain.Entities;
using SIMS.Persistence.Common;
using SIMS.Persistence.Identity;

namespace SIMS.Persistence.Notifications;

public sealed class AccountNotificationService(
    ApplicationDbContext db,
    UserManager<AppUser> users,
    IAccountManagement accounts,
    IEmailSender emailSender,
    IAccountEmailTemplateRenderer renderer,
    IOptions<EmailOptions> optionsAccessor,
    IOptions<DataProtectionTokenProviderOptions> setupTokens,
    IOptions<PasswordRecoveryTokenProviderOptions> resetTokens,
    ILogger<AccountNotificationService> logger) : IAccountNotificationService
{
    private static readonly JsonSerializerOptions AuditJsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly EmailOptions _options = optionsAccessor.Value;

    public async Task<EmailDispatchResult> SendApprovalActivationEmailAsync(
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
        CancellationToken ct = default)
    {
        var relativeLink = BuildRelativeLink("/Account/SetPassword", userId, encodedToken);
        var idempotencyKey = $"access-approve:{accessRequestId}";

        if (await HasSentIdempotencyAsync(idempotencyKey, ct))
        {
            return new(
                EmailDispatchOutcome.DuplicateSuppressed,
                "Email kích hoạt cho yêu cầu này đã được gửi trước đó; đã chặn gửi trùng.",
                FallbackRelativeLink: relativeLink);
        }

        var origin = ResolvePublicOrigin(publicOrigin);
        if (string.IsNullOrEmpty(origin))
        {
            var missingOriginFail = await RecordFailureWithoutSendAsync(
                EmailNotificationKind.AccountApprovalAndActivation,
                recipientEmail,
                "[SIMS] Phê duyệt yêu cầu & kích hoạt tài khoản của bạn",
                "MISSING_PUBLIC_URL",
                "Chưa xác định được URL gốc công khai (Email:PublicBaseUrl) để tạo liên kết kích hoạt.",
                userId,
                accessRequestId,
                null,
                actorId,
                actorDisplay,
                ct);
            return new(
                EmailDispatchOutcome.Failed,
                "Tài khoản đã được phê duyệt, nhưng chưa thể gửi email do thiếu URL gốc hệ thống. Hãy cấp liên kết thủ công.",
                missingOriginFail,
                relativeLink);
        }

        var message = renderer.RenderApprovalAndActivation(new AccountActivationEmailModel(
            fullName,
            recipientEmail,
            role,
            academicCode,
            departmentName,
            origin + relativeLink,
            (int)setupTokens.Value.TokenLifespan.TotalMinutes,
            IsResend: false));

        return await DispatchAndRecordAsync(
            EmailNotificationKind.AccountApprovalAndActivation,
            message,
            idempotencyKey,
            userId,
            accessRequestId,
            null,
            actorId,
            actorDisplay,
            relativeLink,
            "Đã gửi email phê duyệt và liên kết kích hoạt tài khoản.",
            "Tài khoản đã được phê duyệt, nhưng gửi email kích hoạt thất bại. Bạn vẫn có thể gửi lại hoặc cấp liên kết thủ công.",
            ct);
    }

    public async Task<EmailDispatchResult> SendAccountRejectedEmailAsync(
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
        CancellationToken ct = default)
    {
        var idempotencyKey = $"access-reject:{accessRequestId}";
        await using var lease = await NotificationDispatchLock.TryAcquireAsync(db, idempotencyKey, ct);
        if (lease == null)
            return new(EmailDispatchOutcome.DuplicateSuppressed, "Một lượt gửi thông báo cho yêu cầu này đang được xử lý. Hãy tải lại lịch sử gửi.");
        // Earlier successful manual retries have no idempotency key.
        if (await db.EmailDeliveries.AsNoTracking().AnyAsync(e => !e.IsDeleted &&
                e.AccessRequestId == accessRequestId && e.NotificationKind == EmailNotificationKind.AccountRequestRejected &&
                e.Status == EmailDeliveryStatus.Sent, ct))
        {
            return new(
                EmailDispatchOutcome.DuplicateSuppressed,
                "Thông báo từ chối cho yêu cầu này đã được gửi trước đó.");
        }

        if (isManualRetry)
        {
            var throttle = await CheckResendThrottleAsync(
                recipientEmail.Trim().ToUpperInvariant(),
                null,
                new[] { EmailNotificationKind.AccountRequestRejected },
                "thông báo từ chối",
                ct);
            if (throttle != null)
                return throttle;
        }

        var origin = ResolvePublicOrigin(publicOrigin);
        if (string.IsNullOrEmpty(origin))
        {
            var failure = await RecordFailureWithoutSendAsync(EmailNotificationKind.AccountRequestRejected,
                recipientEmail, "[SIMS] Kết quả xét duyệt yêu cầu tài khoản", "MISSING_PUBLIC_URL",
                "Chưa cấu hình URL gốc công khai hợp lệ (Email:PublicBaseUrl).", null, accessRequestId,
                null, actorId, actorDisplay, ct);
            return new(EmailDispatchOutcome.Failed, "Đã từ chối yêu cầu. Hãy kiểm tra URL gốc hệ thống và gửi lại thông báo.", failure);
        }
        var requestUrl = origin + "/Account/RequestAccess";
        var message = renderer.RenderAccountRequestRejected(new AccountRejectedEmailModel(
            fullName,
            recipientEmail,
            role,
            academicCode,
            rejectionReason,
            requestUrl));

        return await DispatchAndRecordAsync(
            EmailNotificationKind.AccountRequestRejected,
            message,
            idempotencyKey,
            null,
            accessRequestId,
            null,
            actorId,
            actorDisplay,
            null,
            "Đã gửi email thông báo kết quả xét duyệt.",
            "Đã từ chối yêu cầu trong hệ thống, nhưng gửi email thông báo thất bại.",
            ct);
    }

    public async Task<EmailDispatchResult> SendPasswordResetEmailAsync(
        string actorId,
        string actorDisplay,
        Guid? passwordResetRequestId,
        string userId,
        string encodedToken,
        string recipientEmail,
        string fullName,
        string publicOrigin,
        CancellationToken ct = default)
    {
        var relativeLink = BuildRelativeLink("/Account/ResetPassword", userId, encodedToken);
        var idempotencyKey = passwordResetRequestId.HasValue ? $"pwd-reset-approve:{passwordResetRequestId.Value}" : null;

        if (idempotencyKey != null && await HasSentIdempotencyAsync(idempotencyKey, ct))
        {
            return new(
                EmailDispatchOutcome.DuplicateSuppressed,
                "Email đặt lại mật khẩu cho yêu cầu này đã được gửi trước đó.",
                FallbackRelativeLink: relativeLink);
        }

        var origin = ResolvePublicOrigin(publicOrigin);
        if (string.IsNullOrEmpty(origin))
        {
            var failSummary = await RecordFailureWithoutSendAsync(
                EmailNotificationKind.PasswordResetLink,
                recipientEmail,
                "[SIMS] Liên kết đặt lại mật khẩu dùng một lần",
                "MISSING_PUBLIC_URL",
                "Chưa xác định được URL gốc công khai (Email:PublicBaseUrl) để tạo liên kết đặt lại mật khẩu.",
                userId,
                null,
                passwordResetRequestId,
                actorId,
                actorDisplay,
                ct);
            return new(
                EmailDispatchOutcome.Failed,
                "Đã cấp liên kết đặt lại mật khẩu, nhưng chưa thể gửi email do thiếu URL gốc hệ thống. Hãy sao chép liên kết thủ công bên dưới.",
                failSummary,
                relativeLink);
        }

        var message = renderer.RenderPasswordResetLink(new PasswordResetEmailModel(
            fullName,
            recipientEmail,
            origin + relativeLink,
            (int)resetTokens.Value.TokenLifespan.TotalMinutes));

        return await DispatchAndRecordAsync(
            EmailNotificationKind.PasswordResetLink,
            message,
            idempotencyKey,
            userId,
            null,
            passwordResetRequestId,
            actorId,
            actorDisplay,
            relativeLink,
            "Đã gửi email kèm liên kết đặt lại mật khẩu dùng một lần.",
            "Đã cấp liên kết đặt lại mật khẩu, nhưng gửi email thất bại. Vui lòng sử dụng liên kết bàn giao thủ công bên dưới.",
            ct);
    }

    public async Task<EmailDispatchResult> ResendActivationEmailAsync(
        string actorId,
        string targetUserId,
        Guid? accessRequestId,
        string publicOrigin,
        CancellationToken ct = default)
    {
        var admin = await RequireAdminAsync(actorId, ct);
        if (admin == null)
            return new(EmailDispatchOutcome.InvalidState, "Không có quyền quản trị tài khoản.");

        var user = await users.FindByIdAsync(targetUserId);
        if (user == null || !user.IsActive || string.IsNullOrWhiteSpace(user.Email) ||
            await users.HasPasswordAsync(user) || await users.IsInRoleAsync(user, "Administrator"))
        {
            return new(
                EmailDispatchOutcome.InvalidState,
                "Chỉ có thể gửi lại email kích hoạt cho tài khoản thường đang hoạt động và chưa thiết lập mật khẩu.");
        }

        AccountAccessRequest? linkedRequest = null;
        if (accessRequestId.HasValue)
        {
            linkedRequest = await db.AccountAccessRequests.AsNoTracking()
                .Include(r => r.Department)
                .SingleOrDefaultAsync(r => r.Id == accessRequestId.Value && !r.IsDeleted, ct);
            if (linkedRequest == null || linkedRequest.CreatedUserId != user.Id)
                return new(EmailDispatchOutcome.InvalidState, "Yêu cầu không khớp với tài khoản đích.");
        }
        else
        {
            linkedRequest = await db.AccountAccessRequests.AsNoTracking()
                .Include(r => r.Department)
                .Where(r => !r.IsDeleted && r.CreatedUserId == user.Id)
                .OrderByDescending(r => r.CreatedAt)
                .FirstOrDefaultAsync(ct);
        }

        var normalizedEmail = (user.NormalizedEmail ?? user.Email.Trim().ToUpperInvariant());
        await using var lease = await NotificationDispatchLock.TryAcquireAsync(db, $"activation:{user.Id}", ct);
        if (lease == null)
            return new(EmailDispatchOutcome.CooldownActive, "Email kích hoạt đang được xử lý. Vui lòng tải lại lịch sử gửi.");
        var throttle = await CheckResendThrottleAsync(
            normalizedEmail,
            user.Id,
            new[] { EmailNotificationKind.AccountApprovalAndActivation, EmailNotificationKind.ActivationResend },
            "email kích hoạt",
            ct);
        if (throttle != null)
            return throttle;

        // Mint fresh setup token (rotates SecurityStamp so expired or prior emailed tokens are invalidated).
        var setup = await accounts.IssueSetupAsync(admin.Id, user.Id, user.ConcurrencyStamp ?? "", ct);
        if (setup == null)
        {
            return new(
                EmailDispatchOutcome.InvalidState,
                "Không thể cấp lại mã kích hoạt mới; kiểm tra trạng thái tài khoản và tải lại trang.");
        }

        var roles = await users.GetRolesAsync(user);
        var role = roles.FirstOrDefault(r => r is "Student" or "Faculty") ?? linkedRequest?.RequestedRole ?? "Student";
        var (academicCode, deptName) = await ResolveAcademicContextAsync(user.Id, role, linkedRequest, ct);
        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        if (string.IsNullOrEmpty(fullName))
            fullName = linkedRequest?.FullName ?? user.Email;

        var relativeLink = BuildRelativeLink("/Account/SetPassword", setup.UserId, setup.Token);
        var origin = ResolvePublicOrigin(publicOrigin);
        if (string.IsNullOrEmpty(origin))
        {
            var failure = await RecordFailureWithoutSendAsync(EmailNotificationKind.ActivationResend,
                user.Email, "[SIMS] Cấp lại liên kết kích hoạt", "MISSING_PUBLIC_URL",
                "Chưa cấu hình URL gốc công khai hợp lệ (Email:PublicBaseUrl).", user.Id, linkedRequest?.Id,
                null, admin.Id, FormatActor(admin), ct);
            return new(EmailDispatchOutcome.Failed, "Chưa thể gửi email. Hãy sao chép liên kết kích hoạt để bàn giao riêng.", failure, relativeLink);
        }
        var message = renderer.RenderActivationResend(new AccountActivationEmailModel(
            fullName,
            user.Email,
            role,
            academicCode,
            deptName,
            origin + relativeLink,
            (int)setupTokens.Value.TokenLifespan.TotalMinutes,
            IsResend: true));

        return await DispatchAndRecordAsync(
            EmailNotificationKind.ActivationResend,
            message,
            idempotencyKey: null,
            user.Id,
            linkedRequest?.Id,
            null,
            admin.Id,
            FormatActor(admin),
            relativeLink,
            $"Đã gửi lại email kích hoạt mới tới {user.Email} (liên kết cũ đã hết hiệu lực).",
            "Đã tạo liên kết kích hoạt mới nhưng gửi email thất bại. Tài khoản vẫn an toàn; bạn có thể sao chép liên kết thủ công bên dưới.",
            ct);
    }

    public async Task<IReadOnlyList<EmailDeliverySummary>> GetForAccessRequestAsync(
        Guid accessRequestId,
        string? createdUserId,
        CancellationToken ct = default)
        => await db.EmailDeliveries.AsNoTracking()
            .Where(e => !e.IsDeleted &&
                        (e.AccessRequestId == accessRequestId ||
                         (createdUserId != null && e.TargetUserId == createdUserId &&
                          (e.NotificationKind == EmailNotificationKind.AccountApprovalAndActivation ||
                           e.NotificationKind == EmailNotificationKind.ActivationResend))))
            .OrderByDescending(e => e.CreatedAt)
            .Take(20)
            .Select(e => new EmailDeliverySummary(
                e.Id,
                e.NotificationKind,
                e.Status,
                e.RecipientEmail,
                e.Subject,
                e.Provider,
                e.FailureCode,
                e.FailureReason,
                e.AttemptNumber,
                e.TriggeredByDisplay,
                e.CreatedAt,
                e.SentAt))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EmailDeliverySummary>> GetForPasswordRequestAsync(
        Guid passwordResetRequestId,
        string? matchedUserId,
        CancellationToken ct = default)
        => await db.EmailDeliveries.AsNoTracking()
            .Where(e => !e.IsDeleted && e.PasswordResetRequestId == passwordResetRequestId)
            .OrderByDescending(e => e.CreatedAt)
            .Take(20)
            .Select(e => new EmailDeliverySummary(
                e.Id,
                e.NotificationKind,
                e.Status,
                e.RecipientEmail,
                e.Subject,
                e.Provider,
                e.FailureCode,
                e.FailureReason,
                e.AttemptNumber,
                e.TriggeredByDisplay,
                e.CreatedAt,
                e.SentAt))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EmailDeliverySummary>> GetForUserAsync(string userId, CancellationToken ct = default)
        => await db.EmailDeliveries.AsNoTracking()
            .Where(e => !e.IsDeleted && e.TargetUserId == userId)
            .OrderByDescending(e => e.CreatedAt)
            .Take(20)
            .Select(e => new EmailDeliverySummary(
                e.Id,
                e.NotificationKind,
                e.Status,
                e.RecipientEmail,
                e.Subject,
                e.Provider,
                e.FailureCode,
                e.FailureReason,
                e.AttemptNumber,
                e.TriggeredByDisplay,
                e.CreatedAt,
                e.SentAt))
            .ToListAsync(ct);

    private async Task<EmailDispatchResult?> CheckResendThrottleAsync(
        string normalizedEmail,
        string? userId,
        EmailNotificationKind[] kinds,
        string label,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var windowStart = now.AddHours(-1);

        var recent = await db.EmailDeliveries.AsNoTracking()
            .Where(e => !e.IsDeleted &&
                        e.CreatedAt >= windowStart &&
                        kinds.Contains(e.NotificationKind) &&
                        (e.NormalizedRecipientEmail == normalizedEmail || (userId != null && e.TargetUserId == userId)))
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(ct);

        var maxPerHour = Math.Clamp(_options.MaxResendsPerHour, 1, 50);
        var sentInHour = recent.Count(e => e.Status == EmailDeliveryStatus.Sent);
        if (sentInHour >= maxPerHour)
        {
            return new(
                EmailDispatchOutcome.RateLimitExceeded,
                $"Đã đạt giới hạn gửi {label} ({maxPerHour} lần trong 1 giờ) cho địa chỉ này. Vui lòng sử dụng liên kết thủ công nếu cần hỗ trợ ngay.");
        }

        if (recent.Count >= Math.Max(maxPerHour * 3, 15))
        {
            return new(
                EmailDispatchOutcome.RateLimitExceeded,
                $"Quá nhiều lần thử gửi {label} trong giờ vừa qua. Vui lòng kiểm tra cấu hình SMTP hoặc thử lại sau.");
        }

        var cooldown = Math.Clamp(_options.CooldownSeconds, 0, 3600);
        if (cooldown > 0)
        {
            var lastSent = recent.FirstOrDefault(e => e.Status == EmailDeliveryStatus.Sent);
            if (lastSent != null)
            {
                var lastTime = lastSent.SentAt ?? lastSent.CreatedAt;
                var elapsed = (now - lastTime).TotalSeconds;
                if (elapsed < cooldown)
                {
                    var waitSeconds = Math.Max(1, (int)Math.Ceiling(cooldown - elapsed));
                    return new(
                        EmailDispatchOutcome.CooldownActive,
                        $"Vui lòng chờ {waitSeconds} giây trước khi gửi lại {label} để tránh gửi email trùng lặp.",
                        RetryAfterSeconds: waitSeconds);
                }
            }
        }

        return null;
    }

    private async Task<bool> HasSentIdempotencyAsync(string idempotencyKey, CancellationToken ct)
        => await db.EmailDeliveries.AsNoTracking()
            .AnyAsync(e => !e.IsDeleted && e.Status == EmailDeliveryStatus.Sent && e.IdempotencyKey == idempotencyKey, ct);

    private async Task<EmailDispatchResult> DispatchAndRecordAsync(
        EmailNotificationKind kind,
        EmailMessage message,
        string? idempotencyKey,
        string? targetUserId,
        Guid? accessRequestId,
        Guid? passwordResetRequestId,
        string? actorId,
        string? actorDisplay,
        string? fallbackRelativeLink,
        string successMessage,
        string failureMessage,
        CancellationToken ct)
    {
        EmailSendResult sendResult;
        try
        {
            sendResult = await emailSender.SendAsync(message, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning("Email sender threw unexpected exception {ErrorType} during {Kind}.", ex.GetType().Name, kind);
            sendResult = EmailSendResult.Failed(emailSender.ProviderName, "UNEXPECTED_EMAIL_ERROR", "Lỗi nội bộ khi gửi email thông báo.");
        }

        var now = DateTime.UtcNow;
        var priorAttempts = await CountAttemptsAsync(kind, targetUserId, accessRequestId, passwordResetRequestId, ct);
        var attemptNumber = priorAttempts + 1;
        var recipient = message.ToEmail.Trim();

        var entry = new EmailDeliveryLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            UpdatedAt = now,
            IsDeleted = false,
            NotificationKind = kind,
            Status = sendResult.Succeeded ? EmailDeliveryStatus.Sent : EmailDeliveryStatus.Failed,
            RecipientEmail = Truncate(recipient, 254)!,
            NormalizedRecipientEmail = Truncate(recipient.ToUpperInvariant(), 254)!,
            Subject = Truncate(message.Subject, 256)!,
            Provider = Truncate(sendResult.Provider, 64)!,
            ExternalMessageId = Truncate(sendResult.ExternalMessageId, 256),
            FailureCode = Truncate(sendResult.ErrorCode, 64),
            FailureReason = Truncate(sendResult.ErrorSummary, 500),
            TargetUserId = targetUserId,
            AccessRequestId = accessRequestId,
            PasswordResetRequestId = passwordResetRequestId,
            TriggeredByUserId = actorId,
            TriggeredByDisplay = Truncate(actorDisplay, 256),
            AttemptNumber = attemptNumber,
            IdempotencyKey = sendResult.Succeeded ? Truncate(idempotencyKey, 128) : null,
            SentAt = sendResult.Succeeded ? now : null
        };

        db.EmailDeliveries.Add(entry);
        AppendWorkflowEventsAndAudit(entry, sendResult.Succeeded, actorId, actorDisplay, now);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            db.ChangeTracker.Clear();
            if (idempotencyKey != null && ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                var recorded = await db.EmailDeliveries.AsNoTracking().SingleOrDefaultAsync(e =>
                    !e.IsDeleted && e.Status == EmailDeliveryStatus.Sent && e.IdempotencyKey == idempotencyKey, ct);
                if (recorded != null)
                    return new(EmailDispatchOutcome.DuplicateSuppressed, "Lịch sử đã ghi nhận lượt gửi này.", MapSummary(recorded), fallbackRelativeLink);
            }

            logger.LogError("Could not save delivery history for {Kind}. Transport accepted: {Accepted}.", kind, sendResult.Succeeded);
            var transportStatus = sendResult.Succeeded ? "Kênh gửi đã tiếp nhận email." : "Kênh gửi báo lỗi.";
            return new(EmailDispatchOutcome.Failed,
                $"{transportStatus} Không thể lưu lịch sử gửi. Hãy kiểm tra trước khi gửi lại.",
                FallbackRelativeLink: fallbackRelativeLink);
        }

        var summary = MapSummary(entry);
        return sendResult.Succeeded
            ? new(EmailDispatchOutcome.Sent, successMessage, summary, fallbackRelativeLink)
            : new(EmailDispatchOutcome.Failed, $"{failureMessage} ({sendResult.ErrorSummary})", summary, fallbackRelativeLink);
    }

    private async Task<EmailDeliverySummary> RecordFailureWithoutSendAsync(
        EmailNotificationKind kind,
        string recipientEmail,
        string subject,
        string failureCode,
        string failureReason,
        string? targetUserId,
        Guid? accessRequestId,
        Guid? passwordResetRequestId,
        string? actorId,
        string? actorDisplay,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var priorAttempts = await CountAttemptsAsync(kind, targetUserId, accessRequestId, passwordResetRequestId, ct);
        var recipient = recipientEmail.Trim();

        var entry = new EmailDeliveryLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            UpdatedAt = now,
            IsDeleted = false,
            NotificationKind = kind,
            Status = EmailDeliveryStatus.Failed,
            RecipientEmail = Truncate(recipient, 254)!,
            NormalizedRecipientEmail = Truncate(recipient.ToUpperInvariant(), 254)!,
            Subject = Truncate(subject, 256)!,
            Provider = Truncate(emailSender.ProviderName, 64)!,
            FailureCode = Truncate(failureCode, 64),
            FailureReason = Truncate(failureReason, 500),
            TargetUserId = targetUserId,
            AccessRequestId = accessRequestId,
            PasswordResetRequestId = passwordResetRequestId,
            TriggeredByUserId = actorId,
            TriggeredByDisplay = Truncate(actorDisplay, 256),
            AttemptNumber = priorAttempts + 1,
            IdempotencyKey = null,
            SentAt = null
        };

        db.EmailDeliveries.Add(entry);
        AppendWorkflowEventsAndAudit(entry, succeeded: false, actorId, actorDisplay, now);
        await db.SaveChangesAsync(ct);
        return MapSummary(entry);
    }

    private void AppendWorkflowEventsAndAudit(
        EmailDeliveryLog entry,
        bool succeeded,
        string? actorId,
        string? actorDisplay,
        DateTime now)
    {
        var actionLabel = entry.NotificationKind switch
        {
            EmailNotificationKind.AccountApprovalAndActivation => "gửi email phê duyệt & kích hoạt",
            EmailNotificationKind.ActivationResend => "gửi lại email kích hoạt",
            EmailNotificationKind.AccountRequestRejected => "gửi email thông báo từ chối",
            EmailNotificationKind.PasswordResetLink => "gửi email đặt lại mật khẩu",
            _ => "gửi email"
        };

        var eventSummary = succeeded
            ? $"Đã {actionLabel} (lần {entry.AttemptNumber})"
            : $"Không thể {actionLabel} (lần {entry.AttemptNumber})";

        var eventDetail = succeeded
            ? $"Người nhận: {entry.RecipientEmail} · Kênh: {entry.Provider}"
            : $"Người nhận: {entry.RecipientEmail} · Lý do: {entry.FailureReason ?? entry.FailureCode}";

        if (entry.AccessRequestId.HasValue)
        {
            db.AccountAccessRequestEvents.Add(new AccountAccessRequestEvent
            {
                Id = Guid.NewGuid(),
                RequestId = entry.AccessRequestId.Value,
                CreatedAt = now,
                IsDeleted = false,
                EventType = succeeded ? "EmailSent" : "EmailFailed",
                ActorUserId = actorId,
                ActorDisplay = actorDisplay,
                Summary = Truncate(eventSummary, 256)!,
                Detail = Truncate(eventDetail, 1000),
                OccurredAt = now
            });
        }

        if (entry.PasswordResetRequestId.HasValue)
        {
            db.PasswordResetRequestEvents.Add(new PasswordResetRequestEvent
            {
                Id = Guid.NewGuid(),
                RequestId = entry.PasswordResetRequestId.Value,
                CreatedAt = now,
                IsDeleted = false,
                EventType = succeeded ? "EmailSent" : "EmailFailed",
                ActorUserId = actorId,
                ActorDisplay = actorDisplay,
                Summary = Truncate(eventSummary, 256)!,
                Detail = Truncate(eventDetail, 1000),
                OccurredAt = now
            });
        }

        if (!string.IsNullOrWhiteSpace(actorId))
        {
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CreatedAt = now,
                IsDeleted = false,
                UserId = actorId,
                Action = succeeded ? "SendAccountNotificationEmail" : "SendAccountNotificationEmailFailed",
                EntityName = entry.AccessRequestId.HasValue
                    ? "AccountAccessRequest"
                    : entry.PasswordResetRequestId.HasValue
                        ? "PasswordResetRequest"
                        : "AppUser",
                EntityId = entry.AccessRequestId?.ToString() ?? entry.PasswordResetRequestId?.ToString() ?? entry.TargetUserId ?? entry.Id.ToString(),
                Changes = JsonSerializer.Serialize(new
                {
                    NotificationKind = entry.NotificationKind.ToString(),
                    Status = entry.Status.ToString(),
                    entry.RecipientEmail,
                    entry.Provider,
                    entry.AttemptNumber,
                    entry.FailureCode,
                    entry.FailureReason
                }, AuditJsonOptions)
            });
        }
    }

    private async Task<int> CountAttemptsAsync(
        EmailNotificationKind kind,
        string? targetUserId,
        Guid? accessRequestId,
        Guid? passwordResetRequestId,
        CancellationToken ct)
    {
        if (accessRequestId.HasValue)
            return await db.EmailDeliveries.AsNoTracking().CountAsync(e => !e.IsDeleted && e.AccessRequestId == accessRequestId.Value && e.NotificationKind == kind, ct);
        if (passwordResetRequestId.HasValue)
            return await db.EmailDeliveries.AsNoTracking().CountAsync(e => !e.IsDeleted && e.PasswordResetRequestId == passwordResetRequestId.Value && e.NotificationKind == kind, ct);
        if (!string.IsNullOrEmpty(targetUserId))
            return await db.EmailDeliveries.AsNoTracking().CountAsync(e => !e.IsDeleted && e.TargetUserId == targetUserId && e.NotificationKind == kind, ct);
        return 0;
    }

    private async Task<(string AcademicCode, string? DepartmentName)> ResolveAcademicContextAsync(
        string userId,
        string role,
        AccountAccessRequest? linkedRequest,
        CancellationToken ct)
    {
        if (role == "Faculty")
        {
            var fac = await db.Faculties.AsNoTracking().Include(f => f.Department)
                .Where(f => f.UserId == userId && !f.IsDeleted)
                .Select(f => new { f.FacultyId, Dept = f.Department != null ? f.Department.Code + " · " + f.Department.Name : null })
                .FirstOrDefaultAsync(ct);
            if (fac != null)
                return (fac.FacultyId, fac.Dept);
        }
        else
        {
            var stu = await db.Students.AsNoTracking().Include(s => s.Department)
                .Where(s => s.UserId == userId && !s.IsDeleted)
                .Select(s => new { s.StudentId, Dept = s.Department != null ? s.Department.Code + " · " + s.Department.Name : null })
                .FirstOrDefaultAsync(ct);
            if (stu != null)
                return (stu.StudentId, stu.Dept);
        }

        if (linkedRequest != null)
        {
            var dept = linkedRequest.Department != null ? $"{linkedRequest.Department.Code} · {linkedRequest.Department.Name}" : null;
            return (linkedRequest.AcademicCode, dept);
        }

        return ("Chưa gán mã", null);
    }

    private async Task<AppUser?> RequireAdminAsync(string actor, CancellationToken ct)
    {
        var isAuthorizedAdmin = await db.Users.AsNoTracking().AnyAsync(
            u => u.Id == actor && u.IsActive &&
                 db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Administrator")),
            ct);
        return isAuthorizedAdmin ? await users.FindByIdAsync(actor) : null;
    }

    private static string ResolvePublicOrigin(string? runtimeOrigin)
    {
        if (!Uri.TryCreate(runtimeOrigin, UriKind.Absolute, out var uri) ||
            uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
            (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)))
            return "";
        return uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
    }

    private static string BuildRelativeLink(string route, string userId, string encodedToken)
        => $"{route}#userId={Uri.EscapeDataString(userId)}&token={Uri.EscapeDataString(encodedToken)}";

    private static string FormatActor(AppUser user)
    {
        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrEmpty(fullName)
            ? (user.Email ?? user.Id)
            : $"{fullName} ({user.Email ?? user.Id})";
    }

    private static EmailDeliverySummary MapSummary(EmailDeliveryLog e) => new(
        e.Id,
        e.NotificationKind,
        e.Status,
        e.RecipientEmail,
        e.Subject,
        e.Provider,
        e.FailureCode,
        e.FailureReason,
        e.AttemptNumber,
        e.TriggeredByDisplay,
        e.CreatedAt,
        e.SentAt);

    private static string? Truncate(string? value, int max)
        => string.IsNullOrEmpty(value) || value.Length <= max ? value : value[..max];
}
