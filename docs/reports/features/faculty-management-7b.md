# SIMS — Faculty Management 7B

Ngày bàn giao: **31/10/2026 (Asia/Saigon)**. **Đã triển khai theo đặc tả được người dùng phê duyệt.** Dừng tại 7B.

Đặc tả: [faculty-management-7b-spec.md](../../specifications/faculty-management-7b-spec.md). Tái sử dụng Student Management 7A và UI/UX Foundation; không lấy source CRUD mẫu của giảng viên. Workspace chưa là Git repository, không tạo repository/commit. Phạm vi source được đối chiếu bằng SHA-256 trước/sau.

## 1. Chức năng đã triển khai

- **List:** dữ liệu thực từ Faculties, tìm mã/họ tên/email Identity/Title; lọc khoa và trạng thái chưa xóa/đã xóa/tất cả; sáu kiểu sắp xếp hai chiều, Id làm tie-breaker; phân trang 10/20/50 dòng, clamp trang vượt cuối. Giữ bộ lọc khi phân trang, mở hồ sơ và quay lại. Có empty state, trạng thái hồ sơ/liên kết và View/Edit/Delete/Restore phù hợp.
- **Details:** mã, học vị/chức danh, ngày tuyển dụng, khoa, trạng thái, timestamps và tên/email/trạng thái Identity. Cảnh báo khoa/tài khoản không khả dụng, thiếu Faculty role hoặc nhiều Faculty dùng chung user. Không che hồ sơ chưa liên kết.
- **Môn được phân công chỉ đọc:** lấy bằng `Course.AssignedFacultyId == Faculty.Id` (GUID), có trạng thái môn, khoa sở hữu, tổng số và phân trang 20 dòng; active/deleted/all. Môn liên khoa hoặc khoa đã xóa vẫn được hiển thị, không suy diễn thành lớp học phần theo kỳ.
- **Create:** thêm duy nhất một hồ sơ Faculty; mã trim, bắt buộc và không trùng cả hồ sơ đã xóa; server cấp GUID/timestamps/IsDeleted. Không tạo Identity user, role hoặc password.
- **Edit:** chỉ sửa Title/HireDate/DepartmentId và gắn UserId lần đầu nếu chưa liên kết. Mã/PK/CreatedAt, account đã gắn, Course và học vụ được bảo vệ khỏi overposting. Dữ liệu cũ dài hơn giới hạn được giữ nguyên nếu không đổi; HireDate giữ thành phần giờ cũ khi ngày lịch không đổi. Cho phép ngày tuyển dụng tương lai theo spec.
- **Soft Delete/Restore:** không xóa vật lý. Chặn xóa nếu còn bất kỳ Course chưa xóa đang gán giảng viên, kể cả khoa của môn đã xóa. Course đã xóa không chặn nhưng vẫn giữ FK. Restore kiểm tra xung đột mã/khoa/user, không gán lại hoặc chuyển môn. GET chỉ xác nhận, POST mới ghi. No-op không đổi timestamp; dữ liệu thiếu trả 404, stale/conflict trả 409.
- **Navigation/UI:** Sidebar và Admin Dashboard có liên kết Faculties; các màn hình dùng shared Dashboard layout/topbar, Bootstrap 5 local và tokens hiện có. Pager/errors/account picker dùng chung với 7A; form có validation, cancel, loading/success/error/conflict. JS giữ nút xóa bị khóa bởi server khi trang được khôi phục.

Validation ở MVC và Application: mã mới 1–64, Title mới/đổi 1–128, search tối đa 128, UserId tối đa 450; HireDate bắt buộc/khác MinValue; khoa tồn tại và chưa xóa khi tạo/đổi/restore. Edit được giữ khoa cũ đã xóa kèm nhãn. Không đổi cấu trúc nvarchar(max) trong database.

Identity linking tùy chọn, dùng UserId chính xác: user phải hoạt động, có Faculty role, chưa gắn Faculty khác kể cả đã xóa. Multi-role hoặc đã có Student profile không tự làm user bị loại. Không chuyển/tách account đã liên kết, sửa tên/email, tạo/reset password hoặc gán role. Account cũ bị vô hiệu hóa/đổi role vẫn có thể giữ nguyên khi sửa hồ sơ khác; Restore phải kiểm tra lại điều kiện.

