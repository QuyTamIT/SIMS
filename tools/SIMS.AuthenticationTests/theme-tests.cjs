// Focused theme behavior checks. Run: node tools/SIMS.AuthenticationTests/theme-tests.cjs
const { readFileSync } = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const { test } = require('node:test');
const source = readFileSync('Frontend/SIMS.Web/wwwroot/js/theme.js', 'utf8');

function page({ saved, legacy, dark = false, writeBlocked = false, ready = 'loading' } = {}) {
    const events = {};
    const stored = new Map(Object.entries({ 'sims.appearance': saved, 'sims.student.appearance': legacy }).filter(([, value]) => value !== undefined));
    const controls = ['light', 'dark', 'system'].map(value => ({ tagName: 'INPUT', value, checked: false, matches: selector => selector === 'input[data-appearance]' }));
    const select = { tagName: 'SELECT', value: 'system', matches: selector => selector === 'select[data-appearance]' };
    const all = [...controls, select];
    const listen = (target, name, fn) => (events[target + name] ??= []).push(fn);
    const fire = (target, name, event = {}) => (events[target + name] || []).forEach(fn => fn(event));
    const media = { matches: dark, addEventListener: (name, fn) => listen('media', name, fn) };
    const document = {
        readyState: ready, documentElement: { dataset: {} }, querySelector: () => null,
        querySelectorAll: selector => selector === 'input[data-appearance]' ? controls : selector === 'select[data-appearance]' ? [select] : all,
        addEventListener: (name, fn) => listen('document', name, fn)
    };
    controls.forEach(input => { input.addEventListener = (name, fn) => listen(input.value, name, fn); });
    const localStorage = {
        getItem: key => stored.get(key) ?? null,
        setItem: (key, value) => { if (writeBlocked) throw Error('QuotaExceededError'); stored.set(key, value); },
        removeItem: key => stored.delete(key)
    };
    vm.runInNewContext(source, { document, localStorage, window: { matchMedia: () => media, addEventListener: (name, fn) => listen('window', name, fn) } });
    if (ready === 'loading') fire('document', 'DOMContentLoaded');
    return {
        root: document.documentElement.dataset, stored, controls, select,
        change(value, kind = 'radio') {
            const control = kind === 'select' ? select : controls.find(input => input.value === value);
            if (kind === 'radio') controls.forEach(input => { input.checked = input === control; });
            control.value = value;
            fire(control.value, 'change', { target: control });
            fire('document', 'change', { target: control });
        },
        os(value) { media.matches = value === 'dark'; fire('media', 'change'); },
        restore() { fire('window', 'pageshow'); },
        storage(value) { if (value === null) stored.clear(); else stored.set('sims.appearance', value); fire('window', 'storage', { key: 'sims.appearance' }); }
    };
}

test('manual Light and Dark override OS and persist for the next page', () => {
    const app = page({ dark: true });
    app.change('light'); app.os('light'); app.os('dark');
    assert.equal(app.root.theme, 'light');
    assert.equal(page({ saved: app.stored.get('sims.appearance'), dark: true }).root.theme, 'light');
    app.change('dark'); app.os('light'); assert.equal(app.root.theme, 'dark');
});
test('System follows live OS changes', () => {
    const app = page({ saved: 'system' }); app.os('dark'); assert.equal(app.root.theme, 'dark');
    app.os('light'); assert.equal(app.root.theme, 'light');
});
test('header select updates all radio groups and saved preference', () => {
    const app = page({ dark: true }); app.change('light', 'select');
    assert.equal(app.root.theme, 'light'); assert.equal(app.stored.get('sims.appearance'), 'light');
    assert.equal(app.controls.find(input => input.checked).value, 'light');
});
test('radio controls keep header select in sync', () => {
    const app = page(); app.change('dark'); assert.equal(app.select.value, 'dark');
});
test('legacy preference migrates once; clearing the new preference cannot resurrect old Dark', () => {
    const app = page({ legacy: 'dark' });
    assert.equal(app.root.theme, 'dark'); assert.equal(app.stored.get('sims.appearance'), 'dark');
    assert.equal(app.stored.has('sims.student.appearance'), false);
    app.storage(null); assert.equal(app.root.appearance, 'system');
});
test('cross-tab updates and clearing storage synchronize controls', () => {
    const app = page(); app.storage('dark'); assert.equal(app.root.theme, 'dark');
    assert.equal(app.select.value, 'dark'); app.storage(null); assert.equal(app.root.appearance, 'system');
});
test('the global preference wins over stale Student-only storage', () => {
    const app = page({ saved: 'light', legacy: 'dark', dark: true });
    assert.equal(app.root.theme, 'light'); assert.equal(app.stored.has('sims.student.appearance'), false);
});
test('blocked writes retain the manual choice after pageshow', () => {
    const app = page({ dark: true, writeBlocked: true }); app.change('light'); app.restore();
    assert.equal(app.root.theme, 'light');
});
test('controls work when the script is initialized after DOMContentLoaded', () => {
    const app = page({ ready: 'complete', dark: true }); app.change('light', 'select');
    assert.equal(app.root.theme, 'light');
});
