# Nghiệm thu quản lý tài khoản SIMS trên SQL Server

Ngày 05/12/2026, múi giờ Việt Nam. Nhánh `feature/account-management-workflow`, HEAD `b299b20`. Bản build bao gồm các thay đổi chưa commit của nhánh.

**Cả ba migration đã commit trên `QUYTAMMM\QUYTAM / SIMSDb`. Cả 16 bảng ứng dụng có trước migration giữ nguyên số dòng. Sau khi sửa hai lỗi gửi yêu cầu đồng thời, bản cuối đạt 22/22 kiểm tra vòng đời trên Chromium và 135/135 kiểm tra .NET.** [Biên nhận sau commit](../../../.artifacts/account-management-acceptance-20261205/migration-continuation-result.txt) · [Kết quả Chromium bản cuối](../../../.artifacts/account-management-acceptance-20261205/logs/revision-lifecycle.json)

**Sẵn sàng merge vào `main` trong phạm vi ba quy trình quản lý tài khoản.** SQL Server đã xác nhận toàn vẹn dữ liệu nghiệm thu lúc 02:03:14. Người vận hành cũng đối chiếu trực tiếp bằng SSMS và thấy đủ bốn dòng history trong `SIMSDb`. `SIMDb` là một catalog riêng đã tồn tại trên máy. Bằng chứng bên dưới đều lấy từ `SIMSDb`. [Biên nhận dữ liệu cuối](../../../.artifacts/account-management-acceptance-20261205/acceptance-data-result.txt)

## Database và bản phục hồi

| Hạng mục | Kết quả quan sát |
| --- | --- |
| Đích | SQL Server instance `QUYTAMMM\QUYTAM`, catalog `SIMSDb`, Windows Authentication. Database ONLINE, đọc/ghi, recovery model FULL, compatibility level 150. |
| Trước nâng cấp | History có duy nhất `20260731054834_InitialCreate` của EF Core 8.0.0. Cả năm bảng workflow chưa tồn tại. |
| Full backup | `F:\MSSQL15.QUYTAM\MSSQL\Backup\SIMSDb_account_acceptance_04D7BDE5-A473-4916-BB7B-AC3242AAAFF8.bak`. SQL Server ghi 632 trang dữ liệu và 2 trang log bằng `COPY_ONLY, CHECKSUM`. |
| Kiểm tra backup | `RESTORE VERIFYONLY WITH CHECKSUM` thành công lúc 01:34:22. Script nâng cấp xác minh lại đúng media và backup set số 1 trước khi áp migration. Chưa diễn tập restore sang catalog khác. |

[SQL preflight](../../../database/references/AccountAcceptancePreflight.sql) · [Biên nhận backup và kiểm kê trước nâng cấp](../../../.artifacts/account-management-acceptance-20261205/preflight-result.txt)

## Lỗi 1934 và kết quả tiếp tục

Lần thực thi đầu tiên dừng ở `CREATE INDEX`. SQL Server báo lỗi 1934, mức 16, do phiên ODBC sqlcmd có `QUOTED_IDENTIFIER` sai cho filtered index. Dòng 15 của PowerShell chỉ báo thiếu biên nhận vì SQL chưa đến bước xác minh sau commit. Cảnh báo độ rộng khóa của bảng tạm xuất hiện trước đó. Truy vấn chỉ đọc chạy sau lỗi xác nhận đúng instance, chỉ còn `InitialCreate` trong history và trả về 0 bảng workflow. [Log SQL lần đầu](../../../.artifacts/account-management-acceptance-20261205/migration-result.txt) · [History thực tế sau lỗi](../../../.artifacts/account-management-acceptance-20261205/history-after-failure.txt)

