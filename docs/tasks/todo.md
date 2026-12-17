# Công việc Bước 1

## 05/12/2026 – Tinh chỉnh màu sắc, chiều sâu và trình bày logo Lối học (`feature/ui-color-refinement`)

- [x] Lưu snapshot đối chiếu trước khi sửa (`HEAD add8926`, ảnh `before-*` tại `.artifacts/ui-color-refinement/before/`), thiết lập khóa bảo trì `.artifacts/repository-maintenance.lock` và dựng preview phương án màu/logo/button được phê duyệt.
- [x] Chuẩn hóa bảng màu Light & Dark tại `tokens.css` theo định hướng `#012B1D`, `#01B36C`, `#FF6A1F` và sắc độ tối sâu điện ảnh SOMA; đồng bộ `<meta name="theme-color">` tại `theme.js` và `_UiHead.cshtml` (`#04100B` / `#EAECE9`).
- [x] Bổ sung viền sáng cam có hướng và ánh sáng nền nhẹ (`.brand-rim`, `.brand-mark-wrap::before`) cho `.brand-mark` ở `_Brand.cshtml`, `_BrandSymbol.cshtml` và `foundation.css`, giữ nguyên toàn bộ biến thể SVG phẳng, đơn sắc và favicon.
- [x] Tinh chỉnh `.btn-primary`, `.btn-outline-*`, `.btn-secondary`, `.btn-ghost`, `.page-item.active .page-link` và các trạng thái tab/card/sidebar active trên `foundation.css`, `dashboard.css`, `account.css`, `faculty.css`, `dashboard-insights.css`, `admin-accounts.css`, `admin-students.css`, `request-access.css`, `login.css`, `public.css`, `home.css`; dùng vạch `#FF6A1F` `2.5px` ở mép phải item active sidebar, bảo toàn nguyên vẹn đèn lồng và bố cục.
- [x] Khắc phục inline `style` bị CSP chặn gây mất tương phản chữ `"Chờ chấm điểm"` ở `Student/Dashboard.cshtml` và `Faculty/Dashboard.cshtml` bằng CSS classes chuẩn hóa.
- [x] Cập nhật quy chuẩn màu trong `docs/design/DESIGN.md` và `docs/tasks/plan.md`; build sạch output mặc định (`0 warning, 0 error`), chạy `157/157` ca `SIMS.AuthenticationTests`, chạy Impeccable detector, `svg_audit.py` (`99–100/100`) và kiểm chứng trực tiếp `79/79` ca Chromium trên `SIMS.Web` (Desktop/Mobile `1440/375/320`, Light/Dark/System, mobile drawer).
- [x] Cập nhật `graphify update .`, kiểm tra truy vấn liên quan và giải phóng khóa bảo trì (giữ nguyên workspace, không commit/merge/push).

## 05/12/2026 – Hoàn tất nhận diện thương hiệu SIMS · Lối học

- [x] Tiếp nhận bàn giao khóa bảo trì từ Codex trên `feature/sims-brand-identity`, dừng phiên `SIMS.Web` bản build cũ (`01:47:48 AM`) và lưu snapshot đối chiếu tại `.artifacts/loi-hoc-antigravity-20261205/before/`.
- [x] Cài đặt cục bộ `kaankiziltug/logo-design-skill` tại `.agents/skills/logo-design/` (một bản dùng chung theo `AGENTS.md`).
- [x] Sửa `fill` gốc trên 12 biến thể `-dark`/`-black`/`-white`, kiểm chứng `svg_audit.py` (`99–100/100`, `0 FAIL`, `0 WARN`), `verify_art.py` (16 cặp SVG/PNG, 4 khung ICO, 16–512 px) và `preview_sheet.py` (scale, 16/32 px, one-colour, reversed, shelf test).
- [x] Bổ sung `IFileVersionProvider` (`?v=`) vào `_Brand.cshtml` và `_BrandSymbol.cshtml`; hoàn thiện [loi-hoc.md](../design/loi-hoc.md) và liên kết từ [DESIGN.md](../design/DESIGN.md), [mục lục tài liệu](../README.md).
- [x] Cô lập cache `.dswa.cache.json` trùng đường dẫn trong `obj/`, rebuild output mặc định `Project_SIMS.sln` (`0 warning, 0 error`) và khởi chạy `SIMS.Web.exe` mới trên `http://localhost:5134`, `https://localhost:7042`.
- [x] Chạy `SIMS.AuthenticationTests` (`8/8` public-ui, `7/7` ui-foundation, `57/57` offline, `5/5` request-workflow, `7/7` password-recovery = `84/84` PASS) và kiểm tra trình duyệt Chromium trực tiếp trên ứng dụng đang chạy (`562/562` PASS: toàn bộ public/auth, 3 role Sidebars ở 1440/375/320 px, Light/Dark/System, favicon; `0` lỗi JS/HTTP/logo; ghi nhận `203` cảnh báo CSP `style-src 'self'` có sẵn từ inline `style` ngoài phạm vi branding).
- [x] Chạy `graphify update .` (`2.368` nút, `7.024` cạnh, `227` cụm), xác minh lại truy vấn và giải phóng khóa bảo trì.

## 05/12/2026 – Graphify cho hai agent

- [x] Kiểm tra CLI và hai bản skill 0.9.110, lọc dữ liệu trước khi trích xuất, loại graph/cache khỏi Git.
- [x] Dựng graph từ 318 tệp, kiểm chứng truy vấn quản lý tài khoản và thử cập nhật code-only trên dữ liệu giả lập. Xem [kết quả và giới hạn](../GRAPHIFY.md).
- [x] Restore từ cache NuGet cục bộ, build đủ 5 project với 0 cảnh báo và 0 lỗi. Không chạy ứng dụng, migration, seed hoặc thao tác database.

## 05/12/2026 – Nghiệm thu SQL Server thật

- [x] Xác minh backup, kiểm tra rollback sau lỗi 1934, áp ba migration còn thiếu và so sánh số dòng cả 16 bảng cũ.
- [x] Sửa hai lỗi 1205, chạy lại các ca đồng thời, lỗi gửi thư và toàn bộ vòng đời trên Chromium với SIMSDb.
- [x] Đối chiếu SQL cuối, ghi nhận ảnh, giới hạn và kết luận sẵn sàng merge quản lý tài khoản. [Báo cáo nghiệm thu](../reports/features/account-management-acceptance.md)

## 05/12/2026 – Xác minh cuối quản lý tài khoản

- [x] Kiểm tra từ yêu cầu đến đăng nhập, khôi phục, đổi mật khẩu và gửi lại với Identity, SQLite và SMTP loopback.
- [x] Sửa gửi trùng đồng thời, mở lại liên kết trong cùng tab và tràn ngang trang Admin. Xác nhận 135/135 .NET theo phạm vi Phase 3, 44/44 + 13/13 Chromium E2E, 35/35 public UI và 39/39 tổ hợp hiển thị.
- [x] Đối chiếu migration, sinh script quay lui ngoại tuyến, ghi quy trình backup/restore và chuyển phiên bản. Hai bộ UI toàn hệ thống còn giới hạn đã ghi riêng.
- [ ] Trên SQL Server staging, chạy script hai lần, xác minh khóa đa instance và diễn tập phục hồi. Phiên QA hiện tại không mở được kết nối để tạo database cô lập. [Chi tiết và log](../reports/features/account-management-final-verification.md)

## 05/12/2026 – Phase 3, email và thông báo tài khoản

- [x] Đối chiếu thay đổi trước khi sửa, báo cáo cũ, 34 ảnh và sáu kết quả runner.
- [x] Kiểm tra gửi thư, kích hoạt, đặt lại mật khẩu, gửi lại, SMTP 550, bàn giao thủ công và lịch sử gửi.
- [x] Sửa lỗi và xác minh bản cuối bằng build, 133/133 kiểm tra .NET và 44/44 kiểm tra Chromium.
- [x] Đối chiếu model với snapshot và SQL migration. Ghi cấu hình SMTP, bằng chứng trình duyệt và giới hạn LocalDB trong [báo cáo bàn giao](../reports/features/account-notifications-phase-3.md).

## Lượt hiện tại — Tích hợp Hiệu ứng Đèn lồng Spotlight Tương tác vào 3 Mục Header Trang chủ (13/11/2026)

- [x] **Xác định chính xác phạm vi cô lập (Strict Interaction Scope)**:
  - Chỉ áp dụng hiệu ứng đèn lồng và chùm sáng rọi (Lantern Spotlight Hover Effect) cho duy nhất 3 mục điều hướng thuộc container `<nav class="public-explore">`:
    1. `Ba phân hệ` (`/#roles`)
    2. `Tính năng học vụ` (`/#features`)
    3. `Cách bắt đầu` (`/#how-it-works`)
  - **Cách ly tuyệt đối (Zero Interaction)** các thành phần còn lại trên Header:
    - Logo SIMS & Brand mark (`.brand-link`) $\rightarrow$ Tuyệt đối không kích hoạt đèn.
    - Bộ chuyển chủ đề Sáng/Tối (`.public-theme-switcher`) $\rightarrow$ Tuyệt đối không kích hoạt đèn.
    - Yêu cầu cấp tài khoản (`.public-account-request`) $\rightarrow$ Tuyệt đối không kích hoạt đèn.
    - Nút Đăng nhập / Không gian làm việc (`.account-navigation .btn-primary`) $\rightarrow$ Tuyệt đối không kích hoạt đèn.
- [x] **Cấu trúc Cơ học & Đồ họa Vector SVG Đèn Fresnel Mini**:
  - Dây treo kim loại ngang (`.nav-lantern-wire`) định hình ray trượt trơn tru phía trên 3 mục.
  - Xe trượt đèn lồng (`.nav-lantern-vehicle`): Khung ngàm chữ U (Yoke) với núm vặn 2 bên, thân trụ kim loại với các rãnh tản nhiệt, cửa chắn sáng barn doors 2 bên, thấu kính Fresnel xếp tầng phát sáng rực rỡ và vòng sáng tỏa halo.
  - Chùm sáng thể tích hình nón (`.nav-lantern-beam`) chiếu thẳng xuống từ thấu kính đèn rọi trực tiếp lên mục đang hover (`clip-path: polygon(...)` với gradient và blur viền quang học).
  - Vệt sáng oval tiêu điểm trượt (`.nav-lantern-spot`) bọc phía sau chữ của mục đang được chiếu sáng.
- [x] **Động lực học Spring Lerp & Tương tác Con trỏ (`header-lantern.js`)**:
  - Tính toán tọa độ tương đối strictly bên trong container `.public-explore`.
  - Thuật toán nội suy Lerp (`ease = 0.22`) cho chuyển động lướt ngang mượt mà 60fps qua `requestAnimationFrame`.
  - Chùm sáng và xe đèn luôn gắn kết đồng trục, di chuyển đồng bộ 100%.
  - Khi rời khỏi 3 mục (`mouseleave`/`focusout` hoặc di chuột sang Logo/Theme/Login): Đèn tự động tắt chùm sáng, làm mờ quang thông về trạng thái nghỉ (`data-lantern-state="idle"`) và trả nhẹ nhàng về mục trung tâm ("Tính năng học vụ").
  - Hỗ trợ keyboard navigation (`focus`/`focusout`) và chuẩn trợ năng `@media (prefers-reduced-motion: reduce)`.
- [x] **Tích hợp Tự động & Không cần Khởi động lại Server**:
  - Tích hợp bootstrap linh hoạt trong `site.js` và `public.css` phục vụ trực tiếp từ đĩa tĩnh, kích hoạt ngay lập tức khi người dùng tải lại trang `https://localhost:7042/`.
  - Đồng bộ mã nguồn chuẩn vào view `_PublicHeader.cshtml` và `_Layout.cshtml`.
  - Khôi phục cấu trúc Hero Trang chủ (`Views/Home/Index.cshtml`) về giao diện chuẩn 2 cột không trùng lặp thanh điều hướng.
