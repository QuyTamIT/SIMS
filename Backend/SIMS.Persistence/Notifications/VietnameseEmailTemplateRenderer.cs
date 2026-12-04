using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using SIMS.Application.Notifications;

namespace SIMS.Persistence.Notifications;

public sealed class VietnameseEmailTemplateRenderer : IAccountEmailTemplateRenderer
{
    private static readonly HtmlEncoder SafeUtf8HtmlEncoder = HtmlEncoder.Create(UnicodeRanges.All);

    private static string CleanSingleLine(string? value)
        => string.IsNullOrEmpty(value)
            ? ""
            : value.Replace('\r', ' ').Replace('\n', ' ').Trim();

    private static string Encode(string? value)
        => SafeUtf8HtmlEncoder.Encode(CleanSingleLine(value));

    private static string FormatRole(string role) => role switch
    {
        "Student" => "Sinh viên (Student)",
        "Faculty" => "Giảng viên (Faculty)",
        _ => role
    };

    public EmailMessage RenderApprovalAndActivation(AccountActivationEmailModel model)
        => BuildActivationMessage(model);

    public EmailMessage RenderActivationResend(AccountActivationEmailModel model)
        => BuildActivationMessage(model with { IsResend = true });

    private static EmailMessage BuildActivationMessage(AccountActivationEmailModel model)
    {
        var subject = model.IsResend
            ? "[SIMS] Liên kết kích hoạt tài khoản mới (thay thế liên kết cũ)"
            : "[SIMS] Phê duyệt yêu cầu & kích hoạt tài khoản của bạn";

        var heading = model.IsResend
            ? "Liên kết kích hoạt tài khoản mới"
            : "Yêu cầu tài khoản đã được phê duyệt";

        var intro = model.IsResend
            ? "Quản trị viên hệ thống SIMS vừa cấp lại liên kết kích hoạt tài khoản mới cho bạn. Mọi liên kết kích hoạt trước đó (nếu còn) đã tự động hết hiệu lực."
            : "Chúc mừng bạn, yêu cầu cấp tài khoản SIMS của bạn đã được quản trị viên xác minh và phê duyệt thành công.";

        var deptRow = string.IsNullOrWhiteSpace(model.DepartmentName)
            ? ""
            : $"<tr><td style=\"padding:6px 0;color:#525d56;font-size:13px;\">Khoa / đơn vị</td><td style=\"padding:6px 0;color:#131a15;font-size:13px;font-weight:600;text-align:right;\">{Encode(model.DepartmentName)}</td></tr>";

        var detailsTable = $"""
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background:#f5f7f6;border:1px solid #e3e7e4;border-radius:10px;padding:12px 16px;margin:16px 0;">
              <tr>
                <td style="padding:6px 0;color:#525d56;font-size:13px;">Email đăng nhập</td>
                <td style="padding:6px 0;color:#131a15;font-size:13px;font-weight:600;text-align:right;">{Encode(model.Email)}</td>
              </tr>
              <tr>
                <td style="padding:6px 0;color:#525d56;font-size:13px;">Vai trò được cấp</td>
                <td style="padding:6px 0;color:#131a15;font-size:13px;font-weight:600;text-align:right;">{Encode(FormatRole(model.Role))}</td>
              </tr>
              <tr>
                <td style="padding:6px 0;color:#525d56;font-size:13px;">Mã hồ sơ học vụ</td>
                <td style="padding:6px 0;color:#131a15;font-size:13px;font-weight:600;text-align:right;">{Encode(model.AcademicCode)}</td>
              </tr>
              {deptRow}
            </table>
            """;

        var encodedUrl = SafeUtf8HtmlEncoder.Encode(model.ActivationUrl);
        var ctaBlock = $"""
            <p style="margin:20px 0;">
              <a href="{encodedUrl}" style="display:inline-block;background:#155a37;color:#ffffff;text-decoration:none;font-weight:600;font-size:14px;padding:12px 20px;border-radius:10px;">
                Kích hoạt &amp; thiết lập mật khẩu
              </a>
            </p>
            <div style="background:#eef5f0;border:1px solid #cfe3d6;border-radius:10px;padding:12px 14px;margin:16px 0;">
              <div style="font-size:12px;font-weight:600;color:#155a37;margin-bottom:6px;">Lưu ý bảo mật (hiệu lực {model.ExpiresMinutes} phút)</div>
              <div style="font-size:13px;line-height:1.55;color:#1f2c23;">
                Liên kết dùng một lần và tự hết hạn sau <strong>{model.ExpiresMinutes} phút</strong>. Không chia sẻ liên kết này cho người khác.
                Nếu nút không hoạt động, hãy sao chép đường dẫn sau vào trình duyệt:
              </div>
              <div style="margin-top:8px;word-break:break-all;font-family:Consolas,monospace;font-size:12px;color:#131a15;">{encodedUrl}</div>
            </div>
            """;

        var html = WrapLayout(
            heading,
            $"<p style=\"margin:0 0 12px;\">Xin chào <strong>{Encode(model.FullName)}</strong>,</p>" +
            $"<p style=\"margin:0 0 12px;\">{intro}</p>" +
            detailsTable +
            ctaBlock);

        var text = new StringBuilder()
            .AppendLine("CỔNG THÔNG TIN SIMS")
            .AppendLine(heading)
            .AppendLine()
            .AppendLine($"Xin chào {CleanSingleLine(model.FullName)},")
            .AppendLine(intro)
            .AppendLine()
            .AppendLine($"- Email đăng nhập: {CleanSingleLine(model.Email)}")
            .AppendLine($"- Vai trò: {FormatRole(model.Role)}")
            .AppendLine($"- Mã hồ sơ: {CleanSingleLine(model.AcademicCode)}")
            .AppendLine(!string.IsNullOrWhiteSpace(model.DepartmentName) ? $"- Khoa / đơn vị: {CleanSingleLine(model.DepartmentName)}" : "")
            .AppendLine()
            .AppendLine("Truy cập liên kết dùng một lần sau để thiết lập mật khẩu ban đầu:")
            .AppendLine(model.ActivationUrl)
            .AppendLine()
            .AppendLine($"Hiệu lực: {model.ExpiresMinutes} phút kể từ thời điểm cấp. Không chia sẻ liên kết này cho người khác.")
            .ToString();

        return new EmailMessage(CleanSingleLine(model.Email), CleanSingleLine(model.FullName), subject, html, text);
    }

