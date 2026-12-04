using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.Academics;
using SIMS.Application.Accounts;
using SIMS.Application.Common;
using SIMS.Application.Notifications;
using SIMS.Domain.Entities;
using SIMS.Persistence.Common;
using SIMS.Persistence.Identity;
using SIMS.Persistence.Notifications;

namespace SIMS.Persistence.Accounts;

public sealed class AccountAccessRequestService(
    ApplicationDbContext db,
    UserManager<AppUser> users,
    RoleManager<IdentityRole> roles,
    IAccountManagement accounts,
    IAcademicTransactions transactions,
    IAccountNotificationService notifications) : IAccountAccessRequestService
{
    private const string DuplicatePendingMessage =
        "Đã tồn tại yêu cầu đang chờ duyệt cho email hoặc mã học vụ này. Vui lòng chờ quản trị viên xử lý.";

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
            throw new ManagementInputException("Không có quyền quản lý yêu cầu cấp tài khoản.");

        var user = await users.FindByIdAsync(actor);
        return user ?? throw new ManagementInputException("Không tìm thấy tài khoản quản trị viên.");
    }

    private static string FormatActor(AppUser user)
    {
        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrEmpty(fullName)
            ? (user.Email ?? user.Id)
            : $"{fullName} ({user.Email ?? user.Id})";
    }

    private static string VersionToken(AccountAccessRequest req)
        => (req.UpdatedAt ?? req.CreatedAt).Ticks.ToString(CultureInfo.InvariantCulture);

    private static string? Truncate(string? value, int max)
        => string.IsNullOrEmpty(value) || value.Length <= max ? value : value[..max];

    private static AccessRequestRow MapRow(AccountAccessRequest req) => new(
        req.Id,
        req.FullName,
        req.Email,
        req.RequestedRole,
        req.AcademicCode,
        req.DepartmentId,
        req.Department?.Code,
        req.Department?.Name,
        req.Status,
        req.VerificationStatus,
        req.VerificationSummary,
        req.CreatedAt,
        req.ReviewedAt,
        req.ReviewedByDisplay,
        req.RejectionReason,
        req.CreatedUserId,
        req.LinkedProfileId,
        VersionToken(req));

    public async Task<IReadOnlyList<DepartmentOption>> ActiveDepartmentsAsync(CancellationToken ct = default)
        => await db.Departments.AsNoTracking()
            .Where(d => !d.IsDeleted)
            .OrderBy(d => d.Code)
            .ThenBy(d => d.Name)
            .Select(d => new DepartmentOption(d.Id, d.Code + " · " + d.Name, d.IsDeleted))
            .ToListAsync(ct);

    public async Task<AccessSubmitResult> SubmitAsync(AccountAccessSubmission input, CancellationToken ct = default)
    {
        var fullName = AccessRequestFormatting.CollapseWhitespace(input.FullName);
        var email = input.Email?.Trim() ?? "";
        var normalizedEmail = email.ToUpperInvariant();
        var role = input.RequestedRole?.Trim() ?? "";
        var code = AccessRequestFormatting.CollapseWhitespace(input.AcademicCode);
        var normalizedCode = code.ToUpperInvariant();
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();

        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(fullName))
            errors["FullName"] = "Vui lòng nhập họ và tên.";
        else if (fullName.Length > 128)
            errors["FullName"] = "Họ và tên tối đa 128 ký tự.";
        else if (!AccessRequestFormatting.TrySplitVietnameseFullName(fullName, out _, out _))
            errors["FullName"] = "Vui lòng nhập đầy đủ họ và tên (ví dụ: Nguyễn Văn An).";

        if (string.IsNullOrWhiteSpace(email))
            errors["Email"] = "Vui lòng nhập email.";
        else if (email.Length > 254 || !new EmailAddressAttribute().IsValid(email))
            errors["Email"] = "Địa chỉ email không hợp lệ.";

        if (role is not ("Student" or "Faculty"))
            errors["RequestedRole"] = "Vai trò yêu cầu chỉ hỗ trợ Student hoặc Faculty.";

        if (string.IsNullOrWhiteSpace(code))
            errors["AcademicCode"] = "Vui lòng nhập mã sinh viên hoặc mã giảng viên.";
        else if (code.Length is < 2 or > 64)
            errors["AcademicCode"] = "Mã sinh viên / giảng viên cần từ 2 đến 64 ký tự.";

        if (note is { Length: > 500 })
            errors["Note"] = "Ghi chú tối đa 500 ký tự.";

        var hasActiveDepartments = await db.Departments.AsNoTracking().AnyAsync(d => !d.IsDeleted, ct);
        if (hasActiveDepartments && !input.DepartmentId.HasValue)
            errors["DepartmentId"] = "Vui lòng chọn khoa / đơn vị.";
        else if (input.DepartmentId.HasValue &&
                 !await db.Departments.AsNoTracking().AnyAsync(d => d.Id == input.DepartmentId.Value && !d.IsDeleted, ct))
            errors["DepartmentId"] = "Khoa / đơn vị được chọn không tồn tại hoặc không khả dụng.";

        if (errors.Count > 0)
            return new(AccessSubmitOutcome.InvalidInput, Errors: errors);

        await using var tx = await transactions.BeginAsync(ct);

        // Reserve the matching key range before a concurrent submitter can also read it as empty.
        var requests = db.Database.IsSqlServer()
            ? db.AccountAccessRequests.FromSqlRaw("SELECT * FROM [dbo].[AccountAccessRequests] WITH (UPDLOCK)")
            : db.AccountAccessRequests.AsQueryable();
        var duplicatePending = await requests.AsNoTracking().AnyAsync(
            r => !r.IsDeleted &&
                 r.Status == AccountAccessRequestStatus.Pending &&
                 (r.NormalizedEmail == normalizedEmail ||
                  (r.RequestedRole == role && r.NormalizedAcademicCode == normalizedCode)),
            ct);
        if (duplicatePending)
            return new(AccessSubmitOutcome.DuplicatePending, Errors: new Dictionary<string, string> { { "", DuplicatePendingMessage } });

        var now = DateTime.UtcNow;
        var entity = new AccountAccessRequest
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            UpdatedAt = now,
            IsDeleted = false,
            FullName = fullName,
            Email = email,
            NormalizedEmail = normalizedEmail,
            RequestedRole = role,
            AcademicCode = code,
            NormalizedAcademicCode = normalizedCode,
            DepartmentId = input.DepartmentId,
            Note = note,
            Status = AccountAccessRequestStatus.Pending,
            VerificationStatus = AccountAccessVerificationStatus.NotChecked
        };

        entity.Events.Add(new AccountAccessRequestEvent
        {
            Id = Guid.NewGuid(),
            RequestId = entity.Id,
            CreatedAt = now,
            UpdatedAt = null,
            IsDeleted = false,
            EventType = "Submitted",
            ActorUserId = null,
            ActorDisplay = fullName,
            Summary = "Người dùng gửi yêu cầu cấp tài khoản trực tuyến",
            Detail = $"Vai trò: {role} · Mã: {code}",
            OccurredAt = now
        });

        db.AccountAccessRequests.Add(entity);

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(AccessSubmitOutcome.Created, entity.Id);
        }
        catch (DbUpdateException)
        {
            return new(AccessSubmitOutcome.DuplicatePending, Errors: new Dictionary<string, string> { { "", DuplicatePendingMessage } });
        }
    }

    public async Task<AccessRequestCounts> CountsAsync(string actor, CancellationToken ct = default)
    {
        await RequireAdminUserAsync(actor, ct);
        var active = db.AccountAccessRequests.AsNoTracking().Where(r => !r.IsDeleted);
        var pending = await active.CountAsync(r => r.Status == AccountAccessRequestStatus.Pending, ct);
        var approved = await active.CountAsync(r => r.Status == AccountAccessRequestStatus.Approved, ct);
        var rejected = await active.CountAsync(r => r.Status == AccountAccessRequestStatus.Rejected, ct);
        return new(pending + approved + rejected, pending, approved, rejected);
    }

    public async Task<PageResult<AccessRequestRow>> ListAsync(string actor, AccessRequestQuery query, CancellationToken ct = default)
    {
        await RequireAdminUserAsync(actor, ct);
        if (query.Search?.Length > 128 ||
            query.Status is not ("all" or "pending" or "approved" or "rejected") ||
            query.Role is not ("all" or "Student" or "Faculty"))
            throw new ManagementInputException("Bộ lọc yêu cầu cấp tài khoản không hợp lệ.");

        var rows = db.AccountAccessRequests.AsNoTracking()
            .Include(r => r.Department)
            .Where(r => !r.IsDeleted);

        if (query.Status != "all")
        {
            var status = query.Status switch
            {
                "pending" => AccountAccessRequestStatus.Pending,
                "approved" => AccountAccessRequestStatus.Approved,
                _ => AccountAccessRequestStatus.Rejected
            };
            rows = rows.Where(r => r.Status == status);
        }

        if (query.Role != "all")
            rows = rows.Where(r => r.RequestedRole == query.Role);

        if (query.DepartmentId.HasValue)
            rows = rows.Where(r => r.DepartmentId == query.DepartmentId.Value);

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var upperSearch = search.ToUpperInvariant();
            rows = rows.Where(r =>
                r.FullName.ToUpper().Contains(upperSearch) ||
                r.NormalizedEmail.Contains(upperSearch) ||
                r.NormalizedAcademicCode.Contains(upperSearch) ||
                (r.ReviewedByDisplay != null && r.ReviewedByDisplay.ToUpper().Contains(upperSearch)));
        }

        var ordered = rows
            .OrderBy(r => r.Status)
            .ThenByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Select(r => new AccessRequestRow(
                r.Id,
                r.FullName,
                r.Email,
                r.RequestedRole,
                r.AcademicCode,
                r.DepartmentId,
                r.Department != null ? r.Department.Code : null,
                r.Department != null ? r.Department.Name : null,
                r.Status,
                r.VerificationStatus,
                r.VerificationSummary,
                r.CreatedAt,
                r.ReviewedAt,
                r.ReviewedByDisplay,
                r.RejectionReason,
                r.CreatedUserId,
                r.LinkedProfileId,
                (r.UpdatedAt ?? r.CreatedAt).Ticks.ToString(CultureInfo.InvariantCulture),
                null,
                null,
                null));

        var page = await QueryPaging.ReadAsync(ordered, Math.Max(1, query.Page), 15, ct);
        if (page.Rows.Count == 0)
            return page;

        var requestIds = page.Rows.Select(r => (Guid?)r.Id).ToArray();
        var userIds = page.Rows.Where(r => !string.IsNullOrEmpty(r.CreatedUserId)).Select(r => r.CreatedUserId!).Distinct().ToArray();
        var deliveries = await db.EmailDeliveries.AsNoTracking()
            .Where(e => !e.IsDeleted &&
                        ((e.AccessRequestId != null && requestIds.Contains(e.AccessRequestId)) ||
                         (e.TargetUserId != null && userIds.Contains(e.TargetUserId) &&
                          (e.NotificationKind == EmailNotificationKind.AccountApprovalAndActivation ||
                           e.NotificationKind == EmailNotificationKind.ActivationResend))))
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new { e.AccessRequestId, e.TargetUserId, e.Status, Timestamp = e.SentAt ?? e.CreatedAt, e.FailureReason })
            .ToListAsync(ct);

        var enriched = page.Rows.Select(r =>
        {
            var latest = deliveries.FirstOrDefault(d =>
                d.AccessRequestId == r.Id ||
                (!string.IsNullOrEmpty(r.CreatedUserId) && d.TargetUserId == r.CreatedUserId));
            return latest == null
                ? r
                : r with
                {
                    LastEmailStatus = latest.Status,
                    LastEmailAt = latest.Timestamp,
                    LastEmailFailureReason = latest.FailureReason
                };
        }).ToArray();

        return new PageResult<AccessRequestRow>(enriched, page.Total, page.Number, page.Size);
    }

    public async Task<AccessRequestDetails?> DetailsAsync(string actor, Guid id, CancellationToken ct = default)
    {
        await RequireAdminUserAsync(actor, ct);
        var req = await db.AccountAccessRequests.AsNoTracking()
            .Include(r => r.Department)
            .SingleOrDefaultAsync(r => r.Id == id && !r.IsDeleted, ct);
        if (req == null) return null;

        var verification = await EvaluateVerificationAsync(req, null, null, ct);

        var events = await db.AccountAccessRequestEvents.AsNoTracking()
            .Where(e => e.RequestId == id && !e.IsDeleted)
            .OrderByDescending(e => e.OccurredAt)
            .ThenByDescending(e => e.CreatedAt)
            .Select(e => new AccessRequestEventRow(e.Id, e.EventType, e.ActorDisplay, e.Summary, e.Detail, e.OccurredAt))
            .ToListAsync(ct);

        var requestEntityId = id.ToString();
        var userEntityId = req.CreatedUserId;
        var audits = await db.AuditLogs.AsNoTracking()
            .Where(a => !a.IsDeleted &&
                        ((a.EntityName == "AccountAccessRequest" && a.EntityId == requestEntityId) ||
                         (userEntityId != null && a.EntityName == "AppUser" && a.EntityId == userEntityId)))
            .OrderByDescending(a => a.CreatedAt)
            .Take(25)
            .Select(a => new AccessRequestAuditRow(a.Id, a.Action, a.UserId, a.CreatedAt, a.Changes))
            .ToListAsync(ct);

        var emailDeliveries = await notifications.GetForAccessRequestAsync(id, req.CreatedUserId, ct);
        var targetHasPassword = false;
        var targetActive = false;
        if (!string.IsNullOrEmpty(req.CreatedUserId))
        {
            var createdUser = await users.FindByIdAsync(req.CreatedUserId);
            if (createdUser != null)
            {
                targetActive = createdUser.IsActive;
                targetHasPassword = await users.HasPasswordAsync(createdUser);
            }
        }

        return new(
            MapRow(req),
            req.Note,
            req.VerifiedByDisplay,
            req.VerifiedAt,
            verification,
            events,
            audits,
            emailDeliveries,
            targetHasPassword,
            targetActive);
    }

    public async Task<AccessActionResult> VerifyAsync(string actor, Guid id, string expectedVersion, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        var admin = await RequireAdminUserAsync(actor, ct);

        var req = await db.AccountAccessRequests
            .Include(r => r.Department)
            .SingleOrDefaultAsync(r => r.Id == id && !r.IsDeleted, ct);
        if (req == null) return new(AcademicOutcome.Missing);
        if (VersionToken(req) != expectedVersion || req.Status != AccountAccessRequestStatus.Pending)
            return new(AcademicOutcome.Conflict, Message: "Yêu cầu đã được cập nhật hoặc xử lý trước đó. Vui lòng tải lại trang.");

        var verification = await EvaluateVerificationAsync(req, null, null, ct);
        var now = DateTime.UtcNow;
        var actorDisplay = FormatActor(admin);

        req.VerificationStatus = verification.CanApprove
            ? AccountAccessVerificationStatus.Verified
            : AccountAccessVerificationStatus.NeedsAttention;
        req.VerifiedAt = now;
        req.VerifiedByUserId = admin.Id;
        req.VerifiedByDisplay = actorDisplay;
        req.VerificationSummary = Truncate(verification.Summary, 500);
        req.UpdatedAt = AcademicValidation.NextVersion(req.UpdatedAt);

        db.AccountAccessRequestEvents.Add(new AccountAccessRequestEvent
        {
            Id = Guid.NewGuid(),
            RequestId = req.Id,
            CreatedAt = now,
            IsDeleted = false,
            EventType = "Verified",
            ActorUserId = admin.Id,
            ActorDisplay = actorDisplay,
            Summary = verification.CanApprove
                ? "Xác minh hồ sơ đạt điều kiện phê duyệt"
                : "Xác minh hồ sơ phát hiện điểm không khớp",
            Detail = Truncate(verification.Summary, 1000),
            OccurredAt = now
        });

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            IsDeleted = false,
            UserId = admin.Id,
            Action = "VerifyAccessRequest",
            EntityName = "AccountAccessRequest",
            EntityId = req.Id.ToString(),
            Changes = JsonSerializer.Serialize(new
            {
                RequestId = req.Id,
                req.RequestedRole,
                req.AcademicCode,
                Passed = verification.CanApprove,
                verification.MatchedProfileId,
                verification.Summary
            }, AuditJsonOptions)
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(
                AcademicOutcome.Saved,
                Message: verification.CanApprove
                    ? "Đã xác minh hồ sơ: thông tin khớp và sẵn sàng phê duyệt."
                    : "Đã lưu kết quả xác minh: hồ sơ chưa đủ điều kiện phê duyệt.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(AcademicOutcome.Conflict, Message: "Yêu cầu vừa được cập nhật đồng thời. Vui lòng tải lại.");
        }
    }

    public async Task<AccessActionResult> ApproveAsync(string actor, ApproveAccessRequestCommand command, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        var admin = await RequireAdminUserAsync(actor, ct);

        var req = await db.AccountAccessRequests
            .Include(r => r.Department)
            .SingleOrDefaultAsync(r => r.Id == command.RequestId && !r.IsDeleted, ct);
        if (req == null) return new(AcademicOutcome.Missing);

        if (VersionToken(req) != command.ExpectedVersion || req.Status != AccountAccessRequestStatus.Pending)
            return new(AcademicOutcome.Conflict, Message: "Yêu cầu này đã được xử lý hoặc thay đổi phiên bản. Vui lòng tải lại trang.");

        if (string.IsNullOrWhiteSpace(command.AdminPassword) || !await users.CheckPasswordAsync(admin, command.AdminPassword))
        {
            return new(
                AcademicOutcome.Invalid,
                Message: "Xác thực quản trị viên không thành công.",
                Errors: new Dictionary<string, string> { { "AdminPassword", "Mật khẩu hiện tại của quản trị viên không chính xác." } });
        }

        var verification = await EvaluateVerificationAsync(req, command.FirstName, command.LastName, ct);
        if (!verification.CanApprove || !verification.MatchedProfileId.HasValue)
        {
            return new(
                AcademicOutcome.Invalid,
                Message: "Không thể phê duyệt do hồ sơ chưa vượt qua kiểm tra đối chiếu: " + verification.Summary,
                Errors: new Dictionary<string, string> { { "", verification.Summary } });
        }

        var created = await accounts.CreateAsync(
            admin.Id,
            new AccountCreate(
                req.Email,
                verification.SuggestedFirstName,
                verification.SuggestedLastName,
                req.RequestedRole,
                verification.MatchedProfileId.Value),
            ct);

        if (created.Result.Outcome != AcademicOutcome.Saved || string.IsNullOrEmpty(created.UserId))
        {
            return new(
                AcademicOutcome.Invalid,
                Message: "Không thể khởi tạo và liên kết tài khoản.",
                Errors: created.Result.Errors);
        }

        var now = DateTime.UtcNow;
        var actorDisplay = FormatActor(admin);

        if (req.VerificationStatus == AccountAccessVerificationStatus.NotChecked || req.VerificationStatus == AccountAccessVerificationStatus.NeedsAttention)
        {
            req.VerificationStatus = AccountAccessVerificationStatus.Verified;
            req.VerifiedAt = now;
            req.VerifiedByUserId = admin.Id;
            req.VerifiedByDisplay = actorDisplay;
            req.VerificationSummary = Truncate(verification.Summary, 500);
        }

        req.Status = AccountAccessRequestStatus.Approved;
        req.ReviewedByUserId = admin.Id;
        req.ReviewedByDisplay = actorDisplay;
        req.ReviewedAt = now;
        req.RejectionReason = null;
        req.CreatedUserId = created.UserId;
        req.LinkedProfileId = verification.MatchedProfileId.Value;
        req.UpdatedAt = AcademicValidation.NextVersion(req.UpdatedAt);

        db.AccountAccessRequestEvents.Add(new AccountAccessRequestEvent
        {
            Id = Guid.NewGuid(),
            RequestId = req.Id,
            CreatedAt = now,
            IsDeleted = false,
            EventType = "Approved",
            ActorUserId = admin.Id,
            ActorDisplay = actorDisplay,
            Summary = "Phê duyệt yêu cầu, tạo tài khoản và liên kết hồ sơ",
            Detail = $"Email: {req.Email} · Vai trò: {req.RequestedRole} · Hồ sơ: {verification.MatchedCode}",
            OccurredAt = now
        });

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            IsDeleted = false,
            UserId = admin.Id,
            Action = "ApproveAccessRequest",
            EntityName = "AccountAccessRequest",
            EntityId = req.Id.ToString(),
            Changes = JsonSerializer.Serialize(new
            {
                RequestId = req.Id,
                req.Email,
                req.RequestedRole,
                req.AcademicCode,
                CreatedUserId = created.UserId,
                LinkedProfileId = verification.MatchedProfileId.Value,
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
            return new(AcademicOutcome.Conflict, Message: "Phát hiện thao tác phê duyệt đồng thời. Thao tác đã được hủy an toàn.");
        }

        // Send approval + activation email strictly AFTER committing the approved account, so failed email never rolls back the account.
        var deptDisplay = req.Department != null
            ? $"{req.Department.Code} · {req.Department.Name}"
            : string.IsNullOrEmpty(verification.MatchedDepartmentCode)
                ? null
                : $"{verification.MatchedDepartmentCode} · {verification.MatchedDepartmentName}";

        EmailDispatchResult? emailResult = null;
        // A just-approved account is already visible to another Admin. Keep the first issue
        // and send together so that a resend cannot replace its stamp while SMTP is in flight.
        await using var activationLease = await NotificationDispatchLock.TryAcquireAsync(db, $"activation:{created.UserId}", ct);
        if (activationLease == null || await db.EmailDeliveries.AsNoTracking().AnyAsync(e =>
                !e.IsDeleted && e.TargetUserId == created.UserId && e.NotificationKind == EmailNotificationKind.ActivationResend, ct))
            return new(AcademicOutcome.Saved, Message: "Đã phê duyệt tài khoản. Vui lòng xem lượt cấp lại liên kết kích hoạt trong lịch sử gửi.", CreatedUserId: created.UserId);
        var createdUser = await users.FindByIdAsync(created.UserId);
        if (createdUser != null)
        {
            var setup = await accounts.IssueSetupAsync(admin.Id, createdUser.Id, createdUser.ConcurrencyStamp ?? "", ct);
            if (setup != null && command.PublicOrigin is not null)
            {
                var displayName = $"{createdUser.FirstName} {createdUser.LastName}".Trim();
                if (string.IsNullOrEmpty(displayName))
                    displayName = req.FullName;

                emailResult = await notifications.SendApprovalActivationEmailAsync(
                    admin.Id,
                    actorDisplay,
                    req.Id,
                    setup.UserId,
                    setup.Token,
                    req.Email,
                    displayName,
                    req.RequestedRole,
                    req.AcademicCode,
                    deptDisplay,
                    command.PublicOrigin,
                    ct);
            }
        }

        var outcomeMessage = emailResult?.Outcome switch
        {
            EmailDispatchOutcome.Sent => $"Đã phê duyệt yêu cầu, tạo tài khoản và gửi email kích hoạt tới {req.Email}.",
            EmailDispatchOutcome.Failed => emailResult.Message,
            _ => "Đã phê duyệt yêu cầu, tạo tài khoản và liên kết hồ sơ thành công."
        };

        return new(
            AcademicOutcome.Saved,
            Message: outcomeMessage,
            CreatedUserId: created.UserId,
            EmailResult: emailResult);
    }

    public async Task<AccessActionResult> RejectAsync(string actor, RejectAccessRequestCommand command, CancellationToken ct = default)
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

        var req = await db.AccountAccessRequests
            .SingleOrDefaultAsync(r => r.Id == command.RequestId && !r.IsDeleted, ct);
        if (req == null) return new(AcademicOutcome.Missing);

        if (VersionToken(req) != command.ExpectedVersion || req.Status != AccountAccessRequestStatus.Pending)
            return new(AcademicOutcome.Conflict, Message: "Yêu cầu này đã được xử lý hoặc thay đổi phiên bản. Vui lòng tải lại trang.");

        var now = DateTime.UtcNow;
        var actorDisplay = FormatActor(admin);

        req.Status = AccountAccessRequestStatus.Rejected;
        req.ReviewedByUserId = admin.Id;
        req.ReviewedByDisplay = actorDisplay;
        req.ReviewedAt = now;
        req.RejectionReason = reason;
        req.UpdatedAt = AcademicValidation.NextVersion(req.UpdatedAt);

        db.AccountAccessRequestEvents.Add(new AccountAccessRequestEvent
        {
            Id = Guid.NewGuid(),
            RequestId = req.Id,
            CreatedAt = now,
            IsDeleted = false,
            EventType = "Rejected",
            ActorUserId = admin.Id,
            ActorDisplay = actorDisplay,
            Summary = "Từ chối yêu cầu cấp tài khoản",
            Detail = reason,
            OccurredAt = now
        });

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            IsDeleted = false,
            UserId = admin.Id,
            Action = "RejectAccessRequest",
            EntityName = "AccountAccessRequest",
            EntityId = req.Id.ToString(),
            Changes = JsonSerializer.Serialize(new
            {
                RequestId = req.Id,
                req.Email,
                req.RequestedRole,
                req.AcademicCode,
                Reason = reason,
                Reviewer = actorDisplay
            }, AuditJsonOptions)
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(AcademicOutcome.Conflict, Message: "Yêu cầu đã được cập nhật đồng thời. Vui lòng tải lại.");
        }

        EmailDispatchResult? emailResult = null;
        if (command.PublicOrigin is not null)
        {
            emailResult = await notifications.SendAccountRejectedEmailAsync(
                admin.Id,
                actorDisplay,
                req.Id,
                req.Email,
                req.FullName,
                req.RequestedRole,
                req.AcademicCode,
                reason,
                command.PublicOrigin,
                isManualRetry: false,
                ct);
        }

        var rejectMessage = emailResult?.Outcome switch
        {
            EmailDispatchOutcome.Sent => $"Đã từ chối yêu cầu và gửi email thông báo tới {req.Email}.",
            EmailDispatchOutcome.Failed => emailResult.Message,
            _ => "Đã từ chối yêu cầu cấp tài khoản."
        };

        return new(AcademicOutcome.Saved, Message: rejectMessage, EmailResult: emailResult);
    }

    public async Task<EmailDispatchResult> RetryRejectionEmailAsync(string actor, Guid id, string publicOrigin, CancellationToken ct = default)
    {
        var admin = await RequireAdminUserAsync(actor, ct);
        var req = await db.AccountAccessRequests.AsNoTracking()
            .SingleOrDefaultAsync(r => r.Id == id && !r.IsDeleted, ct);
        if (req == null || req.Status != AccountAccessRequestStatus.Rejected || string.IsNullOrWhiteSpace(req.RejectionReason))
            return new(EmailDispatchOutcome.InvalidState, "Chỉ gửi lại thông báo từ chối cho yêu cầu ở trạng thái Đã từ chối.");

        return await notifications.SendAccountRejectedEmailAsync(
            admin.Id,
            FormatActor(admin),
            req.Id,
            req.Email,
            req.FullName,
            req.RequestedRole,
            req.AcademicCode,
            req.RejectionReason,
            publicOrigin,
            isManualRetry: true,
            ct);
    }

    private async Task<AccessRequestVerification> EvaluateVerificationAsync(
        AccountAccessRequest req,
        string? overrideFirstName,
        string? overrideLastName,
        CancellationToken ct)
    {
        Guid? matchedProfileId = null;
        string? matchedCode = null;
        Guid? matchedDeptId = null;
        string? matchedDeptCode = null;
        string? matchedDeptName = null;
        bool matchedDeptDeleted = true;
        string? linkedUserId = null;
        bool ambiguousProfile = false;

        if (req.RequestedRole == "Student")
        {
            var matches = await db.Students.AsNoTracking()
                .Include(s => s.Department)
                .Where(s => !s.IsDeleted && s.StudentId.ToUpper() == req.NormalizedAcademicCode)
                .Take(2)
                .ToListAsync(ct);
            ambiguousProfile = matches.Count > 1;
            if (matches.Count == 1)
            {
                var p = matches[0];
                matchedProfileId = p.Id;
                matchedCode = p.StudentId;
                matchedDeptId = p.DepartmentId;
                matchedDeptCode = p.Department?.Code;
                matchedDeptName = p.Department?.Name;
                matchedDeptDeleted = p.Department?.IsDeleted ?? true;
                linkedUserId = p.UserId;
            }
        }
        else if (req.RequestedRole == "Faculty")
        {
            var matches = await db.Faculties.AsNoTracking()
                .Include(f => f.Department)
                .Where(f => !f.IsDeleted && f.FacultyId.ToUpper() == req.NormalizedAcademicCode)
                .Take(2)
                .ToListAsync(ct);
            ambiguousProfile = matches.Count > 1;
            if (matches.Count == 1)
            {
                var p = matches[0];
                matchedProfileId = p.Id;
                matchedCode = p.FacultyId;
                matchedDeptId = p.DepartmentId;
                matchedDeptCode = p.Department?.Code;
                matchedDeptName = p.Department?.Name;
                matchedDeptDeleted = p.Department?.IsDeleted ?? true;
                linkedUserId = p.UserId;
            }
        }

        var profileFound = matchedProfileId.HasValue;
        var profileDeptActive = profileFound && !matchedDeptDeleted;
        var departmentMatches = profileFound && (!req.DepartmentId.HasValue || matchedDeptId == req.DepartmentId.Value);
        var profileUnlinked = profileFound && string.IsNullOrEmpty(linkedUserId);

        string? existingProfileEmail = null;
        if (!string.IsNullOrEmpty(linkedUserId))
        {
            existingProfileEmail = await db.Users.AsNoTracking()
                .Where(u => u.Id == linkedUserId)
                .Select(u => u.Email ?? u.UserName)
                .SingleOrDefaultAsync(ct);
        }

        var existingEmailUser = await db.Users.AsNoTracking()
            .Where(u => u.NormalizedEmail == req.NormalizedEmail || u.NormalizedUserName == req.NormalizedEmail)
            .Select(u => new { u.Id, Email = u.Email ?? u.UserName })
            .FirstOrDefaultAsync(ct);
        var emailAvailable = existingEmailUser == null;

        var isApprovedProvision = req.Status == AccountAccessRequestStatus.Approved && !string.IsNullOrEmpty(req.CreatedUserId);
        var linkedToApprovedUser = isApprovedProvision && linkedUserId == req.CreatedUserId;
        var emailOwnedByApprovedUser = isApprovedProvision && existingEmailUser?.Id == req.CreatedUserId;

        string suggestedFirst;
        string suggestedLast;
        bool hasValidName;
        if (!string.IsNullOrWhiteSpace(overrideFirstName) || !string.IsNullOrWhiteSpace(overrideLastName))
        {
            suggestedFirst = AccessRequestFormatting.CollapseWhitespace(overrideFirstName);
            suggestedLast = AccessRequestFormatting.CollapseWhitespace(overrideLastName);
            hasValidName = suggestedFirst.Length is >= 1 and <= 128 && suggestedLast.Length is >= 1 and <= 128;
        }
        else
        {
            hasValidName = AccessRequestFormatting.TrySplitVietnameseFullName(req.FullName, out suggestedFirst, out suggestedLast);
        }

        var roleExists = await roles.RoleExistsAsync(req.RequestedRole);

        var checks = new List<VerificationCheckItem>
        {
            new(
                "profile",
                $"Hồ sơ {req.RequestedRole} theo mã học vụ",
                profileFound && !ambiguousProfile,
                ambiguousProfile
                    ? $"Phát hiện nhiều hồ sơ trùng mã {req.AcademicCode}."
                    : profileFound
                        ? $"Khớp hồ sơ {matchedCode}."
                        : $"Không tìm thấy hồ sơ {req.RequestedRole} hoạt động với mã {req.AcademicCode}."),
            new(
                "department-active",
                "Khoa quản lý hồ sơ hoạt động",
                profileDeptActive,
                !profileFound
                    ? "Chưa có hồ sơ để kiểm tra khoa."
                    : profileDeptActive
                        ? $"{matchedDeptCode} · {matchedDeptName}"
                        : "Khoa của hồ sơ hiện không khả dụng hoặc đã ẩn."),
            new(
                "department-match",
                "Đối chiếu khoa trong yêu cầu",
                departmentMatches,
                !profileFound
                    ? "Chưa thể đối chiếu do thiếu hồ sơ."
                    : departmentMatches
                        ? (req.DepartmentId.HasValue ? $"Khớp khoa {matchedDeptCode} · {matchedDeptName}." : "Không yêu cầu khoa cụ thể.")
                        : $"Yêu cầu chọn khoa khác với khoa {matchedDeptCode} · {matchedDeptName} trên hồ sơ."),
            new(
                "unlinked",
                linkedToApprovedUser ? "Hồ sơ đã liên kết cho yêu cầu này" : "Hồ sơ chưa liên kết tài khoản khác",
                profileUnlinked || linkedToApprovedUser,
                !profileFound
                    ? "Chưa thể kiểm tra liên kết."
                    : linkedToApprovedUser
                        ? $"Đã liên kết chính xác với tài khoản {existingProfileEmail ?? req.Email}."
                        : profileUnlinked
                            ? "Hồ sơ sẵn sàng để liên kết tài khoản mới."
                            : $"Hồ sơ đã liên kết với tài khoản {existingProfileEmail ?? linkedUserId}."),
            new(
                "email",
                emailOwnedByApprovedUser ? "Tài khoản Identity đã tạo từ yêu cầu này" : "Email chưa tồn tại trong Identity",
                emailAvailable || emailOwnedByApprovedUser,
                emailOwnedByApprovedUser
                    ? $"Tài khoản {req.Email} đã được khởi tạo từ yêu cầu này."
                    : emailAvailable
                        ? $"Email {req.Email} khả dụng."
                        : $"Email {req.Email} đã được sử dụng bởi tài khoản {existingEmailUser!.Email}."),
            new(
                "identity",
                "Họ tên & vai trò hệ thống hợp lệ",
                hasValidName && roleExists,
                hasValidName && roleExists
                    ? $"Tên hiển thị: {suggestedFirst} {suggestedLast} · Vai trò: {req.RequestedRole}"
                    : "Cần tách tên hợp lệ (1–128 ký tự mỗi phần) và vai trò tồn tại trong hệ thống.")
        };

        var isApprovedAlready = req.Status == AccountAccessRequestStatus.Approved;
        var canApprove = req.Status == AccountAccessRequestStatus.Pending &&
                         profileFound && !ambiguousProfile &&
                         profileDeptActive && departmentMatches &&
                         profileUnlinked && emailAvailable &&
                         hasValidName && roleExists;

        var failed = checks.Where(c => !c.Passed).Select(c => c.Detail).ToList();
        var summary = isApprovedAlready
            ? $"Đã phê duyệt và liên kết với hồ sơ {matchedCode ?? req.AcademicCode}."
            : canApprove
                ? $"Hợp lệ: khớp hồ sơ {req.RequestedRole} {matchedCode} ({matchedDeptCode} · {matchedDeptName}), email khả dụng."
                : failed.FirstOrDefault() ?? "Hồ sơ chưa đạt điều kiện phê duyệt.";

        return new(
            profileFound && !ambiguousProfile,
            profileDeptActive,
            departmentMatches,
            profileUnlinked,
            emailAvailable,
            hasValidName && roleExists,
            canApprove,
            matchedProfileId,
            matchedCode,
            matchedDeptId,
            matchedDeptCode,
            matchedDeptName,
            existingProfileEmail ?? existingEmailUser?.Email,
            suggestedFirst,
            suggestedLast,
            summary,
            checks);
    }
}
