# Phase 3 – Email và thông báo tài khoản

Ngày 05/12/2026, nhánh `feature/account-management-workflow`. Đã tiếp quản 55 tệp có thay đổi hoặc chưa được Git theo dõi. Antigravity đã triển khai dịch vụ gửi, mẫu thư tiếng Việt, lịch sử gửi, migration và các màn hình quản trị. Lượt xác minh dùng lại phần triển khai này.

## Trạng thái khi tiếp quản

Sáu tệp JSON của runner đã có kết quả. Email đạt 4/4, yêu cầu tài khoản 5/5, khôi phục mật khẩu 7/7, public UI 8/8 và xác thực 57/57. Bộ hồi quy Phase 8 đạt 47/48. Lỗi còn lại là mở sổ điểm Faculty. Log trình duyệt của Antigravity ghi nhận 41/41 kiểm tra trên SQL Server LocalDB thử nghiệm. Workspace có 34 ảnh màn hình và ba script migration tăng dần, cùng một script gộp. Bản đối chiếu lưu trạng thái Git, diff, hash và sáu kết quả cũ. [Bản đối chiếu](../../../.artifacts/phase3-verify-20261205-002148/before/)

## Luồng đã xác minh

| Thao tác | Kết quả quan sát |
| --- | --- |
| Duyệt yêu cầu tài khoản | Tạo tài khoản, liên kết hồ sơ và gửi một thư chung báo phê duyệt, kèm liên kết kích hoạt. Chủ tài khoản đặt mật khẩu từ thư và đăng nhập được. |
| Từ chối yêu cầu | Thư tiếng Việt chứa lý do đã mã hóa HTML. Khi SMTP từ chối người nhận, Admin có thể gửi lại. Gửi lại cùng biểu mẫu sau khi thành công chỉ tạo một thư được SMTP tiếp nhận. |
| Khôi phục mật khẩu | Duyệt yêu cầu và cấp trực tiếp đều tạo thư. Trình duyệt mở liên kết lấy từ SMTP, đặt mật khẩu, đăng nhập và kiểm tra dùng lại liên kết bị từ chối. Phiên cũ mất hiệu lực. |
| Cấp lại kích hoạt | Liên kết mới thay thế liên kết cũ. Test kiểm tra hết hạn, giới hạn theo giờ và HTTP 429 trong khoảng chờ. Lần bị giới hạn vẫn giữ hiệu lực của liên kết đã gửi. |
| SMTP lỗi và bàn giao | Yêu cầu vẫn được duyệt và tài khoản vẫn gắn với hồ sơ. Admin xem được chẩn đoán, lấy liên kết dự phòng và gửi lại sau khi SMTP phục hồi. Khi thiếu URL công khai, Admin vẫn có thể bàn giao để người nhận đặt lại mật khẩu và đăng nhập. |
| Giao diện | Đã kiểm tra hộp xác nhận, lịch sử gửi, trang tài khoản ở 375 px, trạng thái sáng/tối và Quick Login điền đúng biểu mẫu cho ba vai trò thử nghiệm. |

**Ý nghĩa của `SMTP_MailboxUnavailable`.** Máy SMTP loopback trả `550 5.1.1` tại lệnh `RCPT TO` khi test bật chế độ từ chối. Test xác nhận không nhận được thư ở lượt lỗi, mã lỗi được lưu trong `EmailDeliveries` và tài khoản vẫn được duyệt. Sau khi tắt chế độ từ chối, cùng người nhận nhận được thư kích hoạt. Ngoài môi trường test, mã này cho biết SMTP thực sự từ chối địa chỉ ở lượt gửi tương ứng. Trạng thái `Sent` xác nhận máy chủ SMTP đã tiếp nhận thư.

## Các lỗi đã sửa

