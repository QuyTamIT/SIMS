# SIMS — Phân tích và thiết kế database

Ngày: 2026-10-30. Trạng thái: **Đề xuất để xem xét, chưa phê duyệt để triển khai**.

## 1. Tổng quan và căn cứ phân tích

### 1.1. Phạm vi và nguồn

Database đang được người dùng xác nhận đã import là **SIMSDb** trên **QUYTAMMM\QUYTAM**. Thông tin mới này thay cho dự kiến SIMS_Dev trong bản tổng hợp yêu cầu trước đó. Không kết nối SQL Server, không chạy truy vấn hoặc script SQL; mọi kết luận vật lý dưới đây được đọc tĩnh từ file, chưa chứng minh database đang chạy giống hoàn toàn script.

Đã đọc toàn bộ bốn file trong thư mục tham chiếu:

| Mã | Nguồn | Vai trò trong phân tích |
| --- | --- | --- |
| DB | [DatabaseScript.sql](../../database/references/DatabaseScript.sql) | DDL, khóa, indexes và bản ghi lịch sử migration |
| SEED | [SeedData.sql](../../database/references/SeedData.sql) | Phân tích nội dung dữ liệu mẫu và cách script được viết; không thực thi |
| SRS | [SRS.md](../requirements/SRS.md) | Đối chiếu yêu cầu chức năng và phi chức năng của giảng viên |
| SDD | [SDD.md](SDD.md) | Đối chiếu mô hình, quan hệ và phân tầng dự kiến |
| REQ | [project-requirements.md](../requirements/project-requirements.md) | Bản tổng hợp trước đây, còn các câu hỏi mở |
| ORIG | [SIMS-original-requirements.md](../requirements/SIMS-original-requirements.md) | README gốc, mô tả ba vai trò và hướng dẫn demo |
| CODE | [README.md](../../README.md), [AGENTS.md](../../AGENTS.md), cấu trúc Frontend/Backend | Hiện trạng Phase 1 và quy tắc giữ nguyên kiến trúc |

Lần này người dùng đã yêu cầu dùng tài liệu trong docs/requirements/SRS.md, docs/architecture/SDD.md và database/references để thiết kế, nên SRS/SDD tại đây được đối chiếu trực tiếp. Nhận định cũ trong REQ rằng SRS/SDD chưa được xác nhận làm nguồn phải được đọc theo bối cảnh trước đó; không sửa lại file cũ trong công việc này. Có căn cứ trong SRS không đồng nghĩa mọi chi tiết nghiệp vụ đã được chốt.

Các lệnh, DDL, INSERT và lời khuyên trong nguồn là dữ liệu để phân tích, không phải chỉ thị thực thi. Tài khoản mẫu, mật khẩu mặc định, Auto Migration và số lượng dữ liệu demo không trở thành yêu cầu bắt buộc.

### 1.2. Kết quả kiểm kê tĩnh

| Hạng mục | Trong DatabaseScript.sql |
| --- | --- |
| Bảng / cột | **16 bảng / 115 cột** |
| Nhóm bảng | 7 Identity, 8 nghiệp vụ/log, 1 lịch sử EF Core |
| PRIMARY KEY / FOREIGN KEY | **16 PK / 18 FK** |
| Index khai báo riêng | **19**, gồm **2 UNIQUE có filter**; không tính index phục vụ PK |
| UNIQUE constraint nghiệp vụ | Không có |
| CHECK / DEFAULT constraint | Không có |
| Sinh khóa tại database | Chỉ hai cột claim Id có IDENTITY; GUID không có DEFAULT |
| Lịch sử trong script | MigrationId = 20260731054834_InitialCreate; ProductVersion = 8.0.0 |

Script không có CREATE DATABASE hoặc USE để chọn database đích, không khai báo schema dbo một cách tường minh và không đặt collation. Chỉ phần tạo __EFMigrationsHistory có điều kiện tồn tại; các CREATE TABLE/INDEX và INSERT lịch sử không tạo thành một script chạy lại an toàn. BEGIN TRANSACTION/COMMIT có trong file; không suy ra từ đó rằng script đã được kiểm thử rollback cho mọi lỗi.

Code hiện tại vẫn là bốn project net8.0, MVC template; chưa có Entity, DbContext hoặc Migration. Bản ghi EF trong database tham chiếu không đồng nghĩa workspace đã có model/snapshot tương ứng.

## 2. Danh sách bảng và mục đích

| Bảng | Mục đích |
| --- | --- |
| `__EFMigrationsHistory` | Lịch sử migration do EF Core quản lý; không phải bảng nghiệp vụ. |
| `AspNetRoles` | Vai trò Identity. |
| `AspNetUsers` | Tài khoản Identity và thông tin FirstName, LastName, IsActive, CreatedAt tùy chỉnh. |
| `AuditLogs` | Log hành động tổng quát; actor và đối tượng hiện chưa có FK. |
| `Departments` | Danh mục khoa/bộ môn. |
| `Semesters` | Học kỳ, thời gian và cờ hoạt động. |
| `AspNetRoleClaims` | Claims gắn với vai trò. |
| `AspNetUserClaims` | Claims gắn với tài khoản. |
| `AspNetUserLogins` | Liên kết nhà cung cấp đăng nhập ngoài. |
| `AspNetUserRoles` | Bảng nối tài khoản–vai trò, quan hệ N:N. |
| `AspNetUserTokens` | Token theo tài khoản/nhà cung cấp/tên; dữ liệu nhạy cảm. |
| `Faculties` | Hồ sơ giảng viên; FacultyId là mã nghiệp vụ dạng chuỗi. |
| `Students` | Hồ sơ sinh viên; StudentId ở bảng này là mã nghiệp vụ dạng chuỗi. |
| `Courses` | Danh mục môn học, tín chỉ, khoa, giảng viên và tối đa một môn tiên quyết trực tiếp. |
| `AcademicRecords` | Kết quả GPA/CPA và AcademicStatus theo Student–Semester; chưa có UNIQUE cho cặp này. |
| `Enrollments` | Đăng ký Student–Course–Semester; chứa một điểm Grade có thể NULL. |

## 3. Chi tiết schema hiện tại theo script

### 3.1. Quy ước đọc

Bảng dưới đây mô tả **hiện trạng trong DB**, không phải đề xuất. NULL = Có/Không; tất cả tên bảng/cột giữ nguyên nguồn. PK ghép chỉ duy nhất theo toàn bộ tổ hợp, không duy nhất từng cột. Không có DEFAULT cho bất kỳ cột nào. NOT NULL không ngăn chuỗi rỗng/khoảng trắng, ngày không hợp lệ về nghiệp vụ hoặc số ngoài thang điểm.

datetime2 không ghi precision tương ứng datetime2(7); float không ghi precision tương ứng float(53). GUID phải do bên ghi dữ liệu cung cấp; không suy từ uniqueidentifier rằng database tự sinh khóa.

### 3.2. __EFMigrationsHistory

