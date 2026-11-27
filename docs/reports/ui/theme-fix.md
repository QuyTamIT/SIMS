# Sửa Light / Dark / System — 01/11/2026

Đã sửa và xác minh luồng chọn theme trong Chrome, gồm Homepage, Login và Student Portal. Giữ Inter/Lucide/blue-neutral; không đổi nghiệp vụ, Identity, database, quyền hoặc dependency.

## Nguyên nhân thực tế

1. **Account Menu đóng trước khi radio nhận click.** Trong `shell.js`, `focusout` xếp một microtask đóng popover nếu focus ra ngoài. Khi nhấn label Light/Dark/System, `pointerdown` làm radio hiện tại mất focus; microtask đóng menu trước khi thao tác click mặc định của label chọn radio mới. Trace Chrome ghi nhận `pointerdown → focusout → menu đóng → click rơi vào sidebar`, không có `change`. Preference vì thế vẫn là System/Dark sau reload. Đã tái hiện bằng thao tác chuột thật qua DevTools trước khi sửa.
2. **Homepage/Login thiếu bộ chọn ở header.** Chỉ có ba radio ở footer. Chrome với media preference Dark hiển thị trang tối theo System đúng thiết kế; khách phải cuộn xuống cuối mới đổi được. Trước sửa, click Light tại footer thực sự chuyển nền trang chủ thành trắng và lưu `sims.appearance=light`. Không kết luận sai rằng CSS variables hoặc `prefers-color-scheme` luôn ép Dark.
3. **Các lỗi phụ về initialization/storage.** Code cũ chỉ gắn handlers tại DOMContentLoaded; không hỗ trợ compact select. Nếu ghi storage thất bại nhưng đọc vẫn được, `pageshow` đọc lại key trống/cũ và ghi đè lựa chọn thủ công trong trang. Legacy `sims.student.appearance` được đọc lặp lại nhưng chưa chuyển sang key chung. Các trường hợp này đã được kiểm tra tập trung và sửa.

Palette `tokens.css`, `data-theme` và thứ tự ưu tiên thủ công trước OS vốn đã có. Không tìm thấy màu nền Dark hardcode trong CSS features/layouts hiện tại. Browser Link do Visual Studio chèn trên phiên cũ phát sinh lỗi CSP kết nối cổng khác, nhưng thử nghiệm Light ở footer vẫn thành công; đó không phải nguyên nhân đổi theme thất bại. Không nới CSP để che lỗi công cụ Development.

## File giao diện thay đổi

| File dưới `Frontend/SIMS.Web/` | Thay đổi |
| --- | --- |
| `wwwroot/js/shell.js` | Giữ popover trong thao tác pointer trên label; vẫn đóng khi Tab ra ngoài, Escape, click outside và đóng offcanvas. |
| `wwwroot/js/theme.js` | Một preference chung; đồng bộ select/radio bằng delegated change; initialization cả trước/sau DOMContentLoaded; chuyển/xóa legacy key; giữ lựa chọn trong trang khi storage không ghi được; OS changes chỉ tác động khi System. |
| `Views/Shared/Account/_ThemeSwitcher.cshtml` | Bộ chọn native Light/Dark/System gọn, có label hỗ trợ accessibility. |
| `Views/Shared/Public/_PublicHeader.cshtml` | Thêm bộ chọn dùng chung Homepage/Login/các trang public. |
| `Views/Shared/Layouts/_UiHead.cshtml` | Nạp theme đồng bộ trước mọi stylesheet cho cả ba layout public/auth/dashboard. Không thêm inline script hoặc đổi CSP. |
| `wwwroot/css/features/public.css` | Bố trí bộ chọn responsive; icon không chặn pointer; không thêm overlay. |
| `wwwroot/css/components/account.css` | Đặt containing block cho radio ẩn trong từng option. |
| `wwwroot/css/core/foundation.css` | Nền root dùng token; sửa màu Bootstrap còn cố định ở text-secondary, file-upload button, striped/active table tokens, dropdown active/disabled. Bảng/form/sidebar/header/account dropdown tiếp tục dùng palette chung. |

Tooling: thêm `theme-tests.cjs`, `theme-browser-tests.cjs`, `ThemeSnapshots.cs` trong `tools/SIMS.AuthenticationTests/`; thêm nhánh `--theme-snapshots` trong `Program.cs` của tool. Không sửa `src/**.cs`, project/config hoặc thêm package.

## Kết quả xác minh

