(() => {
    document.querySelectorAll('.table-responsive').forEach(region => {
        const caption = region.querySelector('caption')?.textContent.trim();
        if (caption) region.setAttribute('aria-label', caption);
    });
    const summary = document.querySelector('[data-ui-errors].validation-summary-errors');
    summary?.focus();
    document.querySelectorAll('[data-password-toggle]').forEach(button => {
        button.addEventListener('click', () => {
            const input = document.getElementById(button.getAttribute('aria-controls'));
            const visible = input.type === 'password';
            input.type = visible ? 'text' : 'password';
            (button.querySelector('[data-password-toggle-label]') ?? button).textContent = visible ? 'Ẩn' : 'Hiện';
            button.setAttribute('aria-pressed', String(visible));
            button.setAttribute('aria-label', visible ? 'Ẩn mật khẩu' : 'Hiện mật khẩu');
        });
    });
    document.querySelectorAll('[data-ui-form]').forEach(form => form.addEventListener('submit', event => {
        if (!form.checkValidity()) return;
        if (typeof window.jQuery?.fn?.valid === 'function' && !window.jQuery(form).valid()) { event.preventDefault(); return; }
        if (form.dataset.submitting) { event.preventDefault(); return; }
        form.dataset.submitting = 'true'; form.setAttribute('aria-busy', 'true');
        const button = form.querySelector('[type="submit"]');
        if (button) { button.disabled = true; }
        const status = form.querySelector('.form-submit-status'); if (status) status.hidden = false;
    }));
    window.addEventListener('pageshow', () => {
        document.querySelectorAll('[data-ui-form]').forEach(form => {
            delete form.dataset.submitting; form.removeAttribute('aria-busy');
            const button = form.querySelector('[type="submit"]'); if (button) button.disabled = false;
            const status = form.querySelector('.form-submit-status'); if (status) status.hidden = true;
        });
        document.querySelectorAll('[data-password-toggle]').forEach(button => {
            document.getElementById(button.getAttribute('aria-controls')).type = 'password';
            (button.querySelector('[data-password-toggle-label]') ?? button).textContent = 'Hiện'; button.setAttribute('aria-pressed', 'false'); button.setAttribute('aria-label', 'Hiện mật khẩu');
        });
    });

    if (!window.__simsHeaderLanternInitialized && document.querySelector('.public-explore')) {
        const s = document.createElement('script');
        s.src = '/js/header-lantern.js';
        s.defer = true;
        document.head.appendChild(s);
    }
})();