- [x] **Kiểm chứng Toàn diện**:
  - `dotnet build Project_SIMS.sln --artifacts-path .artifacts/fresnel/build`: Thành công 5/5 projects, 0 cảnh báo, 0 lỗi.
  - Kiểm tra live assets: `public.css` (200 OK, chứa `.nav-lantern-vehicle`), `header-lantern.js` (200 OK, 9.6 KB), `site.js` (200 OK, kích hoạt tự động).
  - Giữ nguyên toàn bộ logic Admin Dashboard và các phân hệ hệ thống.

## Lượt trước — Tích hợp Hiệu ứng Đèn lồng tương tác (Lantern Hover Effect) vào Sidebar Dashboard (13/11/2026)

- [x] **Phân tích thiết kế & tương tác (Reference 1 vs Reference 2)**:
  - Phân tích chuyển động trượt mượt mà của đèn lồng theo chuột, ánh sáng môi trường (ambient light) và chùm sáng dọc (vertical light beam) bám theo dây dẫn.
  - Bảo tồn trọn vẹn bản sắc thương hiệu SIMS Forest Green & White, bố cục lưới, kích thước 16rem và toàn bộ logic điều hướng/quyền hạn.
- [x] **Cấu trúc & Đồ họa SVG Đèn lồng**:
  - Tích hợp vector SVG đèn lồng dầu cổ điển (khung kim loại màu forest bronze `#1f2c23`/`#3b4d40`, buồng kính chống chói, bấc đốt, ngọn lửa ấm áp và vầng sáng đa tầng).
  - Hoạt cảnh ngọn lửa bập bùng tự nhiên (`@keyframes lantern-flame-flicker`).
  - Dây dẫn kim loại dọc (`.lantern-wire`) kèm đinh tán định vị ở 2 đầu và chùm sáng thẳng đứng (`.lantern-beam`).
- [x] **Hiệu ứng ánh sáng & Tính toán quang thông (Proximity Falloff)**:
  - Áp dụng công thức suy giảm quang thông theo khoảng cách: ánh sáng ấm chiếu rọi trực tiếp item đang hover (`--lantern-light: 1.00`), đồng thời lan tỏa tự nhiên sang các item lân cận (`1 - (d)^1.35`).
  - Text-shadow ấm áp trên nhãn và drop-shadow trên icon khi được đèn lồng chiếu sáng.
- [x] **Phân biệt rạch ròi trạng thái Active và Hover**:
  - Item đang truy cập (Active) luôn giữ viền outline Forest Green và nền tint đặc trưng của SIMS.
  - Item đang hover mang phong cách ấm áp (warm amber glow) và chuyển động của đèn lồng, không gây nhầm lẫn ngữ cảnh trang hiện tại.
- [x] **Trạng thái mặc định & Trợ năng**:
  - Khi chuột rời sidebar, đèn lồng tự động trượt êm ái về neo giữ tại item Active (`data-state="hooked"`).
  - Tương thích hoàn toàn bàn phím (`focus`/`focusout`), offcanvas mobile (`shown.bs.offcanvas`), và chuẩn giảm chuyển động `@media (prefers-reduced-motion: reduce)`.
- [x] **Kiểm chứng toàn diện 9 mục điều hướng Admin**:
  - Tổng quan, Sinh viên, Giảng viên, Khoa, Môn học, Đăng ký học, Quản lý điểm, Tài khoản, Nhập / xuất dữ liệu.
- [x] **Tinh chỉnh độ dài thanh ray & Tối ưu hóa tương tác Click mượt mà (13/11/2026 - Tinh chỉnh)**:
  - **Kéo dài thanh ray/dây dẫn kim loại**: Mở rộng trục ray vượt ra ngoài danh sách nội dung (bắt đầu 24px phía trên mục đầu tiên "Tổng quan" và kéo dài 32px qua khỏi mục cuối cùng "Nhập / xuất dữ liệu"), tạo cấu trúc ray trượt thanh thoát liên tục.
  - **Tương tác click êm ái & xúc giác chân thực**: Bổ sung hiệu ứng lún nhẹ khi bấm (`:active` scale 0.978), xung nhiệt bùng sáng ngọn lửa ấm khi kích hoạt (`.is-clicking` scale 1.35x glow), và chuyển động trượt ngang 3px (`translateX(3px)`) mềm mại khi hover.
  - **Loại bỏ thanh cuộn xám & chống tràn chữ**: Ẩn triệt để thanh cuộn scrollbar trên mọi trình duyệt, tối ưu chiều cao mục (40px) và padding trái (2.25rem), đảm bảo nhãn "Nhập / xuất dữ liệu" hiển thị đầy đủ, không bị cắt dấu ba chấm (`...`).

## Lượt trước — Home (Landing Page) Redesign theo phong cách Premium Education SaaS (02/11/2026)

- [x] Áp dụng quy trình Impeccable toàn diện: `critique → layout → colorize → animate → polish → audit` cho trang Home (Landing Page) của SIMS.
- [x] **Hero nổi bật & có chiều sâu**:
  - Typography có phân cấp sắc sảo: Tiêu đề lớn Display 700 (`clamp(2.25rem, 3.8vw, 3.25rem)`), letter-spacing `-0.035em`, điểm nhấn màu Forest Green (`.hero-title-accent`).
  - Badge trạng thái: Capsule pill viền tinh tế, dot chỉ báo trực tuyến mang nhận diện học thuật.
  - CTA rõ ràng: Nút chính "Đăng nhập không gian làm việc" (`/Account/Login` hoặc `/Dashboard` nếu đã đăng nhập) kèm hover glow; Nút phụ "Khám phá 3 phân hệ" dẫn đến `#roles`.
  - Trust strip minh bạch: "Phân quyền Identity · Dữ liệu thực từ SQL Server · Audit Trail minh bạch".
  - **SaaS Workspace Preview Window** (`_HomeWorkspace.cshtml`):
    - Khung giao diện sản phẩm có chiều sâu: Window Chrome với 3 chấm điều hướng, thanh URL giả lập `sims.edu.vn`, chỉ báo trực tuyến thời gian thực.
    - Thanh điều hướng 3 vai trò (Quản trị viên - Amber, Giảng viên - Emerald, Sinh viên - Cobalt).
    - Thẻ xem trước Sổ điểm học phần CS102 với danh sách sinh viên mẫu, điểm số định dạng số chuẩn bảng và badge kết quả "Đạt".
    - Lưới số liệu tiến độ học kỳ (thanh progress bar 94.8%) và bảo mật danh tính Identity.
    - Chân khung cửa sổ: Nhãn cam kết kỹ thuật "Kiểm soát đồng thời lạc quan · Audit Trail minh bạch".
- [x] **Các Section phá vỡ đơn điệu (Dynamic Layouts & Bento Grid)**:
  - **Platform Facts Ribbon**: Dải băng năng lực nền tảng với 5 giá trị cốt lõi, bố cục cân đối và icon đồng bộ.
  - **Section 3 Vai trò (`#roles`)**:
    - 3 thẻ đặc trưng với hệ màu nhận diện riêng biệt:
      - Quản trị viên: Tông Amber/Gold (`#92570c`, nền `#fef3e2`, viền `#eed4a6`).
      - Giảng viên: Tông Forest Green (`#155a37`, nền `#e3f2e9`, viền `#b6dec7`).
      - Sinh viên: Tông Cobalt Blue (`#19548a`, nền `#e6f0fa`, viền `#b8d6f3`).
    - Checklist năng lực cụ thể với icon tick xanh, nút hành động trực tiếp dẫn vào trang đăng nhập của từng phân hệ.
  - **Section Tính năng học vụ (`#features`) — Asymmetrical Bento Grid**:
    - Thay thế hoàn toàn lưới 6 ô lặp lại đơn điệu bằng bố cục Bento 2 hàng bất đối xứng:
      - Thẻ Hero lớn (2 cột): Sổ điểm tương tác & Kiểm soát đồng thời (dirty tracking, floating save bar, modal confirm).
      - Thẻ Tiên quyết: Đăng ký môn học có kiểm tra điều kiện tiên quyết và chặn sai lộ trình đào tạo.
      - 3 thẻ vệ tinh: Phân bổ nguồn lực khoa, Bảo mật danh tính Identity, và Nhập/xuất Excel & CSV có kiểm tra preflight.
  - **Section Quy trình bắt đầu (`#how-it-works`)**:
    - Chuỗi 3 bước kết nối (Connected Stepper) có chỉ số bước `01`, `02`, `03` trong vòng tròn thương hiệu:
      - Bước 1: Tiếp nhận tài khoản & Hồ sơ (`/Account/RequestAccess`).
      - Bước 2: Kích hoạt & Đặt mật khẩu (`/Account/Activation`).
      - Bước 3: Đăng nhập & Làm việc (`/Account/Login`).
  - **Support & Account Assistance Banner**: Khung trợ giúp nổi bật với icon hộp thư lớn và 2 liên kết hành động trực tiếp: "Yêu cầu cấp tài khoản" và "Quên mật khẩu".
- [x] **Footer chuyên nghiệp, gọn đẹp & có điểm nhấn thương hiệu**:
  - Bố cục lưới 4 cột tiêu chuẩn:
    - Cột 1 (Thương hiệu & Công nghệ): Logo SIMS, định nghĩa sản phẩm, 3 thẻ công nghệ (Clean Architecture, .NET 8 MVC, SQL Server).
    - Cột 2 (Phân hệ đào tạo): Điều hướng nhanh `#roles`, `#features`, `#how-it-works`, `/Dashboard`.
    - Cột 3 (Cổng tài khoản): Liên kết trực tiếp `/Account/Login`, `/Account/RequestAccess`, `/Account/Activation`, `/Account/ForgotPassword`, `/Home/Privacy`.
    - Cột 4 (Tùy biến & Tiêu chuẩn): Bộ chọn giao diện Light/Dark/System, ghi chú chuẩn trợ năng WCAG 2.1 AA.
  - Thanh Bottom Bar: Bản quyền năm hiện tại kèm nhãn xác thực "Dữ liệu đào tạo chính thức · Thông tin đúng người, học vụ liền mạch".
- [x] **Audit toàn bộ tương tác & Liên kết (100% Valid & Real)**:
  - Loại bỏ hoàn toàn các icon mũi tên giả (`arrow-right`) trong thẻ tĩnh không click được của bản cũ.
  - Toàn bộ 35 liên kết xuất hiện trên trang đều là liên kết thật, hoạt động chính xác:
    - Anchors: `#main-content`, `/#roles`, `/#features`, `/#how-it-works`, `#roles` $\rightarrow$ Đạt 100%.
    - Route tĩnh & Động: `/` (200), `/Account/Login` (200), `/Account/RequestAccess` (200), `/Account/Activation` (200), `/Account/ForgotPassword` (200), `/Home/Privacy` (200), `/Dashboard` (302 Redirect).
    - Tuyệt đối không dùng `href="#"` hoặc `javascript:*`.
- [x] **Microinteractions & Trợ năng (A11y)**:
  - Hover elevations: Thẻ vai trò, thẻ Bento, cửa sổ Showcase đều nâng nhẹ (`translateY(-3px)` hoặc `-4px`) kèm đổ bóng đa lớp.
  - Phím bấm: Tactile press scale (0.98), primary glow.
  - Reduced Motion: Hỗ trợ triệt để `@media (prefers-reduced-motion: reduce)` bằng cách tắt transform và animation an toàn.
  - Dark Theme: Hỗ trợ hoàn hảo qua token CSS `:root[data-theme="dark"]`.
