# SIMS — Báo cáo Bước 6B: Authorization và ba Dashboard

**Đã triển khai Bước 6B theo [đặc tả được duyệt](../../specifications/dashboard-6b-spec.md).** 57/57 automated tests đạt; query layer đã đọc SIMSDb qua 87 SELECT. Live Login/Dashboard **SKIP** vì thiếu credentials. Browser/responsive visual/keyboard/console **chưa xác minh** vì browser access host không khả dụng. Không dùng kết quả HTTP hoặc InMemory để công bố các phần này PASS.

## 1. File tạo hoặc chỉnh sửa

### Production

| File | Thay đổi |
| --- | --- |
| `Backend/SIMS.Application/Dashboards/DashboardData.cs` | Mới: DTO ba Dashboard, row DTO và ProfileState |
| `Backend/SIMS.Application/Dashboards/IDashboardQueries.cs` | Mới: ba query contracts, không phụ thuộc EF/Identity/Web |
| `Backend/SIMS.Persistence/Dashboards/DashboardQueries.cs` | Mới: projection/aggregate, identity scoping, soft-delete/state và row limit |
| `Backend/SIMS.Persistence/DependencyInjection.cs` | Đăng ký IDashboardQueries scoped |
| `Frontend/SIMS.Web/Controllers/Dashboards/AdminController.cs` | Mới: endpoint role Administrator |
| `Frontend/SIMS.Web/Controllers/Dashboards/FacultyController.cs` | Mới: endpoint role Faculty, UserId từ principal |
| `Frontend/SIMS.Web/Controllers/Dashboards/StudentController.cs` | Mới: endpoint role Student, UserId từ principal |
| `Frontend/SIMS.Web/Controllers/Dashboards/DashboardController.cs` | Mới: dispatcher/chooser/no-role denial |
| `Frontend/SIMS.Web/Controllers/Shared/DashboardControllerBase.cs` | Mới: shell tài khoản hiện tại, render dữ liệu và error 500 an toàn |
| `Frontend/SIMS.Web/Controllers/Authentication/AccountController.cs` | Role redirect sau Login/đã xác thực và AccessDenied 403 |
| `Frontend/SIMS.Web/Security/DashboardRoutes.cs` | Mới: role constants, allowlisted destinations và landing selection |
| `Frontend/SIMS.Web/Security/ActiveUserCookieEvents.cs` | So sánh role claims với membership hiện tại, từ chối cookie stale; forbidden trả 403 |
| `Frontend/SIMS.Web/Models/DashboardShell.cs` | Mới: shell/card/nav models, định dạng số/ngày/điểm và menu theo role |
| `Frontend/SIMS.Web/Program.cs` | Render friendly 403/no-store qua MVC khi authorization từ chối |
| `Frontend/SIMS.Web/Views/Admin/Dashboard.cshtml` | Mới: overview/counts/phân bố theo khoa |
| `Frontend/SIMS.Web/Views/Faculty/Dashboard.cshtml` | Mới: profile, courses và enrollment/grade aggregates thuộc phân công |
| `Frontend/SIMS.Web/Views/Student/Dashboard.cshtml` | Mới: profile, enrollments/history và stored academic results |
| `Frontend/SIMS.Web/Views/Dashboard/Index.cshtml` | Mới: chooser chỉ chứa Dashboard được cấp |
| `Frontend/SIMS.Web/Views/Account/AccessDenied.cshtml` | Mới: trang 403 chung, không dữ liệu học vụ |
| `Frontend/SIMS.Web/Views/Shared/Layouts/_DashboardLayout.cshtml` | Mới: sidebar/topbar/account/logout/skip link/footer chung |
| `Frontend/SIMS.Web/Views/Shared/Components/_Icon.cshtml` | Mới: SVG icons nội bộ, không CDN/emoji |
| `Frontend/SIMS.Web/Views/Shared/Components/_MetricCard.cshtml` | Mới: card từ số liệu DTO |
| `Frontend/SIMS.Web/Views/Shared/Components/_ProfilePanel.cshtml` | Mới: hồ sơ đã liên kết |
| `Frontend/SIMS.Web/Views/Shared/Components/_ProfileState.cshtml` | Mới: missing/ambiguous/unavailable state |
| `Frontend/SIMS.Web/Views/Shared/DashboardUnavailable.cshtml` | Mới: query error, không trả số liệu 0 giả |
| `Frontend/SIMS.Web/Views/Shared/Public/_LoginPartial.cshtml`, `_Layout.cshtml` | Thêm Dashboard navigation; sửa liên kết aria-controls của navbar |
| `Frontend/SIMS.Web/wwwroot/css/layouts/dashboard.css` | Mới: primitive/semantic/component tokens, layout/cards/tables/viewport/reduced motion |
| `Frontend/SIMS.Web/wwwroot/js/dashboard.js` | Mới: active anchors, offcanvas theo viewport, busy state cho submission/navigation thật |

