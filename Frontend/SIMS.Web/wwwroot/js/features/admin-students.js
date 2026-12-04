(() => {
    const module = document.querySelector('.admin-students');
    if (!module) return;

    module.querySelectorAll('.as-date-input input[type=date]').forEach(input => {
        const display = document.createElement('span');
        display.className = 'as-date-display';
        display.setAttribute('aria-hidden', 'true');
        input.after(display);

        function update() {
            const [year, month, day] = input.value.split('-');
            display.textContent = day ? [day, month, year].join('/') : '';
        }

        input.addEventListener('input', update);
        input.addEventListener('change', update);
        window.addEventListener('pageshow', update);
        update();
    });

    const lookup = module.querySelector('[data-existing-account]');
    const provision = module.querySelector('[data-provision-toggle]');
    if (lookup && provision) {
        function updateAccountChoice() {
            lookup.hidden = provision.checked;
            lookup.querySelectorAll('input, button').forEach(control => {
                control.disabled = provision.checked;
            });
        }

        provision.addEventListener('change', updateAccountChoice);
        updateAccountChoice();
    }

    const filters = module.querySelector('form.as-filters');
    if (filters) {
        const submit = filters.querySelector('button[type=submit]');
        const label = submit.textContent;
        filters.addEventListener('submit', () => {
            filters.setAttribute('aria-busy', 'true');
            submit.textContent = 'Đang lọc…';
            submit.disabled = true;
        });
        window.addEventListener('pageshow', () => {
            filters.removeAttribute('aria-busy');
            submit.textContent = label;
            submit.disabled = false;
        });
    }
})();