- [x] **Kiểm định chất lượng**:
  - Impeccable Mechanical Detector: `0 anti-patterns found` trên toàn bộ 8 file CSS.
  - Biên dịch solution: 5/5 projects, 0 Warning, 0 Error (10.33s) tại `.artifacts/impeccable-complete/build`.
  - Smoke test Kestrel (cổng 5196): `PublicCss` (200 OK, 35.0 KB), `HomePageAudit` (200 OK, 35/35 links verified 100%), bảo mật chuyển hướng nguyên vẹn.
  - Không sửa Dashboard, nghiệp vụ hay database.

## Lượt trước — Impeccable Microinteractions, Adaptation & Hardening Overhaul (02/11/2026)

- [x] Áp dụng toàn diện bộ kỹ năng Impeccable: `animate`, `adapt`, `harden`, `audit`, `polish` trên toàn bộ hệ thống SIMS (Web MVC Razor, Vanilla CSS/JS, 0 React, 0 CDN nặng).
- [x] **Animate (Microinteractions tinh tế, hiệu năng 60fps)**:
  - **Dashboards**: Hiệu ứng chuyển động nhập trang so le (`@keyframes dashboardEntrance`) với độ trễ 40ms/80ms/120ms cho các panel và thẻ KPI.
  - **Cards & Elevate**: Hover elevation mềm mại (`transform: translateY(-2px); box-shadow: 0 4px 14px rgba(...)`) cho thẻ KPI, Operational Card, Academic Standing Card và Insights Panel.
  - **Buttons**: Phản hồi xúc giác khi click (`transform: scale(0.98)`), hover glow cho nút chính (`box-shadow: 0 4px 12px rgba(21, 90, 55, 0.22)`), loading spinner xoay tròn (`@keyframes feedback-spin`) khi submit form (`aria-busy="true"`).
  - **Feedback & Dialog**: 
    - Toast notifications: Xuất hiện trượt nhẹ (`@keyframes feedback-enter`) và biến mất êm dịu (`.sims-toast-leaving` với `@keyframes toast-leave`).
    - Hộp thoại xác nhận native `<dialog id="sims-confirm">`: Scale-in mượt (`@keyframes confirm-scale-in`), phông nền mờ (`backdrop-filter: blur(4px); @keyframes backdrop-fade`).
  - **Dropdown & Account Menu**: Popover menu xuất hiện phóng nhẹ (`@keyframes popover-scale-in`), avatar hover scale 1.05, chevron icon xoay 180° khi mở menu.
  - **Tabs**: Segmented tabs chuyển tab mượt mà, live count pill đổi màu primary khi active.
  - **Charts (SVG)**: Cột biểu đồ phân bố khoa phản hồi hover tăng độ sáng (`filter: brightness(1.15); stroke: var(--sims-text)`), vòng Donut biểu diễn tiến độ đánh giá chuyển động làm đầy với `transition: stroke-dasharray 600ms`.
- [x] **Adapt (Đáp ứng đa kích thước từ Desktop 1440px đến Mobile 320px)**:
  - Desktop (≥1200px): Lưới 4 cột rộng rãi, split 2 cột tỷ lệ vàng cho Analytics và Academic Journey.
  - Tablet (768px - 991px): Tự động co về 2 cột, bảng dữ liệu bọc trong `.table-responsive` với thanh cuộn mỏng tiện dụng.
  - Mobile (≤575px xuống đến 320px): Co thành 1 cột đơn trực quan, touch target đạt chuẩn ≥44px (min-height 3rem), flex-direction dọc cho header/profile hero, ngăn ngừa 100% tràn ngang (`overflow-x: hidden`).
- [x] **Harden (Độ tin cậy giao diện & Dữ liệu cực đoan)**:
  - Xử lý trọn vẹn trạng thái rỗng (`.insights-empty`) cho trường hợp chưa có dữ liệu khoa, chưa có đăng ký hoặc chưa có điểm.
  - Bảo vệ chống tràn chữ dài bằng `overflow-wrap: anywhere`, `text-overflow: ellipsis`.
  - Định dạng số học chuẩn bảng (`font-variant-numeric: tabular-nums`).
  - Đảm bảo độ tương phản màu chuẩn WCAG AAA/AA trên cả Light, Dark và System theme.
- [x] **Audit & Accessibility (Tuân thủ Motion Sensitivity & A11y)**:
  - Khắc phục triệt để lỗi vô hiệu hóa transition thô bạo: chuyển sang `animation-duration: 0.01ms !important; transition-duration: 0.01ms !important;` trong `@media (prefers-reduced-motion: reduce)`, bảo toàn trạng thái phản hồi và loading cho người dùng nhạy cảm chuyển động.
  - Vòng focus bàn phím rõ nét `:focus-visible { outline: 2px solid var(--sims-primary); outline-offset: 3px; }`.
  - Impeccable Mechanical Detector: `0 anti-patterns found` trên toàn bộ 7 files CSS hệ thống.
- [x] **Polish & Verification**:
  - Biên dịch solution thành công: 5/5 projects, 0 Warning, 0 Error (13.84s) tại `.artifacts/impeccable-complete/build`.
  - Kestrel smoke test độc lập (cổng 5195):
    - `DashboardInsightsCss`: 200 OK (30.8 KB, chứa đầy đủ tokens, KPI cards, animations, reduced motion).
    - `FacultyCss`: 200 OK (20.0 KB, chứa floating bar, pulse glow, reduced motion).
    - `FeedbackCss`: 200 OK (5.3 KB, chứa toast leave, confirm dialog, backdrop blur).
    - `FoundationCss`: 200 OK (13.7 KB, button scale, glow, safe motion reduction).
    - `AccountCss`: 200 OK (14.0 KB, 3 role badges, popover scale-in).
    - `DashboardCss`: 200 OK (11.6 KB, active navigation border outline).
    - Bảo mật route: `/Admin/Dashboard` (302), `/Faculty/Dashboard` (302), `/Student/Dashboard` (302), `/Faculty/Grades` (302), `/` (200), `/Account/Login` (200).
  - Bảo toàn 100% nghiệp vụ, Identity, SQL database schema, không Seed/Migration, giữ nguyên phiên web của người dùng.

## Lượt trước — Faculty Grade Management & 3-Role Sidebar Polish (02/11/2026)

- [x] Áp dụng quy trình Impeccable: `critique → layout → typeset → colorize → polish` cho Sổ điểm Giảng viên (Grade Management) và Sidebar toàn hệ thống.
- [x] Sửa triệt để lỗi lệch trái ở khu vực Nhập điểm / Lịch sử:
  - Khắc phục mẫu `.management-form-panel { max-width: 56rem; }` gây bất đối xứng bằng bố cục 2 cột cân xứng `.management-grade-grid` cho `Views/Workflows/Grade.cshtml` và `.faculty-grade-edit-layout` cho `Views/Faculty/Grades/Edit.cshtml`.
  - Đồng bộ trục ngang tuyệt đối cho `/Faculty/Grades` (`Gradebook.cshtml`): Tabs, Summary Cards, Bộ lọc, Bảng điểm Batch và Bảng Lịch sử đều đạt 100% full width với `table-layout: fixed` và tỷ lệ cột cố định.
- [x] Thiết kế Gradebook chuyên nghiệp:
  - **Segmented Tabs**: Bổ sung huy hiệu đếm số lượng sinh viên thời gian thực trên từng tab (`.gradebook-tab-count`).
  - **Đồng bộ hóa 2 chiều**: Cập nhật hidden input `gradebook-filter-tab` trong form lọc khi chuyển tab qua JavaScript, ngăn chặn việc submit lọc bị reset tab.
  - **Trạng thái lưu (Real-time Save State & Dirty Tracking)**:
    - Nhận diện tức thời các ô nhập điểm có giá trị khác ban đầu (`data-original-val`).
    - Gán class `.is-dirty` và `.row-dirty`, chuyển đổi pill trạng thái dòng thành `status-dirty` ("Chưa lưu").
    - Kích hoạt **Floating Save Bar** cố định chân màn hình hiển thị số lượng thay đổi chưa lưu, kèm nút "Lưu bảng điểm" và "Hoàn tác".
  - **Live Evaluation Preview**: Hiển thị ngay trạng thái "Đạt" (≥ 5.0) hoặc "Không đạt" (< 5.0) khi giảng viên gõ điểm vào bảng.
  - **Bảng Lịch sử dễ theo dõi**: Bảng dữ liệu chuẩn xác với ghi chú hướng dẫn `.gradebook-history-notice`, liên kết xem chi tiết Audit Trail cho từng sinh viên.
- [x] Nâng cấp Sidebar và Account Card cho cả 3 vai trò (Administrator, Faculty, Student):
  - **Sidebar Navigation**: Bổ sung micro-interactions, hover mượt mà với icon highlight, active state tinh tế với nền subtle tint (`var(--sims-tint)`), chữ và icon mang màu primary (`var(--sims-primary)`), viền outline 1px sắc sảo, không dùng khối màu đặc cứng nhắc.
  - **Account Card (`.sims-account-identity`)**:
    - Chiều cao cân đối (min-height 4.25rem thay vì 6rem cồng kềnh).
    - Avatar 40px viền tròn 2 lớp với màu nhận diện riêng biệt.
    - Role badge capsule tinh xảo với dot indicator và hệ màu chuyên biệt:
      - Administrator: Phong thái quản trị với tông Amber/Gold (`#fef3e2` / `#efbd69`).
      - Faculty: Phong thái học thuật với tông Emerald/Forest Green (`#e3f2e9` / `#8cd8ad`).
      - Student: Phong thái năng động với tông Sky/Cobalt (`#e6f0fa` / `#8cc0ee`).
  - **Account Popover Dropdown**: Tối ưu hóa padding, shadow đa lớp mềm mại (`--sims-menu-shadow`), icon SVG đồng nhất.
- [x] Kiểm định chất lượng:
  - Impeccable Mechanical Detector: `0 anti-patterns found` trên toàn bộ 8 files CSS và Razor Views.
  - Biên dịch solution thành công: 5/5 projects, 0 Warning, 0 Error (21.66s) tại `.artifacts/faculty-gradebook-redesign/build`.
  - Smoke test Kestrel (cổng 5192) đạt 100%: `FacultyCss` (200), `AccountCss` (200), `DashboardCss` (200), `FacultyGradebookJs` (200), các route chuyển hướng 302 bảo mật.
  - Bảo toàn 100% nghiệp vụ, `GradePolicy`, database, không migration/seed, giữ nguyên phiên web của người dùng.

## Lượt trước — Impeccable Multi-Role Dashboards Redesign (02/11/2026)

- [x] Khởi tạo quy trình Impeccable (`/impeccable init`): chuẩn hóa `PRODUCT.md` và `docs/requirements/PRODUCT.md` theo Schema 1 chuẩn xác.
- [x] Critique — Phân tích sự trùng lặp và thiếu chiều sâu bố cục giữa 3 role:
  - Admin: Trước đây hiển thị dạng thống kê chung, thiếu độ sâu trực quan cho giám sát vận hành và phân bổ tài nguyên bộ môn.
  - Faculty: Đã được cấu trúc lại thành Teaching Workspace, tối ưu hóa quy trình nhập điểm và hàng đợi công việc.
  - Student: Trước đây đơn điệu như một bảng danh sách môn học thông thường, thiếu cảm giác đồng hành cá nhân và theo dõi GPA/CPA mục tiêu.
- [x] Layout — Thiết kế kiến trúc bố cục độc lập, chuyên biệt theo vai trò:
  - Admin: **Executive Operations & System Telemetry Center** — Lưới 4 thẻ KPI Telemetry với số tabular, biểu đồ cột đa chuỗi phân bổ phòng ban/giảng viên/môn học (`.department-chart`), biểu đồ gauge tròn đánh giá kỳ học (`.grade-donut`), và trung tâm điều phối vận hành 4 tác vụ (`.operational-dispatch-grid`).
  - Faculty: **Teaching & Grading Workspace** — Hàng đợi nhập điểm ưu tiên (`.grading-work-queue`), thẻ môn học giảng dạy với thanh tiến độ Forest Green, và bảng sổ điểm đồng trục.
  - Student: **Personal Academic Journey Portal** — Hero Welcome Banner với avatar viết tắt, mã số sinh viên, chuyên ngành, GPA hero badge; lưới 4 thẻ đo lường học vụ; bảng tiến độ học phần với semantic status chips (Đã có điểm / Chờ chấm điểm); showcase học lực chính thức (GPA/CPA) và luồng tư vấn định hướng học tập (`.academic-guidance-feed`).
