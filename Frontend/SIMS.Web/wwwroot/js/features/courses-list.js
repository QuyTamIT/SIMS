/* Page-only progressive enhancement. FacultyId remains the native submitted select. */
(() => {
    const page = document.querySelector('.courses-index');
    if (!page) return;
    let active;
    const close = (restoreFocus = false) => {
        if (!active) return;
        const current = active; active = null;
        if (current.native && current.panel.matches(':popover-open')) current.panel.hidePopover();
        current.panel.classList.remove('is-open'); current.panel.hidden = true;
        current.anchor.setAttribute('aria-expanded', 'false');
        current.onClose?.();
        if (restoreFocus) current.anchor.focus({ preventScroll: true });
    };
    const position = () => {
        if (!active) return;
        const { panel, anchor, end } = active;
        const rect = anchor.getBoundingClientRect(), viewport = window.visualViewport;
        const left = viewport?.offsetLeft ?? 0, top = viewport?.offsetTop ?? 0;
        const width = viewport?.width ?? innerWidth, height = viewport?.height ?? innerHeight;
        const clip = anchor.closest('.table-responsive')?.getBoundingClientRect();
        if (rect.bottom < top + 8 || rect.top > top + height - 8 || rect.right < left + 8 || rect.left > left + width - 8 ||
            (clip && (rect.right <= clip.left || rect.left >= clip.right))) { close(); return; }
        const below = top + height - rect.bottom - 16, above = rect.top - top - 16;
        const upwards = below < 160 && above > below;
        const panelWidth = Math.min(end ? 208 : rect.width, width - 16);
        panel.style.width = `${panelWidth}px`;
        panel.style.maxHeight = `${Math.max(40, Math.min(288, upwards ? above : below))}px`;
        panel.style.left = `${Math.max(left + 8, Math.min(end ? rect.right - panelWidth : rect.left, left + width - panelWidth - 8))}px`;
        panel.style.top = `${Math.max(top + 8, upwards ? rect.top - panel.offsetHeight - 8 : rect.bottom + 8)}px`;
    };
    const open = (panel, anchor, owner = anchor, onClose, end = false) => {
        if (active?.panel === panel) return true;
        close();
        const native = typeof panel.showPopover === 'function';
        if (!native && panel.parentElement !== document.body) document.body.append(panel);
        panel.hidden = false;
        active = { panel, anchor, owner, onClose, native, end };
        anchor.setAttribute('aria-expanded', 'true');
        if (native) panel.showPopover(); else panel.classList.add('is-open');
        position();
        return active?.panel === panel;
    };
    document.addEventListener('pointerdown', event => {
        if (active && !active.panel.contains(event.target) && !active.owner.contains(event.target)) close();
    });
    document.addEventListener('focusin', event => {
        if (active && !active.panel.contains(event.target) && !active.owner.contains(event.target)) close();
    });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && active) { event.preventDefault(); event.stopPropagation(); close(true); }
    }, true);
    let positionFrame;
    const schedulePosition = () => {
        if (active && positionFrame === undefined)
            positionFrame = requestAnimationFrame(() => { positionFrame = undefined; position(); });
    };
    window.addEventListener('scroll', event => {
        if (active && !active.panel.contains(event.target)) schedulePosition();
    }, true);
    window.addEventListener('resize', () => close());
    window.visualViewport?.addEventListener('resize', position);
    window.visualViewport?.addEventListener('scroll', schedulePosition);
    window.addEventListener('pagehide', () => close());

    page.querySelectorAll('[data-course-actions]').forEach(trigger => {
        const panel = document.getElementById(trigger.getAttribute('aria-controls'));
        trigger.addEventListener('click', event => {
            event.preventDefault();
            if (active?.panel === panel) close();
            else if (open(panel, trigger, trigger, null, true)) panel.querySelector('a')?.focus({ preventScroll: true });
        });
        panel.addEventListener('toggle', () => {
            if (active?.panel === panel && typeof panel.showPopover === 'function' && !panel.matches(':popover-open')) close();
        });
        panel.addEventListener('click', event => { if (event.target.closest('a')) close(); });
    });

    const picker = page.querySelector('[data-course-faculty]');
    const select = picker.querySelector('select');
    const control = picker.querySelector('.courses-faculty-control');
    const input = control.querySelector('input'), toggle = control.querySelector('button');
    const panel = picker.querySelector('.courses-faculty-popup');
    const list = panel.querySelector('[role="listbox"]'), status = panel.querySelector('[role="status"]');
    let options = [], index = 0, timer, controller, sequence = 0, loading = false;
    const readOptions = () => [...select.options].map(option => ({ value: option.value, label: option.textContent.trim() }));
    const syncLabel = () => {
        const selected = select.selectedOptions[0];
        input.value = select.value ? selected?.textContent.trim() ?? '' : '';
        input.title = input.value;
    };
    const cancelSearch = () => {
        clearTimeout(timer); controller?.abort(); sequence++; loading = false;
        input.removeAttribute('aria-busy'); list.removeAttribute('aria-busy');
    };
    const highlight = next => {
        index = Math.max(0, Math.min(next, options.length - 1));
        [...list.children].forEach((option, i) => option.classList.toggle('is-active', i === index));
        const current = list.children[index];
        if (current) { input.setAttribute('aria-activedescendant', current.id); current.scrollIntoView({ block: 'nearest' }); }
        else input.removeAttribute('aria-activedescendant');
    };
    const render = rows => {
        options = rows;
        list.replaceChildren(...rows.map((row, i) => {
            const option = document.createElement('div');
            option.id = `FacultyId-option-${i}`; option.className = 'courses-faculty-option';
            option.setAttribute('role', 'option'); option.setAttribute('aria-selected', String(row.value === select.value));
            option.textContent = row.label;
            option.addEventListener('pointerdown', event => event.preventDefault());
            option.addEventListener('click', () => choose(i));
            return option;
        }));
        index = Math.max(0, rows.findIndex(row => row.value === select.value));
    };
    const onClose = () => { cancelSearch(); syncLabel(); input.removeAttribute('aria-activedescendant'); };
    const show = () => {
        if (active?.panel !== panel) {
            render(readOptions()); status.textContent = 'Nhập mã hoặc tên để tìm giảng viên.';
            if (!open(panel, input, picker, onClose)) return false;
        }
        highlight(index);
        return true;
    };
    function choose(position) {
        const option = options[position];
        if (!option || loading) return;
        select.value = option.value;
        select.dispatchEvent(new Event('change', { bubbles: true }));
        close(); syncLabel(); input.focus({ preventScroll: true });
    }
    const search = async query => {
        const ticket = ++sequence;
        controller = new AbortController();
        const selected = select.value;
        const params = new URLSearchParams({ kind: 'faculty', query });
        if (selected) params.set('currentId', selected);
        try {
            const response = await fetch(picker.dataset.endpoint + '?' + params, { signal: controller.signal, redirect: 'error', headers: { Accept: 'application/json' } });
            if (!response.ok) throw new Error('reference');
            const rows = await response.json();
            if (ticket !== sequence) return;
            if (!Array.isArray(rows) || rows.some(row => typeof row.id !== 'string' || typeof row.label !== 'string')) throw new Error('reference');
            const current = readOptions().find(option => option.value === selected);
            const next = [{ value: '', label: 'Tất cả giảng viên' }, ...rows.map(row => ({ value: row.id, label: row.label + (row.available ? '' : ' (không khả dụng)') }))];
            if (current && !next.some(option => option.value === selected)) next.push(current);
            select.replaceChildren(...next.map(option => new Option(option.label, option.value)));
            select.value = selected;
            render(next);
            status.textContent = rows.length ? 'Chọn giảng viên phù hợp. Dùng phím mũi tên và Enter để chọn.' : 'Không có giảng viên phù hợp.';
            highlight(index);
        } catch (error) {
            if (ticket === sequence && error.name !== 'AbortError') { render(readOptions()); status.textContent = 'Không tải được giảng viên. Kiểm tra phiên đăng nhập hoặc nhập lại để thử.'; }
        } finally {
            if (ticket === sequence) { loading = false; input.removeAttribute('aria-busy'); list.removeAttribute('aria-busy'); }
        }
    };
    input.addEventListener('focus', show);
    input.addEventListener('click', show);
    input.addEventListener('input', () => {
        cancelSearch();
        if (!input.value.trim()) select.value = '';
        if (!show()) return;
        const query = input.value.trim();
        if (query.length > 128) { status.textContent = 'Từ khóa tối đa 128 ký tự.'; return; }
        loading = true; input.setAttribute('aria-busy', 'true'); list.setAttribute('aria-busy', 'true');
        status.textContent = 'Đang tìm giảng viên…';
        timer = setTimeout(() => search(query), 250);
    });
    input.addEventListener('keydown', event => {
        if (event.isComposing) return;
        if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault();
            const wasOpen = active?.panel === panel;
            if (!show()) return;
            if (wasOpen) highlight(index + (event.key === 'ArrowDown' ? 1 : -1));
        } else if (event.key === 'Enter' && active?.panel === panel) { event.preventDefault(); choose(index); }
        else if (event.key === 'Tab') close();
    });
    toggle.addEventListener('pointerdown', event => event.preventDefault());
    toggle.addEventListener('click', () => {
        if (active?.panel === panel) close();
        else { input.focus({ preventScroll: true }); show(); }
    });
    select.addEventListener('change', syncLabel);
    window.addEventListener('pageshow', syncLabel);
    syncLabel();
    picker.querySelector('label').htmlFor = input.id;
    select.hidden = true; control.hidden = false;
})();