- **Sổ điểm Faculty.** Hai truy vấn thống kê yêu cầu kích thước trang 1 trong khi kho dữ liệu chỉ hỗ trợ 10, 20 và 50. Chọn 10 cho hai truy vấn, giữ nguyên bộ lọc và cách tính tổng. Ca hồi quy cũ chuyển từ lỗi sang đạt. [GradeControllers.cs](../../../Frontend/SIMS.Web/Controllers/Workflows/GradeControllers.cs)
- **Địa chỉ trong thư và liên kết bàn giao.** Ngoài Development, email dùng URL HTTPS đã cấu hình. Development hỗ trợ HTTP loopback. Khi URL thiếu hoặc không hợp lệ, luồng web ghi `MISSING_PUBLIC_URL` và giữ đường bàn giao. Trang quản trị ưu tiên cùng URL công khai cho liên kết thủ công. Trang chi tiết yêu cầu cũng dùng đoạn JavaScript chuẩn hóa liên kết khi phải dựa vào địa chỉ mà Admin đang mở. [PublicOriginResolver.cs](../../../Frontend/SIMS.Web/Security/PublicOriginResolver.cs) · [AdminAccountsController.cs](../../../Frontend/SIMS.Web/Controllers/Management/AdminAccountsController.cs) · [RequestDetails.cshtml](../../../Frontend/SIMS.Web/Views/AdminAccounts/RequestDetails.cshtml)
- **Gửi trùng thư từ chối.** Server kiểm tra lượt gửi thành công theo yêu cầu, kể cả bản ghi gửi lại cũ chưa có khóa chống trùng. Biểu mẫu cũ gửi lần nữa sau khi thư đã được tiếp nhận đưa Admin về trang chi tiết. [AccountNotificationService.cs](../../../Backend/SIMS.Persistence/Notifications/AccountNotificationService.cs)
- **Lỗi ghi nhật ký.** Khi kênh gửi đã nhận thư nhưng ghi lịch sử thất bại, Admin thấy cảnh báo phản ánh cả hai kết quả. Test tạo lỗi ghi riêng và xác nhận chỉ có một thư trong hộp thư thử. [AccountAccessRequestService.cs](../../../Backend/SIMS.Persistence/Accounts/AccountAccessRequestService.cs) · [PasswordRecoveryService.cs](../../../Backend/SIMS.Persistence/Accounts/PasswordRecoveryService.cs) · [EmailNotificationSuite.cs](../../../tools/SIMS.AuthenticationTests/EmailNotificationSuite.cs)
- **Thời hạn trong thư.** Mẫu kích hoạt và khôi phục lấy thời hạn từ đúng token provider Identity. Đã gỡ khóa `Email:TokenLifespanMinutes` vốn chỉ đổi nội dung thư. Hai provider hiện đều cấp 30 phút. [EmailNotificationData.cs](../../../Backend/SIMS.Application/Notifications/EmailNotificationData.cs) · [Cấu hình chung](../../../Frontend/SIMS.Web/appsettings.json) · [Cấu hình Development](../../../Frontend/SIMS.Web/appsettings.Development.json)

## Build và bộ kiểm thử

Runner là chương trình console `tools/SIMS.AuthenticationTests`, nằm ngoài solution. Chạy từ root SIMS, build cả solution và runner, sau đó truyền từng cờ cho runner trong một tiến trình riêng. Lượt này restore từ cache NuGet, build ra thư mục riêng và chạy DLL vừa build. [Điểm vào runner](../../../tools/SIMS.AuthenticationTests/Program.cs) · [Log build solution](../../../.artifacts/phase3-verify-20261205-002148/build-solution.log) · [Log build runner](../../../.artifacts/phase3-verify-20261205-002148/build-runner.log)

Có thể chạy lại cùng bản build cô lập đã restore bằng PowerShell tại root SIMS.

```powershell
$build = '.artifacts/phase3-verify-20261205-002148/verified'
$runner = 'tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj'
dotnet build Project_SIMS.sln --no-restore --artifacts-path $build
if ($LASTEXITCODE) { throw 'Build solution gặp lỗi.' }
dotnet build $runner --no-restore --artifacts-path $build
if ($LASTEXITCODE) { throw 'Build runner gặp lỗi.' }
foreach ($flag in '--email-notification-offline', '--request-workflow-offline', '--password-recovery-offline',
                  '--public-ui-offline', '--offline', '--phase8-offline') {
    dotnet "$build/bin/SIMS.AuthenticationTests/debug/SIMS.AuthenticationTests.dll" $flag
    if ($LASTEXITCODE) { throw "Bộ kiểm thử $flag gặp lỗi." }
}
```

