# SIMS — Academic Management 7C–7E

Ngày bàn giao: **31/10/2026 (Asia/Saigon)**. **Đã triển khai đủ năm module theo yêu cầu triển khai trọn gói được người dùng phê duyệt.** Không dừng duyệt lại từng module. Dừng sau 7C–7E.

Bản đồ phạm vi: [docs/specifications/CAPABILITY-MAP-academic-management-7c-7e.md](../../specifications/CAPABILITY-MAP-academic-management-7c-7e.md). Giữ bốn project Clean Architecture, ASP.NET Core MVC 8/Razor, EF Core 8.0.22, Identity và Bootstrap 5 local. Không sử dụng source CRUD mẫu của giảng viên. Workspace chưa là Git repository; kiểm kê thay đổi bằng hash/file manifest, không tạo Git/commit.

## 1. Chức năng đã triển khai

| Module | Chức năng và đường dẫn |
| --- | --- |
| Department Management 7C | `/Admin/Departments`: List, tìm mã/tên, lọc trạng thái, sort code/name hai chiều, phân trang 10/20/50, Details, Create/Edit, Soft Delete/Restore; counts và liên kết Student/Faculty/Course liên quan |
| Course Management 7D | `/Admin/Courses`: List/search mã/tên môn/tên giảng viên, lọc khoa/tín chỉ chính xác/giảng viên/trạng thái phân công/trạng thái môn; 5 sorts hai chiều, phân trang; Details/Create/Edit/Soft Delete/Restore; tiên quyết và graph validation |
| Teaching Assignment 7E | `/Admin/Courses/{id}/Assignment`: gán, đổi, gỡ một Faculty hiện tại qua AssignedFacultyId; kiểm tra khả dụng/version và giữ Enrollment/AcademicRecord; Course đã xóa chỉ được giữ nguyên hoặc gỡ phân công |
| Faculty Portal 7E | `/Faculty/Courses`, `/{id}/Students`: chỉ môn thuộc phân công hiện tại của profile gắn UserId; tìm/lọc khoa/học kỳ, paging; roster theo môn/kỳ hoạt động, tìm mã/tên sinh viên và phân trang, chỉ đọc |
| Student Portal 7E | `/Student/Courses`, `/{id}`: chỉ môn gắn với Enrollment của chính profile theo UserId; tên giảng viên hiện tại, khoa/tín chỉ/mô tả/tiên quyết, đăng ký của bản thân; tìm/lọc khoa/học kỳ và phân trang |

Sidebar và ba Dashboard có navigation thực: Admin mở khoa/môn/phân công; Faculty mở môn/đăng ký; Student mở thông tin môn. Link từ khoa sang Student/Faculty/Course, từ Course sang Faculty, từ Faculty Details sang môn đã được nối. Mục ngoài phạm vi như đăng ký/hủy môn, nhập điểm, tài khoản vẫn disabled hoặc ghi chưa triển khai.

Các trang dùng shared Dashboard layout/topbar/navigation, tokens, table/form/error/pagination và JavaScript của UI Foundation. Thêm reference picker tìm môn/giảng viên, tối đa 50 kết quả cộng lựa chọn hiện có; không tải toàn bộ danh mục vào một dropdown. Có loading, empty/error/conflict states, validation summary/inline, success sau save, confirmation và cancel. Các bộ lọc có URL state; không thêm palette/UI framework/CDN hoặc dữ liệu giả.

## 2. Quy tắc nghiệp vụ đã áp dụng

### Department

- Mã tạo mới trim, bắt buộc 1–64 ký tự, bất biến sau tạo, không tái dùng cả mã của khoa đã xóa mềm. Name bắt buộc, mới/đổi tối đa 128; Description tùy chọn, mới/đổi tối đa 2000. Không truncate dữ liệu legacy dài nếu giữ nguyên.
- Chặn Soft Delete nếu còn bất kỳ Student, Faculty hoặc Course **chưa xóa mềm** tham chiếu. Hồ sơ/môn đã xóa vẫn giữ FK và không tự bị xóa/di chuyển. Restore kiểm tra trùng mã.
- Details hiển thị active counts và tổng references đang lưu, không giả active count thành tổng toàn bộ lịch sử.

