Stop-Process -Id 8492 -Force# Đặc tả Bước 6B — Authorization và ba Dashboard chỉ đọc

**Trạng thái: đã triển khai theo đặc tả được người dùng duyệt.** Giữ phạm vi ba Dashboard chỉ đọc, role authorization, dữ liệu thật, không ghi SIMSDb hoặc triển khai CRUD. Kết quả thực tế và giới hạn nằm tại [dashboard-6b.md](../reports/features/dashboard-6b.md): 57/57 automated PASS, SQL read PASS, live SKIP, browser verification chưa thực hiện được.

## 1. Mục tiêu và ranh giới chức năng

Xây trải nghiệm Dashboard có phân quyền cho Administrator, Faculty và Student bằng ASP.NET Core MVC Razor, Identity, EF Core 8.0.22 và Bootstrap 5 hiện có. Ba Dashboard là ba biến thể của cùng chức năng xem dữ liệu theo quyền; dùng chung quy tắc truy cập, query contracts và thành phần giao diện.

Người dùng đăng nhập được điều hướng đúng vai trò. Server kiểm tra quyền trên mọi endpoint; Faculty/Student chỉ đọc dữ liệu gắn với Identity UserId của mình. Không tạo hoặc sửa tài khoản, gán role, học vụ hoặc schema để làm màn hình/test hoạt động.

Không triển khai CRUD, Registration, Grade editing, Course Registration thực tế, User Management hoặc mô hình lớp học phần mới. Module chưa có phải ghi “Chưa triển khai”, không tạo thao tác giả.

## 2. Hiện trạng đã rà soát

- Bốn project production giữ hướng tham chiếu: Domain độc lập; Application → Domain; Persistence → Application/Domain; Web → Application/Persistence.
- AddIdentity<AppUser, IdentityRole> và EF stores đã có; không cần dựng lại Authentication hoặc cài Identity UI.
- Bước 6A có Login/Logout, IsActive, cookie validation, CSRF, ReturnUrl local, rate limit, HTTP loopback Development và SQL TLS policy. Login mặc định hiện về Home; chưa có role routing hoặc Dashboard controllers/views.
- Chưa có Access Denied view hoặc cấu hình bảo đảm người đã xác thực sai role nhận HTTP 403 với giao diện phù hợp.
- AppUser có collections Students/Faculties. Cả hai Profile.UserId đều nullable và không UNIQUE. Không được giả định mọi user có đúng một profile hoặc lấy bản ghi đầu tiên làm thay thế.
- Course.AssignedFacultyId nullable là phân công hiện có. Chưa có CourseSections hoặc lịch sử giảng viên theo học kỳ; không tự suy diễn một lớp học phần từ Course/Enrollment.
- Các entity nghiệp vụ có IsDeleted; chưa có global query filter. Semester có IsActive. Enrollment không có trạng thái Registered/Withdrawn riêng.
- GPA/CPA là giá trị double đang lưu. Tài liệu Persistence cảnh báo công thức demo của seed không phải quy tắc học vụ chính thức.
- Bootstrap đóng gói trong repo là 5.1.0. Giữ thư viện hiện có; không tự nâng cấp hoặc thêm UI framework/CDN.
- Tên ba role xuất hiện trong SQL tham chiếu. Chưa đối chiếu lại role assignments trên SIMSDb trong giai đoạn đặc tả.
- Workspace chưa có Git. Hai biến credentials chưa có. Chưa chạy test, build hoặc browser verification Bước 6B.

## 3. Authorization, điều hướng và phiên đăng nhập

### 3.1. Hợp đồng endpoint

| Endpoint dự kiến | Quyền server | Hành vi |
| --- | --- | --- |
| GET `/Admin/Dashboard` | `[Authorize(Roles = "Administrator")]` hoặc policy tương đương | Overview toàn hệ thống trong phạm vi dữ liệu cho phép |
| GET `/Faculty/Dashboard` | `[Authorize(Roles = "Faculty")]` hoặc policy tương đương | Dashboard của Faculty profile liên kết user hiện tại |
| GET `/Student/Dashboard` | `[Authorize(Roles = "Student")]` hoặc policy tương đương | Dashboard của Student profile liên kết user hiện tại |
| GET `/Dashboard` | `[Authorize]` | Điều phối theo các role được công nhận, không tự cấp quyền |
| GET `/Account/AccessDenied` | Trang lỗi chung, không trả dữ liệu học vụ | Hiển thị Access Denied và giữ HTTP 403 |

