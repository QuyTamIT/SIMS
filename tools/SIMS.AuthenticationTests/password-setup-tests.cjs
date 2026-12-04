// Interaction contract only; not a real browser/viewport test.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync('Frontend/SIMS.Web/wwwroot/js/features/password-setup.js', 'utf8');
function run(hash, linkValue, fields = {}) {
    const id = { value: fields.id || '' }, token = { value: fields.token || '' }, link = linkValue === undefined ? null : { value: linkValue };
    const replaced = [], form = { hidden: true }, missing = { hidden: false };
    const location = { hash, pathname: '/Account/SetPassword', origin: 'https://localhost' }, events = {};
    vm.runInNewContext(source, {
        document: { querySelector: selector => selector.includes('UserId') ? id : selector.includes('Token') ? token : selector === '[data-password-setup-form]' ? form : selector === '[data-setup-missing]' ? missing : selector === '[data-setup-link]' ? link : null },
        location, window: { addEventListener: (type, callback) => events[type] = callback },
        history: { replaceState: (...args) => replaced.push(args) }, URLSearchParams, URL
    });
    return { id, token, link, replaced, form, missing, navigate: hash => { location.hash = hash; events.hashchange?.(); } };
}
const populated = run('#userId=fixture%2Bid&token=private-token');
assert.equal(populated.id.value, 'fixture+id');
assert.equal(populated.token.value, 'private-token');
assert.equal(populated.replaced[0][2], '/Account/SetPassword');
assert.equal(run('').token.value, '');
assert.equal(run('', '/Account/SetPassword#userId=x&token=y').link.value, 'https://localhost/Account/SetPassword#userId=x&token=y');
assert.equal(run('', 'https://example.invalid/poisoned').link.value, 'https://example.invalid/poisoned');
assert.equal(populated.form.hidden, false);
assert.equal(populated.missing.hidden, true);
assert.equal(run('').form.hidden, true);
assert.equal(run('').missing.hidden, false);
const duplicate = run('#userId=first&userId=second&token=private-token');
assert.equal(duplicate.form.hidden, true);
assert.equal(duplicate.token.value, '');
assert.equal(duplicate.replaced.length, 1);
assert.equal(run('#userId=x&token=' + 'x'.repeat(4097)).form.hidden, true);
const changed = run(''); changed.navigate('#userId=recipient&token=reissued-link');
assert.equal(changed.form.hidden, false);
assert.equal(changed.token.value, 'reissued-link');
assert.equal(run('', undefined, { id: 'recipient', token: 'postback-token' }).form.hidden, false);
for (const [feature, route, form, note] of [
    ['password-setup', 'SetPassword', 'password-setup-form', 'setup-missing'],
    ['password-reset', 'ResetPassword', 'reset-password-form', 'reset-missing']
]) {
    const elements = {
        'input[name="UserId"]': { value: '' }, 'input[name="Token"]': { value: '' },
        [`[data-${form}]`]: { hidden: true }, [`[data-${note}]`]: { hidden: false },
        '[data-password-entry]': { hidden: true, removeAttribute() { this.hidden = false; } },
        '[data-password-complete]': { hidden: false, setAttribute() { this.hidden = true; } }
    };
    let onHash;
    const location = { pathname: '/Account/' + route, hash: '' };
    vm.runInNewContext(fs.readFileSync(`Frontend/SIMS.Web/wwwroot/js/features/${feature}.js`, 'utf8'), {
        location, document: { querySelector: selector => elements[selector] },
        window: { addEventListener: (_, callback) => onHash = callback },
        history: { replaceState: (_, __, url) => { assert.equal(url, location.pathname); location.hash = ''; } }, URLSearchParams
    });
    assert.equal(elements['[data-password-entry]'].hidden, true);
    location.hash = '#userId=fixture&token=another-link';
    onHash();
    assert.equal(elements['[data-password-entry]'].hidden, false);
    assert.equal(elements['[data-password-complete]'].hidden, true);
    assert.equal(elements[`[data-${form}]`].hidden, false);
    assert.equal(location.hash, '');
}
console.log('PASS: 11 password link interactions including same-tab navigation from both success screens (mock DOM).');
