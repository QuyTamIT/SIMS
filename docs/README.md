# Tài liệu SIMS

[README dự án](../README.md) · [Product](requirements/PRODUCT.md) · [Design system](design/DESIGN.md) · [Quy tắc làm việc](../AGENTS.md)

## Kiến trúc

- [Cấu trúc project và trách nhiệm file](architecture/project-structure.md)
- [Thiết kế database](architecture/database-design.md)
- [Domain entities](architecture/domain-entities.md)
- [Persistence](architecture/persistence-layer.md)
- [SDD gốc của giảng viên](architecture/SDD.md)

## Thiết kế

- [Design system SIMS](design/DESIGN.md)
- [Nhận diện thương hiệu SIMS · Lối học](design/loi-hoc.md)
- [Tham khảo Aljazeera](design/references/aljazeera/DESIGN.md)

## Yêu cầu và đặc tả

- [Yêu cầu dự án](requirements/project-requirements.md)
- [Nội dung yêu cầu gốc](requirements/SIMS-original-requirements.md)
- [Backlog góp ý giảng viên](requirements/lecturer-feedback-backlog.md)
- [SRS gốc của giảng viên](requirements/SRS.md)
- [Authentication 6A](specifications/authentication-6a-spec.md)
- [Dashboard 6B](specifications/dashboard-6b-spec.md)
- [Bản Dashboard 6B cũ được bảo tồn](specifications/dashboard-6b-spec-legacy.md)
- [Student Management 7A](specifications/student-management-7a-spec.md)
- [Faculty Management 7B](specifications/faculty-management-7b-spec.md)
- [Capability map Academic Management 7C–7E](specifications/CAPABILITY-MAP-academic-management-7c-7e.md)

## Hướng dẫn vận hành

- [Codex, Antigravity, shared skills và bàn giao](guides/agent-workflow.md)
- [Kết nối database và công cụ kiểm tra](guides/database-connection-test.md)
- [CLI mật khẩu Development](guides/admin-password-reset.md)

## Báo cáo

- Repository/agents: [Audit cấu trúc và cấu hình hai agent — 01/11/2026](reports/repository-agent-setup.md)
- Repository: [Tái cấu trúc Frontend/Backend và tài liệu — 01/11/2026](reports/repository-restructure.md)
- UI hiện tại: [Login Modern SaaS — 01/11/2026](reports/ui/login-modern-saas.md)
- Theme: [Sửa và xác minh Light/Dark/System — 01/11/2026](reports/ui/theme-fix.md)
- Chuẩn hóa UI/cấu trúc: [SaaS standardization — 01/11/2026](reports/ui/saas-standardization.md)
- UI lịch sử: [Foundation](reports/ui/ui-ux-foundation.md), [Public/Auth](reports/ui/public-ui-auth-refresh.md), [Student](reports/ui/student-ui-redesign.md)
- Chức năng: [Authentication](reports/features/authentication-6a.md), [Dashboard](reports/features/dashboard-6b.md), [Student](reports/features/student-management-7a.md), [Faculty](reports/features/faculty-management-7b.md)
- Học vụ: [7C–7E](reports/features/academic-management-7c-7e.md), [Phase 8](reports/features/phase-8-academic-workflows.md), [Hoàn thiện sản phẩm](reports/features/product-completion.md)

## Tài liệu tham chiếu gốc

Tài liệu giảng viên được bảo tồn tại [SRS](requirements/SRS.md) và [SDD](architecture/SDD.md). SQL nằm ngoài docs tại [database/references/](../database/references/): [DatabaseScript](../database/references/DatabaseScript.sql), [SeedData](../database/references/SeedData.sql), [SeedExtra](../database/references/SeedExtra.sql). Giữ nguyên nội dung SQL; không tự chạy Migration/Seed.

Kế hoạch và trạng thái kiểm tra nằm trong [docs/tasks/plan.md](tasks/plan.md) và [docs/tasks/todo.md](tasks/todo.md). Các kết quả kiểm thử lịch sử không xác nhận source mới.
