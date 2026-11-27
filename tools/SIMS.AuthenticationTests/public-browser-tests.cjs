// Real Chrome, isolated profile, anonymous GET-only requests. No live login or SQL write tests.
const fs = require('node:fs');
const path = require('node:path');
const net = require('node:net');
const { spawn } = require('node:child_process');
const assert = require('node:assert/strict');
const root = process.cwd();
const output = path.join(root, '.artifacts/public-ui/browser');
const chromePath = 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const dll = path.join(root, '.artifacts/public-ui/bin/SIMS.Web/debug/SIMS.Web.dll');
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
async function freePort() {
    const server = net.createServer();
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    const port = server.address().port; await new Promise(resolve => server.close(resolve)); return port;
}
async function until(action, timeout = 20000) {
    const start = Date.now();
    while (Date.now() - start < timeout) { try { const value = await action(); if (value) return value; } catch { /* readiness only */ } await sleep(100); }
    throw new Error('Local readiness timeout');
}
class Cdp {
    constructor(url) {
        this.socket = new WebSocket(url); this.next = 0; this.pending = new Map(); this.listeners = new Map();
        this.ready = new Promise((resolve, reject) => { this.socket.addEventListener('open', resolve, { once: true }); this.socket.addEventListener('error', reject, { once: true }); });
        this.socket.addEventListener('message', ({ data }) => {
            const message = JSON.parse(data);
            if (message.id) { const item = this.pending.get(message.id); if (!item) return; clearTimeout(item.timer); this.pending.delete(message.id); message.error ? item.reject(new Error('CDP ' + item.method + ': ' + message.error.code)) : item.resolve(message.result); }
            else for (const listener of this.listeners.get(message.method) || []) listener(message.params);
        });
    }
    on(name, listener) { const listeners = this.listeners.get(name) || []; listeners.push(listener); this.listeners.set(name, listeners); }
    async call(method, params = {}) {
        await this.ready; const id = ++this.next;
        return new Promise((resolve, reject) => { const timer = setTimeout(() => { this.pending.delete(id); reject(new Error('CDP timeout: ' + method)); }, 15000); this.pending.set(id, { resolve, reject, timer, method }); this.socket.send(JSON.stringify({ id, method, params })); });
    }
    async evaluate(expression) {
        const result = await this.call('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
        if (result.exceptionDetails) throw new Error('Browser evaluation failed'); return result.result.value;
    }
}
(async () => {
    fs.mkdirSync(output, { recursive: true });
    assert(fs.existsSync(dll) && fs.existsSync(chromePath), 'Build Web and install Chrome before this check.');
    const port = await freePort(), debugPort = await freePort(), base = `http://127.0.0.1:${port}`;
    const profile = path.join(output, 'profile-' + Date.now());
    const app = spawn('dotnet', [dll, '--urls', base], { cwd: path.join(root, 'Frontend/SIMS.Web'), windowsHide: true, stdio: 'ignore', env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Development', DOTNET_USE_POLLING_FILE_WATCHER: '1', Logging__LogLevel__Default: 'None' } });
    let browser, cdp; const checks = [], errors = [], blocked = [];
    function check(name, condition) { checks.push({ name, passed: Boolean(condition) }); }
    try {
        await until(async () => (await fetch(base)).status === 200);
        browser = spawn(chromePath, ['--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check', '--disable-background-networking', '--disable-component-update', '--disable-sync', '--disable-extensions', `--user-data-dir=${profile}`, '--remote-debugging-address=127.0.0.1', `--remote-debugging-port=${debugPort}`, 'about:blank'], { windowsHide: true, stdio: 'ignore' });
        const targets = await until(async () => { const targets = await (await fetch(`http://127.0.0.1:${debugPort}/json/list`)).json(); return targets.some(t => t.type === 'page') && targets; });
        cdp = new Cdp(targets.find(t => t.type === 'page').webSocketDebuggerUrl);
        await cdp.call('Page.enable'); await cdp.call('Runtime.enable'); await cdp.call('Log.enable'); await cdp.call('Network.enable');
        cdp.on('Runtime.exceptionThrown', () => errors.push({ type: 'javascript-exception' }));
        cdp.on('Log.entryAdded', ({ entry }) => { if (entry.level === 'error') errors.push({ type: entry.source, text: entry.text.slice(0, 350) }); });
        cdp.on('Network.responseReceived', ({ response }) => { if (response.status >= 400) errors.push({ type: 'http', status: response.status, pathname: new URL(response.url).pathname }); });
        cdp.on('Fetch.requestPaused', event => {
            const url = new URL(event.request.url);
            const allowed = url.origin === base && event.request.method === 'GET';
            if (!allowed) blocked.push({ method: event.request.method, origin: url.origin });
            cdp.call(allowed ? 'Fetch.continueRequest' : 'Fetch.failRequest', allowed ? { requestId: event.requestId } : { requestId: event.requestId, errorReason: 'BlockedByClient' }).catch(() => {});
        });
        await cdp.call('Fetch.enable', { patterns: [{ urlPattern: '*', requestStage: 'Request' }] });
        async function navigate(route) {
            await cdp.call('Page.navigate', { url: base + route });
            await until(() => cdp.evaluate(`document.readyState === 'complete' && location.pathname === ${JSON.stringify(route.split('#')[0])}`));
            await cdp.evaluate('document.fonts.ready.then(() => document.getAnimations().forEach(animation => animation.finish()))');
        }
        const routes = [['home', '/'], ['login', '/Account/Login'], ['forgot', '/Account/ForgotPassword'], ['access', '/Account/RequestAccess'], ['activation', '/Account/Activation'], ['setup', '/Account/SetPassword']];
        for (const width of [320, 768, 1024, 1440]) {
            await cdp.call('Emulation.setDeviceMetricsOverride', { width, height: 900, deviceScaleFactor: 1, mobile: false });
            for (const [name, route] of routes) {
                await navigate(route);
                const state = await cdp.evaluate(`({ width: innerWidth, scrollWidth: document.documentElement.scrollWidth, h1: document.querySelectorAll('h1').length, main: document.querySelectorAll('main').length, height: document.documentElement.scrollHeight, invalidImages: [...document.images].filter(i => !i.complete || !i.naturalWidth).length })`);
                check(`${name} ${width}px: landmarks, images and horizontal overflow`, state.scrollWidth <= state.width + 1 && state.h1 === 1 && state.main === 1 && state.invalidImages === 0);
                const shot = await cdp.call('Page.captureScreenshot', { format: 'png', captureBeyondViewport: true, clip: { x: 0, y: 0, width, height: Math.min(state.height, 6500), scale: 1 } });
                fs.writeFileSync(path.join(output, `${name}-${width}.png`), Buffer.from(shot.data, 'base64'));
            }
        }
        await navigate('/Account/Login');
        await cdp.call('Page.bringToFront');
        await cdp.call('Emulation.setFocusEmulationEnabled', { enabled: true });
        await cdp.call('Input.dispatchKeyEvent', { type: 'keyDown', key: 'Tab', code: 'Tab', windowsVirtualKeyCode: 9 });
        await cdp.call('Input.dispatchKeyEvent', { type: 'keyUp', key: 'Tab', code: 'Tab', windowsVirtualKeyCode: 9 });
        await cdp.evaluate('new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))');
        const focus = await cdp.evaluate(`({ skip: document.activeElement.classList.contains('dashboard-skip'), focused: document.activeElement.matches(':focus'), documentFocused: document.hasFocus(), cssTop: getComputedStyle(document.activeElement).top, tag: document.activeElement.tagName, target: document.activeElement.getAttribute('href'), top: document.activeElement.getBoundingClientRect().top })`);
        check('Keyboard reaches visible skip link', focus.skip && focus.top >= 0);
        if (!focus.skip || focus.top < 0) console.log(JSON.stringify({ keyboardDiagnostic: focus }));
        await cdp.evaluate(`document.querySelector('[data-password-toggle]').click()`);
        check('Password toggle reveals field with aria state', await cdp.evaluate(`document.getElementById('Password').type === 'text' && document.querySelector('[data-password-toggle]').getAttribute('aria-pressed') === 'true'`));
        await cdp.evaluate(`document.querySelector('[data-password-toggle]').click()`);
        check('Password toggle restores masked field', await cdp.evaluate(`document.getElementById('Password').type === 'password'`));
        check('Empty login rejected by browser validation', await cdp.evaluate(`!document.querySelector('form[action="/Account/Login"]').checkValidity()`));
        check('Login client validation displays field errors and summary', await cdp.evaluate(`(() => { document.getElementById('Email').value = 'invalid-email'; const valid = window.jQuery('form[action="/Account/Login"]').valid(); return !valid && document.querySelector('[data-ui-errors]').classList.contains('validation-summary-errors') && document.querySelector('[data-valmsg-for="Email"]').textContent.length > 0; })()`));
        await navigate('/Account/SetPassword');
        check('Missing setup link does not show unusable form', await cdp.evaluate(`document.querySelector('[data-password-setup-form]').hidden && !document.querySelector('[data-setup-missing]').hidden`));
        await navigate('/Account/SetPassword#userId=synthetic-ui-only&token=synthetic-ui-only');
        await until(() => cdp.evaluate(`!location.hash`));
        check('Setup fragment populated privately and removed from history URL', await cdp.evaluate(`!location.hash && !document.querySelector('[data-password-setup-form]').hidden && document.querySelector('[name="Token"]').value === 'synthetic-ui-only'`));
        check('Password confirmation client validation remains active', await cdp.evaluate(`(() => { document.getElementById('Password').value = 'Synthetic-Only!123'; document.getElementById('ConfirmPassword').value = 'Different-Only!123'; return !window.jQuery('[data-password-setup-form]').valid() && document.querySelector('[data-valmsg-for="ConfirmPassword"]').textContent.length > 0; })()`));
        await cdp.call('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] }); await navigate('/');
        check('Reduced motion disables fade animation and smooth scroll', await cdp.evaluate(`getComputedStyle(document.getElementById('hero')).animationName === 'none' && getComputedStyle(document.documentElement).scrollBehavior === 'auto'`));
        check('No browser JavaScript/CSP/network errors', errors.length === 0);
        check('No POST or external requests attempted', blocked.length === 0);
        const result = { mode: 'public-browser', passed: checks.filter(c => c.passed).length, failed: checks.filter(c => !c.passed).length, checks, errors, blockedRequests: blocked.length, liveLoginTested: false, sqlWritesTested: false };
        fs.writeFileSync(path.join(output, 'result.json'), JSON.stringify(result, null, 2));
        console.log(JSON.stringify(result, null, 2)); process.exitCode = result.failed ? 1 : 0;
    } finally {
        if (cdp) { try { await cdp.call('Browser.close'); } catch {} cdp.socket.close(); }
        browser?.kill(); app.kill();
    }
})().catch(error => { console.error(error.name + ': ' + error.message); process.exitCode = 1; });