| Kiểm tra | Kết quả |
| --- | ---: |
| Build solution và runner | 0 cảnh báo, 0 lỗi |
| [`--email-notification-offline`](../../../.artifacts/phase3-verify-20261205-002148/email-notification-offline.json) | 8/8 |
| [`--request-workflow-offline`](../../../.artifacts/phase3-verify-20261205-002148/request-workflow-offline.json) | 5/5 |
| [`--password-recovery-offline`](../../../.artifacts/phase3-verify-20261205-002148/password-recovery-offline.json) | 7/7 |
| [`--public-ui-offline`](../../../.artifacts/phase3-verify-20261205-002148/public-ui-offline.json) | 8/8 |
| [`--offline`](../../../.artifacts/phase3-verify-20261205-002148/offline.json) | 57/57 |
| [`--phase8-offline`](../../../.artifacts/phase3-verify-20261205-002148/phase8-offline.json) | 48/48 |
| [Chromium qua DevTools](../../../.artifacts/phase3-verify-20261205-002148/browser-checks.log) | 44/44 |

Sáu bộ .NET dùng cơ sở dữ liệu EF InMemory riêng cho mỗi host. Các ca email dùng máy chủ SMTP loopback có thể trả 250 hoặc 550, hộp thư ghi trong RAM và chế độ ghi tệp `.eml`. Trình duyệt dùng Kestrel Development riêng, Identity với tài khoản tổng hợp, dữ liệu InMemory và cổng SMTP loopback ngẫu nhiên. Ba ảnh bàn giao chỉ hiển thị trạng thái quản trị. [Danh sách yêu cầu](../../../.artifacts/phase3-verify-20261205-002148/screenshots/29-admin-requests-email-badges.png) · [Chi tiết lỗi SMTP](../../../.artifacts/phase3-verify-20261205-002148/screenshots/31-admin-request-email-failed-dark.png) · [Trang tài khoản 375 px](../../../.artifacts/phase3-verify-20261205-002148/screenshots/34-admin-account-details-mobile.png)

## Yêu cầu khi triển khai

**Database.** Kiểm tra `__EFMigrationsHistory` trên cơ sở dữ liệu đích đã được phê duyệt. Sau `InitialCreate`, thứ tự là `20261204161000_AddAccountAccessRequests`, `20261204234500_AddPasswordResetRequests`, rồi `20261205001000_AddEmailDeliveryLogs`. Phase 3 cần bảng `EmailDeliveries` và các index của migration cuối. Chỉ áp dụng các migration còn thiếu trên đích triển khai. Trong lượt này, EF xác nhận model khớp snapshot. Ba script idempotent được sinh lại ngoại tuyến và khớp các script bàn giao khi chuẩn hóa xuống dòng. [Đối chiếu migration](../../../.artifacts/phase3-verify-20261205-002148/migration-check.log) · [Script Phase 3](../../../.artifacts/account-workflow/AddEmailDeliveryLogs.sql)

**SMTP.** Cấu hình chung mặc định là `Disabled`. Development mặc định dùng `DevelopmentPickup` với thư mục `.artifacts/dev-emails`. Để dùng SMTP, đặt `Email__Provider=Smtp`, `Email__PublicBaseUrl` bằng URL công khai HTTPS của SIMS và `Email__FromEmail` bằng địa chỉ được phép gửi. Cấu hình `Email__Smtp__Host`, `Email__Smtp__Port`, `Email__Smtp__UseStartTls` theo relay, mặc định 587 và STARTTLS. Cung cấp `Email__Smtp__Username` và `Email__Smtp__Password` qua môi trường hoặc kho bí mật. Development cũng hỗ trợ .NET User Secrets. Giới hạn mặc định là 60 giây giữa các lượt gửi thành công và 5 lượt thành công mỗi giờ cho nhóm thông báo bị giới hạn.

## Giới hạn xác minh

Phiên Windows hiện tại không mở được LocalDB. Bằng chứng SQL trước đó là log của Antigravity. Lượt này chỉ sinh và đối chiếu SQL ngoại tuyến, không áp migration hoặc ghi SIMSDb. Các ca SMTP cục bộ không đo khả năng vào hộp thư thật, xác thực relay ngoài, STARTTLS với nhà cung cấp hoặc gửi đồng thời qua nhiều máy chủ ứng dụng. SMTP và database có thể có kết quả khác nhau nếu tiến trình dừng giữa lúc relay tiếp nhận và lúc ghi nhật ký. Các bước vận hành còn lại là áp schema và cấu hình relay trên môi trường đích. Phạm vi bàn giao kết thúc ở Phase 3.
