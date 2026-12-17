# SIMS - Bước 1: Khởi tạo nền tảng

## 05/12/2026 – Tinh chỉnh bảng màu, chiều sâu điện ảnh và trình bày logo Lối học

Triển khai trên nhánh `feature/ui-color-refinement` (rẽ nhánh từ `main`), tinh chỉnh trực quan theo bảng màu thương hiệu (`#012B1D`, `#01B36C`, `#FF6A1F`) và sắc độ sâu lắng của ảnh tham khảo SOMA — loại bỏ hoàn toàn nút mint nhạt ở Dark mode, viền neon và bóng LED gắt:
- **Logo `Lối học` (UI Presentation):** Giữ nguyên hình học bậc thang, tỷ lệ `wordmark` và toàn bộ 12 biến thể SVG phẳng/đơn sắc/favicon (không sửa SVG gốc); bổ sung lớp ánh cam `#FF6A1F` hắt viền có hướng (`.brand-rim`, `.brand-rim-upper` qua `<use>`) và quầng sáng môi trường nhẹ (`.brand-mark-wrap::before` dùng `--sims-brand-ambient`) duy nhất ở ngữ cảnh `.brand-mark` UI lớn.
- **Nút bấm & phân cấp thị giác:** Chuẩn hóa nút chính `.btn-primary` sang khối Forest-Emerald điêu khắc sâu (`--sims-action-bg`: `#075D3D → #012B1D` ở Light, `#097A4E → #023C26` ở Dark), chữ sáng `#F7FBF9` / `#F4FAF7` và bóng đổ ẩn sắc ấm tiết chế (`--sims-action-shadow`) không gạch chân; nút phụ `.btn-outline-*`, `.btn-secondary` và `.btn-ghost` giữ nền trung tính tĩnh.
- **Trạng thái chọn, điều hướng & sắc cam điểm nhấn:** Tinh chỉnh nền tối `#04100B` / `#081912` / `#0D2119`, chuyển trạng thái active sidebar (`.dashboard-nav.active`) sang `--sims-nav-active-*` kèm vạch nhấn `#FF6A1F` `2.5px` ở mép phải đối xứng với hiệu ứng đèn lồng (giữ nguyên toàn bộ cơ chế đèn lồng sidebar và spotlight header). Chuyển đổi inline styles bị CSP chặn trên badge trạng thái bảng môn học và chỉ số chờ điểm ở `Student/Dashboard` và `Faculty/Dashboard` sang CSS classes (`.student-status-badge`, `.is-attention-value`), giúp chữ `"Chờ chấm điểm"` đọc rõ hoàn toàn trên cả Light và Dark theme.
- **Kiểm chứng:** `dotnet restore Project_SIMS.sln` & `dotnet build Project_SIMS.sln --no-restore` (`0 warning, 0 error`); `SIMS.AuthenticationTests` đạt `157/157` PASS (`8/8` public-ui, `7/7` ui-foundation, `57/57` offline, `5/5` request-workflow, `7/7` password-recovery, `38/38` faculty, `35/35` student); `svg_audit.py` đạt `99–100/100`; kiểm tra trực tiếp trên `SIMS.Web` (`http://localhost:5134`, `https://localhost:7042`) đạt `79/79` checks Chromium across Homepage, Login, Admin/Faculty/Student, Light/Dark/System, `1440/375/320 px` và mobile sidebar drawer (`0` lỗi JS/runtime/HTTP>=400).

## 05/12/2026 – Hoàn tất nhận diện thương hiệu SIMS · Lối học