## 2. Kiến trúc và bảo mật

`AdminFacultiesController → IFacultyManagementService → IFacultyStore → ApplicationDbContext`. Domain không phụ thuộc tầng khác; Application chỉ dùng Domain/DTO/ports, không EF/Identity/MVC. EF projection, aggregates, lookup và ghi nằm trong Persistence. Controller xử lý HTTP/model state/status/PRG; không chứa quy tắc liên kết/phân công.

Read queries dùng AsNoTracking, projection, parameterized LINQ và phân trang tại database. Account lookup bắt đầu từ 3 ký tự, tối đa 20 kết quả, chỉ trả Id/name/email. Không tải navigation graph từ form hoặc trả password hash/security stamp.

Faculty.UpdatedAt được đánh dấu concurrency token **chỉ trong EF metadata**; không thêm RowVersion/cột. Edit dùng original expected value gồm NULL và chỉ đánh dấu các thuộc tính được phép. Delete/Restore đọc lại hồ sơ và timestamp trong **transaction Serializable**; predicate kiểm tra Course và SaveChanges nằm trong cùng transaction. Không chỉ tin count từ trang GET hoặc UpdatedAt của Faculty để phát hiện thay đổi phân công. Không tự retry stale write hoặc gỡ assignment để làm phép xóa thành công.

Mọi route quản trị có `[Authorize(Roles = Administrator)]` và no-store. Tất cả POST được AutoValidateAntiforgeryToken; Razor form gửi token. Id lấy từ route; ReturnUrl qua IsLocalUrl và giới hạn độ dài. Sort/status/page size có allowlist; Razor encode dữ liệu, account picker dùng textContent. Lỗi unexpected trả thông báo an toàn, log chỉ loại exception. Shared base chỉ gom shell, safe return/error/no-store; nghiệp vụ Student/Faculty vẫn riêng.

Cấu hình Windows Authentication/Encrypt/TrustServerCertificate theo môi trường, Cookie/Login/Logout và kiểm tra IsActive hiện có được giữ nguyên. Không dùng credentials thật để Login hoặc thử sai mật khẩu trên SIMSDb trong 7B.

## 3. File tạo/chỉnh sửa

Đường dẫn nhóm bên dưới là từ root project; tên liệt kê tương ứng toàn bộ các thay đổi source/test của 7B.

