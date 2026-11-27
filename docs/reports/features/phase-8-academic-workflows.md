# Phase 8 — Core Academic Workflows

## 1. Phạm vi và trạng thái

Đã triển khai Enrollment, Grade, User/Account Management và CSV Import/Export, tích hợp ba Dashboard và UI Foundation. Phạm vi được người dùng ủy quyền thực hiện trọn gói; không mở lại cổng duyệt đặc tả. Đã đọc AGENTS.md, README, tasks, tài liệu/schema và backlog; tái sử dụng 7A–7E, không tạo lại các module đã có. Workspace không có Git repository nên không có commit hoặc git diff để báo cáo.

Không thay đổi schema, chạy Migration/EnsureCreated/Migrate hoặc chạy lại SQL seed. Không ghi dữ liệu kiểm thử, tạo tài khoản hay reset mật khẩu trên SIMSDb. Thao tác ghi của ứng dụng chỉ chạy khi người có quyền chủ động gửi POST trên website. Dữ liệu tổng hợp trong bộ test chỉ được tạo ở EF InMemory có kiểm tra provider; không sao chép dữ liệu cá nhân từ SIMSDb.

## 2. Nghiệp vụ đã triển khai

### Enrollment

- Student được xác định bằng Identity UserId và đúng một hồ sơ khả dụng; StudentId gửi giả từ client không thay thế được phạm vi này.
- Xem môn và lý do đủ/chưa đủ điều kiện, chọn học kỳ hoạt động, tìm mã/tên môn, xem tên giảng viên hiện tại. Danh sách đăng ký có tìm kiếm, lọc khoa/môn/kỳ/trạng thái/có điểm và phân trang.
- Đăng ký kiểm tra hồ sơ, khoa, môn, học kỳ, môn tiên quyết và bộ ba Student/Course/Semester. Nếu tồn tại nhiều bản ghi trùng, từ chối và yêu cầu quản trị xử lý, không tự gộp.
- Hủy chỉ khi kỳ hoạt động/chưa xóa và Grade còn null. Hủy dùng IsDeleted, không xóa vật lý. Đăng ký lại bản ghi đã hủy/chưa có điểm tái sử dụng Id, không tạo thêm attempt hoặc xóa kết quả.
- Admin tra cứu, tạo và hủy theo cùng quy tắc; không cho sửa tùy tiện các FK của Enrollment đã có.

### Grade

- Faculty chỉ xem/nhập/sửa Enrollment trong môn hiện đang được phân công qua AssignedFacultyId, với hồ sơ Faculty duy nhất/khả dụng và kỳ hoạt động.
- Admin tra cứu và nhập/sửa điểm của bản ghi khả dụng trong kỳ hoạt động. Kỳ cũ đóng sửa ở cả hai luồng; cần quy trình được duyệt riêng nếu muốn mở sửa lịch sử.
- Student chỉ đọc điểm của chính mình, kể cả dữ liệu lịch sử trong phạm vi hồ sơ. Hiển thị điểm đã lưu, không tự chuẩn hóa dữ liệu cũ.
- Không cho xóa điểm bằng giá trị trống. Hồ sơ/môn/khoa không khả dụng hoặc phiên bản cũ bị từ chối. Form giữ dữ liệu nhập lỗi; xung đột có thông báo và liên kết tải bản mới.
- Enrollment.UpdatedAt và Grade là concurrency tokens của EF trên cột hiện có, không thêm rowversion/cột. Version tăng đơn điệu; Grade gốc cũng tham gia kiểm tra để phát hiện tác nhân thay điểm nhưng chưa đổi UpdatedAt.
- Mỗi đăng ký/hủy/đăng ký lại/thay điểm có AuditLog trước/sau và UserId tác nhân, cùng transaction. Lịch sử hiển thị tối đa 50 mục được ứng dụng ghi nhận; không suy diễn lịch sử seed.

