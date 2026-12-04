/* ==========================================================================
   SIMS — Home Page Interactive Controller
   Includes adapted Lucian UX/UI elements (#416 Tabs, #228 Cursor-lit borders, #201 Flow)
   MIT License (c) 2026 Seokwoooo · https://lucianlabs.dev/uxui-prompt/
   ========================================================================== */
(() => {
    const prefersReducedMotion = () =>
        window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    /* ----------------------------------------------------------------------
       1. Interactive Hero Role Showcase Tabs (Lucian #416 spring thumb + panel glide)
       ---------------------------------------------------------------------- */
    const initHeroShowcaseTabs = () => {
        const root = document.querySelector('[data-hero-showcase]');
        if (!root) return;

        const tablist = root.querySelector('.showcase-tabs');
        const thumb = root.querySelector('.showcase-tabs-thumb');
        const tabs = Array.from(root.querySelectorAll('.showcase-tab'));
        const panels = Array.from(root.querySelectorAll('.showcase-panel'));
        const urlLabel = root.querySelector('[data-showcase-url]');
        if (!tablist || !thumb || tabs.length === 0 || panels.length === 0) return;

        let currentIndex = Math.max(0, tabs.findIndex(t => t.getAttribute('aria-selected') === 'true'));

        const positionThumb = (index, dir, instant) => {
            const tab = tabs[index];
            const width = tablist.clientWidth;
            if (!tab || width <= 0) return;

            if (instant || prefersReducedMotion()) {
                thumb.style.transition = 'none';
            } else {
                thumb.style.setProperty('--tl', dir > 0 ? '480ms' : '320ms');
                thumb.style.setProperty('--tr', dir > 0 ? '320ms' : '480ms');
            }

            thumb.style.setProperty('--l', `${tab.offsetLeft}px`);
            thumb.style.setProperty('--r', `${Math.max(4, width - tab.offsetLeft - tab.offsetWidth)}px`);

            if (instant || prefersReducedMotion()) {
                void thumb.offsetWidth;
                thumb.style.transition = '';
            }
        };

        const selectTab = (nextIndex, focusTab) => {
            if (nextIndex < 0 || nextIndex >= tabs.length) return;
            if (nextIndex === currentIndex) {
                if (focusTab) tabs[nextIndex].focus({ preventScroll: true });
                return;
            }

            const dir = nextIndex > currentIndex ? 1 : -1;
            const prevPanel = panels[currentIndex];
            const nextPanel = panels[nextIndex];

            if (prevPanel) {
                prevPanel.style.setProperty('--d', String(-dir));
                prevPanel.classList.remove('is-on');
            }

            if (nextPanel) {
                nextPanel.style.transition = 'none';
                nextPanel.style.setProperty('--d', String(dir));
                void nextPanel.offsetWidth;
                nextPanel.style.transition = '';
                nextPanel.classList.add('is-on');
            }

            tabs.forEach((tab, idx) => {
                const selected = idx === nextIndex;
                tab.setAttribute('aria-selected', String(selected));
                tab.tabIndex = selected ? 0 : -1;
            });

            const routeText = tabs[nextIndex].getAttribute('data-route');
            if (urlLabel && routeText) {
                urlLabel.textContent = routeText;
            }

            positionThumb(nextIndex, dir, false);
            currentIndex = nextIndex;
            if (focusTab) tabs[nextIndex].focus({ preventScroll: true });
        };

        tabs.forEach((tab, idx) => {
            tab.addEventListener('click', () => selectTab(idx, false));
        });

        tablist.addEventListener('keydown', event => {
            const count = tabs.length;
            let target = null;
            if (event.key === 'ArrowRight') target = (currentIndex + 1) % count;
            else if (event.key === 'ArrowLeft') target = (currentIndex - 1 + count) % count;
            else if (event.key === 'Home') target = 0;
            else if (event.key === 'End') target = count - 1;
            if (target === null) return;
            event.preventDefault();
            selectTab(target, true);
        });

        positionThumb(currentIndex, 1, true);
        if (typeof ResizeObserver === 'function') {
            const observer = new ResizeObserver(() => positionThumb(currentIndex, 1, true));
            observer.observe(tablist);
        } else {
            window.addEventListener('resize', () => positionThumb(currentIndex, 1, true));
        }
    };

    /* ----------------------------------------------------------------------
       2. Role Bento Grid: Pointer-lit Border & Interactive Mini Gradebook (Lucian #228)
       ---------------------------------------------------------------------- */
    const initBentoGrid = () => {
        const grid = document.querySelector('[data-bento-glow]');
        if (grid && !prefersReducedMotion()) {
            const cards = Array.from(grid.querySelectorAll('[data-glow-card]'));
            let pointer = { x: -999, y: -999 };
            let rafId = 0;

            const updateCards = () => {
                rafId = 0;
                cards.forEach(card => {
                    const rect = card.getBoundingClientRect();
                    card.style.setProperty('--cx', `${(pointer.x - rect.left).toFixed(1)}px`);
                    card.style.setProperty('--cy', `${(pointer.y - rect.top).toFixed(1)}px`);
                });
            };

            grid.addEventListener('pointermove', event => {
                pointer = { x: event.clientX, y: event.clientY };
                if (!rafId) rafId = requestAnimationFrame(updateCards);
            });

            grid.addEventListener('pointerleave', () => {
                pointer = { x: -999, y: -999 };
                if (!rafId) rafId = requestAnimationFrame(updateCards);
            });
        }

        // Interactive Faculty Gradebook Micro-Preview inside Bento Card
        const miniGradebook = document.querySelector('[data-mini-gradebook]');
        if (miniGradebook) {
            const statusPill = miniGradebook.querySelector('[data-mini-status]');
            const evalChip = miniGradebook.querySelector('[data-mini-eval]');
            const buttons = Array.from(miniGradebook.querySelectorAll('.micro-preset'));

            buttons.forEach(button => {
                button.addEventListener('click', () => {
                    const score = button.getAttribute('data-score') || '8.5';
                    const evalText = button.getAttribute('data-eval') || 'Đạt';
                    const isPass = button.getAttribute('data-pass') === 'true';

                    buttons.forEach(b => b.classList.toggle('is-selected', b === button));

                    if (evalChip) {
                        evalChip.textContent = `${score} · ${evalText}`;
                        evalChip.classList.toggle('is-emerald', isPass);
                        evalChip.classList.toggle('is-danger', !isPass);
                    }

                    if (statusPill) {
                        const modified = score !== '8.5';
                        statusPill.textContent = modified ? 'Chưa lưu · Xem trước' : 'Đã lưu';
                        statusPill.classList.toggle('is-orange', modified);
                    }
                });
            });
        }
    };

    /* ----------------------------------------------------------------------
       3. Connected Workspace: Animated Beam Paths & Academic Workflows
       ---------------------------------------------------------------------- */
    const initConnectedWorkspace = () => {
        const stage = document.querySelector('[data-connected-stage]');
        if (!stage) return;

        const svg = stage.querySelector('.connected-beams');
        const tracksGroup = stage.querySelector('.beam-tracks');
        const pulsesGroup = stage.querySelector('.beam-pulses');
        const tabs = Array.from(document.querySelectorAll('[data-workflow]'));

        const nodeAdmin = stage.querySelector('[data-beam-node="admin"]');
        const nodeHub = stage.querySelector('[data-beam-node="hub"]');
        const nodeFaculty = stage.querySelector('[data-beam-node="faculty"]');
        const nodeStudent = stage.querySelector('[data-beam-node="student"]');

        const hubRule = stage.querySelector('[data-hub-rule]');
        const summary = stage.querySelector('[data-workflow-summary]');

        const copyEls = {
            admin: stage.querySelector('[data-node-copy="admin"]'),
            faculty: stage.querySelector('[data-node-copy="faculty"]'),
            student: stage.querySelector('[data-node-copy="student"]')
        };
        const pillEls = {
            admin: stage.querySelector('[data-node-pill="admin"]'),
            faculty: stage.querySelector('[data-node-pill="faculty"]'),
            student: stage.querySelector('[data-node-pill="student"]')
        };

        const workflows = {
            assign: {
                hubRule: 'Phân bổ giảng dạy theo khoa & học kỳ',
                title: 'Phân công & Mở môn',
                flowText: 'Quản trị viên mở học phần & gán giảng viên → Giảng viên tiếp nhận lớp → Sinh viên đăng ký môn đang mở.',
                nodes: {
                    admin: {
                        copy: 'Tạo môn học, mở học kỳ hoạt động và phân công giảng viên phụ trách theo từng bộ môn.',
                        pill: 'Bước 1 · Phân công giảng dạy',
                        highlight: true
                    },
                    faculty: {
                        copy: 'Xem danh sách môn được phân công và theo dõi sĩ số sinh viên đăng ký theo thời gian thực.',
                        pill: 'Bước 2 · Tiếp nhận môn học',
                        highlight: true
                    },
                    student: {
                        copy: 'Tra cứu thông tin giảng viên phụ trách và chọn môn học mở trong kỳ.',
                        pill: 'Bước 3 · Xem môn mở đăng ký',
                        highlight: true
                    }
                },
                beams: [
                    { from: 'admin', to: 'hub', tone: 'orange', side: 'left' },
                    { from: 'hub', to: 'faculty', tone: 'emerald', side: 'center' },
                    { from: 'hub', to: 'student', tone: 'emerald', side: 'right' }
                ]
            },
            grading: {
                hubRule: 'Kiểm tra tiên quyết & phạm vi quyền',
                title: 'Đăng ký & Sổ điểm',
                flowText: 'Sinh viên đăng ký môn hợp lệ → Giảng viên chấm điểm trong học kỳ → Quản trị viên theo dõi tổng hợp & xuất báo cáo.',
                nodes: {
                    admin: {
                        copy: 'Mở học kỳ hoạt động, duyệt phân công giảng viên và giám sát tỷ lệ hoàn tất điểm toàn trường.',
                        pill: 'Bước 3 · Công nhận & báo cáo',
                        highlight: true
                    },
                    faculty: {
                        copy: 'Tiếp nhận danh sách sinh viên đăng ký môn phụ trách, nhập điểm hàng loạt hoặc cập nhật từng trường hợp.',
                        pill: 'Bước 2 · Nhập sổ điểm',
                        highlight: true
                    },
                    student: {
                        copy: 'Đăng ký học phần hợp lệ trong học kỳ đang mở và nhận kết quả điểm cùng GPA ngay khi được cập nhật.',
                        pill: 'Bước 1 · Đăng ký môn học',
                        highlight: true
                    }
                },
                beams: [
                    { from: 'student', to: 'hub', tone: 'emerald', side: 'right' },
                    { from: 'hub', to: 'faculty', tone: 'emerald', side: 'center' },
                    { from: 'hub', to: 'admin', tone: 'orange', side: 'left' }
                ]
            },
            access: {
                hubRule: 'Cấp tài khoản gắn hồ sơ & liên kết một lần',
                title: 'Cấp & Kích hoạt tài khoản',
                flowText: 'Quản trị viên tạo tài khoản gắn hồ sơ → Người dùng đặt mật khẩu qua liên kết riêng → Đăng nhập đúng vai trò.',
                nodes: {
                    admin: {
                        copy: 'Khởi tạo tài khoản gắn hồ sơ sinh viên/giảng viên, mở khóa hoặc cấp lại liên kết đặt mật khẩu.',
                        pill: 'Bước 1 · Cấp liên kết kích hoạt',
                        highlight: true
                    },
                    faculty: {
                        copy: 'Kích hoạt tài khoản qua liên kết bảo mật và truy cập không gian giảng dạy được phân quyền.',
                        pill: 'Bước 2 · Kích hoạt cổng Giảng viên',
                        highlight: true
                    },
                    student: {
                        copy: 'Thiết lập mật khẩu cá nhân lần đầu và đăng nhập cổng theo dõi học tập chính thức.',
                        pill: 'Bước 2 · Kích hoạt cổng Sinh viên',
                        highlight: true
                    }
                },
                beams: [
                    { from: 'admin', to: 'hub', tone: 'orange', side: 'left' },
                    { from: 'hub', to: 'faculty', tone: 'emerald', side: 'center' },
                    { from: 'hub', to: 'student', tone: 'emerald', side: 'right' }
                ]
            }
        };

        let activeKey = 'grading';
        const nodeMap = { admin: nodeAdmin, hub: nodeHub, faculty: nodeFaculty, student: nodeStudent };

        const createSvgEl = (tag, attrs) => {
            const el = document.createElementNS('http://www.w3.org/2000/svg', tag);
            Object.entries(attrs).forEach(([k, v]) => el.setAttribute(k, String(v)));
            return el;
        };

        const computeCurve = (fromEl, toEl, stageRect, side) => {
            const a = fromEl.getBoundingClientRect();
            const b = toEl.getBoundingClientRect();
            const ax = a.left - stageRect.left + a.width / 2;
            const ay = a.top - stageRect.top + a.height / 2;
            const bx = b.left - stageRect.left + b.width / 2;
            const by = b.top - stageRect.top + b.height / 2;
            const dx = bx - ax;
            const dy = by - ay;

            // When cards are stacked vertically on tablet/mobile and span skips a row, route along outer gutter
            if (Math.abs(dx) < 36 && Math.abs(dy) > 150) {
                const useRight = side === 'right';
                const gutterX = useRight ? stageRect.width - 10 : 10;
                const startX = useRight ? a.right - stageRect.left : a.left - stageRect.left;
                const endX = useRight ? b.right - stageRect.left : b.left - stageRect.left;
                return {
                    d: `M ${startX.toFixed(1)} ${ay.toFixed(1)} C ${gutterX.toFixed(1)} ${ay.toFixed(1)}, ${gutterX.toFixed(1)} ${by.toFixed(1)}, ${endX.toFixed(1)} ${by.toFixed(1)}`
                };
            }

            const startY = Math.abs(dy) > 20 ? (dy > 0 ? a.bottom - stageRect.top : a.top - stageRect.top) : ay;
            const endY = Math.abs(dy) > 20 ? (dy > 0 ? b.top - stageRect.top : b.bottom - stageRect.top) : by;
            const ctrlY = (startY + endY) / 2;

            return {
                d: `M ${ax.toFixed(1)} ${startY.toFixed(1)} C ${ax.toFixed(1)} ${ctrlY.toFixed(1)}, ${bx.toFixed(1)} ${ctrlY.toFixed(1)}, ${bx.toFixed(1)} ${endY.toFixed(1)}`
            };
        };

        const renderBeams = () => {
            if (!svg || !tracksGroup || !pulsesGroup) return;
            const rect = stage.getBoundingClientRect();
            if (rect.width <= 0 || rect.height <= 0) return;

            svg.setAttribute('viewBox', `0 0 ${rect.width.toFixed(1)} ${rect.height.toFixed(1)}`);
            tracksGroup.replaceChildren();
            pulsesGroup.replaceChildren();

            const gradEmerald = svg.querySelector('#beam-grad-emerald');
            const gradOrange = svg.querySelector('#beam-grad-orange');
            [gradEmerald, gradOrange].forEach(g => {
                if (!g) return;
                g.setAttribute('x1', '0');
                g.setAttribute('y1', '0');
                g.setAttribute('x2', rect.width.toFixed(1));
                g.setAttribute('y2', rect.height.toFixed(1));
            });

            const wf = workflows[activeKey];
            if (!wf) return;

            wf.beams.forEach((beam, idx) => {
                const fromEl = nodeMap[beam.from];
                const toEl = nodeMap[beam.to];
                if (!fromEl || !toEl) return;

                const { d } = computeCurve(fromEl, toEl, rect, beam.side);
                tracksGroup.appendChild(createSvgEl('path', { class: 'beam-track', d }));

                const pulse = createSvgEl('path', {
                    class: `beam-pulse ${beam.tone === 'orange' ? 'is-orange' : 'is-emerald'}`,
                    d
                });
                pulse.style.animationDelay = `${(idx * 0.45).toFixed(2)}s`;
                pulsesGroup.appendChild(pulse);
            });
        };

        const applyWorkflow = key => {
            const wf = workflows[key];
            if (!wf) return;
            activeKey = key;
            stage.setAttribute('data-active-workflow', key);

            tabs.forEach(tab => {
                const active = tab.getAttribute('data-workflow') === key;
                tab.classList.toggle('is-active', active);
                tab.setAttribute('aria-selected', String(active));
                tab.tabIndex = active ? 0 : -1;
            });

            if (hubRule) hubRule.textContent = wf.hubRule;
            if (summary) {
                const strongEl = document.createElement('strong');
                strongEl.textContent = wf.title;
                summary.replaceChildren(
                    document.createTextNode('Luồng '),
                    strongEl,
                    document.createTextNode(`: ${wf.flowText}`)
                );
            }

            (['admin', 'faculty', 'student']).forEach(role => {
                const cfg = wf.nodes[role];
                const nodeEl = nodeMap[role];
                if (copyEls[role] && cfg) copyEls[role].textContent = cfg.copy;
                if (pillEls[role] && cfg) pillEls[role].textContent = cfg.pill;
                if (nodeEl && cfg) nodeEl.classList.toggle('is-highlighted', Boolean(cfg.highlight));
            });

            renderBeams();
        };

        const switcher = document.querySelector('.workflow-switcher');
        tabs.forEach(tab => {
            tab.addEventListener('click', () => {
                const wfKey = tab.getAttribute('data-workflow');
                if (wfKey) applyWorkflow(wfKey);
            });
        });

        switcher?.addEventListener('keydown', event => {
            const idx = tabs.findIndex(t => t.getAttribute('data-workflow') === activeKey);
            if (idx < 0) return;
            let next = null;
            if (event.key === 'ArrowRight') next = (idx + 1) % tabs.length;
            else if (event.key === 'ArrowLeft') next = (idx - 1 + tabs.length) % tabs.length;
            else if (event.key === 'Home') next = 0;
            else if (event.key === 'End') next = tabs.length - 1;
            if (next === null) return;
            event.preventDefault();
            const key = tabs[next].getAttribute('data-workflow');
            if (key) {
                applyWorkflow(key);
                tabs[next].focus({ preventScroll: true });
            }
        });

        applyWorkflow(activeKey);

        if (typeof ResizeObserver === 'function') {
            const observer = new ResizeObserver(() => renderBeams());
            observer.observe(stage);
        } else {
            window.addEventListener('resize', renderBeams);
        }
    };

    const boot = () => {
        initHeroShowcaseTabs();
        initBentoGrid();
        initConnectedWorkspace();
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', boot);
    } else {
        boot();
    }
})();
