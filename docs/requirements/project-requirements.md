# SIMS — Tổng hợp yêu cầu dự án

Ngày tổng hợp: 2026-10-30. Trạng thái: **Dự thảo để người dùng xem xét**, chưa phải đặc tả đã phê duyệt để triển khai.

## 1. Mục tiêu, nguồn và giới hạn

SIMS hướng tới hệ thống quản lý thông tin sinh viên trên nền web, phục vụ ba nhóm Administrator, Faculty và Student. Tài liệu này tổng hợp các chức năng được mô tả trong README gốc, đối chiếu với workspace hiện tại và xác định những quyết định còn thiếu.

### 1.1. Nguồn sử dụng

| Mã | Nguồn | Cách sử dụng |
| --- | --- | --- |
| U1 | Yêu cầu và xác nhận của người dùng trong cuộc trò chuyện | Xác định phạm vi công việc; README đính kèm là README gốc; giữ nguyên Phase 1; không triển khai nghiệp vụ |
| O1 | [SIMS-original-requirements.md](SIMS-original-requirements.md) | Nguồn nghiệp vụ ban đầu do người dùng xác nhận; bản sao nguyên nội dung README đính kèm |
| W1 | [README kỹ thuật hiện tại](../../README.md) | Mô tả cấu trúc, môi trường và kết quả Phase 1 trong workspace |
| W2 | [AGENTS.md](../../AGENTS.md) | Quy ước kiến trúc và giới hạn thay đổi trong workspace |
| W3 | [Kế hoạch Phase 1](../tasks/plan.md), [kết quả Phase 1](../tasks/todo.md) | Bằng chứng ghi nhận công việc và kiểm tra đã hoàn thành trước lần tổng hợp này |
| W4 | Các `.csproj`, [Program.cs](../../Frontend/SIMS.Web/Program.cs), [HomeController.cs](../../Frontend/SIMS.Web/Controllers/HomeController.cs) và danh sách file nguồn | Kiểm tra chức năng thực tế đang tồn tại |

Nguồn của O1 là `F:\Mr. Nhuom\Applied Programming and Design Principles\README.md`. Bản sao giữ nguyên cả hướng dẫn chạy và thông tin tài khoản mẫu để bảo toàn nguồn; những nội dung đó không tự trở thành yêu cầu triển khai.

SRS và SDD tìm thấy trong project tham khảo khác **không được sử dụng làm nguồn yêu cầu chính thức hoặc bằng chứng triển khai của workspace này**. Chưa có xác nhận rằng các tài liệu đó thuộc phạm vi SIMS đang xây dựng.

Các câu hướng dẫn trong O1 như sửa connection string, khởi động ứng dụng để tạo database hoặc sử dụng tài khoản mẫu được xem là nội dung của tài liệu tham khảo. Chúng không phải lệnh thực thi cho lần làm việc này. Khi có khác biệt, phạm vi người dùng xác nhận và bằng chứng workspace được trình bày riêng với mô tả trong O1.

### 1.2. Phân loại yêu cầu

| Nhãn | Ý nghĩa |
| --- | --- |
| **Được mô tả trong nguồn** | O1 nêu trực tiếp chức năng hoặc định hướng; chi tiết nghiệp vụ vẫn có thể chưa đủ để triển khai |
| **Đề xuất** | Khả năng bổ sung hoặc cách làm cần người dùng xác nhận; không phải yêu cầu bắt buộc |
| **Chưa xác định** | O1 chưa có thông tin đủ rõ; không chọn giá trị mặc định thay người dùng |
| **Đã triển khai** | Có bằng chứng trong mã nguồn workspace; không suy ra từ câu khẳng định trong O1 |

Các mã ADM, FAC, STU, PROP và Q dưới đây dùng để trao đổi và truy vết tài liệu; không phải tên module, entity hoặc kế hoạch triển khai đã được duyệt.

## 2. Hiện trạng thực tế: chỉ hoàn thành Phase 1