### Quy ước GradePolicy được người dùng xác nhận cho Development

| Thuộc tính | Giá trị tạm thời |
|---|---|
| Minimum / Maximum | 0 / 10 |
| DecimalPlaces | Tối đa 2 chữ số thập phân; từ chối vượt độ chính xác, không làm tròn |
| PassMark | 5.0 |
| Tiên quyết | Enrollment chưa hủy, đã có điểm đạt; Semester trước chưa xóa, StartDate <= EndDate và EndDate.Date < StartDate.Date của kỳ đăng ký |
| GPA/CPA | Chỉ đọc giá trị AcademicRecords đã lưu |

Đây **chưa phải quy định chính thức của trường**. Validation chỉ áp dụng thao tác mới, không sửa seed/lịch sử. GradePolicy được bind từ configuration và kiểm tra hợp lệ lúc khởi động. `appsettings.Development.json` bật AllowWrites cùng các giá trị trên. Mặc định ngoài Development, AllowWrites=false: chặn ghi điểm và đăng ký môn có tiên quyết khi chưa bật chính sách được xác nhận. Không dựa vào policy tạm để tự tính GPA/CPA. Thay configuration cần khởi động lại ứng dụng.

### User & Account Management

- Admin tìm tên/email, lọc role, trạng thái và có/chưa liên kết hồ sơ, phân trang 20 tài khoản. Hiển thị role/hồ sơ và tình trạng đã thiết lập mật khẩu; không đưa password hash/token vào danh sách.
- Tạo Student/Faculty bằng UserManager/RoleManager, role phải có sẵn. Không tạo role Administrator, tài khoản mẫu, mật khẩu mặc định hoặc hồ sơ giả. Email làm UserName; kiểm tra email/tên và trùng tài khoản.
- Có thể để tài khoản chưa liên kết, hoặc chọn hồ sơ sẵn có chưa có UserId và còn khả dụng. Liên kết thêm hồ sơ cùng role không được chiếm/chuyển/tách liên kết; không liên kết nhiều hồ sơ cùng loại, kể cả hồ sơ đã ẩn. Thêm role Student/Faculty qua hồ sơ phù hợp; không bỏ role đang có ở màn hình này.
- Đổi IsActive và security stamp qua Identity. Bảo vệ tài khoản Administrator và chính tài khoản quản trị đang thao tác khỏi vô hiệu hóa ở module này. Cookie hiện có tiếp tục kiểm tra IsActive và role phía server.
- Account/profile creation, role assignment và liên kết dùng transaction. Tích hợp 7A/7B bổ sung kiểm tra lại mã/liên kết **bên trong** transaction tạo/sửa hồ sơ để đóng khoảng trống giữa validation và write.

### Thiết lập mật khẩu lần đầu

Admin chủ động POST cấp liên kết cho tài khoản hoạt động, chưa có mật khẩu và không phải Administrator. Identity sinh token có thời hạn 30 phút; cấp lại đổi security stamp để vô hiệu hóa liên kết cũ. Tài khoản đã có mật khẩu không có luồng reset tại đây.

Liên kết tương đối được hiển thị một lần trên trang Admin có no-store, token nằm ở URL fragment. JavaScript chuyển liên kết sang origin hiện tại; trang nhận đọc fragment vào hidden fields rồi bỏ fragment khỏi history. Token không được gửi trong query string hay TempData cookie, không lưu localStorage. POST có anti-forgery và rate limit dùng chính sách login hiện có. Identity kiểm tra token, mật khẩu và hashing; mật khẩu mới 12–128 ký tự, có chữ hoa/thường/số/ký tự đặc biệt. Không tự đăng nhập sau thiết lập; token đã dùng không đặt lại mật khẩu được.

Chưa có email/SMS delivery: Admin phải chuyển liên kết riêng cho đúng chủ tài khoản qua kênh tin cậy, trong thời hạn token. Không có public registration hoặc endpoint seed tài khoản Development. Công cụ test tạo tài khoản tổng hợp qua Identity thật trong InMemory và xác minh login/logout HTTP.

