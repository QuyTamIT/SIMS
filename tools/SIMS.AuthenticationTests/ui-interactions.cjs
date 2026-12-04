// Bounded real-Chrome UI check: real Razor snapshots + production assets/CSP, synthetic pages only.
// Does not attach to a user profile, run a regression suite, or submit to the live application.
const fs = require('node:fs');
const path = require('node:path');
const http = require('node:http');
const net = require('node:net');
const { spawn } = require('node:child_process');
const root = process.cwd();
const output = path.join(root, '.artifacts/ui-recovery');
const phase = process.argv.includes('--before') ? 'before' : 'after';
const pages = JSON.parse(fs.readFileSync(path.join(output, 'pages/manifest.json'), 'utf8'));
const requests = [], errors = [], checks = [], diagnostics = [];
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
async function until(fn, ms = 8000) {
    const started = Date.now();
    while (Date.now() - started < ms) { try { const value = await fn(); if (value) return value; } catch {} await sleep(40); }
    throw new Error('Readiness timeout');
}
async function freePort() {
    const s = net.createServer(); await new Promise(r => s.listen(0, '127.0.0.1', r));
    const port = s.address().port; await new Promise(r => s.close(r)); return port;
}
class Cdp {
    constructor(url) {
        this.socket = new WebSocket(url); this.next = 0; this.pending = new Map(); this.listeners = new Map();
        this.ready = new Promise((resolve, reject) => { this.socket.addEventListener('open', resolve); this.socket.addEventListener('error', reject); });
        this.socket.addEventListener('message', ({ data }) => {
            const m = JSON.parse(data);
            if (m.id) { const p = this.pending.get(m.id); if (!p) return; clearTimeout(p.timer); this.pending.delete(m.id); m.error ? p.reject(new Error(m.error.message)) : p.resolve(m.result); }
            else for (const fn of this.listeners.get(m.method) || []) fn(m.params);
        });
    }
    on(name, fn) { const list = this.listeners.get(name) || []; list.push(fn); this.listeners.set(name, list); }
    async call(method, params = {}) {
        await this.ready; const id = ++this.next;
        return new Promise((resolve, reject) => { const timer = setTimeout(() => reject(new Error(method + ' timeout')), 12000); this.pending.set(id, { resolve, reject, timer }); this.socket.send(JSON.stringify({ id, method, params })); });
    }
    async read(expression) {
        const r = await this.call('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
        if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text);
        return r.result.value;
    }
}
(async () => {
    fs.mkdirSync(output, { recursive: true });
    const mime = { '.css': 'text/css', '.js': 'text/javascript', '.svg': 'image/svg+xml', '.woff2': 'font/woff2', '.ico': 'image/x-icon' };
    const server = http.createServer((req, res) => {
        const url = new URL(req.url, 'http://localhost');
        requests.push({ method: req.method, path: url.pathname, query: url.search });
        if (req.method !== 'GET') { req.resume(); res.writeHead(204); res.end(); return; }
        const page = pages.find(p => p.Path === req.url) || pages.find(p => p.Path.split('?')[0] === url.pathname);
        if (page) { res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8', 'Content-Security-Policy': page.Csp, 'Cache-Control': 'no-store' }); res.end(fs.readFileSync(path.join(output, 'pages', page.File))); return; }
        const file = path.resolve(root, 'Frontend/SIMS.Web/wwwroot', '.' + url.pathname);
        const assetRoot = path.resolve(root, 'Frontend/SIMS.Web/wwwroot') + path.sep;
        if (file.startsWith(assetRoot) && fs.existsSync(file) && fs.statSync(file).isFile()) { res.writeHead(200, { 'Content-Type': mime[path.extname(file)] || 'application/octet-stream' }); res.end(fs.readFileSync(file)); return; }
        res.writeHead(404); res.end();
    });
    await new Promise(r => server.listen(0, '127.0.0.1', r));
    const base = `http://127.0.0.1:${server.address().port}`, debugPort = await freePort();
    const chrome = spawn('C:/Program Files/Google/Chrome/Application/chrome.exe', ['--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check', '--disable-background-networking', '--disable-extensions', '--disable-sync', `--user-data-dir=${path.join(output, 'profile-' + Date.now())}`, `--remote-debugging-port=${debugPort}`, '--remote-debugging-address=127.0.0.1', 'about:blank'], { windowsHide: true, stdio: 'ignore' });
    let cdp;
    try {
        const targets = await until(async () => (await (await fetch(`http://127.0.0.1:${debugPort}/json/list`)).json()).find(t => t.type === 'page'));
        cdp = new Cdp(targets.webSocketDebuggerUrl);
        for (const method of ['Page.enable', 'Runtime.enable', 'Log.enable', 'Network.enable']) await cdp.call(method);
        cdp.on('Runtime.exceptionThrown', ({ exceptionDetails: e }) => errors.push({ type: 'javascript', text: e.exception?.description || e.text }));
        cdp.on('Log.entryAdded', ({ entry: e }) => { if (e.level === 'error') errors.push({ type: e.source, path: e.url ? new URL(e.url, base).pathname : null, text: e.text }); });
        cdp.on('Network.responseReceived', ({ response: r }) => { if (r.status >= 400) errors.push({ type: 'http', path: new URL(r.url).pathname, status: r.status }); });
        cdp.on('Fetch.requestPaused', e => {
            const allowed = new URL(e.request.url).origin === base;
            cdp.call(allowed ? 'Fetch.continueRequest' : 'Fetch.failRequest', allowed ? { requestId: e.requestId } : { requestId: e.requestId, errorReason: 'BlockedByClient' }).catch(() => {});
        });
        await cdp.call('Fetch.enable', { patterns: [{ urlPattern: '*', requestStage: 'Request' }] });
        async function navigate(route) {
            await cdp.call('Page.navigate', { url: base + route });
            await until(() => cdp.read(`document.readyState === 'complete' && location.pathname === ${JSON.stringify(route.split('?')[0])}`));
        }
        async function click(selector) {
            const point = await cdp.read(`(() => { const e=document.querySelector(${JSON.stringify(selector)}); if(!e) return null; const r=e.getBoundingClientRect(); return {x:r.x+r.width/2,y:r.y+r.height/2}; })()`);
            if (!point) throw new Error('Missing control: ' + selector);
            await cdp.call('Input.dispatchMouseEvent', { type: 'mousePressed', button: 'left', clickCount: 1, ...point });
            if (selector.includes('account-menu-theme-light')) diagnostics.push(await cdp.read(`({stage:'after-pointerdown',open:document.querySelector('#account-menu').matches(':popover-open'),focus:document.activeElement.tagName,mode:document.documentElement.dataset.appearance})`));
            await cdp.call('Input.dispatchMouseEvent', { type: 'mouseReleased', button: 'left', clickCount: 1, ...point });
            await sleep(50);
        }
        async function key(key, code, windowsVirtualKeyCode) {
            await cdp.call('Input.dispatchKeyEvent', { type: 'keyDown', key, code, windowsVirtualKeyCode });
            await cdp.call('Input.dispatchKeyEvent', { type: 'keyUp', key, code, windowsVirtualKeyCode });
        }
        async function size(width, height) { await cdp.call('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false }); }
        function check(name, value, detail) { checks.push({ name, passed: !!value, ...(detail === undefined ? {} : { detail }) }); }
        async function shot(name) { const r = await cdp.call('Page.captureScreenshot', { format: 'png' }); fs.writeFileSync(path.join(output, phase + '-' + name + '.png'), Buffer.from(r.data, 'base64')); }
        await size(1280, 800);
        for (const role of ['Admin', 'Faculty', 'Student']) {
            await navigate('/' + role + '/Settings');
            check(role + ': account initially closed', await cdp.read(`!document.querySelector('#account-menu').matches(':popover-open') && getComputedStyle(document.querySelector('#account-menu')).display==='none'`));
            await click('label[for="account-settings-theme-light"]');
            check(role + ': Light applies immediately', await cdp.read(`document.documentElement.dataset.theme==='light' && document.documentElement.dataset.appearance==='light'`));
            await click('label[for="account-settings-theme-dark"]');
            check(role + ': Dark applies immediately', await cdp.read(`document.documentElement.dataset.theme==='dark'`));
            await cdp.call('Page.reload'); await until(() => cdp.read(`document.readyState==='complete'`));
            check(role + ': preference survives reload', await cdp.read(`document.documentElement.dataset.theme==='dark' && document.querySelector('#account-settings-theme-dark').checked`));
            await click('#account-trigger');
            const menu = await cdp.read(`(() => { const m=document.querySelector('#account-menu'),a=document.querySelector('#account-trigger'),r=m.getBoundingClientRect(),t=a.getBoundingClientRect();return {open:m.matches(':popover-open'),top:r.top,bottom:r.bottom,anchor:t.top,width:r.width,anchorWidth:t.width}; })()`);
            check(role + ': account opens above trigger', menu.open && menu.top >= 0 && menu.bottom <= menu.anchor && Math.abs(menu.width - menu.anchorWidth) < 2, menu);
            await click('label[for="account-menu-theme-light"]');
            check(role + ': menu theme syncs Settings', await cdp.read(`document.documentElement.dataset.theme==='light' && document.querySelector('#account-settings-theme-light').checked`));
            await key('Escape', 'Escape', 27);
            check(role + ': Escape closes and restores focus', await cdp.read(`!document.querySelector('#account-menu').matches(':popover-open') && document.activeElement.id==='account-trigger'`));
            await click('#account-trigger'); await click('h1');
            check(role + ': outside click closes account', await cdp.read(`!document.querySelector('#account-menu').matches(':popover-open')`));
            await click('label[for="account-settings-theme-system"]');
            await cdp.call('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-color-scheme', value: 'dark' }] });
            check(role + ': System follows OS', await until(() => cdp.read(`document.documentElement.dataset.appearance==='system' && document.documentElement.dataset.theme==='dark'`)).then(() => true, () => false));
            await cdp.call('Input.dispatchMouseEvent', { type: 'mouseWheel', x: 700, y: 450, deltaX: 0, deltaY: 650 }); await sleep(100);
            const scrolling = await cdp.read(`({y:scrollY,height:document.documentElement.scrollHeight,viewport:innerHeight,bodyOverflow:getComputedStyle(document.body).overflow})`);
            check(role + ': main content scrolls', scrolling.height <= scrolling.viewport || scrolling.y > 0, scrolling);
        }
        await shot('desktop');
        await size(375, 600); await navigate('/Admin/Dashboard');
        await click('[data-bs-target="#dashboard-sidebar"]'); await sleep(350);
        const nav = await cdp.read(`(() => {const n=document.querySelector('.workspace-navigation');return {height:n.clientHeight,total:n.scrollHeight,body:getComputedStyle(document.body).overflow};})()`);
        await cdp.call('Input.dispatchMouseEvent', { type: 'mouseWheel', x: 130, y: 260, deltaX: 0, deltaY: 500 }); await sleep(100);
        check('Mobile sidebar navigation scrolls', await cdp.read(`document.querySelector('.workspace-navigation').scrollTop > 0`), nav);
        await click('#account-trigger'); await key('Escape', 'Escape', 27);
        check('Mobile Escape closes account before sidebar', await cdp.read(`!document.querySelector('#account-menu').matches(':popover-open') && document.querySelector('#dashboard-sidebar').classList.contains('show')`));
        await key('Escape', 'Escape', 27); await sleep(350);
        check('Mobile close restores scrolling and removes backdrop', await cdp.read(`getComputedStyle(document.body).overflow!=='hidden' && !document.querySelector('.offcanvas-backdrop')`));
        await click('[data-bs-target="#dashboard-sidebar"]'); await sleep(350); await size(1280, 800); await sleep(350);
        check('Resize from open mobile sidebar cleans body/backdrop', await cdp.read(`getComputedStyle(document.body).overflow!=='hidden' && !document.querySelector('.offcanvas-backdrop')`));
        await size(375, 600); await navigate('/Student/Registration'); await shot('mobile'); await size(1280, 900);
        for (const route of ['/Admin/Students', '/Faculty/Courses', '/Student/Registration']) {
            await navigate(route); const count = requests.length;
            const selector = await cdp.read(`document.querySelector('input[name="Search"]') ? 'input[name="Search"]' : 'input[name="search"]'`);
            await click(selector); await cdp.call('Input.insertText', { text: 'OWN' });
            await click('form[method="get"] button[type="submit"]'); await sleep(160);
            check(route + ': search/filter submits GET', requests.slice(count).some(r => r.method === 'GET' && /[?&]search=OWN/i.test(r.query)));
        }
        await navigate('/Faculty/Grades/Batch');
        await click('form[data-management-form] input[name="Confirm"]');
        const start = errors.length;
        await click('form[data-management-form] button[type="submit"]');
        await click('dialog[open] [data-confirm-accept]'); await sleep(150);
        check('Confirmed grade form submits without JS error', errors.length === start && requests.some(r => r.method === 'POST' && r.path === '/Faculty/Grades/Batch'));
        await navigate('/Admin/Transfers');
        const documentNode = await cdp.call('DOM.getDocument');
        const input = await cdp.call('DOM.querySelector', { nodeId: documentNode.root.nodeId, selector: 'input[type="file"]' });
        const csv = path.join(output, 'synthetic-ui-only.csv'); fs.writeFileSync(csv, 'Synthetic\n');
        await cdp.call('DOM.setFileInputFiles', { nodeId: input.nodeId, files: [csv] });
        const startFile = errors.length;
        await click('form[data-ui-form] button[type="submit"]'); await sleep(150);
        check('Form without jQuery Validate submits without JS error', errors.length === startFile && requests.some(r => r.method === 'POST' && r.path === '/Admin/Transfers/Preview'));
        await navigate('/Account/Login'); await click('[data-password-toggle]');
        check('Password toggle works', await cdp.read(`document.querySelector('#Password').type==='text'`));
        await navigate('/'); await key('End', 'End', 35); await sleep(100); await click('label[for="public-footer-theme-light"]');
        check('Public theme is connected to same preference', await cdp.read(`document.documentElement.dataset.theme==='light'`));
        check('No JavaScript/CSP/network errors', errors.length === 0);
        const result = { phase, checks, errors, diagnostics, getSubmissions: requests.filter(r=>r.query), passed: checks.filter(c => c.passed).length, failed: checks.filter(c => !c.passed).length, sqlConnections: 0, liveSession: false };
        fs.writeFileSync(path.join(output, phase + '.json'), JSON.stringify(result, null, 2)); console.log(JSON.stringify(result, null, 2));
        process.exitCode = result.failed ? 1 : 0;
    } finally {
        if (cdp) { try { await cdp.call('Browser.close'); } catch {} cdp.socket.close(); }
        chrome.kill(); server.close();
    }
})().catch(error => { console.error(error.stack); process.exitCode = 1; });
