# Đặc tả Bước 7B — Faculty Management cho Administrator

Ngày lập: **31/10/2026 (Asia/Saigon)**. **ĐÃ ĐƯỢC NGƯỜI DÙNG PHÊ DUYỆT VÀ TRIỂN KHAI.** Không tạo lại spec hoặc yêu cầu duyệt lại. Gate SQL write tests giữ nguyên. Trạng thái bàn giao: [faculty-management-7b.md](../reports/features/faculty-management-7b.md).

## 1. Mục tiêu, stack và phạm vi

Xây một module quản lý vòng đời hồ sơ Faculty tại `/Admin/Faculties`: List/search/Department filter/sort/pagination, Details, Create/Edit, Soft Delete/Restore, liên kết Identity hiện có và xem môn đang được phân công qua Course.AssignedFacultyId. Người sử dụng là Administrator.

Giữ ASP.NET Core MVC 8/Razor, EF Core/Identity 8.0.22, Bootstrap local 5.1.0 và bốn project Clean Architecture hiện có. Dùng design system 6B/7A, Application service/DTO/ports, EF ở Persistence, Controller mỏng. Code được xây mới theo project, không lấy source CRUD mẫu của giảng viên.

Không thay schema/kiểu dữ liệu/FK/index; không Migration/EnsureCreated/Migrate/Seed; không tự tạo account/password/role. Không tạo lớp học phần, phân công mới, gỡ/chuyển phân công, Course CRUD, nhập điểm, Import/Export hoặc các tính năng Authentication mới. Môn học/phân công chỉ đọc trong 7B.

## 2. Hiện trạng trước triển khai và căn cứ đã rà soát

- Đã đọc AGENTS/README/plan/todo, SRS/SDD, database design/Persistence docs, DDL Faculty/Course, entities/mapping, Identity, Faculty Dashboard, Student Management service/contracts/ViewModels/partials và test runner.
- Faculties có đúng: Id GUID, UserId nullable nvarchar(450), FacultyId string nvarchar(max), Title string nvarchar(max), HireDate datetime2, DepartmentId GUID, CreatedAt, UpdatedAt nullable, IsDeleted. Không có cột họ tên/email, Degree, ngày sinh, trạng thái hợp đồng hoặc RowVersion.
- Id mới là PK; FacultyId là mã nghiệp vụ. Course.AssignedFacultyId là FK nullable GUID tới Faculties.Id, không phải mã string. Department FK NO ACTION; UserId FK SET NULL; Course–Faculty không cascade delete.
- FacultyId/UserId chưa UNIQUE; liên kết Identity–Faculty theo schema là nullable 1:N, không được lấy profile đầu tiên để che dữ liệu trùng. Title chưa có enum/danh mục học vị; không suy diễn quy tắc từ seed.
- Họ tên/email nằm trong AppUser. Hiện Faculty Dashboard hiển thị Title với nhãn “Chức danh”; module mới cần nhãn rõ thay vì giả định đã có hai trường học hàm/học vị.
- Phân công chỉ ở Course, chưa gắn lớp/học kỳ/lịch sử. “Môn được phân công” không đồng nghĩa “lớp đang dạy trong học kỳ hiện tại”. Không dùng Semester.IsActive để suy ra tính hiệu lực của một Course.AssignedFacultyId.
- 7A đã có pattern validate hai tầng, safe UserId linking, UpdateAt concurrency, route Id tường minh, local ReturnUrl, CSRF, PRG, error/empty states. Các thành phần pagination/error/layout/CSS phù hợp để chia sẻ; các luật Student không được sao chép thành luật Faculty.
- Shared shell hiện có ManagingStudents bool, StudentPagination và partial/CSS/JS mang tên Student. Chưa có AdminFacultiesController hoặc Faculty Management views/routes. FacultyController hiện phục vụ `/Faculty/Dashboard`, phải giữ nguyên quyền tự xem của Faculty.
- Workspace chưa là Git repository. Chưa có database thử ghi được người dùng xác nhận an toàn. Browser và SQL write verification còn hạn chế ở lần bàn giao 7A; không coi là đã được giải quyết trong 7B.

