# Login Modern SaaS — 01/11/2026

Đã triển khai trực tiếp giao diện Login bằng Razor, CSS và SVG. Phạm vi giữ riêng Login; không redesign Homepage/Dashboard, không đổi Identity, CSRF, Login/Logout, routing hoặc database.

## Giao diện đã triển khai

- Split 50/50 từ 992px: trái là sách SVG hình học kết nối các biểu tượng học vụ, nền tint và ambient glow nhẹ; phải là form thật, rộng tối đa 24rem.
- Inter, Lucide, primary blue/neutral, radius 12px và nhịp spacing 8px giữ nguyên. Chữ giới thiệu 44px/36px; heading form 32px/28px mobile.
- Header riêng chỉ có logo về Homepage và Light/Dark/System. Footer chỉ một hàng thông tin/một link. Bỏ nút Login và các liên kết hỗ trợ bị lặp.
- Password toggle có icon mắt, nhãn Hiện/Ẩn và ARIA; không làm mất SVG khi đổi nhãn. Validation có lỗi inline, trạng thái aria-invalid và summary được focus; nút thật có disabled/loading feedback.
- Intro/book chuyển động hình học 300–360ms ở opacity đầy đủ; form stagger 240ms với tổng chuỗi tối đa 400ms. Hover/focus/press 150–180ms, không có loop trang trí. `prefers-reduced-motion` tắt animation/transition.
- Dưới 992px, thu gọn về form một cột và ẩn minh họa. Input mobile dùng 16px, controls cao tối thiểu 48px.

## File production

| File dưới `Frontend/SIMS.Web/` | Nội dung |
| --- | --- |
| `Views/Account/Login.cshtml` | Cấu trúc form, phân cấp, toggle SVG, navigation gọn, loading và lỗi accessibility. |
| `Views/Shared/Account/_LoginVisual.cshtml` | Visual sách/connections bằng SVG, không dữ liệu hoặc control giả. |
| `Views/Shared/Layouts/_AuthLayout.cshtml` | Nhánh Login có header/footer riêng và stylesheet riêng; auth support giữ shell cũ. |
| `wwwroot/css/features/login.css` | Layout, scoped component tokens, Light/Dark, motion, trạng thái và responsive. |
| `wwwroot/js/site.js` | Chỉ đổi nhãn con của password toggle để bảo toàn SVG; plain-text toggles cũ vẫn hoạt động. |

Tool kiểm tra: thêm `LoginSnapshots.cs`, `login-interaction-tests.cjs` và nhánh `--login-snapshots` trong Program của `tools/SIMS.AuthenticationTests`. Tài liệu: docs/design/DESIGN.md, Login surface brief, sidecar `extensions.loginSurface`, README/mục lục và tasks. Không đổi các token hoặc narrative cũ khác trong sidecar.

## Skills và tham khảo thực sự dùng

- `impeccable`: context, new-work/animate/craft floor, detector, fresh finish reviewer và documenter. Bố cục split đã được người dùng chỉ định, triển khai trong hệ thống SIMS hiện có.
- `frontend-ui-engineering`: semantic form, keyboard/focus, responsive và trạng thái tương tác.
- `design-system`: component tokens của Login tham chiếu semantic tokens chung.
- `ui-ux-pro-max`: tìm hướng dẫn reduced motion/excessive motion/timing từ dữ liệu local.

Không có skill riêng tên `frontend-design` hoặc animation trong bộ local đã khảo sát. Không cài skill/package mới. Không thêm React, thư viện JS, CDN, ảnh stock hoặc bitmap; Bootstrap/jQuery, Inter và Lucide hiện có được giữ lại.

