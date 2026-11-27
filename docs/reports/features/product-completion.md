# SIMS — Hoàn thiện các luồng sản phẩm trên schema hiện tại

Ngày bàn giao: 31/10/2026. Phạm vi được người dùng ủy quyền triển khai liên tục sau Phase 8; không khởi động lại quy trình duyệt đặc tả. **Hồ sơ cá nhân/avatar đã được người dùng yêu cầu tạm bỏ trong lượt này.** Các file nháp chưa tích hợp của phần đó đã được gỡ, không thêm menu cập nhật hồ sơ hoặc lưu ảnh.

## Chức năng triển khai

### Tài khoản gắn hồ sơ

- Form thêm Student/Faculty có lựa chọn tạo và liên kết tài khoản cùng hồ sơ. Admin nhập họ, tên và email thực; role được cố định phía server theo loại hồ sơ. Không suy đoán email, tự tạo mật khẩu hoặc dùng tài khoản dùng chung.
- Không cho đồng thời chọn Identity hiện có và tạo tài khoản mới. Application điều phối các service hiện có trong một transaction Serializable. Nếu Identity/role/liên kết không thành công sau khi tạo hồ sơ, ngoại lệ buộc transaction ngoài rollback.
- Sau khi lưu, chuyển tới chi tiết tài khoản để Admin chủ động cấp liên kết thiết lập mật khẩu. Chi tiết Student/Faculty chưa liên kết có shortcut tạo tài khoản với hồ sơ được chọn sẵn; truy vấn vẫn chỉ trả hồ sơ đủ điều kiện.
- Tái sử dụng UserManager/RoleManager và quy trình mật khẩu lần đầu hiện có: token Identity 30 phút, link dùng fragment, không ghi token vào TempData/log, cấp lại làm mất hiệu lực link cũ; không reset tài khoản đã có mật khẩu. Chưa có SMTP/SMS hoặc xác minh email tự động, Admin phải xác minh người nhận và chuyển link qua kênh tin cậy. Đây là cấp tài khoản do Admin kiểm soát, không phải public self-registration.

### Excel và CSV

- `/Admin/Transfers`: template, preview, xác nhận, import/export **Students, Faculties, Grades** ở định dạng `.xlsx` hoặc CSV UTF-8. Export có tìm kiếm/khoa; Grades thêm môn, học kỳ, chỉ điểm trống. Không tự nhập lại dữ liệu vừa export.
- XLSX là workbook OOXML thực, dùng thư viện chuẩn .NET ZIP/XML, không đổi đuôi CSV thành Excel và không thêm package. Header có style, freeze, autofilter. Export mọi ô dưới dạng inline string/Text để giữ mã và không thực thi công thức; điểm dùng giá trị lưu đầy đủ, không làm tròn. CSV download tiếp tục có chống spreadsheet formula injection.
- Import chỉ thêm hồ sơ mới hoặc nhập điểm còn trống. Không ghi đè hồ sơ/điểm cũ, không tạo tài khoản/mật khẩu từ file. DepartmentId/EnrollmentId/UserId dùng khóa thật; tài khoản liên kết phải qua validation hiện có.
- Chấp nhận một worksheet hiển thị, header đúng thứ tự ở hàng 1, tối đa 500 dòng và vùng hàng đến 501. Mã phải là Text; ngày là ISO `yyyy-MM-dd` hoặc ô ngày Excel không có giờ. Hỗ trợ shared strings/inline strings và hệ ngày 1900/1904; không nhận ngày giả 29/02/1900. Hạn chế này được nêu ngay tại giao diện.
- Không nhận `.xls`, `.xlsm`, workbook mã hóa, macro/đối tượng nhúng/liên kết ngoài hoặc công thức. Đầu vào XLSX tối đa 2 MiB, 64 ZIP entries, mỗi phần 4 MiB, tổng giải nén 8 MiB; XML không DTD/resolver, giới hạn độ sâu và kích thước. Đây là bộ đọc theo file mẫu SIMS, không phải bộ đọc mọi đặc tính Excel (Strict OOXML/charts/pivot/multiple sheets không được cam kết).
- XLSX được chuẩn hóa nội bộ sang CSV tối đa 512 KiB để tái sử dụng pipeline kiểm tra, preview, cache và import có transaction. CSV nội bộ chưa neutralize chỉ lưu phía server, không phục vụ download. Báo lỗi theo số hàng gốc của workbook, không đánh lại số hàng sau khi bỏ hàng trống.
- Preview gắn Admin, hết hạn sau 15 phút, chỉ claim một lần; không lưu file upload vào web root. Confirm kiểm tra lại dưới transaction trước khi ghi. Cache hiện chỉ một instance/process, không phải import history bền vững.
- Export tối đa 5.000 dòng; nhiều hơn yêu cầu thu hẹp bộ lọc. CSV có neutralization và export không phải backup/recovery hoặc lệnh upsert.