### Import / Export

- Admin-only CSV UTF-8 cho Students, Faculties và Grades, có file mẫu riêng. Không bổ sung thư viện Excel; XLSX chưa hỗ trợ.
- Parser kiểm tra header chính xác, dấu nháy/escape/newline, UTF-8, số cột, kích thước/trường và dữ liệu từng dòng. Giới hạn 512 KiB, 500 dòng dữ liệu; không ghi file upload theo đường dẫn/tên do client cung cấp.
- Preview không ghi. Báo lỗi theo số thứ tự bản ghi CSV (header=1, dòng dữ liệu đầu=2; không phải dòng vật lý khi ô có newline). Trùng mã/UserId/EnrollmentId trong cùng file bị từ chối.
- Preview hợp lệ lưu bytes phía server, ràng buộc người tạo, hết hạn sau 15 phút; cache riêng tối đa 20 MiB. Confirm chỉ nhận previewId ngẫu nhiên, không nhận lại nội dung CSV từ client; claim một lần và kiểm tra lại toàn bộ file trong transaction Serializable trước khi ghi.
- Profiles chỉ tạo mới, tái sử dụng validation/use cases 7A/7B; UserId trống được phép, nếu có phải đủ điều kiện liên kết. Không tạo tài khoản từ import.
- Grades định danh bằng EnrollmentId và ExpectedUpdatedAt dạng `O`. Chỉ nhập điểm đang trống, bản ghi/kỳ/khoa khả dụng, tuân GradePolicy. Không tự ghi đè điểm đã có hoặc tính lại GPA/CPA.
- Toàn lô commit một lần; lỗi phát sinh sau khi bắt đầu ghi phải thoát và dispose transaction để rollback trên SQL Server. Fake transaction của InMemory **không chứng minh rollback hoặc locking SQL**.
- Export lấy tối đa 5000 bản ghi chưa xóa mềm, không áp dụng bộ lọc trang danh sách. Vượt giới hạn từ chối, không âm thầm cắt dữ liệu. CSV quote/escape và thêm dấu nháy đơn trước ô có nguy cơ công thức bảng tính. Export phục vụ đọc/trao đổi, không phải bản sao backup hoặc round-trip ghi đè tự động.

| Loại | Header theo thứ tự |
|---|---|
| Students | Code,DateOfBirth,Address,EnrollmentDate,DepartmentId,UserId |
| Faculties | Code,Title,HireDate,DepartmentId,UserId |
| Grades | EnrollmentId,Grade,ExpectedUpdatedAt |

Ngày nhập `yyyy-MM-dd`, số thập phân dùng dấu chấm. DepartmentId/EnrollmentId là GUID thực tế, UserId là khóa Identity có sẵn. Không có cột mật khẩu, hash, role hoặc GPA/CPA trong import.

## 3. Kiến trúc và bảo mật

Domain giữ nguyên. Application chứa DTO/ports, GradePolicy, Enrollment/Grade use cases và CSV parser. Persistence triển khai EF query/store, Identity và coordinator import, tái sử dụng transaction boundary hiện có. Web chỉ bind/validate form, gọi service và render Razor/shared components.

Các truy vấn chỉ đọc dùng AsNoTracking, paging và thứ tự ổn định. Danh sách tài khoản nạp role/profile theo lô cho một trang, tránh gọi truy vấn theo từng row. Native read xác nhận không tracking. Read-only reference pickers giới hạn 50 kết quả và có tìm kiếm; lựa chọn hồ sơ trên trang chi tiết tài khoản hiện hiển thị tối đa 50 hồ sơ mỗi loại.