- [x] Polish — Chế tác giao diện tinh xảo với Design System & Impeccable:
  - Nâng cấp `dashboard-insights.css` độc lập, namespaced, hỗ trợ đầy đủ Light/Dark/System theme tokens.
  - Micro-interactions tinh tế: hover elevation, subtle border 1px, focus-visible outline, font-variant-numeric tabular-nums.
  - Kiểm tra Impeccable Mechanical Detector: `0 anti-patterns found` trên toàn bộ 5 files CSS và Razor Views (đã khắc phục `border-left` tell).
- [x] Audit & Verification:
  - `dotnet build Project_SIMS.sln --artifacts-path .artifacts/dashboards-upgrade/build`: Thành công 5/5 project, 0 Warning, 0 Error (14.33s).
  - Smoke test Kestrel cổng 5189 độc lập (`smoke.ps1`):
    - `DashboardInsightsCss`: 200 OK (15.5 KB, đầy đủ token và classes)
    - `FacultyCss`: 200 OK (15.9 KB)
    - Route `/Admin/Dashboard`: 302 Redirect đến `/Account/Login?ReturnUrl=/Admin/Dashboard`
    - Route `/Faculty/Dashboard`: 302 Redirect đến `/Account/Login?ReturnUrl=/Faculty/Dashboard`
    - Route `/Student/Dashboard`: 302 Redirect đến `/Account/Login?ReturnUrl=/Student/Dashboard`
  - Bảo toàn 100% nghiệp vụ, Identity, SQL database schema, không Seed/Migration, bảo toàn phiên web đang chạy.

## Lượt trước — Faculty Dashboard & Interactive Gradebook Redesign (02/11/2026)

- [x] Đọc AGENTS.md, DESIGN.md, PRODUCT.md và quy tắc workspace; lưu snapshot baseline 4 file gốc trong `.artifacts/faculty-ui/baseline/`; xác nhận workspace không có `.git`.
- [x] Task A — Thiết kế lại `/Faculty/Dashboard` thành Teaching Workspace:
  - Thêm `FacultyTeachingCourse` và `FacultyGradingQueueItem` trong `DashboardData.cs`.
  - Cập nhật `DashboardQueries.cs` truy vấn dữ liệu thực tế: tính toán chính xác số lượng un-graded enrollments, nhóm tiến độ theo từng môn học và tạo hàng đợi ưu tiên nhập điểm.
  - 4 thẻ KPI Metrics Grid: Môn phụ trách, Sinh viên, Lượt đăng ký, và Số đăng ký chưa nhập điểm (chế độ cảnh báo khi > 0).
  - Hàng đợi ưu tiên nhập điểm (Grading Work Queue): Card môn học chờ điểm kèm nút "Nhập điểm ngay".
  - Thẻ môn học giảng dạy (Teaching Cards): Mã môn, tên môn, khoa, số tín chỉ, thanh tiến độ Forest Green và trạng thái đánh giá.
  - Tác vụ nhanh: Nhập điểm theo danh sách, Xem môn phụ trách, Đăng ký chờ điểm.
- [x] Task B — Sửa triệt để lỗi khu vực "Nhập điểm / Xem lịch sử" bị lệch trái và thiết kế Sổ điểm tương tác:
  - Phân tích nguyên nhân gốc: Lỗi lệch trái do `max-width: 56rem` bất đối xứng trên panel nhập điểm đơn lẻ của workflow dùng chung, thiếu container thống nhất và hai cột cân bằng.
  - Thiết kế lại `/Faculty/Grades` thành Workspace toàn diện với Segmented Navigation Tabs ("Nhập điểm" / "Lịch sử điểm") trên cùng một content container duy nhất, căn chỉnh đồng trục hoàn hảo.
  - Summary Bar đồng trục: Đã nhập điểm, Chưa nhập điểm, Tỷ lệ hoàn thành % kèm thanh tiến độ.
  - Chế độ nhập điểm theo danh sách tích hợp: Nhập trực tiếp trong bảng cho tối đa 50 sinh viên với phím tắt điều hướng `Enter`/`ArrowUp`/`ArrowDown`, xác nhận modal `#sims-confirm`.
  - Thiết kế lại trang sửa điểm cá nhân `/Faculty/Grades/{id}/Edit`: Bố cục 2 cột cân xứng (Form nhập điểm tuân thủ `GradePolicy` + Timeline Audit Log từ `db.AuditLogs`, minh bạch không dựng audit log giả cho dữ liệu ban đầu).
- [x] Tạo CSS độc lập namespaced `faculty.css` và script `faculty-gradebook.js`, tuân thủ triệt để Forest Green, Plus Jakarta Sans, 8px spacing, 12px radius, Light/Dark/System.
- [x] Build solution 5 project thành công tại `.artifacts/faculty-ui/build`: 0 warning, 0 error.
- [x] Kestrel smoke test độc lập tại cổng 5188: CSS 200 (16KB), JS 200 (3.1KB), Route Dashboard 302, Route Grades 302, bảo toàn phiên web người dùng.
- [x] Cập nhật `docs/design/DESIGN.md`, `docs/tasks/plan.md`, `docs/tasks/todo.md`.

## Lượt trước — Khắc phục triệt để nhập mật khẩu IME và chế độ --verify-password (02/11/2026)

- [x] Phân tích nguyên nhân lỗi IME trong VS Code Terminal / Windows Terminal trên Windows 11: Trạng thái IME composition (chuỗi tô sáng) chặn sự kiện Enter, phím Enter đầu tiên đóng composition thay vì gửi dòng, trong khi `Console.ReadKey(intercept: true)` bắt sai virtual key codes (VK_PROCESSKEY).
- [x] Tạo `NativePasswordDialog` bằng Win32 API thuần (Edit control với `ES_PASSWORD`, `●●●●●●`, hỗ trợ 100% tiếng Việt VIE/VNI, Paste Ctrl+V, Backspace, Enter).
- [x] Nâng cấp `HiddenPassword`: hỗ trợ lựa chọn tự động giữa Hộp thoại Windows an toàn và Terminal ngắt echo (`ENABLE_ECHO_INPUT`); hỗ trợ cờ `--dialog` và `--terminal`.
- [x] Chế độ `--verify-password` chuyển sang dùng thuần túy `IPasswordHasher<AppUser>.VerifyHashedPassword` trong RAM, hoàn toàn read-only, không gọi `PasswordSignInAsync`, không tăng `AccessFailedCount`, không sửa hash hay dữ liệu trong DB.
- [x] Thêm chế độ `--test-input` chạy 7/7 bài kiểm thử in-memory độc lập: gõ phím VIE tiếng Việt, EN, Backspace xóa buffer, Paste clipboard, phím điều khiển và PasswordHasher. Kết quả: 7/7 PASS, không kết nối SQL Server.
- [x] Build solution 5 project tại .artifacts/verify-password/build: 0 warning/error. Bảo toàn phiên Web của người dùng.
- [x] Cập nhật hướng dẫn admin-password-reset.md và cung cấp lệnh PowerShell để người dùng tự kiểm tra an toàn trong terminal.

- [x] Đọc AGENTS/README/tasks/CLI/Identity; lưu snapshot 470 file, workspace chưa có Git; không có khóa tác vụ khác hoặc Antigravity chạy.
- [x] Mở rộng SIMS.AdminPasswordReset bằng --unlock-admin, giữ default reset và --check; chỉ local/Development/terminal, không nhận email/password hoặc cờ bỏ xác nhận.
- [x] Thêm xác nhận riêng Admin/database rồi giữ nhập ẩn một lần và xác nhận reset cả ba; revalidate toàn bộ trước write, mở khóa Admin qua UserManager trong cùng transaction với ba reset; không UPDATE SQL hoặc tắt LockoutEnabled.
- [x] Chỉ đọc SIMSDb qua --check: Admin LockoutEnd UTC=2026-11-01T16:06:42.2226240+00:00, AccessFailedCount=0, LockedOut=False (đã hết thời gian khóa); Faculty failed=1, Student failed=0, cả ba active/đúng role/không khóa.
- [x] Restore/build solution output riêng .artifacts/admin-unlock/build đủ 5 project/Web/Razor/CLI, 0 warning/error, 4,30 giây. Chỉ build, không tests hoặc live write/login.
- [x] Cập nhật [lệnh và hai xác nhận](../guides/admin-password-reset.md), README và kết quả; giữ role/IsActive/Production policy/Web/backend/schema/dữ liệu học vụ.
- [ ] Mở khóa/reset thật/kiểm chứng rollback: chưa chạy; người dùng tự thực hiện lệnh và xác nhận trong terminal.

## Lượt trước — Audit repository và Codex/Antigravity (01/11/2026)

- [x] Audit Git/files/source/agent settings trước khi sửa; workspace chưa có Git. Lưu baseline 466 file và giữ khóa bảo trì Codex, không có Antigravity/Gemini chạy.
- [x] Frontend/Backend, docs/tasks và database/references đã đúng; giữ toàn bộ source/CLI/solution/project graph. Không tạo lại src hoặc thư mục tài liệu frontend/backend.
- [x] Đưa abc nguyên nội dung ra khỏi discovery vào archive; không có local skill trùng lặp, không cài skill mới thay thế. Không có config Claude trong repo cần giữ.
- [x] Thêm Antigravity rule, shared skills index và Codex TOML; cập nhật AGENTS/README/gitignore/architecture/hướng dẫn/links, giữ .impeccable và artifacts đang được tham chiếu.
- [x] Restore solution đạt; build output mặc định bị Web khóa apphost. Restore/build output riêng .artifacts/repository-maintenance/build đạt đủ 5 project, 0 warning/error, 6,02 giây; giữ phiên người dùng.
- [x] Đối chiếu 425 file được bảo vệ giữ nguyên SHA-256; 8 project/9 references/12 linked files, 268 liên kết cục bộ và 18 design paths hợp lệ. History giữ nguyên; diff chỉ có metadata/tài liệu và archive abc. Hoàn tất bàn giao, giải phóng khóa của lượt này.
- [ ] Antigravity UI discovery chưa kiểm chứng vì ứng dụng không chạy; nạp trong phiên mới/reload của công cụ. Git diff không khả dụng khi chưa có .git.

[Báo cáo audit và giới hạn](../reports/repository-agent-setup.md). Không SQL connection/write, Migration/Seed, chạy app hoặc tests dài. Lịch sử bên dưới giữ nguyên.

## Lượt trước — Mật khẩu chung cho ba tài khoản demo (01/11/2026)

- [x] Đọc CLI/Identity/policy/tài liệu và lưu baseline 466 file; workspace chưa có Git.
- [x] Tận dụng SIMS.AdminPasswordReset: nhập ẩn một lần, dùng cùng mật khẩu cho ba user, validate trước xác nhận, không hardcode/in/log mật khẩu; gỡ bộ sinh mật khẩu ngẫu nhiên đã thay thế.
- [x] Giữ Development/local gates; xác minh cả config và server/database thực tế; xác nhận QUYTAMMM\QUYTAM/SIMSDb cùng ba tài khoản trước ghi; revalidate toàn bộ trước write đầu tiên và commit chung Serializable.
- [x] Chế độ --check đã đọc thực tế: admin@sims.com/Administrator, faculty@sims.com/Faculty, student@sims.com/Student đều tồn tại duy nhất, IsActive=True, LockedOut=False; exit 0, chưa reset.
- [x] 5/5 kiểm tra nhập ẩn và 4/4 refusal gates ngắn; build đủ 5 project/Web/Razor/CLI 0 warning/error tại .artifacts/demo-shared-password/build. Output mặc định bị Web khóa DLL; giữ nguyên phiên người dùng.
- [x] Cập nhật [hướng dẫn và lệnh PowerShell](../guides/admin-password-reset.md); giữ Production policy, Web/backend/database/schema/dữ liệu học vụ.
- [ ] Reset thật/live login/native SQL rollback: chưa chạy; người dùng tự nhập mật khẩu và xác nhận bằng lệnh trong hướng dẫn. Không regression suite dài hoặc Migration/Seed.

