# Làm việc với Codex và Antigravity

Mở workspace tại root SIMS. Đọc [AGENTS.md](../../AGENTS.md), [README](../../README.md), [plan](../tasks/plan.md), [todo](../tasks/todo.md) rồi đọc tài liệu/source của tác vụ. Không dùng kết quả kiểm tra lịch sử để xác nhận source mới.

## Vị trí cấu hình

| Nội dung | Nguồn dùng chung |
| --- | --- |
| Ranh giới kiến trúc, đường dẫn và lệnh | [AGENTS.md](../../AGENTS.md) |
| Agent Skills | [.agents/skills/README.md](../../.agents/skills/README.md); manifest thật ở `<name>/SKILL.md` |
| Antigravity rule | [.agents/rules/sims-workspace.md](../../.agents/rules/sims-workspace.md) |
| Codex project settings | [.codex/config.toml](../../.codex/config.toml) |
| Design System / dữ liệu công cụ thiết kế | [DESIGN.md](../design/DESIGN.md), [.impeccable](../../.impeccable/) |

Codex phát hiện skills cục bộ trong `.agents/skills`. Trùng tên không được hợp nhất nên giữ một bản vật lý cho mỗi skill trong repository. Xem [hướng dẫn Codex chính thức](https://learn.chatgpt.com/docs/build-skills).

Antigravity hiện hỗ trợ cùng `.agents/skills` và `.agents/rules/*.md`; rule cần frontmatter `trigger` hợp lệ. Rule của SIMS dùng `trigger: always_on` và dẫn về AGENTS thay vì duy trì hai bộ quy tắc kiến trúc. Xem [skills](https://antigravity.google/docs/skills) và [rules](https://antigravity.google/docs/rules/).

Codex dùng `.codex/config.toml` với marker `.git`/`Project_SIMS.sln` và giới hạn đọc AGENTS 32768 byte. Project config chỉ được nạp khi workspace được tin cậy; giữ quyết định trust/model/permissions ở cấu hình cá nhân hoặc quản trị. Lượt này không sửa chúng. Xem [configuration reference](https://learn.chatgpt.com/docs/config-file/config-reference).

Skill `abc` đã gỡ khỏi thư mục discovery vì được tạo nhầm và chứa quy tắc thiết kế mâu thuẫn. Bản gốc được lưu nguyên vẹn trong [archive](../../.artifacts/repository-maintenance/archived/abc/SKILL.md). Chưa cài skill project-specific thay thế; README trong shared skills không phải placeholder skill. Không sao chép bộ global skills vào repository hoặc tạo mirror theo agent.

## Một agent ghi, agent còn lại đọc

1. Chọn Codex hoặc Antigravity làm người chỉnh sửa. Dừng tác vụ ghi của agent còn lại trước khi làm việc, giữ nguyên các thay đổi chưa commit/chưa lưu của người dùng.
2. Kiểm tra tiến trình/tác vụ đang hoạt động và `.artifacts/repository-maintenance.lock`. Nếu marker thuộc tác vụ khác, chỉ đọc và phối hợp bàn giao; không tự xóa khóa hoặc tắt ứng dụng của người khác.
3. Lưu Git status/diff. Nếu workspace chưa có Git, lưu manifest SHA-256 và bản sao trước khi di chuyển. So sánh lại trước khi ghi; phát hiện file thay đổi thì dừng phần có nguy cơ ghi đè.
4. Chủ khóa mới được chỉnh sửa. Khóa bảo trì là quy ước phối hợp giữa agent; không thể ngăn editor ngoài quy ước tự ghi file. Không mở tác vụ ghi song song trong workspace này.
5. Khi xong, kiểm tra đường dẫn/diff, chạy restore/build, cập nhật plan/todo và bàn giao file/kết quả/giới hạn. Chủ khóa giải phóng khóa do chính mình tạo; agent khác chỉ tiếp quản sau khi đã bàn giao.

Lượt audit này giữ file lock bằng handle ghi và cho phép đọc metadata trong lúc bảo trì. Script giữ khóa và bản lưu nằm trong `.artifacts/repository-maintenance/`. Không tự chạy lại script cũ hoặc xóa marker lạ khi chưa xác minh chủ sở hữu.

## Kiểm chứng và output

```powershell
dotnet restore Project_SIMS.sln
dotnet build Project_SIMS.sln --no-restore
```

Nếu Web giữ khóa DLL, giữ nguyên phiên người dùng và dùng cùng một output riêng cho restore/build:

```powershell
dotnet restore Project_SIMS.sln --artifacts-path .artifacts/<task>/build
dotnet build Project_SIMS.sln --no-restore --artifacts-path .artifacts/<task>/build
```

Thay `<task>` bằng tên tác vụ trước khi chạy. Các lệnh build không gọi CLI reset hoặc Migration/Seed. Không chạy ứng dụng, ghi SIMSDb hoặc bộ tests dài trong lượt chỉ tổ chức repository.

Sau khi sửa agent settings/skills, mở phiên mới hoặc dùng cơ chế reload của công cụ để cập nhật discovery. Antigravity không chạy trong lúc audit nên chưa kiểm chứng giao diện discovery của nó; cấu trúc/frontmatter đã đối chiếu tài liệu chính thức. Không tự thay cấu hình agent toàn máy.
