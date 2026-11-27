# SIMS — Báo cáo Bước 6A: Login/Logout

Ngày xác minh: 2026-10-30 (Asia/Saigon). **Đã triển khai Bước 6A; 30/30 kiểm thử HTTP offline đạt. Live Login/Logout chưa chạy vì thiếu credentials; visual/browser console chưa xác minh.**

## 1. File được tạo hoặc chỉnh sửa

| File | Nội dung |
| --- | --- |
| `Backend/SIMS.Persistence/Identity/ActiveSignInManager.cs` — mới | Mở rộng SignInManager để từ chối IsActive=False, giữ kiểm tra Identity chuẩn |
| `Backend/SIMS.Persistence/DependencyInjection.cs` | Đăng ký ActiveSignInManager; khai báo lockout 5 lần/5 phút |
| `Frontend/SIMS.Web/Controllers/Authentication/AccountController.cs` — mới | GET/POST Login và POST Logout, CSRF, validation, lỗi chung, ReturnUrl local |
| `Frontend/SIMS.Web/Models/LoginViewModel.cs` — mới | Required, EmailAddress, giới hạn độ dài, Password và ReturnUrl |
| `Frontend/SIMS.Web/Views/Account/Login.cshtml` — mới | Form Bootstrap tiếng Việt, label/validation/autocomplete, không điền lại mật khẩu |
| `Frontend/SIMS.Web/Views/Shared/Public/_LoginPartial.cshtml` — mới | Link đăng nhập hoặc form POST đăng xuất |
| `Frontend/SIMS.Web/Views/Shared/Layouts/_Layout.cshtml` | Gắn login partial và ngôn ngữ trang Login |
| `Frontend/SIMS.Web/Security/AccountSecurity.cs` — mới | Cookie, anti-forgery, rate limiter |
| `Frontend/SIMS.Web/Security/ActiveUserCookieEvents.cs` — mới | Giữ security-stamp validation, từ chối cookie của user không còn tồn tại/bị vô hiệu hóa |
| `Frontend/SIMS.Web/Security/RequestSecurityMiddleware.cs` — mới | HTTPS/HTTP loopback policy và security headers |
| `Frontend/SIMS.Web/Security/SqlConnectionPolicy.cs` — mới | Kiểm tra target, Windows Authentication và TLS theo môi trường |
| `Frontend/SIMS.Web/Program.cs` | Nối policy, services và middleware; lỗi bất ngờ dùng trang lỗi chung cả Development |
| `Frontend/SIMS.Web/appsettings.Development.json` | TrustServerCertificate=True cho SQL local, giữ Encrypt=True/Windows Authentication |
| `tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj` — mới | Executable kiểm thử, tham chiếu Web và Microsoft.AspNetCore.Mvc.Testing 8.0.22 |
| `tools/SIMS.AuthenticationTests/Program.cs` — mới | Chọn chế độ offline/live, từ chối arguments sai |
| `tools/SIMS.AuthenticationTests/TestUserStore.cs` — mới | User tổng hợp trong bộ nhớ, mật khẩu ngẫu nhiên lúc chạy và hash bằng Identity |
| `tools/SIMS.AuthenticationTests/TestApplication.cs` — mới | WebApplicationFactory, test store, khóa Data Protection tạm, chặn kết nối offline, kiểm tra log nhạy cảm |
| `tools/SIMS.AuthenticationTests/AuthenticationSuite.cs` — mới | Kiểm tra form, login/logout, validation, CSRF, ReturnUrl, lockout và lỗi an toàn |
| `tools/SIMS.AuthenticationTests/SecuritySuite.cs` — mới | Kiểm tra HTTP/TLS/cookie/rate limit theo môi trường và tài khoản bị vô hiệu hóa |
| `tools/SIMS.AuthenticationTests/LiveAuthenticationTests.cs` — mới | Một chu trình Login/Logout qua EF stores thật, chỉ khi có hai biến credentials |
| `docs/specifications/authentication-6a-spec.md`, `README.md`, `docs/tasks/plan.md`, `docs/tasks/todo.md` | Ghi nhận duyệt đặc tả, hướng dẫn chạy, trạng thái và kết quả |
| `docs/reports/features/authentication-6a.md` — mới | Báo cáo này |

Giữ bốn project production và project references. Không đổi Domain, Application, ApplicationDbContext, entity mappings, SQL tham chiếu hoặc solution. Không khởi tạo Git trong workspace chưa là repository. Công cụ kiểm thử không thuộc solution production.

## 2. Cơ chế đăng nhập và đăng xuất

