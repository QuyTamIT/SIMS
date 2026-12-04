/* Progressive helpers for Admin Accounts request review, email diagnostics toggle, and fallback link copy. */
(() => {
    const reasonBox = document.getElementById('RejectReason');
    if (reasonBox) {
        document.querySelectorAll('[data-reason-preset]').forEach(btn => {
            btn.addEventListener('click', () => {
                reasonBox.value = btn.dataset.reasonPreset || '';
                reasonBox.focus();
                reasonBox.dispatchEvent(new Event('input', { bubbles: true }));
            });
        });
    }

    document.querySelectorAll('[data-email-log-toggle]').forEach(btn => {
        const panelId = btn.getAttribute('aria-controls');
        const panel = panelId ? document.getElementById(panelId) : null;
        if (!panel) return;
        btn.addEventListener('click', () => {
            const open = btn.getAttribute('aria-expanded') !== 'true';
            btn.setAttribute('aria-expanded', String(open));
            panel.classList.toggle('is-open', open);
        });
    });

    const copyBtn = document.querySelector('[data-copy-setup-link]');
    const linkEl = document.querySelector('[data-setup-link]');
    const copyStatus = document.querySelector('[data-copy-setup-status]');
    if (copyBtn && linkEl) {
        copyBtn.addEventListener('click', async () => {
            const value = linkEl.value || linkEl.textContent || '';
            if (!value) return;
            try {
                if (navigator.clipboard && navigator.clipboard.writeText) {
                    await navigator.clipboard.writeText(value);
                } else {
                    linkEl.select();
                    document.execCommand('copy');
                }
                if (copyStatus) copyStatus.textContent = 'Đã sao chép liên kết kích hoạt.';
            } catch {
                if (copyStatus) copyStatus.textContent = 'Không thể tự động sao chép; hãy chọn và sao chép thủ công.';
            }
        });
    }
})();
