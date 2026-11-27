# Đặc tả Bước 6A — Đăng nhập và đăng xuất SIMS

Ngày: 2026-10-30 (Asia/Saigon). Trạng thái: **đã triển khai theo đặc tả được duyệt**, bao gồm HTTP localhost chỉ trong Development, dependency kiểm thử và live test chỉ khi có SIMS_TEST_EMAIL/SIMS_TEST_PASSWORD. Kết quả: 30/30 offline PASS, live SKIP do thiếu credentials, visual chưa xác minh; chi tiết ở [báo cáo Bước 6A](../reports/features/authentication-6a.md).

## Mục tiêu và phạm vi

Cho Administrator, Faculty và Student đăng nhập bằng Email/Password của tài khoản đã có trong SIMSDb, sử dụng ASP.NET Core Identity và cookie; đăng xuất bằng POST. Giao diện Razor/Bootstrap đơn giản, tiếng Việt, có validation và thông báo dễ hiểu.

Đây là một chức năng quản lý phiên đăng nhập. Không xây Dashboard, CRUD, đăng ký, quên/đổi/reset mật khẩu, phân quyền Dashboard theo Role hoặc thay schema. Giữ nguyên mật khẩu seed và dữ liệu học vụ.

## Nền tảng và hiện trạng trước triển khai

- ASP.NET Core MVC 8; EF Core/Identity EF Core 8.0.22; bốn project production giữ nguyên hướng tham chiếu Clean Architecture.
- `ApplicationDbContext` kế thừa `IdentityDbContext<AppUser, IdentityRole, string>`; `AddPersistence` đăng ký AddIdentity và EF stores. `Program.cs` đã gọi UseAuthentication trước UseAuthorization.
- `AppUser` nằm trong Persistence, có IsActive; chưa có logic từ chối đăng nhập dựa trên cột này.
- Chưa có AccountController, LoginViewModel, Account/Login view hoặc liên kết đăng nhập/đăng xuất trên layout.
- Cấu hình Development đang dùng `QUYTAMMM\QUYTAM`/`SIMSDb`, Windows Authentication, Encrypt=True, TrustServerCertificate=False, không có credentials SQL.
- Bước 5 đã xác minh 14 tài khoản, 3 vai trò; kết nối local thành công khi dùng TrustServerCertificate=True tạm thời được cho phép. Không cần chạy lại seed hoặc tạo database.
- `dotnet dev-certs https --check` trong lần rà soát này trả về chưa có chứng chỉ HTTPS hợp lệ. Chưa chỉnh certificate store.
- Chưa xác minh được mật khẩu plaintext hợp lệ cho tài khoản mẫu. Không in password/hash từ SQL tham chiếu; không coi hash là mật khẩu và không thử dò mật khẩu.
- Workspace chưa là Git repository; không tự khởi tạo repository hoặc commit.

## Hành vi đăng nhập và đăng xuất

1. GET `/Account/Login` trả form Email, Password và ReturnUrl đã kiểm tra. Người đã đăng nhập được chuyển tới đích local an toàn.
2. LoginViewModel có Required, EmailAddress và giới hạn độ dài Email/Password; Password là DataType.Password. Không trim hoặc biến đổi mật khẩu. Không điền lại Password vào HTML khi form lỗi.
3. POST `/Account/Login` yêu cầu anti-forgery token và ModelState hợp lệ. Tìm tài khoản bằng UserManager theo Email, không mặc định Email luôn trùng UserName.
4. Kiểm tra trạng thái IsActive và dùng SignInManager.PasswordSignInAsync với user tìm được, session cookie không lưu lâu dài và lockoutOnFailure=true. Không tự so sánh/hash mật khẩu hoặc bỏ qua kết quả RequiresTwoFactor.
5. Tài khoản không tồn tại, sai mật khẩu, bị khóa, bị vô hiệu hóa hoặc không được phép đăng nhập đều không được cấp cookie. Dùng cùng thông báo: “Không thể đăng nhập. Vui lòng kiểm tra thông tin đăng nhập hoặc liên hệ quản trị viên.” Không trả thông tin tiết lộ tài khoản có tồn tại hay không.
6. Giữ cơ chế Identity lockout chuẩn: 5 lần thất bại và khóa 5 phút cho tài khoản hỗ trợ lockout. Không gọi API bật/tắt lockout hoặc sửa trạng thái các tài khoản seed để phục vụ test. Kiểm thử các trạng thái lỗi bằng test store riêng.
7. Chỉ chấp nhận ReturnUrl mà Url.IsLocalUrl xác nhận; dùng LocalRedirect. ReturnUrl ngoài ứng dụng, dạng protocol-relative hoặc không hợp lệ về trang chủ. Không thêm đích Dashboard.
8. POST `/Account/Logout` yêu cầu đăng nhập và anti-forgery token, gọi SignInManager.SignOutAsync rồi chuyển về trang chủ. GET không thực hiện logout.
9. Layout có liên kết Đăng nhập khi anonymous và form POST Đăng xuất khi đã xác thực. Không thêm thông tin nhạy cảm vào UI/log ngoài dữ liệu cần thiết cho người dùng.

