# SIMS — Kết quả kiểm thử tích hợp quản lý tài khoản

**Ngày 05/12/2026 · Nhánh `feature/account-management-workflow` · HEAD `b299b20` và các thay đổi chưa commit.**

**Kết luận.** Student và Faculty đều đi từ yêu cầu cấp tài khoản đến đăng nhập bằng mật khẩu đã khôi phục. Kestrel phục vụ các trang Razor thật, Identity dùng EF Core với SQLite trên đĩa và máy SMTP chỉ lắng nghe trên loopback. Sáu bộ .NET của mốc Phase 3 đạt **135/135** sau khi bổ sung hai ca đồng thời. Chromium đạt **44/44** cho luồng Student/Admin và **13/13** cho Faculty/Admin. Có thể chuyển sang kiểm thử trên SQL Server staging. Chưa đủ bằng chứng để xác nhận triển khai production.

Không chạy ứng dụng với cấu hình kết nối SIMSDb, không ghi SIMSDb, không gửi thư qua relay ngoài, không commit, merge hoặc push. [Tổng hợp máy đọc được](../../../.artifacts/account-final-20261205/summary.json)

## Điểm tiếp quản

- [Phase 3](account-notifications-phase-3.md) đã có đầy đủ ba quy trình, ba migration, 133/133 kiểm tra .NET và 44/44 Chromium. Lượt này sử dụng lại controller, dịch vụ, template và runner hiện có.
- [Log Phase 4 bị gián đoạn](../../../.artifacts/phase4-20261205-004758/logs/) đã có 44 kiểm tra Student trên SQLite. Luồng Faculty dừng khi không tìm thấy biểu mẫu thiết lập mật khẩu. Ma trận UI trước đó ghi nhận tràn ngang ở 320 và 768 px. Script kiểm tra tương tác cũ dừng ở selector của biểu mẫu nhập điểm.
- Khi tiếp quản, Git có tám tệp đã sửa và một script SQL chưa được theo dõi. Khóa bảo trì trỏ tới chính lượt Phase 4 này. Đã lưu [trạng thái, diff, SHA-256 và script trước khi chỉnh sửa](../../../.artifacts/account-final-20261205/before/). Toàn bộ bằng chứng mới nằm trong `.artifacts/account-final-20261205/`, tách khỏi bằng chứng cũ.

## Những gì đã chạy

| Bộ kiểm tra | Kết quả | Phạm vi |
| --- | ---: | --- |
| [Solution](../../../.artifacts/account-final-20261205/logs/final-build-Project_SIMS.log), [runner](../../../.artifacts/account-final-20261205/logs/final-build-SIMS.AuthenticationTests.log), host Chromium và ModelValidation | 0 cảnh báo, 0 lỗi | Restore từ cache NuGet, build .NET 8 ra thư mục riêng. Chưa kiểm tra advisory trực tuyến. |
| [Thông báo](../../../.artifacts/account-final-20261205/logs/final-email-notification-offline.log), [yêu cầu](../../../.artifacts/account-final-20261205/logs/final-request-workflow-offline.log), [mật khẩu](../../../.artifacts/account-final-20261205/logs/final-password-recovery-offline.log) | 10/10, 5/5, 7/7 | HTTP, Identity, kênh gửi, lịch sử và giới hạn gửi lại. |
| Public UI, Authentication, Phase 8 | 8/8, 57/57, 48/48 | Cộng với dòng trên là 135/135. |
| UI Foundation, Student, Faculty, Academic | 7/7, 35/35, 38/38, 55/55 | Hồi quy mở rộng. Các lệnh riêng Assignment, Portal, Concurrency cũng đạt 2/2, 3/3, 10/10. Không cộng các bộ con thành số ca độc lập. |
| [Chromium Student/Admin](../../../.artifacts/account-final-20261205/logs/final-student-browser.log), [Faculty/Admin](../../../.artifacts/account-final-20261205/logs/final-faculty-browser.log) | 44/44, 13/13 | Kestrel, SQLite mới cho từng lần chạy, nhiều phiên trình duyệt và SMTP cục bộ. |
| [Public Chromium](../../../.artifacts/account-final-20261205/public-browser-tests/result.json), [ma trận trang tài khoản](../../../.artifacts/account-final-20261205/logs/ui-matrix.json) | 35/35, 39/39 | Bộ public kiểm tra cả 1024 px, bàn phím và reduced motion. Ma trận gồm 13 trang × 3 tổ hợp: Light/1440, Dark/768, System với OS tối/320. Có một `main`, một `h1`, ngôn ngữ Việt, các trường hiển thị có nhãn và không tràn ngang toàn trang. Kết quả không bao gồm mọi hoán vị màu/kích thước. |
| Node với DOM mô phỏng | 11/11 liên kết mật khẩu | Feedback 4/4, Login 3/3, management form 3/3, reference picker 3/3 và theme 9/9. |
| [ModelValidation](../../../.artifacts/account-final-20261205/logs/final-model-validation.log) và [migration](../../../.artifacts/account-final-20261205/logs/final-migrations.log) | Đạt ngoại tuyến | 20 bảng, 202 cột, 20 khóa chính, 21 khóa ngoại, 32 index, 6 phép dịch truy vấn. Snapshot khớp model. Ba script riêng và script gộp khớp SQL do provider sinh, sau khi chuẩn hóa xuống dòng. |

