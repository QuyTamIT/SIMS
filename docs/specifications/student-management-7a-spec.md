# Đặc tả Bước 7A — Student Management cho Administrator

**Trạng thái: đã triển khai theo phê duyệt của người dùng.** Không tạo lại đặc tả hoặc yêu cầu duyệt lại. Gate SQL write test giữ nguyên: chưa có test database được xác nhận, nên nhánh đó SKIP. Kết quả và giới hạn kiểm tra nằm tại [student-management-7a.md](../reports/features/student-management-7a.md).

## 1. Mục tiêu và phạm vi

Administrator quản lý vòng đời hồ sơ Student: List, Details, Create, Edit, Soft Delete và Restore trong ứng dụng MVC/Razor hiện có. Đây là một module quản lý hồ sơ; tìm tài khoản liên kết, đọc học vụ và điều hướng Dashboard là các phần hỗ trợ của cùng module. Không xây User Management, Faculty Management hoặc quy trình học vụ khác.

Thành công là Administrator thực hiện được các thao tác đúng validation/quyền; học vụ được bảo toàn; danh sách và form dễ sử dụng trên desktop/tablet/mobile; báo cáo phân biệt các kiểm tra thực sự chạy với SKIP/NOT VERIFIED.

Không sửa schema/kiểu dữ liệu/index/FK của SIMSDb, không Migration/EnsureCreated/Migrate hoặc chạy SeedData/SeedExtra. Không tạo tài khoản, mật khẩu, role, tính lại GPA/CPA, sửa Enrollments/AcademicRecords hoặc xóa vật lý Student.

## 2. Căn cứ và hiện trạng đã kiểm tra

- Đã đọc [AGENTS.md](../../AGENTS.md), [README](../../README.md), [plan](../tasks/plan.md), [todo](../tasks/todo.md), [SRS §3.1](../requirements/SRS.md), [SDD](../architecture/SDD.md), [database-design](../architecture/database-design.md), [Domain](../architecture/domain-entities.md), [Persistence](../architecture/persistence-layer.md), DDL và source liên quan. Không thực thi các file SQL tham chiếu.
- Stack giữ nguyên: C#/.NET 8, ASP.NET Core MVC, EF Core/Identity 8.0.22; Bootstrap local 5.1.0. Bốn project production giữ hướng tham chiếu hiện có; không thêm Infrastructure, MediatR, AutoMapper, FluentValidation hoặc generic repository chỉ để khớp sơ đồ tham khảo trong SDD.
- Role kỹ thuật là **Administrator**, không tạo role `Admin` từ cách gọi tắt trong SRS/SDD.
- `Students.Id` là PK GUID. `Students.StudentId` là mã nghiệp vụ string khác với `Enrollments.StudentId`/`AcademicRecords.StudentId`, vốn là FK GUID tới `Students.Id`.
- Students chỉ có Id, UserId?, StudentId, DateOfBirth, Address, EnrollmentDate, DepartmentId, CreatedAt, UpdatedAt?, IsDeleted. **Không có cột họ tên/email**. Họ tên đang hiển thị theo `AppUser.FirstName + " " + AppUser.LastName`; email thuộc Identity.
- StudentId/Address là `nvarchar(max)`; UserId là `nvarchar(450)` nullable; ngày là `datetime2`. Không có DEFAULT GUID/timestamp, UNIQUE StudentId/UserId, RowVersion hoặc global query filter. Cần sinh Id/thời gian và lọc IsDeleted tường minh trong mã.
- DepartmentId bắt buộc, FK NO ACTION. UserId FK SET NULL và không UNIQUE, nên dữ liệu cũ có thể có nhiều hồ sơ cùng user. AcademicRecords có FK CASCADE từ Student; tuyệt đối không gọi Remove/Delete Student để tránh mất lịch sử.
- 6A/6B đã có cookie/IsActive/role validation, CSRF Login/Logout, role routing, Dashboard read-only queries và design system. Sidebar Students đang disabled; layout/footer hiện mô tả chế độ chỉ đọc, cần nội dung phù hợp riêng cho module quản lý.
- Công cụ hiện có là executable `tools/SIMS.AuthenticationTests`, dùng MVC TestServer + fixtures InMemory; không phải xUnit/VSTest project. Kết quả 57/57 của 6B là lịch sử, chưa chứng minh Student Management.
- Workspace chưa là Git repository. Chưa có tên/server/quyền sở hữu database ghi thử được người dùng xác nhận an toàn trong phiên này. Không dò credentials, sao chép dữ liệu thật hoặc mở kết nối SQL để soạn đặc tả.

