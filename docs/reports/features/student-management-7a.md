# SIMS — Báo cáo Student Management 7A

**Đã triển khai theo [đặc tả được phê duyệt](../../specifications/student-management-7a-spec.md).** 35/35 tests 7A và 57/57 regression tests đạt. Native SQL read đạt với 115 SELECT; SQL write integration **SKIP**, browser visual/responsive/keyboard **NOT VERIFIED**. Các giới hạn được nêu riêng bên dưới, không suy PASS từ fixtures RAM hoặc HTTP rendering.

## 1. Chức năng đã triển khai

- Administrator có Student List với search theo mã/họ tên/email Identity, Department/status filters, sort năm tiêu chí hai chiều, phân trang 10/20/50 và tie-breaker Id; bộ lọc được giữ trong links/URL quay lại.
- Details hiển thị hồ sơ, khoa, Identity liên kết/cảnh báo và hai bảng học vụ chỉ đọc, mỗi bảng phân trang độc lập. Hồ sơ chưa gắn tài khoản có trạng thái riêng; không tạo tên giả hoặc cột mới. GPA/CPA lấy giá trị đã lưu.
- Create kiểm tra required/ngày/độ dài/khoa/mã trùng cả active và deleted; sinh Guid/timestamp server, chỉ tạo Student. Không tạo user/password/role.
- Edit chỉ đổi DOB, Address, EnrollmentDate, DepartmentId và gắn tài khoản lần đầu nếu đủ điều kiện. Id lấy tường minh từ route; mã, timestamps, IsDeleted, học vụ và user đã liên kết không nhận thay đổi tùy tiện từ form.
- Account lookup giới hạn 20 kết quả, chỉ user active có Student role và chưa liên kết profile kể cả đã xóa. POST kiểm tra lại điều kiện; user multi-role có Student hợp lệ. Account đã liên kết nhưng bị disabled/đổi role có cảnh báo; không tự sửa Identity.
- Soft Delete/Restore qua trang xác nhận và POST có CSRF. Chỉ đổi Student.IsDeleted/UpdatedAt; giữ nguyên Id, CreatedAt, user, Enrollment/AcademicRecord/điểm. Restore kiểm tra xung đột mã/khoa/user trước ghi; thao tác lặp đúng trạng thái là no-op.
- UpdatedAt hiện có là concurrency token EF; form stale trả 409, không ghi đè. Stale Edit giữ nội dung chưa lưu và có link tải bản mới. Metadata này không thêm cột hoặc đổi schema.
- Dùng chung sidebar/topbar/tokens/Bootstrap của Dashboard; menu Students và link từ Admin Dashboard đã bật. Có empty/error/success states, form validation frontend/backend, xác nhận hủy, account lookup bằng bàn phím và loading khi submit thật. Các menu khác vẫn disabled.
- Các góp ý mới chỉ được ghi tại [lecturer-feedback-backlog.md](../../requirements/lecturer-feedback-backlog.md), chưa triển khai.

Mã 7A được viết mới trong project hiện có. DDL/tài liệu tham chiếu được dùng để giữ tương thích dữ liệu, không đưa source CRUD mẫu của giảng viên vào ứng dụng.

## 2. File thay đổi

So với trước triển khai: **31 file mới + 8 file sửa trong src/tools**, không file nào bị xóa. Domain, SQL/tài liệu tham chiếu, production csproj/project references, ApplicationDbContext, appsettings và Authentication security policies giữ nguyên. Workspace chưa có Git repository; xác minh phạm vi bằng hash/danh sách file, không tạo Git/commit.