    public EmailMessage RenderAccountRequestRejected(AccountRejectedEmailModel model)
    {
        const string subject = "[SIMS] Kết quả xét duyệt yêu cầu cấp tài khoản";
        var encodedRequestUrl = SafeUtf8HtmlEncoder.Encode(model.RequestAccessUrl);

        var html = WrapLayout(
            "Yêu cầu cấp tài khoản chưa được phê duyệt",
            $"""
            <p style="margin:0 0 12px;">Xin chào <strong>{Encode(model.FullName)}</strong>,</p>
            <p style="margin:0 0 12px;">Quản trị viên đã kiểm tra yêu cầu cấp tài khoản của bạn (vai trò <strong>{Encode(FormatRole(model.Role))}</strong> · mã học vụ <strong>{Encode(model.AcademicCode)}</strong>), tuy nhiên yêu cầu hiện chưa thể phê duyệt.</p>
            <div style="background:#fdf2f2;border:1px solid #f2c7c7;border-radius:10px;padding:12px 14px;margin:16px 0;">
              <div style="font-size:12px;font-weight:600;color:#b91c1c;margin-bottom:4px;">Lý do từ chối từ quản trị viên</div>
              <div style="font-size:13px;line-height:1.55;color:#7f1d1d;">{Encode(model.RejectionReason)}</div>
            </div>
            <p style="margin:0 0 16px;">Bạn có thể rà soát lại họ tên, email, khoa hoặc mã học vụ và gửi lại yêu cầu mới tại cổng SIMS.</p>
            <p style="margin:0;">
              <a href="{encodedRequestUrl}" style="display:inline-block;background:#155a37;color:#ffffff;text-decoration:none;font-weight:600;font-size:14px;padding:10px 18px;border-radius:10px;">
                Gửi lại yêu cầu tài khoản
              </a>
            </p>
            """);

        var text = new StringBuilder()
            .AppendLine("CỔNG THÔNG TIN SIMS")
            .AppendLine("Kết quả xét duyệt yêu cầu cấp tài khoản")
            .AppendLine()
            .AppendLine($"Xin chào {CleanSingleLine(model.FullName)},")
            .AppendLine($"Yêu cầu cấp tài khoản ({FormatRole(model.Role)} · Mã: {CleanSingleLine(model.AcademicCode)}) chưa được phê duyệt.")
            .AppendLine($"Lý do từ quản trị viên: {CleanSingleLine(model.RejectionReason)}")
            .AppendLine()
            .AppendLine($"Bạn có thể gửi lại yêu cầu mới tại: {model.RequestAccessUrl}")
            .ToString();

        return new EmailMessage(CleanSingleLine(model.Email), CleanSingleLine(model.FullName), subject, html, text);
    }

