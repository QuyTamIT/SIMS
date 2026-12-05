# Dùng Graphify trong SIMS

Codex và Antigravity đọc cùng [graph cục bộ](../graphify-out/graph.json) khi mở cùng thư mục SIMS. Một bản clone hoặc worktree khác cần tạo graph riêng. Git lưu quy tắc và cách sử dụng. Graph, manifest và cache nằm trong thư mục bị Git bỏ qua.

## Bắt đầu từ root SIMS

Trên máy Windows đã kiểm tra, Graphify nằm trong thư mục `.local\bin` của người dùng. Nếu PowerShell chưa tìm thấy CLI, đoạn sau thêm thư mục đó vào `PATH` của phiên hiện tại. Biến `GRAPHIFY_NO_AUTO_REFRESH` giữ cho CLI không tự cập nhật các skill đã cài trong lúc chạy.

```powershell
if (-not (Get-Command graphify -ErrorAction SilentlyContinue)) {
    $env:Path = "$HOME\.local\bin;$env:Path"
}
$env:GRAPHIFY_NO_AUTO_REFRESH = '1'
graphify --version
graphify extract . --code-only
```

Lệnh cuối phân tích cú pháp cục bộ và tạo `graphify-out/graph.json`. Không cần API key, kết nối database, build ứng dụng hay chạy Web. Dùng lệnh CLI tường minh trong SIMS. Workflow `/graphify` mặc định của skill còn hỗ trợ trích xuất tài liệu bằng mô hình.

| Agent | Vị trí đã kiểm tra trên máy | Quy tắc dự án |
| --- | --- | --- |
| Codex | `~/.codex/skills/graphify/SKILL.md`, phiên bản 0.9.110 | [AGENTS.md](../AGENTS.md) |
| Antigravity | `~/.gemini/config/skills/graphify/SKILL.md`, phiên bản 0.9.110 | [GEMINI.md](../GEMINI.md), [AGENTS.md](../AGENTS.md) và các rule hiện có trong `.agents/rules/` |