### Course và tiên quyết

- Mã mới 1–64 sau trim, bất biến/không tái sử dụng; Title bắt buộc, mới/đổi tối đa 256, Description tùy chọn, mới/đổi tối đa 4000. Tín chỉ mới/đổi là số nguyên lớn hơn 0; **không tự đặt trần tín chỉ học vụ**. Giá trị legacy dài/tín chỉ không dương được giữ nguyên nếu không đổi, không sửa hàng loạt.
- Khoa phải tồn tại/chưa xóa khi tạo, đổi khoa hoặc restore. Edit được giữ khoa cũ đã xóa, không chọn mới sang khoa không khả dụng.
- Tối đa một tiên quyết trực tiếp đúng schema. Kiểm tra toàn chuỗi: self-reference, vòng nhiều môn, missing node và node tiên quyết đã xóa đều bị từ chối. Có thể bỏ tiên quyết để sửa một quan hệ không hợp lệ trên môn còn được sửa; không tự sửa graph cũ hoặc bỏ node khỏi graph để che vòng.
- Chặn Soft Delete khi còn Enrollment chưa xóa (kể cả kỳ cũ) hoặc Course chưa xóa dùng môn này làm tiên quyết. Không xóa Enrollment/điểm và không gỡ FK để vượt kiểm tra. Course đã xóa và FK tiên quyết/phân công cũ vẫn được giữ.
- Restore kiểm tra mã, khoa, chuỗi tiên quyết và giảng viên đã gán còn khả dụng. Prerequisite phải khôi phục trước dependent khi cần. Nếu giảng viên không khả dụng, có thể gỡ assignment ở màn hình riêng rồi xử lý restore; không tự đổi người.

### Teaching Assignment

- Form sửa Course không bind AssignedFacultyId; chỉ use case phân công được cập nhật field này và UpdatedAt. Cho phép liên khoa vì schema/nghiệp vụ hiện tại chưa cấm.
- Faculty phải tồn tại, chưa xóa và có khoa khả dụng. UserId có thể NULL như 7B; khi đã gắn Identity thì account phải active, có Faculty role, không dùng chung nhiều Faculty kể cả profile đã xóa. Không tạo/đổi account/password/role.
- Profile chưa gắn Identity vẫn được phân công nhưng chưa có đăng nhập self-service; UI hiển thị mã/trạng thái thiếu tên phù hợp. Tên luôn đọc từ Identity, không hardcode tên thay thế.
- Gỡ assignment được phép cả với Course đã xóa; không gán người mới cho Course đã xóa. Không đổi Department, tiên quyết, tín chỉ, Enrollment hoặc AcademicRecord trong thao tác này.

### Hai portal và CourseSection

- UserId lấy từ phiên Identity ở controller. Resolve đúng một profile chưa xóa; missing/ambiguous/khoa không khả dụng không tải dữ liệu của profile khác. Mọi request roster kiểm tra lại AssignedFacultyId hiện tại; người cũ mất quyền roster sau khi phân công đổi/gỡ.
- Faculty roster **chỉ đọc học kỳ IsActive=true và chưa xóa**, giữ boundary của Dashboard 6B. Course chưa lưu người dạy theo kỳ, nên không tự mở quyền xem roster kỳ cũ khi đổi giảng viên. Semester filter chỉ hiện dữ liệu được phép. Đây là giới hạn policy có chủ đích, không phải lịch sử phân công được mô hình hóa.
- Student xem các kỳ chưa xóa của đăng ký chính mình, gồm kỳ cũ. Không mở catalog chung/đăng ký/hủy môn. Giá trị Faculty hiển thị là **người được phân công hiện tại**, không khẳng định ai đã dạy kỳ trước.
- Roster chỉ có mã/họ tên sinh viên, học kỳ, ngày đăng ký; không DOB/địa chỉ/email riêng, password/hash hoặc grade. Mỗi dòng là một Enrollment; không tự gộp duplicate làm mất bản ghi/điểm. Danh sách Course của Student dùng tồn tại Enrollment nên một môn xuất hiện một lần theo filter.
- Chưa có CourseSection, phòng/lịch/sĩ số theo lớp, đồng giảng dạy hoặc assignment history. Không gọi roster Course/Semester là lớp học phần độc lập. Nhu cầu schema tương lai đã ghi vào backlog, không triển khai trong phase này. GPA/CPA vẫn chỉ hiển thị theo chức năng đã có, không tính lại.