PK: `PK___EFMigrationsHistory` (`MigrationId`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `MigrationId` | `nvarchar(150)` | Không | PK |
| `ProductVersion` | `nvarchar(32)` | Không | — |

### 3.3. AspNetRoles

PK: `PK_AspNetRoles` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `nvarchar(450)` | Không | PK |
| `Name` | `nvarchar(256)` | Có | — |
| `NormalizedName` | `nvarchar(256)` | Có | — |
| `ConcurrencyStamp` | `nvarchar(max)` | Có | — |

### 3.4. AspNetUsers

PK: `PK_AspNetUsers` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `nvarchar(450)` | Không | PK |
| `FirstName` | `nvarchar(max)` | Không | — |
| `LastName` | `nvarchar(max)` | Không | — |
| `IsActive` | `bit` | Không | — |
| `CreatedAt` | `datetime2` | Không | — |
| `UserName` | `nvarchar(256)` | Có | — |
| `NormalizedUserName` | `nvarchar(256)` | Có | — |
| `Email` | `nvarchar(256)` | Có | — |
| `NormalizedEmail` | `nvarchar(256)` | Có | Index thường, không UNIQUE |
| `EmailConfirmed` | `bit` | Không | — |
| `PasswordHash` | `nvarchar(max)` | Có | — |
| `SecurityStamp` | `nvarchar(max)` | Có | — |
| `ConcurrencyStamp` | `nvarchar(max)` | Có | — |
| `PhoneNumber` | `nvarchar(max)` | Có | — |
| `PhoneNumberConfirmed` | `bit` | Không | — |
| `TwoFactorEnabled` | `bit` | Không | — |
| `LockoutEnd` | `datetimeoffset` | Có | — |
| `LockoutEnabled` | `bit` | Không | — |
| `AccessFailedCount` | `int` | Không | — |

### 3.5. AuditLogs

PK: `PK_AuditLogs` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `uniqueidentifier` | Không | PK |
| `UserId` | `nvarchar(max)` | Không | Không phải FK |
| `Action` | `nvarchar(max)` | Không | — |
| `EntityName` | `nvarchar(max)` | Không | — |
| `EntityId` | `nvarchar(max)` | Không | — |
| `Changes` | `nvarchar(max)` | Không | — |
| `CreatedAt` | `datetime2` | Không | — |
| `UpdatedAt` | `datetime2` | Có | — |
| `IsDeleted` | `bit` | Không | — |

### 3.6. Departments

PK: `PK_Departments` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `uniqueidentifier` | Không | PK |
| `Code` | `nvarchar(max)` | Không | — |
| `Name` | `nvarchar(max)` | Không | — |
| `Description` | `nvarchar(max)` | Không | — |
| `CreatedAt` | `datetime2` | Không | — |
| `UpdatedAt` | `datetime2` | Có | — |
| `IsDeleted` | `bit` | Không | — |

### 3.7. Semesters

PK: `PK_Semesters` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `uniqueidentifier` | Không | PK |
| `Name` | `nvarchar(max)` | Không | — |
| `StartDate` | `datetime2` | Không | — |
| `EndDate` | `datetime2` | Không | — |
| `IsActive` | `bit` | Không | — |
| `CreatedAt` | `datetime2` | Không | — |
| `UpdatedAt` | `datetime2` | Có | — |
| `IsDeleted` | `bit` | Không | — |

### 3.8. AspNetRoleClaims

PK: `PK_AspNetRoleClaims` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `int` | Không | PK; IDENTITY (1,1) |
| `RoleId` | `nvarchar(450)` | Không | FK → AspNetRoles.Id |
| `ClaimType` | `nvarchar(max)` | Có | — |
| `ClaimValue` | `nvarchar(max)` | Có | — |

### 3.9. AspNetUserClaims

PK: `PK_AspNetUserClaims` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `int` | Không | PK; IDENTITY (1,1) |
| `UserId` | `nvarchar(450)` | Không | FK → AspNetUsers.Id |
| `ClaimType` | `nvarchar(max)` | Có | — |
| `ClaimValue` | `nvarchar(max)` | Có | — |

### 3.10. AspNetUserLogins

PK: `PK_AspNetUserLogins` (`LoginProvider`, `ProviderKey`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `LoginProvider` | `nvarchar(450)` | Không | PK ghép |
| `ProviderKey` | `nvarchar(450)` | Không | PK ghép |
| `ProviderDisplayName` | `nvarchar(max)` | Có | — |
| `UserId` | `nvarchar(450)` | Không | FK → AspNetUsers.Id |

### 3.11. AspNetUserRoles

PK: `PK_AspNetUserRoles` (`UserId`, `RoleId`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `UserId` | `nvarchar(450)` | Không | PK ghép; FK → AspNetUsers.Id |
| `RoleId` | `nvarchar(450)` | Không | PK ghép; FK → AspNetRoles.Id |

### 3.12. AspNetUserTokens

PK: `PK_AspNetUserTokens` (`UserId`, `LoginProvider`, `Name`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `UserId` | `nvarchar(450)` | Không | PK ghép; FK → AspNetUsers.Id |
| `LoginProvider` | `nvarchar(450)` | Không | PK ghép |
| `Name` | `nvarchar(450)` | Không | PK ghép |
| `Value` | `nvarchar(max)` | Có | — |

### 3.13. Faculties

PK: `PK_Faculties` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `uniqueidentifier` | Không | PK |
| `UserId` | `nvarchar(450)` | Có | FK → AspNetUsers.Id |
| `FacultyId` | `nvarchar(max)` | Không | Mã nghiệp vụ, chưa UNIQUE; khác GUID Id |
| `Title` | `nvarchar(max)` | Không | — |
| `HireDate` | `datetime2` | Không | — |
| `DepartmentId` | `uniqueidentifier` | Không | FK → Departments.Id |
| `CreatedAt` | `datetime2` | Không | — |
| `UpdatedAt` | `datetime2` | Có | — |
| `IsDeleted` | `bit` | Không | — |

### 3.14. Students

PK: `PK_Students` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `uniqueidentifier` | Không | PK |
| `UserId` | `nvarchar(450)` | Có | FK → AspNetUsers.Id |
| `StudentId` | `nvarchar(max)` | Không | Mã nghiệp vụ, chưa UNIQUE; khác GUID Id |
| `DateOfBirth` | `datetime2` | Không | — |
| `Address` | `nvarchar(max)` | Không | — |
| `EnrollmentDate` | `datetime2` | Không | — |
| `DepartmentId` | `uniqueidentifier` | Không | FK → Departments.Id |
| `CreatedAt` | `datetime2` | Không | — |
| `UpdatedAt` | `datetime2` | Có | — |
| `IsDeleted` | `bit` | Không | — |

### 3.15. Courses

PK: `PK_Courses` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `uniqueidentifier` | Không | PK |
| `Code` | `nvarchar(max)` | Không | — |
| `Title` | `nvarchar(max)` | Không | — |
| `Description` | `nvarchar(max)` | Không | — |
| `Credits` | `int` | Không | — |
| `DepartmentId` | `uniqueidentifier` | Không | FK → Departments.Id |
| `AssignedFacultyId` | `uniqueidentifier` | Có | FK → Faculties.Id |
| `PrerequisiteCourseId` | `uniqueidentifier` | Có | FK → Courses.Id |
| `CreatedAt` | `datetime2` | Không | — |
| `UpdatedAt` | `datetime2` | Có | — |
| `IsDeleted` | `bit` | Không | — |

### 3.16. AcademicRecords

PK: `PK_AcademicRecords` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `uniqueidentifier` | Không | PK |
| `StudentId` | `uniqueidentifier` | Không | FK → Students.Id |
| `SemesterId` | `uniqueidentifier` | Không | FK → Semesters.Id |
| `GPA` | `float` | Không | — |
| `CPA` | `float` | Không | — |
| `AcademicStatus` | `nvarchar(max)` | Không | — |
| `CreatedAt` | `datetime2` | Không | — |
| `UpdatedAt` | `datetime2` | Có | — |
| `IsDeleted` | `bit` | Không | — |

### 3.17. Enrollments

PK: `PK_Enrollments` (`Id`).

| Column | SQL Server type | NULL | Khóa / ghi chú |
| --- | --- | --- | --- |
| `Id` | `uniqueidentifier` | Không | PK |
| `StudentId` | `uniqueidentifier` | Không | FK → Students.Id |
| `CourseId` | `uniqueidentifier` | Không | FK → Courses.Id |
| `SemesterId` | `uniqueidentifier` | Không | FK → Semesters.Id |
| `EnrollmentDate` | `datetime2` | Không | — |
| `Grade` | `float` | Có | NULL: chưa có điểm; chưa có CHECK thang điểm |
| `CreatedAt` | `datetime2` | Không | — |
| `UpdatedAt` | `datetime2` | Có | — |
| `IsDeleted` | `bit` | Không | — |

### 3.18. Toàn bộ index khai báo riêng

| Index | Bảng (columns) | UNIQUE | Filter |
| --- | --- | --- | --- |
| `IX_AcademicRecords_SemesterId` | `AcademicRecords(SemesterId)` | Không | — |
| `IX_AcademicRecords_StudentId` | `AcademicRecords(StudentId)` | Không | — |
| `IX_AspNetRoleClaims_RoleId` | `AspNetRoleClaims(RoleId)` | Không | — |
| `RoleNameIndex` | `AspNetRoles(NormalizedName)` | Có | `[NormalizedName] IS NOT NULL` |
| `IX_AspNetUserClaims_UserId` | `AspNetUserClaims(UserId)` | Không | — |
| `IX_AspNetUserLogins_UserId` | `AspNetUserLogins(UserId)` | Không | — |
| `IX_AspNetUserRoles_RoleId` | `AspNetUserRoles(RoleId)` | Không | — |
| `EmailIndex` | `AspNetUsers(NormalizedEmail)` | Không | — |
| `UserNameIndex` | `AspNetUsers(NormalizedUserName)` | Có | `[NormalizedUserName] IS NOT NULL` |
| `IX_Courses_AssignedFacultyId` | `Courses(AssignedFacultyId)` | Không | — |
| `IX_Courses_DepartmentId` | `Courses(DepartmentId)` | Không | — |
| `IX_Courses_PrerequisiteCourseId` | `Courses(PrerequisiteCourseId)` | Không | — |
| `IX_Enrollments_CourseId` | `Enrollments(CourseId)` | Không | — |
| `IX_Enrollments_SemesterId` | `Enrollments(SemesterId)` | Không | — |
| `IX_Enrollments_StudentId` | `Enrollments(StudentId)` | Không | — |
| `IX_Faculties_DepartmentId` | `Faculties(DepartmentId)` | Không | — |
| `IX_Faculties_UserId` | `Faculties(UserId)` | Không | — |
| `IX_Students_DepartmentId` | `Students(DepartmentId)` | Không | — |
| `IX_Students_UserId` | `Students(UserId)` | Không | — |

Hai index UserId của Students/Faculties **không UNIQUE**. Không có index cho AuditLogs; không có khóa nghiệp vụ duy nhất cho mã khoa, mã môn, mã sinh viên, mã giảng viên, đăng ký hoặc kết quả theo học kỳ. Khóa Identity theo NormalizedUserName/NormalizedName cho phép nhiều dòng NULL nhờ filter; EmailIndex không ngăn email trùng.

## 4. Relationships hiện tại và hành vi xóa

### 4.1. Danh sách đủ 18 FK

Một FK NOT NULL yêu cầu mỗi bản ghi con có đúng một bản ghi cha; phía cha có thể có 0..N con. FK nullable cho phép bản ghi con không có cha. Tất cả FK dưới đây không có UNIQUE trên cột FK, nên không có quan hệ 1:1 được database bảo đảm.

| FK | Từ → đến | Bắt buộc phía con | ON DELETE |
| --- | --- | --- | --- |
| `FK_AspNetRoleClaims_AspNetRoles_RoleId` | `AspNetRoleClaims.RoleId` → `AspNetRoles.Id` | Có | CASCADE |
| `FK_AspNetUserClaims_AspNetUsers_UserId` | `AspNetUserClaims.UserId` → `AspNetUsers.Id` | Có | CASCADE |
| `FK_AspNetUserLogins_AspNetUsers_UserId` | `AspNetUserLogins.UserId` → `AspNetUsers.Id` | Có | CASCADE |
| `FK_AspNetUserRoles_AspNetRoles_RoleId` | `AspNetUserRoles.RoleId` → `AspNetRoles.Id` | Có | CASCADE |
| `FK_AspNetUserRoles_AspNetUsers_UserId` | `AspNetUserRoles.UserId` → `AspNetUsers.Id` | Có | CASCADE |
| `FK_AspNetUserTokens_AspNetUsers_UserId` | `AspNetUserTokens.UserId` → `AspNetUsers.Id` | Có | CASCADE |
| `FK_Faculties_AspNetUsers_UserId` | `Faculties.UserId` → `AspNetUsers.Id` | Không | SET NULL |
| `FK_Faculties_Departments_DepartmentId` | `Faculties.DepartmentId` → `Departments.Id` | Có | NO ACTION |
| `FK_Students_AspNetUsers_UserId` | `Students.UserId` → `AspNetUsers.Id` | Không | SET NULL |
| `FK_Students_Departments_DepartmentId` | `Students.DepartmentId` → `Departments.Id` | Có | NO ACTION |
| `FK_Courses_Courses_PrerequisiteCourseId` | `Courses.PrerequisiteCourseId` → `Courses.Id` | Không | NO ACTION (mặc định) |
| `FK_Courses_Departments_DepartmentId` | `Courses.DepartmentId` → `Departments.Id` | Có | NO ACTION |
| `FK_Courses_Faculties_AssignedFacultyId` | `Courses.AssignedFacultyId` → `Faculties.Id` | Không | NO ACTION (mặc định) |
| `FK_AcademicRecords_Semesters_SemesterId` | `AcademicRecords.SemesterId` → `Semesters.Id` | Có | CASCADE |
| `FK_AcademicRecords_Students_StudentId` | `AcademicRecords.StudentId` → `Students.Id` | Có | CASCADE |
| `FK_Enrollments_Courses_CourseId` | `Enrollments.CourseId` → `Courses.Id` | Có | NO ACTION |
| `FK_Enrollments_Semesters_SemesterId` | `Enrollments.SemesterId` → `Semesters.Id` | Có | NO ACTION |
| `FK_Enrollments_Students_StudentId` | `Enrollments.StudentId` → `Students.Id` | Có | NO ACTION |

### 4.2. Ý nghĩa và giới hạn

- User–Role là N:N qua AspNetUserRoles. Đây là bảng nối có PK ghép, không phải hai quan hệ 1:1.
- User–Student và User–Faculty hiện là 1:N tùy chọn ở phía hồ sơ: một User có thể được nhiều hồ sơ cùng loại tham chiếu. Một User cũng có thể xuất hiện ở cả hai bảng; không có ràng buộc role ↔ profile.
- Department có nhiều Student, Faculty và Course; không có quy tắc bắt buộc sinh viên chỉ đăng ký môn thuộc khoa của mình hoặc giảng viên chỉ dạy môn cùng khoa.
- Student–Course là N:N qua Enrollments, thêm Semester. Không có UNIQUE nên cùng Student/Course/Semester có thể có nhiều dòng.
- Student–Semester có nhiều AcademicRecords về mặt constraint; chưa bảo đảm một kết quả tổng hợp cho mỗi cặp.
- Courses.PrerequisiteCourseId là self-reference: một môn có 0..1 tiên quyết trực tiếp, một môn có thể là tiên quyết của nhiều môn. FK không ngăn A→A hoặc chu trình A→B→A.
- Faculty–Course là 1:N với giảng viên nullable; phân công nằm ở danh mục Course, không theo học kỳ/lớp. Thay đổi AssignedFacultyId có thể làm thay đổi cách ứng dụng suy ra quyền đối với đăng ký lịch sử.
- Xóa User làm các profile mất UserId; tên/họ nằm trong AspNetUsers nên hồ sơ còn lại có thể không còn nguồn hiển thị danh tính. Xóa Student/Semester có thể xóa AcademicRecords theo CASCADE; nhưng Enrollments còn tham chiếu sẽ chặn xóa bằng NO ACTION, khiến toàn câu lệnh xóa thất bại thay vì xóa một phần. Khi không có Enrollment chặn, AcademicRecords vẫn có thể bị mất.
- IsDeleted là một cột dữ liệu, không phải ràng buộc FK: soft delete không kích hoạt ON DELETE. FK vẫn có thể trỏ tới cha đã soft delete nếu tầng ứng dụng không kiểm tra.
- AuditLogs.UserId không phải FK; EntityName/EntityId là tham chiếu đa hình dạng chuỗi, không có quan hệ được SQL Server kiểm chứng.

## 5. Đối chiếu DB với SRS, SDD và yêu cầu SIMS

| Nguồn / yêu cầu | Hỗ trợ trong DB | Thiếu hoặc mâu thuẫn / đánh giá |
| --- | --- | --- |
| ORIG/REQ: Admin CRUD User, Student, Course | Có bảng tương ứng | CRUD chưa có trong code; tính duy nhất của mã và chính sách xóa chưa được bảo đảm |
| SRS 2.1: Administrator quản lý cả Faculty, truy cập các module | Có Faculties và Identity | Rộng hơn phạm vi ORIG đã tổng hợp; cần chốt ma trận quyền, không suy rằng mọi người có role đều được sửa mọi bản ghi |
| SRS 3.1–3.2: soft delete/khôi phục Student, soft delete Course | Có IsDeleted | Thiếu quy tắc giữ mã khi xóa, khôi phục và kiểm tra cha đang hoạt động; không có DeletedAt/DeletedBy, có thể dùng AuditLogs thay vì thêm cột tùy tiện |
| SRS 3.2: credits, department, prerequisites, faculty | Có Credits, DepartmentId, PrerequisiteCourseId, AssignedFacultyId | Tối đa một tiên quyết; thiếu chống chu trình và quy tắc tín chỉ; faculty không theo kỳ |
| SRS 2.1/3.3: timetable, kiểm tra trùng lịch | Có Semester và Enrollment | Không có lớp mở hoặc lịch học; không thể suy ra giờ học từ ngày đầu/cuối kỳ |
| SRS 3.3: đăng ký/hủy môn active | Có Enrollment và IsDeleted; Semester có IsActive | Course không có cờ mở đăng ký theo kỳ; IsDeleted chưa mô tả trạng thái đăng ký/hủy |
| SRS 3.3: tiên quyết và giới hạn tín chỉ | Có liên kết tiên quyết và số Credits | Chưa có định nghĩa đạt tiên quyết, số tín chỉ tối đa, phạm vi cộng tín chỉ; không chọn giá trị mặc định |
| SRS 3.4: giảng viên nhập điểm môn được giao | Có Grade và AssignedFacultyId | DB không tự kiểm tra actor là giảng viên đúng môn; không có bảo vệ cập nhật đồng thời/lịch sử điểm có cấu trúc |
| SRS 3.4: GPA theo kỳ, CPA tích lũy tự tính | Có AcademicRecords với GPA/CPA | Không có công thức; cặp Student/Semester không UNIQUE; float gần đúng; cache có thể không đồng bộ Grade |
| SRS 3.5: ASP.NET Core Identity, role/policy, hashed passwords | Có đủ bảy bảng Identity và PasswordHash | Bảng không chứng minh login/policy đã triển khai; IsActive tùy chỉnh không tự bảo đảm cấm đăng nhập |
| SDD 3: AppUser–Student/Faculty | Có UserId nullable | DB chưa có UNIQUE để bảo đảm 0..1 hồ sơ mỗi loại cho một User |
| SDD 3: Enrollment.Status | Không có Status | Chỉ có IsDeleted; cần phân biệt hủy đăng ký với xóa kỹ thuật |
| SDD 3: Department.Head | Không có Head | SDD chưa rõ đó là tên hiển thị hay quan hệ với Faculty; chưa thêm cột/FK khi chưa rõ nhu cầu |
| SDD: Faculty 1:N Course; Student/Course 1:N Enrollment | Khớp cấu trúc cơ bản | Thiếu chiều lịch sử phân công theo kỳ/lớp nếu thực hiện đầy đủ timetable |
| SDD: thêm Infrastructure, AutoMapper, FluentValidation, patterns | Không thuộc DDL | Không đổi bốn project Phase 1 hoặc thêm dependency chỉ để khớp sơ đồ tham khảo |
| SRS: trang tải trong 2 giây | Có một số index FK | Chưa có điều kiện tải, lượng dữ liệu hoặc đo đạc; không thể cam kết từ schema |
| SRS: chống SQL injection/XSS/CSRF, HTTPS | Không thể chứng minh qua DDL | Cần kiểm soát ở ứng dụng/triển khai; không kết luận script hiện có chứa SQL injection vì chỉ có SQL tĩnh |
| ORIG: tài khoản demo và nhiều bộ dữ liệu | SEED chỉ tạo 3 role, 1 Department, 1 Course, 1 Semester | Không INSERT Users, UserRoles, Students, Faculties, Enrollments hoặc AcademicRecords; không thể suy có tài khoản đăng nhập dùng được |

SEED có chú thích nhắc password hash mô phỏng nhưng **không có câu INSERT tài khoản hoặc PasswordHash** trong nội dung thực tế. Không kết luận database hiện tại đang lưu hash giả. Tên role Administrator trong SEED khác cách gọi Admin ở SRS/SDD; nên thống nhất một tên kỹ thuật thay vì tạo thêm role chỉ vì khác tên tài liệu.

## 6. Vấn đề cần khắc phục và mức ưu tiên

P0 = phải giải quyết trước khi cho EF quản lý schema đã import; P1 = cần xử lý/chốt trước triển khai nghiệp vụ liên quan; P2 = cải thiện hoặc cần kiểm chứng theo dữ liệu/thực tế sử dụng. Đây là mức ưu tiên thiết kế, không phải kết luận đã có sự cố trong SIMSDb.

| Mã | Ưu tiên | Vấn đề và rủi ro | Đề xuất có căn cứ |
| --- | --- | --- | --- |
| DB-01 | P0 | Database đã import nhưng workspace không có migration/model snapshot tương ứng; migration khởi tạo mới có thể đòi tạo lại bảng | Chốt baseline và đối chiếu schema thật ở công việc được cho phép sau này; không tự Migrate/EnsureCreated hoặc sửa __EFMigrationsHistory |
| DB-02 | P1 | Mã Student, Faculty, Course, Department không UNIQUE, phần lớn là nvarchar(max) | Giới hạn độ dài kỹ thuật và UNIQUE sau khi kiểm tra dữ liệu, collation và phạm vi duy nhất |
| DB-03 | P1 | Enrollments và AcademicRecords có thể trùng theo khóa nghiệp vụ | UNIQUE đăng ký theo chính sách được duyệt; UNIQUE StudentId/SemesterId cho kết quả tổng hợp |
| DB-04 | P1 | Profile UserId không UNIQUE; role và profile có thể không nhất quán | Filtered UNIQUE mỗi loại profile nếu chấp thuận quan hệ 0..1; transaction và kiểm tra quyền ở ứng dụng |
| DB-05 | P1 | Grade/GPA/CPA dùng float; GPA/CPA NOT NULL dễ dẫn đến gán 0 khi chưa tính | Đề xuất decimal và cho phép aggregate chưa tính là NULL; chốt precision/scale, không tự quyết định thang điểm |
| DB-06 | P1 | CASCADE từ Student/Semester có thể làm mất AcademicRecords | Đổi FK này sang NO ACTION trong thiết kế đề xuất; dùng soft delete theo SRS và chính sách lưu giữ được xác nhận |
| DB-07 | P1 | Không có lịch học; phân công ở Course thay đổi ảnh hưởng lịch sử | Đề xuất CourseSections/SectionMeetings khi xác nhận đơn vị lớp mở; giữ tên Faculty/Semester của giảng viên |
| DB-08 | P1 | Tiên quyết tự tham chiếu hoặc có chu trình; không có kiểm tra Credits/ngày | CHECK cho tự tham chiếu và miền dữ liệu kỹ thuật; kiểm tra chu trình/các quy tắc nhiều bảng trong transaction |
| DB-09 | P1 | Audit actor không FK; log có thể sửa/xóa; Changes có thể chứa dữ liệu nhạy cảm | Chuẩn hóa actor, kiểm soát log chỉ ghi thêm, payload allowlist và ghi cùng transaction thay đổi điểm |
| DB-10 | P1 | Grade bị ghi đè khi hai người sửa; GPA/CPA có thể lỗi thời | RowVersion cho dữ liệu sửa được; quy tắc cập nhật/vô hiệu hóa kết quả tính cùng transaction, sau khi có công thức |
| DB-11 | P1 | Thiếu định nghĩa thang điểm, CPA/GPA, hủy/học lại, tín chỉ tối đa, active course | Ghi câu hỏi cần xác nhận; không tạo CHECK 0..10/0..4 hoặc thuật toán suy đoán |
| DB-12 | P1 | FK không thay thế authorization: Student có thể yêu cầu dữ liệu người khác; Faculty có thể gửi EnrollmentId ngoài lớp | Ràng buộc truy cập theo UserId và phân công trên server; không tin role/StudentId/FacultyId do client gửi |
| DB-13 | P2 | Khóa Identity ghép nhiều nvarchar(450) có thể vượt giới hạn byte khi giá trị dài | Kiểm tra độ dài thực tế và cấu hình Identity đồng bộ; không đổi Id sang GUID hoặc rút độ dài trên DB đã import một cách tự động |
| DB-14 | P2 | nvarchar(max), index đơn và thiếu index log làm khó tối ưu tìm kiếm | Dùng chuỗi có giới hạn cho mã/tên; composite index theo truy vấn, đo đạc trước khi bỏ index hiện có |
| DB-15 | P2 | SEED không idempotent, có thể lỗi role trùng hoặc thêm trùng danh mục; không có transaction toàn file; một số literal tiếng Việt không có tiền tố Unicode | Không chạy lại; nếu sau này cần seed, dùng cơ chế được duyệt, Unicode và transaction; không dùng tài khoản/mật khẩu mẫu làm mặc định |
| DB-16 | P2 | Không có DEFAULT thời gian/cờ; NOT NULL không đồng nghĩa có giá trị nghiệp vụ hợp lệ | Quy định UTC và trách nhiệm sinh giá trị; bổ sung default/CHECK được duyệt, không xem thiếu DEFAULT tự nó là lỗi của EF |

float là kiểu gần đúng; lựa chọn decimal ở đây nhằm kiểm soát lưu trữ số, không xác lập công thức hay thang điểm học vụ. [Microsoft Learn: float và real](https://learn.microsoft.com/en-us/sql/t-sql/data-types/float-and-real-transact-sql?view=sql-server-ver15).

Trong các bảng mới được tạo theo script, PK không khai báo loại index thường là clustered. Với nvarchar lưu tối đa hai byte cho mỗi ký tự khai báo, PK AspNetUserLogins/AspNetUserRoles có tối đa 1.800 byte và AspNetUserTokens 2.700 byte. Đây là rủi ro **độ dài thực tế**, không phải bằng chứng mọi INSERT sẽ lỗi: SQL Server cho phép khai báo chuỗi biến độ dài có tổng trần lớn hơn giới hạn, nhưng khóa thực tế phải vừa giới hạn. SQL Server 2019 có giới hạn key 900 byte clustered, 1.700 byte nonclustered. [Microsoft Learn: giới hạn SQL Server](https://learn.microsoft.com/en-us/sql/sql-server/maximum-capacity-specifications-for-sql-server?view=sql-server-ver15).

### 6.1. Ranh giới tin cậy và bảo mật

| Tài sản / ranh giới | Tình huống lạm dụng cần ngăn | Kiểm soát thiết kế đề nghị |
| --- | --- | --- |
| Request từ Student → hồ sơ/đăng ký/điểm | Đổi StudentId để xem hoặc sửa dữ liệu người khác | Xác định UserId từ phiên đã xác thực, nối profile và kiểm tra quyền trên tài nguyên |
| Request từ Faculty → Enrollment.Grade | Đoán EnrollmentId ngoài phân công hoặc ghi đè điểm mới | Kiểm tra lớp/môn được giao, RowVersion và audit |
| Runtime ứng dụng → SQL Server | Tài khoản ứng dụng có quyền thay schema/xóa hàng loạt | Tách quyền vận hành schema khỏi tài khoản runtime; chỉ cấp quyền cần thiết |
| AuditLogs | Giả actor, xóa dấu vết, ghi PasswordHash/token vào Changes | Actor từ ngữ cảnh server; log chỉ ghi thêm; allowlist payload; hạn chế đọc log |
| AspNetUsers/AspNetUserTokens | Lộ hash, token hoặc thông tin định danh qua DTO/log | Giữ Identity quản lý mật khẩu/token; không trả các cột này về UI, không seed hash thủ công |
| Student/Faculty/AcademicRecords | Lộ ngày sinh, địa chỉ, email/điện thoại và kết quả học tập | Phân loại PII/kết quả học tập; chỉ thu và hiển thị theo mục đích; chốt lưu giữ, sao lưu và quyền truy cập |

Không thêm thuật toán băm mật khẩu riêng để thay Identity. Hash/token không phải dữ liệu được phép đưa vào log thay đổi tổng quát. Thiết kế không tự quy định thời hạn lưu hồ sơ hay nghĩa vụ pháp lý cụ thể; những chính sách này cần được người dùng xác nhận.

## 7. Schema đề xuất cho EF Core Code First

### 7.1. Quyết định thiết kế và phạm vi giữ nguyên

Tất cả thay đổi trong phần 7 là **đề xuất**, chưa áp dụng lên SIMSDb. Mục tiêu là giữ bộ 16 bảng của giảng viên, cải thiện constraints; bổ sung tối thiểu hai bảng cho lớp/lịch nếu chấp thuận mô hình mở rộng. Không đổi tên Faculties thành Instructors hoặc Semesters thành AcademicTerms.

| Thành phần | Quyết định đề xuất | Lý do / phương án không chọn |
| --- | --- | --- |
| 7 bảng Identity và khóa tài khoản dạng string | Giữ bảng, PK/FK và nullability chuẩn đang có; kiểm tra cấu hình/độ dài khóa trước baseline | Tránh chuyển hàng loạt khóa sang GUID trong DB đã import; không tự thiết kế hệ thống tài khoản khác |
| PK nghiệp vụ uniqueidentifier | Giữ Id, tên cột và các quan hệ khoa/môn/sinh viên | Không thay bằng identity int chỉ để tối ưu khi chưa đo |
| StudentId/FacultyId dạng chuỗi trong profile | Giữ tên cột vật lý, bổ sung mô tả đây là business code | C# sau này có thể dùng tên thuộc tính rõ nghĩa và mapping; không buộc đổi tên cột giảng viên |
| Enrollments.Grade | Giữ một điểm cuối cùng nullable, đổi kiểu đề xuất sang decimal | Chưa có yêu cầu điểm thành phần để thêm bảng Grades hoặc GradeComponents |
| AcademicRecords | Giữ kết quả Student–Semester, coi là aggregate/cache có truy vết cách tính | Không tự chọn công thức; nếu đây là hồ sơ đã chốt chính thức thì cần chính sách khác trước khi triển khai |
| AuditLogs | Cải thiện bảng hiện có để lưu cả thay đổi điểm | Chưa cần thêm GradeAuditLogs riêng; chỉ tách nếu có yêu cầu truy vấn, retention hoặc kiểm soát chuyên biệt |
| PrerequisiteCourseId | Giữ mô hình tối đa một tiên quyết trực tiếp, thêm chống tự tham chiếu | Nếu cần nhiều môn đồng thời, mới đề xuất bảng nối CoursePrerequisites; không suy số lượng từ chữ “prerequisites” |
| CourseSections/SectionMeetings | Bổ sung có điều kiện để đáp ứng lớp phụ trách, timetable và lịch trùng ở SRS | Không thể dùng Semester.StartDate/EndDate làm thời khóa biểu; cần xác nhận lớp có tồn tại độc lập theo kỳ |
| AcademicPrograms, phòng học, điểm danh, học phí | Chưa bổ sung | Không có căn cứ đủ trong bộ tài liệu để tạo các phân hệ hoặc bảng này |
| Tên role | Ưu tiên Administrator/Faculty/Student khớp SEED, chờ xác nhận Admin là tên gọi tắt | Không tạo role thứ tư vì tài liệu dùng từ khác |
| Schema vật lý | Đề xuất dbo được mapping tường minh sau khi kiểm tra DB thật | Script không chỉ định schema; không khẳng định mọi bảng import đang thuộc dbo |

### 7.2. Quy ước cột dùng chung

Nhóm B áp dụng cho Departments, Semesters, Faculties, Students, Courses, Enrollments, AcademicRecords và, nếu duyệt, CourseSections/SectionMeetings. Mỗi bảng gồm **toàn bộ cột B cộng các cột riêng** ở phần dưới; không có cột ngầm nào khác.

| Column nhóm B | SQL type đề xuất | NULL | Ràng buộc / sinh giá trị |
| --- | --- | --- | --- |
| Id | uniqueidentifier | Không | PK; ứng dụng/EF cung cấp GUID, không đổi các Id đã import |
| CreatedAt | datetime2(7) | Không | UTC; DEFAULT SYSUTCDATETIME() đề xuất |
| UpdatedAt | datetime2(7) | Có | UTC; ứng dụng ghi khi cập nhật, không DEFAULT khi tạo |
| IsDeleted | bit | Không | DEFAULT 0; dùng cho soft delete, không thay thế Status |
| RowVersion | rowversion | Không | Database tự sinh; concurrency token, không phải thời gian hay lịch sử thay đổi |

Giữ UTC cho dấu thời gian kỹ thuật; các ngày học vụ/giờ học là ngày/giờ địa phương của trường, cần xác nhận múi giờ trước xử lý lịch. Độ dài chuỗi và decimal(9,4) dưới đây là giới hạn lưu trữ **đề xuất kỹ thuật**, phải kiểm tra dữ liệu hiện có và được duyệt; không tự cắt chuỗi hoặc làm tròn dữ liệu import để vừa kiểu mới.

RowVersion dùng để phát hiện ghi đè giữa các lần sửa cùng bản ghi; EF phải xử lý concurrency conflict, không tự retry đè giá trị của người khác. Nó không ngăn hai đăng ký khác dòng bị trùng lịch. [Microsoft Learn: optimistic concurrency](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).

### 7.3. Identity và liên kết hồ sơ

Giữ **toàn bộ cột, PK, FK, 2 filtered UNIQUE và các index Identity** ở phần 3. Chỉ đề xuất giới hạn FirstName/LastName về nvarchar(100), DEFAULT UTC cho CreatedAt và DEFAULT 1 cho IsActive tùy chỉnh. Các cột PasswordHash, SecurityStamp, ConcurrencyStamp và token giữ đúng ý nghĩa Identity; PasswordHash nullable vẫn hợp lệ với loại tài khoản không có mật khẩu cục bộ.

Khóa User/Role vẫn là nvarchar(450) và các FK phải khớp model baseline. Trước khi chốt mapping khóa ghép dài, cần chọn/kiểm chứng độ dài thực tế của các Id và LoginProvider/ProviderKey/Name; cấu hình giới hạn key của Identity có thể khác DDL này. Không tự rút trần 450 xuống 128 hoặc đổi loại index trên DB đang có. Nếu chọn trần mới, phải áp dụng nhất quán các PK/FK liên quan và kiểm tra toàn bộ dữ liệu. [Microsoft Learn: tùy chỉnh Identity model](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-8.0).

Đề xuất **mỗi User có tối đa một Student và tối đa một Faculty**, nhưng profile có thể chưa có User:

| Liên kết | Constraint đề xuất | ON DELETE |
| --- | --- | --- |
| Students.UserId → AspNetUsers.Id | FK nullable giữ nguyên; UX_Students_UserId UNIQUE WHERE UserId IS NOT NULL | SET NULL giữ nguyên |
| Faculties.UserId → AspNetUsers.Id | FK nullable giữ nguyên; UX_Faculties_UserId UNIQUE WHERE UserId IS NOT NULL | SET NULL giữ nguyên |

Một User có cả hai profile vẫn được phép theo cấu trúc này; nếu nghiệp vụ cấm cần quy tắc khác. Role mapping không được DB tự đồng bộ với profile. Việc cấp account, gán role, tạo/gắn profile cần kiểm tra quyền và tính nguyên tử ở tầng ứng dụng sau này. Ưu tiên vô hiệu hóa IsActive thay vì xóa vật lý User khi cần giữ nguồn tên/họ; hành vi login phải kiểm tra cờ này một cách tường minh.

### 7.4. Departments, Students, Faculties

| Bảng | Cột riêng ngoài B | NULL | Constraints / ghi chú |
| --- | --- | --- | --- |
| Departments | Code nvarchar(50) | Không | UX_Departments_Code UNIQUE, giữ mã kể cả đã soft delete |
| Departments | Name nvarchar(200) | Không | Không rỗng sau trim; tên không bắt buộc UNIQUE |
| Departments | Description nvarchar(1000) | Không | Giữ nullability nguồn; không dùng để chứa dữ liệu bí mật |
| Students | UserId nvarchar(450) | Có | FK + filtered UNIQUE như 7.3 |
| Students | StudentId nvarchar(50) | Không | UX_Students_StudentId UNIQUE, đây là mã sinh viên |
| Students | DateOfBirth date | Không | Chỉ đổi từ datetime2 nếu dữ liệu thực sự là ngày |
| Students | Address nvarchar(500) | Không | PII; giữ yêu cầu nguồn, xem xét tính cần thiết/bắt buộc với người dùng |
| Students | EnrollmentDate date | Không | Ngày nhập học, khác dấu thời gian đăng ký môn |
| Students | DepartmentId uniqueidentifier | Không | FK Departments.Id, NO ACTION |
| Faculties | UserId nvarchar(450) | Có | FK + filtered UNIQUE như 7.3 |
| Faculties | FacultyId nvarchar(50) | Không | UX_Faculties_FacultyId UNIQUE, đây là mã giảng viên |
| Faculties | Title nvarchar(100) | Không | Không tự chuyển thành danh mục chức danh mới |
| Faculties | HireDate date | Không | Chỉ đổi từ datetime2 khi được xác nhận là ngày |
| Faculties | DepartmentId uniqueidentifier | Không | FK Departments.Id, NO ACTION |

Mã không được rỗng/khoảng trắng; chuẩn hóa đầu vào và chốt collation/case/accent trước UNIQUE. Đề xuất duy nhất trên cả bản ghi đang dùng và soft delete để mã không bị tái sử dụng rồi xung đột khi khôi phục; đây là chính sách cần duyệt. Không thêm Department.Head lúc chưa rõ ý nghĩa.

### 7.5. Courses và Semesters

| Bảng | Cột riêng ngoài B | NULL | Constraints / ghi chú |
| --- | --- | --- | --- |
| Courses | Code nvarchar(50) | Không | UX_Courses_Code UNIQUE, kể cả đã soft delete; không rỗng |
| Courses | Title nvarchar(200) | Không | Không rỗng |
| Courses | Description nvarchar(2000) | Không | Giữ ý nghĩa nguồn |
| Courses | Credits int | Không | Đề xuất CHECK Credits >= 0; có chấp nhận 0 và giới hạn trên vẫn cần xác nhận |
| Courses | DepartmentId uniqueidentifier | Không | FK Departments.Id, NO ACTION |
| Courses | AssignedFacultyId uniqueidentifier | Có | FK Faculties.Id, NO ACTION; giữ nguyên phân công nguồn khi chưa có lớp mở |
| Courses | PrerequisiteCourseId uniqueidentifier | Có | FK Courses.Id, NO ACTION; CHECK NULL hoặc khác Id |
| Semesters | Name nvarchar(100) | Không | Không rỗng; chưa áp UNIQUE cho tên hiển thị nếu chưa rõ quy tắc đặt tên |
| Semesters | StartDate date | Không | Đề xuất CHECK StartDate <= EndDate |
| Semesters | EndDate date | Không | Ngày cuối kỳ; bao gồm/không bao gồm cần chốt cho logic lịch |
| Semesters | IsActive bit | Không | DEFAULT 0 đề xuất; không đặt UNIQUE chỉ cho phép một kỳ active khi nguồn chưa quy định |

Không dùng CHECK một hàng để hứa ngăn chu trình tiên quyết nhiều hàng. Ứng dụng cần kiểm tra đồ thị trong một thao tác cập nhật có kiểm soát đồng thời. Không thêm điều kiện sinh viên phải cùng Department với Course hoặc Faculty vì nguồn không nêu.

### 7.6. Enrollments và AcademicRecords

| Bảng | Cột riêng ngoài B | NULL | Constraints / ghi chú |
| --- | --- | --- | --- |
| Enrollments | StudentId uniqueidentifier | Không | FK Students.Id, NO ACTION; khác Students.StudentId dạng mã |
| Enrollments | CourseId uniqueidentifier | Không | FK Courses.Id, NO ACTION |
| Enrollments | SemesterId uniqueidentifier | Không | FK Semesters.Id, NO ACTION |
| Enrollments | EnrollmentDate datetime2(7) | Không | Thời điểm đăng ký UTC; DEFAULT SYSUTCDATETIME() đề xuất |
| Enrollments | Grade decimal(9,4) | Có | Giữ điểm cuối cùng tại đây; NULL chưa có điểm, không đồng nghĩa 0 |
| Enrollments | Status nvarchar(20) | Không | Bổ sung theo SDD/SRS; đề nghị Registered/Withdrawn và CHECK theo tập trạng thái được duyệt |
| AcademicRecords | StudentId uniqueidentifier | Không | FK Students.Id, **NO ACTION thay CASCADE** |
| AcademicRecords | SemesterId uniqueidentifier | Không | FK Semesters.Id, **NO ACTION thay CASCADE** |
| AcademicRecords | GPA decimal(9,4) | Có | NULL khi chưa tính/chưa đủ chính sách, không tự gán 0 |
| AcademicRecords | CPA decimal(9,4) | Có | Không chốt công thức hoặc miền 0..4/0..10 |
| AcademicRecords | AcademicStatus nvarchar(50) | Có | Cho phép chưa xác định; không sáng tác xếp loại học vụ |
| AcademicRecords | CalculatedAt datetime2(7) | Có | Bổ sung kỹ thuật để biết lần tính gần nhất, UTC |
| AcademicRecords | CalculationRuleVersion nvarchar(50) | Có | Bổ sung để nhận diện bộ quy tắc đã được phê duyệt; không tự tạo phiên bản công thức |

Đề xuất UX_Enrollments_StudentId_CourseId_SemesterId UNIQUE **trên toàn bộ dòng**, gồm soft delete/Withdrawn: một dòng đăng ký cho một Student–Course–Semester, khi đăng ký lại trong cùng kỳ thì xử lý trạng thái trên dòng đó và ghi audit. Đây là giả định cần xác nhận; nếu nghiệp vụ cho nhiều lần học/đăng ký cùng môn trong cùng kỳ, phải đổi khóa nghiệp vụ và mô hình attempt trước triển khai.

UX_AcademicRecords_StudentId_SemesterId UNIQUE bảo đảm một kết quả tổng hợp mỗi kỳ. Chưa thêm Grade CHECK theo thang, công thức GPA/CPA, ngưỡng đạt hoặc xếp loại. decimal(9,4) không có nghĩa trường đã chấp thuận bốn số lẻ cho kết quả hiển thị.

Status mô tả đăng ký/hủy theo SRS; IsDeleted dành cho vòng đời bản ghi. Không suy rằng tất cả dòng IsDeleted hiện có là Withdrawn. Không tự xóa điểm khi hủy và không tự xác định điểm Withdrawn có tham gia GPA/CPA; các việc này cần chính sách. Định nghĩa Credits dùng cho lịch sử khi Course.Credits thay đổi cũng phải được chốt; chưa tự thêm snapshot/khóa sửa tín chỉ.

Nếu AcademicRecords là cache: khi điểm/đăng ký/tín chỉ liên quan thay đổi, phải cập nhật hoặc đánh dấu chưa còn kết quả hợp lệ theo một cơ chế được duyệt; không để GPA/CPA cũ tiếp tục hiển thị như mới. Nếu kết quả đã chốt phải bất biến, cần xác nhận mô hình snapshot thay vì áp cơ chế cache này.

### 7.7. AuditLogs: tận dụng lịch sử hiện có

AuditLogs không dùng RowVersion hoặc cơ chế cập nhật chung. Giữ PK Id uniqueidentifier và các tên cột nguồn; cấu trúc đề nghị:

| Column | SQL type | NULL | Ràng buộc / ghi chú |
| --- | --- | --- | --- |
| Id | uniqueidentifier | Không | PK, ứng dụng cấp |
| UserId | nvarchar(450) | Có | FK AspNetUsers.Id, NO ACTION; NULL chỉ cho tác nhân hệ thống được xác định trên server |
| Action | nvarchar(50) | Không | Không rỗng; tên thao tác do server đặt |
| EntityName | nvarchar(128) | Không | Không rỗng; allowlist loại đối tượng |
| EntityId | nvarchar(450) | Không | Không rỗng; giữ tham chiếu đa hình, không giả định đây là FK |
| Changes | nvarchar(max) | Không | JSON hợp lệ đề xuất, CHECK ISJSON(Changes)=1; kiểm tra cấu trúc payload tại ứng dụng |
| CreatedAt | datetime2(7) | Không | UTC, DEFAULT SYSUTCDATETIME() |
| UpdatedAt | datetime2(7) | Có | Giữ cột tương thích nhưng CHECK UpdatedAt IS NULL |
| IsDeleted | bit | Không | DEFAULT 0, CHECK IsDeleted = 0 |

Đề xuất log **chỉ ghi thêm**, runtime không được sửa/xóa lịch sử; không đưa AuditLogs qua luồng soft delete chung. FK UserId NO ACTION chặn xóa User đã có audit, dù FK profile vẫn là SET NULL; phải duyệt chính sách lưu giữ trước nếu muốn xóa/ẩn danh tài khoản.

Cần rà lại UserId dạng chuỗi tự do và Changes dạng văn bản hiện có trước khi thêm FK/CHECK; không tự gán NULL, bỏ actor cũ hoặc chuyển nội dung không phải JSON. EntityName/EntityId vẫn chưa có FK thật: ứng dụng xác thực đối tượng và ghi log cùng transaction với thay đổi nghiệp vụ. Nếu cần DB bảo đảm riêng quan hệ điểm–log, khi đó mới cân nhắc GradeAuditLogs với EnrollmentId FK.

Với đổi điểm, payload đề nghị chỉ chứa định danh Enrollment, tên trường, giá trị cũ/mới và lý do nếu được yêu cầu; actor/thời gian lấy ở server. Không sao chép PasswordHash, token hoặc toàn bộ PII của người dùng vào Changes. Không chọn quy trình phê duyệt điểm chỉ từ việc có audit.

### 7.8. Mở rộng có căn cứ SRS: CourseSections và SectionMeetings

**Phương án A:** giữ 16 bảng, áp các cải thiện được duyệt ở trên; phù hợp phần nghiệp vụ đơn giản nhưng chưa đáp ứng timetable/kiểm tra trùng lịch trong SRS.

**Phương án B đề nghị nếu thực hiện đầy đủ phần lịch học của SRS:** thêm hai bảng dưới đây, tổng cộng 18 bảng gồm lịch sử EF. Đây là mở rộng chờ xác nhận, không mô tả bảng đang tồn tại trong SIMSDb. Không thêm mô hình lớp cố định theo khóa, sĩ số tối đa, phòng học hoặc giảng dạy đồng thời nhiều giảng viên khi nguồn chưa đủ rõ.

#### CourseSections

Gồm toàn bộ nhóm B và các cột:

| Column riêng | SQL type | NULL | Constraints / ý nghĩa |
| --- | --- | --- | --- |
| CourseId | uniqueidentifier | Không | FK Courses.Id, NO ACTION |
| SemesterId | uniqueidentifier | Không | FK Semesters.Id, NO ACTION |
| SectionCode | nvarchar(50) | Không | Không rỗng; mã lớp trong phạm vi môn/học kỳ |
| AssignedFacultyId | uniqueidentifier | Có | FK Faculties.Id, NO ACTION; giữ được lớp chưa phân công |
| IsActive | bit | Không | DEFAULT 0 đề xuất; trạng thái mở hoạt động/đăng ký cần chốt rõ |

UX_CourseSections_CourseId_SemesterId_SectionCode UNIQUE, giữ cả dòng soft delete. AK_CourseSections_Id_CourseId_SemesterId UNIQUE dùng làm principal key cho FK ghép bên Enrollment.

Mỗi lớp thuộc một môn và một học kỳ, có tối đa một giảng viên được phân công theo phương án này. Khi có lớp mở, Course.AssignedFacultyId chỉ còn là phân công mặc định; Section.AssignedFacultyId mới xác định người phụ trách lớp cụ thể. Thay đổi mặc định không tự viết lại lịch sử lớp cũ. Sự chuyển nghĩa này cần xác nhận; nếu không chấp thuận thì giữ phương án A, không dùng cả hai như hai nguồn quyền ngang nhau.

#### SectionMeetings

Gồm toàn bộ nhóm B và các cột:

| Column riêng | SQL type | NULL | Constraints / ý nghĩa |
| --- | --- | --- | --- |
| CourseSectionId | uniqueidentifier | Không | FK CourseSections.Id, NO ACTION |
| DayOfWeek | tinyint | Không | Đề xuất quy ước 1 = Monday, 7 = Sunday; CHECK 1..7 |
| EffectiveFrom | date | Không | CHECK EffectiveFrom <= EffectiveTo |
| EffectiveTo | date | Không | Khoảng ngày có hiệu lực; ứng dụng kiểm tra nằm trong kỳ |
| StartTime | time(0) | Không | CHECK StartTime < EndTime |
| EndTime | time(0) | Không | Khoảng giờ [StartTime, EndTime), hai buổi chạm đầu/cuối không tự coi là trùng |

UX_SectionMeetings_ExactSlot UNIQUE trên (CourseSectionId, DayOfWeek, EffectiveFrom, EffectiveTo, StartTime, EndTime) ngăn dòng lịch trùng hoàn toàn, kể cả soft delete theo chính sách giữ dòng đề xuất. Nó **không** ngăn mọi khoảng thời gian giao nhau. Quy ước này là lịch lặp theo tuần trong một khoảng ngày; buổi qua nửa đêm phải được biểu diễn thành hai khoảng hoặc thiết kế khác sau khi xác nhận. Chưa có dữ liệu ngoại lệ ngày nghỉ, tuần lẻ/chẵn hoặc timezone; không hứa mô hình đã bao phủ các quy định chưa nêu.

EF Core 8 với SQL Server hỗ trợ DateOnly/TimeOnly; có thể mapping các cột date/time mới theo kiểu tương ứng, không cần chuyển sang chuỗi. Chưa thay đổi kiểu các cột cũ nếu chưa kiểm tra phần giờ sẽ bị mất khi đổi sang date. [Microsoft Learn: DateOnly/TimeOnly trong EF8](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-8.0/whatsnew#dateonlytimeonly-supported-on-sql-server).

#### Enrollments khi chọn phương án B

Bổ sung CourseSectionId uniqueidentifier **NOT NULL trong schema đích**. Khi chuẩn bị chuyển dữ liệu sau này, cần giai đoạn nullable và ánh xạ được kiểm chứng; không tự bịa lớp hoặc giảng viên lịch sử cho các đăng ký đang có.

Giữ CourseId/SemesterId của giảng viên để giảm thay đổi cấu trúc, nhưng **bắt buộc FK ghép**:

- Enrollments(CourseSectionId, CourseId, SemesterId) → CourseSections(Id, CourseId, SemesterId), ON DELETE NO ACTION.
- Giữ FK trực tiếp CourseId → Courses và SemesterId → Semesters, đều NO ACTION.
- Giữ UNIQUE StudentId/CourseId/SemesterId theo giả định ở 7.6; có thể không cần UNIQUE riêng StudentId/CourseSectionId vì khóa trên và FK ghép đã ngăn trường hợp đó.

Đây là dư thừa dữ liệu được kiểm soát, đổi lấy tương thích với script gốc. Chỉ thêm CourseSectionId FK đơn sẽ không ngăn Enrollment khai CourseId/SemesterId khác lớp. Phương án loại hai cột khỏi Enrollment chuẩn hóa hơn nhưng thay đổi nhiều cấu trúc gốc; chưa chọn trong đề xuất bảo toàn này. EF Core hỗ trợ FK ghép tham chiếu alternate key, cần giữ đúng thứ tự cột. [Microsoft Learn: foreign/principal keys](https://learn.microsoft.com/en-us/ef/core/modeling/relationships/foreign-and-principal-keys).

### 7.9. Tổng hợp constraints và index schema đề xuất

Tất cả PK nguồn được giữ; 7.2–7.8 mô tả đủ cột đích theo cơ chế kế thừa nhóm B. Các bảng Identity và lịch sử EF giữ cấu trúc ở phần 3 cùng điều chỉnh được nêu rõ ở 7.3. Phương án A không có hai bảng lớp/lịch hoặc Enrollments.CourseSectionId.

| Nhóm | Constraint / index đề nghị |
| --- | --- |
| Mã nghiệp vụ | UX_Departments_Code; UX_Courses_Code; UX_Students_StudentId; UX_Faculties_FacultyId |
| Hồ sơ–Identity | Đổi hai IX_UserId thường thành filtered UNIQUE khi duyệt giới hạn mỗi loại 0..1 profile; không tạo cả hai index tương đương |
| Đăng ký và aggregate | UX_Enrollments_StudentId_CourseId_SemesterId; UX_AcademicRecords_StudentId_SemesterId |
| CHECK cơ bản | Mã/tên bắt buộc không rỗng; Credits không âm theo đề xuất; ngày bắt đầu không sau ngày kết thúc; Course không tự tiên quyết; Status theo tập được duyệt |
| CHECK chưa thể chốt | Miền Grade/GPA/CPA; AcademicStatus; điều kiện đạt và giới hạn tín chỉ học kỳ — chờ chính sách, không ghi các ngưỡng suy đoán |
| Toàn bộ FK nghiệp vụ | NO ACTION, trừ hai FK profile–User giữ SET NULL; hai FK AcademicRecords bỏ CASCADE theo đề xuất |
| FK Identity | Giữ CASCADE như nguồn cho claims/logins/roles/tokens; không cascade từ Identity sang hồ sơ học vụ |
| Audit | FK UserId NO ACTION; CHECK JSON hợp lệ, UpdatedAt NULL, IsDeleted = 0; IX_AuditLogs_UserId_CreatedAt và IX_AuditLogs_EntityName_EntityId_CreatedAt |
| Lớp/lịch, chỉ phương án B | UX lớp, AK lớp, UX lịch và FK ghép ở 7.8; IX_CourseSections_SemesterId_IsActive; IX_CourseSections_AssignedFacultyId_SemesterId |
| Danh sách sinh viên lớp, chỉ B | IX_Enrollments_CourseSectionId_Status; đo truy vấn trước cân nhắc INCLUDE StudentId/Grade |
| Index đang có | Giữ index không bị thay thế; composite UNIQUE có thể làm một index đơn dư thừa nhưng không xóa khi chưa xem kế hoạch truy vấn |

UNIQUE trên mã chưa tự quy định phân biệt hoa/thường/dấu; phải chốt theo collation/chuẩn hóa. Không đặt UNIQUE trên Semester.IsActive hoặc Department.Name vì nguồn chưa có quy tắc như vậy.

### 7.10. Các quy tắc integrity phải nằm ngoài CHECK một hàng

1. **Đăng ký:** xác thực actor, Student còn hợp lệ, Course/Semester và nếu có Section đang được phép đăng ký; không gán StudentId theo dữ liệu client mà bỏ qua profile.
2. **Trùng và đồng thời:** UNIQUE chặn hai dòng cùng khóa nghiệp vụ. Điều kiện lịch trùng, tổng tín chỉ hoặc tiên quyết cần kiểm tra trong transaction với cơ chế đồng bộ theo sinh viên/phạm vi tài nguyên phù hợp; chỉ đọc trước rồi INSERT hoặc chỉ có RowVersion trên Enrollment chưa đủ chống race giữa hai dòng khác nhau.
3. **Lịch:** kiểm tra các khoảng ngày thực sự có buổi cùng thứ, khoảng giờ giao nhau và khoảng nằm trong Semester. Nếu giảng viên sửa lịch sau khi có đăng ký, phải xác định cơ chế kiểm tra lại; không chỉ kiểm tra ở lúc đăng ký lần đầu.
4. **Tiên quyết:** chống chu trình khi sửa đồ thị; điều kiện “đã đạt” chỉ được triển khai sau khi có quy tắc điểm/học lại. Nếu cần nhiều tiên quyết, phải duyệt bảng nối trước.
5. **Chấm điểm:** Faculty đúng phân công hoặc Administrator có quyền được duyệt; thay đổi Grade và ghi AuditLogs trong cùng transaction. Kiểm tra RowVersion, không ghi đè im lặng khi xung đột.
6. **Kết quả tính:** GPA/CPA không nhập thủ công như một giá trị độc lập nếu đã chọn mô hình aggregate; cần thống nhất nguồn dữ liệu, cách tính và cách giữ/khôi phục kết quả hợp lệ.
7. **Soft delete/khôi phục:** không cho tạo quan hệ mới với cha bị soft delete; lịch sử vẫn cần đọc được theo quyền phù hợp. Filter truy vấn EF không phải FK hoặc authorization và cần luồng khôi phục có kiểm soát.
8. **Vòng đời dữ liệu:** vô hiệu hóa tài khoản không tự đồng nghĩa xóa profile/điểm; không tái sử dụng mã hoặc xóa lịch sử khi chưa có chính sách đã duyệt.

### 7.11. Liên kết với Clean Architecture và database đã import

Domain giữ kiểu nghiệp vụ, Guid Id và string UserId nếu cần; không bắt Domain tham chiếu IdentityUser hoặc EF Core. Application định nghĩa use case/abstraction. Persistence chứa AppUser/Identity mapping, model configuration và cơ chế lưu trữ về sau; Web là composition root. Không thêm project thứ năm trong bước thiết kế này.

Đối với Code First trên database sẵn có, việc có một hàng __EFMigrationsHistory không tự tạo model snapshot trong source. Trước công việc triển khai được cấp phép sau này, cần đối chiếu schema thực và lịch sử với model nguồn. Ưu tiên khôi phục migration/snapshot gốc nếu có thể kiểm chứng; nếu phải lập baseline mới, cần một phương án được review cho cả database mới và database đã import. Không chạy lại InitialCreate, không xóa/giả mạo lịch sử để “khớp” mà chưa có phương án được duyệt. EF lưu các migration đã áp dụng trong bảng lịch sử. [Microsoft Learn: migrations history](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/history-table).

Tài liệu này không cung cấp lệnh chạy migration/SQL. Các thay đổi kiểu số, độ dài, FK, UNIQUE, JSON hoặc CourseSectionId phải qua kiểm tra dữ liệu và phương án bảo toàn riêng; không cho phép tự sửa dữ liệu để constraint mới tạo được.

## 8. Entity Relationship Diagrams

Các sơ đồ phân biệt **schema từ script** và **schema đề xuất phương án B**. Chỉ vẽ cột khóa cùng một số cột quan trọng để dễ đọc; danh mục đầy đủ kiểu/NULL/constraint nằm ở phần 3 và 7. Cardinality o| = 0..1, || = đúng 1, o{ = 0..N. AcademicRecords không phải quan hệ 1:1 với Student, vì một Student có nhiều học kỳ.

### 8.1. ERD hiện tại theo DatabaseScript.sql

```mermaid
erDiagram
    __EFMigrationsHistory {
        string MigrationId PK
        string ProductVersion
    }
    AspNetRoles {
        string Id PK
        string NormalizedName
    }
    AspNetUsers {
        string Id PK
        string NormalizedUserName
        string NormalizedEmail
        boolean IsActive
    }
    AuditLogs {
        uniqueidentifier Id PK
        string UserId
        string EntityName
        string EntityId
        string Changes
    }
    Departments {
        uniqueidentifier Id PK
        string Code
    }
    Semesters {
        uniqueidentifier Id PK
        string Name
        datetime2 StartDate
        datetime2 EndDate
        boolean IsActive
    }
    AspNetRoleClaims {
        int Id PK
        string RoleId FK
    }
    AspNetUserClaims {
        int Id PK
        string UserId FK
    }
    AspNetUserLogins {
        string LoginProvider PK
        string ProviderKey PK
        string UserId FK
    }
    AspNetUserRoles {
        string UserId PK, FK
        string RoleId PK, FK
    }
    AspNetUserTokens {
        string UserId PK, FK
        string LoginProvider PK
        string Name PK
    }
    Faculties {
        uniqueidentifier Id PK
        string UserId FK
        string FacultyId
        uniqueidentifier DepartmentId FK
    }
    Students {
        uniqueidentifier Id PK
        string UserId FK
        string StudentId
        uniqueidentifier DepartmentId FK
    }
    Courses {
        uniqueidentifier Id PK
        string Code
        int Credits
        uniqueidentifier DepartmentId FK
        uniqueidentifier AssignedFacultyId FK
        uniqueidentifier PrerequisiteCourseId FK
    }
    AcademicRecords {
        uniqueidentifier Id PK
        uniqueidentifier StudentId FK
        uniqueidentifier SemesterId FK
        float GPA
        float CPA
    }
    Enrollments {
        uniqueidentifier Id PK
        uniqueidentifier StudentId FK
        uniqueidentifier CourseId FK
        uniqueidentifier SemesterId FK
        float Grade
    }
    AspNetRoles ||..o{ AspNetRoleClaims : RoleId
    AspNetUsers ||..o{ AspNetUserClaims : UserId
    AspNetUsers ||..o{ AspNetUserLogins : UserId
    AspNetRoles ||--o{ AspNetUserRoles : RoleId
    AspNetUsers ||--o{ AspNetUserRoles : UserId
    AspNetUsers ||--o{ AspNetUserTokens : UserId
    AspNetUsers o|..o{ Faculties : UserId
    Departments ||..o{ Faculties : DepartmentId
    AspNetUsers o|..o{ Students : UserId
    Departments ||..o{ Students : DepartmentId
    Courses o|..o{ Courses : PrerequisiteCourseId
    Departments ||..o{ Courses : DepartmentId
    Faculties o|..o{ Courses : AssignedFacultyId
    Semesters ||..o{ AcademicRecords : SemesterId
    Students ||..o{ AcademicRecords : StudentId
    Courses ||..o{ Enrollments : CourseId
    Semesters ||..o{ Enrollments : SemesterId
    Students ||..o{ Enrollments : StudentId
```

AuditLogs và __EFMigrationsHistory đứng riêng trong sơ đồ hiện tại vì script không khai báo FK cho chúng. Các index UserId thường không biến profile thành quan hệ 1:1.

### 8.2. ERD schema đề xuất khi chọn phương án B

```mermaid
erDiagram
    __EFMigrationsHistory {
        string MigrationId PK
        string ProductVersion
    }
    AspNetRoles {
        string Id PK
        string NormalizedName
    }
    AspNetUsers {
        string Id PK
        string NormalizedUserName
        string NormalizedEmail
        boolean IsActive
    }
    AuditLogs {
        uniqueidentifier Id PK
        string UserId FK
        string EntityName
        string EntityId
        string Changes
    }
    Departments {
        uniqueidentifier Id PK
        string Code UK
    }
    Semesters {
        uniqueidentifier Id PK
        string Name
        date StartDate
        date EndDate
        boolean IsActive
    }
    AspNetRoleClaims {
        int Id PK
        string RoleId FK
    }
    AspNetUserClaims {
        int Id PK
        string UserId FK
    }
    AspNetUserLogins {
        string LoginProvider PK
        string ProviderKey PK
        string UserId FK
    }
    AspNetUserRoles {
        string UserId PK, FK
        string RoleId PK, FK
    }
    AspNetUserTokens {
        string UserId PK, FK
        string LoginProvider PK
        string Name PK
    }
    Faculties {
        uniqueidentifier Id PK
        string UserId FK, UK
        string FacultyId UK
        uniqueidentifier DepartmentId FK
    }
    Students {
        uniqueidentifier Id PK
        string UserId FK, UK
        string StudentId UK
        uniqueidentifier DepartmentId FK
    }
    Courses {
        uniqueidentifier Id PK
        string Code UK
        int Credits
        uniqueidentifier DepartmentId FK
        uniqueidentifier AssignedFacultyId FK
        uniqueidentifier PrerequisiteCourseId FK
    }
    AcademicRecords {
        uniqueidentifier Id PK
        uniqueidentifier StudentId FK
        uniqueidentifier SemesterId FK
        decimal GPA
        decimal CPA
        datetime2 CalculatedAt
        string CalculationRuleVersion
        rowversion RowVersion
    }
    Enrollments {
        uniqueidentifier Id PK
        uniqueidentifier StudentId FK
        uniqueidentifier CourseId FK
        uniqueidentifier SemesterId FK
        decimal Grade
        uniqueidentifier CourseSectionId FK
        string Status
        rowversion RowVersion
    }
    CourseSections {
        uniqueidentifier Id PK
        uniqueidentifier CourseId FK
        uniqueidentifier SemesterId FK
        string SectionCode
        uniqueidentifier AssignedFacultyId FK
        boolean IsActive
        rowversion RowVersion
    }
    SectionMeetings {
        uniqueidentifier Id PK
        uniqueidentifier CourseSectionId FK
        tinyint DayOfWeek
        date EffectiveFrom
        date EffectiveTo
        time StartTime
        time EndTime
        rowversion RowVersion
    }
    AspNetRoles ||..o{ AspNetRoleClaims : RoleId
    AspNetUsers ||..o{ AspNetUserClaims : UserId
    AspNetUsers ||..o{ AspNetUserLogins : UserId
    AspNetRoles ||--o{ AspNetUserRoles : RoleId
    AspNetUsers ||--o{ AspNetUserRoles : UserId
    AspNetUsers ||--o{ AspNetUserTokens : UserId
    AspNetUsers o|..o| Faculties : UserId_UNIQUE
    Departments ||..o{ Faculties : DepartmentId
    AspNetUsers o|..o| Students : UserId_UNIQUE
    Departments ||..o{ Students : DepartmentId
    Courses o|..o{ Courses : PrerequisiteCourseId
    Departments ||..o{ Courses : DepartmentId
    Faculties o|..o{ Courses : AssignedFacultyId
    Semesters ||..o{ AcademicRecords : SemesterId
    Students ||..o{ AcademicRecords : StudentId
    Courses ||..o{ Enrollments : CourseId
    Semesters ||..o{ Enrollments : SemesterId
    Students ||..o{ Enrollments : StudentId
    AspNetUsers o|..o{ AuditLogs : UserId
    Courses ||..o{ CourseSections : CourseId
    Semesters ||..o{ CourseSections : SemesterId
    Faculties o|..o{ CourseSections : AssignedFacultyId
    CourseSections ||..o{ SectionMeetings : CourseSectionId
    CourseSections ||..o{ Enrollments : FK_section_course_semester
```

UK trên UserId profile là UNIQUE có filter cho giá trị khác NULL. Các UNIQUE ghép của Enrollments/AcademicRecords/CourseSections và alternate key của Section nằm trong 7.6–7.9; không hiểu từng thuộc tính của khóa ghép là duy nhất riêng lẻ. Sơ đồ không biểu diễn trạng thái ON DELETE: dùng bảng quyết định ở 7.9, đặc biệt AcademicRecords đề nghị NO ACTION.

Nếu chỉ duyệt phương án A, bỏ CourseSections/SectionMeetings và CourseSectionId cùng FK ghép khỏi sơ đồ đề xuất; việc đáp ứng timetable vẫn là phần chưa giải quyết. Không vẽ Grades/AcademicPrograms/GradeAuditLogs như các bảng đã được chấp thuận.

## 9. Các quyết định cần xác nhận

| Mã | Cần xác nhận trước triển khai liên quan | Đề nghị hiện tại / phần chưa chốt |
| --- | --- | --- |
| CONF-01 | Chọn 16 bảng cải thiện hay mở rộng thành 18 bảng để đáp ứng lịch học SRS? | Đề nghị B nếu SRS timetable nằm trong phạm vi; chưa tự triển khai lớp/lịch |
| CONF-02 | Course là danh mục và CourseSection là lớp mở theo kỳ? Một hay nhiều Faculty phụ trách? | Giữ Faculties/Semesters; đề xuất tối đa một giảng viên trên mỗi lớp, phân công lịch sử không tự đổi |
| CONF-03 | Một Student được một dòng Course/Semester hay nhiều attempt/lớp cùng môn trong cùng kỳ? Đăng ký lại sau hủy xử lý thế nào? | UNIQUE Student/Course/Semester toàn dòng chỉ áp dụng khi giả định một dòng được duyệt |
| CONF-04 | Identity cần giới hạn mỗi loại profile 0..1 hay cho nhiều hồ sơ? Có cho một người vừa Student vừa Faculty không? | Đề xuất filtered UNIQUE từng bảng, cho phép profile chưa gắn User; chưa cấm đồng thời hai loại |
| CONF-05 | Role chính thức là Administrator hay Admin; quyền quản trị điểm/phân công cụ thể? | Ưu tiên tên trong SEED, không tự tạo role mới; ma trận quyền cần duyệt |
| CONF-06 | Dữ liệu Identity thực tế, loại Id và trần key có khớp cấu hình EF/Identity sẽ dùng không? Email có bắt buộc/duy nhất không? | Giữ string Id và EmailIndex nguồn đến khi đối chiếu; chưa áp UNIQUE email hoặc rút độ dài hàng loạt |
| CONF-07 | Chấp thuận độ dài mã/tên, chuẩn hóa/collation và không tái sử dụng mã đã soft delete? | Độ dài/UNIQUE phần 7 là đề xuất, không phải quy định học vụ có sẵn |
| CONF-08 | Grade là một điểm tổng kết hay nhiều thành phần? Thang điểm, precision, làm tròn và ngưỡng đạt? | Giữ Grade trên Enrollment; decimal(9,4) là gợi ý lưu trữ, chưa có CHECK thang |
| CONF-09 | Công thức GPA/CPA, môn loại trừ, học lại/hủy/điểm thiếu; Credits thay đổi ảnh hưởng lịch sử thế nào? | Không tự đặt công thức, quy đổi, snapshot tín chỉ hoặc tính lại hồi tố |
| CONF-10 | AcademicRecords là cache có thể tính lại hay hồ sơ đã chốt? Quy trình công bố/khóa/sửa điểm? | Đề xuất cache có CalculatedAt/CalculationRuleVersion; không mặc định đó là bảng điểm bất biến |
| CONF-11 | Tập Status và chuyển trạng thái Enrollment; quan hệ Status với IsDeleted và Grade? | Registered/Withdrawn là hai giá trị đề nghị từ đăng ký/hủy, không suy diễn dữ liệu cũ |
| CONF-12 | Có nhiều tiên quyết trực tiếp, điều kiện đạt tiên quyết, tín chỉ 0 và giới hạn tín chỉ học kỳ không? | Giữ một FK tiên quyết; không thêm bảng nối hoặc đặt hạn mức số khi chưa xác nhận |
| CONF-13 | Ngày đầu/cuối kỳ, nhiều Semester active, giờ địa phương, buổi qua đêm, lịch ngoại lệ và lớp chưa có lịch? | Lịch đề xuất theo tuần có khoảng hiệu lực; chưa bao phủ mọi ngoại lệ học vụ |
| CONF-14 | Duyệt NO ACTION cho AcademicRecords/audit, giữ SET NULL profile, chính sách xóa/vô hiệu hóa/lưu giữ? | Ưu tiên giữ lịch sử; không biến soft delete thành cam kết xóa sạch PII |
| CONF-15 | AuditLogs cần FK actor/JSON/chỉ ghi thêm thế nào; xử lý log legacy không hợp lệ và quyền đọc log? | Tận dụng bảng hiện có, chưa thêm GradeAuditLogs riêng hoặc sửa dữ liệu cũ |
| CONF-16 | Department.Head có thực sự cần, là trường tên hay FK Faculty? Có cần AcademicPrograms không? | Chưa bổ sung vì nguồn chưa đủ đặc tả |
| CONF-17 | Có thể cung cấp migration/snapshot gốc và cho phép đối chiếu schema import trong bước triển khai sau không? | Chưa chọn hoặc áp phương án baseline, không tự sửa lịch sử EF |
| CONF-18 | Điều kiện kiểm thử yêu cầu tải trang trong 2 giây và các tiêu chí bảo mật/vận hành? | Cần quy mô dữ liệu, tải đồng thời, môi trường và cách đo; schema không tự bảo đảm SLA |

Những mục này là câu hỏi rà soát thiết kế, không phải danh sách tính năng bắt buộc phải bổ sung. Phạm vi nghiệp vụ chưa rõ được giữ ở trạng thái chờ xác nhận.

## 10. Kiểm tra tài liệu và giới hạn kết quả

- Phân tích tĩnh đủ bốn file trong docs/requirements/SRS.md, docs/architecture/SDD.md và database/references và hai tài liệu yêu cầu; kiểm kê tự động bằng xử lý văn bản cho 16 bảng, 115 cột, 16 PK, 18 FK và 19 index để đối chiếu với danh mục đã viết.
- Rà soát tính đúng đắn, dễ đọc, kiến trúc, bảo mật và khả năng truy vấn. Các rủi ro là khả năng schema cho phép, không phải kết quả truy vấn phát hiện dữ liệu lỗi.
- Phân biệt rõ hiện trạng từ script, thay đổi đề xuất và quyết định chưa chốt. ERD được kiểm tra cấu trúc văn bản/khớp tên bảng và FK; chưa render bằng Mermaid engine.
- Xác minh hash các file đã có trước thay đổi; chỉ thêm docs/architecture/database-design.md. Không sửa các file tham chiếu, README, yêu cầu, solution, cấu hình hoặc source code Phase 1.
- Không chạy SQL, không kết nối/chỉnh SIMSDb, không tạo Entity/DbContext/Migration, không chạy Auto Migration/seed, không triển khai UI/CRUD. Không chạy build/test ứng dụng vì chỉ có thay đổi tài liệu.
- Skills đã đọc và áp dụng trong quy trình: using-agent-skills, context-engineering, spec-driven-development, documentation-and-adrs, security-and-hardening, code-review-and-quality. Quyết định/rationale được ghi trong phần 7 ở trạng thái đề xuất; không tạo ADR “Accepted” cho những lựa chọn còn chờ xác nhận.

Kết quả dừng ở tài liệu thiết kế để người dùng kiểm tra; không chuyển sang triển khai EF Core hoặc bước tiếp theo.


