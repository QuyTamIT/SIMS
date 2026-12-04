/* Progressive helpers for Admin Accounts request review (quick rejection presets). */
(() => {
    const reasonBox = document.getElementById('RejectReason');
    if (!reasonBox) return;

    document.querySelectorAll('[data-reason-preset]').forEach(btn => {
        btn.addEventListener('click', () => {
            reasonBox.value = btn.dataset.reasonPreset || '';
            reasonBox.focus();
            reasonBox.dispatchEvent(new Event('input', { bubbles: true }));
        });
    });
})();
