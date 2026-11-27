# SIMS — Kiểm thử kết nối database thực tế (Bước 5)

**Trạng thái sau tiếp tục: HOÀN THÀNH Bước 5 trong phiên kiểm thử local được người dùng cho phép.** Lần chạy xác nhận: **2026-10-30 18:44:16 (UTC+7)**. Kết nối, đọc 9 bảng và 21 kiểm tra quan hệ đạt; còn hạn chế chứng chỉ của cấu hình mặc định được nêu tại mục 7. Phần báo cáo cũ được giữ nguyên trong phụ lục để bảo toàn kết quả trước gián đoạn.

## 1. Công việc đã hoàn thành trước khi bị gián đoạn

- Workspace đã có `tools/SIMS.DatabaseConnectionTest` với truy vấn SELECT, kiểm tra Include/orphan, diagnostics thu gọn và 13 self-test cho command guard. Tái sử dụng toàn bộ phần hợp lệ này.
- Đã có báo cáo và `obj/latest-result.json` lúc 11:05:01 (UTC+7): kết nối thất bại vì `TlsCertificateChainNotTrusted`, SQL/native error `-2146893019`; chưa đọc bảng nào.
- Lần trước đã restore/build thành công. Tuy nhiên, kết quả đó không chứng minh dữ liệu hoặc relationship thực tế đã được kiểm tra.
- Khi tiếp tục, `git status --short` xác nhận workspace không phải Git repository. Đã đọc `AGENTS.md`, `README.md`, `docs/tasks/plan.md`, `docs/tasks/todo.md`, tài liệu Persistence và source liên quan trước khi sửa. Không khởi tạo Git hoặc tạo lại scaffold/tool đã có.

## 2. Công việc vừa tiếp tục

