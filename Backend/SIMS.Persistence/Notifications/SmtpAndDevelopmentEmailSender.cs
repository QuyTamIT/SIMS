using System.IO;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SIMS.Application.Notifications;

namespace SIMS.Persistence.Notifications;

public sealed class SmtpAndDevelopmentEmailSender(
    IOptions<EmailOptions> optionsAccessor,
    ILogger<SmtpAndDevelopmentEmailSender> logger,
    IHostEnvironment? environment = null) : IEmailSender
{
    private readonly EmailOptions _options = optionsAccessor.Value;

    public string ProviderName => string.IsNullOrWhiteSpace(_options.Provider) ? "Disabled" : _options.Provider.Trim();

    public async Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var provider = ProviderName;

        if (provider.Equals("Disabled", StringComparison.OrdinalIgnoreCase))
        {
            return EmailSendResult.Failed(
                "Disabled",
                "EMAIL_DISABLED",
                "Dịch vụ gửi email đang ở trạng thái tắt trong cấu hình hệ thống.");
        }

        var isMock = provider.Equals("Mock", StringComparison.OrdinalIgnoreCase);
        var isPickup = provider.Equals("DevelopmentPickup", StringComparison.OrdinalIgnoreCase);
        var isSmtp = provider.Equals("Smtp", StringComparison.OrdinalIgnoreCase);

        if (!isMock && !isPickup && !isSmtp)
        {
            return EmailSendResult.Failed(
                provider,
                "UNSUPPORTED_PROVIDER",
                "Cấu hình Email:Provider không hợp lệ.");
        }

        if ((isMock || isPickup) && environment?.IsDevelopment() != true)
        {
            return EmailSendResult.Failed(
                provider,
                "UNSAFE_PROVIDER_IN_PRODUCTION",
                "Chế độ gửi email thử nghiệm cục bộ không được phép chạy ngoài môi trường Development.");
        }

        if (ContainsHeaderBreak(message.ToEmail) || ContainsHeaderBreak(message.ToName) || ContainsHeaderBreak(message.Subject) ||
            ContainsHeaderBreak(_options.FromEmail) || ContainsHeaderBreak(_options.FromName))
        {
            return EmailSendResult.Failed(
                provider,
                "INVALID_EMAIL_HEADER",
                "Thông tin tiêu đề hoặc địa chỉ email chứa ký tự điều khiển không hợp lệ.");
        }

        var trimmedTo = message.ToEmail?.Trim() ?? "";
        if (trimmedTo.Length is < 3 or > 254 || !MailAddress.TryCreate(trimmedTo, out var toAddress))
        {
            return EmailSendResult.Failed(
                provider,
                "INVALID_RECIPIENT",
                "Địa chỉ email người nhận không đúng định dạng.");
        }

        var trimmedFrom = _options.FromEmail?.Trim() ?? "";
        if (trimmedFrom.Length is < 3 or > 254 || !MailAddress.TryCreate(trimmedFrom, out var fromAddress))
        {
            return EmailSendResult.Failed(
                provider,
                "INVALID_SENDER",
                "Chưa cấu hình địa chỉ Email:FromEmail hợp lệ.");
        }

        var externalMessageId = $"<{Guid.NewGuid():N}@{SanitizeDomain(fromAddress.Host)}>";

        if (isMock)
        {
            logger.LogInformation("Notification email recorded in Development Mock mode via {Provider}.", "Mock");
            return EmailSendResult.Sent("Mock", externalMessageId);
        }

        using var mail = BuildMailMessage(fromAddress, toAddress, message, externalMessageId);

        if (isPickup)
        {
            try
            {
                var pickupDir = ResolvePickupDirectory(_options.PickupDirectory, environment!.ContentRootPath);
                Directory.CreateDirectory(pickupDir);
                using var pickupClient = new SmtpClient
                {
                    DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                    PickupDirectoryLocation = pickupDir
                };
                pickupClient.Send(mail);
                logger.LogInformation("Notification email written cleanly in DevelopmentPickup mode.");
                return EmailSendResult.Sent("DevelopmentPickup", externalMessageId);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SmtpException)
            {
                logger.LogWarning("DevelopmentPickup delivery failed with error type {ErrorType}.", ex.GetType().Name);
                return EmailSendResult.Failed(
                    "DevelopmentPickup",
                    "PICKUP_WRITE_FAILED",
                    "Không thể ghi tệp email thử nghiệm vào thư mục DevelopmentPickup.");
            }
        }

        var host = _options.Smtp.Host?.Trim() ?? "";
        var port = _options.Smtp.Port;
        if (string.IsNullOrEmpty(host) || port is < 1 or > 65535)
        {
            return EmailSendResult.Failed(
                "Smtp",
                "SMTP_NOT_CONFIGURED",
                "Chưa cấu hình máy chủ SMTP (Email:Smtp:Host và Email:Smtp:Port).");
        }

        try
        {
            var timeoutSeconds = Math.Clamp(_options.Smtp.TimeoutSeconds, 3, 60);
            using var smtp = new SmtpClient(host, port)
            {
                DeliveryMethod = SmtpDeliveryMethod.Network,
                EnableSsl = _options.Smtp.UseStartTls,
                Timeout = timeoutSeconds * 1000
            };

            if (!string.IsNullOrWhiteSpace(_options.Smtp.Username))
            {
                smtp.UseDefaultCredentials = false;
                smtp.Credentials = new NetworkCredential(_options.Smtp.Username.Trim(), _options.Smtp.Password ?? "");
            }

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
            await smtp.SendMailAsync(mail, timeoutCts.Token);

            logger.LogInformation("Notification email delivered via SMTP.");
            return EmailSendResult.Sent("Smtp", externalMessageId);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("SMTP delivery timed out.");
            return EmailSendResult.Failed("Smtp", "SMTP_TIMEOUT", "Quá thời gian chờ phản hồi từ máy chủ SMTP.");
        }
        catch (SmtpException ex)
        {
            logger.LogWarning("SMTP delivery rejected with status {StatusCode}.", ex.StatusCode);
            return EmailSendResult.Failed(
                "Smtp",
                $"SMTP_{ex.StatusCode}",
                $"Máy chủ SMTP từ chối hoặc gặp lỗi kết nối ({ex.StatusCode}).");
        }
        catch (Exception ex) when (ex is SocketException or IOException or InvalidOperationException)
        {
            logger.LogWarning("SMTP transport error {ErrorType}.", ex.GetType().Name);
            return EmailSendResult.Failed(
                "Smtp",
                "SMTP_TRANSPORT_ERROR",
                "Không thể thiết lập kết nối mạng tới máy chủ SMTP.");
        }
    }

    private MailMessage BuildMailMessage(MailAddress fromAddress, MailAddress toAddress, EmailMessage message, string externalMessageId)
    {
        var senderDisplay = SanitizeSingleLine(_options.FromName);
        var toDisplay = SanitizeSingleLine(message.ToName);
        var mail = new MailMessage
        {
            From = new MailAddress(fromAddress.Address, senderDisplay, Encoding.UTF8),
            Subject = SanitizeSingleLine(message.Subject),
            SubjectEncoding = Encoding.UTF8,
            HeadersEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8
        };

        mail.To.Add(new MailAddress(toAddress.Address, toDisplay, Encoding.UTF8));

        if (!string.IsNullOrWhiteSpace(_options.ReplyToEmail) &&
            !ContainsHeaderBreak(_options.ReplyToEmail) &&
            MailAddress.TryCreate(_options.ReplyToEmail.Trim(), out var replyAddress))
        {
            mail.ReplyToList.Add(replyAddress);
        }

        mail.Headers["Message-ID"] = externalMessageId;
        mail.Headers["X-SIMS-Notification"] = "Account";

        var plainView = AlternateView.CreateAlternateViewFromString(
            message.TextBody ?? "",
            Encoding.UTF8,
            MediaTypeNames.Text.Plain);
        plainView.TransferEncoding = TransferEncoding.Base64;
        mail.AlternateViews.Add(plainView);

        var htmlView = AlternateView.CreateAlternateViewFromString(
            message.HtmlBody ?? "",
            Encoding.UTF8,
            MediaTypeNames.Text.Html);
        htmlView.TransferEncoding = TransferEncoding.Base64;
        mail.AlternateViews.Add(htmlView);

        return mail;
    }

    private static string ResolvePickupDirectory(string configured, string contentRootPath)
    {
        var raw = string.IsNullOrWhiteSpace(configured) ? ".artifacts/dev-emails" : configured.Trim();
        if (Path.IsPathRooted(raw))
            return Path.GetFullPath(raw);

        var rootDir = contentRootPath;
        if (raw.StartsWith(".artifacts", StringComparison.OrdinalIgnoreCase))
        {
            var solutionParent = Directory.GetParent(contentRootPath)?.Parent;
            if (solutionParent != null)
                rootDir = solutionParent.FullName;
        }

        return Path.GetFullPath(Path.Combine(rootDir, raw));
    }

    private static bool ContainsHeaderBreak(string? value)
        => !string.IsNullOrEmpty(value) && (value.Contains('\r') || value.Contains('\n'));

    private static string SanitizeSingleLine(string? value)
        => string.IsNullOrEmpty(value)
            ? ""
            : value.Replace('\r', ' ').Replace('\n', ' ').Trim();

    private static string SanitizeDomain(string? host)
        => string.IsNullOrWhiteSpace(host) ? "sims.local" : host.Replace('\r', '.').Replace('\n', '.').Trim();
}