Nguồn local: [SRS](../requirements/SRS.md), [SDD](../architecture/SDD.md), [DatabaseScript](../../database/references/DatabaseScript.sql), [database-design](../architecture/database-design.md), [persistence-layer](../architecture/persistence-layer.md), [7A report](../reports/features/student-management-7a.md), [feedback backlog](../requirements/lecturer-feedback-backlog.md). SQL chỉ được đọc như tài liệu, không thực thi.

## 3. Những chính sách đã được phê duyệt

Người dùng đã phê duyệt các quyết định sau cho 7B:

1. **Tên/email chỉ đọc từ Identity.** Create được để UserId trống; lúc đó hiển thị “Chưa liên kết tài khoản” / “Chưa có họ tên”. Không thêm cột hoặc nhét họ tên vào Title. Không sửa tên/email Identity tại module này.
2. **Title dùng nhãn “Học vị / chức danh (Title)”.** Giữ một chuỗi tự do, required, không tự tạo enum, không tách Degree/AcademicRank hoặc tự chuyển giá trị có sẵn.
3. **Mã FacultyId bất biến sau Create**, không tái sử dụng cả mã đã xóa mềm. Trim mã khi tạo; kiểm tra trùng theo collation SQL thực tế trên cả active/deleted profiles, loại chính PK Id khi kiểm tra. Không hứa tìm kiếm không dấu hoặc áp quy tắc hoa/thường khác SQL.
4. **Giới hạn ứng dụng:** mã mới 1–64 ký tự sau trim; Title mới/thay đổi 1–128; search tối đa 128; UserId tối đa 450; PageSize 10/20/50. Không đổi nvarchar(max) hoặc truncate dữ liệu. Mã legacy dài vẫn đọc/sửa các trường khác; Title legacy dài được giữ nguyên khi không đổi.
5. **HireDate bắt buộc, phải là ngày hợp lệ và khác DateTime.MinValue.** Cho phép ngày tuyển dụng tương lai để lưu hồ sơ dự kiến; không suy ra trạng thái đang công tác từ ngày này. Không đặt tuổi tối thiểu hoặc kiểm tra DOB vì Faculty không có cột DOB. Form dùng ngày lịch, không đổi ngày qua UTC; timestamps server dùng UTC.
6. **Identity linking tùy chọn, chỉ gắn lần đầu** khi Create hoặc Edit profile chưa gắn. User phải tồn tại, IsActive=true, có Faculty role, chưa gắn với bất kỳ Faculty khác kể cả đã xóa mềm. Tài khoản có thêm Student/Administrator role vẫn hợp lệ; có Student profile không tự làm user bị loại. Đã gắn UserId thì không đổi/tách trong 7B.
7. **Chặn Soft Delete nếu còn Course chưa xóa mềm đang gán Faculty này.** Không gỡ phân công để làm phép xóa thành công. Course đã xóa mềm vẫn giữ AssignedFacultyId và không chặn xóa Faculty; Details có thể xem chúng ở bộ lọc phù hợp. Không kiểm tra học kỳ để gọi Course là “đang dạy”.
8. **Restore** kiểm tra mã không trùng, Department còn khả dụng, user liên kết vẫn active/có Faculty role/không dùng chung Faculty khác. UserId=NULL vẫn được restore. Không tự gán lại hoặc chuyển môn; các FK đã có giữ nguyên. Có môn đang gán không tự là xung đột Restore.

Quy tắc chặn xóa ở mục 7 đã được duyệt và hiện thực bằng kiểm tra lại trong transaction Serializable; bảo toàn phân công luôn bắt buộc.

## 4. Hành vi chức năng và tiêu chí kiểm tra

### 4.1. List

