(() => {
    document.querySelector('.management-error-summary')?.focus();
    const birth = document.getElementById('DateOfBirth');
    const enrollment = document.getElementById('EnrollmentDate');
    if (birth && enrollment) {
        const today = new Date();
        birth.max = `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}-${String(today.getDate()).padStart(2, '0')}`;
        const dates = () => { if (birth.value) enrollment.min = birth.value; else enrollment.removeAttribute('min'); };
        birth.addEventListener('change', dates); dates();
    }
    const find = document.getElementById('account-find');
    if (find) {
        let request;
        document.getElementById('account-search').addEventListener('keydown', event => {
            if (event.key === 'Enter') { event.preventDefault(); find.click(); }
        });
        find.addEventListener('click', async () => {
            const input = document.getElementById('account-search');
            const status = document.getElementById('account-status');
            const results = document.getElementById('account-results');
            results.replaceChildren();
            const query = input.value.trim();
            if (query.length < 3 || query.length > 128) { status.textContent = 'Nhập từ 3 đến 128 ký tự.'; return; }
            request?.abort(); request = new AbortController(); find.disabled = true;
            status.textContent = 'Đang tìm tài khoản…';
            try {
                const response = await fetch((find.dataset.accountEndpoint || '/Admin/Students/Accounts') + '?' + new URLSearchParams({ query }), { signal: request.signal, redirect: 'error', headers: { Accept: 'application/json' } });
                if (!response.ok) throw new Error('lookup');
                const accounts = await response.json();
                status.textContent = accounts.length ? `${accounts.length} kết quả. Chọn tài khoản để liên kết.` : 'Không có tài khoản phù hợp.';
                accounts.forEach(account => {
                    const button = document.createElement('button'); button.type = 'button';
                    button.className = 'btn btn-outline-secondary management-account-result';
                    button.textContent = `${account.name} · ${account.email || 'Chưa có email'}`;
                    button.addEventListener('click', () => { document.getElementById('UserId').value = account.id; status.textContent = 'Đã chọn ' + account.name + '. Liên kết chỉ có hiệu lực khi lưu hồ sơ.'; });
                    results.append(button);
                });
            } catch (error) { if (error.name !== 'AbortError') status.textContent = 'Không tìm được tài khoản. Hãy kiểm tra phiên đăng nhập hoặc thử lại.'; }
            finally { find.disabled = false; }
        });
    }
    document.querySelectorAll('[data-student-form], [data-management-form]').forEach(form => form.addEventListener('submit', event => {
        if (!form.checkValidity()) return;
        if (typeof window.jQuery?.fn?.valid === 'function' && !window.jQuery(form).valid()) { event.preventDefault(); return; }
        if (form.dataset.saving) { event.preventDefault(); return; }
        form.dataset.saving = 'true'; form.setAttribute('aria-busy', 'true');
        const submit = event.submitter || form.querySelector('button[type="submit"], button:not([type])');
        if (!submit) return;
        submit.disabled = true;
        submit.dataset.label = submit.textContent; submit.textContent = 'Đang xử lý…';
    }));
    window.addEventListener('pageshow', () => document.querySelectorAll('[data-student-form], [data-management-form]').forEach(form => {
        delete form.dataset.saving; form.removeAttribute('aria-busy');
        const submit = form.querySelector('button[data-label]');
        // Only undo our own saving state; keep server-rendered conflict buttons disabled.
        if (submit?.dataset.label !== undefined) {
            submit.disabled = false; submit.textContent = submit.dataset.label; delete submit.dataset.label;
        }
    }));
})();
