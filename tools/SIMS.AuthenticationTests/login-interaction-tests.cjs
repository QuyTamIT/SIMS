// Focused checks for the shared password toggle; no DOM dependency or network.
const vm = require('node:vm');
const fs = require('node:fs');
const assert = require('node:assert/strict');
const { test } = require('node:test');

function togglePage(rich = true) {
    const handlers = {}, windowHandlers = {}, attributes = { 'aria-controls': 'Password' };
    const input = { type: 'password' }, label = { textContent: 'Hiện' };
    let iconsPresent = rich, text = 'Hiện';
    const button = {
        getAttribute: key => attributes[key], setAttribute: (key, value) => { attributes[key] = value; },
        addEventListener: (key, action) => { handlers[key] = action; },
        querySelector: () => rich ? label : null,
        set textContent(value) { text = value; iconsPresent = false; }, get textContent() { return text; }
    };
    const document = {
        getElementById: () => input, querySelector: () => null,
        querySelectorAll: selector => selector === '[data-password-toggle]' ? [button] : []
    };
    vm.runInNewContext(fs.readFileSync('Frontend/SIMS.Web/wwwroot/js/site.js', 'utf8'), {
        document, window: { addEventListener: (key, action) => { windowHandlers[key] = action; } }
    });
    return { input, label, attributes, button, click: () => handlers.click(), restore: () => windowHandlers.pageshow(), icons: () => iconsPresent };
}
test('icon password toggle changes visibility, label and pressed state without removing SVG', () => {
    const app = togglePage(); app.click();
    assert.equal(app.input.type, 'text'); assert.equal(app.label.textContent, 'Ẩn');
    assert.equal(app.attributes['aria-pressed'], 'true'); assert(app.icons());
    app.click(); assert.equal(app.input.type, 'password'); assert.equal(app.label.textContent, 'Hiện');
});
test('pageshow restores masked password and preserves icon markup', () => {
    const app = togglePage(); app.click(); app.restore();
    assert.equal(app.input.type, 'password'); assert.equal(app.label.textContent, 'Hiện');
    assert.equal(app.attributes['aria-pressed'], 'false'); assert(app.icons());
});
test('existing plain-text toggles on support pages keep working', () => {
    const app = togglePage(false); app.click(); assert.equal(app.button.textContent, 'Ẩn');
    app.restore(); assert.equal(app.button.textContent, 'Hiện');
});
