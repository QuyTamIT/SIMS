# SIMS — Persistence Layer (Bước 4)

Ngày: 2026-10-30. Nguồn mapping: `database/references/DatabaseScript.sql`, Domain Entities và phần schema hiện tại trong `database-design.md`.

## Phạm vi và quyết định

- Mapping 8 bảng nghiệp vụ và 7 bảng Identity đúng tên, cột, SQL type, NULL, PK/FK, 19 indexes và delete behaviors nguồn; `__EFMigrationsHistory` do EF quản lý riêng, không phải Domain Entity.
- Giữ nguyên Domain và SQL, không áp các cải tiến còn chờ duyệt. User–Student/Faculty là 1:N nullable, không UNIQUE; AuditLogs.UserId không phải FK. Giữ `float`, `datetime2`, `nvarchar(max)` và CASCADE của AcademicRecords.
- AppUser chỉ thuộc Persistence, kế thừa IdentityUser với FirstName, LastName, IsActive, CreatedAt. Không có tài khoản/role hoặc hash được seed trong code.
- Chưa áp Global Query Filters: bước này chưa chốt chính sách ẩn/khôi phục lịch sử và các quan hệ cha/con bị soft delete. IsDeleted được mapping như dữ liệu nguồn. Không đổi FK bắt buộc thành optional để né warning, không bỏ qua cảnh báo EF; bộ kiểm tra offline nâng warning thành lỗi.
- BaseEntity chỉ chia sẻ CLR properties; 8 Entity là 8 model roots, không tạo bảng BaseEntity/discriminator hoặc TPH/TPT/TPC hierarchy.
- Connection string development dùng Windows Authentication; không lưu mật khẩu sa. Không có gọi database update, EnsureCreated, Migrate hoặc chạy SQL seed.
- Giữ bốn project production. Công cụ `tools/SIMS.ModelValidation` là executable phục vụ kiểm tra offline, không thêm vào solution hoặc kiến trúc production, không thêm NuGet test framework.

## Các bước và kiểm tra

- [x] Đọc Entities, tài liệu và đủ DatabaseScript.sql, SeedData.sql, SeedExtra.sql.
- [x] Restore packages EF Core/SQL Server/Identity đồng bộ 8.0.22.
- [x] DbContext và 8 IEntityTypeConfiguration; Identity model; build Persistence.
- [x] DI và đăng ký ở Web; build solution.
- [x] Kiểm tra EF model so với DDL tham chiếu, indexes/FK/delete actions, query translation, không kết nối database.
- [x] Review và ghi kết quả, giới hạn kiểm thử.

## Lưu ý từ SeedExtra

SeedExtra có INSERT User/UserRole/profile, đăng ký và AcademicRecords, khác với SeedData chỉ tạo role/danh mục. Đây là DML tham khảo, không thay schema chính thức hoặc chứng minh dữ liệu đã import đầy đủ. Các bảng tạm của seed có giới hạn chuỗi riêng không phải độ dài cột thật. Không đưa công thức demo gán GPA/CPA bằng Grade hoặc các giá trị AcademicStatus mẫu thành quy tắc học vụ. Không sao chép hash/tài khoản mẫu vào cấu hình hay code.

## Căn cứ kỹ thuật