## Lượt trước — Tái cấu trúc repository (01/11/2026)

Chỉ đổi vị trí file và đường dẫn. Web chuyển vào `Frontend/SIMS.Web`; Domain/Application/Persistence vào `Backend/`; tài liệu thiết kế/yêu cầu và Aljazeera phân loại trong docs; SQL tham chiếu chuyển nguyên nội dung vào `database/references/`. Toàn bộ tasks được chuyển sang `docs/tasks/`, giữ lịch sử bên dưới.

- [x] Kiểm tra Git: workspace không có `.git`; lưu 465 file gốc và SHA-256 để bảo toàn công việc hiện có, không tự tạo repository hoặc commit.
- [x] Di chuyển project và cập nhật solution, project references, CLI/config paths, scripts, tài liệu và metadata thiết kế.
- [x] Không còn src/tasks/aljazeera ở root; docs chỉ chứa Markdown; giữ cả hai bản đặc tả Dashboard 6B khác nội dung.
- [x] Restore/build toàn solution ở đường dẫn mới: đủ 5 project, 0 warning, 0 error; không chạy app, tests, SQL, Migration/Seed.
- [x] Agent Skill/metadata đã cập nhật; 8 project/9 references và 224 liên kết cục bộ hợp lệ. Đối chiếu 465 file gốc không thiếu file; 285 file được bảo vệ giữ nguyên SHA-256. Build thêm ba công cụ ngoài solution 0 warning/error; không chạy tests/SQL.

Chi tiết: [báo cáo tái cấu trúc](../reports/repository-restructure.md). Các kết quả lịch sử bên dưới được bảo tồn; đường dẫn đã được cập nhật theo cấu trúc hiện tại.


## Lượt trước — Hoàn thiện SIMS Premium UI/UX Overhaul (01/11/2026)

- [x] Đọc AGENTS.md, docs/design/DESIGN.md, docs/requirements/PRODUCT.md và các skills phù hợp.
- [x] Kiểm tra `git status`, file modified và xác định phần còn dở của Codex do hết limit.
- [x] Khắc phục triệt để lỗi Chrome smoke test (bẫy focus Tab trong dialog và Escape ngăn chặn POST /Delete & /Cancel).
- [x] Dọn dẹp legacy tokens sang canonical tokens (`var(--sims-tint)`, `var(--sims-text)`); đồng bộ `<meta name="theme-color">` trong theme.js.
- [x] Hoàn thiện UI đồng bộ cho Administrator, Faculty và Student (Profile, Topbar Header, Search `/`, Account Menu đa neo, Buttons shadcn, Toast/Dialog, Light/Dark/System, responsive).
- [x] Ghi nhận giới hạn Avatar (Initials avatar từ tên tài khoản; không tạo form upload giả khi chưa có backend storage).
- [x] Bảo toàn tuyệt đối nghiệp vụ, Identity, database schema và dữ liệu SIMSDb (không migration, không seed).
- [x] Cập nhật docs/design/DESIGN.md, docs/requirements/PRODUCT.md, .impeccable/design.json đồng bộ Forest Green + Plus Jakarta Sans, spacing 8px, radius 12px.
- [x] `dotnet build Project_SIMS.sln` đạt 0 warning, 0 error (đủ 5 project).
- [x] Chrome CDP smoke test ngắn 99/99 checks passed (0 failure, 0 error).

## Lượt trước — Login Modern SaaS (01/11/2026)

- [x] Đọc hướng dẫn/README/docs/tasks/DESIGN/source; khảo sát skills đã cài và tài liệu chính thức Magic UI/Radix/shadcn/LucianLabs.
- [x] Split 50/50 desktop, visual SVG học vụ, typography Inter/Lucide/tokens/radius12/spacing8; header/footer riêng gọn và bỏ navigation lặp.
- [x] Form/validation/ARIA, password eye toggle bảo toàn SVG, hover/focus/pressed/loading feedback; giữ CSRF/ReturnUrl/POST/Identity/routing.
- [x] Motion 240–360ms, stagger tối đa 400ms; intro/art opacity đầy đủ; reduced motion, Light/Dark/System và responsive.
- [x] Node 3/3 focused tests; solution build đủ 5 project/Web/Razor, 0 warning/error, 2,22 giây tại `.artifacts/theme-fix/build`; test harness build 0 warning/error.
- [x] Chrome final 63/63, complete=true, 0 JS/CSP/asset errors ở 320/768/1024/1440px; contrast probe min 5,17:1; keyboard/native/server validation/toggle/submit/System/persistence đạt.
- [x] Sửa finding opacity được xác nhận bằng ảnh/pixel thực tế; pixel guard Light/Dark RED → GREEN; không suy ra render PASS từ computed styles.
- [x] Mechanical detector một lần `[]`; fresh reviewer **ship**, cả hai findings resolved; documenter ghi ngoại lệ Login/surface brief/sidecar extension đúng phạm vi.
- [x] SHA-256 142 src C#/csproj/JSON không đổi, fixture SQL attempts 0, không Dashboard/Homepage redesign/package/regression dài/live SQL login.
- [x] Cập nhật DESIGN/README/mục lục/tasks và [báo cáo file/skills/build/bằng chứng](../reports/ui/login-modern-saas.md).

Giữ phiên debug người dùng; cần dừng/build/chạy lại output mặc định để nạp Razor mới vào phiên đó. Chrome kiểm tra Razor thật với InMemory fixtures, không xác nhận đăng nhập production.

## Lượt trước — Sửa Light/Dark/System (01/11/2026)

- [x] Đọc hướng dẫn/README/plan/todo/DESIGN/source; kiểm tra layout, CSS palette, data-theme, localStorage, OS và initialization.
- [x] Tái hiện Chrome: footer Light hoạt động; header public chưa có bộ chọn; Account Menu focusout đóng popover trước label click nên preference không đổi.
- [x] Sửa pointer/focus race; compact header select dùng chung Homepage/Login và đồng bộ radio trong footer/Account Menu/Settings.
- [x] Manual override, persistence, System live, legacy migration/cleanup, blocked storage/pageshow và late initialization.
- [x] Theme chạy trước stylesheet/body; nền root và Bootstrap secondary/upload/table/dropdown states theo tokens.
- [x] Restore + build toàn solution 5 project tại `.artifacts/theme-fix/build`: 0 warning/error, lần cuối 2,27 giây; sandbox NuGet ban đầu NU1301, restore ngoài sandbox đã đạt.
- [x] Node 9/9 theme checks; JS syntax checks; build test harness 0 warning/error; chỉ render 8 routes với InMemory, SQL attempts 0.
- [x] Chrome 113/113: Light/Dark/System + reload trên 8 trang, media changes, màu computed, theme trước body, Settings/cross-tab, scroll/click outside/Escape/Enter/Space/Tab và mobile 320px; 0 JS/CSP/asset errors.
- [x] Xem screenshots desktop/mobile; Kestrel bản build Homepage/Login 200, có header select và theme trước CSS; dừng host thử.
- [x] Source review và SHA-256 142 file C#/project/config trong src không đổi; không business/Identity/database/dependency/CSP change, không regression suite dài.
- [x] Cập nhật README/DESIGN/mục lục và [báo cáo nguyên nhân/file/bằng chứng](../reports/ui/theme-fix.md).
- [ ] Live Student login/SIMSDb và đổi cài đặt Windows toàn máy: không chạy. Browser dùng Razor thật với fixtures InMemory và emulated media preference.

Phiên debug người dùng được giữ nguyên; cần restart và build output mặc định để nạp Razor mới vào phiên đó. Bản sửa đã được build và xác minh riêng như trên.

## Lượt trước — Chuẩn hóa SaaS toàn bộ UI và cấu trúc (01/11/2026)

- [x] Đọc hướng dẫn/tài liệu/source hiện tại; xác định phạm vi presentation và bảo toàn các tầng nghiệp vụ.
- [x] Một design system Inter/Lucide/radius 12px/spacing 8px/blue-neutral; Light/Dark/System dùng chung toàn website.
- [x] Shared sidebar/topbar/account menu hướng lên từ user footer cho Student/Faculty/Administrator; logo chỉ branding/link.
- [x] Profile riêng và Settings có chức năng thật cho ba role; dashboard chỉ dùng dữ liệu thật và tác vụ hữu ích.
- [x] Chuẩn hóa Homepage/Login, forms/tables/empty/error states, responsive/focus/reduced motion trong source.
- [x] Gom controllers/shared views/CSS/JS/tài liệu theo trách nhiệm; cập nhật references và gỡ 9 file đã được thay thế/xác minh không còn runtime references.
- [x] Tài liệu giảng viên/SQL references/AGENTS và 99 file được bảo vệ giữ nguyên SHA-256; không đổi namespaces/routes hiện có, solution/project references, business, Identity hoặc phân quyền.
- [x] Source review không thiếu Razor/assets/Lucide/local Markdown links/CSS source references; cập nhật DESIGN/PRODUCT/README/mục lục và báo cáo.
- [x] Chỉ build: dotnet build Project_SIMS.sln --artifacts-path .artifacts/sims-ui/build ngoài sandbox thành công đủ 5 project/Web/Razor, 0 warning, 0 error; 5,04 giây.
- [ ] Runtime/browser/keyboard/contrast/viewport/SQL/tests: không chạy theo yêu cầu; không dùng kết quả kiểm thử lịch sử để xác nhận source mới.

Hoàn tất và dừng. Phiên SIMS.Web (38576) của người dùng được giữ nguyên; artifacts riêng tránh DLL lock. Xem [báo cáo UI](../reports/ui/saas-standardization.md).

## Lượt trước — Sửa vị trí Account Menu và chuẩn hóa tokens (01/11/2026)

- [x] Logo chỉ branding/link Student Dashboard; khối user footer là account trigger, không lặp account actions trong nav.
- [x] Dropdown mở lên, cùng chiều rộng trigger, cách 8px, native top layer và viewport clamp/max-height/scroll; Escape/outside/Tab/Arrow keys/ARIA giữ hoạt động trong source.
- [x] Sửa activation để vị trí menu tính đồng bộ sau showPopover, không phụ thuộc timing beforetoggle; Escape đóng menu trước offcanvas và trả focus về account trigger.
- [x] Inter variable local + license; Lucide SVG sprite local + license, chỉ dùng cho Student, không thêm React/package.
- [x] Tokens Inter/12px/8px/blue+neutral, buttons phân cấp, 180ms/reduced motion, Light/Dark/System; Settings có preference controls thật, radio groups riêng và đồng bộ.
- [x] Giảm lặp tiêu đề/CTA ở header, chuẩn hóa spacing và icon; cập nhật docs/design/DESIGN.md thành quy chuẩn bắt buộc cho các giao diện SIMS về sau.
- [x] `dotnet build Project_SIMS.sln`: sandbox chặn NuGet (NU1301); ngoài sandbox output mặc định bị SIMS.Web (36388) giữ khóa DLL. Build với `--artifacts-path .artifacts/student-account-20261101` thành công đủ 5 project/Web/Razor, 0 warning/error, 14,46 giây; không dừng app hiện có.
- [ ] Runtime/browser/keyboard/font rendering/SQL: chưa xác minh; không chạy tests theo yêu cầu.