Cấu trúc workbook/inline string theo [Microsoft Open XML](https://learn.microsoft.com/en-us/office/open-xml/spreadsheet/working-with-sheets), [InlineString](https://learn.microsoft.com/en-us/dotnet/api/documentformat.openxml.spreadsheet.inlinestring?view=openxml-3.0.1); quy tắc ngày theo [Excel date systems](https://support.microsoft.com/en-gb/excel/date-systems-in-excel) và [lỗi leap year 1900](https://learn.microsoft.com/en-us/troubleshoot/microsoft-365-apps/excel/wrongly-assumes-1900-is-leap-year). Tham khảo tài liệu không thay thế kiểm chứng tương thích file thực tế.

### Đăng ký môn và nhập điểm

- `/Student/Registration`: kết hợp học kỳ đang mở, tìm mã/tên môn, khoa, chỉ môn đủ điều kiện; giữ bộ lọc khi phân trang. Điều kiện được áp dụng trước paging và kiểm tra lại khi POST.
- `/Admin/Grades/Batch`, `/Faculty/Grades/Batch`: chọn môn/kỳ, nhập tối đa 50 đăng ký mỗi trang, xác nhận trước khi lưu. Điểm mới để trống giữ nguyên; điểm đang lưu hiển thị riêng. Dùng dấu chấm, không dấu phẩy/thousands/exponent, không tự làm tròn.
- Application kiểm tra role/trạng thái từ DB, phạm vi từng Enrollment, môn/kỳ, soft delete, quan hệ khả dụng, UpdatedAt và GradePolicy trước mọi write. Lưu theo transaction ngoài, tái sử dụng GradeAsync để giữ audit và concurrency hiện có; lỗi giữa chừng buộc rollback cả lô. Sau conflict không cho tiếp tục dùng phiên bản cũ; tải lại danh sách.
- Faculty vẫn chỉ thao tác môn được phân công và Semester.IsActive chưa xóa. Admin cũng không mở sửa điểm kỳ cũ qua batch. Không có quy trình duyệt/khóa điểm hay lịch sử lần thi mới.
- GradePolicy giữ quy ước Development đã xác nhận: 0–10, tối đa 2 chữ số thập phân, pass >=5 và môn tiên quyết hoàn thành ở học kỳ trước. Production vẫn cần bật/xác nhận policy; GPA/CPA chỉ đọc, không tính lại hoặc sửa dữ liệu lịch sử.

### Phân công và danh sách sinh viên

- `/Admin/Courses/Assignments`: lọc môn/khoa, chọn tối đa 50 môn trên trang, gán/đổi/gỡ giảng viên. Mặc định **không** thay phân công đang có; muốn đổi/gỡ phải bật tùy chọn riêng và xác nhận. Kiểm tra tất cả phiên bản, khoa và Faculty trước khi gọi use case hiện có; lưu cùng transaction.
- Không xóa Enrollment/AcademicRecord. Thay AssignedFacultyId làm thay đổi quyền current-assignment, không lưu người dạy cũ. Không tạo CourseSection, offering, lịch, phòng hoặc sĩ số.
- `/Faculty/Courses/{id}/Students`: thêm điểm đang lưu, lọc đã/chưa có điểm, sắp xếp mã/họ tên/điểm, liên kết nhập điểm/lịch sử và export. Scope tiếp tục theo Identity UserId, hồ sơ Faculty duy nhất, môn được giao và kỳ hoạt động.
- `/Reports/{role}/Grades?format=xlsx|csv`: báo cáo chỉ đọc theo filter môn/khoa/kỳ/từ khóa/trạng thái/điểm, tối đa 5.000 dòng; role chỉ nhận Administrator/Faculty/Student đã được cấp ở cả cookie và DB. Student chỉ xuất dữ liệu của mình; Faculty chỉ dữ liệu thuộc quyền hiện tại. Báo cáo này để đọc, khác template nhập điểm có EnrollmentId/ExpectedUpdatedAt của Admin.

### Dashboard, điều hướng, việc cần chú ý

- `/WorkQueue/Administrator`, `/WorkQueue/Faculty`, `/WorkQueue/Student`: số liệu thật theo quyền về hồ sơ/tài khoản chưa liên kết, môn chưa phân công, điểm chưa nhập và môn đủ điều kiện ở kỳ mặc định. Chỉ đọc từ bảng hiện có; **không giả lập thông báo đã gửi/đã đọc**, không push/email hoặc notification history.
- Sidebar/topbar và Dashboard có shortcut tới các tác vụ thật. Student Dashboard giới hạn tổng quan đăng ký còn 5 dòng, dẫn tới danh sách đầy đủ và điểm/export; dữ liệu không có dùng empty state.
- Tái sử dụng Razor layout/partials, Bootstrap responsive tables/forms và tokens hiện có; bổ sung wrap cho action groups/topbar nhỏ. Không dùng dữ liệu giả hoặc CDN/package mới.

## Kiến trúc và bảo mật

Domain/schema/project references không đổi. Application thêm điều phối provisioning/batch/report và DTO/ports; Persistence triển khai đọc task queue và Excel export filters; Web chỉ bind/validate request, xác định actor từ Identity, render và chuyển kết quả. Không đặt EF trong Razor/Controllers. Các bảng đọc dùng AsNoTracking hoặc qua store no-tracking hiện có. Báo cáo nhiều trang dùng cùng transaction Serializable để giữ phạm vi/snapshot đọc ổn định trong luồng ứng dụng.

POST sử dụng anti-forgery và role authorization phía server; row ids, role, token phiên bản và file đều được coi là input không tin cậy. Checkbox xác nhận không thay thế quyền hoặc validation. Không ghi mật khẩu/hash/token/PII vào log. Auth cookie, SQL certificate policy và connection string giữ nguyên. Không thêm Migration/EnsureCreated/Migrate/Seed/DDL, không kết nối hay ghi thử SIMSDb.

Application validation/Serializable không thay UNIQUE constraints và không bảo vệ mọi writer ngoài SIMS. Rollback/locking/concurrent requests trên SQL Server chưa được kiểm chứng trong lượt này.

## Kiểm tra trong lượt này

- Rà soát source theo incremental-implementation, security-and-hardening, frontend-ui-engineering và code-review-and-quality; chỉ kiểm tra tĩnh, không coi là runtime test.
- **Chỉ chạy `dotnet build Project_SIMS.sln` sau khi hoàn tất code**; kết quả cuối ghi ở phần bàn giao dưới đây.
- Automated tests, regression, browser, SQL SELECT/write, live login/logout, tương thích Excel thực tế và responsive runtime: **NOT RUN theo yêu cầu người dùng**. Các số PASS trong báo cáo Phase 8/UI trước đây thuộc lịch sử, không xác minh thay đổi này.
- Không tạo hoặc sao chép database thử nghiệm, không có thao tác website ghi dữ liệu hay tự cấp tài khoản trên SIMSDb. Chức năng ghi chỉ được thực thi khi Admin/Faculty/Student có quyền chủ động POST trên website.

## Giới hạn còn lại

- Hồ sơ cá nhân/avatar: **hoãn theo yêu cầu người dùng**, không triển khai trong lượt này.
- Google/Phone Login, OTP, email recovery/delivery tự động: cần provider/config/secrets và chính sách xác minh/link account; chưa có dịch vụ ngoài được cấu hình, không tạo UI giả.
- CourseSection, nhiều giảng viên/lớp, assignment history, timetable/capacity, attempt/grade approval: cần mô hình/policy và có thể cần schema mới; không tự thay đổi.
- GradePolicy là quy ước phát triển, chưa phải quy chế chính thức. Chưa có kiểm chứng SQL rollback/race, live login, file Excel thực hoặc browser trong lượt này. Cần xác minh trước triển khai production.
- Preview cache chưa chia sẻ giữa nhiều node, chưa có import job/history bền vững; nhập/xuất lớn vượt giới hạn cần thiết kế riêng.

## File và kết quả build

### Build thực tế

- `dotnet build Project_SIMS.sln` trong sandbox bị NU1301/socket permission khi restore ngầm.
- Cùng lệnh ngoài sandbox restore thành công, nhưng copy output mặc định bị MSB3027/MSB3021: phiên SIMS.Web đang chạy khóa DLL. Không dừng process hoặc thay cấu hình để né lỗi.
- `dotnet build Project_SIMS.sln --artifacts-path .artifacts/product-completion` ngoài sandbox **thành công**, cả bốn project và Razor compile, **0 warning / 0 error**, exit code 0 (13,96 giây). Lệnh trong sandbox với artifacts riêng cũng bị NuGet chặn trước khi chạy lại ngoài sandbox.
- Không thay code để bỏ qua warnings/validation và không chạy test command, SQL, browser hay ứng dụng. Phiên web đang chạy chưa nạp bản mới; cần khởi động lại phiên debug khi muốn sử dụng source mới. Không có live-login, import/write/rollback hoặc responsive runtime PASS trong lượt này.

### Danh sách file

Đối chiếu SHA-256 với inventory 315 file source/docs/docs/tasks/README/PRODUCT đầu lượt: **43 file sửa, 21 file mới, 0 file gốc bị xóa**. Domain, entity mappings, project references, Program/Identity/cookie security, appsettings và SQL connection policy không thay đổi. Sáu file nháp hồ sơ/avatar do chính lượt này tạo đã gỡ sau khi người dùng hoãn, không thuộc file gốc và không còn tích hợp.

| Thay đổi | File |
| --- | --- |
| Sửa | [docs/requirements/lecturer-feedback-backlog.md](../../requirements/lecturer-feedback-backlog.md) |
| Tạo | [docs/reports/features/product-completion.md](product-completion.md) |
| Sửa | [PRODUCT.md](../../requirements/PRODUCT.md) |
| Sửa | [README.md](../../../README.md) |
| Sửa | [Backend/SIMS.Application/Accounts/AccountData.cs](../../../Backend/SIMS.Application/Accounts/AccountData.cs) |
| Tạo | [Backend/SIMS.Application/Accounts/ProfileProvisioning.cs](../../../Backend/SIMS.Application/Accounts/ProfileProvisioning.cs) |
| Tạo | [Backend/SIMS.Application/Courses/TeachingBatchService.cs](../../../Backend/SIMS.Application/Courses/TeachingBatchService.cs) |
| Sửa | [Backend/SIMS.Application/Portals/AcademicPortalData.cs](../../../Backend/SIMS.Application/Portals/AcademicPortalData.cs) |
| Sửa | [Backend/SIMS.Application/Transfers/CsvData.cs](../../../Backend/SIMS.Application/Transfers/CsvData.cs) |
| Tạo | [Backend/SIMS.Application/Transfers/WorkbookReader.cs](../../../Backend/SIMS.Application/Transfers/WorkbookReader.cs) |
| Tạo | [Backend/SIMS.Application/Transfers/WorkbookWriter.cs](../../../Backend/SIMS.Application/Transfers/WorkbookWriter.cs) |
| Sửa | [Backend/SIMS.Application/Workflows/AcademicWorkflowService.cs](../../../Backend/SIMS.Application/Workflows/AcademicWorkflowService.cs) |
| Tạo | [Backend/SIMS.Application/Workflows/GradeBatchService.cs](../../../Backend/SIMS.Application/Workflows/GradeBatchService.cs) |
| Sửa | [Backend/SIMS.Application/Workflows/WorkflowData.cs](../../../Backend/SIMS.Application/Workflows/WorkflowData.cs) |
| Tạo | [Backend/SIMS.Application/Workflows/WorkflowReport.cs](../../../Backend/SIMS.Application/Workflows/WorkflowReport.cs) |
| Tạo | [Backend/SIMS.Application/Workflows/WorkQueue.cs](../../../Backend/SIMS.Application/Workflows/WorkQueue.cs) |
| Sửa | [Backend/SIMS.Persistence/Accounts/AccountManagement.cs](../../../Backend/SIMS.Persistence/Accounts/AccountManagement.cs) |
| Sửa | [Backend/SIMS.Persistence/DependencyInjection.cs](../../../Backend/SIMS.Persistence/DependencyInjection.cs) |
| Sửa | [Backend/SIMS.Persistence/Portals/AcademicPortalQueries.cs](../../../Backend/SIMS.Persistence/Portals/AcademicPortalQueries.cs) |
| Sửa | [Backend/SIMS.Persistence/Transfers/AcademicTransfers.cs](../../../Backend/SIMS.Persistence/Transfers/AcademicTransfers.cs) |
| Sửa | [Backend/SIMS.Persistence/Workflows/EligibleCourses.cs](../../../Backend/SIMS.Persistence/Workflows/EligibleCourses.cs) |
| Tạo | [Backend/SIMS.Persistence/Workflows/WorkQueueQueries.cs](../../../Backend/SIMS.Persistence/Workflows/WorkQueueQueries.cs) |
| Tạo | [Frontend/SIMS.Web/Controllers/Workflows/AcademicWorkspaceController.cs](../../../Frontend/SIMS.Web/Controllers/Workflows/AcademicWorkspaceController.cs) |
| Sửa | [Frontend/SIMS.Web/Controllers/Management/AdminAccountsController.cs](../../../Frontend/SIMS.Web/Controllers/Management/AdminAccountsController.cs) |
| Sửa | [Frontend/SIMS.Web/Controllers/Management/AdminFacultiesController.cs](../../../Frontend/SIMS.Web/Controllers/Management/AdminFacultiesController.cs) |
| Sửa | [Frontend/SIMS.Web/Controllers/Management/AdminStudentsController.cs](../../../Frontend/SIMS.Web/Controllers/Management/AdminStudentsController.cs) |
| Sửa | [Frontend/SIMS.Web/Controllers/Management/AdminStudentsMutations.cs](../../../Frontend/SIMS.Web/Controllers/Management/AdminStudentsMutations.cs) |
| Tạo | [Frontend/SIMS.Web/Controllers/Management/AdminTeachingBatch.cs](../../../Frontend/SIMS.Web/Controllers/Management/AdminTeachingBatch.cs) |
| Sửa | [Frontend/SIMS.Web/Controllers/Management/AdminTransfersController.cs](../../../Frontend/SIMS.Web/Controllers/Management/AdminTransfersController.cs) |
| Sửa | [Frontend/SIMS.Web/Controllers/Workflows/StudentEnrollmentsController.cs](../../../Frontend/SIMS.Web/Controllers/Workflows/StudentEnrollmentsController.cs) |
| Sửa | [Frontend/SIMS.Web/Controllers/Shared/WorkflowGradesControllerBase.cs](../../../Frontend/SIMS.Web/Controllers/Shared/WorkflowGradesControllerBase.cs) |
| Sửa | [Frontend/SIMS.Web/Models/Academics/PortalLinks.cs](../../../Frontend/SIMS.Web/Models/Academics/PortalLinks.cs) |
| Tạo | [Frontend/SIMS.Web/Models/Academics/TeachingBatchForm.cs](../../../Frontend/SIMS.Web/Models/Academics/TeachingBatchForm.cs) |
| Tạo | [Frontend/SIMS.Web/Models/Accounts/AccountProvisionFields.cs](../../../Frontend/SIMS.Web/Models/Accounts/AccountProvisionFields.cs) |
| Sửa | [Frontend/SIMS.Web/Models/Faculties/FacultyViewModels.cs](../../../Frontend/SIMS.Web/Models/Faculties/FacultyViewModels.cs) |
| Sửa | [Frontend/SIMS.Web/Models/ManagementUi.cs](../../../Frontend/SIMS.Web/Models/ManagementUi.cs) |
| Sửa | [Frontend/SIMS.Web/Models/Students/StudentViewModels.cs](../../../Frontend/SIMS.Web/Models/Students/StudentViewModels.cs) |
| Tạo | [Frontend/SIMS.Web/Models/Workflows/GradeBatchForm.cs](../../../Frontend/SIMS.Web/Models/Workflows/GradeBatchForm.cs) |
| Tạo | [Frontend/SIMS.Web/Models/Workflows/TransferExportOptions.cs](../../../Frontend/SIMS.Web/Models/Workflows/TransferExportOptions.cs) |
| Sửa | [Frontend/SIMS.Web/Models/Workflows/TransferPreviewStore.cs](../../../Frontend/SIMS.Web/Models/Workflows/TransferPreviewStore.cs) |
| Sửa | [Frontend/SIMS.Web/Views/AcademicPortal/Roster.cshtml](../../../Frontend/SIMS.Web/Views/AcademicPortal/Roster.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/Admin/Dashboard.cshtml](../../../Frontend/SIMS.Web/Views/Admin/Dashboard.cshtml) |
| Tạo | [Frontend/SIMS.Web/Views/AdminCourses/Assignments.cshtml](../../../Frontend/SIMS.Web/Views/AdminCourses/Assignments.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/AdminCourses/Index.cshtml](../../../Frontend/SIMS.Web/Views/AdminCourses/Index.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/AdminFaculties/Create.cshtml](../../../Frontend/SIMS.Web/Views/AdminFaculties/Create.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/AdminFaculties/Details.cshtml](../../../Frontend/SIMS.Web/Views/AdminFaculties/Details.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/AdminStudents/Create.cshtml](../../../Frontend/SIMS.Web/Views/AdminStudents/Create.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/AdminStudents/Details.cshtml](../../../Frontend/SIMS.Web/Views/AdminStudents/Details.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/AdminTransfers/Index.cshtml](../../../Frontend/SIMS.Web/Views/AdminTransfers/Index.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/AdminTransfers/Preview.cshtml](../../../Frontend/SIMS.Web/Views/AdminTransfers/Preview.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/Faculty/Dashboard.cshtml](../../../Frontend/SIMS.Web/Views/Faculty/Dashboard.cshtml) |
| Tạo | [Frontend/SIMS.Web/Views/Shared/Forms/_AccountProvision.cshtml](../../../Frontend/SIMS.Web/Views/Shared/Forms/_AccountProvision.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/Shared/Layouts/_DashboardLayout.cshtml](../../../Frontend/SIMS.Web/Views/Shared/Layouts/_DashboardLayout.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/Shared/Shell/_DashboardNavigation.cshtml](../../../Frontend/SIMS.Web/Views/Shared/Shell/_DashboardNavigation.cshtml) |
| Tạo | [Frontend/SIMS.Web/Views/Shared/Forms/_GradeActions.cshtml](../../../Frontend/SIMS.Web/Views/Shared/Forms/_GradeActions.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/Student/Dashboard.cshtml](../../../Frontend/SIMS.Web/Views/Student/Dashboard.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/Workflows/Eligible.cshtml](../../../Frontend/SIMS.Web/Views/Workflows/Eligible.cshtml) |
| Tạo | [Frontend/SIMS.Web/Views/Workflows/GradeBatch.cshtml](../../../Frontend/SIMS.Web/Views/Workflows/GradeBatch.cshtml) |
| Sửa | [Frontend/SIMS.Web/Views/Workflows/Index.cshtml](../../../Frontend/SIMS.Web/Views/Workflows/Index.cshtml) |
| Tạo | [Frontend/SIMS.Web/Views/Workflows/WorkQueue.cshtml](../../../Frontend/SIMS.Web/Views/Workflows/WorkQueue.cshtml) |
| Sửa | [Frontend/SIMS.Web/wwwroot/css/layouts/dashboard.css](../../../Frontend/SIMS.Web/wwwroot/css/layouts/dashboard.css) |
| Tạo | [Frontend/SIMS.Web/wwwroot/js/features/account-provision.js](../../../Frontend/SIMS.Web/wwwroot/js/features/account-provision.js) |
| Sửa | [docs/tasks/plan.md](../../tasks/plan.md) |
| Sửa | [docs/tasks/todo.md](../../tasks/todo.md) |

Bàn giao source trong phạm vi được ủy quyền và dừng. Tài liệu này không tuyên bố sản phẩm đã được xác minh production.