| Nhóm | File và nội dung |
| --- | --- |
| Application mới | `Faculties/FacultyData.cs`, `IFacultyManagementService.cs`, `FacultyManagementService.cs`: DTO/query/commands/outcomes/service/ports; `Common/ManagementData.cs`: PageResult/options/input exception dùng chung |
| Application 7A chuyển dùng kiểu chung | `Students/StudentData.cs`, `IStudentManagementService.cs`, `StudentManagementService.cs`; không đổi luật Student |
| Persistence mới | `Faculties/FacultyStore.cs`, `FacultyWrites.cs`, `FacultyTransactionFactory.cs`; `Common/QueryPaging.cs` dùng chung Count/clamp/Skip/Take |
| Persistence chỉnh | `DependencyInjection.cs`; `Configurations/FacultyConfiguration.cs` chỉ thêm concurrency token; `Students/StudentStore.cs` dùng pager/DTO chung |
| Web mới | `Controllers/AdminFacultiesController.cs`, `AdminManagementControllerBase.cs`; `Models/Faculties/FacultyViewModels.cs`, `Models/ManagementUi.cs` |
| Faculty Razor mới | `Views/AdminFaculties/Index.cshtml`, `Details.cshtml`, `Create.cshtml`, `Edit.cshtml`, `Confirm.cshtml`, `_Fields.cshtml`, `_ViewImports.cshtml`, `_ViewStart.cshtml` |
| Shared presentation | `Views/Shared/_ManagementPagination.cshtml`, `_ManagementErrors.cshtml`, `ManagementNotice.cshtml` chuyển từ partial/view 7A; `_AccountLink.cshtml` tách lookup/link UI dùng chung |
| Web tích hợp | `Models/DashboardShell.cs`, `Views/Shared/_DashboardLayout.cshtml`, `_DashboardNavigation.cshtml`, `Views/Admin/Dashboard.cshtml`; `wwwroot/js/students.js` dùng endpoint theo module và sửa pageshow disabled state |
| Web 7A tái sử dụng | `Controllers/AdminStudentsController.cs`, `AdminStudentsMutations.cs`; `Models/Students/StudentViewModels.cs`; `Views/AdminStudents/Index.cshtml`, `Details.cshtml`, `Create.cshtml`, `Edit.cshtml`, `Confirm.cshtml`, `_Fields.cshtml` dùng shared base/types/partials/form flag |
| Tests mới | `tools/SIMS.AuthenticationTests/FacultyManagementSuite.cs`, `FacultyMutationSuite.cs`, `FacultyBoundarySuite.cs`, `FacultyQuerySuite.cs`, `FacultyDatabaseRead.cs`, `FacultyTestTransactions.cs`, `management-form-tests.cjs` |
| Tests chỉnh | `tools/SIMS.AuthenticationTests/Program.cs` thêm modes, `TestApplication.cs` thay riêng transaction boundary trong RAM, `FailingStudentStore.cs` dùng DTO chung |
| Tài liệu/trạng thái | Báo cáo này, spec 7B đã duyệt, `README.md`, `docs/tasks/plan.md`, `docs/tasks/todo.md`, `docs/requirements/lecturer-feedback-backlog.md`, `docs/requirements/PRODUCT.md`, `docs/design/DESIGN.md`, `.impeccable/design.json` cập nhật capability/đường dẫn partial; `.gitignore` bỏ qua `.artifacts/` |

Các file cũ `Views/AdminStudents/_Pagination.cshtml`, `_Errors.cshtml`, `Notice.cshtml` được **chuyển và tổng quát hóa** sang Shared, mọi reference đã được cập nhật; không bỏ chức năng 7A. Tên `students.css/js` tiếp tục là assets canonical dùng chung, không sao chép thành một bộ Faculty riêng.

Đối chiếu hash 27 file được bảo vệ thuộc Domain, ApplicationDbContext, Identity/security, Program Web, appsettings, project và SQL tham chiếu; không có file bảo vệ thay đổi. Không thay solution, schema hoặc dependencies. Source/test manifest nằm trong `.artifacts/faculty-7b/` (local, bỏ qua khi đưa vào Git).

## 4. Routes và cách sử dụng

| Method | Route | Hành vi |
| --- | --- | --- |
| GET | `/Admin/Faculties` | List; Search, DepartmentId, Status, Sort, Descending, Page, PageSize |
| GET | `/Admin/Faculties/{id:guid}` | Details; courseStatus/coursePage/ReturnUrl |
| GET/POST | `/Admin/Faculties/Create` | Form/tạo hồ sơ, UserId tùy chọn |
| GET/POST | `/Admin/Faculties/{id:guid}/Edit` | Form/lưu các trường được phép, expected UpdatedAt |
| GET/POST | `/Admin/Faculties/{id:guid}/Delete` | Xác nhận/xóa mềm có assignment gate |
| GET/POST | `/Admin/Faculties/{id:guid}/Restore` | Xác nhận/khôi phục sau kiểm tra prerequisites |
| GET | `/Admin/Faculties/Accounts?query=...` | Lookup account Faculty khả dụng, Administrator only |

Đăng nhập Administrator, chọn **Faculties** ở Sidebar hoặc nút Quản lý giảng viên tại Dashboard. Tạo hồ sơ có thể để account trống; việc gắn account cho phép user đó xem dữ liệu liên quan theo quyền self-service hiện có. Khi bị 409, tải bản mới trước khi tiếp tục; không ghi đè để vượt conflict. `/Faculty/Dashboard` vẫn là route self-service khác, không cấp quyền quản trị cho Faculty.

**Instance Development mặc định trỏ SIMSDb thật. Không dùng nó để bấm thử Create/Edit/Delete/Restore dữ liệu mẫu.** Việc triển khai CRUD được yêu cầu không phải sự cho phép chạy write tests trên database gốc.

