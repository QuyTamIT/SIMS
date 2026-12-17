---
name: SIMS
description: "Design system dùng chung cho toàn bộ SIMS — ASP.NET Core MVC 8, Razor, Bootstrap 5."
font: Plus Jakarta Sans
radius: "12px"
spacing-unit: "8px"
motion-duration: "200ms"
primary: "#045D3A"
---

# SIMS Design System (Premium UI/UX Overhaul)

Quy chuẩn áp dụng đồng bộ toàn bộ hệ thống SIMS: Homepage, Login/auth, Student, Faculty và Administrator. Đây là nguồn quyết định trực quan duy nhất; loại bỏ mọi nhận diện phân mảnh. Triển khai hoàn toàn bằng Razor, Bootstrap 5, CSS Tokens và Vanilla JavaScript hiện có, không thêm React hoặc external CDN. Xem quy chuẩn nhận diện logo và bảng màu thương hiệu tại [SIMS · Lối học](loi-hoc.md).

## 1. Mục tiêu và Phân cấp Trực quan

- **Mục tiêu:** Cung cấp trải nghiệm quản lý học vụ hiện đại, trang nhã, tin cậy và tập trung tối đa vào hiệu suất công việc trên mọi kích thước màn hình (Desktop 1440px, Tablet 768px, Mobile 320px).
- **Phân cấp:**
  - Mỗi trang sở hữu đúng một thẻ `<h1>` ở vùng nội dung chính.
  - Header (Topbar) gọn gàng: breadcrumbs bên trái; công cụ tìm kiếm ngữ cảnh, phím tắt nhanh học vụ, thông báo việc cần xử lý và avatar kích hoạt tài khoản bên phải.
  - Sidebar: thương hiệu SIMS, chỉ mục điều hướng rõ ràng theo vai trò, chân sidebar chứa khối danh tính người dùng tích hợp menu tùy chọn.
  - Dashboard: sử dụng số liệu và thống kê thực từ các query hiện có, tuyệt đối không tạo biểu đồ giả hoặc số liệu mẫu.
  - Bảng dữ liệu: hỗ trợ cuộn ngang độc lập với vùng focus bàn phím rõ ràng, tiêu đề cột căn chỉnh chuẩn, số liệu dùng font tabular nums.

## 2. Hệ Thống Design Tokens (Forest Green & Plus Jakarta Sans)

Nguồn thực thi: [tokens.css](../../Frontend/SIMS.Web/wwwroot/css/core/tokens.css).

| Vai trò | Giá trị quy chuẩn |
| --- | --- |
| **Typography** | Plus Jakarta Sans variable tự host (`PlusJakartaSans-Variable.ttf`); fallback `system-ui, sans-serif`; `font-display: swap` |
| **Font Weight** | 400 (Nội dung), 500 (Labels / Controls), 600 (Tiêu đề / Buttons / Trạng thái chọn), 700 (Metrics) |
| **Font Size** | 12px (Ghi chú / badges), 14px (Controls / nội dung bảng), 16px (Panel headings / nav), 20px (Section headings), 28px (Page heading `h1`), 32px (Metrics) |
| **Radius** | 12px (`0.75rem`) cho controls, buttons, cards, menus, badges; 20px (`1.25rem`) cho major panels |
| **Spacing** | Bội số 8px (`0.5rem`): 8px, 16px, 24px, 32px, 40px, 48px |
| **Iconography** | Lucide SVG sprite tự host (`/images/lucide.svg`); 24×24, stroke 2; topbar/menu 20px, icon phụ 16px |
| **Controls** | Chiều cao 40px (`2.5rem`) trên desktop, tối thiểu 48px (`3rem`) trên mobile; padding 8px 16px |
| **Motion** | 200ms `cubic-bezier(.22, 1, .36, 1)`; hỗ trợ triệt để `prefers-reduced-motion: reduce` (tắt toàn bộ animation/transition) |
| **Focus Ring** | Outline 2px với offset 3px (`box-shadow: var(--sims-focus-ring)`) |

### Bảng Màu Forest Green, Emerald & Vivid Orange (Light / Dark Semantic Roles)

