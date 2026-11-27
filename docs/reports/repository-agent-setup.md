# Audit cấu trúc và cấu hình Codex/Antigravity

Ngày: 01/11/2026. Phạm vi: repository structure, đường dẫn, agent settings và tài liệu. Không sửa chức năng, namespaces, routes, UI, Identity hoặc database; không chạy ứng dụng/tests dài, Migration/Seed hoặc kết nối SQL trong lượt này.

## Kết quả audit

Frontend/Backend, docs/tasks và database/references đã đúng cấu trúc từ lượt trước; không di chuyển lại project hoặc tạo diff giả cho solution/project files. `.sln`, toàn bộ `.csproj` và các CLI trong tools được kiểm tra ở vị trí hiện tại.

Workspace không có `.git`; `git status`/`git rev-parse` trả “not a git repository”. Không có staged/unstaged diff Git để phân loại; không tự init/commit/reset. Đã lưu 466 file active và SHA-256 trước khi sửa tại `.artifacts/repository-maintenance/before/` cùng `baseline.json`; diff đối chiếu nằm trong `review.diff`.

Đã kiểm tra tiến trình trước thay đổi: không thấy Antigravity/Gemini; kiểm tra lại trước khi cài cấu hình. Codex giữ `.artifacts/repository-maintenance.lock` bằng file handle trong lượt bảo trì, chỉ cho phép đọc metadata. Không spawn agent khác hoặc dừng ứng dụng của người dùng. Quy tắc chung yêu cầu một agent ghi; đây là giao thức phối hợp, không phải cơ chế chặn mọi editor ngoài quy ước.

## File thay đổi và di chuyển

| Thao tác | File / vị trí |
| --- | --- |
| Di chuyển nguyên nội dung, ra khỏi skill discovery | Skill `abc` → [.artifacts/repository-maintenance/archived/abc/SKILL.md](../../.artifacts/repository-maintenance/archived/abc/SKILL.md) |
| Thêm chỉ mục thư mục skills chung | [.agents/skills/README.md](../../.agents/skills/README.md) |
| Thêm rule Antigravity | [.agents/rules/sims-workspace.md](../../.agents/rules/sims-workspace.md), `trigger: always_on` |
| Thêm Codex project config | [.codex/config.toml](../../.codex/config.toml) |
| Cập nhật quy tắc và đường dẫn cho cả hai agent | [AGENTS.md](../../AGENTS.md), [README](../../README.md), [project structure](../architecture/project-structure.md) |
| Chia sẻ cấu hình qua version control về sau | [.gitignore](../../.gitignore): bỏ ignore toàn bộ .agents, chỉ cho phép project config trong .codex |
| Thêm hướng dẫn và trạng thái | [agent workflow](../guides/agent-workflow.md), [mục lục](../README.md), [plan](../tasks/plan.md), [todo](../tasks/todo.md) |

`abc` là skill local duy nhất trước audit, chứa palette/typography cũ mâu thuẫn với Design System hiện hành và được người dùng xác định tạo nhầm. Lưu nguyên bản thay vì xóa không thể đối chiếu. Không cài skill thay thế, không đổi tên abc để tiếp tục kích hoạt nó. Không còn skill manifests local đang active hoặc bản sao skill trùng lặp trong repository; README giữ thư mục shared skills có hướng dẫn hữu ích.

Không có CLAUDE.md/.claude hoặc thư mục skills agent-specific trong repository cần gỡ. Các cấu hình toàn máy nằm ngoài phạm vi và giữ nguyên. `.impeccable`/sidecars được giữ vì còn là dữ liệu thiết kế được tài liệu tham chiếu. Không xóa cache/artifacts cũ, tài liệu gốc, SQL, licenses hoặc lịch sử tasks; `.vs` là trạng thái IDE hiện có.

Antigravity hiện hỗ trợ `.agents/rules` và `.agents/skills`; Codex hỗ trợ shared skills và project-local TOML. Các nguồn chính thức và giới hạn nạp cấu hình được ghi trong [hướng dẫn agent](../guides/agent-workflow.md), gồm việc Codex chỉ nạp project config ở workspace được tin cậy. Không đổi model, auth, sandbox, approval hoặc global configuration.

## Kiểm chứng

- `dotnet restore Project_SIMS.sln`: thành công, các project đã up-to-date.
- `dotnet build Project_SIMS.sln --no-restore`: output mặc định bị phiên SIMS.Web giữ khóa apphost.exe/SIMS.Web.exe; MSB3027/MSB3021 sau retry. Không phải lỗi đường dẫn hoặc biên dịch; không dừng phiên Web.
- Restore/build cùng `--artifacts-path .artifacts/repository-maintenance/build`: thành công đủ 5 project/Web/Razor/CLI, **0 warning, 0 error**, 6,02 giây cho build. Không giảm warning bar hoặc tắt kiểm tra.
- Codex TOML được parse và kiểm tra key/type; Antigravity frontmatter có trigger hợp lệ. Skill abc được đối chiếu SHA-256 sau archive.
- Đối chiếu baseline: 425 file ứng dụng/CLI/SQL/design được bảo vệ giữ nguyên SHA-256; source, solution và toàn bộ project files không đổi. 8 file hướng dẫn/metadata được cập nhật, 5 file agent settings/tài liệu được thêm, abc được archive nguyên bản; không mất file gốc.
- Kiểm tra 8 project, 9 project references, 12 linked files, 268 liên kết cục bộ và 18 đường dẫn trong design metadata: không thiếu đích. Có 23 liên kết artifacts vẫn hợp lệ; giữ toàn bộ lịch sử tasks bên dưới mục mới và không có thư mục mới rỗng. Kết quả chi tiết và whitelist diff trong `.artifacts/repository-maintenance/verification.json`.

## Giới hạn còn lại

Git chưa được khởi tạo nên không thể bàn giao Git diff hoặc chứng minh trạng thái uncommitted bằng Git; bản lưu/hash/diff thay thế chỉ đối chiếu filesystem của lượt này. Discovery trực tiếp trong giao diện Antigravity chưa xác minh vì ứng dụng không chạy. Mở phiên mới/reload customization trong công cụ để nạp cấu hình mới; không chạy hai agent ghi cùng workspace.

Build output mặc định vẫn cần chờ phiên Web hiện có nhả khóa khi người dùng chủ động restart. Bản build output riêng đã hoàn tất; không có việc phát triển tính năng hoặc thay đổi dữ liệu nào còn dở trong phạm vi này.
