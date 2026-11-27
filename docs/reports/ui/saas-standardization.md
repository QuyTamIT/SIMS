# Chuẩn hóa UI SaaS và cấu trúc SIMS — 01/11/2026

## Thay đổi chính

Toàn bộ Homepage, Login/auth support, Student, Faculty và Administrator dùng Inter/Lucide local, radius 12px, spacing 8px, blue + neutral, buttons primary/outline/ghost và motion tối thiểu. Light/Dark/System hoạt động chung trên toàn website bằng preference trình duyệt; bảo toàn lựa chọn Student cũ khi chưa có key mới.

Một shell dùng chung cho ba role: sidebar gọn, icon/label thẳng hàng, nav cuộn riêng, account footer cố định trong sidebar. Logo chỉ dẫn về dashboard đúng vai trò. Avatar/tên/email mở menu hướng lên trong top layer, cùng chiều rộng trigger và được giới hạn theo viewport. Menu có appearance, Profile, Settings, chuyển không gian khi nhiều role và POST Logout/antiforgery.

Header có breadcrumb và link việc cần chú ý. Các dashboard ưu tiên chỉ số thật và primary action đúng công việc; bỏ các khối liên kết trùng với sidebar. Faculty chuyển hồ sơ ra trang riêng. /Admin/Profile, /Admin/Settings, /Faculty/Profile và /Faculty/Settings chỉ dùng danh tính/queries hiện có và giữ nguyên role authorization. Settings dùng chung nội dung với Student, có theme preference thực và các luồng hỗ trợ mật khẩu/Logout sẵn có.

Homepage rút gọn nội dung, bỏ số đếm trang trí, nút đăng nhập lặp theo role và hiệu ứng nghiêng/di chuyển. Login dùng khung trung tính, labels và validation hiện có. Forms/tables/states/pagination chuẩn hóa cho cả management và portals; table scrolling có label/focus. Không chèn dữ liệu giả.

## Cấu trúc

Controllers gom thành Authentication, Dashboards, Management, Portals, Workflows và Shared; giữ namespace SIMS.Web.Controllers, controller/action names và attribute routes. Views theo controller giữ convention; shared partials gom theo Layouts, Shell, Components, Forms, Public và Account.

CSS chia core/components/layouts/features; JavaScript tách theme/shell/site/features. management-* thay các class Student từng được dùng chung ở Admin/Faculty. Các test harness đọc file JS được cập nhật đường dẫn/class tương ứng; không chạy test suites trong lượt này.

Tài liệu gom architecture/requirements/specifications/guides/reports. [Mục lục](../../README.md) và [cấu trúc chi tiết](../../architecture/project-structure.md) chỉ đến vị trí mới. Tài liệu giảng viên/SQL references giữ nguyên. Các kết quả cũ trong reports là lịch sử.

Các file đã gỡ sau khi xác minh không còn runtime references: _StudentNavigation.cshtml, _StudentIcon.cshtml, _ProfilePanel.cshtml; site.css và _Layout.cshtml.css scaffold; student-tokens.css/student-theme.css; student-portal.js/dashboard.js. Tất cả phần còn dùng được hợp nhất vào shared code trước khi gỡ.

## Phạm vi bảo toàn

Không đổi Domain/Application/Persistence, Program/security/configuration, Identity, business rules, authorization, solution/project references hay dữ liệu. Không Migration/Seed, không app/SQL/reset password. Các GET mới chỉ trình bày thông tin người dùng được phép đọc.

Workspace không có Git repository; snapshot/hash và bản đồ file di chuyển được lưu trong .artifacts/sims-ui để đối chiếu nội bộ.

## Kết quả kiểm tra

- Source review: 99 file được bảo vệ có SHA-256 không đổi; không thiếu đường dẫn partial/layout/assets, 27 Lucide symbols đầy đủ, không có local Markdown link bị hỏng hoặc CSS URL/braces thiếu. Đây là kiểm tra source, không thay browser verification.
- Build ngoài sandbox thành công: đủ 5 project, gồm Web/Razor, 0 warning, 0 error; 5,04 giây. Output riêng vì SIMS.Web (38576) đang chạy.
- Lệnh: dotnet build Project_SIMS.sln --artifacts-path .artifacts/sims-ui/build.
- Lần trong sandbox bị NU1301 vì quyền socket tới NuGet; chạy lại ngoài sandbox đã restore/build thành công, không đổi nguồn hoặc policy NuGet.
- Không chạy tests, website, browser hoặc SQL theo yêu cầu. Build xác minh C#/Razor; chưa xác minh rendering, contrast đo thực tế, focus/keyboard hoặc responsive trên browser.

Phiên Web của người dùng không bị dừng. Cần khởi động lại phiên debug và build output mặc định sau khi đóng phiên cũ để nạp UI mới. Không cần Migration/Seed.
