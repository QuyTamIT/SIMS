# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

- **Administrator (Quản trị viên đào tạo)**: Quản lý toàn diện hồ sơ sinh viên, giảng viên, khoa, môn học; phân công giảng dạy; phê duyệt và quản lý đăng ký học phần, điểm số; quản lý tài khoản và thực hiện xuất/nhập dữ liệu học vụ (Import/Export Excel/CSV).
- **Faculty (Giảng viên)**: Quản lý giảng dạy qua Teaching Workspace, theo dõi tiến độ các môn học được phân công trong học kỳ hoạt động, sử dụng Sổ điểm tương tác (Interactive Gradebook) để nhập điểm theo danh sách (batch) và nhập điểm cá nhân kèm theo dõi lịch sử Audit Trail.
- **Student (Sinh viên)**: Theo dõi tiến độ học tập cá nhân, đăng ký học phần hợp lệ (kiểm tra điều kiện tiên quyết), tra cứu kết quả học tập (GPA/CPA), và quản lý tài khoản cá nhân.

Tất cả giao diện hỗ trợ tiếng Việt hoàn chỉnh trên Desktop (1440px), Tablet (768px) và Mobile (320px).

## Product Purpose

Cung cấp một không gian quản lý học vụ đại học thống nhất, trang nhã, tin cậy và tập trung tối đa vào hiệu suất công việc thực tế của từng vai trò, giúp người dùng tìm đúng thông tin và hoàn thành nhiệm vụ nhanh chóng, chính xác.

## Positioning

Hệ thống quản lý thông tin sinh viên xây dựng trên nền tảng Clean Architecture thuần ASP.NET Core MVC 8, vận hành hoàn toàn trên dữ liệu học vụ thực tế từ cơ sở dữ liệu (không mock số liệu, không biểu đồ giả lập), bảo toàn kiểm soát đồng thời lạc quan (optimistic concurrency versioning) và minh bạch lịch sử thay đổi (Audit Logging).

## Operating Context

- Môi trường quản lý học vụ đại học đa kích thước màn hình: Desktop văn phòng (≥ 1024px), Tablet giảng đường (768px – 991px), và Điện thoại di động (< 768px, đặc biệt 320px).
- Luồng tác vụ trọng tâm: Phân công giảng dạy, Đăng ký học phần, Nhập và công nhận điểm số, Quản trị tài khoản và danh tính Identity, Xuất nhập bảng điểm Excel/CSV.
- Bối cảnh giao diện: Hỗ trợ thời gian thực 3 chế độ hiển thị (Light / Dark / System) với khả năng đồng bộ tức thì trên toàn hệ thống.

## Capabilities and Constraints

### Chức năng xác nhận (Capabilities)
- **Phân quyền vai trò**: Phân quyền máy chủ nghiêm ngặt theo vai trò (Administrator, Faculty, Student).
- **Không gian Dashboard riêng biệt**:
  - Administrator: Chỉ số tổng quan hệ thống, phân bổ sinh viên/giảng viên/môn học theo khoa, liên kết quản trị nhanh.
  - Faculty: Teaching Workspace với 4 thẻ KPI, Hàng đợi ưu tiên nhập điểm (Grading Work Queue), Thẻ môn học giảng dạy (Teaching Cards) kèm thanh tiến độ hoàn thành.
  - Student: Academic Progress Dashboard theo dõi học kỳ hiện hành, tín chỉ tích lũy và kết quả học tập.
- **Sổ điểm Tương tác (Interactive Gradebook)**:
  - Segmented Navigation Tabs: Tab "Nhập điểm" (Sổ điểm học phần) và Tab "Lịch sử điểm" (kết quả đã công nhận) dùng chung một container, căn chỉnh đồng trục hoàn hảo.
  - Chế độ nhập điểm theo danh sách (Batch Grade Entry) cho tối đa 50 sinh viên với phím tắt điều hướng `Enter` / `ArrowUp` / `ArrowDown`.
  - Hộp thoại xác nhận native modal `#sims-confirm` kích hoạt khi lưu bảng điểm hoặc sửa điểm cá nhân.
  - Trang sửa điểm cá nhân bố cục 2 cột cân xứng: Thẻ thông tin sinh viên & Form nhập điểm (cột trái) và Timeline Audit Trail lịch sử thay đổi thực tế từ `db.AuditLogs` (cột phải).
- **Quản lý học vụ toàn diện**: Quản lý Sinh viên, Giảng viên, Khoa, Môn học, Phân công giảng dạy, Đăng ký học phần.
- **Quản trị tài khoản & Danh tính Identity**: Khóa/mở khóa tài khoản, liên kết hồ sơ Identity, cấp token thiết lập mật khẩu một lần, xác minh mật khẩu an toàn.
- **Chuyển giao dữ liệu**: Nhập/xuất dữ liệu định dạng CSV/XLSX có preflight validation và bảo vệ transaction.

### Ràng buộc kỹ thuật & nghiệp vụ (Constraints)
- **Ranh giới kiến trúc**: Giữ nguyên Clean Architecture: Domain không tham chiếu tầng khác; Application chỉ tham chiếu Domain; Persistence tham chiếu Application và Domain; Web là composition root.
- **Bảo toàn nghiệp vụ & dữ liệu**: Tuyệt đối không thay đổi logic nghiệp vụ, Identity, database schema, migration, seed hoặc `GradePolicy` khi thực hiện cải tiến UI/UX.
- **Dữ liệu thực 100%**: Mọi số liệu, tỷ lệ tiến độ và hàng đợi công việc đều tính toán trực tiếp từ truy vấn cơ sở dữ liệu thực, không tạo biểu đồ giả hoặc số liệu mẫu.
- **Quy định về Avatar**: Hệ thống chưa tích hợp kho lưu trữ tệp (storage service) cho avatar, do đó ảnh đại diện hiển thị từ chữ cái viết tắt tên người dùng (Initials avatar); tuyệt đối không tạo form tải ảnh giả.

