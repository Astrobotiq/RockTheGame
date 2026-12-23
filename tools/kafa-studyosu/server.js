// Kafa Stüdyosu: yerel sayfa + Blender render kuyruğu (aynı anda tek iş). node server.js [--open]
const http = require('http'), fs = require('fs'), path = require('path'), os = require('os'), { spawn } = require('child_process');
const { simulate } = require('./sim.js'), { synth, wav } = require('./ses.js');
const PORT = +process.env.PORT || 8790, ORIGIN = [`http://localhost:${PORT}`, `http://127.0.0.1:${PORT}`];
const OUT = path.join(os.homedir(), 'Videos', 'RockTheGame-Videolar', '2026-12-22-kafa-yagmuru'), CIKTI = path.join(OUT, 'cikti'), ARA = path.join(OUT, 'ara');
for (const d of [CIKTI, ARA]) fs.mkdirSync(d, { recursive: true });
const PAGES = { '/': 'index.html', '/sim.js': 'sim.js', '/ses.js': 'ses.js', '/kafa2d.js': 'kafa2d.js' };
const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.png': 'image/png', '.mp4': 'video/mp4' };

function blender() {
  if (process.env.BLENDER) return process.env.BLENDER;
  const root = 'C:/Program Files/Blender Foundation', v = (fs.existsSync(root) ? fs.readdirSync(root) : []).filter((d) => /^Blender 4\.[2-5]$/.test(d)).sort().pop();
  if (!v) throw new Error('Blender 4.2–4.5 bulunamadı. BLENDER ortam değişkenine blender.exe yolunu yaz.');
  return path.join(root, v, 'blender.exe');
}
const num = (v, a, b, d) => (Number.isFinite(+v) && v !== null && v !== '' ? Math.min(b, Math.max(a, +v)) : d), pick = (v, list) => (list.includes(v) ? v : list[0]);
const clean = (a = {}) => ({
  mat: pick(a.mat, ['jole', 'hamur', 'vinil']), face: pick(a.face, ['canli', 'saskin', 'olu', 'karisik']), bg: pick(a.bg, ['kobalt', 'krem', 'sari']), crown: a.crown !== false,
  soft: num(a.soft, 0, 1.6, 1), size: num(a.size, .7, 1.4, 1), count: Math.round(num(a.count, 8, 90, 34)), seconds: num(a.seconds, 5, 10, 7), seed: Math.round(num(a.seed, 1, 1e6, 77)),
  start: num(a.start, 0, .99, 0), frame: num(a.frame, 0, .999, .6), fps: +a.fps === 30 ? 30 : 60,
});

let job = null, proc = null;
const run = (exe, args, onLine) => new Promise((ok, no) => {
  const p = proc = spawn(exe, args, { windowsHide: true }); let tail = '', buf = '';
  const eat = (d) => { buf += d; const l = buf.split(/\r?\n/); buf = l.pop(); for (const x of l) { tail = (tail + x + '\n').slice(-3000); onLine?.(x); } };
  p.stdout.on('data', eat); p.stderr.on('data', eat);
  p.on('error', no); p.on('close', (c) => { proc = null; job.cancel ? no(new Error('İptal edildi')) : c === 0 ? ok(tail + buf) : no(new Error(tail.slice(-900) || `çıkış kodu ${c}`)); });
});

