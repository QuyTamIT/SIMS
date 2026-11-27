# SIMS — Backlog góp ý giảng viên

**Backlog theo dõi từng phần đã triển khai/chưa triển khai.** Ghi nhận từ Student Management 7A. Project được xây mới; tài liệu nghiệp vụ/schema tham chiếu không phải source code mẫu được đưa vào ứng dụng. Người dùng đã ủy quyền triển khai các phần khả thi sau Phase 8; chỉ dừng xin quyết định khi cần schema/dịch vụ/chính sách quan trọng, không duyệt lại từng chức năng thông thường.

**Cập nhật lượt hoàn thiện sản phẩm:** đã bổ sung XLSX, provisioning cùng hồ sơ, batch grades/assignment, scoped exports, registration/roster filters và việc cần chú ý. **Hồ sơ cá nhân/avatar tạm hoãn theo yêu cầu mới nhất.** Chỉ build; automated/regression/browser/SQL tests NOT RUN theo yêu cầu. Xem [phạm vi và giới hạn](../reports/features/product-completion.md); các ghi nhận các giai đoạn bên dưới là lịch sử.

Cập nhật 31/10/2026: **FB-02 đã triển khai trong 7B** theo [đặc tả đã duyệt](../specifications/faculty-management-7b-spec.md): quản lý vòng đời hồ sơ, liên kết Identity có sẵn, danh sách môn đã phân công chỉ đọc và các bộ lọc Faculty (thêm một phần FB-10). Xem [kết quả và giới hạn kiểm thử](../reports/features/faculty-management-7b.md). Không tạo lớp/phân công mới của FB-03/05 hoặc triển khai FB-04 ở màn hình Course.

UI Foundation đã thực hiện phần trình bày tinh gọn Student Dashboard (FB-09) và đồng bộ giao diện bộ lọc Student (một phần FB-10), giữ nguyên query/nghiệp vụ ở giai đoạn đó. Browser vẫn chưa xác minh; filter Dashboard mới cho các role và các backlog còn lại chưa triển khai. Xem [báo cáo UI Foundation](../reports/ui/ui-ux-foundation.md).

Cập nhật bàn giao **7C–7E**: đã triển khai FB-01 (khoa), current assignment của FB-03, FB-04 (tên giảng viên tại Course), roster Course/Semester hoạt động của FB-05, xem tên giảng viên tại thông tin môn của FB-07, lọc khoa trên môn đã đăng ký của FB-08 và các list filters liên quan FB-10. [Bản đồ đã duyệt](../specifications/CAPABILITY-MAP-academic-management-7c-7e.md) và [báo cáo chức năng/tests/giới hạn](../reports/features/academic-management-7c-7e.md) là căn cứ bàn giao. Chưa tạo CourseSection/history, đăng ký/hủy môn, nhập điểm hoặc các backlog còn lại. Native SQL write/browser vẫn chưa được kiểm chứng.