### Kết quả theo quy trình

| Tình huống | Kết quả quan sát |
| --- | --- |
| Yêu cầu tài khoản và xét duyệt | Gửi yêu cầu tạo trạng thái chờ. Trùng email/mã học vụ được kiểm soát. Hồ sơ không khớp không thể duyệt. Nhập sai mật khẩu Admin không tạo tài khoản. Khi duyệt hợp lệ, đúng hồ sơ có sẵn được liên kết và người dùng nhận đúng vai trò. Từ chối có lý do, có thể nộp lại theo quy tắc hiện tại. |
| Phân quyền và xử lý đồng thời | Khách được chuyển tới Login, người dùng Faculty đã kích hoạt nhận 403 khi mở danh sách Admin. Các runner kiểm tra role, antiforgery và giới hạn tần suất. Với hai POST đồng thời trên cùng phiên bản yêu cầu Faculty, mỗi quy trình duyệt cấp tài khoản và duyệt khôi phục đều có một lượt thành công, một HTTP 409 và một thư tương ứng. |
| Kích hoạt, đăng nhập và đổi mật khẩu | Nội dung thư tiếng Việt chứa liên kết riêng bằng URL fragment. Fragment được lấy vào biểu mẫu và xóa khỏi thanh địa chỉ. Token hết hạn, sai mục đích hoặc đã dùng không cấp lại quyền. Liên kết mới dùng được một lần. Đăng nhập Student/Faculty vào đúng Dashboard. Đổi mật khẩu yêu cầu mật khẩu hiện tại, giữ phiên vừa đổi và vô hiệu phiên thứ hai. |
| Khôi phục và đặt lại | Email hợp lệ và email không tồn tại nhận cùng phản hồi công khai. Admin xét duyệt hoặc cấp trực tiếp. Luồng dùng token khôi phục riêng. Cấp reset làm phiên cũ hết hiệu lực, mật khẩu mới đăng nhập được, mật khẩu cũ và lần dùng lại token bị từ chối. |
| SMTP và gửi lại | Loopback trả 550 ở bước người nhận. Tài khoản đã duyệt và liên kết hồ sơ vẫn còn. Admin thấy chẩn đoán, có liên kết bàn giao thủ công và gửi lại thành công khi kênh phục hồi. Đã kiểm tra cooldown 429, hạn mức giờ, trường hợp thiếu URL HTTPS và cảnh báo khi SMTP đã tiếp nhận nhưng ghi lịch sử thất bại. Hai ca giữ bộ gửi thử ở trạng thái đang xử lý xác nhận chỉ một lượt tới bộ gửi và token đang chuyển vẫn dùng được. |
| Trạng thái dữ liệu sau HTTP | [Đối chiếu SQLite chỉ đọc](../../../.artifacts/account-final-20261205/logs/sqlite-integrity.log) tìm đúng hai tài khoản được duyệt trong lần chạy Student và một trong lần chạy Faculty, đúng cả role và hồ sơ. `integrity_check` và `foreign_key_check` đạt. Không trùng khóa gửi thành công. Không tìm thấy các mẫu fragment/token và mật khẩu fixture đã kiểm tra trong bốn bảng lịch sử. |
| Nhận diện SIMS | Quick Login điền đúng cả ba vai trò Development. Giữ nguyên logo, font, token màu, hoạt ảnh, bố cục desktop và route. Đã xem [ảnh Admin ở 375 px](../../../.artifacts/account-final-20261205/screenshots/34-admin-account-details-mobile.png) và [ảnh chi tiết lỗi SMTP ở giao diện tối](../../../.artifacts/account-final-20261205/screenshots/31-admin-request-email-failed-dark.png). |