async function start(kind, a) {
  const id = new Date(Date.now() - new Date().getTimezoneOffset() * 6e4).toISOString().slice(0, 19).replace(/[-:]/g, '').replace('T', '-'), dir = path.join(ARA, 'is-' + id), P = (f) => path.join(dir, f);
  job = { id, kind, state: 'calisiyor', step: 'Hazırlanıyor', done: 0, total: 1, t0: Date.now() };
  try {
    fs.mkdirSync(dir); const sim = simulate(a), n = sim.frames.length;
    const fps = kind === 'hareket' ? 30 : a.fps, step = 60 / fps, from = Math.round(a.start * n / 2) * 2 % n;
    const frames = kind === 'kare' ? [Math.min(n - 1, Math.floor(a.frame * n))] : Array.from({ length: n / step }, (_, i) => (from + i * step) % n);
    const q = { kare: { samples: 32 }, hareket: { scale: 1 / 3, samples: 6, rays: false }, video: { samples: 32 } }[kind];
    fs.writeFileSync(P('sim.json'), JSON.stringify(sim)); fs.writeFileSync(P('ayar.json'), JSON.stringify({ ...a, ...q, sim: P('sim.json'), out: dir.replace(/\\/g, '/') + '/', frames }));
    job.total = frames.length; job.step = 'Blender açılıyor';
    const tail = await run(blender(), ['-b', '--factory-startup', '--python-exit-code', '1', '--python', path.join(__dirname, 'render.py'), '--', P('ayar.json')], (l) => { const m = /^KARE (\d+)\//.exec(l); if (m) { job.done = +m[1]; job.step = 'Render'; job.t1 ??= Date.now(); } });
    if (fs.readdirSync(dir).filter((f) => f.endsWith('.png')).length !== frames.length) throw new Error('Eksik kare:\n' + tail.slice(-900));
    const name = `kafa-${kind}-${id}`;
    if (kind === 'kare') { fs.copyFileSync(P('0000.png'), path.join(CIKTI, name + '.png')); job.file = name + '.png'; } else {
      job.step = 'Ses ve video birleştiriliyor';
      const s = synth(sim), at = Math.round(from / 60 * s.sr); fs.writeFileSync(P('olc.wav'), wav(s));
      const I = +/I:\s+(-?[\d.]+) LUFS\s+Threshold/s.exec(await run('ffmpeg', ['-hide_banner', '-nostats', '-i', P('olc.wav'), '-af', 'ebur128', '-f', 'null', '-']))?.[1], gain = Number.isFinite(I) ? Math.min(2.5, 10 ** ((-13.5 - I) / 20)) : 1;
      fs.writeFileSync(P('1.wav'), wav(s, at, 1, gain)); fs.writeFileSync(P('3.wav'), wav(s, at, 3, gain));
      await run('ffmpeg', ['-y', '-v', 'error', '-framerate', `${fps}`, '-i', P('%04d.png'), '-vf', 'scale=trunc(iw/2)*2:trunc(ih/2)*2:out_color_matrix=bt709:out_range=tv,format=yuv420p', '-c:v', 'libx264', '-crf', kind === 'video' ? '16' : '20', '-preset', 'slow', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', P('v.mp4')]);
      const mux = (w, k, out) => run('ffmpeg', ['-y', '-v', 'error', '-stream_loop', `${k - 1}`, '-i', P('v.mp4'), '-i', P(w), '-map', '0:v', '-map', '1:a', '-c:v', 'copy', '-c:a', 'aac', '-b:a', '256k', '-t', `${n / 60 * k}`, '-movflags', '+faststart', path.join(CIKTI, out)]);
      await mux('1.wav', 1, name + '.mp4'); job.file = name + '.mp4';
      if (kind === 'video') { await mux('3.wav', 3, name + '-3x.mp4'); fs.writeFileSync(path.join(CIKTI, name + '.json'), JSON.stringify(a, null, 1)); }
    }
    job.state = 'bitti'; job.done = job.total; job.step = 'Bitti';
  } catch (e) { job.state = job.cancel ? 'iptal' : 'hata'; job.error = String(e.message || e); }
  job.sec = Math.round((Date.now() - job.t0) / 1000);
  fs.rmSync(dir, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 }); // yalnızca bu işin ara kareleri
}
const status = () => { if (!job) return { state: 'bos' }; const { cancel, t0, t1, ...j } = job; if (j.state === 'calisiyor' && t1 && j.done > 1) j.eta = Math.round((Date.now() - t1) / (j.done - 1) * (j.total - j.done) / 1000); return { ...j, sec: j.sec ?? Math.round((Date.now() - t0) / 1000) }; };
const list = () => fs.readdirSync(CIKTI).filter((f) => /^kafa-[\w-]+\.(png|mp4)$/.test(f)).map((f) => ({ f, t: fs.statSync(path.join(CIKTI, f)).mtimeMs })).sort((a, b) => b.t - a.t).slice(0, 12).map((x) => x.f);

function sendFile(req, res, file) {
  let st; try { st = fs.statSync(file); } catch { res.writeHead(404).end(); return; }
  const h = { 'Content-Type': TYPES[path.extname(file)], 'Accept-Ranges': 'bytes', 'Cache-Control': 'no-store' }, m = /^bytes=(\d+)-(\d*)$/.exec(req.headers.range || '');
  if (m && +m[1] < st.size) { const a = +m[1], b = m[2] ? Math.min(+m[2], st.size - 1) : st.size - 1; res.writeHead(206, { ...h, 'Content-Range': `bytes ${a}-${b}/${st.size}`, 'Content-Length': b - a + 1 }); fs.createReadStream(file, { start: a, end: b }).pipe(res); } else { res.writeHead(200, { ...h, 'Content-Length': st.size }); fs.createReadStream(file).pipe(res); }
}
const server = http.createServer((req, res) => {
  const json = (o, c = 200) => res.writeHead(c, { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store' }).end(JSON.stringify(o));
  if (!ORIGIN.includes('http://' + req.headers.host)) return json({ error: 'host' }, 403);
  const url = decodeURI(req.url.split('?')[0]);
  if (req.method === 'GET') {
    if (PAGES[url]) return sendFile(req, res, path.join(__dirname, PAGES[url]));
    if (url === '/api/durum') return json({ job: status(), files: list() });
    const m = /^\/cikti\/(kafa-[\w-]+\.(?:png|mp4))$/.exec(url); return m ? sendFile(req, res, path.join(CIKTI, m[1])) : json({ error: 'yok' }, 404);
  }
  // Başka bir site bu sunucuya iş veremesin.
  if (req.method !== 'POST' || !ORIGIN.includes(req.headers.origin) || !/^application\/json/.test(req.headers['content-type'] || '')) return json({ error: 'izin yok' }, 403);
  let body = ''; req.on('data', (d) => { body += d; if (body.length > 1e4) req.destroy(); }).on('end', () => {
    let d; try { d = JSON.parse(body || '{}'); } catch { return json({ error: 'json' }, 400); }
    if (url === '/api/is') { if (job?.state === 'calisiyor') return json({ error: 'Önceki iş sürüyor' }, 409); if (!['kare', 'hareket', 'video'].includes(d.kind)) return json({ error: 'tür' }, 400); start(d.kind, clean(d.ayar)); return json(status()); }
    if (url === '/api/iptal') { if (job?.state === 'calisiyor') { job.cancel = true; proc?.kill(); } return json(status()); }
    if (url === '/api/klasor') { spawn('explorer.exe', [CIKTI], { detached: true, stdio: 'ignore' }).unref(); return json({ ok: 1 }); }
    json({ error: 'yok' }, 404);
  });
});
const open = () => process.argv.includes('--open') && spawn('cmd', ['/c', 'start', '', ORIGIN[0]], { detached: true, stdio: 'ignore', windowsHide: true }).unref();
server.on('error', (e) => { if (e.code === 'EADDRINUSE') { console.log('Stüdyo zaten açık.'); open(); } else { console.error(e.message); process.exitCode = 1; } });
server.listen(PORT, '127.0.0.1', () => { console.log(`Kafa Stüdyosu: ${ORIGIN[0]}\nBu pencereyi kapatırsan render durur.`); open(); });
for (const s of ['SIGINT', 'SIGTERM', 'SIGHUP']) process.on(s, () => { proc?.kill(); process.exit(); });