Controllers có server-side role authorization, POST có CSRF. Service kiểm tra lại actor active/role DB và ownership khi cần; không tin UserId/role/đường dẫn trả về do client tự gửi. Razor encode dữ liệu CSV/hồ sơ/audit. Các trang quản trị/setup no-store; lỗi vận hành chỉ log loại lỗi, không phản chiếu exception/SQL hoặc token/mật khẩu. Không thay đổi chính sách cookie/HTTPS/SQL certificate hiện có: HTTP chỉ localhost Development, Production bắt buộc HTTPS và xác minh chứng chỉ SQL.

## 4. Routes và thao tác

| Vai trò | Đường dẫn | Chức năng |
|---|---|---|
| Student | `/Student/Registration` GET/POST | Xem điều kiện và đăng ký |
| Student | `/Student/Enrollments` GET | Danh sách của mình, filters/paging |
| Student | `/Student/Enrollments/{id}/Cancel` GET/POST | Xác nhận/hủy |
| Student | `/Student/Grades` GET | Điểm của mình |
| Faculty | `/Faculty/Grades` GET | Danh sách theo phân công, filters/paging |
| Faculty | `/Faculty/Grades/{id}/Edit` GET/POST | Nhập/sửa và xem audit |
| Admin | `/Admin/Enrollments` GET; `/Create` GET/POST | Tra cứu/tạo đăng ký |
| Admin | `/Admin/Enrollments/{id}/Cancel` GET/POST | Xác nhận/hủy |
| Admin | `/Admin/Grades` GET; `/{id}/Edit` GET/POST | Tra cứu/nhập/sửa điểm |
| Admin | `/Admin/Accounts` GET; `/Create` GET/POST | Tìm/lọc và tạo tài khoản |
| Admin | `/Admin/Accounts/{id}/Details` GET | Chi tiết, liên kết/trạng thái |
| Admin | `/Admin/Accounts/{id}/Link`, `/State`, `/Setup` POST | Liên kết/cấp role, active, cấp link mật khẩu |
| Người nhận link | `/Account/SetPassword` GET/POST | Thiết lập mật khẩu lần đầu |
| Admin | `/Admin/Transfers` GET | Import/Export hub |
| Admin | `/Admin/Transfers/Template?kind=Students\|Faculties\|Grades` GET | File mẫu |
| Admin | `/Admin/Transfers/Export?kind=...` GET | Download CSV |
| Admin | `/Admin/Transfers/Preview`, `/Confirm` POST | Upload/preview, xác nhận import |

Sidebar và shortcut Dashboard trỏ routes thật, giữ Bootstrap 5, màu/typography/layout chung, table-responsive, form errors, success messages và empty states. Không thêm dashboard giả, lịch học, lớp học phần hay số liệu hardcode.

## 5. Kết quả kiểm thử

Kiểm chứng ngày 31/10/2026 trên workspace này. Đây là các command của executable test harness, không phải test discovery qua `dotnet test`.

| Kiểm tra | Kết quả thực tế |
|---|---|
| `dotnet restore Project_SIMS.sln --artifacts-path .artifacts/phase8` | PASS; chạy ngoài sandbox sau NU1301/socket bị sandbox chặn |
| Solution build `--no-restore --artifacts-path .artifacts/phase8` | PASS, 0 warning / 0 error |
| `--phase8-offline` | 48/48 PASS: MVC/Razor, role/direct URL, CSRF, ownership, prereq/kỳ, điểm/precision/stale/disabled department, audit/GPA preservation, Identity/setup/login/logout và CSV |
| `--offline` | 57/57 Auth/Dashboard PASS |
| `--student-offline` | 35/35 PASS |
| `--faculty-offline` | 38/38 PASS |
| `--academic-offline` | 55/55 PASS |
| `--ui-foundation-offline` | 7/7 PASS |
| Tổng .NET | **240/240 PASS** |
| Node management-form/reference-picker/password-setup | **10 interaction checks PASS**, mock DOM, không thay thế browser |
| ModelValidation | PASS: 15 bảng, 113 cột, 15 PK, 18 FK, 19 indexes; 6 query translations, Identity/DI, 0 connection attempts |
| NuGet native vulnerability audit | Không báo package dễ tổn thương trong solution từ các nguồn hiện tại; không thêm/nâng package |
| Native `--phase8-database-read` | PASS, đúng target; **485 SELECT**, 0 blocked / 0 tracking |
| Live `--live` | **SKIP**, thiếu SIMS_TEST_EMAIL/SIMS_TEST_PASSWORD; không thử DB login |
| Native SQL write/locking/rollback/two-connection race | **NOT RUN**: chưa có database thử nghiệm riêng được xác nhận an toàn |
| Browser visual/keyboard/responsive/console | **NOT VERIFIED**: cua báo browsers=[] và browser access host unavailable |

