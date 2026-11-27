using System.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SIMS.Application.Accounts;
using SIMS.Persistence;
using SIMS.Persistence.Identity;

namespace SIMS.AdminPasswordReset;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        var committed = false;
        try
        {
            var (mode, promptMode) = ResetTarget.RequireDevelopment(args);
            if (mode == ResetMode.TestInput)
            {
                return HiddenPasswordTests.Run();
            }

            var unlockAdmin = mode == ResetMode.UnlockAdminAndReset;
            var isVerify = mode == ResetMode.VerifyPassword;
            // Deliberately exclude environment/command-line connection and credential overrides.
            var configuration = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.Development.json", optional: false, reloadOnChange: false).Build();
            ResetTarget.ValidateConnection(configuration);

            Console.WriteLine("SIMS — đặt lại mật khẩu chung cho ba tài khoản demo (Development/local)");
            Console.WriteLine($"SQL Server: {ResetTarget.Server}\nDatabase: {ResetTarget.Database}");
            foreach (var target in ResetTarget.Accounts) Console.WriteLine($" - {target.Email} | {target.Role}");
            Console.WriteLine("Windows Authentication; Encrypt=True; cấu hình chứng chỉ local theo Development.");
            Console.WriteLine("Chưa ghi dữ liệu. Đang kiểm tra tài khoản và quyền...");

            var services = new ServiceCollection();
            services.AddLogging(logging => logging.ClearProviders());
            services.AddPersistence(configuration, isDevelopment: true);
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            await using var scope = provider.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await ResetTarget.RequireConnectedDatabase(db);

            var snapshots = new Dictionary<string, AccountSnapshot>(StringComparer.Ordinal);
            var initialAccounts = new List<AppUser>();
            var refused = false;
            foreach (var target in ResetTarget.Accounts)
            {
                try
                {
                    var initial = await RequireAccount(users, roles, target, unlockAdmin, isVerify, showStatus: true);
                    snapshots.Add(target.Email, TakeSnapshot(initial));
                    initialAccounts.Add(initial);
                }
                catch (ResetRefused error)
                {
                    refused = true;
                    Console.WriteLine($"{target.Email}: {error.Message}");
                }
            }
            if (refused) throw new ResetRefused("Có tài khoản chưa hợp lệ; dừng cả lô, chưa ghi dữ liệu.");
            if (snapshots.Values.Select(row => row.Id).Distinct(StringComparer.Ordinal).Count() != ResetTarget.Accounts.Count)
                throw new ResetRefused("Các email không xác định ba tài khoản khác nhau; dừng thao tác.");
            Console.WriteLine(unlockAdmin
                ? "Ba tài khoản đúng email/role và IsActive=True; chỉ lockout của Admin được phép xử lý sau xác nhận riêng."
                : isVerify
                ? "Ba tài khoản đúng email/role và IsActive=True; sẵn sàng đối chiếu mật khẩu chỉ đọc."
                : "Đã kiểm tra đủ ba tài khoản: email duy nhất, đúng role, IsActive=True, không bị khóa.");
            if (mode == ResetMode.Check)
            {
                Console.WriteLine("Chỉ đọc trạng thái; chưa nhập mật khẩu, chưa mở giao dịch ghi hoặc đặt lại mật khẩu.");
                return 0;
            }

            if (mode == ResetMode.VerifyPassword)
            {
                var verifyPolicy = scope.ServiceProvider.GetRequiredService<AccountPasswordPolicy>();
                return VerifyPasswords(initialAccounts, hasher, verifyPolicy, promptMode);
            }

            if (unlockAdmin)
            {
                Console.WriteLine($"Chỉ mở khóa {ResetTarget.AdminEmail} trên {ResetTarget.Server}/{ResetTarget.Database} qua UserManager.");
                Console.WriteLine("Sẽ xóa LockoutEnd và đưa AccessFailedCount về 0; giữ LockoutEnabled, role và IsActive.");
                Console.WriteLine($"Để cho phép mở khóa Admin, nhập chính xác: {ResetTarget.UnlockConfirmation}");
                Console.Write("Xác nhận mở khóa: ");
                if (!string.Equals(Console.ReadLine(), ResetTarget.UnlockConfirmation, StringComparison.Ordinal))
                    throw new ResetRefused("Đã hủy xác nhận mở khóa; chưa ghi dữ liệu.");
                Console.WriteLine("Đã nhận xác nhận mở khóa; chưa ghi. Chỉ thực hiện cùng giao dịch đặt mật khẩu sau xác nhận cuối.");
            }

            var policy = scope.ServiceProvider.GetRequiredService<AccountPasswordPolicy>();
            Console.WriteLine($"\nNhập một mật khẩu dùng chung cho cả ba tài khoản ({policy.MinimumLength}–{policy.MaximumLength} ký tự):");
            var password = HiddenPassword.Read(policy.MaximumLength, promptMode);
            foreach (var user in initialAccounts)
            foreach (var validator in users.PasswordValidators)
            {
                var validation = await validator.ValidateAsync(users, user, password);
                if (!validation.Succeeded)
                    throw new ResetRefused("Mật khẩu không đạt policy Development; chưa ghi dữ liệu.");
            }
            Console.WriteLine($"\nSắp đặt lại cả ba mật khẩu trên {ResetTarget.Server}/{ResetTarget.Database} trong cùng giao dịch.");
            Console.WriteLine("Identity sẽ cập nhật mật khẩu và security/concurrency stamps. Không đổi role, IsActive hoặc dữ liệu học vụ.");
            Console.WriteLine(unlockAdmin
                ? "Giao dịch gồm mở khóa Admin đã xác nhận; không mở khóa Faculty/Student hoặc tắt lockout."
                : "Không thay đổi trạng thái khóa tài khoản.");
            Console.WriteLine("Dùng cùng mật khẩu vừa nhập cho ba email/role đã liệt kê. Mật khẩu không được in hoặc ghi log.");
            Console.WriteLine($"Xác nhận database và cả ba tài khoản bằng cách nhập chính xác: {ResetTarget.Confirmation}");
            Console.Write("Xác nhận: ");
            if (!string.Equals(Console.ReadLine(), ResetTarget.Confirmation, StringComparison.Ordinal))
                throw new ResetRefused("Đã hủy xác nhận; chưa ghi dữ liệu.");

            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            db.ChangeTracker.Clear();
            var accounts = new List<(DemoAccount Target, AppUser User)>();
            foreach (var target in ResetTarget.Accounts)
            {
                var current = await RequireAccount(users, roles, target, unlockAdmin);
                var snapshot = snapshots[target.Email];
                if (TakeSnapshot(current) != snapshot)
                    throw new ResetRefused($"{target.Email} đã thay đổi sau kiểm tra; chưa đặt lại bộ mật khẩu. Chạy lại công cụ.");
                accounts.Add((target, current));
            }
            // Revalidate every account before the first write; a failure unwinds the outer transaction.
            if (unlockAdmin)
            {
                var admin = accounts.Single(account => account.Target.Email == ResetTarget.AdminEmail);
                await UnlockAdmin(users, admin.User);
            }
            foreach (var account in accounts)
            {
                var token = await users.GeneratePasswordResetTokenAsync(account.User);
                var result = await users.ResetPasswordAsync(account.User, token, password);
                if (!result.Succeeded) throw new ResetRefused($"Identity từ chối cập nhật {account.Target.Email}; không commit bộ mật khẩu. Không có mật khẩu nào được hiển thị.");
            }
            await transaction.CommitAsync();
            committed = true;
            Console.WriteLine(unlockAdmin ? "Đã commit mở khóa Admin và cả ba mật khẩu:" : "Đã commit cả ba mật khẩu:");
            foreach (var target in ResetTarget.Accounts)
                Console.WriteLine($"{target.Email,-20} | {target.Role,-13} | Đã đặt lại thành công");
            if (unlockAdmin) Console.WriteLine($"{ResetTarget.AdminEmail}: LockoutEnd=null | AccessFailedCount=0 | LockedOut=False");
            Console.WriteLine("Đăng xuất phiên cũ (nếu có), mở /Account/Login và dùng mật khẩu vừa nhập.");
            return 0;
        }
        catch (ResetRefused error) { Console.Error.WriteLine(error.Message); return 2; }
        catch (OperationCanceledException) { Console.Error.WriteLine("Đã hủy thao tác."); return 2; }
        catch (Exception)
        {
            // Never log exception details or secret values, even after a partial terminal-write failure.
            Console.Error.WriteLine(committed
                ? "Đã commit các thay đổi đã xác nhận nhưng không hoàn tất hiển thị trạng thái terminal."
                : "Không thể xác nhận hoàn tất. Kiểm tra kết nối/quyền Windows. Nếu lỗi xảy ra khi commit, kiểm tra trạng thái trước khi chạy lại; công cụ không tự retry hoặc hiển thị mật khẩu khi chưa xác nhận commit.");
            return 1;
        }
    }

    private static int VerifyPasswords(
        IReadOnlyList<AppUser> initialAccounts,
        IPasswordHasher<AppUser> hasher,
        AccountPasswordPolicy policy,
        InputPromptMode promptMode)
    {
        Console.WriteLine("\n=== CHẾ ĐỘ KIỂM TRA MẬT KHẨU (CHỈ ĐỌC / READ-ONLY) ===");
        Console.WriteLine("Không mở transaction ghi, không gọi PasswordSignInAsync, không tăng AccessFailedCount.");
        Console.WriteLine("Kiểm tra thuần túy qua IPasswordHasher<AppUser>.VerifyHashedPassword (không cập nhật hash ngoài ý muốn).\n");

        var password = HiddenPassword.Read(policy.MaximumLength, promptMode);
        if (password.Length < policy.MinimumLength)
        {
            Console.WriteLine($"\nCảnh báo: Mật khẩu nhập vào có độ dài {password.Length} (< {policy.MinimumLength} ký tự theo policy Development).");
        }

        Console.WriteLine("\nKết quả đối chiếu qua IPasswordHasher<AppUser>.VerifyHashedPassword:");
        var allMatched = true;
        foreach (var initial in initialAccounts)
        {
            var hash = initial.PasswordHash ?? string.Empty;
            var isMatch = hasher.VerifyHashedPassword(initial, hash, password) != PasswordVerificationResult.Failed;
            if (!isMatch) allMatched = false;
            var status = isMatch ? "MATCH" : "MISMATCH";
            Console.WriteLine($" - {initial.Email,-20} | {status}");

            if (!isMatch)
            {
                if (hasher.VerifyHashedPassword(initial, hash, password + "\r") != PasswordVerificationResult.Failed)
                    Console.WriteLine($"   [Chẩn đoán] {initial.Email}: Khớp nếu có ký tự \\r (Carriage Return) ở cuối chuỗi.");
                if (password != password.Trim() && hasher.VerifyHashedPassword(initial, hash, password.Trim()) != PasswordVerificationResult.Failed)
                    Console.WriteLine($"   [Chẩn đoán] {initial.Email}: Khớp nếu loại bỏ khoảng trắng thừa đầu/cuối.");
            }
        }

        if (allMatched)
        {
            Console.WriteLine("\nKết luận: Cả ba tài khoản đều MATCH với mật khẩu vừa nhập!");
            Console.WriteLine("Mật khẩu trong SIMSDb hoàn toàn chính xác. Vấn đề đăng nhập thất bại nằm ở luồng HTTP/Session.");
        }
        else
        {
            Console.WriteLine("\nKết luận: Phát hiện MISMATCH.");
            Console.WriteLine("Mật khẩu bạn vừa nhập KHÔNG KHỚP với PasswordHash hiện tại trong SIMSDb.");
            Console.WriteLine("Nguyên nhân: Chuỗi ký tự bạn nhập lúc reset khác với chuỗi này (thường do chế độ gõ IME hoặc phím điều khiển ẩn).");
            Console.WriteLine("Đề xuất: Sử dụng --unlock-admin với Hộp thoại Windows an toàn để đặt lại mật khẩu chuẩn xác.");
        }
        return allMatched ? 0 : 1;
    }

    private static async Task<AppUser> RequireAccount(UserManager<AppUser> users, RoleManager<IdentityRole> roles,
        DemoAccount target, bool allowAdminUnlock = false, bool allowLockedAccounts = false, bool showStatus = false)
    {
        var normalized = users.NormalizeEmail(target.Email);
        var matches = await users.Users.Where(user => user.NormalizedEmail == normalized || user.Email == target.Email).OrderBy(user => user.Id).Take(2).ToListAsync();
        if (matches.Count != 1 || !string.Equals(matches[0].Email, target.Email, StringComparison.OrdinalIgnoreCase))
            throw new ResetRefused($"Không tìm thấy duy nhất tài khoản {target.Email}; dừng cả lô, không tự tạo hoặc gộp tài khoản.");
        var user = matches[0];
        var lockedOut = await users.IsLockedOutAsync(user);
        if (showStatus)
        {
            var lockoutEnd = await users.GetLockoutEndDateAsync(user);
            var failedCount = await users.GetAccessFailedCountAsync(user);
            var lockoutEnabled = await users.GetLockoutEnabledAsync(user);
            Console.WriteLine($"{target.Email} | IsActive={user.IsActive} | LockedOut={lockedOut} | LockoutEnabled={lockoutEnabled}");
            Console.WriteLine($"  LockoutEnd(UTC)={lockoutEnd?.ToUniversalTime().ToString("O") ?? "null"} | AccessFailedCount={failedCount}");
        }
        var assignedRoles = await users.GetRolesAsync(user);
        if (!await roles.RoleExistsAsync(target.Role) || assignedRoles.Count != 1 || !assignedRoles[0].Equals(target.Role, StringComparison.Ordinal))
            throw new ResetRefused($"{target.Email} phải có duy nhất role {target.Role}. Công cụ không gán/gỡ quyền để tạo demo.");
        if (!user.IsActive) throw new ResetRefused($"{target.Email}: IsActive=False; không tự kích hoạt tài khoản.");
        if (lockedOut && !allowLockedAccounts && !(allowAdminUnlock && target.Email == ResetTarget.AdminEmail))
            throw new ResetRefused(target.Email == ResetTarget.AdminEmail
                ? $"{target.Email} đang bị khóa; dùng --unlock-admin trong terminal và xác nhận đúng tài khoản/database."
                : $"{target.Email} đang bị khóa; CLI không mở khóa Faculty hoặc Student.");
        return user;
    }

    private static async Task UnlockAdmin(UserManager<AppUser> users, AppUser admin)
    {
        if (!string.Equals(admin.Email, ResetTarget.AdminEmail, StringComparison.OrdinalIgnoreCase) || !admin.IsActive)
            throw new ResetRefused("Không xác định đúng Admin active đã được xác nhận; hủy cả giao dịch.");
        var unlock = await users.SetLockoutEndDateAsync(admin, null);
        if (!unlock.Succeeded) throw new ResetRefused("UserManager từ chối xóa LockoutEnd của Admin; hủy cả giao dịch, không tự đổi LockoutEnabled.");
        var resetFailures = await users.ResetAccessFailedCountAsync(admin);
        if (!resetFailures.Succeeded) throw new ResetRefused("UserManager từ chối reset AccessFailedCount của Admin; hủy cả giao dịch.");
        if (await users.GetLockoutEndDateAsync(admin) is not null ||
            await users.GetAccessFailedCountAsync(admin) != 0 || await users.IsLockedOutAsync(admin))
            throw new ResetRefused("Trạng thái mở khóa Admin chưa hợp lệ; hủy cả giao dịch.");
    }

    private static AccountSnapshot TakeSnapshot(AppUser user)
        => new(user.Id, user.ConcurrencyStamp, user.LockoutEnd, user.AccessFailedCount, user.LockoutEnabled);

    private sealed record AccountSnapshot(string Id, string? Version, DateTimeOffset? LockoutEnd,
        int AccessFailedCount, bool LockoutEnabled);
}