- `dotnet restore Project_SIMS.sln --artifacts-path .artifacts/theme-fix/build`: đạt sau khi cho phép NuGet ngoài sandbox; lượt sandbox ban đầu bị NU1301/socket access denied.
- `dotnet build Project_SIMS.sln --no-restore --artifacts-path .artifacts/theme-fix/build`: **5 project, 0 warning, 0 error**. Build source cuối: 2,27 giây. Output riêng tránh khóa DLL của phiên Web đang chạy.
- Build test harness: **0 warning/error**. Chỉ gọi `--theme-snapshots`, không chạy regression suite.
- Node theme checks: **9/9**, khoảng 21 ms. Trước sửa, 6/8 checks đầu tiên thất bại; sau sửa và bổ sung kiểm tra ưu tiên key chung, 9/9 đạt. Bao gồm manual override/reload, System live, select/radio sync, legacy, cross-tab/clear, storage write failure/pageshow và late initialization.
- Chrome headless với profile riêng: **113/113**; **0 JS/CSP/HTTP asset errors**. Thao tác select bằng chuột/phím và radio bằng pointer thật, không gọi `element.click()` hoặc gán trực tiếp theme để tạo kết quả PASS.
- Đã xem screenshot Homepage Light/Dark, Login Dark/mobile, Student Dashboard Light/mobile và Account Menu Dark.
- Kestrel Development chạy tạm bản build ở cổng 5174: Homepage/Login **200**, header select có trong Razor output, `theme.js` đứng trước CSS. Đã dừng riêng tiến trình thử.
- SHA-256: **142 file C#/csproj/JSON trong `src/` không thay đổi**. SQL connection attempts của fixture host: **0**.

| Trang | Light → Dark → System + reload | Màu render/table/form/menu | Ghi chú |
| --- | --- | --- | --- |
| Homepage | PASS | PASS | Header/footer đồng bộ, mobile 320px |
| Login | PASS | PASS | Header, panel và fields, mobile 320px |
| Student Dashboard | PASS | PASS | Sidebar/topbar/account menu, mobile 320px |
| Student Courses | PASS | PASS | Bảng và filters |
| Student Registration | PASS | PASS | Bảng và form |
| Student Enrollments | PASS | PASS | Bảng và form |
| Student Grades | PASS | PASS | Bảng và filters |
| Student Settings | PASS | PASS | Settings/account menu/cross-tab đồng bộ |

Mỗi mode được thử với media preference đối nghịch khi có thể: Light trên OS Dark, Dark trên OS Light, System trên OS Dark. Sau đó đổi media preference Light/Dark trực tiếp để kiểm tra System cập nhật và lựa chọn thủ công không bị ghi đè. Theme được ghi nhận ngay khi body xuất hiện và sau reload; `color-scheme` cùng màu computed đúng mode. Không thay đổi cài đặt Windows toàn máy để kiểm thử.

Account menu còn được thử click outside, scroll trang khi menu mở, Escape/focus return, Enter/Space mở, Tab thoát; mobile đóng menu rồi offcanvas không để lại backdrop hoặc `overflow:hidden` trên body.

## Bằng chứng và chạy lại

- [Kết quả Chrome](../../../.artifacts/theme-fix/browser/results.json)
- [Ảnh trước sửa](../../../.artifacts/theme-fix/before.png)
- [Homepage Light](../../../.artifacts/theme-fix/browser/home-light.png), [Homepage Dark](../../../.artifacts/theme-fix/browser/home-dark.png)
- [Login Dark](../../../.artifacts/theme-fix/browser/Account-Login-dark.png), [Login mobile](../../../.artifacts/theme-fix/browser/Account-Login-320.png)
- [Student Light](../../../.artifacts/theme-fix/browser/Student-Dashboard-light.png), [Account Menu Dark](../../../.artifacts/theme-fix/browser/Student-account-menu-dark.png)
- [Kết quả Kestrel](../../../.artifacts/theme-fix/kestrel-results.json)

~~~powershell
node tools/SIMS.AuthenticationTests/theme-tests.cjs
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/theme-fix/build
dotnet build tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore --artifacts-path .artifacts/theme-fix/build
dotnet .artifacts/theme-fix/build/bin/SIMS.AuthenticationTests/debug/SIMS.AuthenticationTests.dll --theme-snapshots
node tools/SIMS.AuthenticationTests/theme-browser-tests.cjs
~~~

Browser tool dùng Chrome cài tại `C:/Program Files/Google/Chrome/Application/chrome.exe`, chỉ phục vụ GET từ loopback bằng HTML do MVC thật render với fixtures InMemory hiện có. Không dùng cookie/session hoặc credentials thật của người dùng. Việc đăng nhập Student trên SIMSDb và dữ liệu cá nhân thật **chưa kiểm tra**; không lấy fixture PASS làm bằng chứng cho luồng đăng nhập production.

Phiên debug Web hiện tại được giữ nguyên. Cần dừng/chạy lại và build output mặc định trong Visual Studio để nạp Razor mới vào phiên đó; chỉ refresh trình duyệt không thay assembly Razor cũ. Không khởi tạo Git/commit vì workspace chưa có repository.

Tham chiếu hành vi browser: [prefers-color-scheme](https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/At-rules/@media/prefers-color-scheme), [storage event](https://developer.mozilla.org/en-US/docs/Web/API/Window/storage_event), [Popover API](https://developer.mozilla.org/en-US/docs/Web/API/Popover_API).
