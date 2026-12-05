# SIMS · Lối học

![Logo chính, logo ngang trên nền tối, bảng màu và favicon](../../Frontend/SIMS.Web/wwwroot/images/branding/overview.png)

## 1. Ý tưởng và cấu trúc logo

Hai khối đối xứng qua tâm chừa một cầu thang đi lên; khoảng trống xuyên suốt biểu tượng gợi hành trình học tập qua từng học kỳ. Chữ **SIMS** được dựng hoàn toàn bằng đường vector độc lập (không dùng font sống): hai đầu chữ S có nấc vuông nhỏ, chữ I có thanh ngang ở hai đầu và lòng chữ M có đáy phẳng.

## 2. Phiên bản và kích thước tối thiểu

| Vị trí | Tệp | Kích thước tối thiểu (Màn hình / In ấn) |
| --- | --- | --- |
| Bìa tài liệu, bố cục dọc (stacked) | [Logo chính](../../Frontend/SIMS.Web/wwwroot/images/branding/primary.svg) | Từ `96 px` chiều rộng / `25 mm` |
| Dải tiêu đề, bố cục ngang (horizontal) | [Logo ngang](../../Frontend/SIMS.Web/wwwroot/images/branding/horizontal.svg) | Từ `104 px` chiều rộng / `25 mm` |
| Trang chủ, Auth/Login và Sidebar 3 vai trò | [Biểu tượng](../../Frontend/SIMS.Web/wwwroot/images/branding/symbol.svg) và [chữ SIMS](../../Frontend/SIMS.Web/wwwroot/images/branding/wordmark.svg) | Biểu tượng từ `24 px` (`32–40 px` trong UI); bộ chữ `52 px` mặc định |
| Tab trình duyệt và icon ứng dụng | [Favicon SVG](../../Frontend/SIMS.Web/wwwroot/images/sims-mark.svg) và [ICO](../../Frontend/SIMS.Web/wwwroot/favicon.ico) | Vẽ riêng theo lưới `16 px` / `6 mm`; ICO gồm `16, 32, 48, 64 px` |

Bốn bố cục trong [thư mục nhận diện](../../Frontend/SIMS.Web/wwwroot/images/branding/) có đủ tệp vector `.svg` tự chứa và `.png` nền trong suốt. Tên cơ sở dùng cho nền sáng; hậu tố `-dark` cho nền tối ([logo ngang trên nền tối](../../Frontend/SIMS.Web/wwwroot/images/branding/horizontal-dark.svg)); `-black` và `-white` cho bản một màu.

## 3. Khoảng trống an toàn (Clear space)

- Biểu tượng gốc dựng trên lưới `64 × 64`, hai góc ngoài bo bán kính `16` và nhịp bậc `b = 9` đơn vị (`9/64` chiều cao biểu tượng).
- Giữ khoảng trống an toàn tối thiểu **`1 × b`** (một nhịp bậc) ở cả bốn phía quanh biểu tượng hoặc cụm logo ghép sẵn; vùng trống luôn co giãn theo tỷ lệ logo, không dùng khoảng cách cố định.

## 4. Bảng màu và nền sử dụng

| Tên màu | HEX | RGB | CMYK (tham khảo) | Cách dùng |
| --- | --- | --- | --- | --- |
| **Forest Green** | `#012B1D` | `1, 43, 29` | `98, 0, 33, 83` | Toàn bộ logo trên nền sáng và nền ô favicon |
| **Emerald Green** | `#01B36C` | `1, 179, 108` | `99, 0, 40, 30` | Khối bậc dưới trên nền tối và nền favicon |
| **Accent Orange** | `#FF6A1F` | `255, 106, 31` | `0, 58, 88, 0` | Điểm nhấn phụ trong tài liệu nhận diện |
| **White / Black** | `#FFFFFF` / `#000000` | `255, 255, 255` / `0, 0, 0` | `0, 0, 0, 0` / `0, 0, 0, 100` | Bản đảo màu, in một màu, khắc/thêu |

- **Nền được phép dùng:**
  - Bản màu đầy đủ (`#012B1D`) trên nền trắng/sáng (`#FFFFFF`, `#F5F6F5`, `#E9EBE9`).
  - Bản `-dark` (`#FFFFFF` + `#01B36C`) trên nền tối (`#012B1D`, `#101713`, `#18211B`).
  - Bản `-white` trên nền màu đậm hoặc vùng ảnh tối dịu; bản `-black` trên nền sáng một màu.
  - Khi cần in offset hoặc Pantone chính xác, kiểm tra quy đổi CMYK/Pantone trực tiếp với nhà in trước khi xuất bản.

## 5. Typography liên quan

- Giao diện web dùng `Plus Jakarta Sans` (tự host từ `Frontend/SIMS.Web/wwwroot/fonts/PlusJakartaSans-Variable.ttf`, fallback `system-ui, sans-serif`); bảng tổng quan thương hiệu dùng `Inter` (`InterVariable.woff2`).
- Chữ `SIMS` trong bộ logo đã được dựng thành đường vector (`path`), không phụ thuộc font hệ thống.

## 6. Những điều không làm (Don'ts)

- Không kéo dãn, bóp méo, xoay nghiêng hoặc làm biến dạng góc bo và bậc vuông của biểu tượng.
- Không đổi màu ngoài bảng màu chuẩn, không đặt bản `#012B1D` trực tiếp lên nền tối, và không dùng cầu thang làm nền đục thay cho khoảng âm xuyên nền.
- Không thêm bóng đổ, viền ngoài, gradient hoặc hiệu ứng nổi.
- Không thay đổi tỷ lệ kích thước hay khoảng cách giữa biểu tượng và chữ `SIMS` trong các cụm khóa (`primary`, `horizontal`).
- Không gõ lại chữ `SIMS` bằng font thông thường để thay thế tệp vector wordmark.

## 7. Đối chiếu nhận diện & lưu ý bản quyền

- Hai khối tách rời và đường bậc thang xuyên hình là dấu hiệu nhận biết riêng của SIMS. Khi đối chiếu trong nhóm giáo dục (Canvas, Moodle, Khan Academy và bộ mẫu tham khảo của `logo-design-skill`), các dấu hiệu phổ biến là vòng tròn, mũ học vụ và mầm cây, và hơn 43% dùng màu xanh dương; tổ hợp xanh rừng + bậc thang âm giúp SIMS tách biệt rõ trên kệ nhận diện.
- **Lưu ý pháp lý & quản lý tệp gốc:** Kiểm tra đối chiếu kỹ thuật chỉ xác nhận tính độc lập trong phạm vi thư viện tham khảo, không thay thế tra cứu nhãn hiệu pháp lý chính thức trước khi công bố rộng rãi. Toàn bộ tệp gốc nằm tại `Frontend/SIMS.Web/wwwroot/images/branding/`, `Frontend/SIMS.Web/wwwroot/images/sims-mark.svg` và `Frontend/SIMS.Web/wwwroot/favicon.ico`.
