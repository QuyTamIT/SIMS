# Cấu trúc project

Ngày cập nhật: 01/11/2026. Web nằm tại `Frontend/SIMS.Web`; Domain, Application và Persistence nằm tại `Backend/`. Namespace, hướng phụ thuộc và conventions MVC giữ nguyên; đường dẫn solution/project references đã cập nhật.

## Thư mục gốc

~~~text
SIMS/
  AGENTS.md
  README.md
  Project_SIMS.sln
  .gitignore
  .agents/skills/        Skills dùng chung, không nhân bản theo agent
  .agents/rules/         Quy tắc Antigravity
  .codex/config.toml     Cấu hình Codex của project
  .impeccable/           Sidecars và metadata thiết kế đang dùng
  Frontend/SIMS.Web/
  Backend/SIMS.Domain/
  Backend/SIMS.Application/
  Backend/SIMS.Persistence/
  database/references/   SQL gốc, không tự chạy
  docs/                  requirements, design, architecture, specifications, reports, guides, tasks
  tools/                 CLI và công cụ kiểm tra riêng
  .artifacts/            Output/bằng chứng/bản lưu cục bộ
~~~

`Frontend/` chứa ứng dụng ASP.NET Core MVC hiện có, gồm Controllers, Views và static assets. Web vẫn là composition root tham chiếu Application/Persistence. Các CLI trong `tools/` giữ nguyên vị trí; solution vẫn build bốn project ứng dụng và `SIMS.AdminPasswordReset`.

`docs/` chỉ chứa Markdown. Design system ở `docs/design/DESIGN.md`, Product ở `docs/requirements/PRODUCT.md`, tài liệu Aljazeera ở `docs/design/references/aljazeera/`. Toàn bộ kế hoạch/lịch sử nằm tại `docs/tasks/`; không còn thư mục src hoặc tasks ở root.

Codex và Antigravity cùng dùng AGENTS.md và một thư mục skills; xem [quy trình agent](../guides/agent-workflow.md). Skill `abc` tạo nhầm được lưu nguyên bản ngoài discovery trong artifacts; không cài skill mới để thay thế. `.agents/skills/README.md` ghi rõ trạng thái này và giữ thư mục có nội dung hữu ích.

## Dependency direction

| Project | Phụ thuộc |
| --- | --- |
| SIMS.Domain | Không có |
| SIMS.Application | Domain |
| SIMS.Persistence | Application, Domain |
| SIMS.Web | Application, Persistence |

Web là composition root. Không di chuyển nghiệp vụ sang Views/Controllers hoặc đưa UI vào Application/Persistence.

## Web

| Thư mục | Trách nhiệm |
| --- | --- |
| Controllers/Authentication | Login/Logout, hỗ trợ tài khoản, thiết lập mật khẩu |
| Controllers/Dashboards | Dispatcher, Admin, Faculty, Student; trang cá nhân chỉ đọc |
| Controllers/Management | Quản trị hồ sơ/danh mục/tài khoản/import/export |
| Controllers/Portals | Tra cứu môn và roster theo role |
| Controllers/Workflows | Đăng ký, điểm, báo cáo và work queue |
| Controllers/Shared | Base controllers hiện có |
| Views/{Controller} | Giữ convention lookup MVC và các feature partials |
| Views/Shared/Layouts | Public/auth/dashboard layouts và asset entry points |
| Views/Shared/Shell | Navigation, topbar và sidebar account menu |
| Views/Shared/Components | Brand, Lucide icon, metric và profile state |
| Views/Shared/Forms | Validation, pagination, reference/account pickers, grade actions |
| Views/Shared/Account | Appearance, profile, settings và auth content |
| Views/Shared/Public | Public header/footer và account navigation |
| Views/Shared/*.cshtml | Error, unavailable, notice và confirmation pages được controllers dùng chung |
| wwwroot/css/core | tokens.css là nguồn palette/scale; foundation.css là primitives |
| wwwroot/css/components | account.css dùng chung menu/theme/profile/settings |
| wwwroot/css/layouts | dashboard.css cho shell của mọi role |
| wwwroot/css/features | public.css, auth.css, management.css, student.css |
| wwwroot/js | theme.js trước paint; shell.js; site.js cho tương tác chung |
| wwwroot/js/features | management, academics, account-provision, password-setup |
| wwwroot/fonts, images | Inter, Lucide sprite, branding và licenses local |

Controllers vẫn có namespace SIMS.Web.Controllers. Folder không quyết định route: attribute routes và controller/action names hiện có được giữ nguyên. Partial classes của controller được gom chung. HomeController công khai vẫn ở Controllers gốc.

Các shared partials/layouts dùng đường dẫn đầy đủ ~/Views/Shared/... để tránh phụ thuộc lookup mơ hồ sau khi chia thư mục. Asset entry points chỉ ở _UiHead/_UiScripts và các layouts; scripts đặc thù ở feature Scripts sections.

## Quy tắc bảo trì

1. Đổi palette/spacing/type ở core/tokens.css; controls chung ở core/foundation.css.
2. Feature CSS chỉ chứa bố cục/nội dung đặc thù. Các lớp management-* dùng chung cho filters/forms/lists; student-* chỉ cho nội dung dashboard Student.
3. Account behavior dùng shell.js và preference dùng theme.js; không nhân bản theo role.
4. Thêm shared component vào thư mục sở hữu trách nhiệm và tham chiếu bằng path đầy đủ.
5. Views/Controllers không đổi validation, scope, Identity hoặc database khi chỉ sửa UI.
6. Tài liệu mới đi vào docs/architecture, requirements, design, specifications, guides, reports hoặc tasks; cập nhật docs/README.md. SQL tham chiếu đi vào database/references.
7. Giữ AGENTS.md, README.md, Project_SIMS.sln và .gitignore ở root; bảo toàn tài liệu tham chiếu và dữ liệu cần thiết.

## File cũ đã hợp nhất hoặc gỡ

Student navigation/icon/account/topbar/appearance được thay bằng shared components; Student palette/theme được hợp nhất vào core/tokens.css. Menu và dashboard navigation feedback được hợp nhất vào shell.js, theme preference tách sang theme.js.

Đã gỡ CSS scaffold site.css/_Layout.cshtml.css và các files Student/menu/dashboard cũ sau khi xác minh không còn tham chiếu runtime. Giữ nguyên thư viện Bootstrap/jQuery, fonts/licenses, feature scripts và dữ liệu.

Xem [báo cáo chuẩn hóa](../reports/ui/saas-standardization.md) cho kiểm chứng và giới hạn của lượt này.