## 3. Kiến trúc, transaction và bảo mật

`MVC/ViewModels → Application service/DTO/ports → Persistence/EF → ApplicationDbContext`. Domain giữ nguyên. Application chỉ tham chiếu Domain, không EF/MVC/Identity; queries/transaction cụ thể nằm trong Persistence. Portal dùng DTO tối thiểu riêng, không trả admin Course DTO chứa tổng đăng ký/người dùng khác. Controller không chứa graph/linking/delete business rules.

Read queries dùng AsNoTracking/projection, count/sort/page tại SQL, Id tie-breaker và clamp trang vượt cuối. Sort/status/page size có allowlist, search tối đa 128. Lookup tham chiếu bounded; LINQ tham số hóa. Chỉ truy vấn graph validation đọc toàn bộ Id/parent/deleted flags để kiểm tra đủ chuỗi; không tải full navigation/PII.

Department/Course dùng UpdatedAt concurrency token **chỉ trong EF metadata**, không thêm cột/RowVersion. Mỗi thay đổi thật cấp version mới tăng đơn điệu theo value cũ và UTC now, tránh tái dùng version nếu đồng hồ lùi; no-op giữ timestamp. Stale Edit giữ input, có tải bản mới; missing 404, conflict/relations 409, input/query lỗi có thông báo rõ.

Các write use cases mới mở **Serializable transaction** trước khi kiểm tra graph, prerequisites, reference availability và root version, rồi save/commit trong cùng boundary. Store chỉ đánh dấu scalar allowlist cho profile/state/assignment; không attach graph từ request. Không retry ghi đè hoặc tự gỡ quan hệ để báo success. Query graph đầy đủ còn giúp các cập nhật liên quan chia sẻ vùng đọc trong transaction; **native SQL locking/two-connection behavior chưa được kiểm chứng**.

Tích hợp Department lifecycle cũng sửa lỗ hổng giữa pre-check và save của 7A/7B: Student create/edit/restore và Faculty create/edit/restore kiểm tra lại khoa khi kích hoạt/chuyển liên kết trong write transaction. Giữ nguyên edit khoa legacy khi không đổi và mọi profile/academic relation. Faculty Restore kiểm tra lại code/user trong transaction. Transaction factory hiện có được tái sử dụng; nếu caller đã có transaction thì chỉ chấp nhận Serializable, không commit/rollback thay caller. Runner SQL test cũ được cập nhật boundary tương thích, vẫn SKIP nếu chưa có confirmed target.

Mọi Admin controller có server `[Authorize(Administrator)]`, `[AutoValidateAntiforgeryToken]`, no-store; mọi POST có token. Hai portal có role authorization và ownership predicates, no-store; chỉ GET. Id lấy FromRoute, UserId lấy Identity, không tin subject/role từ request. ReturnUrl chỉ local/giới hạn độ dài. Razor encode dữ liệu, JS dùng Option/textContent, không innerHTML hoặc Html.Raw. Lỗi/log an toàn; không log password/hash/connection string/PII. Cookie/HTTPS/TrustServerCertificate theo môi trường và IsActive validation hiện có được giữ nguyên.

## 4. Routes và sử dụng