Kết nối thật dùng Windows Authentication, Encrypt=True, TrustServerCertificate chỉ Development local. Bộ native read kiểm tra machine/instance/database, thêm SELECT-only command và SaveChanges guards, tắt logger dữ liệu thật và chỉ xuất số tổng hợp. Kết quả đọc: **18 Enrollment, 14 accounts, 10 Faculty-scoped rows, 18 Student-scoped rows**, **485 SELECT**, 0 blocked commands / 0 tracked entities. Bằng chứng cuối được lưu trong `tools/SIMS.AuthenticationTests/obj/latest-phase8-database-read-result.json`.

TDD đã quan sát RED cho routes chưa có, invalid grade form, Razor scripts, CSV, race mã/liên kết 7A/7B và grade trên khoa đã ẩn; sửa rồi GREEN. Mutation thử đảo điều kiện precision làm **4 kiểm thử FAIL** (43/47 tại thời điểm đó), sau đó khôi phục source byte-for-byte và build/test lại GREEN; bổ sung regression khoa để đạt 48/48. Không giữ mutation trong source, không chạy mutation trên SQL.

Lệnh tái kiểm tra từ root:

```powershell
dotnet restore Project_SIMS.sln --artifacts-path .artifacts/phase8
dotnet build Project_SIMS.sln --no-restore --artifacts-path .artifacts/phase8
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/phase8
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/phase8 --no-restore -- --phase8-offline
# Sau khi build tool: --offline, --student-offline, --faculty-offline,
# --academic-offline, --ui-foundation-offline với --no-build --no-restore.
node tools/SIMS.AuthenticationTests/management-form-tests.cjs
node tools/SIMS.AuthenticationTests/reference-picker-tests.cjs
node tools/SIMS.AuthenticationTests/password-setup-tests.cjs
dotnet restore tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj --artifacts-path .artifacts/phase8
dotnet run --project tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj --artifacts-path .artifacts/phase8 --no-restore
dotnet list Project_SIMS.sln package --vulnerable --include-transitive
```

Thư mục artifacts riêng tránh tranh chấp DLL với Visual Studio đang mở; không dừng phiên debug của người dùng. Kiểm tra native read chỉ dùng target local được guard xác nhận; không bỏ guard hoặc đổi sang write mode để làm test xanh.

## 6. Giới hạn còn lại