Các role được đối chiếu đúng tên Administrator/Faculty/Student, không tự coi “Admin” là Administrator. Administrator không mặc nhiên truy cập Dashboard Faculty/Student nếu không được gán các role đó.

Anonymous truy cập Dashboard được challenge về Login với ReturnUrl local. User đã xác thực nhưng thiếu role nhận **403**, không redirect vòng về Login hoặc trả 200 cho trang Access Denied. Mỗi endpoint tự kiểm tra role kể cả khi truy cập URL trực tiếp hoặc menu bị sửa trên trình duyệt.

### 3.2. Sau Login và tài khoản nhiều/không có role

- Một role được công nhận: mặc định chuyển thẳng tới Dashboard tương ứng.
- Nhiều role được công nhận: `/Dashboard` hiển thị lựa chọn các Dashboard mà user thực sự có quyền; không chọn role ưu tiên ngầm, không sửa cookie/role assignments khi chọn. Các link vẫn được bảo vệ ở server.
- Không có role được công nhận: trả trang 403 với hướng dẫn liên hệ quản trị viên; không cấp role hoặc dùng một Dashboard mặc định.
- Role ngoài ba tên được hỗ trợ không tạo quyền truy cập mới.
- ReturnUrl hợp lệ trong ứng dụng vẫn được server kiểm tra quyền ở đích. Ví dụ Student được đưa tới `/Admin/Dashboard` qua ReturnUrl phải nhận 403, không được xem dữ liệu Admin. URL ngoài ứng dụng/protocol-relative bị loại bỏ và dùng điều phối theo role.
- User đã đăng nhập mở Login được đưa về bộ điều phối Dashboard. Giữ Logout POST/anti-forgery và hành vi kết thúc cookie của Bước 6A.

### 3.3. Role bị thay đổi khi cookie còn hiệu lực

Đề xuất mở rộng validation cookie đang có: giữ kiểm tra security stamp/IsActive, đọc các role hiện tại qua UserManager và so sánh với role claims của phiên. Nếu khác, từ chối cookie và yêu cầu đăng nhập lại; không tự bổ sung quyền vào cookie cũ. Kiểm tra này chỉ đọc, không cập nhật role hoặc security stamp trong database. Lỗi xác minh quyền phải từ chối truy cập.

## 4. Hợp đồng dữ liệu và giới hạn sở hữu

### 4.1. Clean Architecture

- Application định nghĩa DTO kết quả Dashboard và interface query có ba thao tác Admin/Faculty/Student; không tham chiếu EF, Identity, HttpContext hoặc Web.
- Persistence triển khai interface bằng ApplicationDbContext, LINQ và projection DTO. Các truy vấn đọc dùng AsNoTracking và CancellationToken; không SaveChanges.
- Controller Web chỉ lấy UserId từ principal đã xác thực, kiểm tra authorization, gọi query và trả view. Không nhận StudentId/FacultyId/UserId do query string/form cung cấp để thay đổi chủ sở hữu dữ liệu.
- Web là composition root. Domain, schema, entity mappings và project references giữ nguyên. Không thêm generic repository/unit of work hoặc abstraction không cần thiết.

Ví dụ hình dạng contract dự kiến, tên DTO có thể điều chỉnh khi triển khai mà không đổi phạm vi truy cập:

```csharp
Task<AdminDashboardData> GetAdminAsync(CancellationToken cancellationToken);
Task<FacultyDashboardData> GetFacultyAsync(string userId, CancellationToken cancellationToken);
Task<StudentDashboardData> GetStudentAsync(string userId, CancellationToken cancellationToken);
```

### 4.2. Profile thiếu, trùng hoặc không còn sử dụng được

Tra cứu profile bằng UserId hiện tại và IsDeleted=False, kiểm tra tối đa hai bản ghi để phát hiện nhiều kết quả:

| Kết quả | Hành vi |
| --- | --- |
| Không có profile chưa xóa | Dashboard có trạng thái “Chưa có hồ sơ liên kết”; không đọc học vụ, không lấy profile khác |
| Đúng một profile hợp lệ | Dùng Id của chính profile đó để lọc mọi dữ liệu tiếp theo |
| Nhiều profile chưa xóa | Hiển thị lỗi liên kết hồ sơ chưa rõ ràng; không tự chọn đầu tiên/gộp dữ liệu; không nạp học vụ |
| Liên kết bắt buộc không dùng được | Trạng thái không khả dụng rõ ràng; không dereference null hoặc trả dữ liệu thay thế |

