# Student UI redesign — 31/10/2026

## Sửa Account Menu và design system — 01/11/2026

- Logo SIMS chỉ dẫn về Dashboard. Avatar/tên/email thật cuối sidebar mở menu hướng lên, cùng chiều rộng trigger, cách 8px. Không đặt account menu ở logo; nav học tập không lặp thao tác tài khoản.
- Native popover top layer không bị overflow sidebar cắt; menu giới hạn chiều cao phía trên trigger và cuộn nội bộ. Activation được tính vị trí đồng bộ sau showPopover. Escape đóng menu trước sidebar và trả focus; hỗ trợ outside click, Tab và ArrowUp/Down.
- Inter variable tự host + license; icon Lucide SVG sprite local + license. Student dùng radius 12px, spacing 8px, blue + neutral, buttons theo ngôn ngữ shadcn, transition 180ms/reduced motion và hai palette đồng bộ. Không CDN hoặc React runtime.
- Settings thêm Light/Dark/System thực, lưu localStorage và đồng bộ với menu. Hai radio groups có tên/ID riêng để không xung đột. Profile vẫn là trang riêng, luồng Identity/Logout/antiforgery và mọi backend/data giữ nguyên.
- docs/design/DESIGN.md thay thế quy chuẩn cũ cho mọi màn hình SIMS xây/sửa về sau; code chỉ áp dụng Student trong lượt này.
- File chính: `_DashboardLayout.cshtml`, `_StudentAccount.cshtml`, `_StudentPortalMenu.cshtml`, `_StudentTopbar.cshtml`, `_StudentAppearance.cshtml`, `_StudentIcon.cshtml`, `_DashboardIcon.cshtml`, `Student/Settings.cshtml`, `student-portal.js`, `student-area.css`, `student-theme.css`, `student-tokens.css`, local font/SVG/license, DESIGN/README/docs/tasks/surface brief.
- Chỉ build sau khi hoàn tất; chưa xác minh runtime/browser/keyboard/font rendering/SQL. Không dùng kết quả lịch sử ở dưới cho source hiện tại.
- Kết quả: lệnh build mặc định trong sandbox bị NU1301; chạy lại ngoài sandbox bị SIMS.Web (36388) khóa DLL (MSB3027/MSB3021). `dotnet build Project_SIMS.sln --artifacts-path .artifacts/student-account-20261101` ngoài sandbox **thành công: 5 project/Web/Razor, 0 warning, 0 error**, 14,46 giây. Không dừng app đang chạy; cần dừng/chạy lại phiên debug để build output mặc định và nạp Razor mới.

## Header, Sidebar & Account Menu — lịch sử 31/10/2026

- Header một hàng breadcrumb từ Student Portal đến trang hiện tại, thêm parent link khi ở trang con; chỉ có CTA đăng ký/link việc cần chú ý theo chức năng thật.
- Menu học tập sidebar dùng cùng icon 20px, padding, spacing, active/hover. Hồ sơ và Cài đặt chuyển vào cùng popover logo; user footer chỉ initials/tên/email, không lặp nút thao tác.
- Popover logo gồm Light/Dark/System, Hồ sơ riêng, Cài đặt, POST Logout/antiforgery. Dùng native `popover=auto` ở top layer, thêm xử lý focus, Escape trước offcanvas, Tab/Arrow keys, vị trí theo viewport và fallback trình duyệt cũ. Cơ sở API: [HTML Standard](https://html.spec.whatwg.org/multipage/popover.html).
- Theme riêng Student lưu localStorage `sims.student.appearance`, theo OS khi chọn System, đồng bộ tab và tải trước first paint; mở rộng màu tối cho nội dung Student đang có. Không sửa backend/Identity/authorization hoặc SIMSDb.
- File lượt này: `_DashboardLayout.cshtml`, `_StudentTopbar.cshtml`, `_StudentNavigation.cshtml`, `_StudentAccount.cshtml`, `_DashboardIcon.cshtml`, `_StudentPortalMenu.cshtml` (mới), `student-area.css`, `student-theme.css` (mới), `student-portal.js` (mới), tài liệu/trạng thái.
- JS syntax check đạt. `dotnet build Project_SIMS.sln` ngoài sandbox **thành công đúng output mặc định: 5 project/Web/Razor, 0 warning, 0 error**, 22,81 giây. Lần chạy trong sandbox bị NU1301 do chặn NuGet; không sửa cấu hình package/chữ ký.
- Chưa chạy app hoặc xác minh browser/runtime/keyboard/visual viewport thực tế. Không chạy test suite dài, SQL hoặc live login; source/build không thay bằng chứng runtime.

## Dashboard và hồ sơ ở lượt trước

- Dashboard gọn: welcome + 4 summary cards, môn học ưu tiên kỳ hoạt động, GPA/CPA đã lưu, việc cần chú ý và shortcut hồ sơ/đăng ký/điểm.
- Sidebar riêng Student: bỏ nhãn nhóm Sinh viên, icon/active/hover, Cài đặt, account area cuối sidebar với initials/tên/email và POST Logout có antiforgery.
- Topbar gọn; CSS chỉ tải cho Student, giữ giao diện Admin/Faculty hiện có. Có breakpoints, offcanvas, vùng bảng cuộn có nhãn/focus và empty/profile states.
- Hồ sơ riêng `/Student/Profile` chỉ đọc; `/Student/Settings` dùng thông tin tài khoản và hướng dẫn mật khẩu/Logout sẵn có. Không thêm chỉnh sửa hồ sơ, avatar upload hoặc cài đặt giả.
- Thêm aggregate Student read-only cho đăng ký/tín chỉ/chưa có điểm ở kỳ hoạt động; giữ ownership/soft delete, không đếm từ preview 20 dòng. Enrollment preview ưu tiên kỳ hoạt động, học kỳ rồi ngày đăng ký.

File chính: `Views/Student/*.cshtml`, `Views/Shared/_Student*.cshtml`, `_DashboardLayout.cshtml`, `_DashboardNavigation.cshtml`, `_DashboardIcon.cshtml`, `wwwroot/css/student-area.css`, `StudentController.cs`, `Models/DashboardShell.cs`, `Models/ManagementUi.cs`, `Application/Dashboards/DashboardData.cs`, `Persistence/Dashboards/DashboardQueries.cs`.

Không schema/migration/seed/dependency mới hoặc thay đổi luồng ghi học vụ. Không chạy app, automated tests, browser, SQL hoặc live login; source review không thay runtime verification.

Build: `dotnet build Project_SIMS.sln` trong sandbox bị chặn NuGet (NU1301); chạy lại ngoài sandbox restore được nhưng output mặc định bị tiến trình `SIMS.Web (41000)` giữ khóa DLL (MSB3027/MSB3021). `dotnet build Project_SIMS.sln --artifacts-path .artifacts/student-ui` ngoài sandbox **thành công, 5 project gồm Web/Razor, 0 warning, 0 error**. Không dừng phiên app đang chạy. Dừng/chạy lại phiên debug trong IDE để build output mặc định và nạp UI mới.