## Lỗi đã sửa trong lượt này

1. **Gửi trùng khi hai Admin gửi lại cùng lúc.** Bản cũ chỉ phát hiện thư đã gửi sau khi ghi lịch sử. [Ca kiểm thử trước sửa](../../../.artifacts/account-final-20261205/logs/concurrent-before.log) ghi nhận lượt thứ hai đã vào bộ gửi. Hiện tại yêu cầu từ chối dùng khóa theo mã yêu cầu. Việc cấp và gửi liên kết kích hoạt dùng khóa theo tài khoản để một lượt gửi lại không xoay security stamp khi lượt khác đang gửi. Trên SQL Server, khóa thuộc một kết nối riêng không dùng pool, giải phóng khi kết nối đóng. Host SQLite/InMemory dùng khóa theo khóa định danh trong một tiến trình. Hai ca hồi quy đạt. Hành vi khóa qua hai tiến trình SQL Server vẫn cần xác nhận trên staging.
2. **Mở liên kết mới hoặc dùng lại liên kết trong cùng tab sau màn hình thành công.** Trang POST thành công trước đây không còn form để xử lý thay đổi fragment. [Lỗi trước sửa](../../../.artifacts/account-final-20261205/logs/same-tab-before.log). Razor hiện giữ form rỗng, ẩn sau thông báo thành công. Khi nhận fragment mới, JavaScript hiện form, ẩn thông báo cũ và dọn URL. Đã kiểm tra bằng Chromium cho cả hai loại liên kết. Server vẫn từ chối token đã dùng.
3. **Trang Admin xử lý khôi phục bị tràn 30 px ở 320 px.** Hai nguyên nhân là email trong tiêu đề và dòng nhật ký có tên thao tác dài nằm cùng thời gian. Cho phép ngắt dòng ở đúng hai vị trí. [Số đo trước sửa](../../../.artifacts/account-final-20261205/before/ui-matrix.json) và [số đo sau sửa](../../../.artifacts/account-final-20261205/logs/ui-matrix.json).
4. **Runner đọc theme quá sớm sau khi đổi thiết lập OS.** Kiểm tra Settings hiện chờ sự kiện màu được áp dụng và ghi route khi Chromium báo lỗi. Ca Admin chuyển về System đạt. Vẫn giữ điều kiện kiểm tra CSP.

### Tệp thay đổi