| Method | Route | Quyền/hành vi |
| --- | --- | --- |
| GET | `/Admin/Departments` | Administrator; Search/Status/Sort/Descending/Page/PageSize |
| GET | `/Admin/Departments/{id:guid}` | Details/counts/links liên quan |
| GET/POST | `/Admin/Departments/Create`, `/{id}/Edit` | Form/tạo/sửa allowlist |
| GET/POST | `/Admin/Departments/{id}/Delete`, `/{id}/Restore` | Xác nhận/thay trạng thái; GET không ghi |
| GET | `/Admin/Courses` | Administrator; Search/DepartmentId/Credits/FacultyId/Assignment/Status/Sort/Descending/Page/PageSize |
| GET | `/Admin/Courses/{id:guid}` | Details, tiên quyết/phân công/counts |
| GET/POST | `/Admin/Courses/Create`, `/{id}/Edit`, `/{id}/Delete`, `/{id}/Restore` | Course CRUD với xóa mềm và validation |
| GET/POST | `/Admin/Courses/{id}/Assignment` | Gán/đổi/gỡ Faculty hiện tại; NULL để gỡ |
| GET | `/Admin/Courses/References?kind=faculty|prerequisite&query=...` | Admin-only lookup; exceptId/currentId tùy chọn |
| GET | `/Faculty/Courses` | Faculty; Search/DepartmentId/SemesterId/Sort/Descending/Page/PageSize |
| GET | `/Faculty/Courses/{id}/Students` | Faculty được phân công; Search/SemesterId/Page/PageSize; current active terms |
| GET | `/Student/Courses` | Student; Search/DepartmentId/SemesterId/Sort/Descending/Page/PageSize |
| GET | `/Student/Courses/{id}` | Course thuộc Enrollment của chính user; page cho đăng ký của mình |

Admin chọn Khoa/Môn học ở Sidebar; phân công qua nút Phân công tại Course List/Details. Faculty chọn Môn phụ trách rồi Xem đăng ký; Student chọn Môn học của tôi. Role switcher vẫn chỉ hiện role được cấp; không cho Faculty/Student gọi admin endpoints.

**Không dùng instance Development mặc định đang trỏ SIMSDb để bấm thử ghi dữ liệu mẫu.** Code CRUD được yêu cầu không phải quyền chạy write tests trên database gốc. Build dùng artifacts riêng để không dừng/ghi đè DLL của phiên Visual Studio đang chạy; nếu cần nạp source mới, người dùng tự restart debug vào thời điểm phù hợp.

## 5. File tạo/chỉnh sửa

Các đường dẫn dưới đây tính từ `src/` theo project được ghi; inventory đầy đủ/hash có tại `.artifacts/academic-7ce/source-diff.json` và `source-baseline.json` (local, gitignored).