## 3. Các quyết định đã được duyệt

Các quy tắc dưới đây đã được người dùng duyệt cho 7A, không phải quy định học vụ suy ra từ seed:

1. **Họ tên/email chỉ đọc từ Identity.** Hồ sơ chưa liên kết hiển thị “Chưa liên kết tài khoản” và “Chưa có họ tên”; vẫn được tạo hồ sơ với các trường Student hiện có. Không dùng Address hoặc trường khác để lưu tên, không thêm cột và không sửa FirstName/LastName/Email trong module này.
2. **Mã sinh viên bất biến sau Create.** Edit không nhận StudentId, Id hoặc quan hệ học tập từ client. Cho sửa DateOfBirth, Address, EnrollmentDate và DepartmentId; đổi khoa không sửa các FK/học vụ đã có.
3. **Liên kết tài khoản tùy chọn, chỉ gắn lần đầu.** Create hoặc Edit hồ sơ chưa gắn user có thể chọn một Identity user hiện có, IsActive=true, có role Student và chưa gắn với bất kỳ hồ sơ Student khác, kể cả đã xóa mềm. Multi-role có Student vẫn hợp lệ. POST kiểm tra lại, không tin danh sách lựa chọn từ GET. Khi UserId đã có, không đổi/tách trong Edit; chuyển chủ thể truy cập học vụ cần đặc tả riêng.
4. **Không tái sử dụng mã đã xóa mềm.** Kiểm tra StudentId trên toàn bộ Students, loại chính Id khi Edit/Restore. Trim đầu/cuối; phép so sánh mã và tìm kiếm theo collation SQL thực tế, không tự hứa tìm không dấu hoặc phân biệt hoa/thường khi chưa kiểm tra. Không tự chuẩn hóa/batch sửa mã cũ.
5. **Giới hạn kỹ thuật ở ứng dụng:** StudentId mới 1–64 ký tự sau trim; Address mới/thay đổi 1–1000; search tối đa 128; Account UserId tối đa 450. Đây không phải thay đổi kiểu/cột DB. Không cắt chuỗi âm thầm. Giá trị legacy dài hơn giới hạn vẫn đọc được; Edit không buộc đổi mã bất biến, và cho giữ Address cũ nguyên vẹn nếu không sửa.
6. **Ngày:** bắt buộc DOB/EnrollmentDate hợp lệ; DOB không sau ngày hiện tại; EnrollmentDate không trước DOB. Chưa đặt tuổi tối thiểu/tối đa hoặc cấm ngày nhập học trong tương lai. Form dùng ngày lịch; không chuyển DOB qua UTC làm lệch ngày. CreatedAt/UpdatedAt do server gán UTC.
7. **Xóa mềm chỉ tác động Student.** Không khóa/xóa Identity user, role, Enrollment hoặc AcademicRecord. Restore giữ nguyên Id, CreatedAt, UserId và học vụ, kiểm tra lại mã/khoa/liên kết để không tái kích hoạt hồ sơ xung đột.
8. **Ghi thử SQL chỉ trên database riêng đã được xác nhận.** Khi chưa có, vẫn có thể triển khai/test nghiệp vụ bằng fixtures tổng hợp trong RAM sau duyệt, nhưng SQL write integration và browser write flow phải ghi SKIP/BLOCKED; không báo hoàn tất các phép thử này.

## 4. Hành vi chức năng

### 4.1. List