Script tiếp tục dùng `sqlcmd -I -b`. Cùng kết nối đặt ON cho `ANSI_NULLS`, `ANSI_PADDING`, `ANSI_WARNINGS`, `ARITHABORT`, `CONCAT_NULL_YIELDS_NULL`, `QUOTED_IDENTIFIER` và OFF cho `NUMERIC_ROUNDABORT`. Đã bỏ khóa chính dư thừa trên bảng tạm dùng để đếm dòng. PowerShell phân biệt exit code SQL khác 0 với trường hợp exit code 0 nhưng thiếu dấu xác nhận sau commit. [Script chạy đã sửa](../../../.artifacts/account-management-acceptance-20261205/Invoke-ApprovedAcceptance.ps1) · [Yêu cầu SET cho filtered index của SQL Server](https://learn.microsoft.com/en-us/sql/t-sql/statements/create-index-transact-sql#required-set-options-for-filtered-indexes)

Sau phê duyệt, script kiểm tra lại đích, backup, history và sự hiện diện của các đối tượng dưới khóa giao dịch. Cả ba migration sau có trạng thái `PENDING_BEFORE`, sau đó xuất hiện đúng một lần trong history với phiên bản EF Core 8.0.22.

| Thứ tự | Migration | Đối tượng mới |
| ---: | --- | --- |
| 1 | `20261204161000_AddAccountAccessRequests` | `AccountAccessRequests`, `AccountAccessRequestEvents` |
| 2 | `20261204234500_AddPasswordResetRequests` | `PasswordResetRequests`, `PasswordResetRequestEvents` |
| 3 | `20261205001000_AddEmailDeliveryLogs` | `EmailDeliveries` |

`MIGRATIONS_VERIFIED SIMSDb` được ghi sau commit lúc **01:46:57**. Điều kiện trước commit đã kiểm tra 5 bảng, 5 khóa chính, 13 index ngoài khóa chính (gồm 4 unique filtered index), 3 khóa ngoại đang bật và trusted, cùng số dòng của từng bảng cũ. Các cặp số đếm trước/sau gồm 11/11 tài khoản, 11/11 liên kết vai trò, 6/6 sinh viên, 4/4 giảng viên, 11/11 đăng ký học và 19/19 audit log. Phép so này kiểm tra số dòng. SQL nâng cấp chỉ tạo các đối tượng mới và ghi lịch sử EF. [SQL đã thi hành](../../../.artifacts/account-management-acceptance-20261205/apply-reviewed.sql) · [History và đủ 16 cặp số đếm](../../../.artifacts/account-management-acceptance-20261205/migration-continuation-result.txt)

## Nghiệm thu qua trình duyệt

Ứng dụng ASP.NET Core chạy bằng DLL vừa build ở `http://127.0.0.1:51847`, PID lúc khởi động `37068`. GET trang đăng nhập trả 200. SHA-256 của DLL khớp biên nhận khởi động. Các phiên Chromium độc lập sử dụng trang Razor, Identity, SQL Server và `DevelopmentPickup`. Dữ liệu mới được tạo qua giao diện chỉ dành cho QA, với email thuộc `example.invalid`. [Biên nhận ứng dụng](../../../.artifacts/account-management-acceptance-20261205/app-session.json) · [Fixture](../../../.artifacts/account-management-acceptance-20261205/fixture.json)

| Quy trình | Kết quả |
| --- | --- |
| Quick Login và phân quyền | Administrator, Faculty, Student đăng nhập thành công và đến đúng dashboard. Hai vai trò ngoài Admin nhận HTTP 403 khi mở danh sách yêu cầu. Khách được chuyển về đăng nhập. |
| Xin tài khoản, duyệt, liên kết | Tạo hồ sơ thử `SVQA4D27E082`, gửi yêu cầu qua trang công khai và tìm thấy trên hàng chờ Admin. Sau khi xác minh, duyệt và xác thực lại Admin, trang tài khoản hiển thị đúng mã sinh viên. Trang hồ sơ ban đầu hiển thị đúng email tài khoản mới. |
| Từ chối | Admin từ chối yêu cầu thử thứ hai. Trang chi tiết hiển thị trạng thái từ chối và hộp thư thử nhận được thông báo. |
| Kích hoạt và đăng nhập | Có đúng một thư kích hoạt cho fixture. Chromium mở liên kết trong thư, ứng dụng xóa fragment khỏi thanh địa chỉ. Đặt mật khẩu thành công và đăng nhập bằng hai phiên độc lập. |
| Đổi mật khẩu | Mật khẩu mới đăng nhập được. Phiên thực hiện đổi tiếp tục hoạt động, phiên thứ hai phải xác thực lại. |
| Quên và đặt lại mật khẩu | Gửi yêu cầu, Admin duyệt, phiên cũ mất hiệu lực và đúng một thư reset tới hộp thư thử. Đặt mật khẩu qua liên kết, mở lại liên kết đã dùng bị từ chối, đăng nhập được bằng mật khẩu mới. |

[Log 21 kiểm tra](../../../.artifacts/account-management-acceptance-20261205/logs/sql-browser.json) · [Ảnh trang đăng nhập](../../../.artifacts/account-management-acceptance-20261205/screenshots/sql-login-before-auth.png) · [Ảnh gửi yêu cầu](../../../.artifacts/account-management-acceptance-20261205/screenshots/sql-request-submitted.png) · [Ảnh từ chối](../../../.artifacts/account-management-acceptance-20261205/screenshots/sql-rejection.png) · [Ảnh kích hoạt](../../../.artifacts/account-management-acceptance-20261205/screenshots/sql-activation-success.png) · [Ảnh đặt lại mật khẩu](../../../.artifacts/account-management-acceptance-20261205/screenshots/sql-reset-success.png)

## Hai lỗi SQL 1205 và kiểm thử lại trên bản sửa

Hai phiên gửi đồng thời cùng một mẫu xin tài khoản trả 200 và 500. Phép thử tương tự trên trang quên mật khẩu cũng trả 200 và 500, làm một người gửi mất phản hồi xác nhận. Windows Event Log ghi SQL Server chọn một giao dịch làm deadlock victim, mã 1205, ở cả hai route. Trong giao dịch Serializable, cả hai phiên có thể cùng đọc khoảng khóa chưa có yêu cầu trước khi cùng chuyển sang ghi. [HTTP trước sửa](../../../.artifacts/account-management-acceptance-20261205/logs/concurrent-responses-before.json) · [Ngoại lệ khi xin tài khoản](../../../.artifacts/account-management-acceptance-20261205/logs/concurrent-exceptions-sanitized.json) · [Ngoại lệ khi khôi phục](../../../.artifacts/account-management-acceptance-20261205/logs/concurrent-recovery-diagnostic.json)

Hai dịch vụ nay đọc yêu cầu chờ với `UPDLOCK` trên SQL Server trong giao dịch Serializable hiện có. Phiên thứ hai chờ ngay từ bước đọc. Khi phiên đầu commit, phiên thứ hai nhìn thấy bản ghi đã tạo. Các unique filtered index tiếp tục bảo vệ ràng buộc duy nhất. [Dịch vụ yêu cầu tài khoản](../../../Backend/SIMS.Persistence/Accounts/AccountAccessRequestService.cs) · [Dịch vụ khôi phục](../../../Backend/SIMS.Persistence/Accounts/PasswordRecoveryService.cs)

| Phép thử trên bản sửa | Kết quả |
| --- | --- |
| Hai trình duyệt cùng gửi một yêu cầu cấp tài khoản mới | HTTP 200 và 409. Một trang hiển thị xác nhận, trang kia báo đã có yêu cầu chờ. [HTTP và thông báo](../../../.artifacts/account-management-acceptance-20261205/logs/concurrent-responses-after.json) |
| Hai trình duyệt cùng gửi yêu cầu khôi phục mới | HTTP 200 và 200, cả hai thấy cùng thông báo xác nhận chung. [Phản hồi của hai phiên](../../../.artifacts/account-management-acceptance-20261205/logs/concurrent-recovery-after.json) |
| Từ chối yêu cầu khi kênh gửi gặp lỗi | Một host thử riêng dùng cùng SIMSDb và `DevelopmentPickup`, với đích ghi trỏ vào một file thử. Quyết định từ chối vẫn được lưu. Admin có thể xem mã `PICKUP_WRITE_FAILED`. Host mô phỏng đã dừng sau phép thử. [Ảnh chẩn đoán](../../../.artifacts/account-management-acceptance-20261205/screenshots/sql-pickup-failure.png) |
| Hai Admin đồng thời gửi lại thông báo trên kênh hoạt động | Một phiên kết thúc trước khi phiên kia cập nhật lịch sử. Đã mở lại hồ sơ ở phiên Chromium mới và kiểm được đúng một lần gửi thành công, một lần lỗi được giữ lại, một file thư đúng người nhận và nút gửi lại đã đóng. [Kết quả đọc lại](../../../.artifacts/account-management-acceptance-20261205/logs/resend-readback.json) |
| Chạy lại trọn vòng đời | **22/22** với hồ sơ mới `SVQACB657728`, gồm đăng nhập cả ba vai trò, từ chối, duyệt, kích hoạt, đổi mật khẩu, khôi phục, đăng nhập lại và kiểm tra phiên cũ. Cả token kích hoạt và reset đã dùng đều bị từ chối khi gửi lại. [Log](../../../.artifacts/account-management-acceptance-20261205/logs/revision-lifecycle.json) · [Ảnh bản cuối](../../../.artifacts/account-management-acceptance-20261205/screenshots/revision/) |

Bản sửa phục vụ tại `http://127.0.0.1:51849` (PID `36328` lúc khởi động), dùng thư mục pickup riêng. SHA-256 của `SIMS.Persistence.dll` là `4F7D7BB2331A10BF1553C86B3200473E9346879112AB73706AB3F7F92BB6544A`. Đã giữ các tài khoản, hồ sơ và yêu cầu tổng hợp được tạo qua giao diện làm dấu vết QA trong SIMSDb, gồm cả các yêu cầu dùng để tái hiện lỗi cũ. [Biên nhận bản chạy](../../../.artifacts/account-management-acceptance-20261205/app-session-revision.json) · [Fixture bản cuối](../../../.artifacts/account-management-acceptance-20261205/fixture-revision.json)

### Đối chiếu SQL cuối

Truy vấn `-VerifyOnly` trả `ACCEPTANCE_DATA_VERIFIED SIMSDb` lúc **02:03:14 ngày 05/12/2026**. Phép đối chiếu dùng ID, mã học vụ và địa chỉ QA xác định trước. Các số đếm dưới đây dành riêng cho nhóm fixture của truy vấn. [Truy vấn chỉ đọc](../../../.artifacts/account-management-acceptance-20261205/verify-acceptance.sql) · [Kết quả SQL](../../../.artifacts/account-management-acceptance-20261205/acceptance-data-result.txt)

| Đối tượng | Kết quả |
| --- | --- |
| Tài khoản và hồ sơ | 1 tài khoản đang hoạt động, đúng 1 hồ sơ Student và 1 vai trò Student. ID tài khoản, ID hồ sơ, khoa và yêu cầu đã duyệt khớp nhau. |
| Xét duyệt và khôi phục | 3 yêu cầu cấp tài khoản trong nhóm, gồm 1 đã duyệt và 2 bị từ chối. Hai yêu cầu từ chối không sinh tài khoản. 1 yêu cầu khôi phục của tài khoản đã kích hoạt hoàn tất. |
| Khôi phục đồng thời | 1 yêu cầu tổng hợp khác có `SubmissionCount = 2`, đủ hai sự kiện `Submitted` và `Resubmitted`. Giao diện Admin cũng hiển thị “2 lượt gửi”. [Ảnh Admin](../../../.artifacts/account-management-acceptance-20261205/screenshots/sql-recovery-coalesced.png) |
| Lịch sử thư | 4 lần thành công trên `DevelopmentPickup` gồm 1 thư kích hoạt, 2 thư từ chối cho hai yêu cầu khác nhau và 1 thư reset. Thêm 1 lần lỗi có mã `PICKUP_WRITE_FAILED`. Không có khóa gửi thành công bị trùng. |

Lỗi `parallel resends on healthy pickup` thuộc bộ kiểm thử. Sau khi hai phiên bấm gửi lại, runner cũ chờ trên một trang HTML đã render, nên có thể hết thời gian chờ dù phiên kia đã gửi thành công. Runner đã sửa đọc lại trang chi tiết và kiểm hộp thư của đúng người nhận. Đã chạy lại riêng phép xác minh trên bản ghi hiện có. Kiểm tra Chromium và kết quả SQL cùng xác nhận đúng một thư cho lần thử lại này. [Runner đã sửa](../../../.artifacts/account-management-acceptance-20261205/sql-duplicate-delivery.cjs) · [Kết quả bốn kiểm tra đồng thời và gửi thư](../../../.artifacts/account-management-acceptance-20261205/logs/sql-duplicate-delivery.json)

## Hồi quy và phạm vi giao diện

Build solution, bộ kiểm thử và công cụ chẩn đoán SQL đều đạt 0 cảnh báo, 0 lỗi. Sáu bộ .NET chạy lại đạt **135/135** gồm thông báo 10/10, yêu cầu 5/5, khôi phục mật khẩu 7/7, public UI 8/8, xác thực 57/57 và Phase 8 48/48. Lượt tích hợp trước có 44/44 Chromium Student/Admin và 13/13 Faculty/Admin với SQLite và SMTP loopback, 35/35 public và 39/39 tổ hợp hiển thị. Hai giới hạn cũ ở bộ CSP/theme toàn hệ thống được ghi trong báo cáo trước. Lượt nghiệm thu SQL sử dụng nguyên Razor, CSS, hoạt ảnh, logo và Quick Login của bản build. [Log hồi quy và build lần này](../../../.artifacts/account-management-acceptance-20261205/logs/) · [Báo cáo tích hợp trước](account-management-final-verification.md)

## Tệp thay đổi và giới hạn

- Hai thay đổi mã ứng dụng trong lượt nghiệm thu thuộc `Backend/SIMS.Persistence/Accounts/AccountAccessRequestService.cs` và `Backend/SIMS.Persistence/Accounts/PasswordRecoveryService.cs`. Báo cáo xác minh trước liệt kê các thay đổi đã có khi tiếp quản nhánh. [Diff trước nghiệm thu](../../../.artifacts/account-management-acceptance-20261205/before.patch) · [Danh sách thay đổi đã có](account-management-final-verification.md)
- Bổ sung preflight backup, điểm vào sqlcmd thiết lập đúng tùy chọn phiên, cập nhật hướng dẫn migration, kế hoạch, checklist và báo cáo này. SQL EF gộp được giữ theo đúng SHA-256 đã duyệt. [Preflight](../../../database/references/AccountAcceptancePreflight.sql) · [SQLCMD](../../../database/references/AccountWorkflowUpgradeSqlcmd.sql) · [Kế hoạch](../../tasks/plan.md) · [Checklist](../../tasks/todo.md)
- Script chạy theo đích, truy vấn đối chiếu, ảnh và log là bằng chứng cục bộ trong `.artifacts/account-management-acceptance-20261205/`. Git bỏ qua thư mục này. Ảnh được liên kết từ báo cáo có thể lưu riêng khi bàn giao. Thư mục pickup chứa thư thử có liên kết dùng một lần. [Ảnh nghiệm thu cuối](../../../.artifacts/account-management-acceptance-20261205/screenshots/revision/)
- Kiểm thử SQL thật dùng Chromium, một instance SQL Server và provider cục bộ. SMTP relay bên ngoài, tải quy mô lớn và khôi phục thực tế từ file backup sang máy khác chưa được kiểm thử trong lượt này. Các ca gửi lại đồng thời dùng hai phiên Admin trên cùng host hoạt động. Lỗi ghi thư được tạo trên host thử riêng.

## Triển khai và quay lui

Giữ cặp phiên bản ứng dụng và schema, cấu hình gửi thư và key ring Data Protection trước khi chuyển bản. Với đích khác, đọc history, tạo và xác minh bản sao lưu riêng của đích đó. Khi nâng cấp, đối chiếu đúng script, thiết lập phiên SQL, áp từng migration còn thiếu trong giao dịch, xác nhận history, khóa và số dòng sau commit. Trên SIMSDb hiện tại, cả ba migration đã hoàn thành.

Nếu cần quay lui ứng dụng, dừng nhận tác vụ ghi và gửi thư, kiểm tra tương thích của binary cũ với schema mở rộng. Nếu phải phục hồi database, restore sang catalog và file vật lý riêng, kiểm tra toàn vẹn và đối chiếu dữ liệu phát sinh sau 01:34:22 trước khi chuyển kết nối. Khôi phục có thể đưa mật khẩu và security stamp về trạng thái cũ. Script Down sẽ xóa năm bảng và dữ liệu workflow trong đó. [Hướng dẫn triển khai và quay lui](account-management-final-verification.md#hướng-dẫn-migration-sao-lưu-triển-khai-và-quay-lui)
