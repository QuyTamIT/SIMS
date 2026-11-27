---
version: 1
slug: "frontend-sims-web-views-account-login-cshtml"
primary_target: "Frontend/SIMS.Web/Views/Account/Login.cshtml"
related_targets: ["Frontend/SIMS.Web/wwwroot/css/features/login.css","Frontend/SIMS.Web/Views/Shared/Account/_LoginVisual.cshtml","Frontend/SIMS.Web/Views/Shared/Layouts/_AuthLayout.cshtml","Frontend/SIMS.Web/wwwroot/js/site.js"]
---

# SIMS Login

Mode: Operate. Surface: đăng nhập cho Student, Faculty và Administrator trên laptop, tablet và điện thoại, trong Light/Dark/System. Nguồn sản phẩm: docs/requirements/PRODUCT.md. Nguồn hệ thống: docs/design/DESIGN.md; ngoại lệ chiều sâu và chuyển động chỉ áp dụng Login.

Thesis: một hồ sơ học vụ mở ra kết nối con người, môn học và kết quả. First viewport đã triển khai: từ 992px, hai nửa bằng nhau trong khung tối đa 74rem; bên trái là SVG quyển sách hình học cùng biểu tượng con người, mũ tốt nghiệp và thành tích, bên phải là form thật tối đa 24rem. Dưới 992px, ẩn toàn bộ vùng minh họa và dùng form một cột tối đa 34rem. Giữ thứ tự đọc và một H1.

Form: Email/Password với label và validation rõ, autocomplete phù hợp; toggle mắt có nhãn Hiện/Ẩn, ARIA và SVG được bảo toàn khi đổi nhãn. Nút Đăng nhập là primary action duy nhất, có trạng thái đang xác thực. Giữ POST/antiforgery/ReturnUrl và hành vi xác thực server hiện có. Quên mật khẩu, hướng dẫn truy cập và thiết lập tài khoản xuất hiện mỗi đích một lần; không có public registration hoặc hứa gửi email reset tự động.

Vật liệu: Inter tự host, Lucide local, blue/neutral và radius 12px của hệ thống. Vùng minh họa dùng neutral pha tint và radial blue glow giới hạn; khung có border và shadow mềm có độ lệch. Tiêu đề form 32px/28px mobile; tiêu đề minh họa 44px/36px desktop hẹp; controls/nội dung 14px, hướng dẫn 12px. Một logo về Homepage và một select theme chung ở header; footer tối giản có một link thông tin/quyền truy cập. Không thêm palette, React, CDN hay thư viện JavaScript; tài sản minh họa bằng SVG/CSS.

Motion: xuất hiện một lần trong 240–360ms, kết thúc cả chuỗi trong 400ms; fill mode both để giữ trạng thái hiển thị cuối. Chữ giới thiệu chỉ dịch chuyển và quyển sách chỉ transform, luôn giữ opacity 1; các node trang trí không animate. Các nhóm form fade và dịch chuyển theo stagger; riêng nút submit chỉ animate opacity, để transform của trạng thái nhấn tiếp tục hoạt động. Tương tác 150–180ms. Reduced motion bỏ toàn bộ animation và transition trên Login. Theme tiếp tục dùng sims.appearance và cơ chế Light/Dark/System chung.

Ranh giới: hướng split và ngôn ngữ trực quan này đã được người dùng chỉ định; áp dụng trực tiếp trong thế giới SIMS hiện có. Không mở rộng ngoại lệ Login sang Homepage, auth support hay Dashboard; không thay backend, Identity, quyền, database hoặc nghiệp vụ. Chỉ điều chỉnh shared password toggle để giữ child SVG/nhãn.

Kiểm chứng: bằng chứng và giới hạn của lượt này nằm trong docs/reports/ui/login-modern-saas.md. Không suy diễn browser PASS từ build hoặc từ báo cáo theme lịch sử; các fixtures dùng host InMemory có guard, không xác nhận production SQL sign-in.
