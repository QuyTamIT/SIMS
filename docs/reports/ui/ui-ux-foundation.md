# SIMS — UI/UX Foundation

Ngày bàn giao: **31/10/2026 (Asia/Saigon)**. Đã triển khai presentation theo thương hiệu SIMS hiện tại do người dùng xác nhận. **99/99 automated tests đạt**, Kestrel GET smoke **12/12**, isolated solution build **0 warning / 0 error**. Browser visual/viewport/keyboard/console **NOT VERIFIED** vì browser access host không khả dụng.

## 1. Trạng thái 7A/7B trước thay đổi

- **7A đã có code:** Student List/Details/Create/Edit/Delete/Restore, account lookup, validation và authorization.
- **7B chỉ có đặc tả chờ duyệt:** chưa có AdminFacultiesController hoặc Faculty Management views. `/Admin/Faculties` tiếp tục chưa triển khai; menu vẫn disabled. UI Foundation không được dùng làm phê duyệt hoặc triển khai 7B.
- Faculty Dashboard `/Faculty/Dashboard` đã có và được nâng cấp giao diện. Đây là màn hình giảng viên tự xem môn phụ trách, khác Faculty Management cho Admin.
- Workspace chưa có Git repository; dùng snapshot hash trước/sau để kiểm tra phạm vi. Phiên SIMS đang chạy bằng Visual Studio khóa DLL trong bin mặc định; giữ phiên này hoạt động và build/test tách biệt.

## 2. Thay đổi giao diện

### Login và các trang công khai

Login có layout riêng, thương hiệu SIMS, phần giới thiệu và form rõ ràng; mobile rút gọn phần giới thiệu để ưu tiên đăng nhập. Giữ Email/Password/ReturnUrl, anti-forgery, autocomplete cho password manager, generic failure/validation và trường password trống sau lỗi. Thêm nút Hiện/Ẩn mật khẩu có accessible name/pressed state, không lưu/ghi log giá trị; submit có busy state và khôi phục khi quay lại trang.

Loại navigation/nội dung scaffold “SIMS.Web / Home / Privacy / Welcome / building Web apps”. Home, thông tin tài khoản, Access Denied, lỗi và role chooser có giao diện SIMS thống nhất. Controller/routes/status codes giữ nguyên: không tạo redirect nghiệp vụ mới hoặc xóa route backend. Trang chọn không gian chỉ lặp destinations thực tế được server cấp.

### Foundation dùng chung

- `foundation.css` là nguồn tokens màu/spacing/type, buttons, forms, tables, alerts, pagination, focus và reduced motion. System sans hỗ trợ tiếng Việt, cỡ rem ổn định; navy sidebar/blue actions/cool neutral surfaces theo nhận diện hiện có.
- Shared `_UiHead`, `_UiScripts`, `_Brand`, `_AuthLayout`, public `_Layout`, `_DashboardLayout` và `_DashboardNavigation` giảm lặp markup/assets. Không thêm CDN/font/UI package hoặc ảnh stock.
- Sidebar phân rõ chức năng hoạt động và nhóm “Chưa triển khai”; điều hướng role/path từ model hiện có. Topbar có context, tên/email thật và avatar chữ đầu suy ra từ tên, không ảnh/người dùng giả. Logout vẫn POST + anti-forgery.
- Tables có header/row spacing, sort SVG, số căn chỉnh, pagination rõ; forms có label/hint/errors/confirmation theo 7A. Student styles chỉ bổ sung layout cho module trên shared foundation.
- Responsive rules: desktop sidebar đúng grid token; mobile offcanvas, topbar hai hàng khi hẹp, filters/forms một cột, bảng cuộn trong wrapper. Giữ skip link/aria labels/caption/th/current/focus.
- Product truth và visual system được ghi riêng trong docs/requirements/PRODUCT.md, docs/design/DESIGN.md và design sidecar; không thay backend architecture.

### Ba Dashboard

- **Administrator:** giữ bốn thống kê từ DTO, phân bố theo khoa và lối vào Student Management; không thêm chart/số liệu/hoạt động mẫu.
- **Faculty:** môn phụ trách và đăng ký theo kỳ trước; hồ sơ cá nhân xuống cuối. Không gọi Course/Semester là lớp học phần hoặc tạo chức năng phân công mới.
- **Student:** giữ hai chỉ số hữu ích, bảng môn đã đăng ký và kết quả hiện có; bỏ card “Lượt đăng ký” trùng thông tin, đưa hồ sơ xuống cuối. GPA/CPA vẫn từ dữ liệu đã lưu, không tính lại hoặc tự chọn một kết quả chính thức.
- Giảm caption mang tên cột/bảng SQL trong UI, diễn đạt theo thông tin người dùng cần đọc. Không thay query, scope, counts, row limits hoặc trạng thái dữ liệu.