- Login nhận Email/Password; UserManager.FindByEmailAsync tìm user theo Email. SignInManager.PasswordSignInAsync nhận user này, kiểm tra mật khẩu bằng Identity, không coi Email là UserName và không có thuật toán xác thực riêng.
- ActiveSignInManager chặn IsActive=False. Kết quả khóa, không được phép hoặc RequiresTwoFactor không được coi là thành công. Không triển khai hoặc bỏ qua 2FA trong Bước 6A.
- Sai tài khoản, sai mật khẩu, locked/inactive hoặc lỗi tra cứu đều trả cùng thông báo đăng nhập chung. Không công bố trạng thái tồn tại tài khoản. Password được xóa khỏi model trước khi render lại và input không có giá trị mật khẩu.
- Identity lockout: 5 lần sai/5 phút cho tài khoản có hỗ trợ lockout. Rate limit POST Login: 10 yêu cầu/phút/IP, không queue, vượt giới hạn trả 429. Không bật/tắt lockout hoặc sửa tài khoản seed để làm test đạt.
- Login và Logout POST có ValidateAntiForgeryToken; Razor Form Tag Helper tạo token. Logout yêu cầu xác thực, gọi SignInManager.SignOutAsync; GET không đăng xuất.
- Chỉ dùng ReturnUrl khi Url.IsLocalUrl cho phép; LocalRedirect thực hiện chuyển hướng. URL ngoài ứng dụng/protocol-relative bị đưa về Home/Index.
- Cookie `SIMS.Auth`: HttpOnly=True, SameSite=Lax, ticket 30 phút, không sliding expiration và không RememberMe. Anti-forgery cookie HttpOnly/SameSite=Strict.
- Development: SecurePolicy=SameAsRequest nhưng HTTP chỉ được xử lý khi cả Host và peer IP đều là localhost/loopback. Production và các môi trường khác: cookie Secure=Always, chỉ xử lý HTTPS; HTTP trả 403, không tự chuyển tiếp POST chứa credentials. Không tin X-Forwarded-Proto do client gửi.
- Mỗi request có cookie giữ kiểm tra security stamp và đọc trạng thái user. Nếu user đã bị vô hiệu hóa/xóa hoặc không xác minh được trạng thái, principal bị từ chối và cookie bị xóa. Không thêm cache trạng thái tài khoản trong bước này.
- Thêm CSP chỉ dùng tài nguyên cùng ứng dụng, nosniff, X-Frame-Options=DENY, Referrer-Policy=same-origin. Trang Account không cache. Logger của mã mới chỉ ghi loại lỗi, không truyền exception message hoặc dữ liệu người dùng.

## 3. Identity và kết nối SIMSDb

ApplicationDbContext và EF stores hiện có được tái sử dụng. UserManager/SignInManager hoạt động trên AspNetUsers và các bảng Identity thông qua AddPersistence, AddIdentity và AddEntityFrameworkStores; không tạo bảng hoặc database mới.

| Môi trường | Chính sách SQL |
| --- | --- |
| Development trên máy local `QUYTAMMM` | `QUYTAMMM\QUYTAM` / `SIMSDb`, Integrated Security=True, Encrypt=True; cho phép TrustServerCertificate=True |
| Production/Staging và môi trường khác | Cung cấp connection string từ environment/secret provider; đúng target/Windows Authentication, có mã hóa và không TrustServerCertificate=True |
| Target/authentication/TLS không phù hợp | Startup từ chối bằng lỗi cấu hình chung, không in connection string hoặc credentials |

Không thêm connection string mặc định cho Production. Chứng chỉ SQL được client tin cậy vẫn cần được cấu hình trong môi trường sử dụng xác minh chứng chỉ; ngoại lệ Development không cài chứng chỉ hoặc thay trust store.

Kiểm tra lại bằng bộ SELECT-only của Bước 5, dùng trực tiếp appsettings.Development.json mới, **không override biến môi trường connection string**:

- Bắt đầu **2026-10-30 20:43:23 (UTC+7)**.
- Connected=true, TargetVerified=true, Success=true; SQL trả đúng `QUYTAMMM\QUYTAM` / `SIMSDb`, NTLM, Shared memory, major version 15.
- 9 bảng/66 dòng như Bước 5; 21 kiểm tra quan hệ đạt, 43 SELECT qua guard, 0 blocked command, 0 entity tracking, 0 error/warning.
- Đây là kết quả kết nối/đọc thực tế; **không phải kết quả Login/Logout với tài khoản thật**.

## 4. Kết quả kiểm thử Login/Logout và bảo mật

### Kiểm thử HTTP offline — 30/30 PASS

