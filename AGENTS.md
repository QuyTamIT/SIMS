# SIMS — quy tắc chung cho Codex và Antigravity

Mọi đường dẫn dưới đây tính từ root SIMS. Stack: C#, .NET 8, ASP.NET Core MVC/Razor, EF Core và Identity; giữ nullable reference types và implicit usings.

## Bản đồ repository

| Thành phần | Đường dẫn |
| --- | --- |
| Web / composition root | `Frontend/SIMS.Web/` |
| Domain | `Backend/SIMS.Domain/` |
| Application | `Backend/SIMS.Application/` |
| Persistence / EF Core / Identity | `Backend/SIMS.Persistence/` |
| Product / yêu cầu | `docs/requirements/PRODUCT.md` |
| Design System bắt buộc | `docs/design/DESIGN.md` |
| Tham khảo Aljazeera | `docs/design/references/aljazeera/DESIGN.md` |
| SRS / SDD gốc | `docs/requirements/SRS.md`, `docs/architecture/SDD.md` |
| SQL tham chiếu gốc | `database/references/` |
| Kế hoạch và lịch sử | `docs/tasks/plan.md`, `docs/tasks/todo.md` |
| CLI và công cụ kiểm tra | `tools/` |
| Agent Skills dùng chung | `.agents/skills/` |
| Quy tắc Antigravity | `.agents/rules/sims-workspace.md` |
| Cấu hình Codex | `.codex/config.toml` |
| Dữ liệu thiết kế / output cục bộ | `.impeccable/`, `.artifacts/` |

## Kiến trúc và phạm vi

- Domain không tham chiếu tầng khác. Application chỉ tham chiếu Domain. Persistence tham chiếu Application và Domain. Web tham chiếu Application/Persistence và là composition root.
- Chỉ làm phạm vi được yêu cầu. Khi bảo trì repository, giữ namespaces, routes, UI, nghiệp vụ, Identity, cấu hình và nội dung SQL nguyên vẹn; không chạy Migration/Seed hoặc CLI ghi SIMSDb.
- Đọc `README.md`, hai file trong `docs/tasks/` và tài liệu/source liên quan trước khi sửa. UI lấy quy chuẩn từ Design System, không khôi phục skill `abc` đã gỡ.
- `docs/` chỉ chứa Markdown trong requirements, design, architecture, specifications, reports, guides và tasks. SQL thuộc `database/references/`. Không tạo lại src hoặc tasks ở root.
- Giữ `AGENTS.md`, `README.md`, `Project_SIMS.sln`, `.gitignore` ở root. Giữ CLI trong tools; không xóa cache/artifacts nếu chưa xác minh dependency và lưu công việc cần giữ.

## Một agent chỉnh sửa tại một thời điểm

- Chọn Codex hoặc Antigravity làm người chỉnh sửa; agent còn lại chỉ đọc/review. Không khởi chạy hai phiên cùng ghi workspace trong lượt bảo trì.
- Kiểm tra `.artifacts/repository-maintenance.lock` trước khi sửa. Nếu khóa thuộc tác vụ khác, giữ chế độ chỉ đọc và bàn giao; không xóa khóa hoặc dừng tiến trình của người khác. Khóa là quy ước phối hợp, không thay thế quyền filesystem.
- Kiểm tra Git status/diff và lưu bản đối chiếu trước khi di chuyển. Nếu chưa có Git, ghi rõ và dùng SHA-256/diff trên bản lưu; không tự tạo repository hoặc reset file. Nếu file thay đổi sau snapshot, dừng trước khi ghi đè.
- Mỗi skill chỉ có một bản cục bộ ở `.agents/skills/<name>/SKILL.md`; không tạo thư mục skill riêng cho từng agent. Hướng dẫn cài đặt/phát hiện nằm tại `docs/guides/agent-workflow.md`.

## Lệnh và kiểm chứng

Chạy từ root SIMS:

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
dotnet run --project Frontend/SIMS.Web
```

Trong lượt chỉ tái cấu trúc, chạy restore/build và kiểm tra đường dẫn; không chạy ứng dụng hoặc bộ tests dài. Nếu output bị phiên Web giữ khóa DLL, dùng `--artifacts-path .artifacts/<task>/build` cho cả restore/build, giữ phiên người dùng. Cập nhật kết quả và giới hạn vào `docs/tasks/plan.md`, `docs/tasks/todo.md` và báo cáo liên quan.