- Route `/Admin/Students`; mặc định hồ sơ chưa xóa, sắp xếp StudentId tăng dần, page=1, pageSize=20. Cho pageSize 10/20/50; không cho giá trị tùy ý hoặc tải hết dữ liệu.
- Search theo StudentId, họ tên ghép FirstName/LastName và email của user liên kết. Left join/projection để hồ sơ chưa gắn user không bị mất khỏi kết quả. Từ khóa được trim và truy vấn tham số hóa; ký tự `%`, `_`, `[` không biến thành SQL/dynamic sort ngoài ý muốn.
- Filter Department và trạng thái `active`, `deleted`, `all`. Department đã xóa vẫn có thể nhận diện trong dữ liệu/filter đọc, với nhãn cảnh báo. Không coi IsDeleted=false là bằng chứng sinh viên “đang học” hay “đủ điều kiện học”.
- Sort allowlist: mã, họ tên, email, khoa, ngày nhập học; tăng/giảm. Mọi sort có tie-breaker Id, xử lý tên/email NULL ổn định. Count/filter/sort/Skip/Take chạy ở database; page vượt cuối được điều chỉnh hoặc trả empty state có đường về trang hợp lệ, không overflow Skip.
- Cột: mã, họ tên, email liên kết, khoa, ngày nhập học, trạng thái hồ sơ, thao tác. Không đưa DOB/địa chỉ vào bảng khi không cần. Liên kết thiếu/không khả dụng có nhãn rõ.
- Hồ sơ chưa xóa có View/Edit/Delete; hồ sơ đã xóa có View/Restore. Giữ search/filter/sort khi phân trang, đổi sort và quay lại danh sách. Bộ lọc mới đưa về trang 1.

### 4.2. Details

- Đọc theo PK Id, không theo mã nghiệp vụ có thể trùng. Hiển thị mã, họ tên từ Identity nếu có, DOB, địa chỉ, ngày nhập học, khoa, trạng thái hồ sơ và thời điểm tạo/cập nhật.
- Phần tài khoản chỉ chứa dữ liệu cho phép: tên hiển thị, email, trạng thái active, role liên quan khi cần; không trả password hash, stamp, token, số lần sai mật khẩu hoặc chuỗi kết nối.
- Khoa đã xóa, tài khoản không active/không có Student role hoặc UserId dùng chung nhiều profile có cảnh báo riêng. Không lấy profile đầu tiên để che bất thường.
- Học vụ chỉ đọc: Enrollments theo đúng Students.Id và AcademicRecords/GPA/CPA hiện có, có tên môn/kỳ, trạng thái bản ghi liên quan nếu không khả dụng. Không tính trung bình/GPA/CPA mới, không sửa/xóa con.
- Mỗi bảng học vụ phân trang 20 dòng, có count/phân trang độc lập khi dài; không tải toàn bộ collection rồi phân trang trong RAM. Dòng con đã soft delete không hiển thị mặc định; dữ liệu cũ được giữ trong DB và không bị phục hồi dây chuyền.
- Administrator vẫn xem được Details của Student đã xóa để xác nhận Restore và thấy lịch sử được giữ. Id không tồn tại trả friendly 404.

### 4.3. Create/Edit và liên kết Identity

- Form dùng ViewModel riêng, validation annotations cho required/length/date và lỗi nghiệp vụ ở server; error summary và inline messages tiếng Việt. Client validation hỗ trợ thao tác, không là ranh giới bảo mật.
- Department phải tồn tại và chưa xóa khi Create/đổi khoa/Restore. Edit được giữ nguyên Department cũ đã xóa kèm cảnh báo; không gán mới sang khoa đó. Kiểm tra lại khi POST.
- Account lookup riêng cho Administrator, giới hạn 20 kết quả/lần tìm, từ khóa ít nhất 3 và tối đa 128 ký tự; DTO chỉ Id/tên/email cần chọn. Không tải toàn bộ AspNetUsers vào form. Search kết quả không đồng nghĩa được phép liên kết: service kiểm tra lại Id, IsActive, Student role, trùng profile tại POST.
- Tài khoản đã liên kết nhưng hiện disabled/đổi role được hiển thị cảnh báo. Edit các trường hồ sơ khác vẫn được nếu UserId giữ nguyên; module không sửa tài khoản để vượt điều kiện. UserId khác với giá trị đã liên kết bị từ chối ở server.
- Trước khi gắn user, thông báo rằng tài khoản này sẽ có quyền xem học vụ của hồ sơ qua Student Dashboard. Không tự gán Student role hoặc gắn theo email không duy nhất mà không chọn đúng UserId.
- Create chỉ thêm một Student: Guid mới từ server, CreatedAt UTC, UpdatedAt=NULL, IsDeleted=false. Không attach graph người dùng/khoa/học vụ từ request. Khi lỗi không để Student tạo dở.
- Edit chỉ áp dụng allowlist các trường được duyệt; không bind Domain entity trực tiếp. Không thể chèn Id, StudentId, IsDeleted, CreatedAt, GPA/CPA hoặc navigation collections qua form/query để thay đổi ngoài ý muốn.
- Success dùng POST/Redirect/GET + TempData thông báo ngắn; chỉ báo thành công sau khi lưu thành công. Lỗi giữ input không nhạy cảm, nạp lại options và chỉ rõ trường cần sửa.