| Nhóm | Đường dẫn |
| --- | --- |
| Chống gửi trùng | `Backend/SIMS.Persistence/Notifications/NotificationDispatchLock.cs` (mới), `Backend/SIMS.Persistence/Notifications/AccountNotificationService.cs`, `Backend/SIMS.Persistence/Accounts/AccountAccessRequestService.cs` |
| Razor và JavaScript | `Frontend/SIMS.Web/Views/Account/SetPassword.cshtml`, `ResetPassword.cshtml` cùng thư mục, `Frontend/SIMS.Web/wwwroot/js/features/password-setup.js`, `password-reset.js` cùng thư mục |
| Responsive | `Frontend/SIMS.Web/wwwroot/css/features/admin-accounts.css` |
| Kiểm thử | `tools/SIMS.AuthenticationTests/EmailNotificationSuite.cs`, `password-setup-tests.cjs`, `ui-interactions.cjs` cùng thư mục |
| Bàn giao | Báo cáo này, `docs/tasks/plan.md`, `docs/tasks/todo.md` và thư mục bằng chứng cục bộ nêu trên |

Đã giữ phần sửa trước đó trong `admin-accounts.css` và `ui-interactions.cjs`. Các thay đổi tiếp quản còn lại giữ nguyên nội dung: `SmtpAndDevelopmentEmailSender.cs`, `auth.css`, `AcademicPortalSuite.cs`, `AcademicQuerySuite.cs`, `UiFoundationSuite.cs`, `tools/SIMS.ModelValidation/Program.cs` và `database/references/AccountWorkflowUpgrade.sql`. Không thêm migration.

Để chạy lại sáu bộ theo mốc Phase 3 tại root workspace, dùng bản build cô lập bên dưới. Với trình duyệt, dùng profile thử riêng của script. Bỏ biến chọn SQL để host mặc định tạo tệp SQLite mới. Cờ thời hạn ngắn chỉ đặt cho ca Faculty.

```powershell
$qa = '.artifacts/account-final-20261205'
$dll = "$qa/build/bin/SIMS.AuthenticationTests/debug/SIMS.AuthenticationTests.dll"
foreach ($mode in 'email-notification-offline','request-workflow-offline','password-recovery-offline','public-ui-offline','offline','phase8-offline') {
    dotnet $dll "--$mode"
    if ($LASTEXITCODE) { throw "Kiểm thử $mode gặp lỗi." }
}
Remove-Item Env:SIMS_QA_SQL_INSTANCE, Env:SIMS_ACCEPT_SHORT_SETUP -ErrorAction SilentlyContinue
node "$qa/browser-host/browser-e2e.mjs"
if ($LASTEXITCODE) { throw 'Luồng Student gặp lỗi.' }
try {
    $env:SIMS_ACCEPT_SHORT_SETUP = '1'
    node "$qa/browser-host/faculty-acceptance.mjs"
    if ($LASTEXITCODE) { throw 'Luồng Faculty gặp lỗi.' }
} finally {
    Remove-Item Env:SIMS_ACCEPT_SHORT_SETUP -ErrorAction SilentlyContinue
}
```

## SQL Server và các giới hạn còn lại

- Đã chạy host kiểm thử có nhánh SQL Server thật. Host chỉ nhận một trong hai instance local, tự sinh tên `SIMS_QA_Accounts_<GUID>`, mở `master` và chỉ tiếp tục sau khi tạo mới catalog. Cả hai lần đều dừng **trước CREATE DATABASE**. LocalDB không truy cập được registry của instance trong phiên Windows này. Instance `.\QUYTAM` đang chạy nhưng bắt tay kết nối bị lỗi SQL 20, ODBC cũng báo lỗi thông tin xác thực của gói bảo mật. [Log thử tạo database cô lập](../../../.artifacts/account-final-20261205/logs/isolated-sql.log). Không sử dụng thông tin đăng nhập khác hoặc chuyển sang SIMSDb.
- Kết quả SQLite dùng khóa ngoại, transaction, index, EF Identity store và schema từ `EnsureCreated`. Chúng không chứng minh DDL, collation, deadlock, khóa giữa nhiều instance ứng dụng hay restore trên SQL Server. Log LocalDB cũ được nhắc trong báo cáo Phase 3 chỉ là bằng chứng lịch sử.
- [Bộ tương tác toàn hệ thống](../../../.artifacts/account-final-20261205/ui-interactions/after.json) đạt **41/42**. Điều kiện còn lỗi ghi nhận 3 cảnh báo CSP tại `/Admin/Dashboard` và 25 tại `/Faculty/Grades/Batch` do inline style. [Bộ theme toàn hệ thống](../../../.artifacts/account-final-20261205/theme-browser-tests/results.json) dừng tại phép so màu trang chủ, đạt **2 trong 3 phép đã chạy**. Runner vẫn yêu cầu bảng màu xám cũ trong khi CSS và ảnh hiện tại dùng Forest Green. Không sửa Dashboard/sổ điểm hoặc nới CSP để làm xanh hai bộ cũ. Runner Student 44/44 có bộ lọc cảnh báo CSP trên Dashboard.
- SMTP loopback xác minh đối thoại SMTP, nội dung và phản hồi 250/550. Chưa kiểm tra xác thực relay thật, STARTTLS với nhà cung cấp, thư rác, bounce muộn hoặc thư vào hộp người nhận. Nếu tiến trình mất sau khi relay nhận và trước khi ghi SQL, không thể bảo đảm gửi đúng một lần. Đối chiếu log relay trước khi gửi lại trong trường hợp trạng thái chưa rõ.

