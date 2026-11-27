# Tái cấu trúc repository SIMS

Ngày: 01/11/2026. Phạm vi: vị trí project/tài liệu và đường dẫn; giữ nguyên nghiệp vụ, giao diện, Identity và database. Không chạy ứng dụng, tests, SQL, Migration hoặc Seed.

## Cấu trúc sau di chuyển

| Nguồn | Đích |
| --- | --- |
| Web | `Frontend/SIMS.Web/` |
| Domain, Application, Persistence | `Backend/SIMS.Domain/`, `Backend/SIMS.Application/`, `Backend/SIMS.Persistence/` |
| Design system | [docs/design/DESIGN.md](../design/DESIGN.md) |
| Product | [docs/requirements/PRODUCT.md](../requirements/PRODUCT.md) |
| Aljazeera | [docs/design/references/aljazeera/DESIGN.md](../design/references/aljazeera/DESIGN.md) |
| Kế hoạch và toàn bộ lịch sử tasks | [docs/tasks/plan.md](../tasks/plan.md), [docs/tasks/todo.md](../tasks/todo.md) |
| SRS / SDD gốc | [SRS](../requirements/SRS.md), [SDD](../architecture/SDD.md) |
| SQL tham chiếu | [DatabaseScript](../../database/references/DatabaseScript.sql), [SeedData](../../database/references/SeedData.sql), [SeedExtra](../../database/references/SeedExtra.sql) |
| Bản đặc tả Dashboard 6B cũ | [dashboard-6b-spec-legacy.md](../specifications/dashboard-6b-spec-legacy.md); giữ riêng với [bản hiện hành](../specifications/dashboard-6b-spec.md) vì nội dung khác nhau |

Giữ `AGENTS.md`, `README.md`, `Project_SIMS.sln` và `.gitignore` ở root. Không còn thư mục src, tasks hoặc aljazeera ở root; docs chỉ chứa Markdown trong requirements, design, architecture, specifications, reports, guides và tasks. Không tạo docs/frontend hoặc docs/backend.

## Đường dẫn và bảo toàn công việc

- Cập nhật solution folders Frontend/Backend, đường dẫn project và Web project references; giữ tên project, GUID và hướng phụ thuộc Clean Architecture.
- Cập nhật CLI AdminPasswordReset, ModelValidation, DatabaseConnectionTest và AuthenticationTests: project references, config/content root, đường dẫn SQL và scripts CJS.
- Cập nhật AGENTS, README, Markdown links, Agent Skill cục bộ khi đó và `.impeccable` metadata. Skill `abc` sau đó được xác định tạo nhầm và chuyển nguyên bản sang [archive](../../.artifacts/repository-maintenance/archived/abc/SKILL.md); xem [audit agent](repository-agent-setup.md). Các ghi nhận kiểm chứng lịch sử trong tasks được giữ lại.
- Workspace không có `.git`; `git status` không thể chạy và không có Git diff để đối chiếu. Không tự tạo repository/commit hoặc reset file. Lưu 465 file gốc, SHA-256 và diff đối chiếu tại `.artifacts/repository-restructure/` trước khi sửa.
- `CLAUDE.md` không còn hiện diện khi chụp baseline; rà soát không có dependency/tham chiếu cần giữ. Quy tắc chung nằm ở AGENTS.
- SQL tham chiếu, SRS/SDD và Aljazeera giữ nguyên nội dung. Các thay đổi source chỉ phục vụ đường dẫn project/tooling và một tham chiếu tài liệu trong comment CSS; không đổi mã nghiệp vụ hoặc UI.
- `.artifacts/` và `.vs/` là output/bằng chứng/thiết lập cục bộ, không di chuyển vào docs hoặc viết lại lịch sử. Các bản sao source và đường dẫn cũ trong bằng chứng lịch sử được giữ nguyên.

## Kiểm chứng

- `dotnet restore Project_SIMS.sln`: thành công.
- `dotnet build Project_SIMS.sln --no-restore`: thành công đủ 5 project, Web/Razor và CLI; 0 warning, 0 error.
- Build riêng AuthenticationTests, ModelValidation và DatabaseConnectionTest: thành công, 0 warning/error. Chỉ biên dịch, không chạy test harness hoặc database probes.
- Đối chiếu đủ 465 file gốc: không thiếu file; 406 file giữ nguyên byte, 59 file cập nhật đường dẫn/tài liệu. 285 file được bảo vệ (gồm toàn bộ C# production, Razor, JavaScript, cấu hình, SQL và tài liệu gốc) giữ nguyên SHA-256.
- Kiểm tra đủ 8 project, 9 project references và 224 liên kết cục bộ: không thiếu đích hoặc đường dẫn project/SQL cũ. Rà soát diff xác nhận chỉ thay đường dẫn/comment và tài liệu; hướng phụ thuộc không đổi.
- NuGet của build tooling ban đầu bị sandbox chặn (NU1301); đã restore/build với quyền mạng phù hợp, không tắt kiểm tra chữ ký hoặc hạ tiêu chuẩn build.
- Xử lý cache Static Web Assets/MVC manifest còn đường dẫn cũ: lưu riêng hai thư mục sinh tự động `Frontend/SIMS.Web/obj/Debug` và `tools/SIMS.AuthenticationTests/obj/Debug` vào `.artifacts/repository-restructure/cache-before/`, rồi build lại thành công. Giữ các kết quả kiểm tra lịch sử ở obj root.

Chi tiết cấu trúc và trách nhiệm: [project-structure.md](../architecture/project-structure.md). Kết quả build xác minh biên dịch; không dùng làm bằng chứng kiểm thử runtime hoặc nghiệp vụ.
