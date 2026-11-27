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
        document: { querySelector: selector => selector.includes('UserId') ? id : selector.includes('Token') ? token : selector === '[data-password-setup-form]' ? form : selector === '[data-setup-missing]' ? missing : link },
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
console.log('PASS: 9 password setup interactions including same-page link changes and postback state (mock DOM).');
