/* Progressive feedback: server validation and POST/antiforgery remain authoritative. */
(() => {
    const region = document.querySelector('.sims-toast-region');
    const kinds = {
        success: ['Đã hoàn tất', 'check'], error: ['Chưa thể hoàn tất', 'attention'],
        warning: ['Cần kiểm tra', 'attention'], info: ['Thông tin', 'help']
    };
    const icon = name => {
        const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
        for (const [key, value] of Object.entries({ class: 'dashboard-icon', viewBox: '0 0 24 24', fill: 'none', stroke: 'currentColor', 'stroke-width': '2', 'stroke-linecap': 'round', 'stroke-linejoin': 'round', 'aria-hidden': 'true', focusable: 'false' })) svg.setAttribute(key, value);
        const use = document.createElementNS(svg.namespaceURI, 'use');
        use.setAttribute('href', '/images/lucide.svg#' + ({ attention: 'circle-alert', help: 'circle-question-mark', close: 'x' }[name] || name));
        svg.append(use); return svg;
    };
    const notify = (message, kind = 'info') => {
        if (!region || !message) return;
        const [title, symbol] = kinds[kind] || kinds.info;
        const toast = document.createElement('div'); toast.className = 'sims-toast sims-toast-' + (kinds[kind] ? kind : 'info');
        const badge = document.createElement('span'); badge.className = 'sims-toast-symbol'; badge.append(icon(symbol));
        const copy = document.createElement('div'); copy.className = 'sims-toast-copy';
        const heading = document.createElement('strong'); heading.textContent = title;
        const description = document.createElement('p'); description.textContent = message;
        copy.append(heading, description);
        const dismiss = document.createElement('button'); dismiss.type = 'button'; dismiss.className = 'btn btn-ghost sims-toast-close'; dismiss.setAttribute('aria-label', 'Đóng thông báo'); dismiss.append(icon('close'));
        // Keep feedback until dismissed; keyboard users have no timer to race.
        dismiss.addEventListener('click', () => {
            if (toast.contains(document.activeElement)) document.querySelector('main')?.focus({ preventScroll: true });
            toast.classList.add('sims-toast-leaving');
            const removeHandler = () => toast.remove();
            toast.addEventListener('animationend', removeHandler, { once: true });
            setTimeout(removeHandler, 250);
        });
        toast.append(badge, copy, dismiss);
        region.querySelector(kind === 'error' ? '[data-toast-urgent]' : '[data-toast-live]').append(toast);
    };
    document.querySelectorAll('[data-ui-toast]').forEach(source => {
        if (!region) return;
        notify(source.textContent.trim(), source.dataset.uiToast); source.hidden = true;
    });
    const errors = document.querySelector('.management-error-summary, [data-ui-errors].validation-summary-errors');
    if (errors) notify('Kiểm tra thông tin được đánh dấu trong biểu mẫu rồi gửi lại.', 'error');

    const dialog = document.getElementById('sims-confirm');
    if (!dialog || typeof dialog.showModal !== 'function') return;
    let pending;
    const accept = dialog.querySelector('[data-confirm-accept]');
    dialog.querySelector('[data-confirm-cancel]').addEventListener('click', () => dialog.close());
    dialog.addEventListener('keydown', event => {
        if (event.key === 'Escape') { event.preventDefault(); dialog.close(); return; }
        if (event.key !== 'Tab') return;
        const choices = [...dialog.querySelectorAll('button:not(:disabled), a[href], input:not(:disabled), [tabindex="0"]')];
        const first = choices[0], last = choices.at(-1);
        if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus(); }
        else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus(); }
    });
    dialog.addEventListener('close', () => { pending?.submitter?.focus({ preventScroll: true }); pending = null; });
    accept.addEventListener('click', () => {
        const current = pending;
        dialog.close();
        if (!current) return;
        // requestSubmit preserves constraint validation, the submitter and existing loading handlers.
        current.form.dataset.confirmed = 'true';
        try { current.form.requestSubmit(current.submitter); }
        finally { delete current.form.dataset.confirmed; }
    });
    document.addEventListener('submit', event => {
        const form = event.target;
        if (!form.matches('form[data-confirm]') || form.dataset.confirmed || event.defaultPrevented) return;
        if (!form.checkValidity() || (typeof window.jQuery?.fn?.valid === 'function' && !window.jQuery(form).valid())) return;
        event.preventDefault(); event.stopImmediatePropagation();
        pending = { form, submitter: event.submitter || form.querySelector('button[type="submit"]') };
        document.getElementById('sims-confirm-title').textContent = form.dataset.confirmTitle || 'Xác nhận thao tác';
        document.getElementById('sims-confirm-description').textContent = form.dataset.confirm;
        accept.textContent = pending.submitter?.textContent.trim() || 'Xác nhận';
        accept.className = 'btn ' + (form.dataset.confirmDanger === 'true' ? 'btn-danger' : 'btn-primary');
        dialog.showModal();
        dialog.querySelector('[data-confirm-cancel]').focus();
    }, true);
})();