### 4.4. Soft Delete/Restore

- GET Delete/Restore chỉ hiển thị trang xác nhận. Delete ghi rõ mã/hồ sơ, phạm vi tác động, số dữ liệu học tập được giữ; có nút hủy. POST có CSRF mới đổi trạng thái.
- Soft Delete chỉ cập nhật IsDeleted=true và UpdatedAt UTC. Không gọi DbSet.Remove, cascade delete, global soft-delete interceptor hoặc đổi IsDeleted của các dòng con.
- Restore kiểm tra StudentId không trùng bất kỳ dòng khác kể cả đã xóa; Department còn khả dụng; nếu có UserId thì user còn active/có Student role và chưa gắn Student khác. UserId=NULL vẫn được Restore với trạng thái chưa liên kết. Xung đột trả thông báo, giữ nguyên IsDeleted=true và không đổi học vụ.
- Delete hồ sơ đã xóa hoặc Restore hồ sơ đang hoạt động là no-op có thông báo; không ghi lại timestamp/audit thành thay đổi mới. Edit hồ sơ đã xóa trả conflict và hướng dẫn Restore trước.
- Student Dashboard hiện có tiếp tục loại profile IsDeleted=true, nên không trả học vụ của hồ sơ đã xóa; cookie/Identity user không bị tự khóa. Restore thành công cho phép query đọc lại khi các điều kiện hiện có hợp lệ.

### 4.5. Cạnh tranh dữ liệu và lỗi

- Kiểm tra trùng ở service/EF trước ghi cho Create/link/Restore. Việc này **không thay thế UNIQUE constraint**, không bảo đảm chống mọi cuộc đua giữa nhiều tiến trình hoặc người ghi SQL bên ngoài. Không tự thêm constraint/index hoặc tự sửa dữ liệu trùng cũ.
- Đề xuất optimistic concurrency bằng **UpdatedAt hiện có**: cấu hình EF concurrency token cho property này, không đổi datatype hoặc thêm cột. GET cung cấp expected UpdatedAt (kể cả NULL); POST dùng giá trị gốc trong điều kiện UPDATE, không thay bằng timestamp vừa đọc lại. Mọi mutation 7A đổi UpdatedAt khi thực sự thay đổi.
- Form stale/concurrent delete/missing row được xử lý bằng kiểm tra hiện trạng và DbUpdateConcurrencyException: phản hồi conflict 409 với hướng dẫn tải lại, không tự retry ghi đè. Timestamp là cơ chế phát hiện stale write, không phải bằng chứng quyền. Các writer ngoài module không cập nhật UpdatedAt có thể vượt cơ chế này; chưa có RowVersion để đảm bảo toàn hệ thống.
- Không nuốt DbUpdateException thành success hoặc tuyên bố mọi lỗi SQL là trùng mã. FK/conflict được chuyển thành kết quả nghiệp vụ khi nhận diện chắc chắn; timeout/SQL lỗi khác trả state lỗi chung 500/503, không lộ câu SQL, PII hoặc stack trace.
- Ghi nhận rủi ro code/UserId duplicate và thay đổi dữ liệu tham chiếu đồng thời trong báo cáo. Kiểm thử semantics SQL/concurrency cần database test SQL Server thực tế.

## 5. Kiến trúc và cấu trúc dự kiến