| File source/test | Thay đổi |
| --- | --- |
| `tools/SIMS.AuthenticationTests/StudentWriteTestTarget.cs` | Mới |
| `tools/SIMS.AuthenticationTests/StudentSqlWriteTests.cs` | Mới |
| `tools/SIMS.AuthenticationTests/StudentQuerySuite.cs` | Mới |
| `tools/SIMS.AuthenticationTests/StudentMutationSuite.cs` | Mới |
| `tools/SIMS.AuthenticationTests/StudentManagementSuite.cs` | Mới |
| `tools/SIMS.AuthenticationTests/StudentDatabaseRead.cs` | Mới |
| `tools/SIMS.AuthenticationTests/StudentBoundarySuite.cs` | Mới |
| `Backend/SIMS.Application/Students/StudentMutations.cs` | Mới |
| `Backend/SIMS.Application/Students/StudentManagementService.cs` | Mới |
| `Backend/SIMS.Application/Students/StudentData.cs` | Mới |
| `Backend/SIMS.Application/Students/StudentCommands.cs` | Mới |
| `Backend/SIMS.Application/Students/IStudentManagementService.cs` | Mới |
| `tools/SIMS.AuthenticationTests/FailingStudentStore.cs` | Mới |
| `Backend/SIMS.Persistence/Students/StudentWrites.cs` | Mới |
| `Backend/SIMS.Persistence/Students/StudentStore.cs` | Mới |
| `Frontend/SIMS.Web/Models/Students/StudentViewModels.cs` | Mới |
| `Frontend/SIMS.Web/Controllers/Management/AdminStudentsMutations.cs` | Mới |
| `Frontend/SIMS.Web/Controllers/Management/AdminStudentsController.cs` | Mới |
| `Frontend/SIMS.Web/wwwroot/css/features/management.css` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/Confirm.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/Create.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/_ViewStart.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/_ViewImports.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/_Pagination.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/_Fields.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/_Errors.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/Notice.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/Index.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/Edit.cshtml` | Mới |
| `Frontend/SIMS.Web/Views/AdminStudents/Details.cshtml` | Mới |
| `Frontend/SIMS.Web/wwwroot/js/features/management.js` | Mới |
| `tools/SIMS.AuthenticationTests/TestApplication.cs` | Sửa |
| `tools/SIMS.AuthenticationTests/Program.cs` | Sửa |
| `tools/SIMS.AuthenticationTests/AuthenticationSuite.cs` | Sửa |
| `Backend/SIMS.Persistence/DependencyInjection.cs` | Sửa |
| `Backend/SIMS.Persistence/Configurations/StudentConfiguration.cs` | Sửa |
| `Frontend/SIMS.Web/Models/DashboardShell.cs` | Sửa |
| `Frontend/SIMS.Web/Views/Shared/Layouts/_DashboardLayout.cshtml` | Sửa |
| `Frontend/SIMS.Web/Views/Admin/Dashboard.cshtml` | Sửa |

Tài liệu: cập nhật `docs/specifications/student-management-7a-spec.md` (trạng thái sau duyệt), `docs/reports/features/student-management-7a.md`, `README.md`, `docs/tasks/plan.md`, `docs/tasks/todo.md`; tạo `docs/requirements/lecturer-feedback-backlog.md`.

## 3. Kiến trúc và quy tắc nghiệp vụ

Application chứa DTO/commands/result, IStudentManagementService/IStudentStore và StudentManagementService. Validation/link policy/khôi phục/no-op thuộc service, được kiểm thử độc lập với MVC. Application chỉ tham chiếu Domain, không chứa EF/Identity/Web types.

Persistence thực hiện ports bằng ApplicationDbContext: LINQ tham số hóa, projection/left join, AsNoTracking cho đọc, count/sort/Skip/Take ở DB; entity tracking chỉ cho ghi. Save Student dùng expected UpdatedAt gốc để EF kiểm tra concurrency. Không gọi Remove/ExecuteDelete hoặc có global soft-delete interceptor.

Web có Controller mỏng, ViewModels riêng, HTTP/authorization/CSRF/model state và Razor. Mọi route quản lý/lookup cần Administrator phía server; Student/Faculty đơn lẻ bị 403, chưa đăng nhập bị challenge. Cookie/IsActive/role revocation, HTTPS/TLS và local Development policies từ 6A/6B giữ nguyên.

Không bind Domain graph; Razor encode dữ liệu, sort qua allowlist, ReturnUrl local-only, response no-store. Log application chỉ loại lỗi, không exception message chứa dữ liệu, password/hash/token/email/địa chỉ. Các lỗi đọc/lưu không trở thành success hoặc danh sách rỗng giả.

Các quyết định đã duyệt vẫn áp dụng: tên/email chỉ từ Identity; mã bất biến; không tái sử dụng mã đã xóa; user chỉ gắn lần đầu; Address legacy dài vẫn giữ được khi không đổi, ngày cũ giữ time component khi calendar date không đổi. Đổi khoa chỉ đổi profile FK DepartmentId, không sửa FK học vụ. StudentId mã string khác PK Id/FK học vụ GUID.

## 4. Routes và cách sử dụng

| Method | Route | Sử dụng |
| --- | --- | --- |
| GET | `/Admin/Students` | Danh sách/search/filter/sort/page |
| GET | `/Admin/Students/{id:guid}` | Details và học vụ chỉ đọc |
| GET/POST | `/Admin/Students/Create` | Tạo Student |
| GET/POST | `/Admin/Students/{id:guid}/Edit` | Sửa trường được phép |
| GET/POST | `/Admin/Students/{id:guid}/Delete` | Xác nhận/xóa mềm |
| GET/POST | `/Admin/Students/{id:guid}/Restore` | Xác nhận/khôi phục |
| GET | `/Admin/Students/Accounts?query=...` | Lookup tài khoản, tối thiểu 3/tối đa 128 ký tự |

Sau Login, vào Students từ Admin sidebar hoặc nút trên Dashboard. Mặc định chỉ hồ sơ chưa xóa; chọn “Đã xóa mềm” để tìm bản ghi cần khôi phục. Mã và tên/email đã liên kết là thông tin không sửa trong form. Tìm tài khoản, chọn kết quả để điền UserId, hoặc để trống nếu chưa có; server xác thực lại trước lưu.

Query list: Search, DepartmentId, Status=active/deleted/all, Sort=code/name/email/department/enrollment, Descending, Page, PageSize=10/20/50. Details dùng enrollmentPage/resultPage. Tham số sai trả lỗi rõ; GUID không tồn tại trả friendly 404.

**Chạy ứng dụng Development hiện có vẫn trỏ SIMSDb. Không dùng instance đó để thử Create/Edit/Delete/Restore trên dữ liệu mẫu.** Automated write flows của lần bàn giao này chỉ chạy trên fixtures tổng hợp trong RAM.

## 5. Kết quả kiểm thử thực tế

### Automated và TDD

- RED route tests ban đầu: 0/4; khi mới có phần đọc: 2/4.
- RED sau bổ sung mutation tests: 2/11 vì thiếu POST.
- GREEN sau triển khai và sửa route/form Id binding: 11/11; mở rộng query/boundary/service/safety tests: **35/35**.
- Regression Auth/Dashboard: **57/57**. Tổng hai suite: **92/92**, không có SQL connection attempt ở mode offline.
- Mutation review: đảo điều kiện nhận diện no-op xóa mềm làm **6 tests thất bại (29/35)**. Đã khôi phục source trong finally, rebuild và xác nhận lại **35/35**.
- Kiểm tra capture logs không phát hiện credentials synthetic theo probe; test fault chứa password trong exception không đưa giá trị đó vào response/log application.

Các hành vi đã kiểm tra: Administrator/multi-role, anonymous challenge, mọi direct GET/POST/lookup từ Student/Faculty bị từ chối, cookie revoked/inactive, CSRF thiếu/sai, overposting, required/date/length, duplicate active/deleted, account linking/disabled/wrong role/relink/detach, filtering/sort directions/NULL/stable paging/bounds, no tracking, 404, XSS encoding, legacy values, safe ReturnUrl, store faults, stale version, competing contexts trong test provider, Delete/Restore/no-op/conflicts và snapshot học vụ.

**EF InMemory không chứng minh SQL FK/collation/transaction/concurrency.** Test hai context hiện chỉ xác minh cơ chế trong test provider; không gắn nhãn native SQL concurrency PASS.

### SQL Server read-only thật

Quan sát UTC: **2026-10-30T16:50:23.1569573+00:00** (23:50:23 UTC+7 ngày 30/10). Chạy mode `--student-database-read` bằng Windows Authentication, Encrypt=True, cấu hình Development local, ApplicationIntent=ReadOnly + command guard + SaveChanges guard. Target được xác minh qua SERVERPROPERTY/DB_NAME trước gọi service.

| Chỉ số | Kết quả |
| --- | --- |
| Target | QUYTAMMM\QUYTAM / SIMSDb, verified |
| Student count / Details kiểm tra | 10 / 10 |
| Enrollment rows / AcademicResult rows đọc | 18 / 8 |
| Departments | 3 |
| SELECT được phép | 115 |
| Blocked commands / tracked entities | 0 / 0 |
| Thao tác ghi / Authentication thật | Không kiểm thử |

Đã chạy trên SQL provider thật các list projections/left joins, năm sort hai chiều, search, Department filter, bounded account lookup và Details/học vụ. Không xuất row PII/password/hash vào artifacts. Lần chạy trong sandbox thất bại trước SQL; chạy ngoài sandbox bằng Windows Authentication thành công. Không sửa application settings để vượt lỗi môi trường.

### SQL write integration và browser

`--student-sql-write` đã chạy **nhánh preflight**: **SKIP / NoConfirmedTestTarget / Connected=false / Attempted=false**. Không có SQL test database được người dùng xác nhận; không kết nối hoặc chạy fixtures/write/rollback trên SIMSDb.

Runner native write đã có cho test target riêng sau khi được chủ sở hữu xác nhận: đọc cấu hình riêng `SIMS_STUDENT_TEST_CONNECTION`, yêu cầu server/database được chỉ định rõ, cấm SIMSDb/system DB/attach filename/SQL-password authentication/Encrypt=False/target mismatch. Query server/database thực tế trước DML; chỉ dùng schema có sẵn và fixtures tổng hợp trong transaction rollback của test DB. Các nhánh native write/rollback chưa được chạy, chưa được chứng minh trên SQL trong lần bàn giao này. Hai connection SQL cạnh tranh cũng chưa kiểm thử.

Browser inventory trả `The browser access host is unavailable`. **NOT VERIFIED**: screenshot, viewport 320/768/1024/1440, keyboard/console và UI write flow trong browser. Razor/HTTP rendering và JS syntax đã kiểm tra, không thay thế browser runtime. Không dùng tài khoản seed để Login hoặc click ghi trên SIMSDb.

### Restore, build và checks khác

| Kiểm tra | Kết quả |
| --- | --- |
| Restore solution/test tool | PASS; NuGet cần chạy ngoài sandbox do socket bị chặn |
| Build solution | PASS, 0 warning / 0 error |
| Build test tool | PASS, 0 warning / 0 error |
| Model validator offline | PASS: 15 entity tables, 113 columns, 15 PK, 18 FK, 19 indexes; 6 translations; 0 SQL attempts |
| JS syntax students.js/dashboard.js | PASS |
| NuGet audit production + tool, transitive | Không báo vulnerable packages theo nguồn hiện tại |
| Browser visual/responsive | NOT VERIFIED |
| Native SQL write integration | SKIP; chưa có target an toàn được xác nhận |

Lệnh đã dùng, từ root (không truyền credentials trên command line):

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj
dotnet build tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --student-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --student-database-read
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --student-sql-write
dotnet run --project tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj --no-restore -- database/references/DatabaseScript.sql
node --check Frontend/SIMS.Web/wwwroot/js/features/management.js
node --check Frontend/SIMS.Web/wwwroot/js/dashboard.js
dotnet list Project_SIMS.sln package --vulnerable --include-transitive
dotnet list tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj package --vulnerable --include-transitive
```