### Test và tài liệu

- Mới trong `tools/SIMS.AuthenticationTests/`: `TestRoleStore.cs`, `DashboardAuthorizationSuite.cs`, `DashboardTestData.cs`, `DashboardQuerySuite.cs`, `DashboardRenderingSuite.cs`, `FailingDashboardQueries.cs`, `DashboardDatabaseRead.cs`.
- Cập nhật `TestUserStore.cs`, `TestApplication.cs`, `AuthenticationSuite.cs`, `SecuritySuite.cs`, `LiveAuthenticationTests.cs`, `Program.cs`, `SIMS.AuthenticationTests.csproj`.
- Test tool thêm Microsoft.EntityFrameworkCore.InMemory **8.0.22**. Compile-link `ReadOnlyGuards.cs` và `ProbeServices.cs` từ công cụ Bước 5 để tái sử dụng cơ chế đã kiểm tra, không nhân bản hoặc sửa source guard.
- Cập nhật `README.md`, `docs/tasks/plan.md`, `docs/tasks/todo.md`, `docs/specifications/dashboard-6b-spec.md` và báo cáo này.

Domain, SQL tham chiếu, entity mappings, ApplicationDbContext, production csproj, project reference graph và solution giữ nguyên. Không có Git repository nên không tạo commit. Đối chiếu SHA-256 trên tập file đã ghi nhận cho thấy chỉ các source ứng dụng nêu trên thay đổi; không mất file cũ.

## 2. Phân quyền và các URL

| URL | Quyền và hành vi |
| --- | --- |
| `/Admin/Dashboard` | `[Authorize(Roles = "Administrator")]` |
| `/Faculty/Dashboard` | `[Authorize(Roles = "Faculty")]` |
| `/Student/Dashboard` | `[Authorize(Roles = "Student")]` |
| `/Dashboard` | Yêu cầu xác thực; một role chuyển tới Dashboard, nhiều role hiện chooser, không có role hỗ trợ trả 403 |
| `/Account/AccessDenied` | Friendly 403, không redirect vòng về Login |

Login không có ReturnUrl hợp lệ chuyển thẳng tới Dashboard nếu có một role; nhiều role chuyển tới chooser. Role unsupported không được dùng làm fallback. Chỉ có Administrator không mặc nhiên được truy cập Faculty/Student Dashboard.

Mỗi Controller tự kiểm tra role ở server. Anonymous → challenge Login; authenticated sai role → 403/no-store, kể cả truy cập URL trực tiếp. ReturnUrl local vẫn chịu authorization ở đích; ReturnUrl external/protocol-relative bị loại. Menu không phải ranh giới bảo mật.

Cookie validation giữ security stamp/IsActive, đọc membership qua UserManager và so với role claims. Role thay đổi → reject cookie và yêu cầu Login lại, không tự thêm role vào phiên cũ hoặc cập nhật assignments. Logout vẫn POST + anti-forgery; request Dashboard sau Logout bị challenge.

## 3. Chức năng hoạt động và phạm vi dữ liệu

### Administrator

- Bốn cards số Students, Faculties, Courses, Departments chưa xóa, query thật bằng LongCountAsync.
- Bảng khoa chưa xóa, số hồ sơ/môn chưa xóa liên quan; tối đa 20 khoa theo thứ tự ổn định. Nhãn giải thích cards đếm toàn bộ bản ghi chưa xóa của từng bảng, bảng chỉ liệt kê khoa chưa xóa.
- Own account info trong topbar; không đưa password hash/stamps/token vào DTO.

### Faculty