## Hướng dẫn migration, sao lưu, triển khai và quay lui

Các bước bên dưới dành cho DBA và người vận hành trong đợt triển khai được phê duyệt. **Lượt QA này không thực hiện backup, restore hoặc nâng/hạ schema trên SQL Server.**

1. **Xác định đích và điểm quay về.** Kiểm tra `SELECT @@SERVERNAME, DB_NAME();` trên chính kết nối sẽ chạy script. Lưu phiên bản ứng dụng, cấu hình, key ring Data Protection và kết quả `SELECT MigrationId, ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;`. Script gộp yêu cầu đã có `20260731054834_InitialCreate`. Dừng nếu schema và history lệch nhau, thiếu migration nền hoặc có thay đổi ngoài lịch sử. Không tự chèn dòng history để bỏ qua bước kiểm tra.
2. **Sao lưu và diễn tập.** Trong cửa sổ bảo trì, ngừng ghi tác vụ liên quan. Tạo full backup ở đường dẫn mới mà dịch vụ SQL có quyền ghi, với `WITH COPY_ONLY, CHECKSUM`. Ghi nhận thời điểm và chuỗi log theo recovery model hiện có. Chạy `RESTORE VERIFYONLY FROM DISK = N'<file-backup>' WITH CHECKSUM`, rồi restore thử sang **tên và file vật lý khác**. Kiểm tra tính toàn vẹn và đăng nhập tài khoản fixture trên bản phục hồi cô lập. Bảo vệ file backup và key ring theo quyền tối thiểu. [Hướng dẫn backup copy-only của Microsoft](https://learn.microsoft.com/en-us/sql/relational-databases/backup-restore/copy-only-backups-sql-server)
3. **Nâng schema trên staging trước.** Từ root SIMS, dùng Windows Authentication chạy `sqlcmd -S "<instance-đã-duyệt>" -d "<database-đã-duyệt>" -E -I -b -i "database/references/AccountWorkflowUpgradeSqlcmd.sql"`. Script đặt đủ bảy tùy chọn SET cần cho filtered index, rồi nạp SQL do EF sinh, SHA-256 `4C225163AF416F1752A2DFBC8A544F10DD9002F6F4147C5E9F9212A6F4D6506A`. Dừng khi exit code khác 0. Script EF dùng history để áp lần lượt `20261204161000_AddAccountAccessRequests`, `20261204234500_AddPasswordResetRequests`, `20261205001000_AddEmailDeliveryLogs`. Kiểm tra năm bảng, khóa ngoại và các unique filtered index. Trên staging, kiểm tra lần chạy thứ hai giữ nguyên schema và history. [Script sqlcmd](../../../database/references/AccountWorkflowUpgradeSqlcmd.sql) · [SQL do EF sinh](../../../database/references/AccountWorkflowUpgrade.sql) · [Bằng chứng về lỗi 1934 và lần chạy đã sửa trên SIMSDb](account-management-acceptance.md)
4. **Kiểm thử chấp nhận trên SQL Server.** Tại root workspace có bằng chứng, đặt `SIMS_QA_SQL_INSTANCE` thành `(localdb)\MSSQLLocalDB` hoặc `.\QUYTAM` trong tiến trình thử. Chạy `dotnet .artifacts/account-final-20261205/build/bin/LocalDbBrowserHost/debug/LocalDbBrowserHost.dll --verify-isolated-sql`. Host tạo một catalog mới, áp InitialCreate rồi chạy script nâng cấp hai lần. Để chạy E2E, giữ cùng biến và chạy `node .artifacts/account-final-20261205/browser-host/browser-e2e.mjs`; với `faculty-acceptance.mjs` đặt thêm `SIMS_ACCEPT_SHORT_SETUP=1` để kiểm tra hết hạn. Mỗi host tạo một catalog riêng và dùng SMTP loopback. Trên staging đa instance dùng chung database/key ring, cho hai Admin duyệt/gửi lại cùng tài khoản và đối chiếu HTTP, số thư, security stamp và lịch sử. Xác minh tài khoản ứng dụng lấy được [khóa ứng dụng SQL Server](https://learn.microsoft.com/en-us/sql/relational-databases/system-stored-procedures/sp-getapplock-transact-sql). Gỡ biến môi trường test sau khi chạy.
5. **Cấu hình và phát hành.** Áp schema trước khi chuyển traffic sang build mới. Giữ `ASPNETCORE_ENVIRONMENT=Production`, HTTPS, chuỗi kết nối từ secret provider, `Encrypt=True` và `TrustServerCertificate=False`. Cấu hình `Email__PublicBaseUrl` là URL HTTPS chính thức. Đặt `Email__FromEmail`, `Email__Smtp__Host`, `Email__Smtp__Port`, `Email__Smtp__UseStartTls` theo relay. Đưa username/password SMTP vào kho bí mật. Chỉ bật `Email__Provider=Smtp` khi đã duyệt relay và người nhận thử. Cấu hình mặc định là `Disabled`; Mock và DevelopmentPickup chỉ dành cho Development. Kiểm tra [key ring Data Protection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview) được lưu bền vững và nhất quán giữa các instance. Không mang cấu hình Quick Login/fixture vào production. Sau deploy, smoke test bằng tài khoản tổng hợp và mail sink trên staging. Theo dõi tỷ lệ lỗi SMTP, giao dịch xung đột, 429 và các trường hợp đã gửi nhưng chưa ghi lịch sử. Không ghi token, nội dung thư hoặc mật khẩu vào log.
6. **Quay lui theo trạng thái đã ghi ở bước 1.** Ngừng traffic ghi và gửi thư, lưu bằng chứng và mọi thay đổi phát sinh sau backup. Nếu bản ứng dụng cũ đã được thử tương thích với schema mở rộng, quay về bản đó và giữ nguyên dữ liệu workflow. Nếu phải quay lui database, ưu tiên restore bản backup đã diễn tập sang catalog mới, đối chiếu dữ liệu phát sinh, mật khẩu/security stamp và liên kết còn hiệu lực trước khi chuyển kết nối. Restore có thể phục hồi thông tin xác thực cũ. Xử lý các tài khoản ảnh hưởng trước khi mở lại. [Script Down sinh ngoại tuyến](../../../.artifacts/account-final-20261205/rollback-from-all-three.sql) chỉ ứng với trường hợp đi từ đủ ba migration về InitialCreate, **xóa năm bảng**. Nếu điểm ban đầu đã có một hoặc hai migration, sinh script từ migration hiện tại về đúng mốc đó. Không dùng Down khi còn yêu cầu, sự kiện hoặc lịch sử gửi cần giữ. Sau quay lui kiểm tra lại history, quyền truy cập, đăng nhập và dữ liệu hồ sơ trước khi mở traffic.
