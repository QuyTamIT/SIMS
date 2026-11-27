// Mock-DOM interaction checks. These do not replace visual/keyboard testing in a browser.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync('Frontend/SIMS.Web/wwwroot/js/features/academics.js', 'utf8');
function harness(fetch) {
    const handlers = {};
    const select = { value: 'selected-id', options: [], replaceChildren(...rows) { this.options = rows; }, add(row) { this.options.push(row); } };
    const input = { value: '', addEventListener: (type, fn) => handlers[type] = fn };
    const button = { disabled: false, addEventListener: (type, fn) => handlers[type] = fn, click: () => handlers.click() };
    const status = { textContent: '' };
    const picker = { dataset: { kind: 'faculty', except: '' }, querySelector: selector => selector === 'select' ? select : selector.startsWith('input') ? input : selector.startsWith('[data-reference-find') ? button : status };
    const context = { document: { querySelectorAll: () => [picker] }, URLSearchParams, fetch, Option: class { constructor(text, value) { this.text = text; this.value = value; } } };
    vm.runInNewContext(source, context);
    return { handlers, select, input, button, status };
}
(async () => {
    {
        let url;
        const h = harness(async (request, options) => { url = request; assert.equal(options.redirect, 'error'); return { ok: true, json: async () => [{ id: 'selected-id', label: '<script>fixture</script>', available: true }] }; });
        h.input.value = 'Code & Name'; await h.handlers.click();
        assert.equal(new URL('https://localhost' + url).searchParams.get('query'), 'Code & Name');
        assert.equal(h.select.options[1].text, '<script>fixture</script>');
        assert.equal(h.select.value, 'selected-id'); assert.equal(h.button.disabled, false);
    }
    {
        const h = harness(async () => ({ ok: false })); await h.handlers.click();
        assert.equal(h.select.value, 'selected-id'); assert.equal(h.button.disabled, false);
        assert.match(h.status.textContent, /Không tải/);
    }
    {
        let called = false; const h = harness(async () => { called = true; }); h.input.value = 'x'.repeat(129);
        await h.handlers.click(); assert.equal(called, false); assert.equal(h.button.disabled, false); assert.match(h.status.textContent, /128/);
    }
    console.log('PASS: 3 reference picker interaction checks (mock DOM; no browser verification).');
})().catch(error => { console.error(error); process.exitCode = 1; });