| Nhóm | File |
| --- | --- |
| Application mới | `Academics/AcademicWrites.cs`; `Departments/DepartmentData.cs`, `DepartmentManagementService.cs`, `DepartmentMutations.cs`; `Courses/CourseData.cs`, `CourseManagementService.cs`, `CourseMutations.cs`, `PrerequisiteGraph.cs`, `TeachingAssignmentService.cs`; `Portals/AcademicPortalData.cs` |
| Persistence mới | `Common/AcademicTransactions.cs`; `Departments/DepartmentStore.cs`, `DepartmentWrites.cs`; `Courses/CourseStore.cs`, `CourseWrites.cs`, `CourseReferences.cs`; `Portals/AcademicPortalScope.cs`, `AcademicPortalQueries.cs` |
| Persistence chỉnh | `DependencyInjection.cs`; `Configurations/DepartmentConfiguration.cs`, `CourseConfiguration.cs` chỉ thêm concurrency metadata; `Students/StudentStore.cs`, `StudentWrites.cs`; `Faculties/FacultyWrites.cs`, `FacultyTransactionFactory.cs` phối hợp Department transitions |
| Web controllers mới | `AdminAcademicControllerBase.cs`, `AdminDepartmentsController.cs`, `AdminDepartmentMutations.cs`, `AdminCoursesController.cs`, `AdminCourseMutations.cs`, `AdminTeachingAssignment.cs`, `FacultyCoursesController.cs`, `StudentCoursesController.cs` |
| Web models mới | `Models/Academics/AcademicUi.cs`, `DepartmentForm.cs`, `CourseForm.cs`, `AssignmentForm.cs`, `PortalLinks.cs` |
| Department Razor mới | `Views/AdminDepartments/Index.cshtml`, `Form.cshtml`, `Details.cshtml`, `_ViewImports.cshtml`, `_ViewStart.cshtml` |
| Course Razor mới | `Views/AdminCourses/Index.cshtml`, `Form.cshtml`, `Details.cshtml`, `Assignment.cshtml`, `_ViewImports.cshtml`, `_ViewStart.cshtml` |
| Portal Razor mới | `Views/AcademicPortal/Index.cshtml`, `Roster.cshtml`, `Details.cshtml`, `_CourseInfo.cshtml`, `_ViewImports.cshtml`, `_ViewStart.cshtml` |
| Shared mới | `Views/Shared/AcademicConfirm.cshtml`, `_ReferencePicker.cshtml`; `wwwroot/js/academics.js` |
| Web tích hợp | `Controllers/AdminManagementControllerBase.cs`, `DashboardControllerBase.cs`; `Models/ManagementUi.cs`, `DashboardShell.cs`; `Views/Shared/_DashboardLayout.cshtml`, `_DashboardNavigation.cshtml`, `ManagementNotice.cshtml`; ba `Views/{Admin,Faculty,Student}/Dashboard.cshtml`; `Views/AdminFaculties/Details.cshtml` thêm course link |
| Tests mới | `tools/SIMS.AuthenticationTests/AcademicManagementSuite.cs`, `DepartmentMutationSuite.cs`, `CourseManagementSuite.cs`, `TeachingAssignmentSuite.cs`, `AcademicPortalSuite.cs`, `AcademicAuthorizationSuite.cs`, `AcademicConcurrencySuite.cs`, `AcademicQuerySuite.cs`, `AcademicEdgeSuite.cs`, `AcademicDatabaseRead.cs`, `reference-picker-tests.cjs` |
| Tests chỉnh | `tools/SIMS.AuthenticationTests/Program.cs` thêm modes; `StudentSqlWriteTests.cs` giữ confirmed-target gate và dùng Serializable caller-owned transaction; `FacultyBoundarySuite.cs` đo transaction delta vì Create/Edit nay cũng có transaction, giữ nguyên assertions state/relations |
| Tài liệu | Báo cáo này, capability map đã duyệt, README, docs/tasks/plan/todo, lecturer-feedback-backlog, docs/requirements/PRODUCT.md, docs/design/DESIGN.md và design sidecar cập nhật trạng thái/navigation |

Đối chiếu SHA-256 baseline 231 file: 62 file mới, 21 file chỉnh sửa, 0 file xóa; 28 file được bảo vệ không thay đổi. Không sửa Domain, ApplicationDbContext, Identity/security/Login logic, appsettings, SQL tham chiếu, project/solution hoặc dependency versions. Không xóa file hợp lệ; không chạy schema/migration/seed. DashboardControllerBase được mở rộng chọn view/section và friendly 400/404 cho portal; luồng Dashboard cũ được regression đầy đủ.

## 6. Kết quả kiểm thử thực sự đã chạy

| Kiểm tra | Kết quả |
| --- | --- |
| Restore solution/test/model tools | Đạt; sandbox chặn NuGet lúc đầu, restore ngoài sandbox thành công; không đổi package |
| Build `Project_SIMS.sln` và AuthenticationTests | **PASS, 0 warning / 0 error**, artifacts `.artifacts/academic-7ce` |
| Bộ 7C–7E | **55/55 PASS**: Application, EF InMemory, MVC TestServer, Identity synthetic, authorization/CSRF/query/relations/state/concurrency/ownership |
| Regression 7A | **35/35 PASS** |
| Regression 7B | **38/38 PASS** |
| Login/Dashboard regression | **57/57 PASS**, gồm Login/Logout/role redirects/cookies/HTTPS/data scope |
| UI Foundation regression | **7/7 PASS** |
| JS syntax/interaction | Syntax đạt; **3/3 management forms + 3/3 reference picker** bằng Node/mock DOM; không phải browser tests |
| Model/DDL offline | **PASS**: 15 entity tables, 113 columns, 15 PK, 18 FK, 19 indexes; 6 translations, Identity/DI resolved, 0 connection attempts, không shadow property/query filter/seed |
| NuGet audit solution + test runner | Exit 0, không báo package có lỗ hổng đã biết tại thời điểm chạy; không nâng package |
| Native SQL SELECT-only 7C–7E | **PASS**, 433 SELECT, target verified, 0 blocked commands, 0 tracking; chi tiết bên dưới |
| Native SQL write target preflight | **SKIP trước connect**, `NoConfirmedTestTarget`, Connected=false/Attempted=false; không fallback SIMSDb |
| SQL CRUD/locking/two-connection/rollback | **NOT RUN / NOT VERIFIED**, chưa có test DB được xác nhận; không dùng InMemory để khẳng định native SQL semantics |
| Browser visual/viewport/keyboard/console | **NOT VERIFIED**, inventory browsers=[] và browser access host unavailable; không coi HTTP/mock DOM là browser PASS |

