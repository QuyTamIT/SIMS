# Public UI & Auth Refresh

## 1. Phạm vi và quyết định

Hoàn thành nâng cấp homepage, Login và auth entry flow theo thương hiệu SIMS xanh dương/trắng. Kiểm tra workspace, AGENTS.md, README, tasks và kết quả Phase 8 trước khi sửa; workspace không có Git repository. Tái sử dụng Bootstrap 5, Segoe UI, tokens trong foundation.css, logo và SVG icons hiện có.

Người dùng xác nhận **chưa có email/kênh hỗ trợ chính thức**. Vì vậy Forgot Password và Request Access là trang hướng dẫn liên hệ quản trị viên/đơn vị đào tạo. Không có biểu mẫu gửi yêu cầu giả, email mẫu, public self-registration hoặc luồng reset mật khẩu tự động.

Giữ nguyên nghiệp vụ, Identity, phân quyền, cookie/HTTPS/SQL certificate policy và database. Controller Web mới chỉ trả về các view hướng dẫn; không inject UserManager/DbContext, tra cứu email hoặc lưu dữ liệu. Không Migration/Seed/EnsureCreated, không sửa schema hoặc ghi thử SIMSDb.

## 2. Giao diện đã triển khai

### Homepage `/`

- Hero có thông điệp học vụ, CTA Login hoặc mở `/Dashboard` khi đã đăng nhập; CTA phụ dẫn tới tính năng.
- Minh họa chức năng bằng HTML/SVG của SIMS, có caption tổng quan, không dùng hồ sơ, dashboard hay số liệu vận hành giả.
- Quick facts **03 vai trò / 04 nhóm nghiệp vụ / 01 hệ thống** là thông tin phạm vi nền tảng, có nhãn rõ. Không truy vấn/công khai số tài khoản, sinh viên, giảng viên hoặc dữ liệu cá nhân.
- Role cards Student, Faculty, Administrator mô tả đúng chức năng hiện có. Các CTA không tự chọn/cấp role; Login/Dashboard vẫn điều hướng theo quyền của tài khoản.
- Sáu feature highlights: hồ sơ, môn/phân công, đăng ký học, điểm, tài khoản và CSV. Không quảng bá lớp học phần, lịch học, Excel hay chức năng chưa có.
- How-it-works: nhận tài khoản từ quản trị viên → mở link thiết lập mật khẩu riêng → đăng nhập và vào không gian được cấp.
- Khối hỗ trợ và footer mới có đường dẫn rõ, không có nút/menu giả.

### Login và auth pages

- Header/footer dùng chung với homepage. Auth frame có phần giới thiệu SIMS và form/hướng dẫn; màn hình hẹp chuyển một cột, không lặp lại panel giới thiệu.
- Giữ Email/Password/ReturnUrl, anti-forgery, autocomplete, password masking, show/hide, validation, loading/double-submit states và thông báo lỗi an toàn.
- Quên mật khẩu nằm ngay cạnh nhãn Password; các đường dẫn cấp tài khoản/kích hoạt xuất hiện trong panel và footer.
- Password setup dùng lại `/Account/SetPassword` và token Identity hiện có. Nếu thiếu link, hiển thị hướng dẫn thay vì form không thể hoàn thành. Link hợp lệ phía client chỉ mở form; **server Identity vẫn quyết định token hợp lệ hay không**.
- Fragment được đọc vào hidden fields rồi bỏ khỏi URL history; từ chối fragment thiếu, trùng tham số hoặc vượt giới hạn. Nhận được link mới trên cùng trang qua hashchange; giữ trạng thái postback khi server trả lỗi. Không đưa token vào query string/localStorage/log.
- Thay validation summary mặc định bằng shared Razor partial để tránh placeholder có inline style, phù hợp CSP đang giữ nguyên. Cả server errors và jQuery unobtrusive validation đã kiểm thử.
- Favicon SVG tái sử dụng dấu hiệu logo SIMS; không tải font, ảnh, CSS hoặc JS từ CDN mới.

## 3. Routes và hành vi thực tế

| Route | Hành vi |
|---|---|
| `/` | Homepage; CTA đổi theo trạng thái đăng nhập |
| `/Account/Login` GET/POST | Login bằng backend Identity hiện có; điều hướng/ReturnUrl vẫn kiểm tra phía server |
| `/Account/ForgotPassword` GET | Hướng dẫn kiểm tra thông tin và liên hệ quản trị viên; không gửi email/reset tự động |
| `/Account/RequestAccess` GET | Hướng dẫn xin tài khoản có xác minh; không nhận đơn hoặc tự tạo user/role |
| `/Account/Activation` GET | Hướng dẫn mở link riêng; tài khoản disabled phải được đơn vị quản lý xem xét |
| `/Account/SetPassword` GET/POST | Thiết lập mật khẩu lần đầu qua token hiện có; UI được làm lại, backend không đổi |
| `/Account/Logout` POST | Giữ nguyên anti-forgery và cơ chế sign-out |

