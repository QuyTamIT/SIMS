# SIMS UI Foundation

Mode: Operate. Phạm vi: Login/public shell, ba Dashboard và Student Management đã có. Không triển khai 7B hoặc thay backend.

Giữ thương hiệu SIMS và thế giới navy/blue đang có; chuẩn hóa thành một workplace nhẹ, rõ, ưu tiên dữ liệu. Không rebrand, ảnh stock, chart giả, hoạt động mẫu hoặc decorative hero trong Dashboard. Login dùng nhận diện SIMS cùng form Email/Password thực; bỏ scaffold navigation.

Hierarchy: Admin → thống kê/quản lý hồ sơ; Faculty → môn phụ trách trước hồ sơ; Student → đăng ký/kết quả học tập, hồ sơ phụ trợ cuối trang. Shared shell giữ Logout/role switch và quyền server hiện có. Student forms vẫn có validation/CSRF/confirmation, menu chưa có vẫn disabled.

Shared tokens: system sans hỗ trợ tiếng Việt, scale rem cố định; primary blue, navy sidebar, neutral cool surfaces, border nhẹ, native controls. Sidebar collapse ở mobile; table chỉ cuộn trong wrapper; form/filter một cột khi hẹp. Focus/contrast, no-store/auth/model state giữ nguyên.

Kiểm tra bounded: build + regression/HTTP presentation contracts, một lượt kiểm tra browser desktop/mobile nếu host hoạt động, tối đa một lượt sửa/xác nhận. Không dùng static HTML test để báo screenshot/keyboard PASS.