Các trạng thái này không tự sửa quan hệ 1:N thành 1:1 hoặc thêm UNIQUE. Không tạo profile cho user.

### 4.3. Soft delete, lịch sử và số liệu

- Mỗi entity nguồn được hiển thị/đếm phải có IsDeleted=False. Không thêm global query filter làm thay hành vi của toàn ứng dụng trong bước này.
- Enrollment chi tiết chỉ lấy khi Enrollment, Student, Course và Semester liên quan chưa xóa. AcademicRecord chỉ lấy khi record, Student và Semester liên quan chưa xóa.
- Department đã xóa không được hiển thị tên như khoa đang sử dụng; metadata không khả dụng hiển thị dấu “—”/chú thích rõ ràng, không đưa tên khoa khác làm thay thế.
- Admin counts đếm bản ghi chưa xóa của từng bảng; việc tài khoản liên kết bị vô hiệu hóa không tự làm biến mất hồ sơ học vụ. Nhãn/chú thích phải nêu định nghĩa thống kê này.
- Lịch sử Enrollment/AcademicRecord của Student được giữ nếu chưa xóa, dù Semester.IsActive=False. Không loại lịch sử chỉ vì học kỳ đã đóng.
- Thống kê Faculty theo học kỳ hoạt động dùng Semester.IsActive=True và được ghi nhãn đúng theo cờ lưu trong dữ liệu, không suy từ thời gian hiện tại hoặc tự tạo học kỳ.
- “Lượt đăng ký” là số Enrollment thực tế; “Số sinh viên” là số Student.Id khác nhau. Không cộng trùng sinh viên học hai môn, không tự loại Enrollment trùng hoặc sửa dữ liệu nguồn.
- Thống kê dùng aggregate ở database; bảng tối đa 20 dòng theo thứ tự ổn định và ghi rõ giới hạn. Không tải toàn bộ graph hoặc gây N+1; không chạy truy vấn song song trên cùng DbContext.
- Không cache chia sẻ dữ liệu Faculty/Student giữa các user; response chứa thông tin cá nhân/học vụ dùng no-store.

## 5. Nội dung ba Dashboard và menu

### Administrator — `/Admin/Dashboard`

- Topbar hiển thị thông tin tài khoản hiện tại và vai trò; không gửi hash/stamp/token vào ViewModel.
- Bốn cards: tổng Students, Faculties, Courses, Departments chưa xóa, lấy bằng truy vấn thật.
- Thống kê cơ bản theo khoa/danh mục hiện có bằng aggregate hoặc bảng đọc. Nêu rõ phạm vi khi chỉ liệt kê khoa chưa xóa; không giả tỷ lệ tăng trưởng, biểu đồ thời gian hoặc số liệu cứng.
- Sidebar: Dashboard hoạt động; Students, Faculties, Courses, Departments, Enrollments, Academic Records, User Management được ghi “Chưa triển khai”, không có thao tác CRUD giả.

### Faculty — `/Faculty/Dashboard`

- Hiển thị mã giảng viên, họ tên/email của chính tài khoản, chức danh, khoa và thông tin hồ sơ cần thiết; không tải hồ sơ người khác.
- Danh sách Course có AssignedFacultyId bằng Id profile hiện tại, cùng số tín chỉ và khoa khả dụng. Không dùng Course đầu tiên hoặc Faculty đầu tiên làm phân công.
- Cards/thống kê số môn được phân công, lượt Enrollment và số Student.Id khác nhau trong các môn phụ trách ở học kỳ có IsActive=True.
- Bảng tổng hợp theo môn/học kỳ: lượt đăng ký, số sinh viên, số Enrollment đã có Grade. Đây là thông tin điểm/đăng ký đọc được từ quan hệ hiện có, không tự tính điểm tổng kết hoặc suy ra lịch sử giảng dạy.
- Không cho Faculty đọc AcademicRecords/GPA toàn bộ của một Student chỉ vì Student đó có học một môn phụ trách; AcademicRecord hiện không có CourseId để chứng minh phạm vi quyền như vậy.
- Không có phân công: Empty State “Chưa có môn được phân công”. Có môn nhưng không có Enrollment/học kỳ hoạt động: hiển thị danh sách môn thật và trạng thái thiếu dữ liệu liên quan.
- Menu Dashboard/My Courses/Profile dẫn tới phần đọc đã có trong Dashboard. Students/Grade Management ghi “Chưa triển khai” cho các màn hình chi tiết/quản lý. Không tạo CourseSections hoặc trang nhập điểm.