| Tầng/file dự kiến | Trách nhiệm |
| --- | --- |
| `SIMS.Application/Students/` | IStudentManagementService, service/use cases, DTO list/details/form/options, commands, validation/result; ports hẹp cho store/account lookup |
| `SIMS.Persistence/Students/` | EF implementation của ports, projection/join/aggregate, kiểm tra tồn tại/trùng, lưu Student và xử lý concurrency; AppUser chỉ nằm ở Persistence |
| `SIMS.Persistence/Configurations/StudentConfiguration.cs` | Chỉ EF concurrency metadata trên UpdatedAt hiện có; giữ nguyên table/column/type/NULL/FK/index |
| `SIMS.Persistence/DependencyInjection.cs`, Web composition root | DI scoped, không service locator/static DbContext |
| `SIMS.Web/Controllers/AdminStudentsController.cs` | Authorization, HTTP/model state, gọi Application service, PRG/status/error mapping; không truy vấn EF/business rules phức tạp |
| `SIMS.Web/Models/Students/`, `Views/AdminStudents/` | ViewModels và Index/Details/Create/Edit/Delete/Restore, form/filter/pagination partial phù hợp |
| `Models/DashboardShell.cs`, shared layout, Admin Dashboard | Link Students, breadcrumb/title/active nav/footer theo context; giữ layout và role chooser hiện có |
| `wwwroot/css/`, `wwwroot/js/` | Tái sử dụng tokens/dashboard assets, bổ sung style/JS nhỏ cho form/module khi cần; không sửa vendor |
| `tools/SIMS.AuthenticationTests/` | Suites Student nghiệp vụ, HTTP/security/rendering và test-database safety; tái sử dụng harness tách fixtures theo suite |
| `docs/reports/features/student-management-7a.md`, README, tasks | Báo cáo file/thực thi/giới hạn sau triển khai; tài liệu lịch sử 6B không bị viết thành kết quả 7A |

Application chỉ tham chiếu Domain. Ports/DTO không chứa DbContext, IQueryable, AppUser, UserManager, IActionResult hoặc HttpContext. Web không gọi EF trực tiếp; Persistence không tham chiếu Web. Chọn service và ports theo use case, không tạo abstraction generic cho toàn project.

Quy ước mã: namespace/file hiện có, nullable/implicit usings bật; async + CancellationToken; async I/O; LINQ parameterized, projection và AsNoTracking cho query chỉ đọc. Ví dụ phong cách contract (chưa phải code đã tạo):

```csharp
namespace SIMS.Application.Students;

public interface IStudentManagementService
{
    Task<StudentListPage> GetListAsync(StudentListQuery query, CancellationToken cancellationToken);
    Task<StudentDetails?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);
    Task<StudentMutationResult> CreateAsync(CreateStudentCommand command, CancellationToken cancellationToken);
}
```

Edit/Delete/Restore có command/result riêng đủ phân biệt success, no-op, validation, not found và conflict. Query/options dùng DTO riêng, không dùng StudentDetails làm request ghi.

## 6. Routes, quyền và bảo mật

| Method | Route | Hành vi |
| --- | --- | --- |
| GET | `/Admin/Students` | List/search/filter/sort/page |
| GET | `/Admin/Students/{id:guid}` | Details kể cả hồ sơ đã xóa |
| GET/POST | `/Admin/Students/Create` | Form/tạo hồ sơ |
| GET/POST | `/Admin/Students/{id:guid}/Edit` | Form/sửa trường cho phép |
| GET/POST | `/Admin/Students/{id:guid}/Delete` | Xác nhận/xóa mềm |
| GET/POST | `/Admin/Students/{id:guid}/Restore` | Xác nhận/khôi phục |
| GET | `/Admin/Students/Accounts` | Tìm tài khoản có thể liên kết, read-only |

- Controller và mọi endpoint, gồm lookup, dùng `[Authorize(Roles = DashboardRoutes.Administrator)]`. Role Student/Faculty đơn lẻ bị 403 cả GET và POST trực tiếp; tài khoản multi-role có Administrator được phép. Người chưa đăng nhập bị challenge về Login; giữ kiểm tra role/cookie/IsActive từ 6A/6B.
- Tất cả POST quản lý có anti-forgery token và validation server. GET không ghi DB. Thiếu/sai token trả 400 trước service ghi; không sử dụng GET hoặc link trực tiếp để thực hiện Delete/Restore.
- Request là dữ liệu không tin cậy: GUID/query/enum/page/sort/length đều kiểm tra. Route Id là danh tính tài nguyên; payload Id khác không đổi đối tượng. Không nhận role/actor từ form. List sort qua allowlist, không dynamic SQL; output Razor encoding, không Html.Raw dữ liệu từ DB/input.
- PII gồm họ tên/email/DOB/địa chỉ; chỉ Administrator được thấy. Response có no-store; không ghi body/search keyword/email/địa chỉ/user options/password/hash/token vào log hoặc artifacts. Request/SQL logging không bật sensitive data logging; không tạo analytics hoặc gửi PII tới dịch vụ ngoài.
- Thông báo lỗi SQL generic; log tối thiểu loại lỗi, hành động, correlation Id không chứa giá trị hồ sơ. Không thêm AuditLogs/PII payload ngoài phạm vi đã đặc tả.
- Link quay lại do server dựng từ các tham số lọc hợp lệ; nếu nhận ReturnUrl phải local-only. Không mở rộng quyền bằng ReturnUrl hoặc ẩn nút.
- Giữ Windows Authentication SQL, Encrypt=True; ngoại lệ TrustServerCertificate local Development và cookie/HTTPS policy đã có không bị nới cho module này. Không đưa credentials vào source/command line/report.