- Course là danh mục môn, không phải CourseSection/offering theo kỳ. Registration dùng các điều kiện schema hiện có, không chứng minh môn đã được mở lớp/kỳ, không có lịch, phòng, sĩ số, hạn đăng ký theo ngày hay nhiều giảng viên. AssignedFacultyId là phân công hiện tại dùng chung các kỳ, không có lịch sử phân công.
- GradePolicy mới là quy ước Development. GPA/CPA, quy trình phê duyệt/khóa điểm, attempt/retake và sửa kỳ cũ cần quy định chính thức/schema phù hợp; chưa tự bổ sung.
- Database chưa có UNIQUE cho mã hồ sơ và enrollment tuple/link. Validation và Serializable giảm race trong các đường ghi của ứng dụng, **không thay thế database constraint** hoặc bảo vệ mọi SQL writer bên ngoài. Dữ liệu trùng có sẵn bị báo lỗi, không tự sửa/gộp.
- Native SQL write/atomic rollback/locking/deadlock/concurrency chưa được kiểm chứng. InMemory fake transaction chỉ kiểm chứng logic và các điểm revalidation, không được báo PASS cho tính chất SQL.
- CSV chưa có Excel, job/import history bền vững, export phạm vi lớn hoặc Grade overwrite. Preview và rate limit nằm trong một process; khi triển khai nhiều instance cần shared store và thiết kế vận hành tương ứng. Preview mất khi restart/evict/hết hạn và phải tải lại.
- Chưa có email/SMS chuyển link mật khẩu, Google/Phone Login, self-service recovery hay quản trị Administrator/role removal. Không cấp mật khẩu qua log/command line/tài liệu.
- Browser/viewport thực tế và live login SQL chưa kiểm chứng. Chỉ xác nhận HTTP Razor và login tài khoản tổng hợp qua Identity thật trong môi trường cô lập.

## 7. File thay đổi

Danh sách chi tiết bên dưới chỉ thuộc Phase 8; tài liệu các bước trước và SQL của giảng viên được giữ lại. Không sửa Domain entities, project/package references, migration hoặc SQL seed. Các thay đổi tích hợp 7A/7B giới hạn ở dùng chung validation và kiểm tra lại mã/liên kết trong transaction.

### File source/test mới

- `Backend/SIMS.Application/Accounts/AccountData.cs`
- `Backend/SIMS.Application/Transfers/CsvData.cs`
- `Backend/SIMS.Application/Workflows/AcademicWorkflowService.cs`
- `Backend/SIMS.Application/Workflows/WorkflowData.cs`
- `Backend/SIMS.Persistence/Accounts/AccountManagement.cs`
- `Backend/SIMS.Persistence/Accounts/PasswordSetup.cs`
- `Backend/SIMS.Persistence/Transfers/AcademicTransfers.cs`
- `Backend/SIMS.Persistence/Workflows/EligibleCourses.cs`
- `Backend/SIMS.Persistence/Workflows/WorkflowReferences.cs`
- `Backend/SIMS.Persistence/Workflows/WorkflowStore.cs`
- `Frontend/SIMS.Web/Controllers/Management/AdminAccountsController.cs`
- `Frontend/SIMS.Web/Controllers/Workflows/AdminEnrollmentsController.cs`
- `Frontend/SIMS.Web/Controllers/Management/AdminTransfersController.cs`
- `Frontend/SIMS.Web/Controllers/Workflows/GradeControllers.cs`
- `Frontend/SIMS.Web/Controllers/Authentication/PasswordSetupController.cs`
- `Frontend/SIMS.Web/Controllers/Workflows/StudentEnrollmentsController.cs`
- `Frontend/SIMS.Web/Controllers/Shared/WorkflowGradesControllerBase.cs`
- `Frontend/SIMS.Web/Models/Accounts/AccountForms.cs`
- `Frontend/SIMS.Web/Models/Workflows/TransferPreviewStore.cs`
- `Frontend/SIMS.Web/Models/Workflows/WorkflowForms.cs`
- `Frontend/SIMS.Web/Views/Account/SetPassword.cshtml`
- `Frontend/SIMS.Web/Views/AdminAccounts/Create.cshtml`
- `Frontend/SIMS.Web/Views/AdminAccounts/Details.cshtml`
- `Frontend/SIMS.Web/Views/AdminAccounts/Index.cshtml`
- `Frontend/SIMS.Web/Views/AdminAccounts/_ViewImports.cshtml`
- `Frontend/SIMS.Web/Views/AdminAccounts/_ViewStart.cshtml`
- `Frontend/SIMS.Web/Views/AdminTransfers/Index.cshtml`
- `Frontend/SIMS.Web/Views/AdminTransfers/Preview.cshtml`
- `Frontend/SIMS.Web/Views/AdminTransfers/_ViewStart.cshtml`
- `Frontend/SIMS.Web/Views/Workflows/Eligible.cshtml`
- `Frontend/SIMS.Web/Views/Workflows/Grade.cshtml`
- `Frontend/SIMS.Web/Views/Workflows/Index.cshtml`
- `Frontend/SIMS.Web/Views/Workflows/Register.cshtml`
- `Frontend/SIMS.Web/Views/Workflows/_ViewImports.cshtml`
- `Frontend/SIMS.Web/Views/Workflows/_ViewStart.cshtml`
- `Frontend/SIMS.Web/wwwroot/js/features/password-setup.js`
- `tools/SIMS.AuthenticationTests/Phase8AccountSuite.cs`
- `tools/SIMS.AuthenticationTests/Phase8DatabaseRead.cs`
- `tools/SIMS.AuthenticationTests/Phase8ProfileBoundarySuite.cs`
- `tools/SIMS.AuthenticationTests/Phase8Suite.cs`
- `tools/SIMS.AuthenticationTests/Phase8TransferSuite.cs`
- `tools/SIMS.AuthenticationTests/Phase8WorkflowSuite.cs`
- `tools/SIMS.AuthenticationTests/password-setup-tests.cjs`