Ba trang hướng dẫn chỉ nhận GET, POST trả 405. `/Account/Register` vẫn không tồn tại. Query `email`/`role` gửi vào trang hướng dẫn không được tra cứu, phản chiếu hay dùng cấp quyền. Các trang auth/hướng dẫn no-store; auth layout thêm noindex. Kích hoạt không đồng nghĩa tự bật IsActive hoặc reset tài khoản đã có mật khẩu.

## 4. Responsive, interaction và accessibility

- Public CSS chỉ nạp qua public/auth layouts, không thay stylesheet Dashboard/management.
- Hero, role cards, feature grid, các bước và footer thích ứng desktop/tablet/mobile. Auth form có khoảng cách, labels và trạng thái lỗi rõ; không dùng màu làm thông báo duy nhất.
- Hover border/shadow/translate nhẹ cho role cards; button transitions; fade-in khi vào trang và smooth scroll. Tôn trọng prefers-reduced-motion; nội dung chính không phụ thuộc script reveal.
- Dùng heading hierarchy, một main/h1 mỗi trang, labels/aria-describedby, current-page links, skip link, focus-visible và nút show/hide có aria-pressed.
- Đã xem ảnh thực tế homepage/Login desktop/mobile và trang hỗ trợ/tablet; browser checks không thấy tràn ngang ở các viewport đã đo.

## 5. Kết quả kiểm thử ngày 31/10/2026

| Kiểm tra | Kết quả đã chạy |
|---|---|
| Restore solution + test tool | PASS; cần chạy NuGet ngoài sandbox sau lỗi NU1301/socket bị chặn |
| `dotnet build Project_SIMS.sln --no-restore --artifacts-path .artifacts/public-ui` | PASS, **0 warning / 0 error** |
| Public/auth HTTP mới `--public-ui-offline` | **8/8 PASS** |
| Auth/Dashboard `--offline` | **57/57 PASS** |
| UI Foundation | **7/7 PASS** |
| Student / Faculty / Academic regressions | **35/35 + 38/38 + 55/55 PASS** |
| Phase 8 | **48/48 PASS**, gồm first-password/login/logout bằng Identity thật trong EF InMemory |
| Tổng .NET executable harness | **248/248 PASS**; không dùng `dotnet test` để suy diễn discovery |
| Node interaction tests | **15 checks PASS**: management 3, reference picker 3, password setup 9 |
| Chrome headless thật | **35/35 PASS**, 24 tổ hợp trang/viewport và các interaction checks |
| Browser console/CSP/network tài nguyên trang | **0 lỗi**, 0 POST hoặc tài nguyên ngoài origin được thử tải |
| NuGet vulnerability audit | Không báo package dễ tổn thương từ nguồn hiện tại; không thêm/nâng dependency |

Chrome kiểm tra sáu trang Home, Login, Forgot Password, Request Access, Activation, SetPassword tại **320, 768, 1024, 1440px**: landmarks, ảnh, horizontal overflow, screenshot; thêm keyboard skip link, show/hide, validation Login/confirm password, missing-link state, same-page fragment handling và reduced motion. Focus check chạy sau frame render, không lấy trạng thái trung gian trước khi browser áp CSS focus.

Browser access host của CUA không khả dụng. Đã dùng Chrome headless với **profile riêng**, server Kestrel local riêng và CDP, không dùng/tab đang mở của người dùng. Runner chỉ cho phép GET tới origin local; dừng server/browser do mình khởi tạo sau phép thử. Không thực hiện live SQL login, gửi POST vào SIMSDb hoặc thay đổi tài khoản thật. Token dùng trong kiểm tra DOM là giá trị tổng hợp không được gửi tới server.

Bằng chứng:

- `tools/SIMS.AuthenticationTests/obj/latest-public-ui-offline-result.json` cùng các file kết quả regression hiện có.
- `.artifacts/public-ui/browser/result.json`: 35 pass, 0 fail, errors=[], blockedRequests=0, liveLoginTested=false, sqlWritesTested=false.
- [Homepage desktop](../../../.artifacts/public-ui/browser/home-1440.png), [homepage mobile](../../../.artifacts/public-ui/browser/home-320.png), [Login desktop](../../../.artifacts/public-ui/browser/login-1440.png), [Login mobile](../../../.artifacts/public-ui/browser/login-320.png). Đủ 24 screenshot nằm cùng thư mục.

Các lỗi được phát hiện/sửa trong vòng RED–GREEN: routes/nội dung chưa có, missing-link form, fragment mới trên cùng trang và inline-style placeholder của validation summary. Regression UI cũ được điều chỉnh để tiếp tục chặn menu Home/Privacy mặc định **ở header**; footer hiện có liên kết thông tin tài khoản có nội dung phù hợp, không phải scaffold menu. Không bỏ test, bỏ CSRF, nới CSP hoặc đổi backend để làm test xanh.

