(() => {
    const root = document.documentElement;
    const storageKey = 'sims.appearance';
    const legacyKey = 'sims.student.appearance';
    const modes = ['light', 'dark', 'system'];
    const systemTheme = window.matchMedia('(prefers-color-scheme: dark)');
    const readMode = (fallback = 'system') => {
        try {
            const value = localStorage.getItem(storageKey);
            if (modes.includes(value)) {
                try { localStorage.removeItem(legacyKey); } catch { /* Reading preferences still works. */ }
                return value;
            }
            const legacy = localStorage.getItem(legacyKey);
            if (!modes.includes(legacy)) return 'system';
            // Migrate once so a stale Student-only choice cannot return later.
            try {
                localStorage.setItem(storageKey, legacy);
                localStorage.removeItem(legacyKey);
            } catch { /* Keep the legacy choice even when storage is read-only. */ }
            return legacy;
        } catch { return fallback; }
    };
    let mode = readMode();
    let saved = true;
    const applyTheme = () => {
        const theme = mode === 'system' ? (systemTheme.matches ? 'dark' : 'light') : mode;
        root.dataset.theme = theme;
        root.dataset.appearance = mode;
        document.querySelector('meta[name="theme-color"]')?.setAttribute('content', theme === 'dark' ? '#101713' : '#e9ebe9');
        document.querySelectorAll('input[data-appearance]').forEach(input => { input.checked = input.value === mode; });
        document.querySelectorAll('select[data-appearance]').forEach(select => { select.value = mode; });
    };
    // Loaded synchronously in the head to apply the preference before first paint.
    applyTheme();
    systemTheme.addEventListener('change', () => { if (mode === 'system') applyTheme(); });
    window.addEventListener('storage', event => {
        if (event.key === storageKey || event.key === legacyKey || event.key === null) { mode = readMode(); saved = true; applyTheme(); }
    });
    window.addEventListener('pageshow', () => { if (saved) mode = readMode(mode); applyTheme(); });
    // Delegation handles radios and the compact public select, even if loaded late.
    document.addEventListener('change', event => {
        const control = event.target;
        if (!control.matches('input[data-appearance]') && !control.matches('select[data-appearance]')) return;
        if (control.tagName === 'INPUT' && !control.checked) return;
        if (!modes.includes(control.value)) return;
        mode = control.value;
        try { localStorage.setItem(storageKey, mode); saved = true; }
        catch { saved = false; /* Preserve this page's choice, including BFCache restores. */ }
        applyTheme();
    });
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', applyTheme, { once: true });
    else applyTheme();
})();