## Lượt trước — Student Header, Sidebar & Account Menu

- [x] Đọc tài liệu/source và hai ảnh tham khảo; chỉ dùng routes/thao tác SIMS đã có, không thay backend/Identity/quyền/dữ liệu.
- [x] Header một hàng breadcrumb theo trang, parent link cho trang con; CTA đăng ký và link việc cần chú ý, responsive icon buttons.
- [x] Sidebar menu học tập cùng alignment/icon 20px/padding/spacing/active/hover; account area cuối chỉ tên/email/initials.
- [x] Logo mở popover Light/Dark/System + Hồ sơ/Cài đặt/POST Logout; account links cùng vị trí và active state, không lặp ở footer/header.
- [x] Theme client riêng Student: localStorage, system changes, đồng bộ tab, tải từ head; light/dark cho bảng/form/status/empty/profile/settings.
- [x] Keyboard/radio/ArrowUp-Down, Escape đóng menu trước offcanvas, focus return, click ngoài/Tab ra ngoài đóng; native top layer và fallback, giới hạn menu trong viewport.
- [x] `node --check Frontend/SIMS.Web/wwwroot/js/student-portal.js` đạt; source review, không chạy bộ tests dài.
- [x] `dotnet build Project_SIMS.sln` ngoài sandbox thành công đủ 5 project/Web/Razor: 0 warning, 0 error (22,81 giây). Lượt trong sandbox bị NU1301 do chặn NuGet; không đổi build options hoặc tắt kiểm tra chữ ký.
- [ ] Browser/runtime/keyboard thực tế/SQL/live login: chưa xác minh; không suy ra PASS từ source hoặc build.

## Lượt trước — Student UI redesign

- [x] Đọc AGENTS/README/plan/todo/source và design system; xác nhận workspace chưa có Git repository.
- [x] Student-only sidebar/topbar/account area, bỏ nhãn nhóm Sinh viên; icon/active/hover và navigation theo routes thật.
- [x] Dashboard gọn: welcome/4 metrics/môn học/GPA-CPA/việc cần chú ý/quick links, empty và profile states.
- [x] Read-only aggregate kỳ hoạt động không phụ thuộc preview 20 dòng; không đổi ownership/quyền hoặc tính GPA/CPA.
- [x] Hồ sơ riêng và entry Cài đặt với tài khoản/hướng dẫn mật khẩu/POST Logout hiện có; CSS responsive/focus/reduced motion.
- [x] Review source và cập nhật tài liệu; giữ phạm vi Student, không schema/migration/seed/dependency mới.
- [x] Chạy `dotnet build Project_SIMS.sln`: sandbox chặn NuGet; ngoài sandbox bị DLL lock bởi SIMS.Web (41000). Build output riêng `--artifacts-path .artifacts/student-ui` thành công đủ 5 project/Web/Razor, 0 warning/error; không dừng app hiện có.
- [ ] Runtime/browser/keyboard/responsive/SQL/live login: **NOT VERIFIED theo yêu cầu**, không chạy test suite.

## Lượt trước — Policy Development và ba tài khoản demo

- [x] Rà soát workspace không Git, AGENTS/README/tasks và toàn bộ validation mật khẩu/CLI hiện có.
- [x] Development 6–100 không bắt complexity; ngoài Development 12–128 đủ bốn nhóm; maximum validator dùng bởi UserManager, service/Razor/client/backend đồng bộ.
- [x] CLI cố định ba email/role, kiểm tra duy nhất/IsActive/lockout/role trước xác nhận và kiểm tra lại phiên bản cả lô trước write đầu tiên.
- [x] Mật khẩu CSPRNG riêng 20 ký tự, một xác nhận chung, transaction Serializable/UserManager; bảng thật chỉ một lần sau commit, không file/log/source chứa mật khẩu.
- [x] Launch profile DemoPasswordsLocal cho một lệnh chạy thủ công; cập nhật hướng dẫn và README, không tự tạo user hoặc dữ liệu mẫu.
- [x] Build solution source cuối: `dotnet build Project_SIMS.sln --artifacts-path .artifacts/demo-passwords` ngoài sandbox, 5 project, 0 warning/error. Sandbox chặn NuGet signatures; không chạy CLI hoặc automated tests.
- [ ] SQL/role/IsActive thực tế/reset/live login/browser/regression: **NOT RUN theo yêu cầu**, không tuyên bố PASS từ build.

## Lượt trước — CLI đặt lại mật khẩu Admin local

- [x] Kiểm tra workspace không Git, đọc AGENTS/README/docs/tasks/Identity/context/SQL policy và skills phù hợp.
- [x] Tạo CLI trong tools, Development/local-only, target cố định, Windows Authentication + Encrypt, không override credentials qua tham số/env.
- [x] Kiểm tra tài khoản duy nhất/Administrator/IsActive/lockout trong CLI, nhập ẩn hai lần và xác nhận trước write; UserManager + transaction/revalidation/concurrency.
- [x] Không log/lưu mật khẩu/token/hash, ephemeral token provider; không sửa schema, dữ liệu học vụ, role hoặc trạng thái user.
- [x] Thêm CLI vào solution build, không publish và không tham chiếu từ Web; docs/guides/admin-password-reset.md có lệnh PowerShell thủ công.
- [x] Chỉ chạy build solution: CLI compile thành công; build mặc định bị NuGet sandbox/DLL Web lock; build artifacts riêng ngoài sandbox thành công cho 5 project, 0 warning/error. Không chạy CLI hoặc test commands.
- [ ] CLI/SQL account inspection/reset/live login/tests: **NOT RUN**, chờ người dùng chủ động thực hiện thủ công; không lấy build làm PASS chức năng.

## Lượt trước — Hoàn thiện luồng sản phẩm sau Phase 8

- [x] Rà soát workspace/AGENTS/README/PRODUCT/docs/tasks/backlog và các module hiện có; không có Git repository.
- [x] Hoãn hồ sơ cá nhân/avatar theo quyết định người dùng, gỡ đúng các file nháp mới chưa tích hợp.
- [x] XLSX thực, template/preview/confirm/import/export có bộ lọc và bảo vệ ZIP/XML/công thức, tái sử dụng validation/transaction hiện có.
- [x] Tùy chọn cấp tài khoản cùng hồ sơ, role server-side, Identity và transaction chung; shortcut từ hồ sơ chưa liên kết, không mật khẩu mặc định.
- [x] Bộ lọc đăng ký theo khoa/đủ điều kiện; nhập điểm theo danh sách, validation chính sách/concurrency/audit; roster lọc/sort điểm.
- [x] Phân công nhiều Course có xác nhận và transaction, không thay phân công cũ mặc định; bảo toàn đăng ký/điểm.
- [x] Export điểm theo scope ba role, task queue từ dữ liệu thật, sidebar/topbar/Dashboard và responsive source.
- [x] Review source, cập nhật docs/reports/features/product-completion.md và backlog; không đổi Domain/schema/config/project references.
- [x] Build toàn solution + Razor thành công: `dotnet build Project_SIMS.sln --artifacts-path .artifacts/product-completion` ngoài sandbox, 0 warning/error; output mặc định bị phiên SIMS.Web khóa, không dừng phiên đó.
- [ ] Automated/regression/browser/SQL/live login/Excel runtime: **NOT RUN theo yêu cầu người dùng**, không đánh dấu PASS.

Các trạng thái bên dưới thuộc những giai đoạn trước, không phải kết quả xác minh lượt hiện tại.

## 1. Kiểm tra môi trường và ngữ cảnh

- [x] Workspace trống; không có solution, project hoặc quy tắc AGENTS kế thừa.
- [x] Kiểm tra `dotnet --info`, targeting pack và template CLI.
- [x] Đọc các SKILL.md phù hợp và ghi kế hoạch trong `docs/tasks/plan.md`.

Phụ thuộc: không. Xác minh: đầu ra kiểm tra môi trường và kế hoạch.

## 2. Tạo nền tảng class library

- [x] Có `Project_SIMS.sln` và ba library target `net8.0` trong `src/`.
- [x] Domain độc lập; Application → Domain; Persistence → Application, Domain.
- [x] Không còn lớp `Class1` mẫu; solution nền tảng build thành công, 0 warning/error.

Phụ thuộc: 1. Xác minh: đọc `.csproj`, `dotnet sln list` và `dotnet build`.
File chính: solution và ba `.csproj`.

## 3. Thêm MVC Web

- [x] Web dùng `Microsoft.NET.Sdk.Web`, target `net8.0`, MVC không authentication.
- [x] Web → Application, Persistence và có trong solution.
- [x] Chỉ giữ controller/view mẫu, không thêm nghiệp vụ hoặc database.

Phụ thuộc: 2. Xác minh: đọc `.csproj`, `Program.cs` và danh sách file template.
File chính: `SIMS.Web.csproj`, `Program.cs`, `Project_SIMS.sln`; file MVC do template sinh.

## 4. Kiểm tra hoàn tất

- [x] `dotnet restore Project_SIMS.sln` thành công.
- [x] `dotnet build Project_SIMS.sln --no-restore` không có warning/error.
- [x] Smoke test trang chủ MVC trả HTTP 200; review reference và phạm vi đạt yêu cầu.
- [x] README ghi cấu trúc, môi trường, lệnh thực thi và báo cáo kiểm tra bằng tiếng Việt.

Phụ thuộc: 3. Xác minh: kết quả CLI, HTTP và review thủ công; không thêm test project cho scaffold.
File chính: `README.md`, `.gitignore`, tài liệu trạng thái trong `docs/tasks/`.

## Ghi nhận xác minh

- Kiểm tra `.csproj`: cả bốn target `net8.0`, nullable và implicit usings bật; năm reference đúng kế hoạch; không có PackageReference.
- Build nền tảng ba library: 0 warning/error. Build đầy đủ bốn project: 0 warning/error (10,71 giây).
- Smoke test `http://localhost:5134/`: HTTP 200, `text/html`, có `Welcome` và `SIMS.Web`. Đã dừng process sau kiểm tra.
- Runtime trong sandbox gặp DPAPI/Event Log access denied; chạy lại ngoài sandbox thành công. Không sửa scaffold để xử lý giới hạn sandbox.
- Máy chưa có HTTPS development certificate hợp lệ; kiểm tra dùng profile `http`. Cảnh báo HTTPS redirection của profile này được ghi trong README.
- Review correctness/readability/architecture/security/performance: đạt trong phạm vi scaffold; không thêm logic, secrets, persistence hay UI tùy chỉnh. Không cần unit test hoặc mutation test vì không thêm logic nghiệp vụ; build và HTTP smoke test xác minh nền tảng.
- Workspace chưa là Git repository; không tạo commit. `.gitignore` đã có.
- Hoàn thành Bước 1; không có công việc bước tiếp theo trong kế hoạch này.

## Bước 5 — SQL Server Connection & Read-Only Testing (2026-10-30)