## 7. Design contract UI/UX

- Giữ màu navy/blue, system font, spacing/border/focus tokens, SVG và Bootstrap local của Dashboard; không CDN, bộ icon/UI framework hoặc hệ màu mới.
- Sidebar Students được bật cho Administrator, active theo route. Link Dashboard phải là `/Admin/Dashboard`, không dùng `#overview` khi ở màn hình quản lý. Các module khác vẫn disabled và có nhãn. Topbar/breadcrumb/title và footer phản ánh quản lý hồ sơ, không quảng cáo “read-only” trên trang có nút lưu; khu học vụ vẫn ghi chỉ đọc.
- List ưu tiên công việc: tiêu đề + số kết quả thực + “Thêm sinh viên”, search/filter gọn, bảng rõ ràng, pagination giữ URL state. Không thêm cards/số liệu hardcode hoặc biểu đồ không phục vụ thao tác.
- Create/Edit: label tiếng Việt, dấu bắt buộc và hướng dẫn liên kết, ngày tháng rõ; mã/Identity cố định có mô tả; Save/Cancel nhất quán. Kết quả tìm tài khoản chỉ hiển thị dữ liệu cần chọn.
- Error summary focusable đặt trước form, link tới field lỗi và vẫn giữ inline errors; lỗi có role alert/aria-describedby phù hợp. Success có role status; không chỉ đổi màu viền hoặc toast rồi mất thông tin.
- Delete/Restore dùng trang xác nhận đầy đủ, có Cancel an toàn; không phụ thuộc JavaScript confirm hoặc modal mới hoạt động. Nhấn Save có busy state thật; không giả lưu thành công hoặc cập nhật UI trước khi DB xác nhận.
- Empty state phân biệt chưa có Student với không khớp bộ lọc; có hành động tạo/xóa lọc phù hợp. SQL failure không hiển thị danh sách rỗng giả.
- Kiểm tra 320, 768, 1024, 1440 px: filter/form một cột ở màn hình nhỏ; bảng chỉ cuộn ngang trong wrapper, không làm tràn toàn trang; nút hành động rõ, không che bởi sidebar/topbar. Keyboard Tab/Enter/Escape, focus visible, caption/th scope/aria-current trên pagination, label cho icon buttons, contrast chữ thường tối thiểu 4.5:1, reduced motion.
- Đã tra cứu local ui-ux-pro-max domain `ux`, query `error summary validation`: kết quả Focusable Error Summary thuộc Forms/Accessibility, Platform Web phù hợp. Chỉ áp dụng hướng dẫn đã kiểm tra này; không đổi design system theo các hướng dẫn App UI không phù hợp Razor/Bootstrap.

## 8. Chiến lược kiểm thử và điều kiện an toàn

### 8.1. Offline/HTTP

TDD RED → GREEN → refactor theo từng hành vi sau khi duyệt; test dùng tên nêu kết quả, fixtures hoàn toàn tổng hợp, không nạp dữ liệu SIMSDb. Tái sử dụng runner executable hiện có; không dùng `dotnet test` báo 0 tests để coi là kiểm thử đạt.

Application service tests dùng ports fake có state cho luật nghiệp vụ. HTTP integration dùng MVC TestServer/Identity test stores và database fixture riêng trong RAM; chặn mọi kết nối SQL ở mode offline. EF InMemory chỉ chứng minh hành vi ứng dụng trong fixture, **không** chứng minh constraint, collation, transaction hoặc concurrency SQL Server. Không hạ warning/ignore transaction errors để gọi SQL test là PASS.

