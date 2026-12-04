(() => {
    const group = document.querySelector('[data-quick-login]');
    if (!group) return;

    const email = document.getElementById('Email');
    const password = document.getElementById('Password');
    const visibility = password.form.querySelector('[data-password-toggle]');
    const choices = [...group.querySelectorAll('input[type="radio"]')];

    function fill(choice) {
        if (password.type !== 'password') visibility.click();
        email.value = choice.dataset.email;
        password.value = choice.dataset.password;
        for (const field of [email, password]) {
            field.dispatchEvent(new Event('input', { bubbles: true }));
            field.dispatchEvent(new Event('change', { bubbles: true }));
        }
    }

    function clearStaleSelection() {
        const selected = choices.find(choice => choice.checked);
        if (selected && (email.value !== selected.dataset.email || password.value !== selected.dataset.password)) {
            selected.checked = false;
        }
    }

    // A radio click also fires on keyboard selection and when reselecting a revealed password.
    for (const choice of choices) choice.addEventListener('click', () => fill(choice));
    for (const field of [email, password]) {
        field.addEventListener('input', clearStaleSelection);
        field.addEventListener('change', clearStaleSelection);
    }
    window.addEventListener('pageshow', clearStaleSelection);
    group.hidden = false;
})();