- `/Admin/Faculties`, mặc định Status=active, Sort=code tăng dần, Page=1/PageSize=20. Trạng thái giao diện là “Chưa xóa”/“Đã xóa mềm”, không gọi IsDeleted=false là hợp đồng đang có hiệu lực.
- Search theo mã, tên ghép FirstName/LastName, email Identity và Title. Left join để không làm mất Faculty chưa gắn user hoặc tài khoản không khả dụng. Query tham số hóa; ký tự %, _, [ được xử lý như dữ liệu tìm kiếm, không thành SQL/dynamic sort.
- Filter Department và active/deleted/all; Department đã xóa có nhãn đọc riêng. Không ẩn âm thầm profile có khoa/user lỗi.
- Sort allowlist code/name/email/title/hireDate/department, hai chiều; xử lý NULL và thêm Id làm tie-breaker. Count/filter/sort/page ở database; clamp page vượt cuối, không overflow Skip; không tải hết rồi phân trang trong RAM.
- Cột: mã, họ tên, email, học vị/chức danh, ngày tuyển dụng, khoa, trạng thái hồ sơ và thao tác. Link View/Edit/Delete cho hồ sơ chưa xóa, View/Restore cho đã xóa. Nếu biết không được xóa thì hiển thị lý do rõ; POST vẫn kiểm tra lại.
- Giữ search/filter/sort/page size trong pagination và link quay lại; đổi bộ lọc/sort về trang 1. Empty state phân biệt không có dữ liệu và không khớp bộ lọc.

### 4.2. Details và môn được phân công

- Tra cứu theo PK GUID Id. Hiển thị mã, tên/email từ Identity, Title, HireDate, Department, IsDeleted, CreatedAt/UpdatedAt và trạng thái liên kết.
- Tài khoản disabled/thiếu Faculty role hoặc được gắn nhiều Faculty có cảnh báo; không sửa Identity hoặc dùng FirstOrDefault làm profile thay thế.
- Môn học lấy đúng `Course.AssignedFacultyId == Faculty.Id`; không dùng FacultyId string/UserId do query string gửi để chọn phân công.
- Bảng môn: mã, tên, tín chỉ, khoa sở hữu môn và trạng thái xóa. Default courseStatus=active, hỗ trợ deleted/all, phân trang 20 dòng với count đầy đủ và Id tie-breaker. Faculty đã xóa vẫn xem Details/các FK đang lưu được.
- Khoa của môn khác khoa Faculty không tự là dữ liệu sai: chưa có quy tắc cấm phân công liên khoa. Khoa liên quan không khả dụng có nhãn; không bỏ dòng để che môn đang gán.
- Có tổng số môn chưa xóa và tổng số môn được gán đang lưu, phục vụ xác nhận Delete. Counts không phải sĩ số lớp/số lớp đang giảng dạy. Không thêm link thao tác phân công hoặc Course Edit chưa tồn tại.
- Id không tồn tại trả friendly 404; SQL/read failure trả trạng thái lỗi, không giả danh sách rỗng/số 0.

### 4.3. Create/Edit

- ViewModel/command riêng: Create nhận Code, Title, HireDate, DepartmentId và UserId tùy chọn. Edit nhận Title/HireDate/DepartmentId, UserId chỉ khi gắn lần đầu, và expected UpdatedAt. Id luôn từ `[FromRoute]`; Code ở Edit chỉ hiển thị thông tin gốc.
- Validation DataAnnotations/client hỗ trợ thao tác; Application service kiểm tra độc lập required/length/date/khoa/code/link. POST nhận lỗi form phải giữ input, nạp lại options và hiển thị summary + inline errors tiếng Việt.
- Department phải tồn tại/chưa xóa khi Create, đổi khoa hoặc Restore. Edit được giữ nguyên khoa cũ đã xóa kèm cảnh báo, không gán mới sang khoa không khả dụng. Đổi khoa không cập nhật DepartmentId hoặc AssignedFacultyId của các Course.
- Lookup user riêng cho Administrator: query 3–128 ký tự, tối đa 20 kết quả có thứ tự ổn định, chỉ Id/name/email cần chọn. Role Faculty là điều kiện server cố định; không nhận role filter để nới quyền từ client.
- Khi gắn user, thông báo user sẽ được đọc dữ liệu Faculty Dashboard của profile này theo phân công. POST kiểm tra lại điều kiện ngay cả khi user không có trong lookup GET hoặc vừa bị đổi role/disabled.
- Nếu user đã liên kết nay bị disabled/đổi role, Edit hồ sơ khác vẫn được khi giữ đúng UserId; không reset password, gán role, thay lockout hoặc tạo account. Không gắn theo email có thể trùng bằng cách lấy user đầu tiên.
- Create chỉ thêm một Faculty với Guid/CreatedAt UTC/UpdatedAt=NULL/IsDeleted=false do server cấp. Edit giữ Code, PK, CreatedAt và quan hệ phân công. Không attach navigation graph từ request.
- Overposting IsDeleted/FacultyId/CreatedAt/AssignedCourses/Courses/role bị bỏ qua hoặc từ chối theo request shape; không thay đổi Faculty khác khi form gửi Id khác route.
- Success chỉ sau save thật, POST/Redirect/GET + flash message; no-op Edit không cập nhật timestamp. HireDate giữ time component cũ nếu calendar date không đổi, không chuẩn hóa hàng loạt ngày legacy.

### 4.4. Soft Delete/Restore và cạnh tranh dữ liệu

- GET chỉ hiển thị xác nhận: profile, số môn còn gán, lý do bị chặn và Cancel. POST có anti-forgery mới được thay đổi dữ liệu.
- Soft Delete chỉ đổi Faculty.IsDeleted=true/UpdatedAt. Nếu còn Course.IsDeleted=false gán Faculty thì trả conflict 409, không đổi profile/course/user; không tự đặt AssignedFacultyId=NULL hoặc xóa/đổi Course.
- Kiểm tra phân công phải làm lại khi POST và ràng buộc với phép lưu trong Persistence (conditional write hoặc transaction phù hợp), không dựa riêng snapshot/count từ trang GET. Phải có test trường hợp có phân công phát sinh giữa xác nhận và lưu. Hiện thực trong FacultyStore.ChangeStateAsync bằng transaction Serializable; xem báo cáo kết quả và giới hạn native SQL.
- Course đã soft delete vẫn giữ FK, nội dung/UpdatedAt/IsDeleted nguyên vẹn khi Faculty được xóa hoặc restore. Không sửa Enrollment/AcademicRecord, không tạo/xóa/gán lại lớp/môn.
- Restore kiểm tra §3.8, xung đột trả 409 giữ nguyên IsDeleted=true; không sửa code/khoa/user/phân công để vượt kiểm tra. Hồ sơ thiếu prerequisite hợp lệ có thể chưa restore được; xử lý prerequisite thuộc module/quy trình được duyệt riêng.
- Delete profile đã xóa/Restore profile chưa xóa là no-op; không đổi timestamp. Edit profile đã xóa bị 409, cần restore trước. Record không tồn tại trả 404.
- Dùng Faculty.UpdatedAt hiện có làm EF concurrency token, tương tự 7A; chỉ đổi EF metadata, không thêm RowVersion/cột. POST dùng expected value gốc gồm cả NULL; mọi mutation thật cấp timestamp mới. Stale form/row thay đổi trong khi save trả 409, không retry ghi đè; Edit giữ input và có đường tải bản mới.
- UpdatedAt của Faculty không tự phát hiện Course đổi phân công, nên cần gate phân công riêng khi Delete. Nó cũng không bảo đảm phát hiện writer ngoài không cập nhật timestamp. FK không cấm gán Course cho Faculty đã xóa mềm; writer ngoài bỏ qua policy sau khi Delete commit vẫn là rủi ro chưa thể loại bằng schema hiện tại.
- Pre-check trùng mã/UserId trên cả active/deleted là bắt buộc, **không thay UNIQUE constraint**; có race giữa nhiều tiến trình/writer ngoài. Không tự thêm constraint/index hoặc sửa dữ liệu trùng để test đạt. Dữ liệu code trùng cũ có thể chặn Edit/Restore.

## 5. Kiến trúc, cấu trúc và tái sử dụng

| Thành phần | Trách nhiệm |
| --- | --- |
| `Backend/SIMS.Application/Faculties/` | Faculty DTO/commands/query/result, IFacultyManagementService, service/use cases và ports hẹp cho query/store/link/delete gate |
| `Backend/SIMS.Persistence/Faculties/` | EF projection/aggregate/join, validation lookups, chỉ lưu Faculty và ràng buộc Delete với assignment check |
| `FacultyConfiguration.cs` + DI registrations | Chỉ thêm concurrency metadata UpdatedAt và scoped services, giữ nguyên schema mappings |
| `Frontend/SIMS.Web/Controllers/Management/AdminFacultiesController.cs` | HTTP/authorization/model state/PRG/status; tách khỏi FacultyController self-Dashboard |
| `Frontend/SIMS.Web/Models/Faculties/`, `Views/AdminFaculties/` | List/Details/Create/Edit/Confirm và view models/links phù hợp Faculty |
| Shell/navigation, shared partials/assets | Dùng chung management context/layout/pager/error summary/tokens, tránh thêm một bool/nhánh copy riêng cho mỗi module |
| `tools/SIMS.AuthenticationTests/` | Faculty service/query/HTTP/security/preservation/safety suites, giữ các suite 6A/6B/7A |
| `docs/reports/features/faculty-management-7b.md`, README/docs/tasks/backlog | Báo cáo kết quả/file/giới hạn sau triển khai; cập nhật phạm vi FB-02 |

Application chỉ tham chiếu Domain, không chứa EF, IQueryable, AppUser/UserManager hoặc MVC types. Persistence tham chiếu Application/Domain; Web là composition root. Không cần project/dependency/generic CRUD framework mới.

Tái sử dụng theo trách nhiệm: paging/error/notice presentation, management shell/nav, CSS tokens và submit/lookup interaction an toàn có thể chia sẻ. Giữ Faculty commands/validation/delete-assignment policy riêng. Không đổi tên Student rồi copy toàn bộ lớp/view hoặc đưa business rules vào generic Controller. Regression phải chứng minh phần shared extraction giữ hành vi Student Management.

Code style theo repo: nullable/implicit usings bật, tên rõ nghĩa, async/CancellationToken, guard clauses, LINQ tham số hóa, AsNoTracking cho đọc. Ví dụ contract minh họa (chưa được tạo):

```csharp
namespace SIMS.Application.Faculties;

public interface IFacultyManagementService
{
    Task<FacultyListPage> GetListAsync(FacultyListQuery query, CancellationToken cancellationToken);
    Task<FacultyDetails?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
    Task<FacultyMutationResult> CreateAsync(CreateFacultyCommand command, CancellationToken cancellationToken);
}
```

Edit/Delete/Restore có command/result phân biệt Saved/Unchanged/Invalid/Missing/Conflict. Query DTO không làm request ghi; Courses/AssignedFacultyId không xuất hiện trong allowlist command Faculty.

## 6. Routes và ranh giới bảo mật

| Method | Route | Hành vi |
| --- | --- | --- |
| GET | `/Admin/Faculties` | List/search/filter/sort/page |
| GET | `/Admin/Faculties/{id:guid}` | Details + assigned courses chỉ đọc |
| GET/POST | `/Admin/Faculties/Create` | Form/thêm Faculty |
| GET/POST | `/Admin/Faculties/{id:guid}/Edit` | Form/sửa trường cho phép |
| GET/POST | `/Admin/Faculties/{id:guid}/Delete` | Xác nhận/xóa mềm khi không có xung đột |
| GET/POST | `/Admin/Faculties/{id:guid}/Restore` | Xác nhận/khôi phục |
| GET | `/Admin/Faculties/Accounts` | Lookup Faculty-role user hiện có |

- Toàn Controller và lookup cần `[Authorize(Roles = DashboardRoutes.Administrator)]`; Faculty/Student đơn lẻ trực tiếp GET/POST đều 403, anonymous challenge Login. Multi-role chứa Administrator hợp lệ; không dùng tên role `Admin` khác dữ liệu hiện có.
- Anti-forgery trên tất cả POST; thiếu/sai token trả 400 trước use case ghi. GET không mutation. Route Id tường minh, GUID/query/enum/sort/page/length kiểm tra; client role hoặc navigation không quyết định quyền.
- Request → MVC → Application → SQL là các ranh giới không tin cậy. Tài sản: hồ sơ, PII Identity, phân công và học vụ. Abuse cases phải kiểm tra: Faculty tự gọi CRUD/lookup, POST Id giả, navigation graph/cờ giả, relink user để lấy học vụ, xóa Faculty đang có môn và form stale.
- Encode Razor, không Html.Raw/innerHTML dữ liệu người dùng; sort allowlist, query parameterized, ReturnUrl local-only. No-store cho trang/JSON PII; log chỉ loại lỗi/correlation/action, không request payload/search/email/password/hash/token/connection string.
- Lỗi SQL không trả stack trace hoặc exception message ra UI; không biến mọi DbUpdateException thành “trùng mã” hoặc success. Conflict có thông báo riêng, lỗi hạ tầng 500/503 phù hợp.
- Cookie/IsActive/role revocation/Logout, HTTPS, Windows Authentication SQL và TLS local Development hiện có được giữ nguyên, không nới policy để test dễ hơn.

## 7. UI contract

Giữ design system navy/blue/system font/spacing/focus/SVG/Bootstrap của 6B/7A. Admin sidebar có Students và Faculties, active đúng route; Dashboard link về `/Admin/Dashboard`, không dùng anchor #overview của trang khác. Title/breadcrumb/footer phản ánh module; menu chưa có vẫn disabled, không tạo link giả sang phân công/lớp học phần.

List có primary action Thêm giảng viên, bảng dễ đọc, search/filter gọn, status bằng chữ và pagination. Details có nhóm hồ sơ/Identity/môn phân công; Title dùng đúng nhãn đã duyệt. Create/Edit có label/hint/required, summary focusable có link tới field lỗi, inline errors; lookup/cancel không vô tình submit form. Delete/Restore là trang xác nhận có Cancel, không phụ thuộc JS để kiểm tra quyền/xung đột.

Có loading khi request thật, empty state có hướng dẫn, success sau save, conflict/error không mất input. Kiểm tra 320/768/1024/1440 px; form/filter mobile một cột, bảng cuộn trong wrapper, không tràn toàn trang; keyboard/focus/aria labels/th/caption/pagination-current/contrast/reduced-motion như 7A. Không thêm UI library, CDN hoặc hệ màu mới.

## 8. Testing strategy và commands

Dùng TDD RED/GREEN/refactor theo hành vi, test synthetic trong RAM, Application ports fake có state và HTTP TestServer; EF InMemory chỉ là test double. Không nạp/copy PII từ SIMSDb. Các test phải kiểm tra kết quả/state/snapshot, không chỉ số lần gọi method.

| Nhóm | Acceptance cases bắt buộc |
| --- | --- |
| List/Details | Search code/name/email/Title, UserId NULL, Department/status, 6 sort hai chiều/NULL/tie-breaker/page bounds, đúng GUID, no tracking, friendly 404 |
| Assigned courses | Chỉ AssignedFacultyId đúng profile; active/deleted/all, 20-row pages/full counts, department unavailable/cross-department, không suy diễn class/semester |
| Create/Edit | Required/trim/length/HireDate/khoa, code trùng active/deleted, code bất biến, server Guid/timestamps, legacy Title/date, chỉ trường được phép |
| Identity | First link hợp lệ, Faculty role/multi-role, disabled/missing/wrong-role/shared Faculty active/deleted, Student profile không tự cấm, relink/detach bị chặn; không tạo user/password/role |
| Delete conflict | Còn Course chưa xóa bị 409; phân công phát sinh sau GET vẫn bị chặn tại write gate; course thuộc khoa đã xóa vẫn tính gate; không gỡ FK để thành công |
| Delete/Restore preservation | Faculty không có môn chưa xóa xóa/restore được; Course đã xóa giữ FK; snapshot Course/AssignedFacultyId và Enrollments/AcademicRecords giữ nguyên; no-op không timestamp mới |
| Restore conflict | Duplicate code/user kể cả deleted, khoa/user không khả dụng, stale profile; giữ IsDeleted và phân công nguyên vẹn khi bị từ chối |
| Security | Anonymous/Admin/Student/Faculty/multi-role, direct GET/POST/lookup, CSRF thiếu/sai, cookie revoked/inactive, route Id overposting, graph/cờ giả, XSS/SQL/sort/ReturnUrl, no-store, safe logs/errors |
| Concurrency | UpdatedAt NULL/non-NULL, hai stale forms/competing contexts; phân biệt Faculty token và cross-table assignment gate |
| Regression/shared UI | Chạy lại 35 tests 7A và 57 Auth/Dashboard hiện có; Student nav/paging/forms/linking/Logout giữ đúng sau extraction |
| Safety | Offline SQL attempts=0; SQL write target thiếu/sai/SIMSDb/system DB bị từ chối; không fallback production connection |

Chỉ PASS các trường hợp thực sự chạy; bổ sung mutation thử đảo một điều kiện quyền/delete gate trong offline, khôi phục source và chạy lại. Không dùng mutation/write/transaction rollback trên SIMSDb.

Commands từ root; lệnh isolated thực tế và kết quả có trong báo cáo bàn giao:

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj
dotnet build tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --student-offline
dotnet run --project tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj --no-restore -- database/references/DatabaseScript.sql
dotnet list Project_SIMS.sln package --vulnerable --include-transitive
dotnet list tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj package --vulnerable --include-transitive
```

Hai mode 7B đã bổ sung và thực thi (offline và native SELECT-only):

```powershell
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --faculty-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --faculty-database-read
```

SQL reads thật nếu chạy phải dùng target verified + SELECT-only/SaveChanges guards, chỉ xuất aggregates; không dùng kết quả SELECT để nói CRUD native đã PASS. SQL write/rollback/FK/transaction/collation/two-connection race cần **database thử nghiệm riêng đã được chủ sở hữu xác nhận rõ server/database/quyền ghi/cleanup**, có schema tương thích chuẩn bị độc lập và fixtures tổng hợp. Không tự tạo/clone schema, Migration/Seed hoặc sao chép dữ liệu thật. Chưa có target thì SKIP/BLOCKED trước connect/DML, không dùng SIMSDb kể cả rollback.

Browser write flows cũng chỉ trên test host RAM/SQL test được xác nhận; instance Development mặc định đang trỏ SIMSDb không được dùng để bấm thử ghi. Khi browser host không khả dụng ghi NOT VERIFIED cho visual/viewport/keyboard/console, không thay bằng HTTP 200. SRS mục tiêu tải trang trong 2 giây cần đo với workload cụ thể, chưa cam kết từ schema hoặc unit test.

## 9. Boundaries và tiêu chí bàn giao

**Luôn làm:** Clean Architecture/DTO allowlist/server authorization/anti-forgery; giữ course assignments và học vụ; AsNoTracking/projection/bounded queries; preserve legacy data; synthetic tests; review correctness/readability/architecture/security/performance; cập nhật báo cáo file/routes/commands/bằng chứng và backlog FB-02.

**Cần xác nhận riêng:** test SQL target trước write integration; mọi đề xuất vượt phạm vi 7B. Đặc tả và các chính sách §3 đã được người dùng duyệt; implementation plan đã thực hiện.

**Không làm:** đổi schema/index/type/FK, Migration/EnsureCreated/Migrate/Seed, write tests SIMSDb, copy dữ liệu nhạy cảm, hard delete Faculty, đổi/xóa/gán lại Course, tạo account/mật khẩu/role, lớp học phần/phân công mới/CRUD khác hoặc các backlog chưa được yêu cầu.

Bàn giao khi code/use cases/UI ở §4/6 hoạt động, các test thực hiện được đều đạt và build 0 warning/error; báo cáo rõ native SQL write/browser/concurrency nào chưa kiểm chứng. Không bỏ guard, skip test âm thầm hoặc hạ yêu cầu để báo PASS.

## 10. Trạng thái bàn giao

Người dùng đã phê duyệt đặc tả và yêu cầu hoàn thành nội bộ. Code 7B, automated tests và tài liệu đã triển khai theo phạm vi trên. Kết quả thực thi, danh sách file và giới hạn SQL write/browser xem [faculty-management-7b.md](../reports/features/faculty-management-7b.md). Không yêu cầu duyệt lại spec; giữ nguyên gate database thử riêng trước mọi native write test. Dừng tại 7B, không mở lớp học phần hoặc chức năng phân công mới.