### Student — `/Student/Dashboard`

- Welcome section từ tài khoản hiện tại; Student Information dùng profile xác định bằng Identity UserId, gồm mã sinh viên, khoa, ngày nhập học và thông tin cần thiết.
- My Courses/Enrollment Overview từ Enrollment của đúng Student.Id: môn, tín chỉ, học kỳ, ngày đăng ký và Grade đã lưu; Grade=null hiển thị “Chưa có điểm”, không thay bằng 0.
- Academic Results từ AcademicRecord của đúng Student.Id, cùng Semester tương ứng.
- GPA/CPA chỉ hiển thị giá trị đã lưu, ghi chú chưa xác minh công thức/chính sách học vụ. Không tự tính lại, suy ra thang điểm hoặc tuyên bố số demo là kết quả chính thức. Không chọn tùy tiện một record khi có nhiều record cho cùng học kỳ để tạo summary “mới nhất”.
- Menu Dashboard/My Profile/My Enrollments/Academic Results trỏ phần đọc đã có; Course Registration ghi “Chưa triển khai”. Không thêm form đăng ký môn.

Không phải mọi item sidebar đều là trang riêng: các phần đọc trong Dashboard có thể dùng anchor; item chưa triển khai không giả thành link hành động hoặc endpoint CRUD.

## 6. Hợp đồng UI và design system đề xuất

Định hướng giao diện nội bộ quản lý trường học: rõ thứ bậc, ít hiệu ứng, nền sáng, sidebar navy, cards trắng và primary blue thống nhất với Bootstrap/Login hiện tại. Dùng cùng một bộ thành phần cho ba vai trò; nội dung/menu được chọn từ controller/role thực tế, không từ query parameter do client gửi.

Tra cứu ui-ux-pro-max local không có kết quả toàn bộ phù hợp: phần landing-page/CTA hoặc font gợi ý không phù hợp sản phẩm. Không persist/áp nguyên output đó. Các quyết định dưới đây là đề xuất riêng của project dựa trên Bootstrap và hướng dẫn design-system/frontend đã đọc.

| Thành phần | Quy ước đề xuất |
| --- | --- |
| Màu primitive | Navy `#0F172A`, blue `#0D6EFD`, nền `#F8FAFC`, surface trắng, text `#1E293B`, muted text `#475569` |
| Tokens | Một CSS file có primitive → semantic → component aliases; component không rải hex riêng theo từng role |
| Font | Font hệ thống theo Bootstrap, hỗ trợ tiếng Việt; số dùng tabular-nums khi phù hợp; không Google Fonts/CDN mới |
| Layout desktop | Sidebar khoảng 16rem, topbar gọn, vùng nội dung co giãn; trạng thái active dùng cả nền/chỉ báo và aria-current |
| Mobile/tablet | Sidebar offcanvas từ Bootstrap hiện có; đóng bằng Escape/overlay, trả focus cho nút mở; topbar không che nội dung/focus |
| Khoảng cách | Nhịp 4/8px; khoảng giữa các khu vực 16/24/32px, không dùng khoảng trống kiểu landing page |
| Cards | Số liệu có nhãn/định nghĩa, layout 1/2/4 cột theo viewport, không giả dữ liệu khi query lỗi |
| Tables | Header/caption rõ, nhãn cho Grade=null, responsive overflow trong bảng thay vì cả trang |
| Icons | Bộ SVG nội bộ nhất quán, icon trang trí aria-hidden; nút chỉ có icon phải có accessible name; không dùng emoji cho navigation |
| Trạng thái | Empty, profile missing/ambiguous, error và access denied rõ ràng. Loading chỉ xuất hiện khi có điều hướng/submission thực, không delay/skeleton giả cho trang SSR đã có dữ liệu |
| Accessibility | Contrast chữ thường ít nhất 4.5:1, focus nhìn thấy, không chỉ dùng màu, skip link, heading hợp lý, controls bàn phím/touch đủ lớn |
| Motion | Chuyển trạng thái nhẹ, tôn trọng prefers-reduced-motion; không parallax, chart/animation library hoặc dark mode ngoài phạm vi |

Dashboard dùng Razor layout/partials chung cho sidebar, topbar, metric card và state panel. CSS/JS đóng gói local, phù hợp CSP của Bước 6A; Logout vẫn là POST có token trong layout mới.

## 7. File và quy ước mã dự kiến