### File source/test đã chỉnh sửa

- `Backend/SIMS.Application/Faculties/FacultyManagementService.cs`
- `Backend/SIMS.Application/Faculties/IFacultyManagementService.cs`
- `Backend/SIMS.Application/Students/IStudentManagementService.cs`
- `Backend/SIMS.Application/Students/StudentMutations.cs`
- `Backend/SIMS.Persistence/Configurations/EnrollmentConfiguration.cs`
- `Backend/SIMS.Persistence/DependencyInjection.cs`
- `Backend/SIMS.Persistence/Faculties/FacultyWrites.cs`
- `Backend/SIMS.Persistence/Students/StudentWrites.cs`
- `Frontend/SIMS.Web/Controllers/Shared/AdminManagementControllerBase.cs`
- `Frontend/SIMS.Web/Controllers/Shared/DashboardControllerBase.cs`
- `Frontend/SIMS.Web/Models/Academics/CourseForm.cs`
- `Frontend/SIMS.Web/Models/DashboardShell.cs`
- `Frontend/SIMS.Web/Models/ManagementUi.cs`
- `Frontend/SIMS.Web/Program.cs`
- `Frontend/SIMS.Web/Views/Admin/Dashboard.cshtml`
- `Frontend/SIMS.Web/Views/Faculty/Dashboard.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Layouts/_DashboardLayout.cshtml`
- `Frontend/SIMS.Web/Views/Shared/Forms/_ReferencePicker.cshtml`
- `Frontend/SIMS.Web/Views/Student/Dashboard.cshtml`
- `Frontend/SIMS.Web/appsettings.Development.json`
- `Frontend/SIMS.Web/wwwroot/js/features/academics.js`
- `tools/SIMS.AuthenticationTests/DashboardRenderingSuite.cs`
- `tools/SIMS.AuthenticationTests/Program.cs`
- `tools/SIMS.AuthenticationTests/TestApplication.cs`
- `tools/SIMS.AuthenticationTests/UiFoundationSuite.cs`

### Tài liệu và trạng thái

- `docs/design/DESIGN.md`
- `docs/requirements/PRODUCT.md`
- `README.md`
- `docs/requirements/lecturer-feedback-backlog.md`
- `docs/reports/features/phase-8-academic-workflows.md`
- `docs/tasks/plan.md`
- `docs/tasks/todo.md`

Hoàn thành Phase 8 và dừng; không tự triển khai CourseSection, CRUD mới hoặc các mục backlog khác.
