const { test } = require('node:test');
const assert = require('node:assert/strict');
const vm = require('node:vm');
const fs = require('node:fs');
const source = fs.readFileSync('Frontend/SIMS.Web/wwwroot/js/feedback.js', 'utf8');

function fixture(script = source) {
    const handlers = {}, dialogHandlers = {};
    const document = {
        activeElement: null,
        querySelector: () => null,
        querySelectorAll: () => [],
        getElementById: id => id === 'sims-confirm' ? dialog : id.includes('title') ? title : description,
        addEventListener: (name, callback) => { handlers[name] = callback; }
    };
    const control = () => ({ textContent: 'Save', className: '', listeners: {}, focus() { document.activeElement = this; }, addEventListener(name, callback) { this.listeners[name] = callback; } });
    const cancel = control(), accept = control(), submitter = control();
    const title = {}, description = {};
    const dialog = {
        open: false,
        showModal() { this.open = true; },
        close() { this.open = false; dialogHandlers.close?.(); },
        querySelector: selector => selector.includes('cancel') ? cancel : accept,
        querySelectorAll: () => [cancel, accept],
        addEventListener: (name, callback) => { dialogHandlers[name] = callback; }
    };
    const form = {
        dataset: { confirm: 'Review before saving', confirmTitle: 'Confirm', confirmDanger: 'true' },
        requests: 0,
        matches: () => true,
        checkValidity: () => true,
        requestSubmit(button) { assert.equal(button, submitter); this.requests++; handlers.submit(event()); }
    };
    const event = () => ({ target: form, submitter, defaultPrevented: false, preventDefault() { this.defaultPrevented = true; }, stopImmediatePropagation() {} });
    vm.runInNewContext(script, { document, window: {} });
    return { document, dialog, cancel, accept, submitter, form, title, description, submit: () => { const e = event(); handlers.submit(e); return e; }, key: key => { const e = { key, preventDefault() { this.prevented = true; } }; dialogHandlers.keydown?.(e); return e; } };
}

test('critical submission waits for explicit confirmation, then submits once', () => {
    const f = fixture();
    assert.equal(f.submit().defaultPrevented, true);
    assert.equal(f.form.requests, 0);
    assert.equal(f.dialog.open, true);
    assert.equal(f.document.activeElement, f.cancel);
    assert.equal(f.title.textContent, 'Confirm');
    f.accept.listeners.click();
    assert.equal(f.form.requests, 1);
    assert.equal(f.form.dataset.confirmed, undefined);
    assert.equal(f.dialog.open, false);
});

test('Escape cancels without submitting and restores the trigger; Tab remains inside', () => {
    const f = fixture(); f.submit();
    f.accept.focus(); assert.equal(f.key('Tab').prevented, true);
    assert.equal(f.document.activeElement, f.cancel);
    f.key('Escape');
    assert.equal(f.dialog.open, false);
    assert.equal(f.form.requests, 0);
    assert.equal(f.document.activeElement, f.submitter);
});

test('invalid forms never open a confirmation', () => {
    const f = fixture(); f.form.checkValidity = () => false;
    f.submit(); assert.equal(f.dialog.open, false); assert.equal(f.form.requests, 0);
});

test('guard mutation is detected by the cancel contract', () => {
    const mutant = source.replace('if (!current) return;', 'if (current) return;');
    assert.notEqual(mutant, source);
    const f = fixture(mutant); f.submit(); f.accept.listeners.click();
    assert.equal(f.form.requests, 0, 'The mutant fails the submit-on-confirm contract above.');
});