- `Backend/SIMS.Application/Dashboards/`: interface query, DTO ba Dashboard và trạng thái profile; không có dependency framework mới.
- `Backend/SIMS.Persistence/Dashboards/`: EF query implementation với điều kiện sở hữu và IsDeleted tường minh; đăng ký trong DependencyInjection hiện có.
- `Frontend/SIMS.Web/Controllers/`: Admin/Faculty/Student Dashboard controllers, dispatcher Dashboard; Account thêm AccessDenied và điều hướng sau Login.
- `Frontend/SIMS.Web/Security/`: role constants/policies, HTTP 403 handling, kiểm tra role claims trong cookie validation hiện có.
- `Frontend/SIMS.Web/Models/` và `Views/Admin`, `Views/Faculty`, `Views/Student`, `Views/Dashboard`, `Views/Account`: ViewModels và Razor cho màn hình/state thực tế.
- `Views/Shared/`: Dashboard layout/partials, liên kết điều hướng từ layout hiện tại nếu cần.
- `wwwroot/css/dashboard.css` và JS local nhỏ nếu cần cho navigation/loading; không chỉnh vendor Bootstrap.
- Mở rộng `tools/SIMS.AuthenticationTests/` bằng role-aware fixture và Dashboard suites. Dự kiến thêm **Microsoft.EntityFrameworkCore.InMemory 8.0.22 chỉ cho test tool** để kiểm tra query isolation trên dữ liệu tổng hợp; không thêm test database trên SQL Server hoặc production package.
- `docs/reports/features/dashboard-6b.md`, README và `docs/tasks/`: báo cáo/thao tác chạy lại sau triển khai. Không sửa Domain, SQL scripts, schema, solution hoặc project reference graph nếu không có nhu cầu mới được duyệt.

Giữ nullable/implicit usings, async/await, LINQ projection rõ ràng và controller mỏng. Không dùng magic user/profile ID hoặc một role dự phòng để làm test/màn hình đạt. Không thêm catch rỗng để biến lỗi thành thống kê 0.

## 8. Kiểm thử và điều kiện nghiệm thu

### HTTP/Identity/authorization độc lập

Mở rộng tool hiện có, dùng Identity password/cookie/role claims pipeline thật và dữ liệu tổng hợp trong bộ nhớ. Không thay bằng một authentication handler luôn cho phép.

- Ba user riêng có Administrator/Faculty/Student: Login → đúng Dashboard, nội dung/menu đúng role.
- Anonymous truy cập mỗi Dashboard → Login; Student → Admin bị 403; Faculty → Student bị 403; các kết hợp chéo khác cũng bị từ chối.
- Role thiếu/không được hỗ trợ → 403; nhiều role → lựa chọn đúng tập quyền, không tự cấp hoặc nâng role.
- URL trực tiếp, query parameter role/user/profile giả và ReturnUrl độc hại không vượt authorization hoặc phạm vi dữ liệu.
- Thu hồi/thay role khi cookie còn hiệu lực khiến phiên phải xác thực lại, không tiếp tục dùng role claim cũ.
- Giữ các kiểm tra IsActive, CSRF, cookie Secure/HttpOnly/SameSite, rate limit, lỗi chung và Logout của Bước 6A. Cập nhật expected redirect theo hành vi mới; không xóa/skip các regression tests để lấy kết quả xanh.
- Logout xong truy cập lại Dashboard phải bị challenge, không thấy dữ liệu từ response cache.

### Query isolation và dữ liệu

- Fixture có ít nhất hai Student và hai Faculty khác user, nhiều Course/Semester/Enrollment/AcademicRecord; mỗi user chỉ nhận đúng dữ liệu của mình.
- Kiểm tra profile null/missing/deleted/ambiguous: không có fallback hoặc truy vấn học vụ của người khác.
- Kiểm tra soft delete trên record và các quan hệ được lọc; Semester inactive vẫn giữ lịch sử Student đúng quy tắc.
- Kiểm tra distinct student count, lượt đăng ký, Grade=null và record học kỳ trùng; không tự tính GPA/CPA.
- Query lỗi phải tạo error state, không thống kê 0 giả. Query được phân giải qua DI, trả DTO và không để entity tracking ngoài ý muốn.
- Test InMemory không chứng minh SQL translation, collation hoặc hành vi relational của SQL Server. Kiểm tra query translation bằng SQL provider và phép đọc SELECT-only trên SIMSDb khi thực hiện được; báo riêng mức đã/chưa xác minh.

### Live và nguyên tắc không thay đổi SIMSDb