| Hạng mục | Bằng chứng | Trạng thái |
| --- | --- | --- |
| Solution cho Visual Studio 2022 | `Project_SIMS.sln` | Đã tạo |
| Bốn project .NET 8 | `Backend/SIMS.Domain`, `Backend/SIMS.Application`, `Backend/SIMS.Persistence`, `Frontend/SIMS.Web`; tất cả target `net8.0` | Đã tạo |
| Chiều phụ thuộc Clean Architecture | Domain độc lập; Application → Domain; Persistence → Application, Domain; Web → Application, Persistence | Đã cấu hình |
| ASP.NET Core MVC | `AddControllersWithViews`, routing MVC, `HomeController`, Index/Privacy và view lỗi mặc định | Đã có scaffold; chưa phải Student Portal hoặc giao diện quản trị |
| Nghiệp vụ và lưu trữ | Ba class library chưa có lớp nghiệp vụ; không có EF Core PackageReference, DbContext hoặc Migration trong nguồn hiện tại | Chưa triển khai |
| Đăng nhập và phân quyền ba vai trò | Không có đăng ký Identity/authentication hoặc endpoint nghiệp vụ được phân quyền | Chưa triển khai; riêng `UseAuthorization()` của template không chứng minh đã có hệ thống phân quyền |
| Chức năng Administrator, Faculty, Student | Không có controller/service/view nghiệp vụ tương ứng | Toàn bộ còn ở mức dự kiến |
| Kiểm tra Phase 1 | W3 ghi restore/build thành công, 0 warning/error và trang mẫu HTTP 200 | Kết quả đã ghi nhận từ Phase 1; lần này không chạy lại build hoặc ứng dụng |

Việc kiểm tra chỉ kết luận về workspace này; không suy đoán database đang tồn tại trên SQL Server hoặc trạng thái triển khai của project tham khảo.

## 3. Tác nhân và thuật ngữ

| Tác nhân | Vai trò được O1 mô tả | Điểm chưa rõ |
| --- | --- | --- |
| Administrator | Quản lý User, Sinh viên và Khóa học bằng CRUD | Quyền quản lý vai trò, giảng viên, đăng ký môn và chỉnh sửa điểm chưa được nêu |
| Faculty | Giảng viên xem lớp phụ trách và nhập điểm sinh viên | Cách phân công lớp, phạm vi sinh viên và quyền sửa điểm chưa được nêu |
| Student | Sử dụng Student Portal, đăng ký môn và xem điểm có nhắc CPA | Nội dung portal, quyền sửa hồ sơ, điều kiện đăng ký và quy tắc CPA chưa được nêu |

Giữ nguyên tên vai trò trong O1. Chưa quyết định tên role lưu trong hệ thống, quan hệ giữa một người và nhiều vai trò, hoặc việc dùng `Instructor` thay cho `Faculty` trong mô hình tương lai.

Từ “Khóa học” trong O1 chưa phân biệt rõ học phần/môn học, lớp mở theo kỳ hay chương trình đào tạo. Các tên Course, CourseSection và AcademicProgram chưa được xem là mô hình dữ liệu đã chốt.

## 4. Chức năng được mô tả trong README gốc

Nguồn cho các mục dưới đây là bảng “Thông tin các Tài khoản mẫu”, cột “Chức năng chính” của O1. Tài khoản mẫu chỉ cung cấp ngữ cảnh cho tên vai trò; không phải điều kiện để thực hiện chức năng. **Tất cả các chức năng trong phần này chưa được triển khai trong workspace.**

### 4.1. Administrator

