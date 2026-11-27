# SIMS — Student Information Management System

Ứng dụng quản lý học vụ bằng ASP.NET Core MVC 8, Razor và Bootstrap, theo Clean Architecture. Giao diện tiếng Việt dùng Inter, Lucide, một primary blue + neutral và Light/Dark/System trên toàn website.

Homepage, Login, Student, Faculty và Administrator dùng chung design system và components. Account menu mở từ avatar/tên ở cuối sidebar; Profile và Settings là các trang riêng cho từng vai trò. Xem [DESIGN.md](docs/design/DESIGN.md), [cấu trúc project](docs/architecture/project-structure.md) và [báo cáo chuẩn hóa UI](docs/reports/ui/saas-standardization.md).

## Chức năng hiện có

- Administrator: hồ sơ sinh viên/giảng viên, khoa, môn học, phân công, đăng ký, điểm, tài khoản và nhập/xuất Excel/CSV.
- Faculty: môn được phân công, sinh viên đăng ký trong kỳ hoạt động, nhập điểm từng đăng ký hoặc theo danh sách và xuất điểm theo quyền.
- Student: môn học, đăng ký/hủy theo điều kiện, điểm và kết quả học tập của mình.
- Dashboard và việc cần chú ý lấy dữ liệu thật qua query/service hiện có; không dùng số liệu mẫu.
- Tài khoản do quản trị viên cấp. Liên kết thiết lập mật khẩu lần đầu, hướng dẫn hỗ trợ mật khẩu và POST Logout có antiforgery vẫn theo luồng hiện có.
- GPA/CPA chỉ đọc giá trị đã lưu. Chưa có lớp học phần hoặc lịch sử phân công.

## Khởi chạy

Cần SDK tương thích .NET 8 và SQL Server đã có schema. Cấu hình kết nối theo môi trường; không chạy Migration/Seed.

~~~powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet run --project Frontend/SIMS.Web --launch-profile http
~~~

Profile local HTTP dùng http://localhost:5134; HTTPS dùng https://localhost:7042 và cần chứng chỉ Development phù hợp. HTTP chỉ được phép trong Development/loopback theo middleware hiện có. Ngoài Development, cung cấp ConnectionStrings__DefaultConnection bằng môi trường/secret provider với Encrypt=True, TrustServerCertificate=False.

| Vai trò | Tổng quan | Hồ sơ | Cài đặt |
| --- | --- | --- | --- |
| Administrator | /Admin/Dashboard | /Admin/Profile | /Admin/Settings |
| Faculty | /Faculty/Dashboard | /Faculty/Profile | /Faculty/Settings |
| Student | /Student/Dashboard | /Student/Profile | /Student/Settings |

Người có nhiều vai trò chọn không gian tại /Dashboard. Authorization được kiểm tra phía server; UI không thay quyền hoặc phạm vi dữ liệu.

## Cấu trúc

~~~text
.agents/
  skills/              Vị trí skills dùng chung; đã gỡ abc
  rules/               Quy tắc Antigravity
.codex/config.toml     Cấu hình project Codex
.impeccable/           Dữ liệu Design System hiện có
Backend/
  SIMS.Domain/          Entities; không tham chiếu tầng khác
  SIMS.Application/     DTO, ports, use cases; chỉ tham chiếu Domain
  SIMS.Persistence/     EF Core, Identity, queries/stores
Frontend/
  SIMS.Web/
    Controllers/       Authentication, Dashboards, Management, Portals, Workflows, Shared
    Models/            View models theo chức năng
    Views/             Feature views theo convention MVC; Shared theo trách nhiệm
    wwwroot/css/       core, components, layouts, features
    wwwroot/js/        theme, shell, site; features theo chức năng
docs/                  Chỉ Markdown
  requirements/        Product, yêu cầu gốc, SRS và backlog
  design/              Design system và references/Aljazeera
  architecture/        Kiến trúc, SDD và database design
  specifications/      Đặc tả chức năng
  reports/             Báo cáo triển khai và kiểm chứng
  guides/              Hướng dẫn vận hành
  tasks/               Kế hoạch và lịch sử công việc
database/references/   SQL scripts tham chiếu, giữ nguyên nội dung
tools/                 Các CLI và công cụ kiểm tra riêng
.artifacts/            Build output, bản lưu và bằng chứng cục bộ
~~~