Đã tiếp quản bàn giao từ Codex trên nhánh `feature/sims-brand-identity`, giữ nguyên thiết kế `Lối học` đã duyệt. Xác định nguyên nhân gốc khiến Student Sidebar và ứng dụng đang chạy còn hiện logo mũ tốt nghiệp cũ là bản build mặc định `Frontend/SIMS.Web/bin/Debug/net8.0/SIMS.Web.dll` còn lưu từ `01:47:48 AM` (cùng cache `*.dswa.cache.json` trùng key `f:\`/`F:\` trong `obj/` chặn rebuild mặc định) và bổ sung `?v=` cache-busting qua `IFileVersionProvider` cho `_Brand.cshtml`, `_BrandSymbol.cshtml`. Cài đặt cục bộ `logo-design-skill` tại `.agents/skills/logo-design/`, sửa metadata `fill` gốc trên 12 biến thể SVG `-dark`/`-black`/`-white` đạt `99–100/100` qua `svg_audit.py` (`0 FAIL, 0 WARN`), kiểm chứng lại 16 cặp SVG/PNG, 4 khung ICO, preview/shelf test và hoàn thiện [hướng dẫn thương hiệu Lối học](../design/loi-hoc.md). Build sạch output mặc định và bản cô lập đạt `0 warning, 0 error`; `84/84` kiểm tra .NET hồi quy (`public-ui`, `ui-foundation`, `offline`, `request-workflow`, `password-recovery`), `562/562` kiểm tra Chromium trực tiếp trên `http://localhost:5134` (trang public, auth, 3 role Sidebars ở 1440/375/320 px, Light/Dark/System và favicon) và cập nhật `graphify update .` (`2.368` nút, `7.024` cạnh).

## 05/12/2026 – Tích hợp Graphify cục bộ

Đã cấu hình graph code-only dùng chung cho Codex và Antigravity trên `chore/graphify-integration`. Hai agent truy vấn trước khi tìm rộng, phân tích phụ thuộc và đối chiếu mã thật trước khi sửa, cập nhật graph sau thay đổi mã. [Hướng dẫn và số liệu kiểm chứng](../GRAPHIFY.md) ghi phạm vi nguồn, các ngoại lệ và truy vấn của module tài khoản. Không thêm hook, watch mode hoặc trích xuất cloud.

## 05/12/2026 – Nghiệm thu quản lý tài khoản trên SIMSDb

Đã sao lưu và xác minh backup, áp ba migration đã duyệt, đối chiếu số dòng của 16 bảng cũ và chạy Chromium với SQL Server thật. Bản sửa hai deadlock đạt 22/22 ca vòng đời và 135/135 kiểm tra .NET. Ca gửi lại đồng thời và truy vấn chỉ đọc xác nhận đúng một thư được gửi sau lỗi. Đủ điều kiện merge phần quản lý tài khoản. [Biên nhận, ảnh và giới hạn](../reports/features/account-management-acceptance.md)

## 05/12/2026 – Kiểm thử tích hợp cuối luồng tài khoản

Đã chạy lại sáu bộ .NET của Phase 3, bổ sung hai ca gửi đồng thời và đạt 135/135. Hai luồng Chromium trên SQLite đạt 44/44 cho Student và 13/13 cho Faculty. SQL Server staging còn phải xác minh migration, khóa giữa các instance và restore. [Báo cáo cuối, bằng chứng và hướng dẫn vận hành](../reports/features/account-management-final-verification.md)

## 05/12/2026 – Bàn giao Phase 3, email và thông báo tài khoản

Đã đối chiếu phần triển khai của Antigravity trên `feature/account-management-workflow`, khôi phục lần xác minh còn dang dở và sửa các lỗi ở URL bàn giao, gửi trùng thư từ chối, ghi nhật ký, thời hạn hiển thị và truy vấn sổ điểm Faculty. Build solution và runner đạt với 0 cảnh báo, 0 lỗi. Sáu bộ .NET đạt 133/133, Chromium đạt 44/44 với dữ liệu Development và SMTP loopback. EF xác nhận snapshot và ba script migration khớp. Lượt này không mở được LocalDB và không áp migration. [Báo cáo, log và ảnh Phase 3](../reports/features/account-notifications-phase-3.md)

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

- [x] Đọc AGENTS.md, DESIGN.md, PRODUCT.md và các quy tắc workspace; lưu snapshot baseline 4 file gốc trong `.artifacts/faculty-ui/baseline/`; xác nhận workspace không có `.git`.
- [x] Task A — Thiết kế lại `/Faculty/Dashboard` thành Teaching Workspace chuyên nghiệp:
  - Bổ sung `FacultyTeachingCourse` và `FacultyGradingQueueItem` trong `DashboardData.cs`, truy vấn dữ liệu thực trong `DashboardQueries.cs` giới hạn đúng môn học của giảng viên hiện tại.
  - 4 thẻ KPI Metrics Grid: Môn phụ trách, Sinh viên, Lượt đăng ký, và Số đăng ký chưa nhập điểm (chế độ cảnh báo khi > 0).
  - Hàng đợi ưu tiên nhập điểm (Grading Work Queue): Tổng hợp các môn học có sinh viên chờ điểm, nút "Nhập điểm ngay".
  - Thẻ môn học giảng dạy (Teaching Cards): Mã môn, tên môn, khoa, số tín chỉ, thanh tiến độ Forest Green và trạng thái đánh giá.
  - Tác vụ nhanh: Nhập điểm theo danh sách, Xem môn phụ trách, Đăng ký chờ điểm.
- [x] Task B — Sửa triệt để lỗi khu vực "Nhập điểm / Xem lịch sử" bị lệch trái và thiết kế Sổ điểm tương tác (Interactive Gradebook Workspace):
  - Phân tích nguyên nhân gốc: Lỗi lệch trái do `max-width: 56rem` bất đối xứng trên panel nhập điểm đơn lẻ của workflow dùng chung, thiếu container thống nhất và hai cột cân bằng.
  - Thiết kế lại `/Faculty/Grades` thành Workspace toàn diện với Segmented Navigation Tabs ("Nhập điểm" / "Lịch sử điểm") trên cùng một content container duy nhất, căn chỉnh đồng trục hoàn hảo.
  - Summary Bar đồng trục: Đã nhập điểm, Chưa nhập điểm, Tỷ lệ hoàn thành % kèm thanh tiến độ.
  - Chế độ nhập điểm theo danh sách tích hợp: Nhập trực tiếp trong bảng cho tối đa 50 sinh viên với phím tắt điều hướng `Enter`/`ArrowUp`/`ArrowDown`, xác nhận modal `#sims-confirm`.
  - Thiết kế lại trang sửa điểm cá nhân `/Faculty/Grades/{id}/Edit`: Bố cục 2 cột cân xứng (Form nhập điểm tuân thủ `GradePolicy` + Timeline Audit Log từ `db.AuditLogs`, minh bạch không dựng audit log giả cho dữ liệu ban đầu).
- [x] Tạo CSS độc lập namespaced `faculty.css` và script `faculty-gradebook.js`, tuân thủ triệt để Forest Green, Plus Jakarta Sans, 8px spacing, 12px radius, Light/Dark/System.
- [x] Build solution 5 project thành công tại `.artifacts/faculty-ui/build`: 0 warning, 0 error.
- [x] Kestrel smoke test độc lập tại cổng 5188: CSS 200 (16KB), JS 200 (3.1KB), Route Dashboard 302, Route Grades 302, bảo toàn phiên web người dùng.
- [x] Cập nhật `docs/design/DESIGN.md`, `docs/tasks/plan.md`, `docs/tasks/todo.md`.

## Lượt trước — Mở khóa Admin qua CLI đã có (01/11/2026)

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

Tiếp tục và hoàn thành Premium UI/UX Overhaul: Forest Green + Plus Jakarta Sans, Spacing 8px, Radius 12px, Profile đồng bộ 3 vai trò, Topbar Header (breadcrumb, context search, quick action, workqueue attention, account trigger), Account Menu popover đa neo, Buttons shadcn với spinner loading, Toast notifications và native modal Confirm Dialog (#sims-confirm) bẫy focus bàn phím và đóng bằng Escape.

Hoàn tất: Solution build 0 warning/error đủ 5 project. Chrome CDP smoke test chạy qua 12 trang Razor thực tế ở 1440/768/320px đạt 99/99 checks (0 failures, 0 errors). Khắc phục toàn diện 3 lỗi focus trap & Escape confirm dialog; dọn dẹp biến token cũ sang token chuẩn canonical (`var(--sims-tint)`, `var(--sims-text)`); đồng bộ `<meta name="theme-color">` trong theme.js. Cập nhật docs/design/DESIGN.md, docs/requirements/PRODUCT.md, .impeccable/design.json. Bảo toàn 100% nghiệp vụ, Identity, database schema và dữ liệu SIMSDb.

## Lượt trước — Login Modern SaaS (01/11/2026)

Khảo sát skills/source/theme và tham khảo Magic UI/Radix/shadcn/LucianLabs → split Login với visual SVG và header/footer gọn → motion/state/toggle/validation responsive theo design system → Node focused/build/Razor fixtures/Chrome → sửa finding render opacity theo review → ghi Design exception/sidecar/surface brief và báo cáo.

Hoàn thành 5 file UI production riêng Login/shared toggle, không React/package hoặc Dashboard redesign. Solution build 5 project/Web/Razor 0 warning/error tại `.artifacts/theme-fix/build`, lần cuối 2,22 giây; Node 3/3; Chrome 63/63 ở 320/768/1024/1440px Light/Dark/System, contrast probe min 5,17:1, reduced motion/keyboard/validation/busy states đạt; pixel guard Light/Dark GREEN. 142 file src C#/project/config giữ nguyên; SQL attempts 0, không regression suite dài/live login. Fresh finish reviewer **ship**, 2 findings resolved. Chi tiết [báo cáo Login](../reports/ui/login-modern-saas.md).

## Lượt trước — Sửa Light/Dark/System và xác minh browser (01/11/2026)

Đọc source/tài liệu → tái hiện trên Chrome → kiểm tra CSS variables/data-theme/storage/OS/head/layouts → thêm compact header switcher dùng preference chung → sửa popover focusout đóng trước label click và storage/initialization edge cases → hoàn thiện Bootstrap theme tokens → build solution + kiểm tra ngắn Node/Chrome/Kestrel → báo cáo và trạng thái.

Hoàn thành: phát hiện/sửa race focusout/pointerdown thật ở Account Menu; Homepage/Login có theme select ở header; manual override/reload/System live/Settings/tab sync/scroll/click/keyboard/mobile đạt. Build 5 project 0 warning/error tại `.artifacts/theme-fix/build`; Node 9/9, Chrome 113/113 trên 8 trang Razor từ fixtures InMemory, SQL attempts 0; Kestrel bản build Homepage/Login 200. Không regression suite dài hoặc live SQL login. 142 file C#/project/config trong src giữ nguyên SHA-256. Phiên debug hiện có được giữ nguyên, cần restart/build mặc định để nạp Razor mới. Chi tiết [báo cáo theme](../reports/ui/theme-fix.md).

## Lượt trước — Chuẩn hóa SaaS toàn bộ UI và cấu trúc (01/11/2026)

Đọc AGENTS/README/docs/tasks/DESIGN/Aljazeera/PRODUCT và source → hợp nhất Inter/Lucide/tokens/Light-Dark-System → shared shell/account/topbar/Profile/Settings ba role → chuẩn hóa Homepage/Login/Dashboard/management/portals → gom Controllers/shared views/CSS/JS/docs theo trách nhiệm, cập nhật references → source review/hash → chỉ build solution với artifacts riêng khi Web đang khóa DLL → ghi kết quả và dừng.

Hoàn tất phạm vi: dùng chung design system cho toàn website; không React/CDN hoặc dữ liệu giả. Giữ nguyên namespace/routes hiện có, role authorization, solution/project references và backend nghiệp vụ. Bổ sung GET Profile/Settings cho Admin/Faculty bằng thông tin/queries hiện có; không Identity/database/schema/Migration/Seed.

Build ngoài sandbox tại .artifacts/sims-ui/build thành công đủ 5 project/Web/Razor: 0 warning, 0 error, 5,04 giây. Sandbox ban đầu chặn NuGet (NU1301). 99 file được bảo vệ giữ nguyên SHA-256; Razor/assets/Lucide/local Markdown links và CSS source references không thiếu. Không chạy app/tests/browser/SQL. Bàn giao [báo cáo](../reports/ui/saas-standardization.md), docs/design/DESIGN.md và [cấu trúc](../architecture/project-structure.md); dừng sau khi hoàn thành.

## Lượt trước — Sửa vị trí Account Menu và chuẩn hóa tokens (01/11/2026)

Logo về link Dashboard → account trigger thật ở footer mở dropdown lên trên, cùng chiều rộng và cách 8px, top layer/viewport clamp → Inter tự host và SVG Lucide local có license → token blue/neutral, radius 12px, spacing 8px, nút theo ngôn ngữ shadcn, transition 180ms/reduced motion → Settings có appearance controls thật đồng bộ account menu bằng các radio group riêng → cập nhật docs/design/DESIGN.md thành quy chuẩn bắt buộc cho các thay đổi SIMS về sau → chỉ `dotnet build Project_SIMS.sln` và ghi kết quả. Không đổi backend/Identity/authorization/database, không React, không tests/runtime/browser/SQL. Các báo cáo cũ bên dưới là lịch sử và không xác nhận source mới.

Hoàn tất code và docs/design/DESIGN.md. Build mặc định gặp NuGet sandbox rồi DLL lock từ SIMS.Web (36388). Build output riêng `.artifacts/student-account-20261101` ngoài sandbox thành công đủ 5 project/Web/Razor, 0 warning/error. Không chạy app/test/browser/SQL; runtime và font/keyboard rendering chưa xác minh. Không dừng phiên web của người dùng.

## Lượt trước — Student Header, Sidebar & Account Menu

Theo hai ảnh tham khảo người dùng cung cấp: chuẩn hóa header thành một hàng breadcrumb với CTA học tập thật → sidebar chỉ menu học tập với cùng icon/padding/alignment → gom Hồ sơ/Cài đặt/POST Logout vào popover tại logo SIMS; footer chỉ danh tính → Light/Dark/System phía client, lưu preference riêng Student, CSS cho các màn hình Student hiện có → keyboard/focus/Escape/click outside, viewport clamp và tương thích offcanvas → source review/JS syntax check ngắn và `dotnet build Project_SIMS.sln`. Giữ nguyên backend/Identity/quyền/SIMSDb. Không test suite dài, chạy app hoặc đăng nhập/ghi SQL. Kết quả build ghi sau khi hoàn tất.

Bàn giao lượt shell: hoàn tất Razor/CSS/JS cho header/sidebar/account popover và Light/Dark/System. JS syntax check đạt. `dotnet build Project_SIMS.sln` ngoài sandbox thành công đúng output mặc định, 5 project/Web/Razor, 0 warning/error; sandbox ban đầu chặn NuGet (NU1301). Chưa xác minh browser/runtime/keyboard thực tế; không chạy app, test suite hoặc SQL.

## Lượt trước — Student UI redesign

Đọc source/tài liệu và chức năng Student thực tế → Student-only sidebar/topbar/CSS và điều hướng → dashboard gọn với aggregate thật độc lập preview, môn học/kết quả/nhắc việc/hành động nhanh → chuyển hồ sơ sang trang riêng và thêm Cài đặt bằng thông tin/thao tác hiện có → review source/empty states/responsive → chỉ `dotnet build Project_SIMS.sln` sau khi hoàn tất → cập nhật kết quả. Không Admin/Faculty redesign, schema/migration/seed, dữ liệu giả, chart hoặc backend rewrite. Không chạy app/tests/browser/SQL theo yêu cầu. Chi tiết `docs/reports/ui/student-ui-redesign.md`.

Bàn giao: Student dashboard/sidebar/topbar, trang Hồ sơ/Cài đặt và aggregate read-only hoàn tất. Lệnh build mặc định bị NuGet sandbox rồi DLL lock từ SIMS.Web (41000); build ngoài sandbox với `--artifacts-path .artifacts/student-ui` thành công 5 project/Web/Razor, 0 warning/error. Không chạy app/test/browser/SQL và chưa xác minh runtime; không lấy kết quả lịch sử làm bằng chứng cho lượt này.

## Lượt trước — Policy Development và ba tài khoản demo

Rà soát CLI/Identity/mọi luồng đặt mật khẩu → policy môi trường dùng chung Application/Persistence/Web, maximum validator và Razor/client validation → nâng CLI từ Admin nhập tay sang ba user đã có, mật khẩu CSPRNG riêng, xác nhận một lần, preflight/revalidation cả lô và transaction chung → bảng credentials chỉ sau commit/không lưu hoặc log → launch profile để dùng một lệnh PowerShell → review source, build solution, hướng dẫn và dừng. Không chạy CLI/SQL hoặc tests, không schema/Migration/Seed/tạo user/gán role/kích hoạt/mở khóa tự động. Production mặc định giữ policy mạnh.

Bàn giao code và docs/guides/admin-password-reset.md: Development 6–100 không complexity, ngoài Development 12–128 đủ bốn nhóm; kiểm tra max ở UserManager và form/service. CLI ba tài khoản có một xác nhận và một bảng sau commit; launch profile chỉ đặt Development cho tiến trình CLI local. Build source cuối đủ 5 project tại .artifacts/demo-passwords đạt 0 warning/error; NuGet trong sandbox bị chặn nên build ngoài sandbox. Không CLI/SQL/tests hoặc mật khẩu demo thật được tạo trong lượt này; kiểm chứng runtime chờ người dùng thao tác. Dừng.

## Lượt trước — CLI đặt lại mật khẩu Admin local

Đọc cấu hình Identity/context/security và tools hiện có → tạo CLI cố định admin@sims.com/QUYTAMMM\\QUYTAM/SIMSDb, Development/local/interactive gates → nhập ẩn + xác nhận và kiểm tra lại role/IsActive/lockout/version → UserManager reset trong transaction, không sửa hash trực tiếp → thêm vào solution để compile trong lệnh build duy nhất → review source, hướng dẫn PowerShell và báo cáo. Không chạy CLI, SQL, website hoặc tests; người dùng tự nhập mật khẩu và tự xác nhận thao tác ghi. Không schema/Migration/Seed hoặc tự kích hoạt/gán role/mở khóa tài khoản.

Bàn giao: CLI + hướng dẫn docs/guides/admin-password-reset.md. Build 5 project (bốn ứng dụng + CLI) tại .artifacts/admin-password-reset đạt 0 warning/error; output mặc định đang bị phiên Web khóa và sandbox chặn NuGet. Không chạy reset/preflight SQL/live login/tests, không thay đổi dữ liệu Admin. Dừng để người dùng thực hiện thủ công trong terminal.

## Lượt trước — Hoàn thiện luồng sản phẩm sau Phase 8

Người dùng ủy quyền triển khai các phần khả thi trên schema hiện tại: Excel → provisioning cùng hồ sơ → đăng ký/nhập điểm/roster → phân công theo danh sách → báo cáo theo quyền/việc cần chú ý → điều hướng/Dashboard → review source và build toàn solution → tài liệu/backlog. Không dừng duyệt từng module. Hồ sơ cá nhân/avatar được người dùng hoãn trong lượt này; các nháp chưa tích hợp đã gỡ.

**Override kiểm tra theo yêu cầu mới:** không automated tests, regression, browser hoặc SQL tests; không chạy ứng dụng, không SQL reads/writes, migration/seed/schema. Chỉ chạy `dotnet build Project_SIMS.sln` khi hoàn tất code và sửa lỗi biên dịch nếu có. Mọi kết quả test ở các mục lịch sử bên dưới không xác minh source mới. Báo cáo tại docs/reports/features/product-completion.md.

Bàn giao source: XLSX/CSV, provisioning tùy chọn cùng hồ sơ, batch grades/assignment, scoped exports, đăng ký/roster filters, work queue và Dashboard navigation. Build mặc định bị NuGet sandbox rồi DLL lock của phiên web hiện có; build artifacts riêng ngoài sandbox đạt 0 warning/error cho bốn project và Razor. Inventory: 43 sửa/21 mới/0 file gốc xóa, Domain/config/security/mappings không đổi. Không runtime verification trong lượt này; chi tiết ở docs/reports/features/product-completion.md. Hoàn thành phạm vi khả thi, ghi backlog cho schema/dịch vụ ngoài, dừng.

## Phạm vi và quyết định

- Tạo `Project_SIMS.sln` dạng SLN truyền thống cho Visual Studio 2022.
- Đặt bốn project trong `src/`, tất cả target `net8.0`.
- Domain độc lập; Application tham chiếu Domain; Persistence tham chiếu Application và Domain; Web tham chiếu Application và Persistence.
- Web dùng ASP.NET Core MVC template, không authentication, giữ giao diện và controller mẫu.
- Chưa thêm EF Core, SQL Server, database, entity nghiệp vụ, Identity, migration hoặc chức năng nghiệp vụ.
- Không khởi tạo Git hay commit trong bước này; workspace ban đầu trống và chưa là Git repository.

## Thứ tự thực hiện

1. Kiểm tra môi trường, workspace và skill; ghi nhận quyết định.
2. Tạo solution và ba class library, kiểm tra cấu hình và build nền tảng.
3. Tạo MVC Web, nối các project reference và kiểm tra toàn solution.
4. Chạy restore/build, smoke test trang mẫu và review phạm vi, kiến trúc.

Các tiêu chí và trạng thái được theo dõi tại `docs/tasks/todo.md`.

## Môi trường và rủi ro

- SDK hiện có: 9.0.300; runtime và reference pack .NET/ASP.NET Core 8.0.16 đã cài.
- Dùng SDK hiện có để build `net8.0`; không pin `global.json` tới SDK 8 chưa được cài.
- Chỉ bổ sung package hoặc thành phần nghiệp vụ khi bước sau được yêu cầu.

## Bước 5 — Tiếp tục SQL Server Connection & Read-Only Testing

Phạm vi được người dùng yêu cầu ngày 2026-10-30: kiểm tra lại phần đã có, kết nối `QUYTAMMM\QUYTAM`/`SIMSDb`, đọc 9 bảng, kiểm tra Include/FK và hoàn thiện báo cáo. Chỉ SELECT; không migration, tạo database, seed, DDL/DML ghi hoặc chuyển sang Bước 6.

1. Kiểm tra workspace/tài liệu/source và giữ kết quả trước gián đoạn — hoàn thành.
2. Restore/build, chạy lại self-tests và kiểm tra model offline — hoàn thành.
3. Tái hiện lỗi TLS; dùng TrustServerCertificate=True tạm trong tiến trình local theo xác nhận của người dùng — hoàn thành, không sửa appsettings.
4. Sửa lỗi đăng ký guard của công cụ qua test RED/GREEN; kiểm thử lại read-only trên database thật — hoàn thành.
5. Review, lưu số liệu và cập nhật `docs/guides/database-connection-test.md`, `docs/tasks/todo.md` — hoàn thành.

Kết quả: 9 bảng/66 dòng, 21 kiểm tra quan hệ đạt, 43 SELECT qua guard, 0 entity tracking. Hạn chế còn lại: cấu hình mặc định TrustServerCertificate=False vẫn gặp lỗi chứng chỉ chưa được tin cậy.

## Bước 6A — Login/Logout (đặc tả đã duyệt)

1. Viết bộ HTTP integration tests theo `docs/specifications/authentication-6a-spec.md`, tái hiện thiếu Login/Logout; dùng test store độc lập và chặn mọi kết nối database trong chế độ offline.
2. Triển khai theo từng phần: AccountController/ViewModel/Razor; SignInManager kiểm tra IsActive; cấu hình SQL/cookie/HTTP/CSRF/rate limit theo môi trường. Chạy test sau mỗi phần.
3. Kiểm tra trình duyệt localhost, restore/build, regression test và review bảo mật. Kiểm tra kết nối SQL bằng cấu hình Development mới; live Login/Logout chỉ khi cả hai biến credentials có giá trị.
4. Cập nhật tài liệu, README và trạng thái kiểm tra. Không migration, seed, schema, reset mật khẩu hoặc công việc Bước 6B.

Kết quả Bước 6A: triển khai hoàn tất, 30/30 offline tests đạt; build 0 warning/error; kết nối SQL theo cấu hình Development mới và Kestrel HTTP smoke test đạt. Live Login/Logout SKIP do chưa có credentials. Visual/browser console/responsive chưa xác minh vì công cụ trình duyệt không khả dụng và yêu cầu quyền Chrome UI hết thời gian chờ. Chi tiết và lệnh chạy lại ở `docs/reports/features/authentication-6a.md`; dừng tại Bước 6A.

## Bước 6B — Triển khai đặc tả đã được duyệt

1. Thêm regression tests và triển khai server role authorization, redirect/chooser, 403 và kiểm tra thay đổi role của cookie.
2. Định nghĩa DTO/query contracts ở Application, triển khai EF read-only scoped queries ở Persistence; kiểm tra isolation bằng fixture riêng và SQL SELECT-only.
3. Xây ba Razor Dashboard với layout/sidebar/topbar/tokens chung, empty/error states và menu chưa triển khai được vô hiệu hóa.
4. Chạy restore/build/test, kiểm tra UI responsive khi công cụ cho phép, mutation review, cập nhật báo cáo và dừng Bước 6B.

Không migration/seed/schema/ghi SIMSDb; fixtures chỉ trong bộ nhớ. Live Login chỉ khi có credentials và có read-only guards.

Kết quả: hoàn thành cả bốn phần triển khai/review/tài liệu. 57/57 automated tests đạt; native SQL query layer đạt với 87 SELECT và 13 profile khả dụng; Kestrel anonymous smoke 9/9 đạt; build 0 warning/error. Live Login/Dashboard SKIP, browser responsive chưa xác minh do công cụ không khả dụng. Dừng Bước 6B, không CRUD; xem `docs/reports/features/dashboard-6b.md`.

## Bước 7A — Giai đoạn đặc tả, chờ duyệt

Đã đọc yêu cầu Student Management, AGENTS/README/SRS/SDD/database docs và source hiện tại. Đã tạo `docs/specifications/student-management-7a-spec.md` với phạm vi một module hồ sơ Student, các quyết định đề xuất, routes, kiến trúc, UI contract và tiêu chí/test safety. Báo cáo trạng thái ở `docs/reports/features/student-management-7a.md`.

Theo spec-driven-development và điều kiện người dùng nêu, dừng sau khi lưu đặc tả để chờ phê duyệt; chưa chuyển sang phase lập implementation plan/tasks chi tiết hoặc viết code. Chưa có database ghi thử được xác nhận an toàn; không kết nối/ghi SIMSDb, Migration/Seed hoặc sao chép dữ liệu để chuẩn bị test.

## Bước 7A — Triển khai sau phê duyệt

Người dùng đã duyệt đặc tả và yêu cầu làm đầy đủ code/build/tests, không duyệt lại spec/plan. Triển khai tuần tự: (1) test quyền/read routes → list/details/lookup và navigation; (2) test Create/Edit → Application service + EF ports + form; (3) test Delete/Restore/concurrency → xác nhận và lưu Student an toàn; (4) mở rộng negative/security/ownership/preservation tests, regression, restore/build/audit, browser khi khả dụng; (5) cập nhật báo cáo và backlog. Mỗi phần có RED/GREEN, không dùng SIMSDb làm write-test target.

Giữ Application service thuần .NET, EF ở Persistence, controller mỏng; UpdatedAt concurrency metadata không đổi schema. Không có test SQL database được xác nhận: SQL write tests dừng trước kết nối/DML, báo SKIP. Backlog giảng viên chỉ là tài liệu cho bước sau.

Kết quả bàn giao 7A: hoàn thành các luồng đọc/tạo/sửa/xóa mềm/khôi phục và tích hợp Admin UI. 35/35 tests 7A + 57/57 regression đạt; mutation xóa mềm 29/35 phát hiện 6 lỗi rồi khôi phục/kiểm tra lại. Native read-only SQL: 115 SELECT, 10 hồ sơ, 18 đăng ký, 8 kết quả; 0 tracking/blocked. Restore/build 0 warning/error, model validation/audit đạt. SQL write SKIP trước kết nối do chưa có confirmed target; browser NOT VERIFIED do host không khả dụng. Báo cáo `docs/reports/features/student-management-7a.md`, backlog `docs/requirements/lecturer-feedback-backlog.md`; dừng 7A, không triển khai góp ý mới.

## Bước 7B — Rà soát và đặc tả (lịch sử trước duyệt)

Đã đọc yêu cầu Faculty Management, hiện trạng 7A và Faculty/Course/Identity/DDL. Đặc tả tại `docs/specifications/faculty-management-7b-spec.md`, báo cáo trạng thái `docs/reports/features/faculty-management-7b.md`. Nội dung đề xuất phân biệt Title với mô hình học vị chưa có, linking theo role Faculty và gate Delete khi còn Course chưa xóa đang được gán.

Chỉ thay tài liệu trong lượt này; theo spec-driven-development và yêu cầu người dùng, dừng sau lưu spec chờ duyệt. Chưa lập implementation plan chi tiết, chưa viết code/khởi chạy build/tests hoặc kết nối SQL. Chưa có confirmed SQL write target, không tự tạo/clone/schema/seed/ghi SIMSDb. Các việc 7A chưa xác minh vẫn được giữ nguyên trạng thái lịch sử.

## UI/UX Foundation — Phạm vi riêng đã được yêu cầu

7A có code; 7B vẫn chỉ là spec chờ duyệt. Người dùng yêu cầu nâng cấp presentation hiện có, giữ backend/Identity/role/business/database. Đã xác nhận dùng thương hiệu SIMS hiện tại. Thực hiện Login/public shell → shared layout/tokens/components → hierarchy ba Dashboard/Student screens → regression/build/browser nếu khả dụng → báo cáo `docs/reports/ui/ui-ux-foundation.md`. Không mở CRUD Faculty trong công việc UI.

Không thêm spec gate cho các thay đổi presentation đã được yêu cầu rõ. Bảo vệ hash toàn bộ production C#/project/config/SQL, dùng fixtures test tách biệt trong RAM cho HTTP Login/Logout/regression; không login thử hoặc ghi SIMSDb. Product truth ở docs/requirements/PRODUCT.md, surface contract ở `.impeccable/surfaces/ui-foundation.md`.

Kết quả: Login/public shell bỏ scaffold UI; shared assets/layout/nav và hierarchy ba Dashboard/Student screens đã hoàn thiện. UI tests RED 0/7 → GREEN 7/7, regression 57/57 + 35/35; Kestrel GET smoke 12/12, đã dừng test server. Build mặc định gặp DLL khóa bởi VS, isolated restore/build 0 warning/error. Review source đã sửa sidebar width/focus specificity, verdict ship cho source; browser NOT VERIFIED. Báo cáo `docs/reports/ui/ui-ux-foundation.md`, design record trong docs/design/DESIGN.md/sidecar; 7B vẫn chưa duyệt/triển khai. Dừng UI Foundation.

## 7B — Triển khai sau phê duyệt

Người dùng duyệt spec và yêu cầu tự hoàn thành nội bộ. Thực hiện tuần tự: tests quyền/routes → Faculty query/use cases → Create/Edit/Identity → Delete/Restore với kiểm tra assignment cùng transaction Serializable → Razor/shared management components/nav → negative tests/native SELECT/regression/build/review/tài liệu. Không tạo lại spec hay dừng duyệt plan.

Faculty có service/ports riêng; shared pager/options/layout/error/lookup UI được tách khỏi tên Student. Transaction factory nằm trong Persistence, production dùng SQL Serializable; tests thay riêng boundary transaction bằng fake được ghi rõ, không giả là SQL locking test. Giữ schema và mọi Course/assignment/học vụ. Chưa có database test riêng được xác nhận: không test ghi SIMSDb, native SQL write/locking sẽ ghi SKIP/NOT VERIFIED.

Kết quả bàn giao 7B: service/store/MVC/views và shared components/nav hoàn chỉnh. Faculty 38/38 + regression 99/99 .NET checks; Node 3/3. Mutation đảo gate làm 4 tests lỗi, khôi phục và 38/38; build solution/test 0 warning/error, model/audit đạt. SQL read Faculty 100 SELECT (3 profiles/5 courses/3 departments), Student regression 115 SELECT; guard/tracking 0. Native SQL write/locking/rollback NOT RUN vì chưa có safe test target; browser NOT VERIFIED vì host không khả dụng. Báo cáo docs/reports/features/faculty-management-7b.md; dừng 7B, không thay schema hoặc ghi thử SIMSDb.

## 7C–7E — Phase 0, rà soát và đề xuất phạm vi

Yêu cầu mới gộp quản lý khoa, môn, phân công hiện tại và hai portal. Đã đối chiếu AGENTS/README/docs/tasks/SRS/SDD/database docs/DDL và source 7A/7B; tạo `docs/specifications/CAPABILITY-MAP-academic-management-7c-7e.md` với năm module id: department-management → course-management → teaching-assignment → faculty-course-roster → student-course-info. UI và verification gắn với từng module; không tạo module trang giả hoặc CourseSection.

Đây là **ghi nhận trạng thái Phase 0, chưa phải implementation plan**. Theo spec-driven-development, người dùng phải duyệt ranh giới/phụ thuộc/thứ tự trước module specs; chưa tạo đặc tả module, chưa chia tasks code, chưa viết/chạy source/tests hoặc SQL. Báo cáo `docs/reports/features/academic-management-7c-7e.md` ghi NOT RUN rõ ràng; backlog cập nhật các phần được yêu cầu và giới hạn CourseSection/history. Giữ cổng test SQL riêng trước write tests, không Migration/Seed/schema/ghi SIMSDb. Chờ duyệt bản đồ để sang đặc tả; chưa đánh dấu mục tiêu 7C–7E hoàn thành.

## 7C–7E — Triển khai trọn gói đã được phê duyệt

Người dùng duyệt bản đồ và chỉ định tự thiết kế/code/build/tests tuần tự, không dừng duyệt từng module. AGENTS không bắt buộc cổng đặc tả khác. Thực hiện Department read → Department mutations → Course/graph → Assignment → scoped portals → shared navigation/UI → negative/security/concurrency/preservation tests → native SELECT/model/audit/regression/build/report. Chỉ dùng RAM fixtures cho writes; chưa có safe SQL write target, không ghi SIMSDb. Policy nghiệp vụ và giới hạn ghi trong báo cáo, không tái khởi động quy trình spec approval.

Bàn giao 7C–7E: đủ năm module với Application/EF/MVC/Razor/validation/nav. 55/55 tests mới + 137 regression .NET và 6 Node checks đạt; native SQL 433 SELECT trên dữ liệu thật, không write/tracking. Build 0 warning/error, model/audit đạt. Review phát hiện và sửa profile/khoa race (7A/7B integration), server-only validation, Razor partial lookup và clock-skew token; mutation graph làm 2 tests FAIL rồi khôi phục/GREEN. Native SQL write/rollback/locking chưa kiểm chứng vì thiếu confirmed test DB; browser host unavailable. Chi tiết/file/routes ở docs/reports/features/academic-management-7c-7e.md. Dừng 7C–7E; không schema/seed/migration hoặc CRUD khác.

## Phase 8 — Đã ủy quyền triển khai trọn gói

Người dùng xác nhận GradePolicy phát triển 0–10, tối đa 2 chữ số thập phân, không làm tròn, pass>=5 và tiên quyết hoàn thành ở kỳ trước. GPA/CPA giữ read-only. Semester.IsActive và chưa xóa cho register/cancel/Faculty grade; cancel chỉ chưa có Grade. Thực hiện Enrollment/Grade với audit và concurrency → Account provisioning/setup password → CSV preview/confirm/import/export → UI/nav → security/regression/native read/build/report. Không tạo CourseSection/schema/migration/seed, không write tests SIMSDb; RAM synthetic tests riêng, native writes cần approved target. Không dừng duyệt từng module.

Bàn giao Phase 8: đủ Enrollment/Grade/Account/CSV và navigation/UI. GradePolicy phát triển được người dùng xác nhận, chỉ validation mới; GPA/CPA không tính. 240/240 .NET và 10 Node checks đạt; restore/build/model/audit và native SELECT-only đạt. Test Identity/first-password/login/logout dùng tài khoản tổng hợp EF InMemory; không ghi SIMSDb. Chưa có confirmed SQL write target và browser host unavailable; không công bố SQL write/live login/browser PASS. File/routes/chính sách/giới hạn liệt kê trong docs/reports/features/phase-8-academic-workflows.md. Dừng sau Phase 8.

## Public UI & Auth Refresh

Thực hiện theo yêu cầu nâng UI hiện có: kiểm tra source/trạng thái Phase 8 → test contract public/auth entry → shared public header/footer và homepage hero/facts/roles/features/how-it-works → Login/auth layouts/support GET pages và setup states → responsive/motion/accessibility → build/HTTP/security/regression/visual nếu browser hỗ trợ → docs/reports/ui/public-ui-auth-refresh.md và dừng. Giữ backend/Identity/role và database. Người dùng xác nhận chưa có kênh hỗ trợ cụ thể, chỉ hướng dẫn liên hệ quản trị viên; không tạo email/form gửi giả, public registration hoặc reset tự động. Quick stats là phạm vi nền tảng, không phải số liệu vận hành công khai.

Public UI & Auth Refresh hoàn tất: homepage có hero/facts/roles/features/how-it-works/footer; auth shell và hướng dẫn GET dùng chung components. 248/248 .NET + 15 Node + 35/35 Chrome checks đạt, build/restore/audit đạt. Đã sửa missing/same-page setup-link states và validation summary phù hợp CSP; không đổi backend hoặc SQL. Browser host CUA không có, dùng Chrome headless riêng/GET-only và đã dừng helpers. Báo cáo/file/screenshot/giới hạn ở docs/reports/ui/public-ui-auth-refresh.md. Không chuyển sang chức năng khác.