Tổng chính: **55 checks mới + 137 regression checks .NET = 192 PASS**, cộng 6 Node interaction checks. Suites có nhiều HTTP requests trong mỗi check, không quy đổi số check thành số SQL integration tests. Offline luôn kiểm tra SQL connection attempts=0 và không có dữ liệu nhạy cảm trong captured logs. Fixtures tổng hợp trong RAM, không copy PII hoặc ghi SIMSDb.

Native read quan sát `QUYTAMMM\QUYTAM/SIMSDb`, Windows Authentication/Encrypt và ngoại lệ chứng chỉ Development local đã duyệt. ApplicationIntent=ReadOnly được dùng cùng command/SaveChanges guards, logs chỉ aggregates/type/SQL number. Đã đọc:

- 3 Departments, 5 Courses/5 Details, 5 Course có phân công và 18 Enrollment references; graph có 0 root tiên quyết không hợp lệ.
- 3 Faculty UserIds được probe, tổng 5 course rows theo người và 10 roster enrollment rows ở kỳ hoạt động.
- 10 Student UserIds được probe, tổng 18 course rows cộng theo từng user và 18 own-registration rows. Đây không phải 18 Course khác nhau trong database.

Lần probe đầu dừng sau 96 SELECT vì EF warnings-as-errors phát hiện profile sampling Take thiếu OrderBy; bổ sung thứ tự ổn định, giữ nguyên warning bar và chạy lại 433 SELECT đạt. Không bỏ guard hoặc sửa dữ liệu để làm probe PASS. Không Login thật hoặc thử sai mật khẩu tài khoản seed.

TDD đã quan sát các bước RED/GREEN cho Department routes/mutations, Course, Assignment và portal. Các lỗi đã sửa gồm validation nhầm server-only Assignment.Original, partial lookup ngoài folder controller, và gap giữa pre-check khoa với profile save. Thêm ca clock skew qua hai POST phát hiện version có thể lùi; sửa monotonic token và bộ cuối đạt 55/55.

Review mutation đảo điều kiện visited của graph: **52/54, 2 FAIL đúng kỳ vọng** (self prerequisite và restore chain). Source được khôi phục byte gốc trong finally, format/build lại, sau đó thêm clock-skew case và **55/55 GREEN**. Evidence local: `.artifacts/academic-7ce/mutation-graph-result.json`, `mutation-graph-output.txt`, `tools/SIMS.AuthenticationTests/obj/latest-*-result.json`. Không mutation hoặc thử DML trên SQL thật.

Các ca còn gồm: duplicate active/deleted/restore, missing/disabled/shared Faculty account, khoa không khả dụng, cross-role/direct URL, CSRF thiếu/sai, stale NULL/non-NULL/competing context, overposting, safe errors/logs/ReturnUrl, graph thay đổi sau xác nhận, profile create/restore khi khoa đổi, no-op, duplicate enrollment paging, missing/ambiguous profile và snapshot bảo toàn học vụ. Transaction double chỉ thay boundary trong EF InMemory, không thay Faculty/Course assignment predicates hoặc giả lập SQL locks/rollback.

### Commands

Chạy từ root; test project là executable harness, không phải `dotnet test` adapter. Các mode chỉ đọc SQL yêu cầu kết nối local đã duyệt; không dùng instance mặc định để thử ghi.