| Nhóm | Điều kiện cần chứng minh |
| --- | --- |
| List/Details | Search ba trường, user NULL, Department/status filters, mọi sort, page bounds/tie-breaker, deleted Details, học vụ đúng PK, không tracking query |
| Create | Required/whitespace/length/date, valid/invalid/deleted Department, trùng mã active/deleted, Guid/timestamp server, không tạo Identity user |
| Link | Tài khoản hợp lệ, thiếu/disabled/sai role/multi-role, đã gắn active/deleted profile, forged UserId, giới hạn lookup, lần đầu so với relink bị cấm |
| Edit | Chỉ trường cho phép đổi; overpost Id/code/IsDeleted/CreatedAt/navigation/GPA bị chặn; row missing/deleted, giữ legacy values, stale token |
| Delete/Restore | Confirmation GET không ghi; IsDeleted/UpdatedAt đổi đúng; no-op; restore conflict mã/user/khoa; failure không đổi trạng thái |
| Bảo toàn học vụ | Snapshot Id/FK/Grade/GPA/CPA/IsDeleted và số dòng con trước/sau Delete/Restore giữ nguyên; không gọi physical delete; Student Dashboard ẩn/hiện đúng |
| Authorization/CSRF | Anonymous; Administrator; Student/Faculty; multi-role; direct GET/POST/lookup, thiếu/sai token; role revoked/inactive cookie không được ghi |
| Lỗi/encoding | SQL/store lỗi không success giả hoặc PII logs; XSS/search input, query/sort injection, ReturnUrl ngoài bị chặn, HTML state/cache đúng |
| Regression | Chạy lại Auth/Dashboard suite 6A/6B; Logout vẫn POST+CSRF; shared nav không phá Faculty/Student Dashboard |
| Test safety | Chặn SIMSDb, thiếu cấu hình, tên/server sai, thiếu xác nhận test target; không fallback sang DefaultConnection; offline SQL attempts=0 |

Review theo correctness/readability/architecture/security/performance. Thử đảo một điều kiện liên quan quyền hoặc IsDeleted trên bản sao source/offline để xác nhận suite phát hiện, khôi phục và chạy lại; không mutation trên SIMSDb.

### 8.2. Native SQL Server write integration

**Chưa có môi trường được xác nhận.** Chỉ kích hoạt khi người dùng xác nhận rõ server + tên database thử nghiệm + quyền sử dụng/ghi/cleanup, và database đã có schema tương thích được chuẩn bị độc lập. Không tự tạo/clone database, export/import PII, chạy DDL/migration/seed để chuẩn bị.

Test configuration riêng, ví dụ `SIMS_STUDENT_TEST_CONNECTION` từ môi trường, chỉ Windows Authentication; `SIMS_STUDENT_TEST_DATABASE` là database đã duyệt. Một cờ opt-in không tự thay thế xác nhận của người dùng.

Trước write: parse connection string; cấm SIMSDb không phân biệt hoa/thường; query SERVERPROPERTY/DB_NAME để so sánh đúng target đã duyệt; kiểm tra schema đọc được và điều kiện test; thiếu/sai điều kiện thì dừng trước DML. Không fallback DefaultConnection, không dùng SIMSDb rồi rollback làm cách “an toàn”. Thay provider/options chỉ trong test host, không nới Production SQL policy.

Fixtures chỉ là dữ liệu tổng hợp do test sở hữu, có Id phân biệt và phạm vi cleanup/transaction trong **test database**. Không tác động các dòng có sẵn. Kiểm thử save round-trip, FK, collation/duplicate, concurrency hai context, Delete/Restore bảo toàn học vụ và lỗi giao dịch. Thiếu target an toàn phải ghi SKIP/BLOCKED rõ, không chuyển sang SQL gốc.

### 8.3. Browser/runtime

Read-only UI có thể được kiểm tra với SQL read guards khi có truy cập hợp lệ. Toàn bộ Create/Edit/Delete/Restore flow trên trình duyệt phải trỏ test host tới môi trường tổng hợp/SQL test đã xác nhận; không bấm thử trên SIMSDb gốc. Kiểm tra viewport, bàn phím, form lỗi/confirm/success, network/console và chụp bằng chứng không chứa PII thật. Browser access của 6B từng không khả dụng; cần kiểm tra lại, không suy rằng đã hoạt động ở 7A.

## 9. Lệnh xác minh