Kiểm tra IsActive đặt ở điểm mở rộng SignInManager trong Persistence, giữ việc xác thực mật khẩu do Identity thực hiện. Controller Web được phép dùng UserManager/SignInManager và AppUser theo project references hiện tại; không đưa Identity hoặc EF vào Domain/Application và không tạo tầng abstraction chỉ cho luồng đăng nhập này.

## SQL Server theo môi trường

- Development local: cho phép TrustServerCertificate=True với target SQL local được xác định `QUYTAMMM\QUYTAM`/`SIMSDb`, giữ Encrypt=True và Windows Authentication. Không áp ngoại lệ này cho server ngoài máy local chỉ vì tên môi trường là Development.
- Ngoài Development: không tự bật TrustServerCertificate. Yêu cầu Encrypt=True và chứng chỉ được client tin cậy; từ chối cấu hình bật bỏ kiểm tra chứng chỉ thay vì âm thầm kết nối không an toàn.
- Giữ cấu hình Development trong appsettings.Development.json và kiểm tra môi trường ở composition root/cấu hình đăng ký, không hardcode mật khẩu SQL. Production lấy connection string từ environment/secret provider.
- Không chạy migration, EnsureCreated, Migrate, seed hoặc SQL thay schema; không thay cấu hình SQL Server hay certificate trust store của máy.

## Bảo mật phiên và HTTP

- Dùng cookie ứng dụng do AddIdentity quản lý; không đăng ký thêm một scheme cookie song song gây xung đột.
- HttpOnly=True, SameSite=Lax, thời hạn ticket 30 phút, không persistence qua RememberMe trong phạm vi này; giữ security-stamp validation chuẩn của Identity.
- Production: SecurePolicy=Always, dùng HTTPS và HSTS theo pipeline hiện có. Không cho phép gửi Login/Logout qua HTTP không an toàn.
- Development hiện chưa có HTTPS certificate: cho phép HTTP **chỉ trên loopback**, SecurePolicy=SameAsRequest; HTTPS vẫn cấp cookie Secure. HTTP từ địa chỉ không phải loopback không được xử lý đăng nhập. Không mở ngoại lệ HTTP cho Production. Quyết định này đã được người dùng duyệt.
- POST Login/Logout được bảo vệ bằng ValidateAntiForgeryToken; form dùng Razor Form Tag Helper. Validation JavaScript chỉ hỗ trợ UX, server là ranh giới bảo mật.
- Giới hạn POST Login bằng rate limiter tích hợp của ASP.NET Core, dự kiến 10 yêu cầu/phút theo IP, không queue; trả thông báo 429 chung. Đây là giới hạn cho một instance; không thêm Redis hoặc hạ tầng phân tán trong Bước 6A.
- Không log request body, Password, hash, cookie/token, connection string, Email hoặc dữ liệu cá nhân. Lỗi bất ngờ trả thông báo chung; không trả exception/stack trace cho người dùng.
- Không thực hiện API đổi/reset mật khẩu. Identity có thể cập nhật metadata xác thực chuẩn như AccessFailedCount/LockoutEnd và cơ chế nâng cấp hash khi kiểm tra mật khẩu thành công; đây không phải thao tác đặt mật khẩu mới. Không tự sửa các trường này để làm test đạt.

