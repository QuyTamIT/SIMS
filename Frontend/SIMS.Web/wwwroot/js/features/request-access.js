/* Progressive enhancements for public /Account/RequestAccess form. Server validation stays authoritative. */
(() => {
    const switcher = document.querySelector('[data-role-switch]');
    const codeInput = document.getElementById('AcademicCode');
    const codeLabel = document.querySelector('[data-academic-code-label]');

    const roleMeta = {
        Student: { label: 'Mã sinh viên', placeholder: 'VD: SV2026001', index: '0' },
        Faculty: { label: 'Mã giảng viên', placeholder: 'VD: GV001', index: '1' }
    };

    const syncRoleUi = (role) => {
        const normalized = role === 'Faculty' ? 'Faculty' : 'Student';
        const meta = roleMeta[normalized];
        if (switcher) switcher.dataset.activeIndex = meta.index;
        switcher?.querySelectorAll('.req-role-option').forEach(option => {
            const input = option.querySelector('input[type="radio"]');
            option.dataset.checked = input?.checked ? 'true' : 'false';
        });
        if (codeLabel) codeLabel.textContent = meta.label;
        if (codeInput) codeInput.placeholder = meta.placeholder;
    };

    if (switcher) {
        const radios = [...switcher.querySelectorAll('input[type="radio"]')];
        const checked = radios.find(r => r.checked);
        syncRoleUi(checked?.value || 'Student');
        radios.forEach(radio => {
            radio.addEventListener('change', () => syncRoleUi(radio.value));
        });
    }

    const note = document.getElementById('Note');
    const counter = document.querySelector('[data-note-counter]');
    if (note && counter) {
        const updateCounter = () => {
            counter.textContent = `${note.value.length} / ${note.maxLength || 500}`;
        };
        note.addEventListener('input', updateCounter);
        updateCounter();
    }
})();