Chạy qua WebApplicationFactory/TestServer với middleware, MVC filters, Razor, UserManager, SignInManager, password hasher và cookie handler thật. Chỉ thay user store bằng dữ liệu tổng hợp trong bộ nhớ; không mock authentication scheme. Mật khẩu test được sinh ngẫu nhiên khi chạy, không phải mật khẩu seed và không lưu vào source/log/report.

| Nhóm | Kết quả đã kiểm thử |
| --- | --- |
| Form/validation | GET 200, anti-forgery field, no-store, Required/Email và giới hạn Password, không phản chiếu Password |
| Login thành công | Email khác UserName vẫn đăng nhập; cookie phiên có HttpOnly/SameSite/Secure đúng; request tiếp theo được xác thực |
| Login thất bại | Unknown, wrong password, inactive, locked, RequiresTwoFactor, exception tra cứu: thông báo chung, không cấp application cookie |
| Lockout | Năm lần sai trên user tổng hợp tạo lockout; mật khẩu đúng trong thời gian khóa vẫn không đăng nhập |
| Open redirect | Local URL hợp lệ được dùng; external, protocol-relative và biến thể slash/backslash về trang chủ |
| Anti-forgery | Login thiếu/sai token bị từ chối; Logout thiếu token bị từ chối |
| Logout | GET 405; POST hợp lệ xóa cookie; request kế tiếp anonymous |
| HTTP/HTTPS | Development localhost HTTP được phép; remote IP/non-local Host bị từ chối; spoof X-Forwarded-Proto không vượt policy; Production localhost HTTP bị từ chối, HTTPS dùng Secure cookie |
| SQL policy | Production/Staging TrustServerCertificate=True, Production Encrypt=False, remote SQL target và SQL Authentication đều bị từ chối khi startup |
| Session | User bị vô hiệu hóa sau đăng nhập không tiếp tục dùng cookie cũ |
| Rate limit | POST Login thứ 11 trong cửa sổ trả 429 |
| Bảo vệ dữ liệu | Mỗi test xác nhận không có lần mở kết nối database và không phát hiện Email/Password/hash tổng hợp trong log được kiểm tra |

RED/GREEN đã quan sát: GET Login thiếu trước triển khai; 13/16 → 16/16 cho cookie/IsActive; 19/30 → 30/30 sau policy HTTP/SQL/rate limit/cookie validation. Khi review, bỏ tạm điều kiện IsActive làm test inactive thất bại (29/30); đã khôi phục source, build lại và xác nhận 30/30. Không thử sai nhiều lần trên tài khoản SIMSDb.

### Live Login/Logout — SKIP, chưa có PASS

Cả `SIMS_TEST_EMAIL` và `SIMS_TEST_PASSWORD` chưa có trong môi trường tiến trình. `--live` đã chạy nhánh kiểm tra điều kiện, ghi `Status=SKIP`, `Reason=MissingCredentials`, `Attempted=false`, không tạo test host hoặc thử mật khẩu database. Nhánh có credential thật vẫn cần được chạy sau khi người dùng cấp hai biến này; không đoán hoặc reset mật khẩu.

Khi được cung cấp, tool chỉ gửi một lần đăng nhập bằng credential đó, kiểm tra request đã xác thực, POST Logout với token hợp lệ rồi xác nhận anonymous. Identity có thể cập nhật metadata xác thực theo cơ chế chuẩn khi đăng nhập; không có API đổi/reset mật khẩu hoặc sửa học vụ. Một lần mật khẩu sai có thể ảnh hưởng AccessFailedCount/lockout, nên dùng tài khoản thử nghiệm phù hợp.

### Kestrel HTTP smoke — PASS; visual/browser console — chưa xác minh

Web chạy thật ngoài sandbox tại `http://localhost:5134`. GET `/Account/Login` trả 200, có anti-forgery field, Password input, no-store và các security headers. Cả 7 tài nguyên Bootstrap/CSS/jQuery/validation trả 200. Đã dừng process sau kiểm tra.

Browser connector trả “The browser access host is unavailable”. Thử fallback Chrome UI không thực hiện được vì quyền điều khiển ứng dụng hết thời gian chờ. Chưa kiểm tra screenshot, responsive, thao tác bàn phím hoặc browser console; không dùng HTTP smoke để tuyên bố những kiểm tra này đạt.

## 5. Restore, build và dependency audit