| Semantic Role | Token Variable | Light Mode | Dark Mode | Mô tả sử dụng |
| --- | --- | --- | --- | --- |
| **Page BG** | `--sims-bg` | `#EAECE9` | `#04100B` | Nền toàn trang, khoảng đệm workspace |
| **Panel** | `--sims-panel` | `#F4F6F4` | `#081912` | Nền Topbar, Sidebar, bộ lọc |
| **Surface** | `--sims-surface` | `#FDFDFC` | `#0D2119` | Nền card, modal, bảng dữ liệu, popover |
| **Text** | `--sims-text` | `#0B1D15` | `#ECF4EF` | Màu chữ chính, độ tương phản cao |
| **Muted** | `--sims-muted` | `#53645B` | `#93A99D` | Màu chữ phụ, chú thích, nhãn |
| **Border** | `--sims-border` | `#D9E1DC` | `#1D3A2D` | Viền ngăn cách card, bảng, menu |
| **Hover** | `--sims-hover` | `#EBF0EC` | `#132C22` | Trạng thái hover dòng bảng, item menu |
| **Input Border** | `--sims-input-border` | `#76887E` | `#3A5E4E` | Viền input, select, textarea |
| **Primary / Link** | `--sims-primary` | `#045D3A` (`--g-700`) | `#22C984` | Link, biểu tượng nhấn mạnh, tiêu đề nổi bật |
| **Action** | `--sims-action` | `#03422B` | `#055A39` | Nền nút chính (Primary CTA, kết hợp `--sims-action-bg`) |
| **Action Hover** | `--sims-action-hover`| `#044F34` | `#066942` | Hover nút chính (`--sims-action-bg-hover`) |
| **Action Text** | `--sims-action-text` | `#F7FBF9` | `#F4FAF7` | Màu chữ tương phản cao trên nút chính |
| **Tint / Soft** | `--sims-tint` | `#E2F1EA` (`--g-50`) | `#0D3323` | Nền badge, item active, hover subtle |
| **Warm Accent** | `--sims-accent-warm` | `#FF6A1F` | `#FF6A1F` | Edge-light logo Lối học, active indicator, điểm nhấn ấm |
| **Danger** | `--sims-danger` | `#C23B3B` (bg `#FCECEC`)| `#FF9F9A` (bg `#361E1E`)| Nút xóa, trạng thái lỗi, hủy đăng ký |
| **Warning** | `--sims-warning` | `#B84408` (bg `#FDF2EC`)| `#FF8747` (bg `#24160F`)| Cảnh báo điều kiện, trạng thái chờ |
| **Success** | `--sims-success` | `#045D3A` (bg `#E2F1EA`)| `#22C984` (bg `#0D3323`)| Hoàn tất tác vụ, trạng thái hợp lệ |

## 3. Thành Phần Giao Diện (Components)

### 3.1 Nút bấm & Tác vụ (Buttons - Ngôn ngữ shadcn & Chiều sâu điện ảnh)
- **Primary (`.btn-primary`):** Gradient Forest-Emerald sâu (`--sims-action-bg`), viền sắc nét (`--sims-action-border`), chữ sáng (`--sims-action-text`), viền sáng mảnh phía trên và bóng đổ có sắc ấm tiết chế (`--sims-action-shadow`) — không dùng viền neon, không gạch chân cam dưới nút.
- **Secondary / Outline (`.btn-outline-secondary`):** Nền surface, viền border trung tính. Dành cho các thao tác phụ (Quay lại, Hủy, Xem danh sách).
- **Ghost (`.btn-ghost`):** Nền trong suốt, hover hiện nền `--sims-hover`. Dành cho icon actions trong bảng hoặc topbar search.
- **Danger (`.btn-danger`, `.btn-outline-danger`):** Dành cho các hành động xóa mềm hoặc hủy đăng ký học phần.
- **Loading State:** Khi form gửi dữ liệu (`form[aria-busy="true"]`), nút submit tự động hiển thị vòng xoay spinner CSS và vô hiệu hóa click để tránh duplicate POST.

### 3.2 Header & Thanh điều hướng Topbar
- **Breadcrumbs:** Hiển thị vị trí phân cấp từ Workspace gốc đến trang hiện tại, có icon chevron ngăn cách.
- **Context Search (`[data-context-search]`):** Tự động phát hiện ô tìm kiếm trong trang (input `type="search"`), hiển thị phím tắt `/` để focus ngay tức thì.
- **Thao tác học vụ nhanh:** Nút tắt trực tiếp theo vai trò:
  - Administrator: Phân công giảng dạy (`/Admin/Courses/Assignments`).
  - Faculty: Nhập điểm theo danh sách (`/Faculty/Grades/Batch`).
  - Student: Đăng ký môn học (`/Student/Registration`).