## Ranh giới tin cậy và tình huống lạm dụng

| Đầu vào/tài sản | Rủi ro | Điều kiện phải kiểm tra |
| --- | --- | --- |
| Email/Password từ form | Dò tài khoản, brute force, dữ liệu không hợp lệ | Validation, lỗi chung, Identity lockout, rate limit |
| ReturnUrl | Open redirect | IsLocalUrl và LocalRedirect, đích mặc định trong ứng dụng |
| Cookie xác thực | Đọc từ JavaScript, gửi qua kênh không an toàn | HttpOnly, Secure theo môi trường, SameSite, thời hạn phiên |
| POST Login/Logout | CSRF | Token hợp lệ; token thiếu/sai bị từ chối |
| IsActive/lockout của tài khoản | Cấp phiên cho user không được phép | Không cấp cookie; không bypass trạng thái Identity |
| Connection string theo môi trường | Bỏ kiểm tra TLS ngoài máy local | Ngoại lệ Development local có giới hạn, cấu hình Production an toàn |
| Log/báo cáo kiểm thử | Lộ credentials/PII | Chỉ ghi tên test, status, số liệu tổng hợp |

## Cấu trúc file dự kiến

- `Frontend/SIMS.Web/Controllers/Authentication/AccountController.cs`: GET/POST Login và POST Logout.
- `Frontend/SIMS.Web/Models/LoginViewModel.cs`: validation và dữ liệu form.
- `Frontend/SIMS.Web/Views/Account/Login.cshtml`: form Bootstrap có label, validation summary và lỗi cạnh trường nhập, autocomplete email/current-password, hỗ trợ bàn phím và mobile.
- `Frontend/SIMS.Web/Views/Shared/Layouts/_Layout.cshtml` và partial đăng nhập nếu cần: nút/link theo trạng thái xác thực.
- `Frontend/SIMS.Web/Program.cs` và helper cấu hình nhỏ nếu cần: cookie, anti-forgery, rate limit, chính sách HTTP/TLS theo môi trường.
- `Backend/SIMS.Persistence/Identity/` và `DependencyInjection.cs`: điểm mở rộng SignInManager kiểm tra IsActive, tái sử dụng EF stores.
- `Frontend/SIMS.Web/appsettings.Development.json`: cấu hình SQL Development local; không thêm connection string có bí mật vào Production.
- `tools/SIMS.AuthenticationTests/`: executable kiểm thử riêng theo cách tổ chức các công cụ hiện có; không thêm project production hoặc sửa schema. Dự kiến tham chiếu Web và package `Microsoft.AspNetCore.Mvc.Testing` 8.0.22 để kiểm thử HTTP pipeline thật; không cần thêm test framework khác.
- `docs/reports/features/authentication-6a.md`, README và `docs/tasks/`: báo cáo kết quả thực tế và hướng dẫn chạy sau khi triển khai.

## Quy ước mã

Giữ nullable reference types và implicit usings. Controller mỏng, async cho thao tác Identity, tên rõ nghĩa, không thêm repository/service tổng quát nếu chưa có nhu cầu.

Ví dụ điều kiện kiểm tra đích chuyển hướng dự kiến:

```csharp
if (Url.IsLocalUrl(model.ReturnUrl))
{
    return LocalRedirect(model.ReturnUrl!);
}

return RedirectToAction("Index", "Home");
```

## Chiến lược kiểm thử và lệnh

Viết test thất bại trước khi thêm/sửa hành vi. Kiểm thử controller và SignInManager với test store độc lập để tái hiện các trạng thái sai mật khẩu/locked/inactive mà không khóa hoặc thay đổi tài khoản thật. Kiểm thử HTTP phải chạy qua middleware, MVC filters, form rendering và cookie handler; không dùng mock cookie để tuyên bố xác thực thành công.

Các trường hợp chấp nhận:

- GET Login trả 200, form đúng action/POST, có anti-forgery token, Password không xuất giá trị.
- Required/email/length validation thất bại không tạo phiên.
- Unknown user, sai mật khẩu, locked và inactive: cùng thông báo, không cấp cookie; RequiresTwoFactor không được coi là thành công.
- Login thành công cấp cookie đúng thuộc tính; request tiếp theo nhận diện user đã xác thực.
- ReturnUrl local được sử dụng; external/protocol-relative được đưa về trang chủ.
- POST Login/Logout thiếu hoặc sai anti-forgery token bị từ chối; GET Logout không kết thúc phiên.
- Logout hợp lệ hết cookie phiên trên client; request tiếp theo là anonymous.
- Các policy Development/Production, SQL TLS, HttpOnly/Secure/SameSite và rate limit được kiểm tra riêng.
- Kiểm tra giao diện trực tiếp trong browser khi có môi trường chạy; không đưa credentials vào ảnh/báo cáo.
- Một chu trình Login → request đã xác thực → Logout → anonymous với tài khoản mẫu thật khi có credential hợp lệ. Không dùng sai mật khẩu liên tiếp trên SIMSDb, không chỉnh trạng thái user thật để kiểm thử âm tính.
- Hash không hợp lệ hoặc chưa biết mật khẩu mẫu là giới hạn được báo trung thực; không tự reset, brute-force hoặc bịa kết quả live.

Lệnh dự kiến sau khi được duyệt và triển khai:

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore -- --offline
dotnet run --project Frontend/SIMS.Web --launch-profile http
# Live test đọc SIMS_TEST_EMAIL/SIMS_TEST_PASSWORD từ environment, không ghi giá trị ra log.
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore -- --live
```

Project kiểm thử đã được tạo sau khi duyệt. Các lệnh trên có thể chạy từ thư mục solution; kết quả restore/build/testing thực tế và giới hạn kiểm tra nằm trong `docs/reports/features/authentication-6a.md`.

## Ranh giới thực hiện

- Luôn: giữ kiến trúc, validation server, xác thực Identity chuẩn, anti-forgery, chuyển hướng local, log được thu gọn và kiểm tra trước khi báo hoàn thành.
- Cần quyết định riêng: thay đổi schema/tài khoản/mật khẩu, trust store của máy, thêm luồng đăng ký/khôi phục/2FA, triển khai Production. Không thực hiện các việc này trong Bước 6A.
- Không bao giờ trong phạm vi này: migration/EnsureCreated/Migrate, chạy lại SeedData/SeedExtra, sửa dữ liệu học vụ, hardcode/log credentials, dùng kết quả giả thay kiểm thử thật.

## Điểm cần xác nhận trước triển khai

1. Đặc tả, ngoại lệ HTTP loopback chỉ ở Development và dependency kiểm thử đã được duyệt. Người dùng yêu cầu dừng sau Bước 6A.
2. Người dùng chốt live Login/Logout **chỉ** dùng `SIMS_TEST_EMAIL`/`SIMS_TEST_PASSWORD`. Tại lần kiểm tra hiện tại cả hai đều chưa được cung cấp; live test phải SKIP, không đoán mật khẩu hoặc đánh dấu PASS.

## Tài liệu chính thức đã đối chiếu

- [Microsoft Learn: cấu hình Identity, lockout và cookie](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-8.0).
- [Microsoft Learn: chống open redirect](https://learn.microsoft.com/en-us/aspnet/core/security/preventing-open-redirects?view=aspnetcore-8.0).
- [Microsoft Learn: anti-forgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-8.0).
- [ASP.NET Core 8.0.22: SignInManager](https://github.com/dotnet/aspnetcore/blob/v8.0.22/src/Identity/Core/src/SignInManager.cs).

## Cổng duyệt của skill

`spec-driven-development` yêu cầu dừng sau đặc tả để duyệt. Người dùng đã duyệt trong lượt tiếp theo với 10 điều kiện cụ thể; cổng này đã hoàn tất. Không cần yêu cầu duyệt lại trước khi triển khai phạm vi đã được cho phép.