- Xác định Faculty bằng Identity UserId, kiểm tra có đúng một profile chưa xóa và liên kết khoa khả dụng.
- Courses chỉ thuộc AssignedFacultyId của profile đó, Faculty/UserId vẫn khớp và các record chưa xóa.
- Số sinh viên distinct, lượt đăng ký và số Enrollment đã có Grade theo môn/học kỳ IsActive=True. Không suy từ ngày hiện tại, không tự tạo lớp học phần hoặc lịch sử phân công.
- Không đọc AcademicRecords/GPA toàn bộ của sinh viên dựa trên việc sinh viên học một môn phụ trách.
- Không phân công hoặc chưa có enrollment phù hợp có Empty State riêng.

### Student

- Xác định Student bằng Identity UserId, không nhận ID sở hữu từ query string và không lấy Student đầu tiên trong DB.
- Own profile, course/enrollment overview, Grade=null hiển thị “Chưa có điểm”; giữ lịch sử Semester inactive chưa xóa.
- AcademicRecords chỉ của Student đó. GPA/CPA hiển thị raw stored value theo định dạng số, không tính lại hoặc suy ra công thức/thang điểm. Bảng nêu rõ nguồn chưa được xác minh như quy tắc học vụ chính thức; giữ các record trùng học kỳ, không tự chọn một record thành kết quả chính thức.

### Quy tắc chung

DTO/contracts nằm ở Application, EF implementation ở Persistence; Controller chỉ lấy identity và gọi query. Business queries dùng AsNoTracking, cancellation token, projection/aggregate và giới hạn **20 dòng/bảng**; counts phản ánh toàn bộ scope, không chỉ 20 dòng mẫu. Không chạy song song trên cùng DbContext hoặc tải graph qua N+1.

Missing profile, profile trùng hoặc liên kết khoa không khả dụng không nạp học vụ và không fallback sang người khác. User có role nhưng chưa có profile vẫn xem được trạng thái hướng dẫn, không được cấp dữ liệu thay thế. Query lỗi trả UI 500 an toàn, không gán số 0 giả. Personal/dashboard responses dùng no-store.

## 4. Giao diện và phần chưa triển khai

Ba Dashboard dùng chung sidebar navy, topbar, cards/bảng nền sáng, primary blue, font hệ thống và CSS tokens ba lớp. Không thêm font/CDN/UI framework hoặc sửa Bootstrap vendor. Có offcanvas mobile, active navigation, SVG icons, keyboard focus/skip link, bảng cuộn trong container, profile/empty/error states, loading cho thao tác thực và Logout token form. Mobile CSS giữ account info ở hàng topbar riêng; reduced-motion được hỗ trợ.

Các chức năng **chưa triển khai** được ghi “Chưa triển khai” bằng mục không tương tác:

- Admin: Students, Faculties, Courses, Departments, Enrollments, Academic Records, User Management dạng module quản lý/CRUD.
- Faculty: Students chi tiết và Grade Management/nhập điểm. My Courses/Profile là các phần đọc ngay trong Dashboard.
- Student: Course Registration. My Profile/My Enrollments/Academic Results là phần đọc trong Dashboard.
- Chưa có CourseSections, grading workflow, công thức GPA/CPA, registration/recovery hoặc bước CRUD tiếp theo.

Khi thiếu profile, các anchor tới học vụ cũng bị vô hiệu hóa với “Cần hồ sơ khả dụng”. Không tạo link CRUD giả hoặc trang giả thành công.

**Responsive/keyboard/browser console chưa được xác minh trong trình duyệt.** CSS/markup đã triển khai theo hợp đồng 320/375/768/1024/1440px, nhưng inventory browser trả “The browser access host is unavailable”. HTTP/Node syntax checks không chứng minh layout hoặc tương tác browser hoạt động đúng ở các viewport đó.

## 5. Kết quả kiểm thử và SQL thực tế

### Automated — 57/57 PASS

Tool chạy HTTP/MVC/Identity/password hasher/cookie/role claims thật với user/role stores tổng hợp và EF InMemory fixtures riêng. Không mock authentication handler luôn cho phép. Fixture seed chỉ chạy khi ProviderName chính xác là EF InMemory; không mở SQL hoặc ghi SIMSDb.