## 5. Kết quả thực thi

| Kiểm tra thực sự đã chạy | Kết quả |
| --- | --- |
| Restore solution và test/model tools ở artifacts riêng | Đạt; NuGet bị sandbox chặn socket lúc đầu, chạy lại ngoài sandbox thành công |
| Build solution + AuthenticationTests | **PASS, 0 warning / 0 error**, artifacts `.artifacts/faculty-7b`; không dừng phiên Visual Studio đang dùng |
| Faculty offline | **38/38 PASS** sau khôi phục mutation; service + EF InMemory + MVC TestServer + synthetic Identity |
| Auth/Dashboard regression | **57/57 PASS**, gồm Login/Logout, role redirect/direct URL, cookie/HTTPS và data scope |
| Student regression | **35/35 PASS**, gồm CRUD/validation/linking/CSRF/soft delete/restore/academic preservation |
| UI Foundation regression | **7/7 PASS**, gồm branded shell, navigation/forms, role chooser/Logout |
| JavaScript | Syntax check đạt; **3/3 interaction checks** bằng Node/mock DOM: giữ nút conflict bị disabled, chống submit lặp, reset saving state và input invalid; không phải browser test |
| Model validation không kết nối DB | **PASS**: 15 tables, 113 columns, 15 PK, 18 FK, 19 indexes; 6 query translations; Identity/DI resolved; connection attempts=0 |
| NuGet audit solution + test runner | Exit 0, không báo package có lỗ hổng đã biết tại thời điểm kiểm tra; không nâng package |
| Native Faculty SELECT-only | **PASS**: target QUYTAMMM\QUYTAM/SIMSDb verified, 3 profiles (3 chưa xóa / 0 đã xóa), 5 assigned courses, 3 departments; **100 SELECT**, 0 blocked commands, 0 tracked entities |
| Native Student SELECT regression | **PASS**: 10 profiles, đọc 18 enrollment rows và 8 result rows; 3 departments; **115 SELECT**, 0 blocked commands, 0 tracked entities |
| Native SQL writes/rollback/locking/two-connection race | **NOT RUN / NOT VERIFIED**: chưa có test DB an toàn được xác nhận; không chạy thử trên SIMSDb |
| Browser visual/viewport/keyboard/console | **NOT VERIFIED**: kiểm tra inventory trả browsers=[] và “The browser access host is unavailable”; chỉ có chứng cứ rendered HTML/TestServer, không coi là kiểm chứng responsive |

Offline checks luôn kiểm tra SQL connection attempts=0 và không có dữ liệu nhạy cảm trong log. Dữ liệu viết trong tests là fixtures tổng hợp trong RAM, không sao chép SIMSDb. Test transaction double chỉ thay Begin/Commit boundary và tự từ chối provider khác EF InMemory; assignment predicate và FacultyStore thật vẫn chạy. Double **không chứng minh isolation, khóa, rollback hay FK/collation của SQL Server**.

Các ca 7B bao phủ: duplicate active/deleted/trim; validation độc lập MVC; relink/detach/disabled/wrong-role/shared account; multi-role có Student profile; legacy date/title/khoa; route overposting; stale NULL/non-NULL/EF competing-context save; course được gán sau GET và thay timestamp trước transaction; no-op; mọi conflict Restore; snapshot Course/FK/Enrollments/AcademicRecords; safe 500, quyền/CSRF/cookie bị thu hồi, search/sort/bounds/encoding/lookup và no tracking. Phân quyền, giao diện form và hành vi không bị đồng nhất với SQL native write PASS.

TDD đã quan sát RED route tests 0/4, bộ kiểm thử nghiệp vụ ban đầu 0/12, sau đó GREEN và mở rộng 38/38. Review đảo `deleted` thành `!deleted` ở assignment gate: **34/38, 4 FAIL đúng kỳ vọng**; source được khôi phục bằng bản byte gốc trong finally, build lại và **38/38 PASS**. Evidence local: `.artifacts/faculty-7b/mutation-result.json`, `mutation-output.txt` và `tools/SIMS.AuthenticationTests/obj/latest-*-result.json`. Không đảo điều kiện hoặc thử ghi trên SQL thật.

