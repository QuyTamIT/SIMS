# SIMS — Mở khóa Admin và đặt lại mật khẩu chung cho ba tài khoản demo

Cập nhật 01/11/2026. Dùng CLI `SIMS.AdminPasswordReset` hiện có với `--unlock-admin`: xác nhận riêng đúng Admin/database, nhập ẩn một mật khẩu chung, xác nhận cả ba tài khoản, rồi mở khóa Admin và đặt ba mật khẩu trong một transaction. Không tạo công cụ khác hoặc thay policy Production.

## Một lệnh PowerShell

Chạy trong terminal tương tác trên máy Windows **QUYTAMMM**, bằng Windows account có quyền truy cập SIMSDb:

```powershell
dotnet run --project 'F:\Mr. Nhuom\projects\SIMS\tools\SIMS.AdminPasswordReset\SIMS.AdminPasswordReset.csproj' --launch-profile DemoPasswordsLocal -- --unlock-admin
```

1. CLI xác minh kết nối thực tế là `QUYTAMMM\QUYTAM/SIMSDb` và in trạng thái cả ba tài khoản.
2. Đọc `LockoutEnd(UTC)`, `AccessFailedCount`, `LockedOut`, role và IsActive. Để cho phép mở khóa đúng Admin, gõ chính xác:

```text
UNLOCK admin@sims.com ON QUYTAMMM\QUYTAM/SIMSDb
```

3. Khi được hỏi mật khẩu, nhập `abc123` **một lần**, rồi Enter. Ký tự không hiện trên màn hình. Giá trị do người vận hành nhập; không nằm trong source, tham số, environment hoặc file cấu hình.
4. Sau khi đọc lại đích và ba email/role, gõ chính xác một xác nhận chung:

```text
RESET QUYTAMMM\QUYTAM/SIMSDb 3 DEMO ACCOUNTS
```

5. Chỉ sau khi commit thành công, CLI in kết quả mở khóa Admin và đặt mật khẩu từng tài khoản. Đăng xuất phiên cũ nếu có, mở `/Account/Login` và dùng mật khẩu vừa nhập.

Xác nhận mở khóa ở bước 2 mới ghi nhận ý định; **chưa ghi dữ liệu** cho tới sau xác nhận cuối. Hủy nhập mật khẩu/xác nhận cuối thì Admin cũng chưa bị thay đổi. Nếu Admin đã hết thời gian lockout, cùng quy trình vẫn yêu cầu xác nhận để xóa mốc LockoutEnd cũ và reset bộ đếm.

Không cần đổi thư mục hoặc đặt biến môi trường trong PowerShell. Launch profile chỉ đặt môi trường Development cho tiến trình CLI; không thay cấu hình website Production. Không dùng pipe/redirect hoặc ghi transcript khi chạy luồng reset. Escape/Ctrl+C ở bước nhập hoặc xác nhận khác nội dung yêu cầu sẽ hủy trước khi ghi.

## Tài khoản và điều kiện

| Email | Role bắt buộc | LockoutEnd (UTC) lúc đọc | AccessFailedCount | LockedOut |
| --- | --- | --- | --- | --- |
| admin@sims.com | Administrator | 2026-11-01T16:06:42.2226240+00:00 | 0 | False |
| faculty@sims.com | Faculty | null | 1 | False |
| student@sims.com | Student | null | 0 | False |

Kiểm tra bằng `--check` đã thành công trên đúng server/database: ba user tồn tại duy nhất, đúng role, IsActive=True và LockoutEnabled=True; **chưa mở khóa hoặc reset mật khẩu** trong lượt phát triển này. Admin đã hết lockout khi đọc; mốc còn lưu tương ứng 23:06:42 ngày 01/11/2026 giờ Việt Nam. Trạng thái này là snapshot, CLI luôn kiểm tra lại khi người dùng chạy reset.

Mỗi tài khoản phải có duy nhất role tương ứng; ba email phải trỏ tới ba user khác nhau. CLI dừng cả lô nếu thiếu/trùng email, sai/nhiều role hoặc IsActive=False. Chỉ `--unlock-admin` mới cho phép Admin đang lockout đi tiếp tới xác nhận mở khóa; Faculty/Student đang lockout luôn bị từ chối. Không tự tạo user, kích hoạt, gán/gỡ quyền hoặc liên kết hồ sơ.