### Student Management hiện có

Áp dụng styles mới cho Index/Details/Create/Edit/Confirm/Notice; bỏ nhãn trang thừa, đồng bộ search/filter/table/form/buttons/state. Giữ nguyên field names, form actions, UserId linking, hidden concurrency token, ReturnUrl, validation, CSRF, status codes và thao tác nghiệp vụ.

**Không có dữ liệu giả trong UI production.** Tất cả counters/rows/name/email/điểm vẫn bind từ model/backend hiện có. Dữ liệu tổng hợp chỉ nằm trong test harness RAM, không đưa vào Razor hoặc SIMSDb.

## 3. File thay đổi

Trong src/tools: **8 file mới + 25 file sửa**, không xóa file. Toàn bộ **53 production C# source files**, project references/dependencies, appsettings, SQL tham chiếu, entities/services/controllers/Identity/security giữ nguyên theo hash. Chỉ private test runner thêm mode/tests giao diện.

| File | Thay đổi |
| --- | --- |
| `tools/SIMS.AuthenticationTests/UiFoundationSuite.cs` | Mới |
| `Frontend/SIMS.Web/wwwroot/css/core/foundation.css` | Mới |
| `Frontend/SIMS.Web/wwwroot/css/features/auth.css` | Mới |
| `Frontend/SIMS.Web/Views/Shared/Layouts/_UiScripts.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/Shared/Layouts/_UiHead.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/Shared/Shell/_DashboardNavigation.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/Shared/Components/_Brand.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/Shared/Layouts/_AuthLayout.cshtml` | Mới |
| `tools/SIMS.AuthenticationTests/Program.cs` | Sửa presentation/test |
| `Frontend/SIMS.Web/wwwroot/js/site.js` | Sửa presentation/test |
| `Frontend/SIMS.Web/wwwroot/css/features/management.css` | Sửa presentation/test |
| `Frontend/SIMS.Web/wwwroot/css/layouts/dashboard.css` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Student/Dashboard.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Faculty/Dashboard.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Admin/Dashboard.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Dashboard/Index.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Home/Privacy.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Home/Index.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Account/Login.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Account/AccessDenied.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Shared/Components/_ProfilePanel.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Shared/Public/_LoginPartial.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Shared/Layouts/_Layout.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Shared/Layouts/_DashboardLayout.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Shared/Components/_Icon.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Shared/Error.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/Shared/DashboardUnavailable.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/AdminStudents/Edit.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/AdminStudents/Details.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/AdminStudents/Create.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/AdminStudents/Confirm.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/AdminStudents/Notice.cshtml` | Sửa presentation/test |
| `Frontend/SIMS.Web/Views/AdminStudents/Index.cshtml` | Sửa presentation/test |

Tài liệu/context: docs/requirements/PRODUCT.md, `.impeccable/surfaces/ui-foundation.md`, docs/design/DESIGN.md, `.impeccable/design.json`, báo cáo này, README, docs/tasks/plan/todo và cập nhật trạng thái liên quan trong backlog. Design record mô tả code đã có, không phải bằng chứng browser render.

Các file CSS/scoped scaffold cũ không còn được layout mới nạp vẫn được giữ lại; không xóa source hợp lệ ngoài phạm vi.

## 4. Kết quả kiểm thử

| Kiểm tra | Kết quả thực tế |
| --- | --- |
| Restore solution/test tool với artifacts path riêng | PASS |
| Build solution sau thay đổi cuối | **PASS, 0 warning / 0 error** |
| UI foundation HTTP contracts | **7/7 PASS** |
| Authentication / Dashboard regression | **57/57 PASS** |
| Student Management regression | **35/35 PASS** |
| Tổng automated | **99/99 PASS**, offline SQL attempts=0 |
| Kestrel thật, GET anonymous/assets | **12/12 PASS**, Login contract PASS |
| JS syntax site.js/dashboard.js/students.js | PASS |
| Mechanical design detector | Một lần chạy, trả `[]` |
| Contrast tính từ 9 cặp màu source đã chọn | Cả 9 ≥ 4.5:1; nhỏ nhất 4.8:1; không phải browser/axe audit |
| Review source | Final disposition **ship**, hai finding material đã giải quyết |
| Browser visual/viewport/keyboard/console | **NOT VERIFIED**, browser host không khả dụng |
| Live Login/CRUD trên SIMSDb | Không thực hiện; không thử ghi database |

### Bằng chứng hành vi

UI tests trước thay đổi: **0/7** vì còn scaffold/thiếu foundation; sau triển khai: **7/7**. Kiểm tra branding/form security, các trang công khai và 403, ba role shell/ownership, Student validation/navigation, role chooser chỉ đúng destinations và Logout không còn truy cập protected route.

Hai suite regression giữ nguyên assertions và đạt đủ 57 + 35; kiểm tra generic login failures, cookie/CSRF/ReturnUrl/role revocation, dữ liệu theo user, validation/linking/soft-delete/restore/concurrency trong fixtures. Không đổi tests để chấp nhận mất behavior.

Kestrel tạm chạy từ isolated build trên loopback: Login/Home/AccessDenied, ba Dashboard challenge, Student Management challenge, foundation/auth/dashboard/students CSS và site.js. Dùng HttpClient không cookie, không follow redirect và chỉ GET; không nhập credentials hoặc POST học vụ. Đã dừng tiến trình test, giữ phiên Visual Studio của người dùng.

Review source độc lập theo skill Impeccable:

| Finding | Verdict cuối |
| --- | --- |
| Bootstrap width 400px lấn grid sidebar | **Resolved in source**: sidebar width khai báo token tường minh |
| Bootstrap focus reset che focus button/pagination | **Resolved in source**: selectors focus-visible đủ specificity, sidebar giữ outline trắng |
| Visual/viewport/keyboard thực tế | **NOT VERIFIED**; không có screenshot |

Reviewer disposition **ship** chỉ áp dụng source review; không gọi đây là browser PASS hoặc xác nhận WCAG toàn diện.

## 5. Lệnh chạy lại và cách xem

Build/test dùng `--artifacts-path` vì DLL của phiên Visual Studio đang chạy bị khóa. Lần build mặc định ban đầu gặp MSB3021/MSB3027; không phải lỗi source. Không tắt phiên chạy hoặc sửa backend để vượt khóa file.

Từ root:

```powershell
dotnet restore Project_SIMS.sln --artifacts-path .artifacts/ui-foundation
dotnet build Project_SIMS.sln --artifacts-path .artifacts/ui-foundation --no-restore
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/ui-foundation
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/ui-foundation --no-restore -- --ui-foundation-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/ui-foundation --no-build --no-restore -- --offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/ui-foundation --no-build --no-restore -- --student-offline
node --check Frontend/SIMS.Web/wwwroot/js/site.js
node --check Frontend/SIMS.Web/wwwroot/js/dashboard.js
node --check Frontend/SIMS.Web/wwwroot/js/features/management.js
```

Trong Visual Studio: **dừng phiên debug hiện tại và chạy lại (F5)** để nạp Razor/layout đã compile mới; refresh một process cũ không bảo đảm cập nhật markup. Nếu CSS còn cache, dùng hard refresh. Không cần Migration/Seed.

Routes: `/Account/Login`, `/Dashboard`, `/Admin/Dashboard`, `/Faculty/Dashboard`, `/Student/Dashboard`, `/Admin/Students`. Faculty Management 7B chưa được bật.

Artifacts tại `tools/SIMS.AuthenticationTests/obj/`: latest-ui-foundation-result.json, latest-offline-result.json, latest-student-offline-result.json, latest-ui-foundation-kestrel-result.json và latest-ui-foundation-contrast.json. Chỉ chứa kết quả tổng hợp, không lưu password/hash/cookie/CSRF/row PII.

## 6. Giới hạn và điểm dừng

- Browser host trả `The browser access host is unavailable`; chưa có screenshot, viewport 320/768/1024/1440, keyboard thực tế hoặc console audit. CSS rules/HTTP tests/source review không thay được các kiểm tra này.
- Không Login thật hoặc test ghi SIMSDb; hành vi Login/Logout/CRUD regression được kiểm tra bằng dữ liệu tổng hợp trong RAM. Không chạy SQL probes, migration, schema changes hoặc SeedData/SeedExtra trong phase UI.
- 7B giữ trạng thái spec chờ duyệt; không có Faculty CRUD để áp dụng UI. Các backlog chức năng như lớp học phần/Google/Phone Login/ảnh/import-export chưa triển khai.
- Source backend/config/SQL giữ nguyên; các giới hạn nghiệp vụ/concurrency/schema đã ghi ở báo cáo 7A không được UI Foundation giải quyết hoặc thay đổi.
- Đã hoàn thiện UI Foundation và dừng. Không tự chuyển sang triển khai 7B hoặc các module mới.