| Mã | Chức năng theo nguồn | Phạm vi có thể tổng hợp | Chi tiết chưa xác định |
| --- | --- | --- | --- |
| ADM-01 | Quản lý User (CRUD) | Tạo, xem, cập nhật và xóa tài khoản/người dùng theo mô tả CRUD | Trường dữ liệu; cấp tài khoản; gán role; khóa/mở khóa; tự đăng ký; liên kết với hồ sơ Student/Faculty; ý nghĩa thao tác xóa |
| ADM-02 | Quản lý Sinh viên (CRUD) | Tạo, xem, cập nhật và xóa hồ sơ Student | Mã sinh viên; thông tin bắt buộc; kiểm tra trùng; liên kết User; xử lý hồ sơ đã có đăng ký/điểm |
| ADM-03 | Quản lý Khóa học (CRUD) | Tạo, xem, cập nhật và xóa Course theo thuật ngữ của O1 | Mã môn; tín chỉ; phân biệt môn/lớp/chương trình; kỳ học; phân công giảng viên; xử lý dữ liệu đã có sinh viên đăng ký |

CRUD không tự quy định hard delete, soft delete, khôi phục hay xóa dây chuyền. O1 cũng không đủ cơ sở để kết luận Administrator có quyền toàn hệ thống hoặc được sửa mọi điểm.

### 4.2. Faculty

| Mã | Chức năng theo nguồn | Phạm vi có thể tổng hợp | Chi tiết chưa xác định |
| --- | --- | --- | --- |
| FAC-01 | Xem lớp phụ trách | Giảng viên xem các lớp được giao phụ trách | Ai giao lớp; giao theo môn hay lớp mở; một/nhiều giảng viên; nội dung trang lớp và danh sách sinh viên |
| FAC-02 | Nhập điểm sinh viên | Giảng viên nhập điểm trong ngữ cảnh lớp phụ trách | Điểm thành phần/tổng kết; miền giá trị; lưu nháp; công bố; sửa/chốt điểm; xử lý cập nhật đồng thời và lưu lịch sử |

Liên hệ giữa lớp phụ trách và quyền nhập điểm cần được đặc tả rõ trước triển khai. Quyền nhập điểm ngoài lớp phụ trách hoặc quyền quản lý tài khoản không được nêu trong O1.

### 4.3. Student

| Mã | Chức năng theo nguồn | Phạm vi có thể tổng hợp | Chi tiết chưa xác định |
| --- | --- | --- | --- |
| STU-01 | Student Portal | Có khu vực sử dụng dành cho Student | Các trang, dữ liệu, thông báo hoặc thao tác cụ thể; O1 chỉ nêu tên portal |
| STU-02 | Đăng ký môn | Student thực hiện đăng ký môn học | Đăng ký môn hay lớp; kỳ/đợt đăng ký; điều kiện hợp lệ; trùng đăng ký; sức chứa; hủy đăng ký; kết quả xử lý thất bại |
| STU-03 | Xem điểm (CPA) | Student xem kết quả học tập; nguồn có nhắc CPA | Điểm nào được hiển thị; thời điểm công bố; định nghĩa CPA; công thức, thang điểm, cách làm tròn và xử lý học lại |

Không suy từ cụm “Xem điểm (CPA)” thành yêu cầu tự động tính CPA theo một công thức cụ thể. O1 không nêu GPA theo học kỳ, tự sửa hồ sơ, thời khóa biểu hoặc chức năng xuất bảng điểm.

## 5. Chức năng đề xuất để xem xét

Các mục dưới đây xuất phát từ nhu cầu làm rõ các luồng ở phần 4. Chúng **không được mô tả đủ trong O1, chưa được phê duyệt và chưa được triển khai**.