- Live Login chỉ khi có SIMS_TEST_EMAIL/SIMS_TEST_PASSWORD, không đoán hoặc lấy password từ hash; từng role được báo kết quả riêng theo account thực sự kiểm thử.
- Trong Bước 6B, test live phải gắn read-only command/SaveChanges guards trước khi mở kết nối. Identity có thể muốn ghi AccessFailedCount hoặc nâng cấp hash dù là Login; nếu cần ghi thì dừng/báo phần live chưa xác minh, không bỏ guard hoặc chỉnh user để làm test đạt.
- Không dùng tài khoản thật để kiểm thử sai nhiều lần/lockout/đổi role. Các trường hợp này chỉ dùng fixture tổng hợp.
- Không tạo SQL database thử, migration, EnsureCreated, Migrate, seed hoặc transaction ghi rồi rollback trên SIMSDb. Test fixtures chỉ nằm trong bộ nhớ tiến trình kiểm thử.
- Không công bố credentials, hash, cookie/token hoặc thông tin học vụ cá nhân trong log, screenshot artifacts hoặc báo cáo. Chỉ số liệu tổng hợp và trạng thái test được lưu.

### Browser/UI và review

- Khi công cụ cho phép, kiểm tra thực tế ở 375, 768, 1024, 1440px và biên 320px: sidebar/mobile, overflow, bảng, active state, Logout, keyboard/focus, empty/error/403 và browser console.
- Visual testing có thể dùng fixture độc lập thay vì credential thật; không sửa/seed SIMSDb để tạo trạng thái chụp ảnh.
- Nếu browser host không khả dụng hoặc thiếu quyền UI như Bước 6A, ghi rõ chưa kiểm tra; HTTP 200 không thay cho browser PASS.
- Review correctness, readability, architecture, security và performance; mutation ít nhất một điều kiện authorization/ownership phải bị test phát hiện trước khi khôi phục source và chạy kiểm tra cuối.

## 9. Lệnh dự kiến sau khi được duyệt

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj
dotnet build tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --offline
# --live chỉ khi có đủ credentials; mode Bước 6B phải giữ database read-only guards.
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --live
dotnet run --project Frontend/SIMS.Web --no-build --no-restore --launch-profile http
```

Đây là lệnh dự kiến, chưa có kết quả Bước 6B. Tool hiện tại cần được mở rộng sau duyệt; đặc biệt không chạy mode live cũ với credentials để chứng minh không ghi database.

## 10. Ràng buộc và quyết định cần duyệt

- Luôn: server authorization, Identity UserId scoping, AsNoTracking, validation, thông báo an toàn, kiểm tra bằng dữ liệu thật hoặc fixture được ghi rõ nguồn.
- Không làm: tự gán role/profile, thay database, mật khẩu hoặc dữ liệu học vụ; tự tạo lịch sử/điểm; CRUD/Registration hoặc bước tiếp theo.
- Các lựa chọn đề xuất cần duyệt cùng đặc tả: chọn Dashboard cho user nhiều role; không nạp học vụ khi profile trùng; Faculty chỉ có tổng hợp theo phân công Course hiện tại và không đọc AcademicRecords toàn cục; GPA/CPA có chú thích nguồn; thêm test provider InMemory chỉ trong tool; live phải giữ read-only guards.
- Sau duyệt mới lập kế hoạch/task triển khai và viết mã. Báo cáo cuối phải phân biệt chức năng hoạt động, module chưa triển khai, test độc lập, phép đọc SQL, live Login và browser verification.

## 11. Căn cứ và cổng duyệt

Đã đọc các skill phù hợp: using-agent-skills, spec-driven-development, security-and-hardening, frontend-ui-engineering, design-system và ui-ux-pro-max; những skill kiểm thử/triển khai/review đã đọc trong phiên trước sẽ áp dụng khi bước triển khai được duyệt.

[Microsoft Learn: role authorization MVC](https://learn.microsoft.com/en-us/aspnet/core/mvc/security/authorization/roles?view=aspnetcore-8.0) là căn cứ cho bảo vệ controller/action theo role. [Microsoft Learn: chiến lược kiểm thử EF Core](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) giải thích giới hạn của test double so với provider SQL Server; không coi InMemory PASS là kết quả live SQL.

Skill spec-driven-development yêu cầu dừng sau khi tạo đặc tả để duyệt. Cổng này đã hoàn tất: người dùng duyệt ở lượt tiếp theo với 11 điều kiện, sau đó việc triển khai được thực hiện trong phạm vi đã cho phép. Không có cổng duyệt đặc tả còn chờ trước khi kết thúc Bước 6B.
