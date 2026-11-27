# SIMS — Domain Entities theo SQL hiện có

Ngày: 2026-10-30. Phạm vi được người dùng yêu cầu: Bước 3, chỉ triển khai Domain theo `database/references/DatabaseScript.sql`.

## Hợp đồng triển khai

- Nguồn quyết định cột/kiểu/NULL là [DatabaseScript.sql](../../database/references/DatabaseScript.sql); [database-design.md](database-design.md) tách hiện trạng với các cải tiến chưa được duyệt. Đối chiếu thêm [project-requirements.md](../requirements/project-requirements.md), không thêm quy tắc học vụ chưa xác định.
- Tạo 8 POCO nghiệp vụ/log, kế thừa `BaseEntity` chứa đúng 4 cột chung: `Id`, `CreatedAt`, `UpdatedAt`, `IsDeleted`. Không dùng base này làm bảng thứ chín; khi triển khai Persistence, mỗi concrete type phải là entity root độc lập được mapping về bảng gốc, không tạo TPH/TPT/TPC hierarchy chỉ vì cùng base C#.
- Không đưa 7 bảng Identity hoặc `__EFMigrationsHistory` vào Domain. Không có `AppUser`, lớp kế thừa `IdentityUser`, attributes mapping, EF Core hoặc Identity dependency.
- Giữ nguyên tên scalar properties tương ứng cột SQL; class C# dùng số ít, bảng vật lý không đổi. Chưa có EF mapping nên các tên bảng/PK/index/delete behavior cần được cấu hình tường minh ở Persistence về sau, không dựa vào convention để thay schema import.
- Không thêm enum: `AcademicStatus`, `Action` và các chuỗi khác trong SQL chưa có tập giá trị cố định được xác nhận. Không thêm `Enrollment.Status` vì SQL không có cột này.
- Không sinh Id/thời gian bằng constructor hoặc property initializer, không tính GPA/CPA, không thêm validation/chính sách xóa hoặc khôi phục ngoài phạm vi.

## Cấu trúc và bảng tương ứng

```text
Backend/SIMS.Domain/
  Common/BaseEntity.cs
  Entities/
    AcademicRecord.cs  -> AcademicRecords
    AuditLog.cs        -> AuditLogs
    Course.cs          -> Courses
    Department.cs      -> Departments
    Enrollment.cs     -> Enrollments
    Faculty.cs        -> Faculties
    Semester.cs       -> Semesters
    Student.cs        -> Students
```

## Kiểu dữ liệu và nullable

| SQL gốc | C# giữ tương ứng |
| --- | --- |
| uniqueidentifier NOT NULL / NULL | Guid / Guid? |
| nvarchar NOT NULL / NULL | required string / string? |
| datetime2 NOT NULL / NULL | DateTime / DateTime? |
| float NOT NULL / NULL | double / double? |
| bit, int NOT NULL | bool, int |

`required` là hợp đồng khởi tạo ở C#, không phải validation runtime hoặc CHECK/DEFAULT mới. Collection navigation khởi tạo riêng bằng `List<T>` và không NULL. Reference navigation dùng `?` để thể hiện đối tượng liên quan có thể chưa được nạp; tính bắt buộc của quan hệ vẫn thể hiện qua FK `Guid` không nullable. Không tạo đối tượng cha giả hoặc dùng `null!` để che trạng thái chưa nạp. Cách biểu diễn required navigation nullable được EF Core hỗ trợ; khi có Persistence cần mapping rõ từng FK. [Microsoft Learn: nullable reference types](https://learn.microsoft.com/en-us/ef/core/miscellaneous/nullable-reference-types), [collection/reference navigations](https://learn.microsoft.com/en-us/ef/core/modeling/relationships/navigations).

