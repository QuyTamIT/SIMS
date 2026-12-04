using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.Academics;
using SIMS.Application.Accounts;
using SIMS.Application.Common;
using SIMS.Application.Notifications;
using SIMS.Domain.Entities;
using SIMS.Persistence.Common;
using SIMS.Persistence.Identity;

namespace SIMS.Persistence.Accounts;

public sealed class PasswordRecoveryService(
    ApplicationDbContext db,
    UserManager<AppUser> users,
    IAcademicTransactions transactions,
    AccountPasswordPolicy passwordPolicy,
    IAccountNotificationService notifications) : IPasswordRecoveryService
{
    private static readonly JsonSerializerOptions AuditJsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private async Task<AppUser> RequireAdminUserAsync(string actor, CancellationToken ct)
    {
        var isAuthorizedAdmin = await db.Users.AsNoTracking().AnyAsync(
            u => u.Id == actor && u.IsActive &&
                 db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Administrator")),
            ct);
        if (!isAuthorizedAdmin)
            throw new ManagementInputException("Không có quyền xử lý khôi phục mật khẩu.");

        var admin = await users.FindByIdAsync(actor);
        return admin ?? throw new ManagementInputException("Không tìm thấy tài khoản quản trị viên.");
    }

    private static string FormatActor(AppUser user)
    {
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrEmpty(name) ? (user.Email ?? user.Id) : $"{name} ({user.Email ?? user.Id})";
    }

    private static string VersionToken(PasswordResetRequest req)
        => (req.UpdatedAt ?? req.CreatedAt).Ticks.ToString(CultureInfo.InvariantCulture);

    private static string? Truncate(string? value, int max)
        => string.IsNullOrEmpty(value) || value.Length <= max ? value : value[..max];

    public async Task<PasswordRecoverySubmitResult> SubmitRequestAsync(PasswordRecoverySubmission input, CancellationToken ct = default)
    {
        var email = input.Email?.Trim() ?? "";
        var normalizedEmail = email.ToUpperInvariant();
        var code = AccessRequestFormatting.CollapseWhitespace(input.AcademicCode);
        var normalizedCode = string.IsNullOrEmpty(code) ? null : code.ToUpperInvariant();
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();

        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(email))
            errors["Email"] = "Vui lòng nhập địa chỉ email tài khoản.";
        else if (email.Length > 254 || !new EmailAddressAttribute().IsValid(email))
            errors["Email"] = "Địa chỉ email không hợp lệ.";

        if (!string.IsNullOrEmpty(code) && code.Length > 64)
            errors["AcademicCode"] = "Mã sinh viên / giảng viên tối đa 64 ký tự.";

        if (note is { Length: > 500 })
            errors["Note"] = "Ghi chú tối đa 500 ký tự.";

        if (errors.Count > 0)
            return new(RecoverySubmitOutcome.InvalidFormat, Errors: errors);

        await using var tx = await transactions.BeginAsync(ct);

        var matchedUserId = await db.Users.AsNoTracking()
            .Where(u => u.NormalizedEmail == normalizedEmail || u.NormalizedUserName == normalizedEmail)
            .Select(u => u.Id)
            .FirstOrDefaultAsync(ct);

        // Under Serializable, reserve the row or empty key range before incrementing or inserting.
        var requests = db.Database.IsSqlServer()
            ? db.PasswordResetRequests.FromSqlRaw("SELECT * FROM [dbo].[PasswordResetRequests] WITH (UPDLOCK)")
            : db.PasswordResetRequests.AsQueryable();
        var existingPending = await requests
            .SingleOrDefaultAsync(r => !r.IsDeleted &&
                                       r.Status == PasswordResetRequestStatus.Pending &&
                                       r.NormalizedEmail == normalizedEmail, ct);

        var now = DateTime.UtcNow;
        if (existingPending != null)
        {
            // Deduplicate silently so anonymous callers cannot enumerate whether a pending request or email exists.
            existingPending.SubmissionCount += 1;
            existingPending.LastSubmittedAt = now;
            if (!string.IsNullOrEmpty(code))
            {
                existingPending.AcademicCode = code;
                existingPending.NormalizedAcademicCode = normalizedCode;
            }
            if (!string.IsNullOrEmpty(note))
                existingPending.Note = note;
            if (string.IsNullOrEmpty(existingPending.MatchedUserId) && !string.IsNullOrEmpty(matchedUserId))
                existingPending.MatchedUserId = matchedUserId;
            existingPending.UpdatedAt = AcademicValidation.NextVersion(existingPending.UpdatedAt);

            db.PasswordResetRequestEvents.Add(new PasswordResetRequestEvent
            {
                Id = Guid.NewGuid(),
                RequestId = existingPending.Id,
                CreatedAt = now,
                IsDeleted = false,
                EventType = "Resubmitted",
                ActorDisplay = email,
                Summary = $"Gửi lại yêu cầu khôi phục mật khẩu (lần #{existingPending.SubmissionCount})",
                Detail = string.IsNullOrEmpty(code) ? null : $"Mã cung cấp: {code}",
                OccurredAt = now
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(RecoverySubmitOutcome.Accepted);
        }

        var entity = new PasswordResetRequest
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            UpdatedAt = now,
            IsDeleted = false,
            Email = email,
            NormalizedEmail = normalizedEmail,
            AcademicCode = string.IsNullOrEmpty(code) ? null : code,
            NormalizedAcademicCode = normalizedCode,
            Note = note,
            MatchedUserId = matchedUserId,
            Status = PasswordResetRequestStatus.Pending,
            VerificationStatus = PasswordResetVerificationStatus.NotChecked,
            SubmissionCount = 1,
            LastSubmittedAt = now
        };

        entity.Events.Add(new PasswordResetRequestEvent
        {
            Id = Guid.NewGuid(),
            RequestId = entity.Id,
            CreatedAt = now,
            IsDeleted = false,
            EventType = "Submitted",
            ActorDisplay = email,
            Summary = "Gửi yêu cầu khôi phục mật khẩu",
            Detail = string.IsNullOrEmpty(code) ? "Không cung cấp mã học vụ kèm theo" : $"Mã học vụ cung cấp: {code}",
            OccurredAt = now
        });

        db.PasswordResetRequests.Add(entity);
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            IsDeleted = false,
            UserId = "anonymous",
            Action = "SubmitPasswordRecoveryRequest",
            EntityName = "PasswordResetRequest",
            EntityId = entity.Id.ToString(),
            Changes = JsonSerializer.Serialize(new { RequestId = entity.Id, HasAcademicCode = !string.IsNullOrEmpty(code) }, AuditJsonOptions)
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Swallow filtered-index concurrent race cleanly so public response remains uniform and generic.
        }

        return new(RecoverySubmitOutcome.Accepted);
    }

    public async Task<PasswordResetCounts> CountsAsync(string actor, CancellationToken ct = default)
    {
        await RequireAdminUserAsync(actor, ct);
        var active = db.PasswordResetRequests.AsNoTracking().Where(r => !r.IsDeleted);
        var pending = await active.CountAsync(r => r.Status == PasswordResetRequestStatus.Pending, ct);
        var completed = await active.CountAsync(r => r.Status == PasswordResetRequestStatus.Completed, ct);
        var rejected = await active.CountAsync(r => r.Status == PasswordResetRequestStatus.Rejected, ct);
        return new(pending + completed + rejected, pending, completed, rejected);
    }

    public async Task<PageResult<PasswordResetRequestRow>> ListAsync(string actor, PasswordResetQuery query, CancellationToken ct = default)
    {
        await RequireAdminUserAsync(actor, ct);
        if (query.Search?.Length > 128 || query.Status is not ("all" or "pending" or "completed" or "rejected"))
            throw new ManagementInputException("Bộ lọc yêu cầu khôi phục mật khẩu không hợp lệ.");

        var baseQuery = db.PasswordResetRequests.AsNoTracking().Where(r => !r.IsDeleted);
        if (query.Status != "all")
        {
            var status = query.Status switch
            {
                "pending" => PasswordResetRequestStatus.Pending,
                "completed" => PasswordResetRequestStatus.Completed,
                _ => PasswordResetRequestStatus.Rejected
            };
            baseQuery = baseQuery.Where(r => r.Status == status);
        }

        var upperSearch = string.IsNullOrEmpty(query.Search?.Trim()) ? "" : query.Search.Trim().ToUpperInvariant();
        var joined = from r in baseQuery
                     join u in db.Users.AsNoTracking() on r.NormalizedEmail equals u.NormalizedEmail into usersJoin
                     from u in usersJoin.DefaultIfEmpty()
                     where upperSearch == "" ||
                           r.NormalizedEmail.Contains(upperSearch) ||
                           (r.NormalizedAcademicCode != null && r.NormalizedAcademicCode.Contains(upperSearch)) ||
                           (r.ReviewedByDisplay != null && r.ReviewedByDisplay.ToUpper().Contains(upperSearch)) ||
                           (u != null && (u.FirstName + " " + u.LastName).ToUpper().Contains(upperSearch))
                     orderby r.Status, r.LastSubmittedAt descending, r.Id
                     select new PasswordResetRequestRow(
                         r.Id,
                         r.Email,
                         r.AcademicCode,
                         u != null ? u.Id : r.MatchedUserId,
                         u != null ? (u.FirstName + " " + u.LastName).Trim() : null,
                         r.Status,
                         r.VerificationStatus,
                         r.VerificationSummary,
                         r.SubmissionCount,
                         r.CreatedAt,
                         r.LastSubmittedAt,
                         r.ReviewedAt,
                         r.ReviewedByDisplay,
                         r.RejectionReason,
                         (r.UpdatedAt ?? r.CreatedAt).Ticks.ToString(CultureInfo.InvariantCulture),
                         null,
                         null,
                         null);

        var page = await QueryPaging.ReadAsync(joined, Math.Max(1, query.Page), 15, ct);
        if (page.Rows.Count == 0)
            return page;

        var ids = page.Rows.Select(r => (Guid?)r.Id).ToArray();
        var deliveries = await db.EmailDeliveries.AsNoTracking()
            .Where(e => !e.IsDeleted && e.PasswordResetRequestId != null && ids.Contains(e.PasswordResetRequestId))
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new { e.PasswordResetRequestId, e.Status, Timestamp = e.SentAt ?? e.CreatedAt, e.FailureReason })
            .ToListAsync(ct);

        var enriched = page.Rows.Select(r =>
        {
            var latest = deliveries.FirstOrDefault(d => d.PasswordResetRequestId == r.Id);
            return latest == null
                ? r
                : r with
                {
                    LastEmailStatus = latest.Status,
                    LastEmailAt = latest.Timestamp,
                    LastEmailFailureReason = latest.FailureReason
                };
        }).ToArray();

        return new PageResult<PasswordResetRequestRow>(enriched, page.Total, page.Number, page.Size);
    }

    public async Task<PasswordResetRequestDetails?> DetailsAsync(string actor, Guid id, CancellationToken ct = default)
    {
        await RequireAdminUserAsync(actor, ct);
        var req = await db.PasswordResetRequests.AsNoTracking()
            .SingleOrDefaultAsync(r => r.Id == id && !r.IsDeleted, ct);
        if (req == null) return null;

        var eligibility = await EvaluateEligibilityAsync(req.Email, req.NormalizedEmail, req.NormalizedAcademicCode, req.MatchedUserId, ct);

        var row = new PasswordResetRequestRow(
            req.Id,
            req.Email,
            req.AcademicCode,
            eligibility.TargetUserId ?? req.MatchedUserId,
            eligibility.TargetDisplayName,
            req.Status,
            req.VerificationStatus,
            req.VerificationSummary,
            req.SubmissionCount,
            req.CreatedAt,
            req.LastSubmittedAt,
            req.ReviewedAt,
            req.ReviewedByDisplay,
            req.RejectionReason,
            VersionToken(req));

        var events = await db.PasswordResetRequestEvents.AsNoTracking()
            .Where(e => e.RequestId == id && !e.IsDeleted)
            .OrderByDescending(e => e.OccurredAt)
            .ThenByDescending(e => e.CreatedAt)
            .Select(e => new PasswordResetEventRow(e.Id, e.EventType, e.ActorDisplay, e.Summary, e.Detail, e.OccurredAt))
            .ToListAsync(ct);

        var requestEntityId = id.ToString();
        var userEntityId = eligibility.TargetUserId ?? req.MatchedUserId;
        var audits = await db.AuditLogs.AsNoTracking()
            .Where(a => !a.IsDeleted &&
                        ((a.EntityName == "PasswordResetRequest" && a.EntityId == requestEntityId) ||
                         (userEntityId != null && a.EntityName == "AppUser" && a.EntityId == userEntityId)))
            .OrderByDescending(a => a.CreatedAt)
            .Take(25)
            .Select(a => new AccessRequestAuditRow(a.Id, a.Action, a.UserId, a.CreatedAt, a.Changes))
            .ToListAsync(ct);

        var emailDeliveries = await notifications.GetForPasswordRequestAsync(id, userEntityId, ct);

        return new(row, req.Note, req.VerifiedByDisplay, req.VerifiedAt, eligibility, events, audits, emailDeliveries);
    }

    public async Task<AccessActionResult> VerifyAsync(string actor, Guid id, string expectedVersion, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        var admin = await RequireAdminUserAsync(actor, ct);

        var req = await db.PasswordResetRequests.SingleOrDefaultAsync(r => r.Id == id && !r.IsDeleted, ct);
        if (req == null) return new(AcademicOutcome.Missing);
        if (VersionToken(req) != expectedVersion || req.Status != PasswordResetRequestStatus.Pending)
            return new(AcademicOutcome.Conflict, Message: "Yêu cầu khôi phục đã được xử lý hoặc thay đổi trước đó.");

        var eligibility = await EvaluateEligibilityAsync(req.Email, req.NormalizedEmail, req.NormalizedAcademicCode, null, ct);
        var now = DateTime.UtcNow;
        var actorDisplay = FormatActor(admin);

        req.MatchedUserId = eligibility.TargetUserId;
        req.VerificationStatus = eligibility.CanIssueReset
            ? PasswordResetVerificationStatus.Eligible
            : PasswordResetVerificationStatus.Ineligible;
        req.VerifiedAt = now;
        req.VerifiedByUserId = admin.Id;
        req.VerifiedByDisplay = actorDisplay;
        req.VerificationSummary = Truncate(eligibility.Summary, 500);
        req.UpdatedAt = AcademicValidation.NextVersion(req.UpdatedAt);

        db.PasswordResetRequestEvents.Add(new PasswordResetRequestEvent
        {
            Id = Guid.NewGuid(),
            RequestId = req.Id,
            CreatedAt = now,
            IsDeleted = false,
            EventType = "Verified",
            ActorUserId = admin.Id,
            ActorDisplay = actorDisplay,
            Summary = eligibility.CanIssueReset
                ? "Tài khoản đủ điều kiện cấp liên kết đặt lại mật khẩu"
                : "Tài khoản không đủ điều kiện đặt lại mật khẩu",
            Detail = Truncate(eligibility.Summary, 1000),
            OccurredAt = now
        });

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            IsDeleted = false,
            UserId = admin.Id,
            Action = "VerifyPasswordRecoveryRequest",
            EntityName = "PasswordResetRequest",
            EntityId = req.Id.ToString(),
            Changes = JsonSerializer.Serialize(new
            {
                RequestId = req.Id,
                req.Email,
                Eligible = eligibility.CanIssueReset,
                eligibility.TargetUserId,
                eligibility.Summary
            }, AuditJsonOptions)
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(
                AcademicOutcome.Saved,
                Message: eligibility.CanIssueReset
                    ? "Đã xác minh: tài khoản đủ điều kiện đặt lại mật khẩu."
                    : "Đã lưu kết quả xác minh: tài khoản chưa đủ điều kiện đặt lại mật khẩu.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(AcademicOutcome.Conflict, Message: "Yêu cầu vừa bị thay đổi đồng thời. Vui lòng tải lại trang.");
        }
    }

    public async Task<PasswordResetIssueResult> ApproveAndIssueLinkAsync(string actor, ApprovePasswordResetCommand command, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        var admin = await RequireAdminUserAsync(actor, ct);

        var req = await db.PasswordResetRequests.SingleOrDefaultAsync(r => r.Id == command.RequestId && !r.IsDeleted, ct);
        if (req == null) return new(AcademicOutcome.Missing);
        if (VersionToken(req) != command.ExpectedVersion || req.Status != PasswordResetRequestStatus.Pending)
            return new(AcademicOutcome.Conflict, Message: "Yêu cầu khôi phục này đã được xử lý hoặc có phiên bản mới.");

        if (string.IsNullOrWhiteSpace(command.AdminPassword) || !await users.CheckPasswordAsync(admin, command.AdminPassword))
        {
            return new(
                AcademicOutcome.Invalid,
                Message: "Xác thực quản trị viên thất bại.",
                Errors: new Dictionary<string, string> { { "AdminPassword", "Mật khẩu hiện tại của quản trị viên không chính xác." } });
        }

        var eligibility = await EvaluateEligibilityAsync(req.Email, req.NormalizedEmail, req.NormalizedAcademicCode, null, ct);
        if (!eligibility.CanIssueReset || string.IsNullOrEmpty(eligibility.TargetUserId))
        {
            return new(
                AcademicOutcome.Invalid,
                Message: "Không thể cấp liên kết đặt lại: " + eligibility.Summary,
                Errors: new Dictionary<string, string> { { "", eligibility.Summary } });
        }

        var targetUser = await users.FindByIdAsync(eligibility.TargetUserId);
        if (targetUser == null || !targetUser.IsActive || !await users.HasPasswordAsync(targetUser) || await users.IsInRoleAsync(targetUser, "Administrator"))
        {
            return new(
                AcademicOutcome.Invalid,
                Message: "Trạng thái tài khoản không còn đủ điều kiện đặt lại mật khẩu.");
        }

        // Rotating SecurityStamp invalidates any previously issued reset token and existing login cookies.
        if (!(await users.UpdateSecurityStampAsync(targetUser)).Succeeded)
            throw new InvalidOperationException("Identity stamp update failed.");

        var rawToken = await users.GenerateUserTokenAsync(
            targetUser,
            PasswordRecoveryTokenProvider.ProviderName,
            PasswordRecoveryTokenProvider.Purpose);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));

        var now = DateTime.UtcNow;
        var actorDisplay = FormatActor(admin);

        req.MatchedUserId = targetUser.Id;
        req.VerificationStatus = PasswordResetVerificationStatus.Eligible;
        req.VerifiedAt ??= now;
        req.VerifiedByUserId ??= admin.Id;
        req.VerifiedByDisplay ??= actorDisplay;
        req.VerificationSummary = Truncate(eligibility.Summary, 500);
        req.Status = PasswordResetRequestStatus.Completed;
        req.ReviewedByUserId = admin.Id;
        req.ReviewedByDisplay = actorDisplay;
        req.ReviewedAt = now;
        req.RejectionReason = null;
        req.UpdatedAt = AcademicValidation.NextVersion(req.UpdatedAt);

        db.PasswordResetRequestEvents.Add(new PasswordResetRequestEvent
        {
            Id = Guid.NewGuid(),
            RequestId = req.Id,
            CreatedAt = now,
            IsDeleted = false,
            EventType = "IssuedResetLink",
            ActorUserId = admin.Id,
            ActorDisplay = actorDisplay,
            Summary = "Phê duyệt và cấp liên kết đặt lại mật khẩu một lần",
            Detail = $"Tài khoản: {req.Email} · Liên kết hiệu lực 30 phút (chỉ hiển thị một lần cho quản trị viên).",
            OccurredAt = now
        });

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            IsDeleted = false,
            UserId = admin.Id,
            Action = "ApprovePasswordRecoveryAndIssueLink",
            EntityName = "PasswordResetRequest",
            EntityId = req.Id.ToString(),
            Changes = JsonSerializer.Serialize(new
            {
                RequestId = req.Id,
                TargetUserId = targetUser.Id,
                req.Email,
                TokenIssued = true,
                ExpiresMinutes = 30,
                Reviewer = actorDisplay,
                AdminIdentityVerified = true
            }, AuditJsonOptions)
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(AcademicOutcome.Conflict, Message: "Phát hiện xử lý đồng thời trên yêu cầu này. Vui lòng tải lại trang.");
        }

        EmailDispatchResult? emailResult = null;
        if (command.PublicOrigin is not null)
        {
            var displayName = eligibility.TargetDisplayName;
            if (string.IsNullOrWhiteSpace(displayName))
                displayName = $"{targetUser.FirstName} {targetUser.LastName}".Trim();
            if (string.IsNullOrWhiteSpace(displayName))
                displayName = req.Email;

            emailResult = await notifications.SendPasswordResetEmailAsync(
                admin.Id,
                actorDisplay,
                req.Id,
                targetUser.Id,
                encodedToken,
                req.Email,
                displayName,
                command.PublicOrigin,
                ct);
        }

        var message = emailResult?.Outcome switch
        {
            EmailDispatchOutcome.Sent => $"Đã cấp liên kết đặt lại mật khẩu và gửi email tới {req.Email} (hiệu lực 30 phút).",
            EmailDispatchOutcome.Failed => emailResult.Message,
            _ => "Đã cấp liên kết đặt lại mật khẩu dùng một lần (30 phút). Hãy sao chép và bàn giao riêng cho chủ tài khoản."
        };

        return new(
            AcademicOutcome.Saved,
            Message: message,
            Link: new PasswordSetup(targetUser.Id, encodedToken),
            EmailResult: emailResult);
    }

    public async Task<AccessActionResult> RejectAsync(string actor, RejectPasswordResetCommand command, CancellationToken ct = default)
    {
        var reason = command.Reason?.Trim() ?? "";
        if (reason.Length is < 5 or > 500)
        {
            return new(
                AcademicOutcome.Invalid,
                Message: "Lý do từ chối không hợp lệ.",
                Errors: new Dictionary<string, string> { { "Reason", "Vui lòng nhập lý do từ chối từ 5 đến 500 ký tự." } });
        }

        await using var tx = await transactions.BeginAsync(ct);
        var admin = await RequireAdminUserAsync(actor, ct);

        var req = await db.PasswordResetRequests.SingleOrDefaultAsync(r => r.Id == command.RequestId && !r.IsDeleted, ct);
        if (req == null) return new(AcademicOutcome.Missing);
        if (VersionToken(req) != command.ExpectedVersion || req.Status != PasswordResetRequestStatus.Pending)
            return new(AcademicOutcome.Conflict, Message: "Yêu cầu khôi phục đã được xử lý trước đó. Vui lòng tải lại trang.");

        var now = DateTime.UtcNow;
        var actorDisplay = FormatActor(admin);

        req.Status = PasswordResetRequestStatus.Rejected;
        req.ReviewedByUserId = admin.Id;
        req.ReviewedByDisplay = actorDisplay;
        req.ReviewedAt = now;
        req.RejectionReason = reason;
        req.UpdatedAt = AcademicValidation.NextVersion(req.UpdatedAt);

        db.PasswordResetRequestEvents.Add(new PasswordResetRequestEvent
        {
            Id = Guid.NewGuid(),
            RequestId = req.Id,
            CreatedAt = now,
            IsDeleted = false,
            EventType = "Rejected",
            ActorUserId = admin.Id,
            ActorDisplay = actorDisplay,
            Summary = "Từ chối yêu cầu khôi phục mật khẩu",
            Detail = reason,
            OccurredAt = now
        });

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            IsDeleted = false,
            UserId = admin.Id,
            Action = "RejectPasswordRecoveryRequest",
            EntityName = "PasswordResetRequest",
            EntityId = req.Id.ToString(),
            Changes = JsonSerializer.Serialize(new
            {
                RequestId = req.Id,
                req.Email,
                Reason = reason,
                Reviewer = actorDisplay
            }, AuditJsonOptions)
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(AcademicOutcome.Saved, Message: "Đã từ chối yêu cầu khôi phục mật khẩu.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(AcademicOutcome.Conflict, Message: "Yêu cầu vừa bị thay đổi đồng thời. Vui lòng tải lại trang.");
        }
    }

    public Task<PasswordResetIssueResult> IssueDirectResetAsync(string actor, string targetUserId, string version, string adminPassword, CancellationToken ct = default)
        => IssueDirectResetAsync(actor, targetUserId, version, adminPassword, null, ct);

    public async Task<PasswordResetIssueResult> IssueDirectResetAsync(string actor, string targetUserId, string version, string adminPassword, string? publicOrigin, CancellationToken ct = default)
    {
        if (targetUserId.Length is < 1 or > 450)
            return new(AcademicOutcome.Missing);

        await using var tx = await transactions.BeginAsync(ct);
        var admin = await RequireAdminUserAsync(actor, ct);

        if (string.IsNullOrWhiteSpace(adminPassword) || !await users.CheckPasswordAsync(admin, adminPassword))
        {
            return new(
                AcademicOutcome.Invalid,
                Message: "Xác thực mật khẩu quản trị viên không chính xác.",
                Errors: new Dictionary<string, string> { { "AdminPassword", "Mật khẩu hiện tại của quản trị viên không chính xác." } });
        }

        var targetUser = await users.FindByIdAsync(targetUserId);
        if (targetUser == null) return new(AcademicOutcome.Missing);
        if (targetUser.ConcurrencyStamp != version)
            return new(AcademicOutcome.Conflict, Message: "Tài khoản đã được thay đổi trước đó. Vui lòng tải lại.");

        if (!targetUser.IsActive || !await users.HasPasswordAsync(targetUser) || await users.IsInRoleAsync(targetUser, "Administrator"))
        {
            return new(
                AcademicOutcome.Invalid,
                Message: "Chỉ cấp liên kết đặt lại mật khẩu cho tài khoản thường đang hoạt động và đã thiết lập mật khẩu.");
        }

        if (!(await users.UpdateSecurityStampAsync(targetUser)).Succeeded)
            throw new InvalidOperationException("Identity stamp update failed.");

        var rawToken = await users.GenerateUserTokenAsync(
            targetUser,
            PasswordRecoveryTokenProvider.ProviderName,
            PasswordRecoveryTokenProvider.Purpose);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false,
            UserId = admin.Id,
            Action = "IssueDirectPasswordReset",
            EntityName = "AppUser",
            EntityId = targetUser.Id,
            Changes = JsonSerializer.Serialize(new
            {
                TargetUserId = targetUser.Id,
                TokenIssued = true,
                ExpiresMinutes = 30,
                IssuedBy = FormatActor(admin),
                AdminIdentityVerified = true
            }, AuditJsonOptions)
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        EmailDispatchResult? emailResult = null;
        if (publicOrigin is not null && !string.IsNullOrWhiteSpace(targetUser.Email))
        {
            var displayName = $"{targetUser.FirstName} {targetUser.LastName}".Trim();
            if (string.IsNullOrWhiteSpace(displayName))
                displayName = targetUser.Email;

            emailResult = await notifications.SendPasswordResetEmailAsync(
                admin.Id,
                FormatActor(admin),
                null,
                targetUser.Id,
                encodedToken,
                targetUser.Email,
                displayName,
                publicOrigin,
                ct);
        }

        var msg = emailResult?.Outcome switch
        {
            EmailDispatchOutcome.Sent => $"Đã cấp liên kết đặt lại mật khẩu và gửi email tới {targetUser.Email}.",
            EmailDispatchOutcome.Failed => emailResult.Message,
            _ => "Đã cấp liên kết đặt lại mật khẩu dùng một lần."
        };

        return new(
            AcademicOutcome.Saved,
            Message: msg,
            Link: new PasswordSetup(targetUser.Id, encodedToken),
            EmailResult: emailResult);
    }

    public async Task<CompleteResetResult> CompleteResetAsync(string userId, string token, string newPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userId) || userId.Length > 450 ||
            string.IsNullOrWhiteSpace(token) || token.Length > 4096 ||
            !passwordPolicy.AcceptsLength(newPassword))
        {
            return new(false, "Liên kết hoặc mật khẩu mới không hợp lệ.");
        }

        string decoded;
        try
        {
            decoded = new UTF8Encoding(false, true).GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (Exception ex) when (ex is FormatException or DecoderFallbackException)
        {
            return new(false, "Liên kết đặt lại mật khẩu không đúng định dạng.");
        }

        await using var tx = await transactions.BeginAsync(ct);
        var user = await users.FindByIdAsync(userId);
        if (user == null || !user.IsActive || !await users.HasPasswordAsync(user) || await users.IsInRoleAsync(user, "Administrator"))
            return new(false, "Liên kết không hợp lệ hoặc tài khoản không đủ điều kiện đặt lại mật khẩu.");

        var validToken = await users.VerifyUserTokenAsync(
            user,
            PasswordRecoveryTokenProvider.ProviderName,
            PasswordRecoveryTokenProvider.Purpose,
            decoded);
        if (!validToken)
            return new(false, "Liên kết đặt lại mật khẩu không hợp lệ, đã hết hạn hoặc đã được sử dụng.");

        foreach (var validator in users.PasswordValidators)
        {
            var validation = await validator.ValidateAsync(users, user, newPassword);
            if (!validation.Succeeded)
            {
                return new(
                    false,
                    "Mật khẩu mới chưa đáp ứng yêu cầu bảo mật hiển thị trên trang.",
                    new Dictionary<string, string> { { "Password", "Mật khẩu chưa đạt yêu cầu độ dài/độ phức tạp theo chính sách." } });
            }
        }

        user.PasswordHash = users.PasswordHasher.HashPassword(user, newPassword);
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        try
        {
            if (!(await users.UpdateSecurityStampAsync(user)).Succeeded)
                throw new InvalidOperationException("Identity stamp update failed.");

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false,
                UserId = user.Id,
                Action = "CompletePasswordReset",
                EntityName = "AppUser",
                EntityId = user.Id,
                Changes = JsonSerializer.Serialize(new
                {
                    PasswordResetCompleted = true,
                    ExistingSessionsInvalidated = true
                }, AuditJsonOptions)
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(true, "Đã đặt lại mật khẩu thành công.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(false, "Liên kết đặt lại mật khẩu đã được sử dụng hoặc không còn hiệu lực.");
        }
    }

    public async Task<ChangePasswordResult> ChangePasswordAsync(ChangePasswordCommand command, CancellationToken ct = default)
    {
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(command.CurrentPassword))
            errors["CurrentPassword"] = "Vui lòng nhập mật khẩu hiện tại.";
        if (!passwordPolicy.AcceptsLength(command.NewPassword))
            errors["NewPassword"] = $"Mật khẩu mới cần từ {passwordPolicy.MinimumLength} đến {passwordPolicy.MaximumLength} ký tự.";
        else if (command.CurrentPassword == command.NewPassword)
            errors["NewPassword"] = "Mật khẩu mới cần khác mật khẩu hiện tại.";

        if (errors.Count > 0)
            return new(false, "Vui lòng kiểm tra thông tin mật khẩu.", errors);

        var user = await users.FindByIdAsync(command.UserId);
        if (user == null || !user.IsActive || !await users.HasPasswordAsync(user))
            return new(false, "Tài khoản không khả dụng hoặc chưa có mật khẩu hiện tại.");

        if (!await users.CheckPasswordAsync(user, command.CurrentPassword))
        {
            return new(
                false,
                "Mật khẩu hiện tại không chính xác.",
                new Dictionary<string, string> { { "CurrentPassword", "Mật khẩu hiện tại không chính xác." } });
        }

        await using var tx = await transactions.BeginAsync(ct);
        var identityResult = await users.ChangePasswordAsync(user, command.CurrentPassword, command.NewPassword);
        if (!identityResult.Succeeded)
        {
            return new(
                false,
                "Mật khẩu mới chưa đáp ứng yêu cầu bảo mật.",
                new Dictionary<string, string> { { "NewPassword", "Mật khẩu mới chưa đáp ứng yêu cầu độ dài/độ phức tạp theo chính sách." } });
        }

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false,
            UserId = user.Id,
            Action = "ChangePassword",
            EntityName = "AppUser",
            EntityId = user.Id,
            Changes = JsonSerializer.Serialize(new
            {
                ChangedByAuthenticatedUser = true,
                OtherSessionsInvalidated = true
            }, AuditJsonOptions)
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(true, "Đã đổi mật khẩu thành công.");
    }

    private async Task<PasswordResetEligibility> EvaluateEligibilityAsync(
        string email,
        string normalizedEmail,
        string? normalizedAcademicCode,
        string? fallbackUserId,
        CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking()
            .Where(u => u.NormalizedEmail == normalizedEmail || u.NormalizedUserName == normalizedEmail)
            .FirstOrDefaultAsync(ct);
        if (user == null && !string.IsNullOrEmpty(fallbackUserId))
            user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == fallbackUserId, ct);

        var accountFound = user != null;
        var accountActive = user is { IsActive: true };
        var hasExistingPassword = user != null && await users.HasPasswordAsync(user);
        var roles = user != null ? (await users.GetRolesAsync(user)).ToArray() : [];
        var notAdmin = user != null && !roles.Contains("Administrator");

        var studentCodes = user == null
            ? []
            : await db.Students.AsNoTracking()
                .Where(s => s.UserId == user.Id && !s.IsDeleted)
                .Select(s => s.StudentId)
                .ToListAsync(ct);
        var facultyCodes = user == null
            ? []
            : await db.Faculties.AsNoTracking()
                .Where(f => f.UserId == user.Id && !f.IsDeleted)
                .Select(f => f.FacultyId)
                .ToListAsync(ct);

        var allCodes = studentCodes.Select(c => ("Student", c))
            .Concat(facultyCodes.Select(c => ("Faculty", c)))
            .ToList();
        var linkedProfileLabel = allCodes.Count == 0
            ? null
            : string.Join(", ", allCodes.Select(x => $"{x.Item1}: {x.c}"));

        var codeMatches = accountFound && (string.IsNullOrEmpty(normalizedAcademicCode) ||
            allCodes.Any(x => x.c.Equals(normalizedAcademicCode, StringComparison.OrdinalIgnoreCase)));

        var canIssueReset = accountFound && accountActive && hasExistingPassword && notAdmin && codeMatches;

        var checks = new List<VerificationCheckItem>
        {
            new(
                "account",
                "Tài khoản tồn tại theo email",
                accountFound,
                accountFound ? $"Khớp tài khoản {user!.Email} ({FormatActor(user)})." : $"Không tìm thấy tài khoản nào đăng ký với email {email}."),
            new(
                "active",
                "Trạng thái hoạt động",
                accountActive,
                !accountFound ? "Chưa có tài khoản để kiểm tra." : accountActive ? "Tài khoản đang hoạt động." : "Tài khoản đang bị vô hiệu hóa."),
            new(
                "has-password",
                "Đã từng kích hoạt mật khẩu ban đầu",
                hasExistingPassword,
                !accountFound
                    ? "Chưa có tài khoản để kiểm tra."
                    : hasExistingPassword
                        ? "Tài khoản đã thiết lập mật khẩu; hợp lệ cho quy trình đặt lại."
                        : "Tài khoản chưa có mật khẩu ban đầu. Vui lòng dùng nút Kích hoạt lần đầu (/Account/SetPassword)."),
            new(
                "non-admin",
                "Không thuộc nhóm Quản trị viên được bảo vệ",
                notAdmin,
                !accountFound
                    ? "Chưa có tài khoản để kiểm tra."
                    : notAdmin
                        ? $"Vai trò hiện tại: {(roles.Length == 0 ? "Chưa gán vai trò" : string.Join(", ", roles))}."
                        : "Tài khoản Administrator được bảo vệ khỏi thao tác đặt lại qua hàng đợi này."),
            new(
                "academic-code",
                "Đối chiếu mã học vụ (nếu người gửi cung cấp)",
                codeMatches,
                !accountFound
                    ? "Chưa có tài khoản để đối chiếu hồ sơ."
                    : string.IsNullOrEmpty(normalizedAcademicCode)
                        ? (linkedProfileLabel == null ? "Không nhập mã kèm theo (chưa liên kết hồ sơ học vụ)." : $"Không nhập mã kèm theo · Hồ sơ gắn với tài khoản: {linkedProfileLabel}.")
                        : codeMatches
                            ? $"Mã {normalizedAcademicCode} khớp hồ sơ {linkedProfileLabel}."
                            : $"Mã gửi lên ({normalizedAcademicCode}) KHÔNG khớp hồ sơ gắn trên tài khoản ({linkedProfileLabel ?? "chưa liên kết"}).")
        };

        var failed = checks.Where(c => !c.Passed).Select(c => c.Detail).ToList();
        var summary = canIssueReset
            ? $"Hợp lệ: tài khoản {user!.Email} ({(roles.Length == 0 ? "User" : string.Join(", ", roles))}) sẵn sàng nhận liên kết đặt lại mật khẩu."
            : failed.FirstOrDefault() ?? "Tài khoản không đủ điều kiện đặt lại mật khẩu.";

        return new(
            accountFound,
            accountActive,
            hasExistingPassword,
            notAdmin,
            codeMatches,
            canIssueReset,
            user?.Id,
            user == null ? null : $"{user.FirstName} {user.LastName}".Trim(),
            roles,
            linkedProfileLabel,
            summary,
            checks);
    }
}