## Brand Commitments

- **Quy chuẩn Design System bắt buộc (`docs/design/DESIGN.md`)**:
  - **Màu sắc**: Nhận diện **Forest Green** (`--sims-primary: #155a37`, `--sims-tint: #e3f2e9`, `--sims-action: #155a37`), bảng màu ngữ nghĩa Light/Dark đồng bộ chuẩn xác.
  - **Typography**: Phông chữ **Plus Jakarta Sans** variable tự host (`PlusJakartaSans-Variable.ttf`), fallback `system-ui, sans-serif`.
  - **Spacing**: Bội số chuẩn 8px (`0.5rem`): 8px, 16px, 24px, 32px, 40px, 48px.
  - **Bo góc (Radius)**: 12px (`0.75rem`) cho controls, buttons, cards, menus, badges; 16–20px cho major panels.
  - **Iconography**: Bộ biểu tượng Lucide SVG sprite tự host (`/images/lucide.svg`).
  - **Buttons**: Ngôn ngữ thiết kế shadcn, tích hợp trạng thái spinner loading khi submit form để chống gửi đúp (duplicate POST).
  - **Chuyển động (Motion)**: Thời gian chuyển động tối giản 200ms `cubic-bezier(.22, 1, .36, 1)`, tắt toàn bộ animation khi người dùng bật `prefers-reduced-motion: reduce`.
  - **Shell & Navigation**:
    - Header (Topbar): Breadcrumbs phân cấp, Context search (`/`), phím tắt thao tác nhanh theo vai trò, biểu tượng việc cần chú ý dẫn về hàng đợi công việc thật (`/WorkQueue/{Role}`).
    - Menu Tài khoản Đa neo (Dual-Anchor Account Popover): Kích hoạt từ nút avatar trên Header hoặc khối danh tính ở chân Sidebar, chứa bộ chọn giao diện (Light/Dark/System), liên kết Hồ sơ cá nhân, Cài đặt và Đăng xuất an toàn.

## Evidence on Hand

- **Chuẩn hóa SaaS toàn hệ thống (01/11/2026)**: Thống nhất giao diện trên toàn bộ nền tảng, hợp nhất tokens, header, sidebar và account popover.
- **Tái cấu trúc repository (01/11/2026)**: Phân định rõ ràng `Frontend/SIMS.Web`, `Backend/`, `docs/`, `database/references/`, `tools/`.
- **Hoàn thiện Faculty Teaching Workspace & Interactive Gradebook (02/11/2026)**:
  - Khắc phục triệt để lỗi lệch trái 56rem trên giao diện nhập điểm.
  - Xây dựng Sổ điểm tương tác với Segmented Tabs, thanh tiến độ Forest Green, bảng nhập danh sách 50 sinh viên với phím tắt điều hướng `Enter`/`ArrowUp`/`ArrowDown`.
  - Bố cục sửa điểm cá nhân 2 cột cân xứng kèm Timeline Audit Trail từ `db.AuditLogs`.
  - Solution build 0 warning, 0 error cho toàn bộ 5 project.
  - Kestrel smoke test độc lập xác nhận CSS (16KB), JS (3.1KB) và định tuyến xác thực 302 hoạt động chuẩn xác.

## Product Principles

1. **Nghiệp vụ dẫn dắt trải nghiệm**: Thiết kế giao diện phục vụ đúng tác vụ và mục tiêu của từng vai trò, tối ưu hóa quy trình làm việc thường ngày thay vì áp đặt bố cục đồng nhất một cách khiên cưỡng.
2. **Dữ liệu thực, giá trị thực**: Tuyệt đối không dựng số liệu ảo, biểu đồ giả lập; mọi chỉ số, tỷ lệ phần trăm và hàng đợi công việc đều phản ánh chính xác trạng thái thực tế từ backend.
3. **Bảo toàn tính toàn vẹn hệ thống**: Giữ nguyên toàn bộ logic nghiệp vụ, Identity, chính sách chấm điểm và cơ chế concurrency control khi nâng cấp UI/UX.
4. **Nhất quán và trang nhã**: Tôn trọng chặt chẽ Design System (Forest Green, Plus Jakarta Sans, 8px spacing, 12px radius, Light/Dark/System), loại bỏ mọi nhận diện phân mảnh.
5. **Dễ tiếp cận và thích ứng cao (Accessible & Responsive)**: Đảm bảo tương thích hoàn hảo từ desktop lớn đến điện thoại nhỏ (320px), hỗ trợ điều hướng bàn phím đầy đủ và phản hồi trạng thái rõ ràng.

## Accessibility & Inclusion

- Tuân thủ WCAG 2.1 AA về tỷ lệ tương phản màu sắc trên cả chế độ Sáng và Tối (tối thiểu 4.5:1 cho chữ thông thường).
- Tiêu điểm bàn phím rõ ràng với focus ring 2px, offset 3px (`box-shadow: var(--sims-focus-ring)`).
- Phím tắt `Escape` hỗ trợ đóng popover, menu tài khoản và modal confirm, tự động trả lại focus cho nút kích hoạt.
- Bảng dữ liệu tự động cho phép cuộn ngang trong vùng bao bọc có tiêu điểm bàn phím (`tabindex="0"`) và nhãn trợ năng (`aria-label`).
- Không truyền đạt thông tin hoặc trạng thái chỉ bằng màu sắc (luôn đi kèm nhãn văn bản, biểu tượng hoặc huy hiệu trạng thái).
- Hỗ trợ triệt để `prefers-reduced-motion: reduce`.