| ID | Vai trò/phạm vi | Góp ý | Database | Cần làm rõ trước triển khai |
| --- | --- | --- | --- | --- |
| FB-01 | Admin | **Đã triển khai 7C**: quản lý khoa | Dùng Departments hiện có, không đổi schema | Chặn xóa khi còn Student/Faculty/Course chưa xóa; kiểm tra mã/restore; giữ mọi FK |
| FB-02 | Admin | **Đã triển khai 7B**: quản lý giảng viên | Dùng schema Faculties/UserId hiện có, không đổi DB | Họ tên/email từ Identity, gắn lần đầu theo Faculty role, soft delete/restore; nghiệp vụ mới cần duyệt riêng |
| FB-03 | Admin | **Đã triển khai** gán/đổi/gỡ hiện tại; bổ sung phân công nhiều môn có xác nhận, concurrency và transaction | Course.AssignedFacultyId, không đổi schema | Lớp học phần/đồng giảng dạy/assignment theo kỳ và lịch sử chưa có; cần duyệt DB riêng; batch chưa runtime test |
| FB-04 | Admin | **Đã triển khai 7D/7E**: tên giảng viên ở Course List/Details/Assignment | Faculty.UserId → Identity, không đổi schema | Hiển thị current assignment, cảnh báo profile/account không khả dụng; không giả người dạy kỳ cũ |
| FB-05 | Faculty | Môn/roster kỳ hoạt động; bổ sung lọc/sort điểm, nhập điểm theo danh sách và export CSV/XLSX | Course/Semester/Enrollment hiện có; không CourseSection | Quyền theo current assignment; lịch sử/kỳ cũ/lớp độc lập/phòng/lịch/sĩ số cần mô hình và policy riêng; source mới chỉ build |
| FB-06 | Student / mọi role | **Hoãn hồ sơ cá nhân/avatar theo yêu cầu người dùng trong lượt hiện tại** | Chưa có cột ảnh; cần chốt storage/metadata trước triển khai sau | Lưu local/object storage, định dạng/kích thước, quyền đọc/xóa, retention; không lưu đường dẫn tùy ý; không còn draft feature được tích hợp |
| FB-07 | Student | **Đã triển khai phần 7E**: giảng viên hiện tại khi xem môn thuộc đăng ký của mình | AssignedFacultyId hiện có | Phase 8 đã có UI đăng ký/hủy và tên giảng viên hiện tại; không suy diễn lịch sử người dạy theo kỳ |
| FB-08 | Student | Lọc môn đã đăng ký và bổ sung đăng ký theo khoa/kỳ, chỉ môn đủ điều kiện | DepartmentId + SemesterId của Enrollment, không đổi schema | Scope theo Student UserId; chỉ kỳ hoạt động, không giả định offering/lớp học phần; chưa runtime test bộ lọc mới |
| FB-09 | Student | **Đã tinh gọn** Dashboard: 5 dòng tổng quan, link đầy đủ, shortcut đăng ký/điểm/export/tác vụ | UI trên schema hiện có | Không tính GPA/CPA; browser responsive lượt mới chưa kiểm chứng |
| FB-10 | Mọi vai trò | Bổ sung filter export/registration/roster, task queue và điều hướng theo role | Query/UI trên schema hiện có | Task queue là tổng hợp hiện tại, không thông báo đã gửi/đã đọc; custom Dashboard period cards/notification history chưa có |
| FB-11 | Authentication | Google Login | Identity có AspNetUserLogins; không mặc định cần đổi schema | OAuth consent/config/secrets/callback HTTPS, link tài khoản cũ, email chưa xác minh/trùng, role/IsActive; không tự tạo role |
| FB-12 | Authentication | Phone Login | Identity có PhoneNumber/PhoneNumberConfirmed; **có thể cần unique/OTP metadata hoặc store ngoài** | Password hay OTP, chuẩn hóa số/duy nhất, verified phone, SMS provider/chi phí, throttling/recovery/account linking |
| FB-13 | Admin | **CSV + XLSX Students**, template/preview/confirm/error từng hàng, export tìm kiếm/khoa | Dùng schema hiện có; job/history bền vững có thể cần metadata | Import chỉ tạo hồ sơ mới, không tự tạo account/mật khẩu. Account provisioning là tùy chọn riêng trên form thêm hồ sơ; chưa SQL rollback/Excel thực tế |
| FB-14 | Admin | **CSV + XLSX Faculties**, cùng pipeline và export filter | Không đổi schema; import chỉ liên kết account hiện có đủ quyền | Không import phân công/lớp học phần, không ghi đè hồ sơ; job history và import lớn còn backlog |
| FB-15 | Admin/Faculty/Student | Admin CSV/XLSX Grades; Admin/Faculty batch entry; cả ba role export theo scope | Concurrency Grade/UpdatedAt và AuditLogs có sẵn; **attempt/grade approval/CourseSection cần phân tích thêm** | Import chỉ điền điểm trống; Faculty không được import file. GradePolicy phát triển chưa chính thức, GPA/CPA không tính; source mới chưa runtime test |

## Quyết định nền cần chốt: lớp học phần

