// Antigravity Gemini 星云蓝紫动态流光 Logo 自动挂载器 (React 100% 兼容 · 零常驻自动退出版 V8)
// 兼容 Antigravity 2.0+ 与汉化包（纯内存原地 SVG 着色，零文件篡改，不触发哈希校验）
import http from 'node:http';
import fs from 'node:fs';

const CONFIG_FILE = new URL('./config.ini', import.meta.url);
const LOG_FILE = new URL('./inject-debug.log', import.meta.url);
const PID_FILE = new URL('./inject-logo.pid', import.meta.url);

function loadIniConfig() {
  const cfg = {
    debug_port: 19222,
    enable_logo_inject: true,
    logo_colors: ['#00f2fe', '#4facfe', '#7b61ff', '#9b72cb', '#d96570'],
    logo_rotate_ms: 8000,
    logo_breath_ms: 3600,
    write_log: false
  };
  try {
    if (!fs.existsSync(CONFIG_FILE)) return cfg;
    const raw = fs.readFileSync(CONFIG_FILE, 'utf8');
    for (const line of raw.split(/\r?\n/)) {
      const trimmed = line.trim();
      if (!trimmed || trimmed.startsWith('#') || trimmed.startsWith(';')) continue;
      const eq = trimmed.indexOf('=');
      if (eq < 0) continue;
      const key = trimmed.slice(0, eq).trim().toLowerCase();
      const val = trimmed.slice(eq + 1).trim();
      if (key === 'debug_port' && val) {
        const p = Number(val);
        if (p > 0 && p < 65536) cfg.debug_port = p;
      } else if (key === 'enable_logo_inject' && val) {
        cfg.enable_logo_inject = !/^(false|0|no|off)$/i.test(val);
      } else if (key === 'logo_colors' && val) {
        const cols = val.split(',').map(s => s.trim()).filter(Boolean);
        if (cols.length >= 2) cfg.logo_colors = cols;
      } else if (key === 'logo_rotate_ms' && val) {
        const ms = Number(val);
        if (ms >= 500) cfg.logo_rotate_ms = ms;
      } else if (key === 'logo_breath_ms' && val) {
        const ms = Number(val);
        if (ms >= 500) cfg.logo_breath_ms = ms;
      } else if (key === 'debug_log' && val) {
        cfg.write_log = /^(true|1|yes|on)$/i.test(val);
      }
    }
  } catch {}
  return cfg;
}

const CFG = loadIniConfig();
if (!CFG.enable_logo_inject) {
  process.exit(0);
}

// 支持命令行覆盖端口：node inject-logo.mjs --port=19222 或 --debug
let PORT = CFG.debug_port;
let WRITE_LOG = CFG.write_log;
for (const arg of process.argv.slice(2)) {
  if (arg.startsWith('--port=')) {
    const p = Number(arg.split('=')[1]);
    if (p > 0 && p < 65536) PORT = p;
  } else if (arg === '--debug') {
    WRITE_LOG = true;
  }
}

function log(msg) {
  if (!WRITE_LOG) return;
  try {
    fs.appendFileSync(LOG_FILE, `[${new Date().toISOString()}] ${msg}\n`);
  } catch {}
}

function acquireSingleInstance() {
  try {
    if (fs.existsSync(PID_FILE)) {
      const oldPid = Number(fs.readFileSync(PID_FILE, 'utf8').trim());
      if (oldPid && oldPid !== process.pid) {
        try { process.kill(oldPid); } catch {}
      }
    }
    fs.writeFileSync(PID_FILE, String(process.pid));
  } catch {}
}

function releaseSingleInstance() {
  try {
    if (fs.existsSync(PID_FILE)) {
      const curPid = Number(fs.readFileSync(PID_FILE, 'utf8').trim());
      if (curPid === process.pid) fs.unlinkSync(PID_FILE);
    }
  } catch {}
}