- **Việc cần chú ý:** Biểu tượng chuông/cảnh báo dẫn về hàng đợi công việc thật (`/WorkQueue/{Role}`).
- **Avatar kích hoạt tài khoản:** Nút tròn hiển thị chữ viết tắt của người dùng ở góc phải Topbar, cho phép mở nhanh menu tài khoản.

### 3.3 Menu Tài khoản Đa neo & Khối Danh tính Sidebar (Sidebar & Account Card)
- **Sidebar Navigation (`.dashboard-nav`):**
  - Trạng thái Hover: mượt mà với nền `--sims-hover`, text sáng `--sims-text` và icon pop `--sims-primary`.
  - Trạng thái Active: sử dụng `--sims-nav-active-bg` (nền rừng sâu kết hợp ánh ấm nhẹ bên trái), chữ `--sims-nav-active-text`, viền mảnh `--sims-nav-active-border`, kèm vạch nhấn `#FF6A1F` rộng `2.5px` ở mép phải để hài hòa với hiệu ứng đèn lồng ở mép trái.
- **Account Identity Card (`.sims-account-identity`):**
  - Chiều cao cân đối 68px (`min-height: 4.25rem`), avatar 40px viền tròn 2 lớp.
  - Role Capsule Badge độc lập cho 3 nhóm người dùng:
    - **Administrator:** Tông cam ấm thương hiệu (`--sims-accent-warm-*`: Light `#FDF2EC` / `#B84408`, Dark `#24160F` / `#FF8747`).
    - **Faculty:** Tông ngọc bích/xanh rừng học thuật (Light `--sims-tint` `#E2F1EA` / `#045D3A`, Dark `#0D3323` / `#22C984`).
    - **Student:** Tông xanh lam/cobalt năng động (Light `#E6F0FA` / `#19548A`, Dark `#102436` / `#7EB8EB`).
- **Account Popover (`#account-menu`):**
  - Kích hoạt đa neo từ avatar Topbar hoặc Account Card Sidebar qua Popover API.
  - Bóng mờ đa lớp mềm mại (`--sims-menu-shadow`), hiệu ứng hiển thị 200ms, bộ chọn giao diện thời gian thực (Light / Dark / System), liên kết hồ sơ/cài đặt và form đăng xuất an toàn chống CSRF.

### 3.4 Trang Hồ sơ cá nhân (Profile Page)
- Áp dụng cấu trúc thống nhất cho Administrator, Faculty và Student qua `_ProfileContent.cshtml`.
- Hero panel với avatar chữ viết tắt, huy hiệu vai trò, trạng thái bảo mật đăng nhập.
- Khối thông tin tài khoản (Họ tên, Email, Vai trò, Ảnh đại diện).
- Khối thông tin học vụ theo vai trò (Mã số, Khoa, Ngày tham gia, Học vị/chức danh).
- **Quy định về Avatar:** Hiện tại hệ thống chưa tích hợp kho lưu trữ tệp (storage service) cho avatar, do đó ảnh đại diện được hiển thị từ chữ cái viết tắt tên người dùng (Initials avatar). Tuyệt đối không tạo form tải ảnh giả khi backend chưa sẵn sàng.

### 3.5 Thông báo & Hộp thoại xác nhận (Toast & Confirm Dialog)
- **Toast Notifications (`.sims-toast-region`):** Hiển thị ở góc dưới bên phải màn hình cho các thông báo kết quả thao tác (`success`, `error`, `warning`, `info`) từ `TempData`.
- **Hộp thoại xác nhận (`#sims-confirm`):** Sử dụng thẻ `<dialog>` tiêu chuẩn của trình duyệt với backdrop làm mờ màn hình (`--sims-scrim`).
  - Tự động bẫy tiêu điểm (focus trap) bên trong hộp thoại khi mở.
  - Phím Escape hoặc nút "Quay lại" sẽ đóng modal mà không gửi request POST.
  - Nút "Xác nhận" gửi form tương ứng và kích hoạt trạng thái loading.
  - Tích hợp cho các thao tác: Xóa mềm sinh viên/giảng viên/môn học, Hủy đăng ký học phần, Lưu điểm danh sách, Kích hoạt/Vô hiệu hóa tài khoản, Cấp liên kết thiết lập mật khẩu.

