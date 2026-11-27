// Small interaction regression tests; this mock is not a browser/visual accessibility audit.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync('Frontend/SIMS.Web/wwwroot/js/features/management.js', 'utf8');
function harness(disabled = false, valid = true) {
    const handlers = {};
    const button = { disabled, textContent: 'Xác nhận', dataset: {} };
    const form = {
        dataset: {}, checkValidity: () => valid,
        querySelector: () => button,
        addEventListener: (event, handler) => handlers[event] = handler,
        setAttribute: () => {}, removeAttribute: () => {}
    };
    const context = {
        document: { querySelector: () => null, getElementById: () => null, querySelectorAll: () => [form] },
        window: { addEventListener: (event, handler) => handlers[event] = handler }
    };
    vm.runInNewContext(source, context);
    return { handlers, button, form };
}
{
    const h = harness(true);
    h.handlers.pageshow();
    assert.equal(h.button.disabled, true, 'A page show must preserve a disabled assignment-conflict confirmation.');
}
{
    const h = harness();
    h.handlers.submit({ preventDefault: () => assert.fail('First valid submit blocked') });
    assert.equal(h.button.disabled, true);
    let prevented = false;
    h.handlers.submit({ preventDefault: () => prevented = true });
    assert.equal(prevented, true, 'Repeated submit must be blocked.');
    h.handlers.pageshow();
    assert.equal(h.button.disabled, false);
    assert.equal(h.button.textContent, 'Xác nhận');
    assert.equal(h.form.dataset.saving, undefined);
}
{
    const h = harness(false, false);
    h.handlers.submit({ preventDefault: () => {} });
    assert.equal(h.button.disabled, false, 'Invalid input must not leave form in saving state.');
}
console.log('PASS: 3 management form interaction checks (mock DOM; no browser verification).');
