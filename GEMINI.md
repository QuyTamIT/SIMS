# Antigravity trong SIMS

Khi dùng skill hoặc workflow `/graphify` trong SIMS, áp dụng mục **Dùng Graphify trước khi sửa mã** của [AGENTS.md](AGENTS.md). Truy vấn graph trước khi tìm rộng, kiểm tra ảnh hưởng và xác minh trong mã nguồn trước khi sửa. Wiki và kết quả truy vấn chỉ dùng để tìm vị trí cần đọc.

Lần đầu chạy `graphify extract . --code-only` tại root. Sau thay đổi mã, agent đang giữ quyền ghi chạy `graphify update .` rồi kiểm tra lại. [Hướng dẫn dùng chung](docs/GRAPHIFY.md) có cách tìm CLI và các truy vấn đã kiểm chứng. Giữ nguyên các quy tắc trong `.agents/rules/` và mọi skill hiện có.