### 3.6 Không gian Giảng dạy & Sổ điểm Tương tác (Faculty Workspace & Gradebook)
- **Teaching Workspace (`/Faculty/Dashboard`):**
  - KPI Metrics Grid 4 thẻ: Môn phụ trách, Sinh viên giảng dạy, Lượt đăng ký, và Số đăng ký chờ nhập điểm (nổi bật cảnh báo khi > 0).
  - Hàng đợi ưu tiên nhập điểm (Grading Work Queue): Dữ liệu thực từ các học phần đang hoạt động có đăng ký chờ điểm, sắp xếp giảm dần theo số lượng sinh viên chờ đánh giá, liên kết trực tiếp vào giao diện nhập điểm nhanh.
  - Thẻ môn học giảng dạy (Teaching Cards): Mã môn, tên môn, khoa, số tín chỉ, thống kê sinh viên, thanh tiến độ nhập điểm Forest Green (`var(--sims-primary)`) và huy hiệu trạng thái: Hoàn tất (100%), Đang nhập (>0%), Chưa có SV.
  - Tác vụ nhanh: Nhập điểm theo danh sách, Xem môn phụ trách, Đăng ký chờ điểm.
- **Interactive Gradebook Workspace (`/Faculty/Grades`):**
  - Segmented Navigation Tabs: Tab "Nhập điểm" (Sổ điểm học phần) / Tab "Lịch sử điểm" (kết quả đã công nhận) dùng chung một content container duy nhất, hiển thị số lượng sinh viên thời gian thực trên từng tab (`.gradebook-tab-count`), đồng bộ 2 chiều với form lọc.
  - Khắc phục triệt để lỗi giao diện: Xóa bỏ hoàn toàn tình trạng khối nhập điểm bị giới hạn `max-width: 56rem` lệch trái so với phần lịch sử bằng bố cục đối xứng; đồng bộ hoàn hảo trục trái/phải từ Header, Tabs, Filters, Summary bar đến Grade Table (`table-layout: fixed`).
  - Thẻ tóm tắt tiến độ (Summary Cards): Đã có điểm, Chưa có điểm, Tỷ lệ hoàn thành % với thanh tiến độ trực quan.
  - Sổ điểm theo danh sách (Batch Grade Entry): Tự động kích hoạt khi chọn Môn và Học kỳ, cho phép nhập điểm trực tiếp trong bảng cho tối đa 50 sinh viên với phím tắt điều hướng `Enter` / `ArrowUp` / `ArrowDown`, hộp thoại xác nhận `#sims-confirm` trước khi gửi giao dịch.
  - Trạng thái lưu thời gian thực (Real-time Save State & Dirty Tracking): Tự động phát hiện thay đổi so với giá trị ban đầu, gán class `.is-dirty` / `.row-dirty`, chuyển đổi pill trạng thái dòng thành `status-dirty` ("Chưa lưu"), kích hoạt Floating Save Bar chân trang ("Có N điểm chưa lưu" kèm nút Lưu và Hoàn tác).
  - Đánh giá trực tiếp (Live Evaluation Preview): Cập nhật tức thời trạng thái "Đạt" (≥ 5.0) hoặc "Không đạt" (< 5.0) ngay trong khi nhập điểm.
  - Màn hình sửa điểm cá nhân (`/Faculty/Grades/{id}/Edit`): Bố cục cân đối 2 cột tương xứng (Trái: Thông tin sinh viên & Form sửa điểm tuân thủ `GradePolicy`; Phải: Timeline Audit Trail nhật ký thay đổi trong ứng dụng từ `db.AuditLogs`, minh bạch không suy diễn dữ liệu audit giả cho bản ghi ban đầu).

### 3.7 Quản trị Hệ thống & Cổng Thông tin Sinh viên (Admin & Student Dashboards)
- **Administrator System Analytics Center (`/Admin/Dashboard`):**
  - Telemetry KPI Cards 4 khối: Tổng số sinh viên, Giảng viên chuyên trách, Môn học vận hành, và Lượt ghi danh học kỳ đang mở.
  - Biểu đồ phân bổ tài nguyên bộ môn (`.department-chart`): Trực quan hóa cột SVG đa chuỗi (Giảng viên, Môn học, Sinh viên theo từng Khoa/Bộ môn), cột bo góc mượt mà, hỗ trợ cuộn ngang trên màn hình hẹp và bảng dữ liệu trợ năng ẩn/hiện (`.visually-hidden-focusable`).
  - Biểu đồ tiến độ hoàn tất đánh giá (`.grade-donut`): Radial Gauge SVG đồng trục với tỷ lệ % và số liệu lượt ghi danh thực tế của học kỳ hiện hành.
  - Trung tâm điều phối vận hành (`.operational-dispatch-grid`): 4 thẻ quản trị nhanh (Cảnh báo sinh viên chưa có môn, Phân công giảng viên, Quản lý danh mục học phần, Khóa sổ điểm học kỳ).
