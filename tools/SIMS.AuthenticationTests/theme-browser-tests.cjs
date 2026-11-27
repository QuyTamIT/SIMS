// Focused Chrome smoke test of actual Razor output. No production login, SQL or regression suite.
// First render: dotnet <test-tool.dll> --theme-snapshots
// Then run: node tools/SIMS.AuthenticationTests/theme-browser-tests.cjs
const fs = require('node:fs');
const path = require('node:path');
const http = require('node:http');
const { spawn } = require('node:child_process');
const assert = require('node:assert/strict');
const root = process.cwd();
const output = path.join(root, '.artifacts/theme-fix/browser');
const pages = path.join(root, '.artifacts/theme-fix/pages');
const webRoot = path.join(root, 'Frontend/SIMS.Web/wwwroot');
const manifest = JSON.parse(fs.readFileSync(path.join(pages, 'manifest.json'), 'utf8'));
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
async function until(action) {
    const start = Date.now();
    while (Date.now() - start < 15000) { const value = await action(); if (value) return value; await sleep(50); }
    throw Error('Browser readiness timeout');
}
class Cdp {
    constructor(url) {
        this.socket = new WebSocket(url); this.next = 0; this.pending = new Map(); this.listeners = new Map();
        this.ready = new Promise((resolve, reject) => { this.socket.addEventListener('open', resolve, { once: true }); this.socket.addEventListener('error', reject, { once: true }); });
        this.socket.addEventListener('message', ({ data }) => {
            const message = JSON.parse(data);
            if (message.id) {
                const item = this.pending.get(message.id); if (!item) return;
                clearTimeout(item.timer); this.pending.delete(message.id);
                message.error ? item.reject(Error(`${item.method}: ${message.error.message}`)) : item.resolve(message.result);
            } else for (const listener of this.listeners.get(message.method) || []) listener(message.params);
        });
    }
    on(name, fn) { this.listeners.set(name, [...(this.listeners.get(name) || []), fn]); }
    async call(method, params = {}) {
        await this.ready; const id = ++this.next;
        return new Promise((resolve, reject) => {
            const timer = setTimeout(() => { this.pending.delete(id); reject(Error('CDP timeout: ' + method)); }, 15000);
            this.pending.set(id, { resolve, reject, timer, method }); this.socket.send(JSON.stringify({ id, method, params }));
        });
    }
    async evaluate(expression) {
        const result = await this.call('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
        if (result.exceptionDetails) throw Error(result.exceptionDetails.text + ': ' + result.exceptionDetails.exception?.description);
        return result.result.value;
    }
}
const server = http.createServer((request, response) => {
    if (request.method !== 'GET') { response.writeHead(405); response.end(); return; }
    const route = new URL(request.url, 'http://localhost').pathname;
    const page = manifest.find(item => item.Path === route);
    const file = page ? path.join(pages, page.File) : path.resolve(webRoot, '.' + decodeURIComponent(route));
    if (!page && !file.startsWith(webRoot + path.sep)) { response.writeHead(403); response.end(); return; }
    if (!fs.existsSync(file) || !fs.statSync(file).isFile()) { response.writeHead(404); response.end(); return; }
    const mime = page ? 'text/html' : ({ '.js': 'text/javascript', '.css': 'text/css', '.svg': 'image/svg+xml', '.woff2': 'font/woff2' })[path.extname(file)] || 'application/octet-stream';
    response.writeHead(200, { 'Content-Type': mime + (mime.startsWith('text/') ? '; charset=utf-8' : ''), 'Content-Security-Policy': page?.Csp || "default-src 'self'", 'Cache-Control': 'no-store' });
    response.end(fs.readFileSync(file));
});

(async () => {
    fs.mkdirSync(output, { recursive: true });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    const base = `http://127.0.0.1:${server.address().port}`;
    const profile = path.join(output, 'profile-' + Date.now());
    fs.mkdirSync(profile);
    const browser = spawn('C:/Program Files/Google/Chrome/Application/chrome.exe', [
        '--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check', '--disable-background-networking',
        '--disable-component-update', '--disable-sync', '--disable-extensions', '--remote-debugging-port=0', `--user-data-dir=${profile}`, 'about:blank'
    ], { windowsHide: true, stdio: 'ignore' });
    let cdp, second;
    const checks = [], errors = [], observations = [];
    const check = (name, condition, details) => { checks.push({ name, passed: Boolean(condition), ...(condition ? {} : { details }) }); assert(condition, name + (details ? ': ' + JSON.stringify(details) : '')); };
    try {
        const activePort = path.join(profile, 'DevToolsActivePort');
        await until(() => fs.existsSync(activePort));
        const port = fs.readFileSync(activePort, 'utf8').split('\n')[0];
        const targets = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
        cdp = new Cdp(targets.find(item => item.type === 'page').webSocketDebuggerUrl);
        await cdp.call('Page.enable'); await cdp.call('Runtime.enable'); await cdp.call('Log.enable'); await cdp.call('Network.enable');
        await cdp.call('Page.bringToFront'); await cdp.call('Emulation.setFocusEmulationEnabled', {enabled:true});
        cdp.on('Runtime.exceptionThrown', event => errors.push({ type: 'JS', message: event.exceptionDetails.text }));
        cdp.on('Log.entryAdded', ({ entry }) => { if (['error', 'warning'].includes(entry.level)) errors.push({ type: entry.source, message: entry.text }); });
        cdp.on('Network.responseReceived', ({ response }) => { if (response.status >= 400) errors.push({ type: 'HTTP', status: response.status, url: response.url }); });
        await cdp.call('Page.addScriptToEvaluateOnNewDocument', { source: `new MutationObserver((_, observer) => { if (document.body) { window.__themeAtBody = {...document.documentElement.dataset}; observer.disconnect(); } }).observe(document, {childList:true,subtree:true});` });
        await cdp.call('Page.addScriptToEvaluateOnNewDocument', { source: `window.__themeTrace=[]; for(const type of ['pointerdown','click','focusin','focusout','change','toggle','keydown','keyup']) document.addEventListener(type,event=>{if(document.body?.classList.contains('student-area')) window.__themeTrace.push({type,id:event.target.id,tag:event.target.tagName,for:event.target.getAttribute?.('for'),key:event.key,active:document.activeElement?.id,open:document.getElementById('account-menu')?.matches(':popover-open')});},true);` });
        const os = async value => {
            await cdp.call('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-color-scheme', value }] });
            await cdp.evaluate('new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))');
        };
        const viewport = (width, height = 900) => cdp.call('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
        async function navigate(route, reload = false) {
            const old = (await cdp.call('Page.getFrameTree')).frameTree.frame.loaderId;
            await cdp.call(reload ? 'Page.reload' : 'Page.navigate', reload ? { ignoreCache: true } : { url: base + route });
            await until(async () => (await cdp.call('Page.getFrameTree')).frameTree.frame.loaderId !== old && await cdp.evaluate(`document.readyState === 'complete' && location.pathname === ${JSON.stringify(route)} && Boolean(window.__themeAtBody)`));
            await cdp.evaluate('document.fonts.ready');
        }
        async function key(key, code = key) {
            const virtualCode = ({ Home:36, ArrowDown:40, ArrowUp:38, Enter:13, Escape:27, Tab:9, ' ':32 })[key];
            await cdp.call('Input.dispatchKeyEvent', { type: 'keyDown', key, code, windowsVirtualKeyCode:virtualCode, nativeVirtualKeyCode:virtualCode, text:key === 'Enter' ? '\r' : key === ' ' ? ' ' : undefined });
            await cdp.call('Input.dispatchKeyEvent', { type: 'keyUp', key, code, windowsVirtualKeyCode:virtualCode, nativeVirtualKeyCode:virtualCode });
        }
        async function click(selector) {
            const document = await cdp.call('DOM.getDocument');
            const { nodeId } = await cdp.call('DOM.querySelector', { nodeId: document.root.nodeId, selector });
            assert(nodeId, 'Missing click target: ' + selector);
            await cdp.call('DOM.scrollIntoViewIfNeeded', { nodeId });
            const point = await cdp.evaluate(`(() => {const r=document.querySelector(${JSON.stringify(selector)}).getBoundingClientRect();return {x:r.x+r.width/2,y:r.y+r.height/2};})()`);
            await cdp.call('Input.dispatchMouseEvent', { type: 'mousePressed', button: 'left', clickCount: 1, ...point });
            await cdp.call('Input.dispatchMouseEvent', { type: 'mouseReleased', button: 'left', clickCount: 1, ...point });
        }
        async function choose(mode) {
            if (await cdp.evaluate('Boolean(document.getElementById("public-header-theme"))')) {
                await click('#public-header-theme'); await key('Home');
                for (let i = 0; i < ['light', 'dark', 'system'].indexOf(mode); i++) await key('ArrowDown');
                await key('Enter');
            } else {
                if (!await cdp.evaluate('document.getElementById("account-menu").matches(":popover-open")')) await click('#account-trigger');
                await click(`label[for="account-menu-theme-${mode}"]`);
            }
            await cdp.evaluate('new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))');
            const selected = await cdp.evaluate('document.documentElement.dataset.appearance');
            if (selected !== mode) {
                console.log(JSON.stringify({ mode, selected, trace: await cdp.evaluate('window.__themeTrace') }));
                const image = await cdp.call('Page.captureScreenshot', {format:'png'});
                fs.writeFileSync(path.join(output,'failed-choice.png'),Buffer.from(image.data,'base64'));
                throw Error('Theme click failed before reload');
            }
        }
        const state = () => cdp.evaluate(`(() => {
            const root=document.documentElement, style=getComputedStyle(root), mode=root.dataset.appearance;
            const colors=Object.fromEntries(['bg','surface','hover','nav-bg','text'].map(role=>[role,style.getPropertyValue('--sims-'+role).trim()]));
            const samples=[...document.querySelectorAll('.public-header,.auth-frame,.form-control,.form-select,.dashboard-sidebar,.dashboard-topbar,.dashboard-panel,.sims-account-menu,.table thead th,.table tbody td')].slice(0,90).map(el=>({classes:el.className,tag:el.tagName,bg:getComputedStyle(el).backgroundColor,text:getComputedStyle(el).color}));
            const names=[...new Set([...document.querySelectorAll('input[data-appearance]')].map(el=>el.name))];
            const synchronized=[...document.querySelectorAll('select[data-appearance]')].every(el=>el.value===mode) && names.every(name=>[...document.querySelectorAll('input[data-appearance]')].filter(el=>el.name===name&&el.checked).map(el=>el.value).join()===mode);
            return {theme:root.dataset.theme,mode,stored:localStorage.getItem('sims.appearance'),systemDark:matchMedia('(prefers-color-scheme: dark)').matches,scheme:style.colorScheme,bg:getComputedStyle(document.body).backgroundColor,text:getComputedStyle(document.body).color,first:window.__themeAtBody,synchronized,width:innerWidth,scrollWidth:root.scrollWidth,colors,samples};
        })()`);
        function verify(name, result, mode, theme) {
            const dark = theme === 'dark', surface = dark ? 'rgb(20, 20, 22)' : 'rgb(255, 255, 255)', text = dark ? 'rgb(250, 250, 250)' : 'rgb(24, 24, 27)';
            check(name + ': preference, controls, color-scheme', result.mode === mode && result.theme === theme && result.stored === mode && result.synchronized && result.scheme === theme, result);
            check(name + ': theme set before body/reload paint', result.first.theme === theme && result.first.appearance === mode, result.first);
            check(name + ': body, tables, forms, sidebar, header, dropdown colors', result.text === text && result.samples.every(sample => {
                const expected = sample.classes.includes('dashboard-sidebar') ? (dark ? 'rgb(17, 17, 19)' : 'rgb(250, 250, 250)') : sample.tag === 'TH' ? (dark ? 'rgb(31, 31, 35)' : 'rgb(244, 244, 245)') : surface;
                return sample.bg === expected;
            }), result.samples);
            check(name + ': no horizontal overflow', result.scrollWidth <= result.width + 1, result);
            observations.push({ name, theme:result.theme, mode:result.mode, bg:result.bg, first:result.first, samples:result.samples });
        }
        await viewport(1440); await os('dark');
        for (const route of manifest.map(item => item.Path)) {
            await navigate(route);
            for (const mode of ['light', 'dark', 'system']) {
                await os(mode === 'dark' ? 'light' : 'dark'); await choose(mode);
                const theme = mode === 'system' ? 'dark' : mode;
                await navigate(route, true);
                const result = await state(); verify(`${route} ${mode}`, result, mode, theme);
                if (['/', '/Account/Login', '/Student/Dashboard'].includes(route)) {
                    const image = await cdp.call('Page.captureScreenshot', { format:'png' });
                    fs.writeFileSync(path.join(output, `${route === '/' ? 'home' : route.slice(1).replaceAll('/', '-')}-${mode}.png`), Buffer.from(image.data,'base64'));
                }
            }
        }
        await navigate('/Student/Dashboard'); await choose('system'); await os('light');
        check('System changes live to Light', (await state()).theme === 'light');
        await os('dark'); check('System changes live to Dark', (await state()).theme === 'dark');
        await choose('light'); await os('light'); await os('dark'); check('Manual Light survives live OS changes', (await state()).theme === 'light');
        await choose('dark'); await os('dark'); await os('light'); check('Manual Dark survives live OS changes', (await state()).theme === 'dark');
        await key('Escape'); check('Escape closes account menu and restores focus', await cdp.evaluate('!document.getElementById("account-menu").matches(":popover-open") && document.activeElement.id === "account-trigger"'));
        await key('Enter'); check('Enter opens Account Menu', await cdp.evaluate('document.getElementById("account-menu").matches(":popover-open")'), await cdp.evaluate('window.__themeTrace'));
        await key('Escape'); await key(' ', 'Space');
        check('Space opens Account Menu', await cdp.evaluate('document.getElementById("account-menu").matches(":popover-open")'));
        for (let i = 0; i < 5 && await cdp.evaluate('document.getElementById("account-menu").matches(":popover-open")'); i++) await key('Tab');
        check('Tab out closes Account Menu without trapping focus', await cdp.evaluate('!document.getElementById("account-menu").matches(":popover-open")'));
        await click('#account-trigger');
        const menuImage = await cdp.call('Page.captureScreenshot', {format:'png'});
        fs.writeFileSync(path.join(output,'Student-account-menu-dark.png'),Buffer.from(menuImage.data,'base64'));
        await cdp.call('Input.dispatchMouseEvent', { type:'mouseWheel', x:1200, y:650, deltaX:0, deltaY:600 }); await sleep(200);
        check('Account theme menu leaves page scroll available', await cdp.evaluate('scrollY > 0 && getComputedStyle(document.body).overflowY !== "hidden"'));
        await click('.student-welcome h1');
        check('Click outside closes menu', await cdp.evaluate('!document.getElementById("account-menu").matches(":popover-open")'));
        await navigate('/Student/Settings');
        await click('label[for="account-settings-theme-light"]');
        check('Settings radios synchronize Account Menu', (await state()).synchronized && (await state()).theme === 'light');
        const target = await cdp.call('Target.createTarget', { url: base + '/Account/Login' });
        const tabs = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
        second = new Cdp(tabs.find(item => item.id === target.targetId).webSocketDebuggerUrl);
        await until(() => second.evaluate('document.readyState === "complete"'));
        await click('label[for="account-settings-theme-dark"]');
        await until(() => second.evaluate('document.documentElement.dataset.theme === "dark"'));
        check('Preference synchronizes across tabs', await second.evaluate('document.getElementById("public-header-theme").value === "dark"'));
        await cdp.call('Target.closeTarget', { targetId:target.targetId });
        for (const route of ['/', '/Account/Login', '/Student/Dashboard']) {
            await viewport(320); await navigate(route);
            if (route.startsWith('/Student')) await click('[data-bs-target="#dashboard-sidebar"]');
            await choose('light');
            check(route + ' 320px: theme controls usable', (await state()).theme === 'light' && (await state()).scrollWidth <= 321);
            if (route.startsWith('/Student')) {
                await key('Escape'); await key('Escape');
                await until(() => cdp.evaluate('!document.querySelector(".offcanvas-backdrop")'));
                check('Mobile menu cleanup restores page scroll/click', await cdp.evaluate('getComputedStyle(document.body).overflowY !== "hidden" && !document.getElementById("account-menu").matches(":popover-open")'));
            }
            const image = await cdp.call('Page.captureScreenshot', { format:'png' });
            fs.writeFileSync(path.join(output, `${route === '/' ? 'home' : route.slice(1).replaceAll('/', '-')}-320.png`), Buffer.from(image.data,'base64'));
        }
        check('No JavaScript, CSP or asset errors', errors.length === 0, errors);
    } finally {
        fs.writeFileSync(path.join(output,'results.json'), JSON.stringify({ checks, errors, observations }, null, 2));
        second?.socket.close();
        if (cdp) { await cdp.call('Browser.close').catch(()=>{}); cdp.socket.close(); }
        browser.kill(); await new Promise(resolve => server.close(resolve));
        console.log(JSON.stringify({ passed: checks.filter(item=>item.passed).length, total:checks.length, errors, report:'.artifacts/theme-fix/browser/results.json' }));
    }
})().catch(error => { console.error(error); process.exitCode=1; server.close(); });