Chế độ chỉ đọc: thay `--unlock-admin` bằng `--check` trong lệnh trên. Chế độ này in trạng thái, không nhập mật khẩu, không mở transaction ghi và không reset; cho phép output được thu thập.

Chế độ đối chiếu mật khẩu an toàn: thay `--unlock-admin` bằng `--verify-password`. Chế độ này yêu cầu nhập ẩn mật khẩu (hỗ trợ Hộp thoại Windows an toàn hoặc Terminal), gọi `IPasswordHasher<AppUser>.VerifyHashedPassword` thuần túy trong RAM để so khớp mật khẩu với cả ba tài khoản Admin, Faculty, Student; in MATCH/MISMATCH; tuyệt đối không gọi `PasswordSignInAsync`, không ghi database và không tăng `AccessFailedCount`.

Hỗ trợ bộ gõ tiếng Việt (VIE / VNI / Telex):
- Mặc định CLI sẽ mở **Hộp thoại Windows an toàn** (Native Dialog với `ES_PASSWORD`), hiển thị dạng dấu chấm `●●●●●●`, hỗ trợ 100% tiếng Việt VIE, Paste (Ctrl+V) và phím Enter mà không bị kẹt trạng thái IME composition trong VS Code Terminal hay Windows Terminal.
- Người dùng cũng có thể chọn nhập trực tiếp trong Terminal (với cơ chế ngắt echo của console) hoặc dùng cờ `--dialog` / `--terminal`.
- Kiểm thử cơ chế nhập offline (không kết nối database): thêm cờ `--test-input`.

## Transaction và Identity