    public EmailMessage RenderPasswordResetLink(PasswordResetEmailModel model)
    {
        const string subject = "[SIMS] Liên kết đặt lại mật khẩu dùng một lần";
        var encodedUrl = SafeUtf8HtmlEncoder.Encode(model.ResetUrl);

        var html = WrapLayout(
            "Đặt lại mật khẩu tài khoản SIMS",
            $"""
            <p style="margin:0 0 12px;">Xin chào <strong>{Encode(model.FullName)}</strong>,</p>
            <p style="margin:0 0 12px;">Quản trị viên đã xác nhận yêu cầu khôi phục mật khẩu cho tài khoản <strong>{Encode(model.Email)}</strong> và cấp cho bạn liên kết đặt lại mật khẩu dùng một lần.</p>
            <p style="margin:20px 0;">
              <a href="{encodedUrl}" style="display:inline-block;background:#155a37;color:#ffffff;text-decoration:none;font-weight:600;font-size:14px;padding:12px 20px;border-radius:10px;">
                Đặt lại mật khẩu mới
              </a>
            </p>
            <div style="background:#eef5f0;border:1px solid #cfe3d6;border-radius:10px;padding:12px 14px;margin:16px 0;">
              <div style="font-size:12px;font-weight:600;color:#155a37;margin-bottom:6px;">An toàn tài khoản (hiệu lực {model.ExpiresMinutes} phút)</div>
              <div style="font-size:13px;line-height:1.55;color:#1f2c23;">
                Mọi phiên đăng nhập trước đó trên thiết bị khác đã bị vô hiệu hóa. Liên kết chỉ dùng được một lần trong vòng <strong>{model.ExpiresMinutes} phút</strong>. Nếu bạn không yêu cầu đặt lại mật khẩu, hãy liên hệ ngay quản trị viên.
              </div>
              <div style="margin-top:8px;word-break:break-all;font-family:Consolas,monospace;font-size:12px;color:#131a15;">{encodedUrl}</div>
            </div>
            """);

        var text = new StringBuilder()
            .AppendLine("CỔNG THÔNG TIN SIMS")
            .AppendLine("Đặt lại mật khẩu tài khoản SIMS")
            .AppendLine()
            .AppendLine($"Xin chào {CleanSingleLine(model.FullName)},")
            .AppendLine($"Quản trị viên đã xác nhận yêu cầu khôi phục mật khẩu cho tài khoản {CleanSingleLine(model.Email)}.")
            .AppendLine("Mọi phiên đăng nhập trước đó đã bị vô hiệu hóa.")
            .AppendLine()
            .AppendLine("Truy cập liên kết dùng một lần sau để đặt mật khẩu mới:")
            .AppendLine(model.ResetUrl)
            .AppendLine()
            .AppendLine($"Liên kết hết hạn sau {model.ExpiresMinutes} phút. Không chia sẻ liên kết này cho người khác.")
            .ToString();

        return new EmailMessage(CleanSingleLine(model.Email), CleanSingleLine(model.FullName), subject, html, text);
    }

    private static string WrapLayout(string title, string bodyHtml)
    {
        var encodedTitle = SafeUtf8HtmlEncoder.Encode(title);
        return $"""
            <!DOCTYPE html>
            <html lang="vi">
            <head><meta charset="utf-8" /><title>{encodedTitle}</title></head>
            <body style="margin:0;padding:24px 12px;background:#e9ebe9;font-family:'Inter','Segoe UI',system-ui,-apple-system,sans-serif;color:#131a15;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:600px;background:#ffffff;border:1px solid #d8ded9;border-radius:12px;overflow:hidden;">
                      <tr>
                        <td style="background:#155a37;padding:20px 24px;">
                          <div style="font-size:13px;font-weight:700;letter-spacing:0.04em;color:#cde7d6;">SIMS · QUẢN LÝ THÔNG TIN SINH VIÊN</div>
                          <div style="font-size:20px;font-weight:700;color:#ffffff;margin-top:4px;">{encodedTitle}</div>
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:24px;font-size:14px;line-height:1.6;color:#1f2c23;">
                          {bodyHtml}
                        </td>
                      </tr>
                      <tr>
                        <td style="background:#f5f6f5;border-top:1px solid #e3e7e4;padding:16px 24px;font-size:12px;line-height:1.5;color:#646d67;">
                          Đây là thông báo tự động từ Cổng thông tin học vụ SIMS. Không trả lời hoặc chuyển tiếp các liên kết bảo mật trong email này.
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }
}
