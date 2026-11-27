# SIMS Student Portal

Mode: Operate. Primary target: `Frontend/SIMS.Web/Views/Student/Dashboard.cshtml`.
Related: shared Student partials, Student/Settings, student-area.css, student-theme.css, student-tokens.css, student-portal.js.

Canonical design contract: docs/design/DESIGN.md, revised 01/11/2026. Inter self hosted, radius 12px, 8px spacing scale, one blue family + neutral, shadcn-like controls, Lucide SVG, 180ms/reduced motion. Apply directly to Student only; future SIMS work follows the same contract without expanding this task to other roles.

Logo SIMS is branding and links to Student Dashboard. The real account/avatar block at the bottom of the sidebar is the only shell account trigger. Its dropdown opens upward with 8px gap, matches trigger width, uses native top layer and viewport-clamped height/internal scrolling. Light/Dark/System, Profile, Settings, POST Logout are grouped here; no duplicate account actions in academic nav/header/footer. Support keyboard, native radio semantics, Escape/outside/Tab dismissal, focus return, mobile offcanvas interaction. Never move this dropdown back to the logo.

Header is one compact breadcrumb row with real actions. Do not repeat the dashboard registration CTA in its header. Profile remains a separate read-only page. Settings contains working local appearance preferences and existing account help/logout; no fake setting toggles. Theme groups in menu/settings have distinct names/IDs and synchronize through the Student-scoped localStorage key.

Dashboard academic content stays scoped to existing SIMS data and functionality. No fake data, business chart, notification badge, invented timetable/deadline, backend/Identity/schema/migration/seed changes. GPA/CPA stay stored values.

Only dotnet build Project_SIMS.sln for verification in this turn. Runtime/browser/keyboard/font rendering/SQL remain unverified; build is not runtime evidence. See docs/reports/ui/student-ui-redesign.md for current result and clearly separated historical work.