Artifacts tổng hợp trong `tools/SIMS.AuthenticationTests/obj/`: latest-student-offline-result.json, latest-offline-result.json, student-state-mutation-result.json (mutation lịch sử, không phải source hiện tại), latest-student-database-read-result.json, latest-student-sql-write-result.json.

## 6. Giới hạn và vấn đề còn tồn tại

- **Thiếu UNIQUE StudentId/UserId trong schema.** Pre-check ứng dụng không bảo đảm chống race giữa nhiều tiến trình/writer ngoài; không tự sửa schema hoặc dữ liệu trùng. Existing duplicate codes có thể chặn Edit/Restore và cần quy trình xử lý riêng.
- **UpdatedAt là token ứng dụng, không phải RowVersion.** Writer bên ngoài không cập nhật timestamp có thể vượt phát hiện stale write; chưa có bằng chứng SQL concurrent-write thực tế.
- **SQL write/rollback và browser chưa được xác minh.** Cần test database riêng được xác nhận và công cụ browser khả dụng trước khi nghiệm thu các phần này; không coi 92 offline tests là thay thế.
- Họ tên/email của hồ sơ chưa liên kết chưa thể lưu độc lập theo schema hiện tại. Không sửa tên/email Identity, chuyển/tách tài khoản, hoặc mở User Management.
- Search/duplicate theo collation SQL hiện có; chưa cam kết tìm kiếm không dấu hoặc hiệu năng dưới 2 giây với tải/dataset lớn. Không thêm index để tối ưu khi chưa được duyệt.
- Không migration/seed/schema change, không test ghi SIMSDb, không thay dữ liệu mẫu hoặc mật khẩu. Backlog Google/Phone Login, ảnh đại diện, Import/Export, Faculty/Department/phân công/lớp học phần đều chưa triển khai.
- Không deploy Production hoặc thay chính sách Authentication/TLS hiện có.

Đã review correctness, readability, architecture, security và performance theo các skill đã đọc; các phát hiện route binding và stale-form UX được xử lý, mutation được khôi phục. **Dừng tại Student Management 7A và backlog tài liệu; không tự chuyển module khác.**