Các package 8.0.22 hỗ trợ net8.0 và được pin đồng bộ: [EF Core SQL Server](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.SqlServer/8.0.22), [Identity EF Core](https://www.nuget.org/packages/Microsoft.AspNetCore.Identity.EntityFrameworkCore/8.0.22). Identity key lengths sẽ được mapping tường minh theo SQL, không tự dùng trần 128 cho bảng hiện có. [Microsoft Learn: Identity model](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-8.0).

Required relationships đi với filter chỉ ở một phía có thể gây khác kết quả khi Include do INNER JOIN; việc chọn filter phải có chính sách và kiểm tra riêng trước khi bật. [Microsoft Learn: Global Query Filters](https://learn.microsoft.com/en-us/ef/core/querying/filters).

## File và cấu trúc triển khai

```text
Backend/SIMS.Persistence/
  ApplicationDbContext.cs
  DependencyInjection.cs
  Identity/AppUser.cs
  Configurations/
    EntityConfiguration.cs          # Helper mapping 4 cột chung; không phải mapped base
    DepartmentConfiguration.cs
    StudentConfiguration.cs
    FacultyConfiguration.cs
    CourseConfiguration.cs
    SemesterConfiguration.cs
    EnrollmentConfiguration.cs
    AcademicRecordConfiguration.cs
    AuditLogConfiguration.cs
    AppUserConfiguration.cs
    IdentityConfiguration.cs        # 6 bảng Identity còn lại
tools/SIMS.ModelValidation/
  SIMS.ModelValidation.csproj
  Program.cs
```

Persistence thêm ba PackageReference phiên bản 8.0.22: Microsoft.EntityFrameworkCore, Microsoft.EntityFrameworkCore.SqlServer, Microsoft.AspNetCore.Identity.EntityFrameworkCore. FrameworkReference Microsoft.AspNetCore.App cung cấp phần đăng ký/cookie/token Identity trong class library. Không cài Design/Tools hoặc EF CLI vì bước này không cần tạo migration.

ApplicationDbContext kế thừa IdentityDbContext<AppUser, IdentityRole, string>, gọi cấu hình Identity gốc trước, rồi mapping tường minh theo script. Mỗi Domain Entity là root riêng; không có shadow property hoặc discriminator. GUID nghiệp vụ dùng ValueGeneratedNever theo hợp đồng bên ghi cung cấp khóa; không tự tạo DEFAULT NEWID/NEWSEQUENTIALID, timestamp hoặc cờ mới. Ứng dụng về sau cần gán Id/CreatedAt khi tạo dữ liệu.

Identity User có hai collection Students/Faculties, liên kết bằng UserId nullable, SET NULL; không thêm navigation ngược vào Domain hoặc UNIQUE/1:1. ConcurrencyStamp giữ cơ chế concurrency của Identity; không thêm RowVersion. AuditLogs vẫn có UserId dạng văn bản không FK và Changes không bị ép thành JSON.

`AddPersistence(configuration)` đăng ký DbContext dạng scoped với UseSqlServer, Identity stores và default token providers. Thiếu DefaultConnection sẽ báo lỗi cấu hình, không dùng mật khẩu hoặc server dự phòng. Web gọi extension này trong Program và đặt UseAuthentication trước UseAuthorization; chưa có trang/endpoint đăng nhập, quản trị tài khoản hoặc CRUD.

## Connection string và Identity còn chờ luồng nghiệp vụ

Web đặt DefaultConnection trong appsettings.Development.json, dùng Integrated Security cho `QUYTAMMM\QUYTAM`/`SIMSDb`, Encrypt=True và TrustServerCertificate=False. Ngoài Development phải cung cấp ConnectionStrings:DefaultConnection, ví dụ qua biến môi trường ConnectionStrings__DefaultConnection hoặc secret store. Chưa kiểm chứng quyền Windows/TLS certificate của SQL Server; không tự hạ yêu cầu xác minh chứng chỉ.

IsActive là cột tùy chỉnh được mapping, không mặc nhiên là điều kiện từ chối đăng nhập của SignInManager mặc định. Luồng đăng nhập/khóa tài khoản và kiểm tra IsActive phải được đặc tả khi triển khai xác thực; bước này chưa có login endpoint. IsDeleted không tự biến thao tác Delete thành soft delete; chưa override SaveChanges hoặc thêm audit/tính điểm tự động.

## Kết quả kiểm tra

- Restore solution và công cụ thành công. Restore trong sandbox ban đầu gặp NU1301 do bị chặn HTTPS tới NuGet; restore ngoài sandbox đã giải quyết. Không thêm NoWarn, không tắt NuGet audit hoặc EF warnings.
- Build Persistence và build toàn solution: **0 warning, 0 error**; build solution cuối cùng mất 5,09 giây.
- Offline model validation: **15 bảng Entity, 113 cột, 15 PK, 18 FK, 19 index**, khớp tên/cột/kiểu/NULL, PK, FK/principal key, delete action, uniqueness và index filter của DatabaseScript.sql.
- `__EFMigrationsHistory` với 2 cột là bảng provider quản lý, nên không nằm trong model 15 Entity; không đọc hay chỉnh lịch sử đã import.
- Runtime/design-time model hợp lệ; không có BaseEntity được mapping, hierarchy, shadow property, query filter hoặc seed data. Trong công cụ kiểm tra, warning EF được nâng thành exception; không có warning 10622.
- Phân giải UserManager, RoleManager, SignInManager qua DI thành công. Dịch 6 truy vấn với navigation sang SQL bằng ToQueryString; GenerateCreateScript chỉ sinh chuỗi trong bộ nhớ, không thực thi SQL.
- Connection interceptor cấm mở kết nối sync/async; kết quả **connection attempts = 0**. Công cụ dùng server offline.invalid, không dùng connection string thật của Web.
- Kiểm tra âm tính: sửa UNIQUE trên bản sao DDL dạng .txt trong obj; validator phát hiện đúng IX_Students_UserId uniqueness. Không sửa file SQL gốc, không áp index lên database.
- Đối chiếu SHA-256: toàn bộ Domain, SQL và tài liệu tham chiếu giữ nguyên. Ba file có sẵn được sửa là SIMS.Persistence.csproj, Web/Program.cs và Web/appsettings.Development.json; không đổi project references hoặc solution.

Lệnh chạy lại từ thư mục solution:

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet restore tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj
dotnet run --project tools/SIMS.ModelValidation/SIMS.ModelValidation.csproj --no-restore -- database/references/DatabaseScript.sql
```

## Giới hạn và những khác biệt chưa áp dụng

Không có khác biệt schema được phát hiện giữa EF model và phần bảng Entity trong DDL tham chiếu. Model không chứng minh SIMSDb đang chạy giống script, collation/default schema thực tế hoặc dữ liệu đang hợp lệ; chưa mở kết nối SQL Server để đối chiếu.

Chưa thử login bằng seed accounts, kiểm tra password hash, truy vấn thực, SaveChanges/transaction, round-trip kiểu dữ liệu, constraint/delete behavior trên SQL Server, quyền tài khoản Windows hoặc TLS. Không chạy lại SeedData/SeedExtra, không kiểm tra thuật toán GPA/CPA bằng dữ liệu demo.

Các rủi ro có sẵn vẫn được bảo toàn để tương thích: duplicate business codes/enrollments, float cho điểm, profile UserId không UNIQUE, cascade AcademicRecords và trần khóa ghép Identity dài. Chưa áp decimal, date, UNIQUE mới, CHECK mới, RowVersion, Status, bảng mở rộng hoặc thay đổi delete behavior trong đề xuất thiết kế. Không sinh hoặc áp migration, EnsureCreated, Migrate, seeding hoặc khởi tạo database.

Skills đã đọc và áp dụng: using-agent-skills, spec-driven-development, incremental-implementation, code-review-and-quality; debugging-and-error-recovery được dùng khi xử lý restore sandbox và lỗi thiếu shared framework reference cho AddIdentity. Không khởi tạo Git hoặc commit trong workspace chưa là repository.