- Chạy lại restore, build và 13 self-test có sẵn; chạy công cụ model validation offline của Bước 4 để đối chiếu EF model với DDL tham chiếu, không thực thi script.
- Tái hiện lỗi kết nối trong sandbox và lỗi chứng chỉ thực tế ngoài sandbox. Người dùng đã cho phép **`TrustServerCertificate=True` chỉ trong phiên kiểm thử local**. Cung cấp tùy chọn qua biến môi trường tiến trình, giữ `Encrypt=True` và Windows Authentication, khôi phục biến trong `finally`. Không sửa cấu hình Web, trust store hoặc SQL Server.
- Phát hiện và sửa lỗi của công cụ Bước 5: `AddPersistence` đã đăng ký DbContext, sau đó công cụ gọi `AddDbContext` lần nữa để gắn guard; EF Core 8 giữ options factory đầu tiên nên guard, NoTracking mặc định và cấu hình warnings của lần đăng ký sau không hoạt động. Dấu hiệu thực tế là `ReadCommands=0` dù đọc được bảng. Cơ chế này được đối chiếu với [source EF Core 8.0.22, AddCoreServices/CreateDbContextOptions](https://github.com/dotnet/efcore/blob/v8.0.22/src/EFCore/Extensions/EntityFrameworkServiceCollectionExtensions.cs#L1006).
- `ProbeServices.cs` bọc options factory do `AddPersistence` đăng ký để giữ provider/cấu hình production và bổ sung guard thực sự. `Program.cs` dùng helper đó, chạy regression tests trước khi kết nối và từ chối kết quả live nếu guard không quan sát lệnh đọc hoặc có lệnh bị chặn.
- `RegistrationSelfTests.cs` thêm 8 kiểm tra offline trên DbContext lấy từ DI: giữ provider/target, NoTracking, đúng command guard, SaveChanges guard, warnings-as-errors, sensitive logging tắt, chặn SaveChanges sync và async. Hai lời gọi SaveChanges này dùng context offline, không có entity thay đổi; không gọi SaveChanges trên SIMSDb.
- Chạy lại phép thử thực sau sửa. Các truy vấn đã có trong `ProbeQueries.cs` được giữ nguyên; không cần sửa entity, mapping hoặc relationship production.

## 3. Kết quả kết nối SQL Server

| Hạng mục | Quan sát thực tế / cấu hình phiên thử |
| --- | --- |
| Thời điểm bắt đầu lần xác nhận | 2026-10-30 18:44:16 (UTC+7) |
| ServerName do SQL Server trả về | `QUYTAMMM\QUYTAM` |
| MachineName / InstanceName | `QUYTAMMM` / `QUYTAM` |
| `DB_NAME()` | `SIMSDb` |
| Authentication | `NTLM` — Windows Authentication |
| Transport | `Shared memory` — kết nối local |
| SQL Server major version | `15` — SQL Server 2019 |
| TLS options của phiên thử | `Encrypt=True; TrustServerCertificate=True`, ngoại lệ tạm đã được người dùng cho phép |
| Read intent | `ApplicationIntent=ReadOnly` |
| Kết quả | `Connected=true`, `TargetVerified=true`, `Success=true`, exit code 0 |
| Command guard thực tế | **43 SELECT**, 0 command bị chặn |
| Change tracker cuối phiên | **0 entity** |
| Errors / warnings của lần xác nhận | **0 / 0** |

Tên server/database trên là kết quả SELECT từ SQL Server, không suy từ connection string. Không dùng SQL Authentication, không có mật khẩu `sa`. `ApplicationIntent=ReadOnly` là read intent; tính chỉ đọc của bộ thử còn dựa trên truy vấn định sẵn, command interceptor và SaveChanges interceptor.

## 4. Số lượng bản ghi đọc được

Các số liệu dưới đây đo trực tiếp bằng `LongCountAsync` (COUNT_BIG) và materialize bằng `AsNoTracking`, giới hạn 100 dòng/bảng. Cả 9 bảng đều dưới giới hạn nên số dòng mẫu bằng tổng số dòng tại thời điểm chạy.

| Bảng | Tổng số dòng | Số dòng materialize | Kết quả |
| --- | ---: | ---: | --- |
| Students | 10 | 10 | PASS |
| Faculties | 3 | 3 | PASS |
| Departments | 3 | 3 | PASS |
| Courses | 5 | 5 | PASS |
| Semesters | 2 | 2 | PASS |
| Enrollments | 18 | 18 | PASS |
| AcademicRecords | 8 | 8 | PASS |
| AspNetUsers | 14 | 14 | PASS |
| AspNetRoles | 3 | 3 | PASS |
| **Tổng** | **66** | **66** | **9/9 PASS** |

Bảy bảng nghiệp vụ được materialize thành entity để kiểm tra mapping/chuyển đổi kiểu trên dữ liệu hiện có. AspNetUsers chỉ lấy Id, IsActive, CreatedAt; AspNetRoles chỉ lấy Id. Không fetch PasswordHash, SecurityStamp, ConcurrencyStamp hoặc thông tin liên hệ của Identity; không ghi giá trị dòng, tên, địa chỉ, mã sinh viên, điểm, tài khoản hoặc connection string vào log/báo cáo. Không dùng số lượng từ seed làm kết quả.

## 5. Kết quả kiểm tra Entity Relationships

| Kiểm tra navigation / Include | Số đối tượng gốc đọc được | Sai lệch PK/FK quan sát được |
| --- | ---: | ---: |
| Students.Include(Department) | 10 | 0 |
| Faculties.Include(Department) | 3 | 0 |
| Courses.Include(Department/AssignedFaculty/PrerequisiteCourse) | 5 | 0 |
| Enrollments.Include(Student/Course/Semester) | 18 | 0 |
| AcademicRecords.Include(Student/Semester) | 8 | 0 |
| Departments.Include(Students/Faculties/Courses), AsSplitQuery | 3 | 0 |
| Identity profile collection projections | 14 | Không lỗi truy vấn; kiểm tra FK qua các phép đếm orphan bên dưới |

**14/14 phép đếm orphan trên toàn bộ dữ liệu trả về 0**: Students.DepartmentId, Faculties.DepartmentId; Courses.DepartmentId/AssignedFacultyId/PrerequisiteCourseId; Enrollments.StudentId/CourseId/SemesterId; AcademicRecords.StudentId/SemesterId; Students.UserId, Faculties.UserId; AspNetUserRoles.UserId/RoleId. Các FK nullable chỉ kiểm tra orphan khi có giá trị.

Kết quả: **21/21 nhóm kiểm tra hoàn tất**, không exception, không phát hiện FK mồ côi hoặc navigation sai trong phạm vi đã truy vấn. Không phát hiện lỗi thiếu bảng/cột, nullability hoặc chuyển đổi kiểu khi materialize các cột được đọc. Projection Identity không kiểm tra toàn bộ cột Identity; phép đếm collection chỉ xác nhận truy vấn collection chạy được, không phải phép thử đăng nhập.

## 6. Kết quả build và testing

| Kiểm tra trong phiên tiếp tục | Kết quả |
| --- | --- |
| `dotnet restore Project_SIMS.sln` | PASS ngoài sandbox; lần trong sandbox bị NU1301 do socket tới NuGet bị chặn |
| Restore DatabaseConnectionTest và ModelValidation | PASS ngoài sandbox |
| `dotnet build Project_SIMS.sln --no-restore` | PASS, **0 warning, 0 error**, 8,63 giây |
| Build công cụ sau sửa, `--no-restore` | PASS, **0 warning, 0 error**, 2,38 giây |
| Command guard self-tests có sẵn | **13/13 PASS**, offline |
| Regression đăng ký guard | RED **2/8** trước sửa → GREEN **8/8** sau sửa, offline |
| Mutation check khi review | Đổi tạm NoTracking thành TrackAll: regression test phát hiện, **7/8**; đã khôi phục source, build lại và xác nhận **8/8** |
| Model validation offline có sẵn | PASS: **15 bảng, 113 cột, 15 PK, 18 FK, 19 index**, 6 query translations; không thực thi DDL hoặc mở kết nối |
| Integration test sau sửa với tùy chọn local được phép | **PASS**, 9 bảng, 21 kiểm tra quan hệ, 43 SELECT; exit code 0 |

Đây là các executable kiểm thử riêng đã có trong `tools/`, không phải test project xUnit/MSTest; không dùng kết quả `dotnet test` không có test để thay thế integration test. Không thêm package, test framework, project production hoặc chức năng Bước 6.

Lệnh offline từ thư mục solution:

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet restore tools/SIMS.DatabaseConnectionTest/SIMS.DatabaseConnectionTest.csproj
dotnet build tools/SIMS.DatabaseConnectionTest/SIMS.DatabaseConnectionTest.csproj --no-restore
dotnet run --project tools/SIMS.DatabaseConnectionTest/SIMS.DatabaseConnectionTest.csproj --no-build --no-restore -- --self-test
dotnet restore tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj
dotnet run --project tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj --no-restore -- database/references/DatabaseScript.sql
```

Lệnh tái chạy live cho **phiên local đã được cho phép**, dùng cấu hình Web và override tạm trong tiến trình PowerShell; công cụ tự kiểm tra target và từ chối credentials SQL:

```powershell
$previousConnection = [Environment]::GetEnvironmentVariable('ConnectionStrings__DefaultConnection', 'Process')
try {
    $config = Get-Content -LiteralPath 'Frontend/SIMS.Web/appsettings.Development.json' -Raw | ConvertFrom-Json
    $probeConnection = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
    $probeConnection.set_ConnectionString([string]$config.ConnectionStrings.DefaultConnection)
    $probeConnection.set_Encrypt($true)
    $probeConnection.set_TrustServerCertificate($true)
    [Environment]::SetEnvironmentVariable('ConnectionStrings__DefaultConnection', $probeConnection.ConnectionString, 'Process')
    dotnet run --project tools/SIMS.DatabaseConnectionTest/SIMS.DatabaseConnectionTest.csproj --no-build --no-restore -- .
    $probeExitCode = $LASTEXITCODE
}
finally {
    [Environment]::SetEnvironmentVariable('ConnectionStrings__DefaultConnection', $previousConnection, 'Process')
}
# $probeExitCode = 0 khi tất cả phép thử thực tế đạt.
```

Kết quả JSON tổng hợp, không chứa dữ liệu dòng, nằm trong `tools/SIMS.DatabaseConnectionTest/obj/` (build output):

- `result-20261030-110501.json`: bản lưu kết quả trước gián đoạn.
- `result-20261030-183633-strict-tls.json`: lần tái hiện lỗi chứng chỉ ngoài sandbox khi tiếp tục.
- `result-20261030-183826-before-guard-fix.json`: lần đọc đầu với tùy chọn local, trước sửa guard; không dùng làm bằng chứng guard hoạt động.
- `result-20261030-184416-read-only-pass.json` và `latest-result.json`: lần xác nhận sau sửa, **43 SELECT, Success=true**.

## 7. Những lỗi còn tồn tại và giới hạn

- **Chứng chỉ vẫn chưa được client tin cậy khi dùng cấu hình Web mặc định** (`Encrypt=True; TrustServerCertificate=False`): đã tái hiện lỗi `-2146893019` lúc 18:36:33 (UTC+7). Bước 5 đạt trong phiên local có ngoại lệ được người dùng cho phép; không kết luận Web mặc định đã kết nối thành công. Tùy chọn TrustServerCertificate bỏ xác minh chứng chỉ máy chủ; cấu hình chứng chỉ tin cậy vẫn cần xử lý riêng khi chạy với xác minh chứng chỉ. [Microsoft Learn: certificate validation](https://learn.microsoft.com/en-us/sql/connect/ado-net/encryption-and-certificate-validation?view=sql-server-ver17).
- Không còn lỗi mapping/relationship hoặc lỗi công cụ chưa xử lý trong phạm vi các phép thử đã chạy. Lỗi đăng ký guard đã sửa và có regression test; 13 test cũ chỉ kiểm tra guard trực tiếp nên trước đây chưa phát hiện lỗi DI này.
- Chỉ xác minh đọc, model và navigation đã nêu. Chưa kiểm tra khả năng ghi, transaction ghi, cascade khi xóa, authentication flow hoặc cột Identity bị loại khỏi projection. Không dùng dữ liệu demo để xác nhận quy tắc GPA/CPA.
- Không chạy migration, EnsureCreated, Migrate, SeedData/SeedExtra, DDL hoặc DML ghi. Không thay database/schema/trust store, không có mật khẩu hardcode hoặc sensitive logging. Các lời gọi SaveChanges chỉ nằm trong self-test offline đã mô tả.
- Source `src/`, project references, solution, appsettings và các SQL tham chiếu được giữ nguyên. Chỉ sửa công cụ Bước 5 và bổ sung báo cáo/trạng thái kiểm tra. Đã review correctness, readability, architecture, security và performance; truy vấn có giới hạn, AsNoTracking, AsSplitQuery cho nhiều collection, không N+1 trong bộ thử.

Skills đã đọc và áp dụng trong phiên tiếp tục: `using-agent-skills`, `debugging-and-error-recovery`, `test-driven-development`, `code-review-and-quality`; đọc thêm `git-workflow-and-versioning` để kiểm tra tình trạng workspace. **Dừng tại Bước 5; chưa chuyển sang Bước 6.**

## Phụ lục A — Báo cáo trước gián đoạn (giữ nguyên làm lịch sử)

Các trạng thái “chưa chạy”, lỗi kết nối và giới hạn chưa có ngoại lệ chứng chỉ bên dưới mô tả lần thử trước. Trạng thái hiện tại nằm tại mục 1–7 phía trên.

Ngày báo cáo: 2026-10-30. Lần thử ngoài sandbox: **2026-10-30 11:05:01 (UTC+7)**.

**Kết luận: kết nối chưa thành công do xác minh chứng chỉ TLS thất bại. Integration test chưa đạt; chưa đọc được dữ liệu từ bất kỳ bảng nào. Không giả lập kết quả hoặc dùng số lượng từ seed làm kết quả kiểm thử.**

## 1. Cấu hình và kết quả kết nối SQL Server

Đã đọc cấu hình Web và đăng ký DI hiện tại:

| Hạng mục | Giá trị / kết quả |
| --- | --- |
| Cấu hình | Frontend/SIMS.Web/appsettings.Development.json, ConnectionStrings:DefaultConnection |
| Server được yêu cầu | `QUYTAMMM\QUYTAM` |
| Database được yêu cầu | SIMSDb |
| Xác thực cấu hình | Integrated Security=True, Windows Authentication; không có User Id/Password |
| TLS giữ nguyên | Encrypt=True; TrustServerCertificate=False |
| DI | Dùng AddPersistence và ApplicationDbContext đã triển khai ở Bước 4 |
| Lần thử sandbox | Thất bại ở Connection; InvalidOperationException bao SqlException số 20, chưa chạy truy vấn |
| Lần thử ngoài sandbox | Thất bại ở Connection; SqlException số -2146893019 |
| Phân loại lỗi thực tế | TlsCertificateChainNotTrusted |
| Native error | -2146893019, tương ứng 0x80090325 |
| Exit code integration test | 1, thất bại |
| SELECT qua EF đã được gửi | 0 |

Kiểm tra dịch vụ Windows chỉ cho thấy MSSQL$QUYTAM và SQLBrowser đang Running trên máy thực thi. Thông tin này không thay thế việc xác minh server/database qua SQL.

Công cụ giữ cấu hình TLS và xác thực của Web, chỉ bổ sung ApplicationIntent=ReadOnly, ApplicationName riêng, ConnectTimeout=10 và ConnectRetryCount=0 cho phiên thử. Environment variables được đọc theo cấu hình .NET nhưng công cụ từ chối target khác, SQL Authentication hoặc connection string có thông tin User Id/Password.

## 2. Database thực tế được xác minh

**Chưa xác minh được.** Các giá trị trong cấu hình không được trình bày như kết quả quan sát từ server.

Công cụ đã chuẩn bị SELECT lấy SERVERPROPERTY(ServerName/MachineName/InstanceName/ProductMajorVersion), DB_NAME() và CONNECTIONPROPERTY(auth_scheme/net_transport), nhưng kết nối TLS thất bại trước khi câu SELECT này được thực thi.

Do đó chưa xác nhận được:

- Tên server/instance và database do SQL Server trả về.
- Windows Authentication có được SQL Server chấp nhận hay không.
- Phiên bản SQL Server thực tế, transport và số liệu trong SIMSDb.
- Mapping cột, FK và dữ liệu có khớp schema đang chạy hay không.

Các thuộc tính xác minh kết quả là Connected=false, TargetVerified=false, Server=null. Chưa có quan sát xác nhận DB_NAME() = SIMSDb.

## 3. Danh sách bảng và số bản ghi đọc được

Dấu “—” nghĩa là **chưa có phép đo**, không phải số 0 hoặc bảng trống.

| Bảng | Trạng thái | Tổng số dòng bằng COUNT_BIG | Số dòng mẫu đã materialize |
| --- | --- | --- | --- |
| Students | Chưa chạy (NOT_RUN) | — | — |
| Faculties | Chưa chạy (NOT_RUN) | — | — |
| Departments | Chưa chạy (NOT_RUN) | — | — |
| Courses | Chưa chạy (NOT_RUN) | — | — |
| Semesters | Chưa chạy (NOT_RUN) | — | — |
| Enrollments | Chưa chạy (NOT_RUN) | — | — |
| AcademicRecords | Chưa chạy (NOT_RUN) | — | — |
| AspNetUsers | Chưa chạy (NOT_RUN) | — | — |
| AspNetRoles | Chưa chạy (NOT_RUN) | — | — |

Nếu kết nối được, công cụ đếm toàn bộ mỗi bảng và materialize tối đa 100 dòng bằng AsNoTracking. Bảy bảng nghiệp vụ đọc Entity để kiểm tra chuyển đổi kiểu; AspNetUsers/AspNetRoles dùng projection hạn chế. AspNetUsers không fetch PasswordHash, SecurityStamp, ConcurrencyStamp, tên, email hoặc điện thoại.

Không suy số lượng từ SeedData/SeedExtra, không chạy lại seed và không dùng kết quả model validation offline của Bước 4 thay cho số liệu database thực tế.

## 4. Kiểm thử navigation properties và quan hệ

Tất cả các nhóm dưới đây **chưa được thực thi** do kết nối chưa mở được:

| Nhóm truy vấn đã chuẩn bị | Nội dung dự kiến |
| --- | --- |
| Students.Include(Department) | Đọc quan hệ sinh viên–khoa, kiểm tra PK/FK của đối tượng đã nạp |
| Faculties.Include(Department) | Đọc giảng viên–khoa |
| Courses.Include(Department/AssignedFaculty/PrerequisiteCourse) | Kiểm tra quan hệ bắt buộc và hai quan hệ nullable |
| Enrollments.Include(Student/Course/Semester) | Kiểm tra đăng ký theo sinh viên/môn/kỳ |
| AcademicRecords.Include(Student/Semester) | Kiểm tra kết quả học tập theo sinh viên/kỳ |
| Departments.Include(Students/Faculties/Courses) | Đọc ba collection qua AsSplitQuery, tránh nhân tích JOIN |
| Identity collection projections | Đếm Students/Faculties theo User mà không fetch thông tin tài khoản nhạy cảm |
| 14 truy vấn đếm orphan | Kiểm tra FK của 10 quan hệ nghiệp vụ, 2 profile–User và 2 UserRole–User/Role |

Không kết luận có hoặc không có orphan, nullability/type mismatch hoặc quan hệ lỗi. Chưa kiểm tra insert/delete/cascade behavior, transaction ghi hoặc bất kỳ thao tác thay đổi database nào.

## 5. Lỗi và cảnh báo phát hiện

### 5.1. Lỗi chặn integration test

Client không tin cậy chuỗi chứng chỉ TLS mà SQL Server trình bày. Cấu hình hiện có yêu cầu xác minh chứng chỉ, nên quá trình mở kết nối bị dừng trước khi chạy truy vấn. Lỗi không chứng minh mật khẩu/tài khoản Windows sai hoặc schema mapping sai. [Microsoft Learn: lỗi certificate authority không được tin cậy](https://learn.microsoft.com/en-us/troubleshoot/sql/database-engine/connect/error-message-when-you-connect).

Không thay TrustServerCertificate sang True, không tắt Encrypt, không sửa trust store hoặc cấu hình SQL Server trong bước này. Hướng xử lý cần được xác nhận riêng là cung cấp chứng chỉ SQL Server và chuỗi CA được client tin cậy, rồi chạy lại phép thử; chưa thực hiện thay đổi đó.

### 5.2. Diagnostics đã ghi nhận

- EF event Microsoft.EntityFrameworkCore.Database.Connection, EventId=20004, Level=Error.
- Chỉ ghi stage, loại exception, SQL/native error number và event identifiers; không ghi exception message, stack trace, SQL chứa dữ liệu hoặc connection string.
- Không có số liệu mapping/đọc bảng để đánh giá thêm; warning 10622 không phải nguyên nhân được quan sát của lần kết nối này.
- Lần restore đầu trong sandbox bị chặn HTTPS NuGet (NU1301); restore ngoài sandbox thành công. Đây là lỗi môi trường restore, tách biệt với lỗi TLS SQL Server thực tế.

## 6. Công cụ kiểm thử riêng và bảo vệ dữ liệu

Thêm công cụ private trong tools/SIMS.DatabaseConnectionTest, không thêm vào solution production và không tạo Controller/endpoint/UI:

- Program.cs: đọc config/DI thật, giới hạn target, mở kết nối, xác minh server và ghi kết quả tổng hợp.
- ProbeQueries.cs: truy vấn count, mẫu AsNoTracking, Include và orphan counts; không in giá trị dòng.
- ReadOnlyGuards.cs: chặn non-query và SaveChanges; chỉ cho phép các command SELECT của bộ thử, chặn lệnh ghi, SELECT INTO, batch nhiều câu và stored procedure.
- GuardSelfTests.cs: kiểm thử offline lớp bảo vệ bằng command text; không gửi các chuỗi SQL ghi vào database.
- ProbeReport.cs và SafeDiagnostics.cs: kết quả được thu gọn, diagnostics không gọi formatter chứa dữ liệu/exception.

ApplicationIntent=ReadOnly là read-intent của kết nối, không tự cưỡng chế mọi câu SQL chỉ đọc; công cụ còn có command/SaveChanges interceptors và chỉ chứa truy vấn định sẵn. Đây không phải SQL parser tổng quát hoặc cơ chế thay thế quyền SELECT-only trên server. [Microsoft Learn: connection options](https://learn.microsoft.com/en-us/sql/connect/ado-net/connection-options?view=sql-server-ver17).

Kết quả JSON không chứa dữ liệu cá nhân nằm trong tools/SIMS.DatabaseConnectionTest/obj/latest-result.json (build output, không thuộc source). Toàn bộ source production, Domain, Persistence mapping, Web settings và SQL tham chiếu được giữ nguyên. Không có lời gọi Migration, EnsureCreated, Migrate, seeding hoặc SaveChanges trong luồng kiểm thử.

## 7. Restore, build và integration testing

| Kiểm tra | Kết quả |
| --- | --- |
| Restore công cụ | Thành công sau khi chạy ngoài sandbox cho phép truy cập NuGet |
| dotnet restore Project_SIMS.sln | Thành công, packages up-to-date |
| dotnet build Project_SIMS.sln --no-restore | Thành công, 0 warning/error; 1,44 giây |
| Build SIMS.DatabaseConnectionTest --no-restore | Thành công, 0 warning/error; 1,61 giây |
| Guard self-tests | **13/13 đạt**, không dùng database |
| Red/green cho guard | Trước bổ sung kiểm tra SELECT INTO/batch/token, 10/13 đạt; sau sửa 13/13 đạt, rồi mới chạy phép thử kết nối |
| Integration với cấu hình thật | **FAIL** tại TLS, exit code 1; 9 bảng NOT_RUN |
| Kiểm thử read-only dữ liệu/Include/FK thực tế | Chưa chạy; không được đánh dấu PASS |

Lệnh chạy lại từ thư mục solution, sau khi điều kiện kết nối đã được xử lý bằng thay đổi được cho phép:

```powershell
dotnet restore tools/SIMS.DatabaseConnectionTest/SIMS.DatabaseConnectionTest.csproj
dotnet build Project_SIMS.sln --no-restore
dotnet build tools/SIMS.DatabaseConnectionTest/SIMS.DatabaseConnectionTest.csproj --no-restore
dotnet run --project tools/SIMS.DatabaseConnectionTest/SIMS.DatabaseConnectionTest.csproj --no-build --no-restore -- --self-test
dotnet run --project tools/SIMS.DatabaseConnectionTest/SIMS.DatabaseConnectionTest.csproj --no-build --no-restore -- .
```

Công cụ trả exit code 0 khi các kiểm tra thực tế đạt; exit code 1 nếu lỗi kết nối/query hoặc có quan hệ không hợp lệ; exit code 2 khi self-tests/arguments không đạt. File kết quả được cập nhật theo mỗi lần chạy live, không biến lỗi thành dữ liệu giả.

Skills đã đọc và áp dụng: using-agent-skills, debugging-and-error-recovery, test-driven-development, code-review-and-quality. Bước 5 dừng ở kết quả và báo cáo này; chưa chuyển sang Authentication hoặc CRUD.