- Đọc/kiểm tra cả ba user và giữ Id/ConcurrencyStamp trước khi nhập mật khẩu. Dùng các password validators đã đăng ký trong UserManager để kiểm tra mật khẩu vừa nhập trước xác nhận.
- Chỉ sau đủ xác nhận: mở một transaction **Serializable** trên ApplicationDbContext cùng scope với Identity stores, xóa tracking cũ và đọc lại toàn bộ user/role/trạng thái. So sánh Id, ConcurrencyStamp, LockoutEnd, AccessFailedCount và LockoutEnabled của cả ba trước write đầu tiên; có thay đổi thì dừng.
- Với `--unlock-admin`, chỉ gọi `UserManager.SetLockoutEndDateAsync(admin, null)` và `ResetAccessFailedCountAsync(admin)`, kiểm tra mọi IdentityResult và xác minh lại trạng thái. Giữ LockoutEnabled; không gọi SetLockoutEnabledAsync hoặc UPDATE SQL. Nếu UserManager từ chối (kể cả LockoutEnabled=False), hủy thay vì ép bật/tắt cấu hình lockout. Xem [UserManager .NET 8.0.22](https://github.com/dotnet/aspnetcore/blob/v8.0.22/src/Identity/Extensions.Core/src/UserManager.cs).
- Gọi `UserManager.GeneratePasswordResetTokenAsync` và `ResetPasswordAsync` cho cả ba với cùng chuỗi mật khẩu do người vận hành nhập. Không tự tạo/sửa PasswordHash. Identity quản lý validators, hash và security/concurrency stamps.
- Chỉ commit sau khi mở khóa đã xác nhận và cả ba lần reset thành công. Exception hoặc IdentityResult thất bại trước commit làm transaction bị rollback khi dispose, bao gồm cả bước mở khóa Admin; không giữ thay đổi từng phần và không tự retry write. Xem [transaction của EF Core](https://learn.microsoft.com/en-us/ef/core/saving/transactions).
- Nếu mất kết nối lúc commit, kết quả phía client có thể không chắc chắn; CLI không tự kết luận thành công hoặc thử lại. Bảng thành công chỉ in sau khi CommitAsync trả về thành công.
- Không in/lưu mật khẩu hoặc reset token; CLI tắt logging providers và dùng ephemeral Data Protection. Buffer nhập ký tự được zero khi kết thúc; chuỗi managed cần cho Identity chỉ tồn tại trong bộ nhớ, không thể bảo đảm zero mọi bản sao runtime.

## Policy và giới hạn phạm vi

| Môi trường | Tối thiểu | Tối đa | Yêu cầu complexity |
| --- | --- | --- | --- |
| Development | 6 | 100 | Không bắt buộc nhóm ký tự |
| Production và môi trường khác | 12 | 128 | Đủ chữ hoa, chữ thường, số, ký tự đặc biệt |

Policy trên đã tồn tại và giữ nguyên. CLI chỉ bật Development sau gate máy Windows QUYTAMMM/môi trường; từ chối Production hoặc môi trường không nhất quán. Web, policy Application/Persistence và luồng đăng nhập không thay đổi.

Chỉ dùng Windows Authentication, Encrypt=True và cấu hình Development được copy từ Web lúc build; xác minh cả chuỗi kết nối lẫn `SERVERPROPERTY('ServerName')`/`DB_NAME()` thực tế. Không nhận connection/password override qua command line/environment. TrustServerCertificate chỉ được chấp nhận sau gate local/Development hiện có.

Chỉ đổi LockoutEnd/AccessFailedCount của Admin khi mở khóa đã được xác nhận; giữ LockoutEnabled, role, IsActive, trạng thái khóa Faculty/Student, hồ sơ và dữ liệu học vụ. Không schema/Migration/Seed/EnsureCreated/Migrate. Identity reset đổi security stamp; phiên cũ hết hiệu lực theo cơ chế kiểm tra hiện có, không cam kết logout tức thì.

## Kiểm chứng của lượt này

- Restore/build solution tại `.artifacts/admin-unlock/build`: đủ 5 project/Web/Razor/CLI, **0 warning, 0 error**, 4,30 giây cho build. Không chạy tests theo yêu cầu chỉ build; không dừng Web hiện có.
- Chỉ chạy `--check` từ bản build mới trên Development/local; xác minh server/database và đọc các trường lockout như bảng trên, exit 0. Không chạy `--unlock-admin`, luồng reset hoặc thử đăng nhập/ghi/rollback trên SIMSDb.
- Review source: allowlist ba chế độ, terminal và local/Development gates giữ nguyên; chỉ Admin có thể đi tới nhánh mở khóa; hai xác nhận trước giao dịch; mọi user được revalidate trước UserManager writes, commit cuối cùng.
- Git vẫn chưa tồn tại; snapshot/diff/hash của lượt này nằm tại `.artifacts/admin-unlock/`. Chỉ sửa CLI hiện có và tài liệu; Production policy, Web/backend/schema/SQL giữ nguyên.

## Kiểm chứng lịch sử của luồng nhập mật khẩu chung

- Build toàn solution đủ 5 project, Web/Razor và CLI: **0 warning, 0 error**, tại `.artifacts/demo-shared-password/build`. Output mặc định bị phiên Web hiện có khóa DLL; không dừng phiên đó.
- 5/5 kiểm tra ngắn phần nhập ẩn: nhập một lần/không echo, Backspace, Escape, quá dài và đầu vào rỗng để Identity từ chối.
- 4/4 kiểm tra từ chối: Production, môi trường xung đột, tham số lạ và reset với redirected terminal.
- `--check` thực tế: cả ba tài khoản hợp lệ trên đúng server/database. Sandbox ban đầu không kết nối được; lần chạy chỉ đọc ngoài sandbox thành công, exit 0.
- Không chạy regression suite dài, live reset/login hoặc thử rollback bằng ghi vào SIMSDb. Boundary transaction được kiểm tra trong source; chưa kiểm thử ghi/rollback trên database thật.
- Git vẫn chưa tồn tại trong workspace. Bản lưu/diff/SHA-256 trước thay đổi nằm tại `.artifacts/demo-shared-password/`; phần chỉnh sửa production giới hạn trong CLI. Lịch sử luồng mật khẩu ngẫu nhiên cũ được giữ trong [plan](../tasks/plan.md) và [todo](../tasks/todo.md).