function sanitizeUrl(url) {
  return String(url || '').replace(/(#|\?)t=[^&]+/g, '$1t=<redacted>');
}

function buildGradientStops(colors) {
  const n = colors.length;
  return colors.map((col, idx) => {
    const pct = n === 1 ? 0 : Math.round((idx / (n - 1)) * 100);
    return [`${pct}%`, col];
  });
}

const STOPS_JSON = JSON.stringify(buildGradientStops(CFG.logo_colors));
const ROTATE_MS = CFG.logo_rotate_ms;
const BREATH_MS = CFG.logo_breath_ms;

// 100% 原地 SVG <defs> + gradientTransform 着色方案：不增删任何外部 DOM 兄弟节点，绝不影响 React 设置页与路由切换
const PAYLOAD = `(() => {
  try {
    if (window.__agyNebulaRafId) cancelAnimationFrame(window.__agyNebulaRafId);
    if (window.__agyNebulaTimerId) clearInterval(window.__agyNebulaTimerId);
    if (window.__agyNebulaObserver) {
      try { window.__agyNebulaObserver.disconnect(); } catch {}
    }

    const SVG_NS = 'http://www.w3.org/2000/svg';
    const STOPS = ${STOPS_JSON};
    const ROT_MS = ${ROTATE_MS};
    const BREATH_MS = ${BREATH_MS};
    const activeSvgs = new Set();
    window.__agyNebulaActiveCount = 0;

    function collectSvgs(root, out) {
      if (!root || !root.querySelectorAll) return;
      for (const svg of root.querySelectorAll('svg')) {
        out.push(svg);
      }
      for (const el of root.querySelectorAll('*')) {
        if (el.shadowRoot) collectSvgs(el.shadowRoot, out);
      }
      for (const frame of root.querySelectorAll('iframe')) {
        try {
          if (frame.contentDocument) collectSvgs(frame.contentDocument, out);
        } catch {}
      }
    }

    function upgradeSvgInPlace(svg) {
      if (!svg) return false;
      if (svg.dataset.agyInplaceV8 === '1') return false;

      const paths = Array.from(svg.querySelectorAll('path'));
      if (paths.length === 0) return false;
      const origPath = paths[0];
      const d = origPath.getAttribute('d') || '';
      if (!d) return false;

      const r = svg.getBoundingClientRect();
      if (r.width < 14 || r.height < 14) return false;

      svg.dataset.agyInplaceV8 = '1';
      const isCompact = r.width <= 36;
      const uid = 'agy8-' + Math.random().toString(36).slice(2, 8);

      let cx = 7.8, cy = 7.5, span = 20;
      try {
        const bb = origPath.getBBox ? origPath.getBBox() : (svg.getBBox ? svg.getBBox() : null);
        if (bb && bb.width > 0 && bb.height > 0) {
          cx = bb.x + bb.width / 2;
          cy = bb.y + bb.height / 2;
          span = Math.max(bb.width, bb.height) * 1.6;
        }
      } catch {}

      svg.style.overflow = 'visible';
      svg.style.willChange = 'transform, filter';

      svg.querySelectorAll('defs[data-agy-defs]').forEach(el => el.remove());

      const doc = svg.ownerDocument || document;
      const defs = doc.createElementNS(SVG_NS, 'defs');
      defs.setAttribute('data-agy-defs', '1');

      const lg = doc.createElementNS(SVG_NS, 'linearGradient');
      lg.setAttribute('id', uid + '-grad');
      lg.setAttribute('gradientUnits', 'userSpaceOnUse');
      lg.setAttribute('x1', String(cx - span * 0.55));
      lg.setAttribute('y1', String(cy - span * 0.55));
      lg.setAttribute('x2', String(cx + span * 0.55));
      lg.setAttribute('y2', String(cy + span * 0.55));

      STOPS.forEach(([off, col]) => {
        const st = doc.createElementNS(SVG_NS, 'stop');
        st.setAttribute('offset', off);
        st.setAttribute('stop-color', col);
        lg.appendChild(st);
      });

      defs.appendChild(lg);
      svg.insertBefore(defs, svg.firstChild);

      for (const p of paths) {
        p.setAttribute('fill', 'url(#' + uid + '-grad)');
        p.style.setProperty('fill', 'url(#' + uid + '-grad)', 'important');
        p.style.opacity = '1';
      }

      activeSvgs.add({ svg, lg, cx, cy, isCompact });
      window.__agyNebulaActiveCount = activeSvgs.size;
      return true;
    }

    function animateLoop(ts) {
      const t = ts || performance.now();
      const angle = ((t % ROT_MS) / ROT_MS) * 360;
      const phase = (t / BREATH_MS) * Math.PI * 2;
      const sinVal = Math.sin(phase);
      const pulse = (sinVal + 1) / 2;

      for (const item of Array.from(activeSvgs)) {
        if (!item.svg.isConnected) {
          activeSvgs.delete(item);
          continue;
        }
        item.lg.setAttribute('gradientTransform', 'rotate(' + angle.toFixed(1) + ' ' + item.cx.toFixed(2) + ' ' + item.cy.toFixed(2) + ')');

        if (item.isCompact) {
          const dy = (-1.3 * sinVal).toFixed(2);
          const sc = (1 + 0.045 * sinVal).toFixed(3);
          const blurPx = (2.5 + 3.0 * pulse).toFixed(1);
          item.svg.style.transform = 'translateY(' + dy + 'px) scale(' + sc + ')';
          item.svg.style.filter = 'drop-shadow(0 0 ' + blurPx + 'px rgba(123, 97, 255, 0.52))';
        } else {
          const dy = (-5.5 * sinVal).toFixed(2);
          const sc = (1 + 0.035 * sinVal).toFixed(3);
          const blurPx = (5.0 + 4.5 * pulse).toFixed(1);
          item.svg.style.transform = 'translateY(' + dy + 'px) scale(' + sc + ')';
          item.svg.style.filter = 'drop-shadow(0 2px ' + blurPx + 'px rgba(123, 97, 255, 0.48))';
        }
      }
      window.__agyNebulaActiveCount = activeSvgs.size;
      window.__agyNebulaRafId = requestAnimationFrame(animateLoop);
    }
    window.__agyNebulaRafId = requestAnimationFrame(animateLoop);

    let upgraded = 0;

    function isAgyArchSvg(svg) {
      const paths = Array.from(svg.querySelectorAll('path'));
      if (paths.length === 0 || paths.length > 3) return false;
      const allD = paths.map(p => p.getAttribute('d') || '').join(' ');

      if (
        allD.includes('144.248') ||
        allD.includes('89.8727') ||
        allD.includes('14.0777') ||
        allD.includes('7.79033') ||
        allD.includes('12.006 3.02')
      ) {
        return true;
      }

      const r = svg.getBoundingClientRect();
      if (r.width >= 34 && r.width <= 180 && r.height >= 28 && r.height <= 180) {
        let box = svg.parentElement;
        for (let depth = 0; depth < 4 && box; depth++) {
          const txt = (box.textContent || '').trim();
          if (txt.length > 0 && txt.length < 180 && /欢迎回来|我们从哪里继续|有什么可以帮|开始新对话|Welcome back|Where should we|What can I help/i.test(txt)) {
            return true;
          }
          box = box.parentElement;
        }
      }
      return false;
    }

    function scan() {
      const svgs = [];
      collectSvgs(document, svgs);
      for (const svg of svgs) {
        if (svg.dataset.agyInplaceV8 === '1') continue;
        if (isAgyArchSvg(svg)) {
          if (upgradeSvgInPlace(svg)) upgraded++;
        }
      }
    }

    const safeScan = () => { try { if (document.documentElement) scan(); } catch {} };
    safeScan();
    window.__agyNebulaTimerId = setInterval(safeScan, 700);

    const allNow = [];
    collectSvgs(document, allNow);
    return JSON.stringify({
      ok: true,
      upgraded,
      active: activeSvgs.size,
      totalSvgs: allNow.length,
      ready: document.readyState,
      title: document.title || ''
    });
  } catch (err) {
    return JSON.stringify({ ok: false, err: err && err.message ? err.message : String(err) });
  }
})();`;

const STATUS_EXPR = `(() => {
  try {
    return JSON.stringify({
      alive: Boolean(window.__agyNebulaRafId && window.__agyNebulaTimerId),
      active: Number(window.__agyNebulaActiveCount || 0),
      totalSvgs: document.querySelectorAll('svg').length,
      ready: document.readyState,
      title: document.title || ''
    });
  } catch (err) {
    return JSON.stringify({ alive: false, err: String(err) });
  }
})();`;

function fetchTargets() {
  return new Promise((resolve) => {
    const req = http.get({ host: '127.0.0.1', port: PORT, path: '/json/list', timeout: 1500 }, (res) => {
      let data = '';
      res.on('data', chunk => (data += chunk));
      res.on('end', () => {
        try { resolve(JSON.parse(data)); } catch { resolve([]); }
      });
    });
    req.on('error', () => resolve([]));
    req.on('timeout', () => { req.destroy(); resolve([]); });
  });
}

function evalInTarget(target, expression, addOnNewDoc = false) {
  return new Promise((resolve) => {
    try {
      const ws = new WebSocket(target.webSocketDebuggerUrl);
      const timer = setTimeout(() => { try { ws.close(); } catch {} resolve({ error: 'timeout' }); }, 3000);
      ws.addEventListener('open', () => {
        if (addOnNewDoc) {
          ws.send(JSON.stringify({ id: 1, method: 'Page.enable', params: {} }));
          ws.send(JSON.stringify({
            id: 2,
            method: 'Page.addScriptToEvaluateOnNewDocument',
            params: { source: expression }
          }));
        }
        ws.send(JSON.stringify({
          id: 3,
          method: 'Runtime.evaluate',
          params: { expression, returnByValue: true }
        }));
      });
      ws.addEventListener('message', (ev) => {
        try {
          const msg = JSON.parse(String(ev.data));
          if (msg.id === 3) {
            clearTimeout(timer);
            const val = msg.result && msg.result.result ? msg.result.result.value : null;
            try { ws.close(); } catch {}
            if (typeof val === 'string') {
              try { resolve(JSON.parse(val)); } catch { resolve({ raw: val }); }
            } else {
              resolve({ raw: JSON.stringify(msg) });
            }
          }
        } catch {}
      });
      ws.addEventListener('error', () => {
        clearTimeout(timer);
        resolve({ error: 'ws_error' });
      });
    } catch (e) {
      resolve({ error: 'exception:' + e.message });
    }
  });
}

function isTargetAppPage(t) {
  if (!t || !t.webSocketDebuggerUrl) return false;
  if (t.type !== 'page' && t.type !== 'webview') return false;
  const url = t.url || '';
  if (url.startsWith('devtools://') || url.startsWith('data:')) return false;
  return (
    url.startsWith('https://127.0.0.1:') ||
    url.startsWith('http://127.0.0.1:') ||
    url.startsWith('https://localhost:') ||
    url.startsWith('http://localhost:') ||
    url.startsWith('vscode-file://') ||
    url.startsWith('app://')
  );
}

(async () => {
  acquireSingleInstance();
  process.on('exit', releaseSingleInstance);
  process.on('SIGINT', () => { releaseSingleInstance(); process.exit(0); });
  process.on('SIGTERM', () => { releaseSingleInstance(); process.exit(0); });

  if (WRITE_LOG) {
    try {
      fs.writeFileSync(LOG_FILE, `=== Start V8 Injector at ${new Date().toISOString()} (pid=${process.pid}, port=${PORT}) ===\n`);
    } catch {}
  }

  let stableHookedRounds = 0;
  let injectCount = 0;

  for (let round = 0; round < 75; round++) {
    const targets = await fetchTargets();
    if (round === 0 && targets.length > 0) {
      log(`Initial targets (${targets.length}): ${targets.map(t => `[${t.type}] ${sanitizeUrl(t.url).slice(0, 65)}`).join(' | ')}`);
    }

    const appTargets = targets.filter(isTargetAppPage);
    let allReadyAndAlive = appTargets.length > 0;

    for (const t of appTargets) {
      const status = await evalInTarget(t, STATUS_EXPR, false);
      const isAlive = Boolean(status && status.alive);
      const isLoaded = Boolean(status && status.ready === 'complete' && status.totalSvgs > 0);

      if (!isAlive) {
        const res = await evalInTarget(t, PAYLOAD, true);
        injectCount++;
        log(`Round ${round} Injected #${injectCount} (${sanitizeUrl(t.url).slice(0, 60)}) -> ${JSON.stringify(res)}`);
        allReadyAndAlive = false;
      } else if (!isLoaded) {
        allReadyAndAlive = false;
      } else if (round % 6 === 0) {
        log(`Round ${round} Verified alive: active=${status.active}, totalSvgs=${status.totalSvgs}, title="${status.title}"`);
      }
    }

    if (allReadyAndAlive) {
      stableHookedRounds++;
      if (stableHookedRounds >= 6) {
        log(`=== V8 Injector succeeded & exiting cleanly (zero background footprint) ===`);
        releaseSingleInstance();
        process.exit(0);
      }
    } else {
      stableHookedRounds = 0;
    }

    await new Promise(r => setTimeout(r, 650));
  }

  log(`=== V8 Injector timeout exit after 45s (injectCount=${injectCount}) ===`);
  releaseSingleInstance();
  process.exit(0);
})();