Tham khảo [Magic UI Blur Fade](https://magicui.design/docs/components/blur-fade) cho nhịp stagger; [Radix Form](https://www.radix-ui.com/primitives/docs/components/form) và [Password Toggle Field](https://www.radix-ui.com/primitives/docs/components/password-toggle-field) cho field/toggle semantics; [shadcn Login blocks](https://ui.shadcn.com/blocks/login) cho split/compact composition; [LucianLabs](https://lucianlabs.dev/uxui-prompt/) cho phản hồi form và interaction states. Các thư viện này chỉ được tham khảo, không đưa code React/runtime vào project.

## Kết quả kiểm chứng

- **Solution build:** `dotnet build Project_SIMS.sln --no-restore --artifacts-path .artifacts/theme-fix/build` — đủ 5 project/Web/Razor, **0 warning, 0 error**, lần cuối **2,22 giây**. Tái sử dụng output riêng đã restore từ lượt trước để tránh DLL lock của phiên debug; không cần package mới.
- **Test harness build:** 0 warning/error. Chỉ render 3 trạng thái Razor bằng `--login-snapshots`: Login, POST invalid và trang hỗ trợ. **SQL attempts: 0**; không chạy regression suite.
- **Node:** 3/3 checks cho icon preservation, masking/pageshow và plain-text toggle compatibility. Hai checks mới thất bại trước thay đổi, sau sửa đều đạt.
- **Chrome:** **63/63**, complete=true, **0 JS/CSP/HTTP asset errors**. Light/Dark tại 320/768/1024/1440px; kiểm tra overflow, navigation không lặp, CSRF/ReturnUrl, finite timing, System live, persistence trước body, keyboard, native/server validation, reduced motion và loading/disabled feedback.
- **Contrast:** các cặp text được probe, gồm phần giới thiệu và placeholder, đều ≥4,5:1; mức thấp nhất trong bộ đo **5,17:1**. Đây là kiểm tra các trạng thái đã nêu, không phải audit WCAG toàn sản phẩm.
- **Pixel verification:** normal-motion Light/Dark đã có màu tiêu đề/accent đúng token ở ảnh thực tế. Guard pixel ban đầu RED khi intro bị wash sau opacity animation; bản cuối GREEN sau khi giữ intro/artwork ở opacity 1 suốt chuyển động. Không dùng riêng computed style để tuyên bố ảnh render đúng.
- **Source preservation:** SHA-256 **142 file C#/csproj/JSON trong src không đổi**. Không thử đăng nhập SQL thật hoặc thay dữ liệu/credentials.
- **Mechanical detector:** chạy một lần trên 5 target UI, trả `[]`.

Finish reviewer: **ship**.

| Finding ban đầu | Verdict cuối |
| --- | --- |
| Opacity/render thực tế và kiểm chứng System/submit còn thiếu | resolved |
| DESIGN chưa ghi ngoại lệ Login do người dùng yêu cầu | resolved |

Không còn material fix từ review. Giữ motion/ngoại lệ ở Login; không mở rộng sang Dashboard.

## Bằng chứng và giới hạn

[Chrome results](../../../.artifacts/login-redesign/browser-final/results.json) · [Light desktop](../../../.artifacts/login-redesign/browser-final/login-light-1440.png) · [Dark desktop](../../../.artifacts/login-redesign/browser-final/login-dark-1440.png) · [Mobile](../../../.artifacts/login-redesign/browser-final/login-light-320.png) · [Validation](../../../.artifacts/login-redesign/browser-final/login-validation-light.png) · [Submit](../../../.artifacts/login-redesign/browser-final/login-submitting.png)

Chrome dùng profile riêng, HTML do MVC thật render với fixtures InMemory và assets/CSP production. Form submit trong browser được chặn tại host thử để kiểm tra UI feedback; không coi đây là đăng nhập production thành công. Media preference được mô phỏng, không đổi Windows toàn máy. Phiên debug người dùng vẫn được giữ nguyên; cần dừng/build/chạy lại output mặc định để nạp Razor mới vào phiên đó.

~~~powershell
node tools/SIMS.AuthenticationTests/login-interaction-tests.cjs
dotnet build tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore --artifacts-path .artifacts/theme-fix/build
dotnet .artifacts/theme-fix/build/bin/SIMS.AuthenticationTests/debug/SIMS.AuthenticationTests.dll --login-snapshots
node .artifacts/login-redesign/browser-check.cjs --final
python .artifacts/login-redesign/verify-settled-pixels.py .artifacts/login-redesign/browser-final
~~~