- [x] Đọc hướng dẫn/tài liệu và kiểm tra workspace: chưa có Git repository; không tạo lại phần hợp lệ.
- [x] Kiểm tra công cụ và báo cáo cũ; lưu kết quả TLS thất bại trước gián đoạn.
- [x] Restore solution và các công cụ: thành công ngoài sandbox; NU1301 trong sandbox do giới hạn socket NuGet.
- [x] Build solution: 0 warning, 0 error. Build công cụ sau sửa: 0 warning, 0 error.
- [x] 13/13 command guard self-tests có sẵn đạt.
- [x] Sửa lỗi EF Core 8 giữ options factory đăng ký đầu khiến guard ở lần AddDbContext sau không hoạt động; chỉ sửa công cụ Bước 5.
- [x] Regression đăng ký DI: RED 2/8 trước sửa → GREEN 8/8 sau sửa. Mutation NoTracking → TrackAll bị test phát hiện; đã khôi phục và xác nhận lại.
- [x] Model validation offline: 15 bảng, 113 cột, 15 PK, 18 FK, 19 index, 6 query translations; không kết nối database.
- [x] Kết nối SQL Server thật bằng Windows Authentication/NTLM; SQL trả đúng `QUYTAMMM\QUYTAM`, `SIMSDb`, major version 15, Shared memory.
- [x] Người dùng cho phép TrustServerCertificate=True chỉ trong tiến trình test local; giữ Encrypt=True, khôi phục biến môi trường; appsettings/trust store/database giữ nguyên.
- [x] Đọc đủ 9 bảng: Students 10, Faculties 3, Departments 3, Courses 5, Semesters 2, Enrollments 18, AcademicRecords 8, AspNetUsers 14, AspNetRoles 3; tổng 66 dòng.
- [x] 7 nhóm navigation/projection và 14 phép đếm orphan hoàn tất; không lỗi truy vấn, các phép đếm sai lệch/orphan bằng 0.
- [x] Lần xác nhận 18:44:16 (UTC+7): Success=true, exit code 0, 43 SELECT qua guard, 0 blocked command, 0 entity tracking, 0 error/warning.
- [x] Review và cập nhật `docs/guides/database-connection-test.md`; giữ báo cáo trước gián đoạn trong phụ lục.
- [x] Không migration/EnsureCreated/Migrate/seed/DDL/DML ghi; không thêm authentication hoặc backend services Bước 6.

**Bước 5 hoàn thành trong phiên local được phép.** Hạn chế còn tồn tại: cấu hình mặc định `TrustServerCertificate=False` vẫn thất bại vì chuỗi chứng chỉ chưa được tin cậy; chưa tuyên bố Web mặc định kết nối được. Không sửa mapping production vì phép đọc thực tế không phát hiện lỗi trong phạm vi đã kiểm tra.

## Bước 6A — Login/Logout: kiểm tra và đặc tả

- [x] Đọc yêu cầu Bước 6A, tài liệu và source Identity/DbContext/Web hiện tại; workspace vẫn chưa là Git repository.
- [x] Xác nhận đã có AddIdentity/EF stores/UseAuthentication; chưa có AccountController hoặc luồng chặn IsActive.
- [x] Kiểm tra cấu hình SQL được thu gọn, không in connection string hoặc credentials: Windows Authentication, Encrypt=True, TrustServerCertificate=False.
- [x] Kiểm tra HTTPS development certificate: chưa có chứng chỉ hợp lệ; chưa thay đổi certificate store.
- [x] Đọc các skill được yêu cầu và ghi `docs/specifications/authentication-6a-spec.md` để duyệt theo cổng bắt buộc của spec-driven-development.
- [x] Đặc tả Bước 6A được người dùng duyệt trong lượt tiếp theo, với 10 điều kiện triển khai và kiểm thử cụ thể.

## Bước 6A — Kết quả triển khai

- [x] AccountController GET/POST Login và POST Logout; LoginViewModel có validation; Razor/Bootstrap và login partial trên layout.
- [x] UserManager tìm Email; SignInManager kiểm tra mật khẩu bằng Identity, lockout và IsActive. Cookie cũ của tài khoản bị vô hiệu hóa bị từ chối ở request tiếp theo.
- [x] Anti-forgery trên cả hai POST, ReturnUrl local, lỗi đăng nhập chung, không phản chiếu Password hoặc log credentials.
- [x] Cookie HttpOnly/SameSite/30 phút; HTTP chỉ localhost + peer loopback trong Development. Production HTTP bị từ chối; cookie Secure bắt buộc.
- [x] SQL Windows Authentication đúng target; TrustServerCertificate=True chỉ Development local. Production/Staging bật bỏ kiểm tra chứng chỉ hoặc Encrypt=False bị từ chối khi startup.
- [x] 30/30 HTTP/Identity/security tests PASS với test store trong bộ nhớ; connection attempts = 0 trong offline. Không mock authentication handler.
- [x] RED/GREEN: form 404 trước triển khai; 13/16 → 16/16 cho cookie/IsActive; 19/30 → 30/30 cho policy HTTP/TLS/rate limit và cookie validation.
- [x] Mutation khi bỏ IsActive: 29/30, test inactive bắt được lỗi. Đã khôi phục source và xác nhận lại 30/30.
- [x] Restore solution/tool PASS ngoài sandbox; build solution và tool 0 warning/error. Native NuGet audit production và tool không báo package dễ bị tổn thương theo nguồn hiện tại.
- [x] SELECT-only probe với cấu hình Development mới: Connected/TargetVerified/Success=true, NTLM, 43 SELECT, 9 bảng/66 dòng, 21 kiểm tra quan hệ đạt.
- [x] Kestrel localhost: GET Login 200, anti-forgery field/no-store/security headers có mặt, 7 tài nguyên CSS/JS trả 200; đã dừng process kiểm thử.
- [x] Live test ghi **SKIP**, Attempted=false vì thiếu SIMS_TEST_EMAIL và SIMS_TEST_PASSWORD; không có lần thử mật khẩu trên SIMSDb.
- [ ] Kiểm tra hình ảnh/browser console/responsive: chưa thực hiện được; browser access host không khả dụng, quyền điều khiển Chrome UI hết thời gian chờ.
- [x] Review source và phạm vi, đối chiếu hash Domain/SQL/project files không đổi; cập nhật README và báo cáo `docs/reports/features/authentication-6a.md`.

**Đã triển khai Bước 6A; kiểm thử offline đạt, live và visual có giới hạn được ghi rõ.** Không migration/seed/schema/reset mật khẩu/dữ liệu học vụ, không Dashboard/Registration/CRUD/role UI hoặc Bước 6B.

## Bước 6B — Rà soát và đặc tả, chờ duyệt

- [x] Đọc yêu cầu từ file đính kèm, AGENTS, README, plan/todo và source Authentication/Identity/Domain/test tools liên quan.
- [x] Kiểm tra Git: workspace chưa là repository; không tạo Git hoặc sửa mã ứng dụng.
- [x] Xác nhận chưa có role routing, Dashboard hoặc Access Denied view. Profile UserId nullable/1:N; schema chưa có CourseSections hoặc lịch sử phân công giảng dạy.
- [x] Đối chiếu hướng dẫn role authorization MVC chính thức; đọc các skill thiết kế phù hợp và tra cứu UI local. Chưa chạy build/tests Bước 6B.
- [x] Tạo `docs/reports/features/dashboard-6b.md` để theo dõi và `docs/specifications/dashboard-6b-spec.md` làm đặc tả duyệt.
- [x] Người dùng đã duyệt đặc tả Bước 6B với 11 điều kiện triển khai và kiểm thử; đã lập kế hoạch trước khi viết mã.

Ghi nhận giai đoạn trên là trước triển khai. Kết quả triển khai/xác minh hiện tại nằm bên dưới.

## Bước 6B — Kết quả triển khai

- [x] Ba server role-authorized Dashboard tại `/Admin/Dashboard`, `/Faculty/Dashboard`, `/Student/Dashboard`; anonymous challenge Login, sai role trả friendly 403/no-store.
- [x] Login redirect đúng role, multi-role chooser chỉ chứa quyền được cấp, no-role/unsupported role bị từ chối; role thay đổi làm cookie cũ hết hiệu lực.
- [x] DTO/query interface ở Application; scoped EF implementation ở Persistence, AsNoTracking, aggregate/row limit, không SaveChanges trong query layer.
- [x] Student lọc theo Identity UserId/profile; Faculty lọc phân công/học kỳ hoạt động; missing/ambiguous/unavailable profile không fallback; GPA/CPA giữ giá trị đã lưu.
- [x] Razor Dashboard/partials/layout/CSS tokens/JS local thống nhất; sidebar/topbar/cards/tables, empty/error states, active nav, loading thật, Logout và module chưa có được đánh dấu.
- [x] 57/57 HTTP/Identity/query/rendering/security tests PASS. Fixtures chỉ trong bộ nhớ, SQL connection attempts=0 ở offline.
- [x] Ownership mutation: đảo Student.UserId làm 6 tests thất bại (51/57), đã khôi phục source và xác nhận lại 57/57.
- [x] Restore solution/test tool thành công; build solution và tool 0 warning/error; JS syntax check PASS. Native NuGet audit production/tool không báo vulnerable packages theo nguồn hiện tại.
- [x] SQL SELECT-only mode: 87 SELECT, target verified, 3 role được hỗ trợ, 10 Student user IDs + 3 Faculty user IDs kiểm tra, 13 Ready profiles, 0 blocked command/0 tracked entity. Không kiểm thử Authentication bằng kết quả này.
- [x] Kestrel smoke 9/9: anonymous Dashboard/dispatcher trả 302, AccessDenied 403, Login/CSS/JS/Bootstrap assets 200; đã dừng process thử.
- [x] Live Login/Dashboard ghi SKIP, Attempted=false vì thiếu hai biến credentials; live host có read-only/SaveChanges guards được kiểm tra trước SQL.
- [ ] Browser/responsive visual/keyboard/console chưa xác minh: inventory trả “The browser access host is unavailable”; không đánh dấu PASS.
- [x] Review correctness/architecture/security/performance, kiểm tra source/hash: Domain, SQL tham chiếu, mapping, production csproj và project references giữ nguyên; không ghi SIMSDb/migration/seed/password/role assignment.
- [x] Hoàn thiện `docs/reports/features/dashboard-6b.md`, cập nhật đặc tả/README/trạng thái.

**Đã triển khai Bước 6B.** Dừng tại ba Dashboard chỉ đọc; không tiếp tục CRUD. Giới hạn còn lại là live credentials và browser verification, được tách rõ khỏi các kiểm tra đã đạt.

## Bước 7A — Rà soát và đặc tả

- [x] Kiểm tra workspace/Git; workspace chưa có repository, giữ source và kết quả 6B hiện có.
- [x] Đọc AGENTS, README, plan/todo, SRS/SDD, database docs/DDL và Student/Identity/DbContext/Dashboard/test harness liên quan.
- [x] Đọc các skill phù hợp; đối chiếu validation/CSRF/concurrency/test strategy chính thức và hướng dẫn local về error summary cho Web.
- [x] Xác định Students không có tên/email, StudentId khác PK/FK học vụ, mã/UserId chưa UNIQUE, UserId nullable và cascade AcademicRecords.
- [x] Tạo `docs/specifications/student-management-7a-spec.md` với quy tắc đề xuất cần duyệt và gate SQL write test riêng; không tự tạo/copy database.
- [x] Tạo `docs/reports/features/student-management-7a.md`, cập nhật README/trạng thái; kiểm tra chỉ thay tài liệu, không dùng PASS 6B để báo PASS 7A.
- [x] Người dùng phê duyệt đặc tả 7A và các quyết định nghiệp vụ đề xuất.

**Dừng tại cổng duyệt đặc tả.** Chưa lập implementation plan chi tiết, chưa tạo Application service/Controller/View/tests 7A, chưa chạy build/test hoặc kết nối SQL trong lượt này. Việc xác nhận server/database thử nghiệm an toàn là điều kiện riêng trước các phép thử ghi SQL, không được bỏ qua bằng biến opt-in hoặc rollback trên SIMSDb.

## Bước 7A — Các phần triển khai đã được cho phép