| Mã | Đề xuất | Lý do cần xem xét | Quyết định còn chờ |
| --- | --- | --- | --- |
| PROP-01 | Luồng đăng nhập/đăng xuất và cấp quyền theo vai trò | O1 có ba loại tài khoản và email đăng nhập nhưng chưa đặc tả cơ chế xác thực | Có dùng ASP.NET Core Identity không; ai cấp tài khoản; cách gán role và liên kết hồ sơ |
| PROP-02 | Giới hạn dữ liệu theo người dùng và lớp được phân công | Làm rõ quyền xem điểm của Student và phạm vi nhập điểm của Faculty | Ma trận quyền; phạm vi Administrator; tình huống một người có nhiều vai trò |
| PROP-03 | Quản lý phân công lớp và danh sách sinh viên trong lớp | Hỗ trợ “xem lớp phụ trách” và “nhập điểm sinh viên” | Ai được phân công; đơn vị quản lý là môn hay lớp mở; thông tin nào được hiển thị |
| PROP-04 | Kiểm tra đăng ký hợp lệ và xử lý đăng ký trùng | Làm rõ điều kiện thành công/thất bại của STU-02 | Có áp dụng giới hạn chỗ, thời gian, tín chỉ, môn tiên quyết hoặc lịch trùng không; không mặc định áp dụng tất cả |
| PROP-05 | Kiểm soát sửa/công bố điểm và lưu lịch sử thay đổi | Làm rõ kết quả nhập điểm được Student nhìn thấy khi nào và cách truy vết sửa điểm | Có cần phê duyệt, khóa điểm hoặc audit không; ai được sửa; lưu những thông tin nào |
| PROP-06 | Chính sách ngừng sử dụng/xóa dữ liệu đã có liên kết | Tránh diễn giải CRUD thành quyền xóa mất lịch sử học tập | Dữ liệu nào được xóa; có cần vô hiệu hóa, soft delete hoặc khôi phục không |

Chưa chọn schema, bảng, công nghệ xác thực hoặc thuật toán để thực hiện các đề xuất này.

## 6. Những yêu cầu còn thiếu

| Mã | Chủ đề cần người dùng xác nhận | Ảnh hưởng |
| --- | --- | --- |
| Q-01 | Phạm vi chính thức gồm đúng các chức năng ở phần 4 hay có thêm chức năng nào; đề xuất nào ở phần 5 được chấp thuận? | Ranh giới sản phẩm và tiêu chí hoàn thành |
| Q-02 | Danh sách quyền cụ thể của ba vai trò; Administrator có quản lý Faculty, phân công lớp, đăng ký hoặc sửa điểm không? | Authorization và phân chia trách nhiệm |
| Q-03 | Cấp tài khoản, đăng nhập, đăng xuất, đổi/khôi phục mật khẩu, khóa tài khoản; có dùng Identity không? | Luồng tài khoản; không suy ra từ tài khoản mẫu |
| Q-04 | Quan hệ giữa User và hồ sơ Student/Faculty; có người dùng nhiều vai trò không; xử lý tài khoản hoặc hồ sơ bị vô hiệu hóa thế nào? | Nhận diện chủ sở hữu dữ liệu và vòng đời tài khoản |
| Q-05 | Các trường bắt buộc của Student, Faculty và Course; quy tắc mã/email duy nhất; chuẩn hóa và xử lý dữ liệu trùng? | Validation và thiết kế dữ liệu sau này |
| Q-06 | Course là môn/học phần hay khóa/chương trình; có quản lý kỳ học, lớp mở và chương trình đào tạo không? | Phân biệt danh mục học thuật với lớp được giảng dạy |
| Q-07 | Cách phân công giảng viên; nội dung lớp phụ trách; ai quản lý danh sách sinh viên? | FAC-01, FAC-02 và PROP-03 |
| Q-08 | Thời gian đăng ký, điều kiện đăng ký, trùng môn/lớp, học lại, giới hạn và quyền hủy/chuyển đăng ký? | STU-02; không tự đặt hạn mức hoặc quy định học vụ |
| Q-09 | Cấu trúc điểm, thang điểm, trọng số, điều kiện đạt, giá trị chưa có điểm và phân biệt điểm 0 với chưa nhập? | Nhập và hiển thị điểm; chưa có giá trị mặc định được duyệt |
| Q-10 | CPA có nghĩa gì; cách tính, phạm vi dữ liệu, quy đổi, làm tròn, môn loại trừ, học lại và điểm thiếu? Có cần GPA không? | STU-03; chưa thể xác định thuật toán hoặc kiểm thử kết quả số |
| Q-11 | Ai được sửa/chốt/công bố điểm; có cần lưu lịch sử và lý do thay đổi; xử lý hai người sửa cùng lúc thế nào? | Tính tin cậy và truy vết kết quả học tập |
| Q-12 | Xóa User/Student/Course đã có liên kết xử lý ra sao; có lưu giữ hoặc khôi phục dữ liệu không? | Ngăn mất thông tin do diễn giải thiếu chính sách CRUD |
| Q-13 | Student Portal gồm những trang nào; có xem/sửa hồ sơ, lọc/tìm kiếm, phân trang, xuất dữ liệu hoặc thông báo không? | Phạm vi giao diện tương lai; không mặc định thêm dashboard |
| Q-14 | Quy mô người dùng/dữ liệu, mục tiêu thời gian đáp ứng, trình duyệt, thiết bị, ngôn ngữ, accessibility, bảo mật, sao lưu và vận hành? | O1 chưa đưa tiêu chí phi chức năng đo được |
| Q-15 | Cơ chế cập nhật database và dữ liệu khởi tạo theo từng môi trường; có thực sự cần dữ liệu demo không? | Không đồng nhất hướng dẫn demo với yêu cầu vận hành |