## 6. Lệnh tái kiểm tra

```powershell
dotnet restore Project_SIMS.sln --artifacts-path .artifacts/public-ui
dotnet build Project_SIMS.sln --no-restore --artifacts-path .artifacts/public-ui
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/public-ui
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/public-ui --no-restore -- --public-ui-offline
# Sau khi build tool, dùng --no-build --no-restore với các mode:
# --offline, --ui-foundation-offline, --student-offline, --faculty-offline,
# --academic-offline, --phase8-offline.
node tools/SIMS.AuthenticationTests/management-form-tests.cjs
node tools/SIMS.AuthenticationTests/reference-picker-tests.cjs
node tools/SIMS.AuthenticationTests/password-setup-tests.cjs
node tools/SIMS.AuthenticationTests/public-browser-tests.cjs
dotnet list Project_SIMS.sln package --vulnerable --include-transitive
```

Browser runner cần Chrome tại đường dẫn Windows được khai báo trong script, Node có WebSocket (phiên này Node 24) và Web đã build ở artifacts trên. Chỉ chạy trên máy Development với cấu hình local hợp lệ. Artifacts riêng tránh DLL bị khóa bởi Visual Studio. Nếu đang debug ứng dụng cũ, dừng và chạy lại phiên debug để nạp Razor mới; không tự dừng phiên của người dùng.

## 7. Review và giới hạn

Review correctness/readability/architecture/security/performance: shared partials tách theo nội dung; không thêm framework/dependency; public pages không truy vấn DB; giữ ranh giới Application/Persistence/Domain và auth backend. Kiểm tra hash xác nhận các tầng đó, AccountController, PasswordSetupController, Security và appsettings không đổi.

Forgot Password/Request Access chưa là quy trình gửi email/ticket; cần kênh vận hành và đặc tả riêng trước khi triển khai. Link thiết lập mật khẩu có thời hạn và cần JavaScript để đọc fragment; đây là cơ chế sẵn có, không chuyển token sang URL query. Quick facts là thông tin chức năng, không thay thế dashboard thống kê thật.

Đã kiểm tra Chrome headless tại viewport nêu trên; chưa kiểm tra Safari/Firefox, thiết bị vật lý, screen reader hoặc chứng nhận WCAG đầy đủ. Không có live login SQL/write test trong phạm vi UI này; kết quả Identity tích hợp sử dụng InMemory, browser chỉ kiểm chứng giao diện/GET. Không công bố PASS cho phần chưa thực hiện.

## 8. Danh sách file

### File mới

- `docs/reports/ui/public-ui-auth-refresh.md`
- `Frontend/SIMS.Web/Controllers/Authentication/AccountHelpController.cs`
- `Frontend/SIMS.Web/Views/Account/Activation.cshtml`
- `Frontend/SIMS.Web/Views/Account/ForgotPassword.cshtml`
- `Frontend/SIMS.Web/Views/Account/RequestAccess.cshtml`
- `Frontend/SIMS.Web/Views/Home/_HomeFeatures.cshtml`
- `Frontend/SIMS.Web/Views/Home/_HomeGettingStarted.cshtml`
- `Frontend/SIMS.Web/Views/Home/_HomeRoles.cshtml`
- `Frontend/SIMS.Web/Views/Home/_HomeWorkspace.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Account/_AuthIntroduction.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Account/_AuthLinks.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Account/_AuthValidationSummary.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Public/_PublicFooter.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Public/_PublicHeader.cshtml`
- `Frontend/SIMS.Web/wwwroot/css/features/public.css`
- `Frontend/SIMS.Web/wwwroot/images/sims-mark.svg`
- `tools/SIMS.AuthenticationTests/PublicUiSuite.cs`
- `tools/SIMS.AuthenticationTests/public-browser-tests.cjs`

### File đã chỉnh sửa

- `docs/design/DESIGN.md`
- `docs/requirements/PRODUCT.md`
- `README.md`
- `Frontend/SIMS.Web/Views/Account/Login.cshtml`
- `Frontend/SIMS.Web/Views/Account/SetPassword.cshtml`
- `Frontend/SIMS.Web/Views/Home/Index.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Layouts/_AuthLayout.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Layouts/_Layout.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Public/_LoginPartial.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Layouts/_UiHead.cshtml`
- `Frontend/SIMS.Web/wwwroot/css/features/auth.css`
- `Frontend/SIMS.Web/wwwroot/js/features/password-setup.js`
- `docs/tasks/plan.md`
- `docs/tasks/todo.md`
- `tools/SIMS.AuthenticationTests/Program.cs`
- `tools/SIMS.AuthenticationTests/UiFoundationSuite.cs`
- `tools/SIMS.AuthenticationTests/password-setup-tests.cjs`

Hoàn thành Public UI & Auth Refresh và dừng; không triển khai self-registration, recovery backend, gửi thông báo hoặc module học vụ mới.