Schema hiện có Course + Semester + Enrollment(StudentId, CourseId, SemesterId), Course.AssignedFacultyId. Chưa có CourseSection, mã lớp học phần, lịch/phòng, liên kết Enrollment tới section hoặc phân công theo kỳ/lịch sử. Không gọi một nhóm Course/Semester là lớp học phần đã được mô hình hóa.

Trước khi mở rộng FB-03/05/07/15 sang lớp/học kỳ/lịch sử, cần chốt các thực thể/quan hệ: Course 1:N lớp mở theo kỳ, một hay nhiều giảng viên, enrollment gắn lớp nào, lịch thay đổi/phân công lịch sử, số lần học/thi, cách nâng dữ liệu cũ và quyền truy cập. Nếu duyệt đổi DB phải có đặc tả và chiến lược migration riêng.

**Ranh giới 7C–7E đã được người dùng chỉ định:** chỉ phân công hiện tại ở Course và đọc đăng ký Course/Semester, không thêm CourseSection hay đổi schema. Một Course có một AssignedFacultyId dùng chung giữa các kỳ; đổi/gỡ FK không lưu người cũ, nên truy vấn Enrollment không chứng minh ai đã dạy trong quá khứ. Việc xem lịch sử phải có policy rõ trong đặc tả portal. Nhu cầu mở nhiều lớp của cùng môn/kỳ, nhiều giảng viên, lịch/phòng/sĩ số hoặc bảo toàn quyền giảng viên theo kỳ là tín hiệu cần thiết kế CourseSection/assignment history ở bước được duyệt riêng; không thể tạo đủ ý nghĩa bằng tên trang hoặc nhóm Enrollment. Nếu cần giữ nguyên tên/tín chỉ của môn tại thời điểm học, cần phân tích thêm catalog version/credit snapshot theo kỳ; schema hiện tại chỉ có metadata Course hiện tại, không tự bổ sung cột trong 7C–7E.

## Ranh giới thực hiện

Student Management 7A chỉ xử lý hồ sơ theo đặc tả đã duyệt. Backlog không phải lệnh thực thi OAuth/SMS/upload/import/export hoặc mở quyền mới. Không đưa dữ liệu thật vào tài liệu; các thay đổi database chỉ là khả năng cần đánh giá, không được coi là đã phê duyệt.

## Cập nhật sau Phase 8

Đăng ký/hủy, điểm, tài khoản Student/Faculty và CSV nằm trong phạm vi Phase 8 đã được ủy quyền, không còn là đề xuất chờ duyệt. Chi tiết ở phase-8-academic-workflows.md. Các phần còn lại dưới đây chỉ ghi nhận, chưa triển khai:

- Quy định điểm chính thức, phúc khảo/sửa điểm kỳ cũ, duyệt/khóa điểm và retake/attempt: cần làm rõ policy; metadata mới có thể cần schema. Tạm dùng 0–10, 2 chữ số, pass >=5 ở kỳ trước; GPA/CPA chỉ đọc.
- CourseSection/offering theo kỳ, nhiều lớp/giảng viên, lịch/phòng/sĩ số và assignment history: cần thiết kế và phê duyệt database riêng; Course/AssignedFacultyId hiện tại không thay thế được.
- UNIQUE cho mã hồ sơ, enrollment tuple và profile/UserId theo quy tắc được xác nhận: cần rà soát dữ liệu trùng và kế hoạch schema riêng. Serializable/application validation không thay thế constraint và không bảo vệ mọi writer ngoài ứng dụng.
- SMTP/SMS hoặc kênh chuyển link thiết lập mật khẩu có xác minh; hiện Admin cấp link riêng dùng một lần, 30 phút. Google/Phone Login và recovery chưa làm.
- CSV/XLSX có bộ lọc và export Faculty/Student đã viết source trong lượt hoàn thiện sản phẩm; cần kiểm chứng runtime/file thật. Job/import history, export vượt 5.000 dòng, Faculty file import và retention cần thiết kế thêm; durable history có thể cần schema, chưa tự thêm.
- Shared preview store/rate limit cho nhiều instance và kiểm chứng SQL write/rollback/locking trên database thử nghiệm riêng được xác nhận. Browser responsive/keyboard/console cần môi trường browser hoạt động.