SQL `float` tương ứng .NET `Double`, `datetime2` tương ứng `DateTime`; chưa chuyển sang decimal/DateOnly theo đề xuất. [Microsoft Learn: SQL Server type mappings](https://learn.microsoft.com/en-us/sql/connect/ado-net/sql-server-data-type-mappings?view=sql-server-ver15).

## Relationships và các lưu ý cho Persistence

- Department có nhiều Student, Faculty, Course; các FK DepartmentId đều bắt buộc.
- Faculty có nhiều AssignedCourses; Course.AssignedFacultyId và AssignedFaculty nullable.
- Course có 0..1 PrerequisiteCourse và nhiều DependentCourses; chỉ một FK tiên quyết như SQL, chưa phải quan hệ nhiều môn tiên quyết.
- Student/Course/Semester có nhiều Enrollment; Grade là double? ngay trên Enrollment, không tạo Grades.
- Student/Semester có nhiều AcademicRecord; GPA/CPA double không nullable. Không tự áp UNIQUE cho cặp Student/Semester.
- Student.UserId và Faculty.UserId giữ string?; không có User navigation trong Domain. SQL hiện không UNIQUE UserId, nên Persistence không được tự biến thành 1:1 nếu chưa duyệt cải tiến.
- AuditLog.UserId và EntityId là required string theo SQL; không thêm User navigation/FK hoặc ép Changes thành JSON. SQL không khai báo FK cho AuditLogs.
- Các navigation là tham chiếu CLR thông thường; setter/Add vào collection không tự đồng bộ FK và inverse như EF change tracking. Chưa có ORM hoặc aggregate methods xử lý điều này trong bước 3.
- Khi mapping sau này, giữ đúng NO ACTION ở FK nghiệp vụ theo SQL, SET NULL ở hai FK profile–User và CASCADE ở hai FK AcademicRecords. Không suy delete behavior từ navigation hoặc convention của EF. Không dùng CLR base làm lý do tạo một bảng chung.

## Khác biệt với thiết kế đề xuất còn chờ duyệt

| Nội dung đề xuất | Bước 3 giữ theo SQL gốc |
| --- | --- |
| Grade/GPA/CPA decimal; aggregate có thể NULL | Grade double?; GPA/CPA double NOT NULL |
| DateOfBirth/HireDate/ngày học kỳ đổi date | Giữ DateTime theo datetime2 |
| RowVersion, CalculatedAt, CalculationRuleVersion | Không thêm properties vì chưa có cột SQL |
| Enrollment.Status hoặc enum Registered/Withdrawn | Không thêm; giữ IsDeleted, không diễn giải thành trạng thái hủy |
| User–profile filtered UNIQUE/1:1 | Chỉ giữ scalar UserId nullable; chưa áp 1:1 |
| Mã nghiệp vụ và Student/Course/Semester UNIQUE | Không áp constraint trong Domain hoặc tự loại dữ liệu trùng |
| AuditLogs.UserId nullable FK, Changes là JSON, log bất biến | Giữ UserId không nullable, Changes string và các cột UpdatedAt/IsDeleted hiện có |
| AcademicRecords NO ACTION thay CASCADE | Ghi nhận khác biệt; chưa đổi schema hoặc cấu hình xóa |
| CourseSections/SectionMeetings, Grades/GradeAuditLogs/AcademicPrograms | Không tạo Entity khi chưa được phê duyệt |

`Student.StudentId` và `Faculty.FacultyId` là mã nghiệp vụ string; `Id` mới là PK Guid. `Enrollment.StudentId` và `AcademicRecord.StudentId` lại là FK Guid tới Students.Id. Tên gốc được giữ nguyên để không che sự khác biệt này.

## Tiến độ và xác minh

- [x] Đọc SQL, yêu cầu và đối chiếu các đề xuất thiết kế.
- [x] Tạo base cùng 8 Entity với đầy đủ scalar properties; build Domain.
- [x] Bổ sung navigation/inverse collections đúng FK; review nullability và dependency.
- [x] Đối chiếu đủ 72 cột của 8 bảng, bao gồm properties kế thừa; kiểm tra các navigation so với FK gốc.
- [x] `dotnet build Project_SIMS.sln` thành công.

Kết quả: build Domain sau bước tạo scalar properties thành công, 0 warning/error. Build toàn solution sau khi bổ sung relationships thành công, 0 warning/error (11,20 giây). Kiểm tra tĩnh khớp 72 cột về tên, C# type và NULL; khớp 10 reference navigation và 10 inverse collection được khởi tạo. Hai FK tới Identity được giữ bằng UserId, không tạo dependency ngược từ Domain.

Đối chiếu SHA-256 xác nhận 91 file có sẵn giữ nguyên, gồm SQL, tài liệu thiết kế, project references và source của các tầng khác. Chỉ thêm 9 file C# trong Domain và tài liệu này. Không kết nối hoặc chỉnh sửa SIMSDb.

Không có test project hoặc logic nghiệp vụ trong thay đổi này; không thêm unit test chỉ kiểm tra getter/setter hoặc constructor của POCO. Chưa kiểm thử mapping EF runtime hay database vì chưa tạo Persistence implementation và không kết nối SQL Server.

Skills áp dụng: `using-agent-skills`, `spec-driven-development`, `incremental-implementation`, `code-review-and-quality`. Đã đọc `test-driven-development` để đánh giá cách kiểm tra, không áp dụng vòng red/green cho các auto-properties không có logic. Trạng thái Git ban đầu: workspace chưa là Git repository; không khởi tạo/commit trong bước này.