Các câu hỏi là đầu vào cần làm rõ, không phải yêu cầu phải bổ sung tất cả tính năng tương ứng. Không đặt công thức CPA, thang điểm, trọng số, ngưỡng đạt hoặc quy tắc học vụ khi chưa có xác nhận.

## 7. Định hướng kỹ thuật và những mô tả không áp dụng tự động

### 7.1. Kiến trúc được giữ nguyên

O1 nêu C#, ASP.NET Core MVC 8, Entity Framework Core, SQL Server và Clean Architecture. Phase 1 đã có nền tảng .NET 8 MVC với bốn project; EF Core và SQL Server chưa được tích hợp trong workspace.

Ngữ cảnh người dùng đã nêu trước đó: EF Core 8, SQL Server 2019 Developer, server `QUYTAMMM\QUYTAM`, database dự kiến `SIMS_Dev`. Đây là thông tin dự kiến cho công việc sau, không phải connection string đã cấu hình hoặc database đã tạo.

Không thêm `SIMS.Infrastructure` chỉ vì O1 có nhắc “nếu có”. Tên `StudentService`, `FacultyService`, `ApplicationDbContext`, Generic Repository và Unit of Work trong O1 là mô tả cấu trúc của nguồn tham khảo; không phải bằng chứng chúng tồn tại ở đây hoặc quyết định bắt buộc về cách triển khai.

### 7.2. Khác biệt giữa README gốc và workspace

| Nội dung trong O1 | Diễn giải cho workspace hiện tại |
| --- | --- |
| Mô tả dự án đã có nghiệp vụ, database và dữ liệu | Workspace chỉ có Phase 1; các khả năng nghiệp vụ trong phần 4 vẫn chưa triển khai |
| Mẫu connection string và tên `SIMSDb` | Ví dụ thiết lập; không sao chép vào appsettings hoặc thay thế database dự kiến do người dùng nêu |
| Auto Migration và Seeding khi khởi động | Mô tả cách chạy của nguồn tham khảo; chưa được xác nhận là yêu cầu, không thêm lời gọi tự tạo/cập nhật database |
| Tài khoản demo và mật khẩu mặc định | Dữ liệu minh họa, không bắt buộc tạo tài khoản hoặc dùng mật khẩu đó; bản tổng hợp không lặp lại các giá trị này |
| Số lượng dữ liệu mẫu và thời gian khởi động ước tính | Thông tin demo, không phải yêu cầu dữ liệu hoặc cam kết hiệu năng của dự án hiện tại |
| Đường dẫn `SIMS.Web/...`, lệnh `cd SIMS.Web` và cổng ví dụ | Workspace đặt Web tại `Frontend/SIMS.Web`; dùng hướng dẫn và launch settings hiện có, không sửa theo ví dụ nguồn |
| Yêu cầu cài .NET 8 SDK | Ứng dụng target `net8.0`; W1 ghi máy hiện dùng SDK 9.0.300 với runtime/reference pack 8.0.16, không thay đổi môi trường trong lần này |