- **Personal Academic Journey Portal (`/Student/Dashboard`):**
  - Hero Welcome Banner (`.student-hero-banner`): Chào đón cá nhân hóa, Avatar Initials, chip mã sinh viên, huy hiệu chuyên ngành, học kỳ hiện hành và nút tắt đăng ký môn học (`.btn-primary`).
  - Hero GPA / CPA Highlight: Thẻ đo lường kết quả học tập với số lớn tabular, tiến độ tín chỉ tích lũy, số môn đăng ký kỳ này.
  - Bảng tiến độ học phần (`.enrolled-course-table`): Mã môn học, tên môn, giảng viên hướng dẫn, số tín chỉ và semantic status badge (`Đã có điểm` / `Chờ chấm điểm`).
  - Showcase Học lực & Chuẩn đầu ra (`.academic-standing-card`): Thang xếp loại học vụ (Xuất sắc / Giỏi / Khá / Trung bình), thanh tiến độ GPA/CPA Forest Green và ghi chú cam kết tính toàn vẹn dữ liệu học vụ.
  - Luồng tư vấn học vụ cá nhân (`.academic-guidance-feed`): 3 chỉ dẫn hành động theo thời gian thực (Kế hoạch tích lũy tín chỉ, Kiểm tra điều kiện tốt nghiệp, Tra cứu sổ điểm chi tiết).


## 4. Đồng Bộ Giao Diện Light / Dark / System

- Script [theme.js](../../Frontend/SIMS.Web/wwwroot/js/theme.js) chạy đồng bộ ngay trong `<head>` trước khi trình duyệt render trang, tránh hiện tượng nháy giao diện (FOUC).
- Lưu cấu hình vào `localStorage` với key `sims.appearance`.
- Tự động theo dõi thay đổi giao diện từ hệ điều hành qua `prefers-color-scheme`.
- Đồng bộ tức thì giữa các tab trình duyệt và giữa các thành phần chọn giao diện trên cùng trang (Account menu, Settings, Public header switcher).
- Đồng bộ màu thanh trạng thái trình duyệt mobile (`<meta name="theme-color">`) với màu nền: `#EAECE9` (Light) và `#04100B` (Dark).

## 5. Bố cục Responsive

- **Desktop (≥ 992px):** Sidebar cố định rộng 256px (`16rem`), content padding 32px (`2rem`), lưới metric 3-4 cột.
- **Tablet (768px – 991px):** Sidebar chuyển thành Bootstrap Offcanvas với nút menu tiện dụng trên Topbar, content padding 24px (`1.5rem`), lưới metric 2 cột.
- **Mobile (< 768px, đặc biệt 320px):**
  - Content padding 16px (`1rem`).
  - Controls, inputs và buttons có chiều cao tối thiểu 48px (`3rem`) thuận tiện chạm cảm ứng.
  - Bảng dữ liệu tự động cho phép cuộn ngang trong vùng bao bọc có tiêu điểm và nhãn trợ năng.
  - Metrics và form filters chuyển thành 1 cột.
  - Breadcrumbs tự động thu gọn để giữ ưu tiên cho thao tác chính.

## 6. Kiểm Chứng & Bằng Chứng Hoàn Thành

- **Build Solution:** Toàn bộ 5 project (Domain, Application, Persistence, Web, AdminPasswordReset) biên dịch thành công 0 warning, 0 error.
- **Chrome Smoke Test:** Kịch bản kiểm thử tự động CDP [smoke.cjs](../../.artifacts/premium-ui/smoke.cjs) chạy qua 12 trang Razor thật ở 3 kích thước màn hình (1440px, 768px, 320px) với cả 3 chế độ Light/Dark/System:
  - 99/99 checks passed (0 failure, 0 error).
  - Xác nhận typography Plus Jakarta Sans tải và hiển thị chính xác.
  - Xác nhận layout không bị tràn màn hình (horizontal overflow: false).
  - Xác nhận Account Popover mở và đóng chuẩn từ cả Header và Sidebar.
  - Xác nhận Toast hiển thị và đóng bình thường.
  - Xác nhận Confirm Dialog mở, bẫy focus, đóng bằng phím Escape không POST, và xác nhận POST đúng 1 lần với loading state.
  - Xác nhận `prefers-reduced-motion` vô hiệu hóa toàn bộ animation.