Native read runner dùng Windows Authentication + Encrypt, cấu hình ngoại lệ chứng chỉ Development local đã duyệt; xác minh server/database trước query nghiệp vụ, ApplicationIntent=ReadOnly **cùng command/SaveChanges guards**. Chỉ xuất aggregates và exception type/SQL number, không row PII/connection string/password/hash. Lần chạy sandbox ban đầu không kết nối được, chạy lại ngoài sandbox đạt; không giả PASS từ lần lỗi.

Các lệnh thực tế dùng từ root (không phải `dotnet test`, project kiểm thử hiện là executable harness):

```powershell
dotnet restore Project_SIMS.sln --artifacts-path .artifacts/faculty-7b
dotnet build Project_SIMS.sln --no-restore --artifacts-path .artifacts/faculty-7b
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/faculty-7b
dotnet build tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore --artifacts-path .artifacts/faculty-7b
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/faculty-7b --no-build --no-restore -- --faculty-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/faculty-7b --no-build --no-restore -- --offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/faculty-7b --no-build --no-restore -- --student-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/faculty-7b --no-build --no-restore -- --ui-foundation-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/faculty-7b --no-build --no-restore -- --faculty-database-read
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --artifacts-path .artifacts/faculty-7b --no-build --no-restore -- --student-database-read
dotnet restore tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj --artifacts-path .artifacts/faculty-7b
dotnet run --project tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj --artifacts-path .artifacts/faculty-7b --no-restore -- database/references/DatabaseScript.sql
node --check Frontend/SIMS.Web/wwwroot/js/features/management.js
node tools/SIMS.AuthenticationTests/management-form-tests.cjs
dotnet list Project_SIMS.sln package --vulnerable --include-transitive --format json
dotnet list tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj package --vulnerable --include-transitive --format json
```

## 6. Giới hạn và vấn đề còn tồn tại

1. Chưa xác nhận SQL test target có schema tương thích/quyền ghi/cleanup. Không tạo/clone database, sao chép PII, Migration/Seed hoặc chạy DML/rollback trên SIMSDb. Native SQL CRUD, transaction rollback, two-connection concurrency và locking vẫn cần môi trường thử riêng.
2. FacultyId/UserId chưa có UNIQUE constraint. Pre-check theo collation database giúp phát hiện dữ liệu đã có, **không thay constraint**; hai tiến trình hoặc writer ngoài có thể tranh chấp. Không tự thêm UNIQUE/index hoặc sửa dữ liệu trùng. EF InMemory không chứng minh collation/constraints SQL.
3. UpdatedAt phụ thuộc writer cập nhật timestamp, không thay RowVersion. Serializable bảo vệ assignment check trong transaction; writer ngoài vẫn có thể gán môn cho Faculty đã xóa sau commit nếu bỏ qua policy, vì schema hiện tại không có cross-table soft-delete constraint. Chưa đo locking/deadlock/hiệu năng tải thật; lỗi transaction trả safe failure, không báo thành công giả.
4. Chưa kiểm chứng viewport 320/768/1024/1440, keyboard, contrast tổng thể hoặc browser console. Source tái sử dụng responsive CSS/Bootstrap của UI Foundation; HTTP/Node không thay thế kiểm chứng trình duyệt hoặc cam kết WCAG/performance.
5. Title vẫn là một chuỗi tự do, tên/email thuộc Identity, chưa có lớp học phần/phân công theo kỳ/lịch sử hoặc chức năng gỡ/chuyển phân công. Trường hợp bị chặn Delete phải xử lý phân công bằng quy trình được duyệt riêng; không mở thêm CRUD để vượt gate.

FB-02 được cập nhật đã triển khai trong phạm vi 7B, FB-10 thêm bộ lọc Faculty; các backlog khác tiếp tục chờ đặc tả/duyệt riêng. Không triển khai Faculty self-service mới, Course CRUD, lớp học phần, Import/Export hoặc Authentication mới. **Hoàn thành 7B và dừng.**