### 7.3. Lệnh và quy ước hiện có

Các lệnh dưới đây được dẫn lại từ workspace để nhận diện nền tảng; **không cần thực thi cho thay đổi tài liệu này**:

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet run --project Frontend/SIMS.Web --launch-profile http
```

Giữ nguyên nullable reference types, implicit usings và chiều project reference đã quy định trong W2. Chưa có test project nghiệp vụ hoặc chiến lược kiểm thử đã phê duyệt; không tự chọn framework hoặc ngưỡng coverage trong bản tổng hợp.

## 8. Cách xem xét và xác minh yêu cầu

| Nhóm | Tiêu chí rà soát trước khi có thể triển khai và kiểm thử |
| --- | --- |
| ADM-01 đến ADM-03 | Chốt dữ liệu đầu vào, quyền truy cập, trường hợp hợp lệ/trùng/sai và chính sách xóa cho từng loại CRUD |
| FAC-01 | Chốt cách xác định lớp được giao và dữ liệu được xem; làm rõ kết quả khi không có lớp phụ trách |
| FAC-02 | Chốt sinh viên nào có thể được nhập điểm, miền giá trị và trạng thái lưu/công bố; có ví dụ điểm hợp lệ và không hợp lệ |
| STU-01 | Chốt danh sách trang và thông tin cụ thể để tên “Student Portal” có tiêu chí nghiệm thu |
| STU-02 | Chốt đối tượng đăng ký và điều kiện; mô tả ít nhất trường hợp đăng ký thành công, trùng và không đủ điều kiện theo chính sách được duyệt |
| STU-03 | Chốt kết quả nào được xem; nếu yêu cầu tính CPA, phải có công thức được xác nhận và bộ ví dụ đầu vào/kết quả do người dùng chấp thuận |
| Đề xuất và yêu cầu chưa xác định | Ghi rõ chấp thuận, loại khỏi phạm vi hoặc để lại; không coi phần bỏ trống là chấp thuận một mặc định |

Đây là tiêu chí để làm rõ đặc tả, không phải tuyên bố các kiểm thử nghiệp vụ đã chạy. Chưa lập kế hoạch xây dựng hoặc tự động chuyển sang triển khai các nhóm chức năng.

## 9. Phạm vi và kiểm tra của lần tổng hợp này

- Tạo `docs/requirements/SIMS-original-requirements.md` bằng bản sao nguyên nội dung README người dùng đính kèm; đối chiếu SHA-256 với nguồn.
- Tạo `docs/requirements/project-requirements.md`; truy vết chức năng được mô tả về O1, tách riêng đề xuất và câu hỏi chưa xác định.
- Đối chiếu hiện trạng với file project và MVC template; không nhận mô tả triển khai ở README gốc làm hiện trạng của workspace.
- Giữ nguyên README kỹ thuật, AGENTS, solution, bốn project, cấu hình, thư mục `tasks` và các file Phase 1 khác; xác minh bằng hash của các file có trước thay đổi.
- Không tạo database, Entity C#, DbContext, Migration, controller nghiệp vụ hoặc giao diện; không chạy SQL, seed tài khoản, cài package hay khởi động Auto Migration.
- Skills áp dụng: `context-engineering`, `spec-driven-development`, `documentation-and-adrs`. Không tạo ADR riêng vì lần này không chốt một quyết định kiến trúc mới; lý do giữ nguyên nền tảng và giới hạn diễn giải được ghi ngay trong tài liệu.

Tài liệu dừng ở bước tổng hợp yêu cầu để người dùng xem xét; việc lựa chọn đề xuất và trả lời các câu hỏi vẫn đang chờ xác nhận.