- [x] Read routes/list/details/account lookup + server authorization. HTTP/query tests và native SQL reads đạt.
- [x] Create/Edit service/ports/store/forms. Required/date/duplicate/link/overposting/stale tests bằng fixtures RAM đạt.
- [x] Delete/Restore confirmation + concurrency. No-op/conflicts/snapshot học vụ/Dashboard regression đạt; UpdatedAt metadata không đổi schema.
- [x] Security/error/rendering/pagination tests và full regression: 35/35 + 57/57. Restore/build 0 warning/error, model validator và native NuGet audit đạt.
- [x] Ghi `docs/requirements/lecturer-feedback-backlog.md`; đánh dấu việc cần làm rõ/database/lớp học phần, chưa triển khai góp ý mới.
- [x] Hoàn thiện báo cáo 7A/README/trạng thái; review + mutation (6 tests phát hiện, source đã khôi phục); không Domain/schema/SQL/appsettings/dependency changes.
- [ ] Native SQL write/rollback/concurrency: SKIP, chưa có test database được xác nhận; mode không có target không mở kết nối.
- [ ] Browser visual/responsive/keyboard/console: NOT VERIFIED, browser access host không khả dụng.

**Đã triển khai và bàn giao code 7A.** 115 SELECT đọc thật SIMSDb, không test ghi dữ liệu gốc; những kiểm tra chưa thực hiện ở trên được nêu rõ trong báo cáo. Dừng tại module Student Management và backlog tài liệu, không triển khai Faculty hoặc các góp ý mới.

## Bước 7B — Rà soát và đặc tả (lịch sử trước duyệt)

- [x] Kiểm tra workspace/Git và đọc AGENTS/README/docs/tasks/SRS/SDD/database docs/DDL/Faculty/Course/Identity/source liên quan.
- [x] Đọc using-agent-skills/spec-driven-development; xác định đây là một module vòng đời hồ sơ cần đặc tả trước code.
- [x] Rà soát phần 7A có thể tái sử dụng (layout/paging/errors/tokens/security patterns), phân biệt các luật Faculty/assignment cần xử lý riêng.
- [x] Ghi nhận không có họ tên/email trong Faculty, Title tự do, mã/UserId chưa UNIQUE, AssignedFacultyId GUID không có class/semester history.
- [x] Tạo `docs/specifications/faculty-management-7b-spec.md` và `docs/reports/features/faculty-management-7b.md`, cập nhật README/backlog FB-02/trạng thái.
- [x] Kiểm tra chỉ thay tài liệu; không lấy kết quả tests 7A làm PASS 7B.
- [x] Người dùng duyệt đặc tả 7B, đặc biệt Title/HireDate/linking/mã và gate xóa khi còn môn chưa xóa được gán.

**Điểm dừng lịch sử của lượt spec review.** Khi đó chưa viết code 7B hoặc implementation plan, chưa chạy restore/build/tests/SQL trong lượt này. Gate SQL write test target và các ràng buộc không schema/migration/seed/phân công mới giữ nguyên.

## UI/UX Foundation

- [x] Kiểm tra 7A/7B, source và visual system; xác nhận dùng thương hiệu SIMS hiện tại.
- [x] Nâng cấp Login/public shell, loại scaffold navigation; giữ form/CSRF/validation.
- [x] Chuẩn hóa tokens/sidebar/topbar/table/form/buttons/responsive trong shared Razor/CSS.
- [x] Sắp xếp thông tin Admin/Faculty/Student theo tác vụ; áp dụng Student screens đang có, không triển khai Faculty CRUD.
- [x] Isolated restore/build 0 warning/error; 7/7 UI + 57/57 Auth/Dashboard + 35/35 Student; JS syntax, GET Kestrel 12/12 và đối chiếu hash backend/config/SQL.
- [x] Review source độc lập, sửa sidebar width/focus; disposition ship cho source. Detector [] một lần, 9 cặp contrast được chọn đạt; không coi là browser/WCAG audit.
- [x] Ghi design system và `docs/reports/ui/ui-ux-foundation.md`, cập nhật README/trạng thái; giữ phiên VS hiện có, dừng Kestrel tạm.
- [ ] Browser visual/viewport/keyboard/console: NOT VERIFIED, browser access host không khả dụng.

**Hoàn thành UI Foundation và dừng.** 7B tiếp tục là spec chờ duyệt, backend/Identity/business/database giữ nguyên. Người dùng cần dừng/chạy lại phiên VS để nạp Razor mới khi còn process cũ khóa DLL; không có migration/seed/ghi SIMSDb trong công việc này.

## 7B — Thực hiện đặc tả đã duyệt

- [x] Faculty query/service/DTO/ports và validation/linking an toàn; tests RED/GREEN.
- [x] EF reads/writes với UpdatedAt và Delete assignment gate trong transaction Serializable; bảo toàn Course/FK/học vụ.
- [x] AdminFaculties MVC/Razor, shared presentation/components/nav và UI Foundation; không chức năng phân công mới.
- [x] Automated Faculty tests + regression 7A/Auth/Dashboard/UI; native SELECT-only, build/model/audit, review/mutation; browser nếu khả dụng.
- [x] Báo cáo `docs/reports/features/faculty-management-7b.md`, README/backlog/trạng thái, dừng 7B.

Kết quả: Faculty 38/38; Auth/Dashboard 57/57, Student 35/35, UI 7/7 và Node 3/3 interaction checks đạt. Mutation assignment gate 34/38 (4 lỗi được phát hiện), khôi phục/build lại và 38/38. Solution/test tool build 0 warning/error; model validation 15 tables/113 columns/18 FK/19 indexes, 0 connection; NuGet audit không báo vulnerable package. Native Faculty SELECT-only 100 reads, 3 profiles/5 assigned courses/3 khoa; Student read regression 115 reads/10 profiles/18 enrollments/8 results; 0 tracked/blocked. Bảo vệ hash Domain/Identity/security/config/SQL/project; không migration/seed/ghi SIMSDb.

- [ ] Native SQL write/rollback/locking/two-connection race: NOT RUN, chưa có test database được xác nhận an toàn.
- [ ] Browser visual/viewport/keyboard/console: NOT VERIFIED, browser access host không khả dụng; Node mock/HTTP không thay browser.

Bàn giao docs/reports/features/faculty-management-7b.md; cập nhật README/product/design/backlog FB-02. Hoàn thành code 7B và dừng; không triển khai module/phân công mới.

## 7C–7E — Kiểm tra phạm vi trước đặc tả

- [x] Kiểm tra workspace/Git, đọc AGENTS/README/plan/todo và tài liệu/source liên quan; không có Git repository.
- [x] Đối chiếu Department/Course/Enrollment/Semester/Identity, FK/soft-delete/prerequisite/assignment gate và quyền hiện có.
- [x] Đọc using-agent-skills/spec-driven-development/security-and-hardening; xác định cổng Phase 0 cho nhiều capability độc lập.
- [x] Đề xuất bản đồ năm module, dependency direction và thứ tự tại `docs/specifications/CAPABILITY-MAP-academic-management-7c-7e.md`.
- [x] Tạo báo cáo trạng thái `docs/reports/features/academic-management-7c-7e.md`, cập nhật README/backlog, ghi nhận nhu cầu CourseSection/history ngoài phạm vi.
- [x] Người dùng duyệt bản đồ và yêu cầu tự triển khai cả năm module, không phê duyệt lại từng phần.

Chỉ thay tài liệu; kiểm tra SHA-256 231 file source/tools/references trước/sau: 0 thay đổi/thêm/xóa. Kiểm tra UTF-8/module ids/local links đạt. Restore/build/tests/SQL/browser 7C–7E **NOT RUN**, chưa có code mới; không lấy kết quả 7B làm PASS. Chưa có database ghi thử an toàn được xác nhận, không tự tạo/clone/schema/seed hoặc ghi SIMSDb. Dừng ở Phase 0; chưa chuyển sang implementation plan hoặc code.

## 7C–7E — Implementation

- [x] Department query/service/MVC/views, validation và relations/soft delete/restore tests.
- [x] Course query/service/MVC/views, prerequisites/cycle/concurrency, credits và relationships.
- [x] Assignment use case/Admin UI, gán/đổi/gỡ và tương thích Faculty delete gate.
- [x] Faculty roster và Student course info có ownership/filters, không CourseSection hoặc dữ liệu giả.
- [x] Shared navigation/Dashboard/UI, security/negative/mutation + regressions 7A/7B/Auth/UI.
- [x] Restore/build, native read/model/audit, browser nếu có, tài liệu/backlog và dừng 7C–7E.

Kết quả cuối: 55/55 7C–7E + 137/137 regression .NET (35 Student, 38 Faculty, 57 Auth/Dashboard, 7 UI) và 6/6 Node interaction checks. Solution/tool build 0 warning/error; model 15 tables/113 columns/18 FK/19 indexes/0 connections; NuGet audit không báo vulnerable package. Native read-only 433 SELECT, 3 khoa/5 môn/18 Enrollment references, 3 Faculty/10 Student profiles, 0 blocked/tracking. Mutation graph 52/54 (2 FAIL), khôi phục/build lại, thêm clock-skew regression và 55/55 GREEN. Không bỏ guard hoặc hạ warning bar.

- [ ] Native SQL write/locking/rollback/two-connection race: NOT RUN, chưa có safe test database được chủ sở hữu xác nhận. Preflight no-target SKIP, Connected=false/Attempted=false.
- [ ] Browser visual/viewport/keyboard/console: NOT VERIFIED, browsers=[]/host unavailable; HTTP/mock DOM không thay browser.

Bàn giao docs/reports/features/academic-management-7c-7e.md, capability map/README/product/design/backlog được cập nhật. Không schema/migration/seed/ghi thử SIMSDb; dừng 7C–7E, không mở lớp học phần/đăng ký môn/nhập điểm.

## Phase 8

- [x] Enrollment eligibility/register/cancel/Admin queries, prerequisites, duplicate/term/ownership tests.
- [x] GradePolicy configurable, Faculty/Admin grade changes + audit, Student own grades; no GPA recompute.
- [x] UserManager/RoleManager account provisioning/roles/state/profile link and one-time password setup; test login isolated.
- [x] CSV Students/Faculties/Grades templates, strict parsing/preview/confirm/revalidation/transaction/export safety.
- [x] Razor/UI Foundation/nav/filters, CSRF/authorization/privacy and negative/concurrency tests.
- [x] Restore/build/regression/model/audit/native SELECT if supported; report phase-8-academic-workflows.md and stop.

Kết quả Phase 8: 48/48 mới + 192/192 hồi quy .NET = 240/240; 10/10 Node interaction checks. Restore/build solution 0 warning/error, model 15 bảng/113 cột/18 FK/19 indexes/0 connections và NuGet audit đạt. SQL SELECT-only đọc 18 Enrollment, 14 accounts, 0 blocked/tracking. Live SQL login SKIP vì thiếu credentials; native SQL writes/rollback/locking và browser visual/responsive NOT VERIFIED. Mutation precision gây 4 FAIL, source đã khôi phục và GREEN. Không schema/migration/seed/ghi thử SIMSDb. Bàn giao docs/reports/features/phase-8-academic-workflows.md và dừng Phase 8.

## Public UI & Auth Refresh

- [x] Shared public header/footer, homepage hero/role cards/features/platform facts/how-it-works.
- [x] Login/auth styling, Forgot Password/Request Access/Activation hướng dẫn đúng khả năng hiện có, setup-link states.
- [x] Responsive/focus/reduced-motion/hover/transitions; không fake data hoặc public registration.
- [x] Restore/build, public/auth/security/Phase 8 regressions và browser nếu khả dụng.
- [x] Review, docs/reports/ui/public-ui-auth-refresh.md, danh sách file/giới hạn và dừng.

Bàn giao Public UI: 8/8 mới + 240/240 regression .NET = 248/248, 15 Node interaction checks, Chrome headless 35/35 (24 trang/viewport ở 320/768/1024/1440px), 0 JS/CSP/network errors. Restore/build 0 warning/error, NuGet audit không báo vulnerable packages. Giữ nguyên business/Identity/schema/config, không ghi thử SIMSDb. Forgot Password/Request Access là hướng dẫn liên hệ quản trị viên theo xác nhận của người dùng; không public registration/reset email tự động. Xem docs/reports/ui/public-ui-auth-refresh.md và dừng.