| Project | Tham chiếu trực tiếp |
| --- | --- |
| Domain | Không có |
| Application | Domain |
| Persistence | Application, Domain |
| Web | Application, Persistence |

Web là composition root. Các project/namespace/routes hiện có được giữ nguyên khi gom file.

## Codex và Antigravity

Hai agent dùng chung [AGENTS.md](AGENTS.md) và [.agents/skills](.agents/skills/README.md); quy tắc Antigravity ở [.agents/rules/sims-workspace.md](.agents/rules/sims-workspace.md), cấu hình Codex ở [.codex/config.toml](.codex/config.toml). Skill `abc` tạo nhầm đã được đưa ra khỏi discovery; không có skill thay thế hoặc bản sao theo từng agent. Giữ `.impeccable` và các artifacts đang được tài liệu tham chiếu.

Chỉ một agent chỉnh sửa workspace tại một thời điểm. Xem [hướng dẫn agent và bàn giao](docs/guides/agent-workflow.md), [báo cáo audit cấu trúc](docs/reports/repository-agent-setup.md). Cấu hình mới được nạp trong phiên phù hợp tiếp theo; không thay settings toàn máy.

## Kiểm chứng tái cấu trúc — 01/11/2026

`dotnet restore Project_SIMS.sln` và `dotnet build Project_SIMS.sln --no-restore` thành công đủ 5 project, **0 warning, 0 error**. Đường dẫn solution, project references, CLI, scripts và tài liệu đã cập nhật. Không chạy ứng dụng, Migration/Seed hoặc bộ tests dài. Xem [báo cáo tái cấu trúc](docs/reports/repository-restructure.md).

## Kiểm chứng Login Modern SaaS — 01/11/2026

Login có split layout với visual sách SVG, form gọn, motion 240–360ms/reduced motion và header/footer riêng. Giữ Inter/Lucide/tokens và Light/Dark/System, không React/thư viện mới hoặc redesign Dashboard. Solution build đủ 5 project/Web/Razor: **0 warning, 0 error**; Node **3/3**, Chrome **63/63** ở 320/768/1024/1440px, pixel guard Light/Dark đạt. Kiểm tra dùng Razor thật với InMemory fixtures, **0 SQL attempts**, không regression suite dài hoặc live login. [Báo cáo file/skills/bằng chứng](docs/reports/ui/login-modern-saas.md).

## Kiểm chứng Light/Dark/System trước đó — 01/11/2026

Sửa Account Menu đóng trước label click, thêm theme select trên header Homepage/Login và đồng bộ preference chung với footer/Settings. Build toàn solution đủ 5 project/Web/Razor tại `.artifacts/theme-fix/build`: **0 warning, 0 error**. Node **9/9**, Chrome **113/113** trên 8 trang Razor thật với fixtures InMemory; Kestrel bản build Homepage/Login **200**. Không chạy regression suite dài hoặc live SQL login; SQL attempts của fixtures **0**. Chi tiết nguyên nhân/file/screenshot/giới hạn trong [báo cáo theme](docs/reports/ui/theme-fix.md) và [docs/tasks/todo.md](docs/tasks/todo.md).

Khi muốn dùng giao diện mới, khởi động lại phiên debug và build output mặc định sau khi dừng phiên Web cũ.

## Tài liệu

Bắt đầu tại [mục lục tài liệu](docs/README.md). Tài liệu giảng viên: [SRS](docs/requirements/SRS.md), [SDD](docs/architecture/SDD.md); SQL tham chiếu nằm tại [database/references](database/references/). Quy tắc làm việc nằm tại [AGENTS.md](AGENTS.md); kế hoạch và lịch sử công việc tại [docs/tasks](docs/tasks/).

Hướng dẫn [CLI mở khóa Admin và đặt mật khẩu chung cho ba tài khoản demo](docs/guides/admin-password-reset.md): cờ `--unlock-admin` yêu cầu xác nhận riêng đúng Admin/database, nhập ẩn một mật khẩu và xác nhận cả ba tài khoản; mở khóa/đặt mật khẩu trong một transaction qua UserManager. Lần đọc hiện tại Admin đã hết lockout, AccessFailedCount=0; cả ba đúng role và IsActive. Chưa chạy thao tác ghi. Build đủ 5 project 0 warning/error tại `.artifacts/admin-unlock/build`. CLI không tự chạy trong build hoặc website. Workspace hiện chưa có Git repository.