- Giữ regression Login/Logout/IsActive, generic failures, 2FA không bypass, CSRF thiếu/sai, ReturnUrl, cookie, rate limit và HTTP/SQL TLS policy từ Bước 6A; expected landing redirect được đổi theo hành vi role mới.
- Mỗi role Login → đúng Dashboard; anonymous → Login; đủ sáu cặp cross-role direct URL bị 403; no-role/unsupported role/multi-role/role revocation/Logout được kiểm tra.
- Query isolation với ít nhất hai Student/Faculty: profile riêng, courses phân công, enrollment/history, distinct counts, soft-deleted liên quan, missing/ambiguous/unavailable profile, faculty không phân công, row cap và nhiều record cùng học kỳ.
- HTML của ba Dashboard có shared shell/menu/Logout, dùng dữ liệu đúng người dù query string cố giả userId/role; missing profile và query failure hiển thị trạng thái đúng, không leak marker hồ sơ khác hoặc mật khẩu tổng hợp.
- Live host được kiểm tra có command guard và SaveChanges guard trước khi SQL chạy. Offline checks không có SQL connection attempts; log probe không phát hiện password/hash/email tổng hợp trong log.

RED/GREEN: role/routing thiếu → 27/42 rồi **42/42**; query implementation chưa có → 42/47 rồi **47/47**; rendering chưa có → 47/52 rồi **52/52**; thêm edge/guard tests → **57/57**. Fixture role store ban đầu còn trỏ EF thật đã được thay bằng role store riêng; test host dùng polling/no config reload để tránh native FileSystemWatcher race trên Windows. Production không thay file-watcher hoặc Data Protection vì việc này.

Mutation review: đảo equality ở Student profile UserId làm **6 tests thất bại (51/57)**, gồm isolation và HTML sai profile. Đã lưu evidence, khôi phục source rồi build/test lại **57/57**. Không mutation query trên SIMSDb hoặc ghi dữ liệu thật.

### SQL query layer — PASS, không phải Live Login

`--database-read` chạy query implementation production trên target đã xác minh bằng SERVERPROPERTY/DB_NAME, dùng Windows Authentication và cấu hình Development local, ApplicationIntent=ReadOnly, SELECT command guard và RejectSaveChanges.

Lần xác nhận: **2026-10-30 22:35:58 (UTC+7)**.

| Quan sát | Kết quả |
| --- | ---: |
| Target | QUYTAMMM\QUYTAM / SIMSDb |
| Students / Faculties / Courses / Departments chưa xóa | **10 / 3 / 5 / 3** |
| Tên role hỗ trợ khớp trong AspNetRoles | **3** |
| UserId có Student profile đã kiểm tra | **10** |
| UserId có Faculty profile đã kiểm tra | **3** |
| Ready profiles | **13** |
| Student DTO rows: Enrollment + AcademicResult | **26** |
| Faculty DTO rows: Course + course/semester aggregate | **8** |
| SELECT được guard quan sát | **87** |
| Blocked commands / tracked entities | **0 / 0** |

Phép kiểm tra đọc tối đa 20 UserId phân biệt mỗi nhóm, không in ID hoặc dữ liệu cá nhân. Các DTO/profile queries đã được SQL Server thực thi, nên có bằng chứng SQL translation thực tế ngoài InMemory. Các con số này là kết quả đọc, không hardcode trong Dashboard và không chứng minh credential/role Login thực tế đã đạt.

### Live Login/Dashboard — SKIP

Thiếu cả SIMS_TEST_EMAIL/SIMS_TEST_PASSWORD. Tool ghi `Status=SKIP`, `Reason=MissingCredentials`, `Attempted=false`, VerifiedRoles rỗng; không thử mật khẩu, khóa hoặc reset account thật. Chưa có kết quả Live Login cho Administrator, Faculty hoặc Student.

Khi có credentials do người dùng cấp, live mode kiểm tra assigned/unassigned Dashboard bằng EF stores thật rồi Logout; chỉ báo các role thực sự đã kiểm tra. Cả command và SaveChanges guards vẫn được gắn: nếu Identity cần ghi AccessFailedCount hoặc nâng cấp hash, thử nghiệm dừng/FAIL chứ không bỏ bảo vệ hoặc chỉnh account để làm PASS.

### Kestrel anonymous/assets — 9/9 PASS

Web chạy thật tại localhost:5134, đã dừng sau smoke:

- Ba Dashboard và `/Dashboard`: anonymous nhận 302 về Login.
- `/Account/AccessDenied`: 403; `/Account/Login`: 200.
- Dashboard CSS, JS và Bootstrap bundle: 200.
- Không gửi credentials. Artifact ghi BrowserTested=false và LoginAttempted=false.

## 6. Restore/build/audit và lệnh chạy lại

| Kiểm tra | Kết quả |
| --- | --- |
| Restore solution/test tool | PASS, dependency InMemory 8.0.22 chỉ trong tool; chạy ngoài sandbox cho NuGet |
| Build solution --no-restore | PASS, **0 warning, 0 error** |
| Build AuthenticationTests --no-restore | PASS, **0 warning, 0 error** |
| Offline suite cuối | **57/57 PASS** sau khôi phục mutation |
| `node --check` dashboard.js | PASS syntax; không phải browser runtime test |
| SQL read-only query layer | **PASS**, 87 SELECT |
| Kestrel smoke | **9/9 PASS**, anonymous/assets |
| NuGet audit production + tool, include-transitive | Không báo vulnerable packages theo nguồn hiện tại |
| Live Login/Dashboard | **SKIP**, chưa có credentials |
| Responsive visual/keyboard/browser console | **NOT VERIFIED**, browser host không khả dụng |

Từ thư mục solution:

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet restore tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj
dotnet build tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-restore
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --offline
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --database-read
dotnet run --project tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj --no-build --no-restore -- --live
dotnet run --project Frontend/SIMS.Web --no-build --no-restore --launch-profile http
node --check Frontend/SIMS.Web/wwwroot/js/dashboard.js
dotnet list Project_SIMS.sln package --vulnerable --include-transitive
dotnet list tools/SIMS.AuthenticationTests/SIMS.AuthenticationTests.csproj package --vulnerable --include-transitive
```

Không truyền password trên command line hoặc đặt vào source. Live chỉ đọc hai biến môi trường đã chỉ định, không tự tìm/đoán credentials. `--database-read` không cần credentials Login và không dùng để impersonate user qua HTTP; nó chỉ gọi read queries theo các FK UserId đang có để xác minh SQL.

Artifacts trong `tools/SIMS.AuthenticationTests/obj/` không chứa giá trị credentials/hash/cookie/token hoặc học vụ cá nhân:

- `latest-offline-result.json`: 57/57.
- `ownership-mutation-result.json`: 51/57 của kiểm tra mutation, không phải source hiện tại.
- `latest-database-read-result.json`: SQL observations tổng hợp.
- `latest-live-result.json`: SKIP/Attempted=false.
- `latest-dashboard-kestrel-smoke.json`: anonymous routes/assets.

## 7. Giới hạn và điểm dừng

- Code ba Dashboard/authorization đã triển khai và kiểm tra độc lập + SQL đọc thật. Chưa chứng minh Login bằng credential seed hoặc tích hợp browser đã đăng nhập; không có PASS cho các phần chưa thực hiện.
- Chưa thể xác minh responsive/keyboard/console/screenshot qua browser host hiện tại. Cần chạy lại khi có browser access, không dùng static CSS hoặc HTTP 200 làm bằng chứng visual.
- Chỉ Course.AssignedFacultyId hiện có được dùng cho Faculty scope; chưa có lớp học phần/lịch sử phân công và không suy diễn chúng. GPA/CPA là giá trị lưu, không xác nhận công thức/thang điểm học vụ.
- Profile 1:N nullable được giữ nguyên; thiếu/trùng profile hoặc khoa không khả dụng khiến học vụ không được nạp. Không tự sửa dữ liệu để Dashboard có số liệu.
- Chính sách HTTPS/SQL certificate, session timeout và rate limit một instance từ 6A giữ nguyên. Chưa triển khai Production hoặc cấu hình reverse proxy/certificate thực tế.
- Đã review correctness, readability, architecture, security và performance bằng source, negative tests, mutation và native SQL reads. Không thay SIMSDb, không migration/EnsureCreated/Migrate/Seed/transaction ghi rồi rollback, không đổi mật khẩu/role assignments hoặc dữ liệu học vụ.

Áp dụng các skill đã đọc trong cuộc hội thoại: incremental-implementation, security-and-hardening, test-driven-development, frontend-ui-engineering, design-system và code-review-and-quality; đặc tả đã được duyệt trước triển khai. **Dừng tại Bước 6B, không chuyển sang CRUD.**