Các lệnh solution/runner hiện có chạy từ root khi bắt đầu triển khai sau duyệt:

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj
dotnet build tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --offline
dotnet list Project_SIMS.sln package --vulnerable --include-transitive
dotnet list tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj package --vulnerable --include-transitive
```

Các mode 7A đã được bổ sung (SQL-write không có confirmed target trả SKIP trước kết nối):

```powershell
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --student-offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --student-database-read
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --student-sql-write
```

Mode SQL-write phải fail closed như §8.2; không chạy trước khi có xác nhận. Lệnh `dotnet run --project Frontend/SIMS.Web --launch-profile http` vẫn trỏ cấu hình Development hiện có tới SIMSDb; **không dùng instance đó để thử ghi**. Instance phục vụ browser write tests phải được cấu hình bằng test host riêng đã kiểm tra target trước khi mở UI.

## 10. Ranh giới và tiêu chí nghiệm thu

**Luôn làm:** giữ Clean Architecture; validate ở Application và Web phù hợp; authorize phía server; AsNoTracking cho đọc; DTO allowlist; anti-forgery cho POST; keep học vụ; synthetic fixtures; báo đúng PASS/FAIL/SKIP/NOT VERIFIED; cập nhật danh sách file và bằng chứng thực thi trong báo cáo.

**Cần xác nhận:** đặc tả này và các quyết định §3 trước viết code; danh tính/độ an toàn SQL test target trước write tests; mọi đề xuất vượt phạm vi này. Kế hoạch triển khai chi tiết chỉ lập sau khi spec được duyệt theo quy trình đã chọn.

**Không làm trong 7A:** thay schema/index/type/FK, Migration/EnsureCreated/Migrate/Seed scripts, ghi thử SIMSDb, copy dữ liệu nhạy cảm sang test, hard-delete Student, gán role/tạo account/mật khẩu, sửa học vụ/công thức điểm, Faculty Management hoặc các module khác.

Tiêu chí nghiệm thu:

- Tất cả hành vi §4 có UI/server path hoạt động với dữ liệu hợp lệ và xử lý negative cases; các route §6 được bảo vệ khi truy cập trực tiếp.
- Delete/Restore chỉ đổi Student flag/timestamp, giữ snapshot học vụ; xung đột restore không sửa dữ liệu để vượt kiểm tra.
- Shared design system và responsive/keyboard được kiểm tra thực tế khi công cụ khả dụng; nếu chưa được thì ghi giới hạn, không báo PASS từ static CSS/HTML.
- Restore/build thành công, 0 warning/error; automated suites mới và regression đạt với số test/bằng chứng ghi rõ. SQL write/SQL concurrency chỉ PASS sau khi chạy trên test target an toàn, không thay bằng kết quả fake/InMemory.
- Báo cáo hoàn thiện nêu chức năng, file thay đổi, routes, kiến trúc, kết quả từng loại test, môi trường và giới hạn UNIQUE/UpdatedAt/test database/browser còn lại.

## 11. Ghi nhận phê duyệt và điều kiện kiểm thử còn lại

1. Người dùng đã duyệt phạm vi và các quyết định §3, đồng thời yêu cầu triển khai đầy đủ, không cần tạo lại spec hoặc dừng ở cổng này lần nữa.
2. Nếu có SQL test database: xác nhận server/tên database an toàn và quyền thử ghi/cleanup bằng fixtures tổng hợp. Không gửi mật khẩu trong phản hồi; dùng nguồn cấu hình riêng khi thực thi. Nếu chưa có, giữ gate SQL write và báo SKIP/BLOCKED.

Giai đoạn dừng sau khi lưu spec đã kết thúc bằng phê duyệt của người dùng. Triển khai 7A và backlog tài liệu đã được cho phép; riêng điều kiện SQL write ở mục 2 vẫn chưa được đáp ứng. Không triển khai các góp ý backlog mới.

## 12. Tài liệu kỹ thuật đã đối chiếu

- [Microsoft: MVC model validation](https://learn.microsoft.com/en-us/aspnet/core/mvc/models/validation?view=aspnetcore-8.0): kiểm tra ModelState và trả lại form lỗi.
- [Microsoft: Anti-forgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-8.0): bảo vệ các request thay đổi trạng thái dùng cookie.
- [Microsoft: EF Core concurrency](https://learn.microsoft.com/en-us/ef/core/saving/concurrency): concurrency token/giá trị gốc và xử lý conflict; UpdatedAt ở đây là token do ứng dụng quản lý, không phải SQL RowVersion.
- [Microsoft: EF Core testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy): test double không xác nhận semantics SQL thật.

Tài liệu framework là căn cứ kỹ thuật; chính sách nghiệp vụ §3 được xác lập bằng phê duyệt của người dùng cho 7A, không phải quy định Microsoft hoặc quy tắc học vụ suy ra từ SRS.