Có thể kiểm tra bản cài bằng `graphify --version` và đọc `.graphify_version` cạnh mỗi `SKILL.md`. Antigravity nạp cả `GEMINI.md` và `AGENTS.md` ở root dưới dạng [quy tắc workspace](https://antigravity.google/docs/rules/). Không cần cài lại skill hoặc tạo bản sao cho từng agent trong repository.

## Trước và sau khi sửa mã

1. Trước khi tìm rộng, dùng `query` với tên class, interface hoặc method. Nếu kết quả trùng tên, dùng ID hoặc đường dẫn mà CLI trả về. Có thể tăng `--budget` khi kết quả bị cắt.
2. Trước khi sửa, dùng `affected` để xem nơi tham chiếu ngược, `explain` để xem các quan hệ của một symbol và `path` để kiểm tra đường nối cụ thể. Đọc tệp thật ở các vị trí tìm được, bao gồm nơi gọi, cấu hình DI, Razor và test liên quan. Cạnh `INFERRED` là suy luận. Ngay cả cạnh `EXTRACTED` cũng cần đối chiếu nếu dùng để quyết định thay đổi.
3. Sau khi thêm, sửa, đổi tên hoặc xóa mã, agent đang giữ quyền ghi chạy lệnh dưới đây trước bàn giao. Graphify dùng lại cache và chế độ code-only ở `graphify-out/.graphify_build.json`. Sau đó chạy lại truy vấn của bước 1. Khi xóa hoặc đổi tên, kiểm tra cả tên cũ.

```powershell
graphify update .
```

Nếu graph chưa có, dùng lệnh trích xuất ở mục đầu. Nếu nguồn gốc graph không rõ hoặc cấu hình không có `"code_only": true`, giữ riêng bản cũ rồi tạo graph code-only mới. Khi siết bộ lọc vì phát hiện dữ liệu nhạy cảm, kiểm tra cả cache và bản lưu cũ trước khi dùng lại. Cập nhật graph là thao tác của agent đang sửa mã, không chạy nền. Không dùng cloud, Git hook hoặc watch mode.

## Phạm vi dữ liệu

[.graphifyignore](../.graphifyignore) chỉ mở các cây `Backend/`, `Frontend/` và `tools/` cho các đuôi nguồn C#, Razor, JavaScript và CSS. Khả năng nhận diện từng đuôi phụ thuộc bản CLI. Mặc định mọi loại tệp khác đều bị loại, kể cả cấu hình JSON, SQL, bản sao lưu database, log, chứng thư, tài liệu và dữ liệu CSV/Excel. Các thư mục dữ liệu cá nhân, secrets, uploads, fixtures, `.artifacts`, build, migrations, mã sinh tự động và thư viện bên thứ ba cũng bị loại ngay cả khi có tệp mang đuôi mã nguồn.

Không lập chỉ mục `tools/SIMS.AuthenticationTests/`, `tools/SIMS.AdminPasswordReset/` và `_QuickLogin.cshtml` vì có dữ liệu tài khoản thử hoặc xử lý thông tin đăng nhập dành cho vận hành. Khi đánh giá tác động cần mở các test liên quan trực tiếp. Bộ lọc dựa vào tên và đường dẫn. Nếu phát hiện dữ liệu cá nhân hay thông tin xác thực nhúng trong tệp nguồn khác, thêm đường dẫn vào bộ lọc trước khi trích xuất.

## Kiểm chứng trên module quản lý tài khoản

Các lệnh sau đã chạy trên nhánh `chore/graphify-integration` ngày 05/12/2026. Cả hai agent có thể chạy lại từ root.

```powershell
graphify query "AdminAccountsController" --depth 1 --budget 2800
graphify path "AdminAccountsController" "IAccountManagement"
graphify path "AccountManagement" "IAccountManagement"
graphify affected "IAccountManagement" --relation references --depth 1
graphify explain "AccountManagement.CreateAsync()"
```

| Kết quả thực tế | Đối chiếu mã nguồn |
| --- | --- |
| Truy vấn controller trả về 43 nút. Đường đến `IAccountManagement` có một cạnh `references`. | [AdminAccountsController.cs](../Frontend/SIMS.Web/Controllers/Management/AdminAccountsController.cs), dòng 19 nhận interface qua constructor, dòng 336 gọi `accounts.CreateAsync`. |
| `AccountManagement` có một cạnh `implements` đến interface. `explain` định vị `CreateAsync` ở dòng 68. | [AccountData.cs](../Backend/SIMS.Application/Accounts/AccountData.cs) dòng 12 và 17, [AccountManagement.cs](../Backend/SIMS.Persistence/Accounts/AccountManagement.cs) dòng 15 và 68. |
| Truy vấn ngược tìm được 6 nơi tham chiếu trực tiếp, trong đó có controller và đăng ký DI. | [DependencyInjection.cs](../Backend/SIMS.Persistence/DependencyInjection.cs) dòng 64 đăng ký `AddScoped<IAccountManagement, AccountManagement>` bằng tên kiểu đầy đủ. |

**Thống kê của lần trích xuất này**

318 tệp được nhận diện gồm 171 C#, 128 Razor và 19 JavaScript. Graph có 2.365 nút, 7.021 cạnh và 226 cụm. Có 6.217 cạnh `EXTRACTED` và 804 cạnh `INFERRED`. Số token mô hình đầu vào và đầu ra đều bằng 0. Đã đối chiếu tập đường dẫn nguồn trong graph với danh sách tệp mà bộ lọc cho phép.

`graphify diagnose multigraph --json` không phát hiện cạnh thiếu đầu mút, cạnh tự nối hoặc cạnh trùng trong graph đã lưu. 56 tệp không sinh symbol, gồm cả `Frontend/SIMS.Web/Program.cs` và một số Razor view. Ngoài ra CLI không phân loại 16 tệp CSS và tự bỏ qua `tokens.css`, `password-settings.css` theo bộ lọc nhạy cảm. Khi graph không trả kết quả, vẫn phải kiểm tra mã thật.

Đã thử quy trình trên thư mục tạm với 27 đường dẫn giả lập phải loại. Sau khi đổi tên class và thêm một tệp JavaScript, `graphify update .` tìm được class mới, bỏ symbol cũ và vẫn loại toàn bộ tệp thử nhạy cảm. Khi chạy trên workspace không có thay đổi mã, CLI xác nhận cả 318 tệp không đổi và bỏ qua việc dựng lại.