```powershell
dotnet restore Project_SIMS.sln --artifacts-path .artifacts/academic-7ce
dotnet build Project_SIMS.sln --no-restore --artifacts-path .artifacts/academic-7ce
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/academic-7ce
dotnet build tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore --artifacts-path .artifacts/academic-7ce
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/academic-7ce --no-build --no-restore -- --academic-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/academic-7ce --no-build --no-restore -- --student-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/academic-7ce --no-build --no-restore -- --faculty-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/academic-7ce --no-build --no-restore -- --offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/academic-7ce --no-build --no-restore -- --ui-foundation-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/academic-7ce --no-build --no-restore -- --academic-database-read
dotnet restore tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj --artifacts-path .artifacts/academic-7ce
dotnet run --project tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj --artifacts-path .artifacts/academic-7ce --no-restore -- database/references/DatabaseScript.sql
node --check Frontend/SIMS.Web/wwwroot/js/features/academics.js
node tools/SIMS.AuthenticationTests/management-form-tests.cjs
node tools/SIMS.AuthenticationTests/reference-picker-tests.cjs
dotnet list Project_SIMS.sln package --vulnerable --include-transitive --format json
dotnet list tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj package --vulnerable --include-transitive --format json
```

Có modes hẹp `--academic-assignment`, `--academic-portal`, `--academic-concurrency` để chẩn đoán riêng; final full suite mới là 55/55. Mode `--student-sql-write` không có arguments trả SKIP trước connect, không phải permission chạy write tests thật.

## 7. Giới hạn còn tồn tại

1. Chưa có SQL test database được chủ sở hữu xác nhận schema/quyền ghi/cleanup. SQL native CRUD/FK errors/rollback/isolation/deadlock/two-connection race vẫn chưa kiểm chứng; không tự tạo/clone/copy dữ liệu hoặc ghi/rollback trên SIMSDb. Borrowed transaction path cũng cần môi trường phù hợp để kiểm chứng native.
2. Không có UNIQUE/CHECK/RowVersion/cross-table soft-delete constraint. App pre-check/Serializable/UpdatedAt tăng bảo vệ trong luồng của ứng dụng, không thay constraint hoặc ngăn writer ngoài bỏ qua policy sau commit. Mã/UserId/Enrollment trùng có sẵn không được tự sửa. Writer ngoài không cập nhật UpdatedAt vẫn có thể né token. Graph scan/Serializable trên danh mục lớn có thể tăng locks/deadlocks; chưa load-test hoặc cam kết mục tiêu 2 giây từ SRS.
3. Faculty roster giới hạn kỳ hoạt động; muốn quyền lịch sử theo người đã dạy, nhiều lớp/môn/kỳ/giảng viên/lịch/phòng cần thiết kế CourseSection/assignment history và duyệt DB riêng. Student nhìn tên giảng viên hiện tại kể cả khi xem đăng ký cũ; không tự suy diễn lịch sử. Course metadata/tín chỉ cũng chưa có version/snapshot theo kỳ; sửa danh mục sẽ phản ánh trên các màn hình đọc Course hiện tại, không tính lại GPA/CPA hoặc viết lại Enrollment.
4. Dữ liệu legacy lỗi/chu trình/thiếu prerequisite có thể chặn Restore. Không tự đổi mã, gỡ FK hoặc sửa DB để vượt validation. Account/profile thiếu được hiển thị phù hợp, không tạo dữ liệu thay thế.
5. Browser host không khả dụng nên chưa xác minh viewport 320/768/1024/1440, keyboard, focus thực tế/console hoặc WCAG toàn diện. Source dùng responsive UI Foundation; Node/mock DOM và TestServer không thay browser audit. Không thử viết dữ liệu qua app Development mặc định.

Backlog cập nhật các phần FB-01/03/04/05/07/08/10 đã làm trong phạm vi hiện tại; CourseSection/history, đăng ký môn, nhập điểm, upload/OAuth/phone/import/export vẫn ngoài phạm vi. **Hoàn thành 7C–7E và dừng.**