| Kiểm tra | Kết quả |
| --- | --- |
| Restore công cụ HTTP | PASS ngoài sandbox; lần sandbox bị NU1301 do socket tới NuGet/signature endpoint bị chặn |
| `dotnet restore Project_SIMS.sln` | PASS |
| `dotnet build Project_SIMS.sln --no-restore` | PASS, **0 warning, 0 error**, 2,77 giây |
| Build SIMS.AuthenticationTests, `--no-restore` | PASS, **0 warning, 0 error**, 2,22 giây |
| Offline suite sau khôi phục mutation | **30/30 PASS** |
| SELECT-only probe hiện có | **PASS**, 13 command + 8 registration self-tests; live read 43 SELECT |
| Native NuGet audit production, include-transitive | Không báo package dễ bị tổn thương theo nguồn NuGet hiện tại |
| Native NuGet audit AuthenticationTests, include-transitive | Không báo package dễ bị tổn thương theo nguồn NuGet hiện tại |

Test host ban đầu trong sandbox gặp HTTP 500 do Windows Data Protection; cùng kiểm tra chạy ngoài sandbox đạt. Bộ offline hiện dùng EphemeralDataProtectionProvider **chỉ trong tool**, chạy được trong sandbox; production giữ Data Protection chuẩn, không dùng khóa tạm.

Lệnh từ thư mục solution:

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj
dotnet build tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --live
dotnet run --project Frontend/SIMS.Web --no-build --no-restore --launch-profile http
dotnet list Project_SIMS.sln package --vulnerable --include-transitive
dotnet list tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj package --vulnerable --include-transitive
```

Không đặt mật khẩu trong câu lệnh hoặc file source. Cấp `SIMS_TEST_EMAIL`/`SIMS_TEST_PASSWORD` qua môi trường tiến trình từ nguồn bí mật do người dùng kiểm soát. Tool trả 0 khi đạt, 1 khi lỗi, 2 khi arguments sai, 3 khi live thiếu credentials. Không dùng lệnh `dotnet test` không có test project để thay thế kết quả suite.

Artifacts tổng hợp không chứa giá trị credentials/cookie/hash:

- `tools/SIMS.AuthenticationTests/obj/latest-offline-result.json`: 30/30.
- `tools/SIMS.AuthenticationTests/obj/latest-live-result.json`: SKIP, Attempted=false.
- `tools/SIMS.AuthenticationTests/obj/latest-kestrel-smoke.json`: HTTP/assets/header checks.
- `tools/SIMS.DatabaseConnectionTest/obj/latest-result.json`: kết quả SELECT-only mới.

## 6. Hạn chế còn tồn tại và phạm vi dừng

- Chưa xác minh Login/Logout với EF stores và credential thật vì chưa có hai biến môi trường. Kết quả offline không được dùng để kết luận mật khẩu seed hợp lệ.
- Chưa xác minh hình ảnh/browser console/responsive do hạn chế công cụ nêu trên. Máy vẫn chưa có HTTPS development certificate hợp lệ; HTTP loopback Development là ngoại lệ đã duyệt. Không thay certificate store.
- Production chưa được triển khai hoặc kiểm tra chứng chỉ HTTPS/SQL thật. Khi đặt sau reverse proxy, cần cấu hình proxy được tin cậy riêng; không thêm cơ chế tin forwarded headers từ mọi client trong Bước 6A.
- Rate limiter đang ở bộ nhớ theo IP, phù hợp một instance; nhiều instance cần cơ chế chia sẻ được thiết kế riêng. Lockout tùy thuộc cờ hỗ trợ lockout của từng tài khoản; không thay dữ liệu seed để ép bật.
- Không có luồng 2FA, registration/recovery, Dashboard, CRUD hoặc role UI. Tài khoản yêu cầu 2FA không được đăng nhập hoàn tất bằng mật khẩu trong luồng hiện tại.
- Không chạy migration, EnsureCreated, Migrate hoặc seed; không sửa schema, dữ liệu học vụ hoặc tự thay mật khẩu. Bước này chưa thực hiện lần đăng nhập database nào nên không làm thay đổi AccessFailedCount/lockout của tài khoản thật.

Skills đã đọc và áp dụng: using-agent-skills, spec-driven-development (đặc tả đã duyệt), incremental-implementation, security-and-hardening, test-driven-development, debugging-and-error-recovery, code-review-and-quality, frontend-ui-engineering và browser-testing-with-devtools (workflow; DevTools MCP không có). Đã đọc computer-use khi thử fallback UI. **Dừng tại Bước 6A, không chuyển Bước 6B.**

Căn cứ chính thức cho các điểm mở rộng được dùng: [Identity/lockout/cookie](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-8.0), [open redirect](https://learn.microsoft.com/en-us/aspnet/core/security/preventing-open-redirects?view=aspnetcore-8.0), [HTTP integration testing](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-8.0), [rate limiting](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-8.0).
