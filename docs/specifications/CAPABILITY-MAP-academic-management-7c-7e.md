# Bản đồ phạm vi: Academic Management 7C–7E

Ngày: **31/10/2026 (Asia/Saigon)**. Trạng thái: **ĐÃ ĐƯỢC PHÊ DUYỆT VÀ TRIỂN KHAI**. Người dùng yêu cầu tự thiết kế/code/build/tests trọn gói, không duyệt lại từng module; bản đồ này tiếp tục làm chỉ mục phạm vi.

## Các module và phụ thuộc

| Module id cố định | Giai đoạn | Trách nhiệm | Phụ thuộc mới |
| --- | --- | --- | --- |
| `department-management` | 7C | Administrator quản lý khoa: List/search/filter/sort/page, Details, Create/Edit, Soft Delete/Restore; kiểm tra mã và quan hệ Student/Faculty/Course | — |
| `course-management` | 7D | Administrator quản lý môn: CRUD/xóa mềm/khôi phục, tìm/lọc khoa/tín chỉ/giảng viên, phân trang; đọc tên giảng viên từ Identity; kiểm tra môn tiên quyết và quan hệ vòng | `department-management` |
| `teaching-assignment` | 7E | Administrator gán/đổi/gỡ đúng một giảng viên hiện tại của Course qua AssignedFacultyId, kiểm tra tính khả dụng và xung đột, giữ dữ liệu đăng ký/học tập | `course-management` |
| `faculty-course-roster` | 7E | Faculty xem môn đang được phân công và danh sách đăng ký theo Course/Semester, lọc/tìm/phân trang trong phạm vi UserId và phân công thực tế; chỉ đọc | `course-management`, `teaching-assignment` |
| `student-course-info` | 7E | Student xem thông tin môn và tên giảng viên hiện tại trong phạm vi được cấp; đề xuất giới hạn ban đầu ở môn gắn với đăng ký của chính mình; chỉ đọc | `course-management`, `teaching-assignment` |

Thứ tự triển khai đề xuất, tuần tự theo yêu cầu người dùng:

`department-management → course-management → teaching-assignment → faculty-course-roster → student-course-info`

Nền tảng có sẵn: Identity/cookie/IsActive/role authorization, Student 7A, Faculty 7B, Department/Course/Enrollment/Semester entities, shared management components và UI Foundation. Faculty 7B là nguồn hồ sơ giảng viên hiện có; không tạo lại module này. UI/navigation và kiểm thử đi cùng từng module, không có module trang mẫu hoặc placeholder riêng.

Các id trên giữ nguyên để theo dõi năm module đã triển khai. Người dùng phê duyệt tự thiết kế nội bộ và thực hiện cả giai đoạn; không tạo cổng/spec approval mới. Quy tắc, routes, file và bằng chứng thực thi ở [docs/reports/features/academic-management-7c-7e.md](../reports/features/academic-management-7c-7e.md).

## Ranh giới hợp đồng

- `department-management` sở hữu quy tắc vòng đời khoa và hợp đồng đọc khoa phục vụ module sau.
- `course-management` sở hữu vòng đời môn, dữ liệu môn và quy tắc đồ thị tiên quyết. Assignment được hiển thị chỉ đọc trong luồng sửa hồ sơ môn; thay đổi AssignedFacultyId đi qua use case `teaching-assignment`, kể cả khi UI đặt chung trong màn hình môn.
- `teaching-assignment` sở hữu phép gán/đổi/gỡ và ý nghĩa phân công hiện tại. Tên giảng viên lấy từ Identity qua Faculty.UserId; trạng thái thiếu account/profile phải được hiển thị rõ.
- Hai portal dùng hợp đồng đọc theo người đăng nhập, xác minh quyền lại ở server trên mỗi request. Student không dùng endpoint quản trị; Faculty không chọn UserId/FacultyId tùy ý để đọc danh sách của người khác. Payload chỉ gồm dữ liệu cần cho thông tin môn/danh sách đăng ký, không mở quyền xem toàn bộ hồ sơ cá nhân hoặc bảng điểm.
- DTO/service/ports nằm ở Application, EF/query/transaction ở Persistence, MVC/Razor ở Web; giữ bốn project hiện có. Quyền ghi Administrator tách khỏi quyền đọc theo chủ thể của hai portal. Hợp đồng chi tiết thuộc đặc tả module cung cấp, không tạo phụ thuộc ngược từ quản trị sang portal.

## Căn cứ schema và các quyết định triển khai

Đã đối chiếu entities, EF mappings, DDL và source 7A/7B/Dashboard:

- Department có Code/Name/Description cùng metadata, không có trường trưởng khoa như mô tả khái quát trong SDD.
- Course có Credits kiểu int, DepartmentId, **một** PrerequisiteCourseId nullable và **một** AssignedFacultyId nullable. Các FK này dùng GUID Id; tên/email thuộc Identity. Không có UNIQUE cho mã khoa/môn, CHECK giới hạn tín chỉ hoặc cơ chế ngăn chu trình ở database.
- Enrollment lưu StudentId/CourseId/SemesterId, Grade nullable và IsDeleted; chưa có UNIQUE theo bộ ba. Course không có SemesterId; AcademicRecord gắn Student/Semester. Không tạo cơ chế chấm điểm hoặc tính lại GPA/CPA trong yêu cầu này.
- Faculty 7B đang chặn xóa mềm khi còn Course chưa xóa được gán, với predicate và save trong transaction Serializable. Use case phân công mới phải tương thích gate đó; cần kiểm chứng cạnh tranh gán môn/xóa giảng viên trên môi trường SQL test riêng.

Các quyết định đã áp dụng dưới phạm vi triển khai được người dùng cho phép:

1. Mã bất biến/không tái sử dụng cả deleted; Code mới 1–64, Department Name 128/Description 2000, Course Title 256/Description 4000. Bảo toàn legacy dài khi không đổi; tín chỉ mới/đổi >0, không tự đặt trần học vụ.
2. Department chặn xóa khi còn Student/Faculty/Course chưa xóa; Course chặn xóa khi còn Enrollment hoặc dependent Course chưa xóa. Mọi FK/học vụ giữ nguyên; Restore kiểm tra prerequisites/duplicates, không tự sửa dữ liệu cũ.
3. Assignment chỉ sửa AssignedFacultyId/UpdatedAt, cho liên khoa, cho profile chưa link Identity; nếu đã link thì active/Faculty role/không dùng chung profile. Course deleted chỉ giữ/gỡ assignment, không gán mới.
4. Graph validation bao gồm toàn chuỗi, ngăn self/cycle/missing/deleted prerequisite; kiểm tra và save trong Serializable transaction, UpdatedAt concurrency metadata. Native SQL locking/rollback vẫn chưa được kiểm chứng khi chưa có test DB.
5. Faculty chỉ roster kỳ đang hoạt động như Dashboard hiện có, quyền theo current assignment ở từng request. Student chỉ môn thuộc Enrollment của mình, đọc kỳ chưa xóa, lọc khoa/kỳ và hiển thị giảng viên hiện tại, không giả lịch sử người dạy.
6. Shared UI/navigation, tests theo từng phần rồi regression 7A/7B/Login/Dashboard/UI; chỉ ghi PASS khi thực sự chạy. Kết quả cuối ở báo cáo.

## Giới hạn xuyên suốt

Không đổi schema/kiểu dữ liệu/index/FK; không Migration/EnsureCreated/Migrate/Seed; không tạo CourseSection, lịch/phòng, đồng giảng dạy hoặc lịch sử phân công giả. Không tạo account/password hoặc mở CRUD ngoài phạm vi. Không thay Enrollment/AcademicRecord khi xóa/restore/phân công.

Không thử ghi hoặc rollback trên SIMSDb. Native write tests cần server/database thử riêng được chủ sở hữu xác nhận an toàn, schema tương thích và fixtures tổng hợp; không tự tạo/clone/copy PII. Nếu chưa có target, ghi NOT RUN/SKIP rõ ràng. Offline tests dùng môi trường RAM tách biệt; native SELECT-only có guards và xác minh đích. Không lấy InMemory làm bằng chứng SQL FK/locking/collation/rollback.

Theo phê duyệt triển khai trọn gói, kiểm chứng từng phần rồi regression 7A/7B/Auth/Dashboard/UI; build 0 warning/error; authorization/ownership, CSRF, overposting, cycle/concurrency và bảo toàn quan hệ phải có tests phù hợp. Giữ cùng Design System, responsive và empty/error/conflict states; chỉ đánh dấu browser PASS khi thực sự kiểm tra được.

## Trạng thái bàn giao

Cổng phạm vi đã được duyệt bằng yêu cầu tiếp theo của người dùng; chỉ thị tự thiết kế và triển khai trọn gói thay cho việc dừng duyệt từng module. Năm module có code/UI/tests; báo cáo chính ghi rõ native writes/browser chưa kiểm chứng. Không mở CourseSection hoặc tính năng ngoài phạm vi. Hoàn thành 7C–7E và dừng.
