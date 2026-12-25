// Efekt Stüdyosu arayüzü: sahne, seçenek kartları, sürgüler, kayıt ve dışa aktarma.
(function () {
  const { INK, PAPER, PALETTES, STYLES, LIMITS, fit, random, mutate, drawPuff, drawBurst, drawTrail, rings, WAVES, clamp, rnd } = CORE, { at, sample, DT } = MOVE;
  const $ = (id) => document.getElementById(id), mk = (w, h) => Object.assign(document.createElement('canvas'), { width: w, height: h });
  const KEY = 'efekt-studyosu-v1', U = 45, FX = Object.fromEntries(EFFECTS.map((e) => [e.id, e])), styleName = (id) => STYLES.find((s) => s.id === id).ad;
  const DIALS = { size: 'Boy', count: 'Miktar', life: 'Süre', spread: 'Yayılma', hard: 'Sertlik', copies: 'Gövde kopyası' }, RING = { size: 'Güç', count: 'Dalga sayısı', life: 'Süre', spread: 'Dalga genişliği', hard: 'Yaylanma', copies: '' };
  let state = { sel: {}, ok: {} }, cur = 'tut', filter = '', cards = [], past = [], t = 0, clock = 0, playing = !matchMedia('(prefers-reduced-motion: reduce)').matches, slow = false, today = false, tour = false, crt = true, blue = false, img = {}, bg;

  /* ---- Barda: her poz bir kez çizilir, sonra önbellekten gelir ---- */
  const PX = 1 / 24, CW = 128, CH = 112, OX = 32, OY = 32, cache = new Map();
  function pose(r) {
    const s = SPRITES.strips[r.k], loop = r.k === 'kosu' || r.k === 'durma' || r.k === 'dusme', f = loop ? Math.floor(r.f) % s.n : clamp(Math.floor(r.f), 0, s.n - 1), hang = !!r.rope, key = r.k + f + hang;
    if (cache.has(key)) return cache.get(key);
    const raw = mk(CW, CH), g = raw.getContext('2d'); g.imageSmoothingEnabled = false;
    const hand = (n, x, y, fl) => { const im = img[n], w = im.width * 0.5, h = im.height * 0.5; g.save(); g.translate(OX + x, OY + y); if (fl) g.scale(-1, 1); g.imageSmoothingEnabled = true; g.drawImage(im, -w / 2, -h / 2, w, h); g.restore(); };
    const sw = Math.sin(f / 8 * Math.PI * 2) * 9, H = { kosu: [[20 - sw, 44, 0], [44 + sw, 43, 0]], dash: [[10, 40, 1], [13, 49, 1]], sapan: [[56, 36, 0], [54, 45, 0]], 'duvardan-kayma': [[50, 22, 0], [50, 34, 0]], ziplama: [[12, 46, 1], [52, 46, 0]], inis: [[8, 48, 1], [56, 48, 0]] }[r.k] || [[12, 32, 1], [52, 32, 0]];
    const hn = r.k === 'sapan' ? 'yumruk' : 'acik'; if (!hang) hand(hn, ...H[0]);
    const body = mk(CW, CH), b = body.getContext('2d'); b.drawImage(img[r.k], f * 64, 0, 64, 64, OX, OY, 64, 64); g.drawImage(body, 0, 0);
    const eyes = (q) => { for (const e of [0, 9.4]) for (const [n, z] of [['eb', 13.2 * 0.83], ['ey', 13.2]]) q.drawImage(img[n], Math.round(OX + 32.7 + e + s.ex[f] - z / 2), Math.round(OY + 33 - s.ey[f] - z / 2), Math.round(z), Math.round(z)); }; eyes(g);
    if (!hang) hand(hn, ...H[1]);
    const full = mk(CW, CH), o = full.getContext('2d'); outline(o, raw, 2.2, INK); outline(o, raw, 1.1, PAPER); o.drawImage(raw, 0, 0);
    const res = { full, body, raw, eyes }; cache.set(key, res); return res;
  }
  const tmp = mk(CW, CH), tg = tmp.getContext('2d');
  function tint(src, c) { tg.globalCompositeOperation = 'source-over'; tg.clearRect(0, 0, CW, CH); tg.drawImage(src, 0, 0); tg.globalCompositeOperation = 'source-in'; tg.fillStyle = c; tg.fillRect(0, 0, CW, CH); return tmp; }
  function outline(g, src, r, c) { tint(src, c); for (let i = 0; i < 16; i++) g.drawImage(tmp, Math.cos(i / 8 * Math.PI) * r, Math.sin(i / 8 * Math.PI) * r); }
  const copies = new Map();
  function flat(src, c) { const k = c; let m = copies.get(src); if (!m) copies.set(src, m = {}); if (!m[k]) { const o = mk(CW, CH), g = o.getContext('2d'); outline(g, src, 2, INK); outline(g, src, 1.1, PAPER); g.drawImage(tint(src, c), 0, 0); m[k] = o; } return m[k]; }
  function put(g, im, r) { g.save(); g.translate(r.x, r.y); if (r.up) { g.translate(0, 1.9); g.scale(1, -1); } g.scale(r.flip ? -PX : PX, -PX); g.imageSmoothingEnabled = false; g.drawImage(im, -CW / 2, -(OY + 60)); g.restore(); }
  const bit = (g, n, x, y, z) => { g.save(); g.translate(x, y); g.scale(1, -1); g.drawImage(img[n], -z / 2, -z / 2 * img[n].height / img[n].width, z, z * img[n].height / img[n].width); g.restore(); };
  function barda(g, r) { if (r.hide) return; if (r.rope) for (const [x, y] of r.rope) { for (const [w, c] of [[0.42, INK], [0.36, PAPER], [0.28, INK], [0.2, '#ff6736']]) { g.beginPath(); g.moveTo(r.x, r.y + 0.75); g.lineTo(x, y); g.lineWidth = w; g.strokeStyle = c; g.stroke(); } } put(g, pose(r).full, r); if (r.rope) for (const [x, y] of r.rope) bit(g, 'yumruk', x, y, 0.95); }

  /* ---- sahne ---- */
  function ground(w, h) { const c = mk(w * U, h * U), g = c.getContext('2d'); g.fillStyle = blue ? '#71baea' : '#f2efe8'; g.fillRect(0, 0, c.width, c.height); g.globalAlpha = blue ? 0.2 : 1;
    for (let i = 0; i < w * 1.6; i++) { g.save(); g.translate(rnd(i) * c.width, rnd(i + 50) * c.height); g.rotate((rnd(i + 90) - 0.5) * 0.5); g.fillStyle = ['#f3c5ca', '#f7e7c8', '#a6dbd4', '#d9bfd0', '#c9c6c0'][i % 5]; const z = (0.3 + rnd(i + 20) * 0.55) * U; if (i % 9 === 4) { g.beginPath(); g.moveTo(0, -z * 2); g.lineTo(z * 2, z); g.lineTo(-z * 1.6, z); g.fill(); } else g.fillRect(-z / 2, -z / 2, z, z); g.restore(); } return c; }
  function world(g, m, x0, w, y0, h) {
    g.save(); g.scale(1, -1); g.imageSmoothingEnabled = true; g.drawImage(bg, 0, -13, 36, 14); g.restore();
    const nodes = m.node ? [m.node] : m.id === 'sapan' ? [[1.4, 7], [7.6, 7]] : []; for (const [x, y] of nodes) halo(g, x, y);
    g.fillStyle = '#cd9d6d'; g.fillRect(x0, -3, w, 3); g.fillStyle = '#ee73c1'; g.fillRect(x0, -0.3, w, 0.3); for (let i = Math.floor(x0 * 3); i < (x0 + w) * 3; i++) g.fillRect(i / 3, -0.42 - 0.16 * rnd(i), 1 / 6, 0.4); g.fillStyle = INK; g.fillRect(x0, -0.07, w, 0.07);
    for (const [x] of m.walls || []) { g.fillStyle = '#cd9d6d'; g.fillRect(x, 0, 12, 14); g.fillStyle = INK; g.fillRect(x, 0, 0.07, 14); }
    if (m.pad) { g.fillStyle = INK; g.fillRect(m.pad - 1.1, 0, 2.2, 0.35); g.fillStyle = '#fcae04'; g.fillRect(m.pad - 1, 0.06, 2, 0.23); }
    for (const [x, y] of nodes) ball(g, x, y);
  }
  // Oyundaki node: 1 birimlik sarı top, arkasında 10 halka (UI_CircularRings, RampTex_10Rings).
  const HALO = ['#f1e6c7', '#ff5104', '#fcae04', '#888c03', '#289aa4', '#eeeac7', '#04586c', '#fc1e00', '#ee7284', '#362d70'];
  const own = (fx) => fx.kind === 'dalga' || fx.kind === 'fikir'; // kendi çizimi olan nesneler: stil, renk ve PNG yok
  let waves = [];
  function halo(g, x, y) { const R = rings(waves); HALO.forEach((c, i) => { g.globalAlpha = Math.min(1, 1 - Math.max(0, (i + 0.5) / 10 - 0.4) / 0.6); g.beginPath(); g.arc(x, y, R[i], 0, 7); g.arc(x, y, i ? R[i - 1] : 0, 7, 0, true); g.fillStyle = c; g.fill(); }); g.globalAlpha = 1; }
  function ball(g, x, y) { g.beginPath(); g.arc(x, y, 0.5, 0, 7); g.fillStyle = '#f1d421'; g.fill(); }
  function effect(g, m, fx, p, t) {
    const life = fx.life * p.life; if (own(fx)) return; // halo() ya da NESNE çizer
    if (fx.kind === 'iz') { const sp = m.spans[fx.id]; if (!sp) return;
      if (p.copies) { const c = PALETTES[p.pal].c, T = sp[1] - sp[0]; for (let i = 0; i < p.copies; i++) { const s = sp[0] + Math.min(T, 0.6) * (i + 0.35) / p.copies, a = (t - s) / (life * 1.1); if (a < 0 || a >= 1) continue; const r = at(m, s); g.globalAlpha = a < 0.6 ? 1 : (1 - a) / 0.4; put(g, flat(pose(r).body, c[(i + 1) % 3]), r); g.globalAlpha = 1; } }
      return drawTrail(g, sample(m, fx, t, life), p, fx.w); }
    for (const e of m.events) if (e.fx === fx.id) { const q = (t - e.t) / life; if (q < 0 || q >= 1) continue; shot(g, fx, p, q, e); }
  }
  function shot(g, fx, p, q, e) { for (const s of fx.mirror ? [1, -1] : [1]) { g.save(); g.translate(e.x, e.y); g.rotate(e.rot); g.scale(e.dir * s * fx.scale, fx.scale); if (fx.kind === 'toz') { if (fx.mirror) g.translate(0.2, 0); drawPuff(g, q, p); } else drawBurst(g, q, p); g.restore(); } }
  // Oyundaki bugünkü efektlerin yaklaşığı.
  function now(g, m, t) {
    const sq = (x, y, z, a, c, r) => { g.save(); g.translate(x, y); g.rotate(r); g.globalAlpha = a; g.fillStyle = c; g.fillRect(-z / 2, -z / 2, z, z); g.restore(); };
    if (m.id === 'kosu') for (let i = 0; i < 160; i++) { const s = i / 77, a = (t - s) / (0.3 + 0.2 * rnd(i)); if (a >= 0 && a < 1) sq(at(m, s).x - 0.3 + rnd(i + 2) * 0.6, 0.1 + rnd(i + 4) * 0.25 + a * 0.3, (0.1 + 0.2 * rnd(i + 9)) * (1 - a), 1 - a, '#93908f', rnd(i) * 3); }
    for (const e of m.events) if (['zipla', 'inis', 'sert', 'sekme'].includes(e.fx)) for (let i = 0; i < 12; i++) { const a = (t - e.t) / (0.25 + 0.2 * rnd(i)); if (a >= 0 && a < 1) sq(e.x + (rnd(i + 3) - 0.5) * 2.4 * a, 0.12 + (e.fx === 'sekme' ? e.y - 0.5 : 0) + rnd(i + 5) * 0.25 * a, (0.2 + 0.18 * rnd(i + 7)) * (1 - a), 1 - a, e.fx === 'zipla' || e.fx === 'sekme' ? '#aaa7a5' : '#9c7f73', 0); }
    for (const id of ['dashi', 'salla']) { const tr = sample(m, FX[id], t, 0.25); for (let i = 1; i < tr.length; i++) { const k = 1 - tr[i].age; g.beginPath(); g.moveTo(tr[i - 1].x, tr[i - 1].y); g.lineTo(tr[i].x, tr[i].y); g.lineWidth = 0.75 * k; g.strokeStyle = `rgba(${213 * k},${213 - 91 * k},${196 + 24 * k},${k})`; g.stroke(); } }
    const sp = m.spans.dashi; if (sp) for (let s = sp[0]; s < sp[1]; s += 0.05) { const a = (t - s) / 0.5; if (a >= 0 && a < 1) { const r = at(m, s); g.globalAlpha = 1 - a; put(g, tint(pose(r).body, '#8080ff'), r); g.globalAlpha = 1; } }
  }
  const low = mk(540, 203), lg = low.getContext('2d'), big = mk(1080, 405), bgx = big.getContext('2d');
  // under: karakterin ve efektlerinin arkasına çizilecekler (hayalet görünümü).
  function scene(cv, m, t, view, list, old, under) {
    const c = crt ? bgx : cv.getContext('2d'), W = cv.width, H = cv.height, u = W / view.w, h = H / u, r = at(m, t), x0 = clamp(view.x(r), 0, Math.max(0, m.len - view.w)), y0 = view.y ? view.y(r, h) : -1.1;
    c.setTransform(1, 0, 0, 1, 0, 0); c.globalAlpha = 1; c.clearRect(0, 0, W, H); c.setTransform(u, 0, 0, -u, -x0 * u, (h + y0) * u);
    waves = []; for (const [fx, p] of list) if (fx.kind === 'dalga') for (const e of m.events) if (e.fx === fx.id) waves.push([(t - e.t) / (fx.life * p.life), p, fx.dir]);
    world(c, m, x0, view.w, y0, h); { const o = list.find(([fx]) => fx.kind === 'fikir'); NESNE.draw(c, m, t, r, o && o[1], img); } if (under) under(c); if (old) now(c, m, t); for (const [fx, p] of list) { c.save(); effect(c, m, fx, p, t); c.restore(); } barda(c, r);
    if (crt) { const w = Math.round(W * 22.5 / u), k = Math.round(H * 22.5 / u), g = cv.getContext('2d'), ww = Math.min(540, w), kk = Math.min(203, k); lg.imageSmoothingEnabled = true; lg.drawImage(big, 0, 0, W, H, 0, 0, ww, kk); g.imageSmoothingEnabled = false; g.drawImage(low, 0, 0, ww, kk, 0, 0, W, H); g.fillStyle = 'rgba(29,26,36,.1)'; const s = H / kk; for (let y = s / 2; y < H; y += s) g.fillRect(0, y, W, s / 2); }
  }
  const wide = { w: 24, x: (r) => r.x - 12 }, tall = { w: 32, x: () => 0, y: () => -0.7 }; // tall: node'un halkaları görünsün
  // Kart penceresi: tek vuruşta efektin yeri, izde karakterin arkası.
  function near(fx) { const m = MOVES[fx.move]; if (fx.view) return { w: fx.view[2], x: () => fx.view[0], y: () => fx.view[1] }; if (fx.kind === 'iz') { const back = { dashi: 6, hyper: 7, sapani: 8, salla: 5.5 }[fx.id] || 5; return { w: 10.5, x: (r) => r.x - back, y: (r, h) => Math.max(-1.1, r.y + 1 - h * (fx.id === 'pad' ? 0.75 : 0.5)) }; } const e = m.events.find((v) => v.fx === fx.id); return { w: 8.5, x: () => e.x - 4.25, y: (r, h) => Math.max(-1.1, e.y - h / 2) }; }
  function window_(fx, p) { const m = MOVES[fx.move], life = fx.life * p.life; if (fx.kind === 'iz') { const [a, b] = m.spans[fx.id]; return [Math.max(0, a - 0.15), Math.min(m.T, b + life + 0.15)]; } const es = m.events.filter((v) => v.fx === fx.id), a = es[fx.id === 'kosu' ? 1 : 0].t; return [Math.max(0, a - 0.2), Math.min(m.T, a + life + 0.3)]; }
  const moveOf = () => MOVES[FX[cur].move];
  // Dünya sahnelerinde karakterin kendi efektleri de görünür: seçilmişse o, yoksa oyundaki onaylı hali.
  const guest = (m, f) => m.world && f.move !== m.id && (m.spans[f.id] || m.events.some((e) => e.fx === f.id)), use = (m, f) => (f.move === m.id || guest(m, f)) && (state.sel[f.id] || (guest(m, f) && window.GHOST && GHOST.approved[f.id]));
  const chosen = (m) => EFFECTS.filter((f) => use(m, f)).sort((a, b) => (b.kind === 'iz') - (a.kind === 'iz')).map((f) => [f, use(m, f)]);
  function draw() {
    const m = moveOf(); if (window.GHOST && GHOST.on) return GHOST.draw(m, t); scene($('stage'), m, t, m.id === 'node' || m.tall ? tall : wide, today ? [] : chosen(m), today); $('scrub').value = t / m.T * 1000;
    cards.forEach((c) => { const [a, b] = window_(FX[cur], c.p); scene(c.cv, m, a + clock % (b - a), near(FX[cur]), [[FX[cur], c.p]]); });
  }

  /* ---- arayüz ---- */
  const same = (a, b) => a && b && JSON.stringify(a) === JSON.stringify(b);
  const say = (s) => { $('status').textContent = s; };
  function store() { try { localStorage.setItem(KEY, JSON.stringify(state)); } catch { say('Tarayıcı kaydı dolu, projeyi dosyaya kaydet.'); } }
  function change(p) { past.push(JSON.stringify(state)); if (past.length > 80) past.shift(); if (p) state.sel[cur] = fit(p); else delete state.sel[cur]; delete state.ok[cur]; today = false; store(); ui(); }
  function deal(from, again) { const k = FX[cur].kind, list = []; if (k === 'fikir') NESNE.IDEAS[cur].forEach((_, i) => list.push(fit({ size: 1, pal: i }))); else if (k === 'dalga') for (let i = 0; i < 8; i++) list.push(from || again ? { ...mutate(from || fit(WAVES[i].p), k), count: clamp((from ? from.count : WAVES[i].p.count) + (Math.random() < 0.25 ? 1 : 0), 1, 3) } : fit(WAVES[i].p)); else if (from) { for (let i = 0; i < 8; i++) list.push(mutate(from, k)); } else for (let i = 0; i < 8; i++) list.push(random(filter || STYLES[i].id, k)); const box = $('cards'); box.textContent = ''; clock = 0;
    cards = list.map((p) => { const b = document.createElement('button'), cv = mk(320, 180); b.type = 'button'; b.append(cv, k === 'fikir' ? 'ABC'[p.pal] + ' · ' + NESNE.IDEAS[cur][p.pal] : k !== 'dalga' ? styleName(p.style) : from || again ? 'Seçenek ' + (list.indexOf(p) + 1) : WAVES[list.indexOf(p)].ad); b.onclick = () => change(p); box.append(b); return { p, cv, b }; }); ui(); }
  function open(id) { cur = id; t = Math.max(0, window_(FX[id], fit({}))[0] - 0.2); deal(); }
  function ui() {
    const p = state.sel[cur], ring = FX[cur].kind === 'dalga', idea = FX[cur].kind === 'fikir', plain = own(FX[cur]), press = (id, v) => $(id).setAttribute('aria-pressed', !!v);
    document.querySelectorAll('#list button').forEach((b) => { const id = b.dataset.id; b.setAttribute('aria-pressed', id === cur); b.className = state.ok[id] ? 'done' : state.sel[id] ? 'try' : ''; b.title = state.ok[id] ? 'Onaylandı' : state.sel[id] ? 'Seçildi, onaylanmadı' : 'Boş'; b.setAttribute('aria-label', FX[id].ad + ': ' + b.title); });
    document.querySelectorAll('#styles button').forEach((b) => b.setAttribute('aria-pressed', b.dataset.id === filter)); cards.forEach((c) => c.b.setAttribute('aria-pressed', idea ? !!p && p.pal === c.p.pal : !!same(c.p, p)));
    $('name').textContent = FX[cur].ad + (p && !plain ? ': ' + styleName(p.style) : idea && p ? ': ' + NESNE.IDEAS[cur][p.pal] : ''); for (const k in LIMITS) { const i = $('d-' + k); i.disabled = !p; i.previousElementSibling.firstChild.textContent = (ring ? RING : idea ? { ...DIALS, size: 'Güç' } : DIALS)[k]; i.max = ring && k === 'count' ? 3 : LIMITS[k][1]; i.parentElement.hidden = (k === 'copies' && FX[cur].kind !== 'iz') || (idea && !['size', 'life'].includes(k)); if (p) { i.value = p[k]; i.previousElementSibling.lastElementChild.textContent = p[k]; } }
    document.querySelectorAll('#pals button').forEach((b, i) => { b.disabled = !p; b.setAttribute('aria-pressed', !!p && p.pal === i); });
    for (const id of ['similar', 'ok', 'one', 'none']) $(id).disabled = !p; $('one').hidden = $('styles').hidden = $('pals').hidden = $('pals').previousElementSibling.hidden = plain; $('similar').hidden = $('other').hidden = idea; $('ok').textContent = state.ok[cur] ? 'Onayı kaldır' : 'Onayla'; $('undo').disabled = !past.length; $('png').disabled = !Object.keys(state.ok).length;
    $('play').textContent = playing ? 'Durdur' : 'Oynat'; press('slow', slow); press('today', today); press('tour', tour); press('crt', crt); press('blue', blue);
    const n = Object.keys(state.ok).length; say(p ? `${n} / ${EFFECTS.length} onaylı` : 'Kartlardan birini seç; sahnede ve sürgülerde açılır.'); draw();
  }
  function build() {
    let g = ''; for (const e of [...EFFECTS].sort((a, b) => !!MOVES[b.move].world - !!MOVES[a.move].world)) { if (e.g !== g) { g = e.g; $('list').append(Object.assign(document.createElement('h3'), { textContent: g })); } const b = document.createElement('button'); b.type = 'button'; b.dataset.id = e.id; b.append(document.createElement('i'), e.ad); b.onclick = () => { tour = false; open(e.id); }; $('list').append(b); }
    for (const s of [{ id: '', ad: 'Her stilden bir tane' }, ...STYLES]) { const b = document.createElement('button'); b.type = 'button'; b.dataset.id = s.id; b.textContent = s.ad; b.onclick = () => { filter = s.id; deal(); }; $('styles').append(b); }
    for (const k in LIMITS) { const [a, z, s] = LIMITS[k], l = document.createElement('label'); l.innerHTML = `<span>${DIALS[k]}<b></b></span><input type="range" id="d-${k}" min="${a}" max="${z}" step="${s}">`; $('dials').append(l); $('d-' + k).oninput = (e) => { const v = +e.target.value; if (!l.drag) { past.push(JSON.stringify(state)); l.drag = 1; } state.sel[cur] = fit({ ...state.sel[cur], [k]: v }); delete state.ok[cur]; today = false; ui(); }; $('d-' + k).onchange = () => { l.drag = 0; store(); }; }
    PALETTES.forEach((p, i) => { const b = document.createElement('button'); b.type = 'button'; b.title = p.ad; b.setAttribute('aria-label', p.ad); p.c.forEach((c) => { const s = document.createElement('b'); s.style.background = c; b.append(s); }); b.onclick = () => change({ ...state.sel[cur], pal: i }); $('pals').append(b); });
    $('similar').onclick = () => deal(state.sel[cur]); $('other').onclick = () => deal(null, true); $('none').onclick = () => change(null);
    $('ok').onclick = () => { past.push(JSON.stringify(state)); if (state.ok[cur]) delete state.ok[cur]; else state.ok[cur] = true; store(); ui(); };
    $('undo').onclick = () => { if (past.length) { state = JSON.parse(past.pop()); store(); ui(); } };
    $('play').onclick = () => { playing = !playing; ui(); }; $('slow').onclick = () => { slow = !slow; ui(); }; $('frame').onclick = () => { playing = false; t = (t + 1 / 60) % moveOf().T; clock += 1 / 60; ui(); };
    $('scrub').oninput = (e) => { playing = false; t = e.target.value / 1000 * moveOf().T; ui(); }; $('today').onclick = () => { today = !today; ui(); }; $('tour').onclick = () => { tour = !tour; playing = tour || playing; ui(); }; $('crt').onclick = () => { crt = !crt; ui(); }; $('blue').onclick = () => { blue = !blue; bg = ground(36, 14); ui(); };
    $('save').onclick = () => { down(new Blob([JSON.stringify({ tur: 'efekt-studyosu', surum: 1, ...state }, null, 1)], { type: 'application/json' }), 'efekt-projesi.json'); say('Proje indirildi.'); };
    $('load').onclick = () => $('open').click(); $('open').onchange = async (e) => { try { const d = JSON.parse(await e.target.files[0].text()); if (d.tur !== 'efekt-studyosu') throw 0; past.push(JSON.stringify(state)); state = clean(d); store(); ui(); } catch { say('Bu dosya bir Efekt Stüdyosu projesi değil.'); } e.target.value = ''; };
    $('png').onclick = exportAll;
    $('one').onclick = () => { const id = cur; sheet(id).toBlob((b) => { down(b, `efekt-${id}.png`); say(`efekt-${id}.png indirildi.`); }); };
  }
  const clean = (d) => { const s = { sel: {}, ok: {} }; for (const e of EFFECTS) if (d.sel && d.sel[e.id] && !(e.kind === 'fikir' && !NESNE.IDEAS[e.id][fit(d.sel[e.id]).pal])) { s.sel[e.id] = fit(d.sel[e.id]); if (d.ok && d.ok[e.id]) s.ok[e.id] = true; } return s; };
  function down(blob, name) { const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = name; a.click(); setTimeout(() => URL.revokeObjectURL(a.href), 5000); }

  /* ---- dışa aktarma: tek vuruş 4×3 karelik şerit (saydam), iz ayar + düz örnek resim ---- */
  const CELL = 384, PPU = 48, COLS = 4, FRAMES = 12;
  // Büyük efekt hücreden taşarsa çözünürlüğü düşürülür; kullanılan değer çıktıya yazılır.
  function spills(c) { const w = c.width, h = c.height, d = c.getContext('2d').getImageData(0, 0, w, h).data; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const a = x % CELL, b = y % CELL; if ((a === 0 || a === CELL - 1 || b === 0 || b === CELL - 1) && d[(y * w + x) * 4 + 3]) return true; } return false; }
  function sheet(id, p = state.sel[id]) { let c; for (const ppu of [48, 40, 32, 24, 18, 12]) { c = render(id, p, ppu); c.ppu = ppu; if (FX[id].kind === 'iz' || !spills(c)) break; } return c; }
  function render(id, p, ppu) {
    const fx = FX[id];
    if (fx.kind === 'iz') { const c = mk(768, 256), g = c.getContext('2d'), L = 12, tr = []; for (let i = 0; i <= 60; i++) tr.push({ x: 2 + L * i / 60, y: 2.67, age: 1 - i / 60, d: L * i / 60, v: 1 }); g.setTransform(PPU, 0, 0, -PPU, 0, 256); drawTrail(g, tr, p, fx.w); return c; }
    const c = mk(CELL * COLS, CELL * FRAMES / COLS), g = c.getContext('2d'); for (let i = 0; i < FRAMES; i++) { g.save(); g.beginPath(); g.rect((i % COLS) * CELL, Math.floor(i / COLS) * CELL, CELL, CELL); g.clip(); g.translate((i % COLS + 0.5) * CELL, (Math.floor(i / COLS) + 0.5) * CELL); g.scale(ppu, -ppu); shot(g, fx, p, i / FRAMES, { x: 0, y: 0, rot: 0, dir: 1 }); g.restore(); } return c;
  }
  async function exportAll() {
    const ids = Object.keys(state.ok), info = { tur: 'efekt-studyosu-cikti', surum: 1, efektler: [] };
    for (const id of ids) { const fx = FX[id], p = state.sel[id]; if (own(fx)) { info.efektler.push({ id, ad: fx.ad, tur: fx.kind, ...(fx.kind === 'dalga' ? { yon: fx.dir } : { fikir: NESNE.IDEAS[id][p.pal] }), sure: +(fx.life * p.life).toFixed(3), ayar: p }); continue; } const file = `efekt-${id}.png`, png = sheet(id); info.efektler.push({ id, ad: fx.ad, tur: fx.kind, dosya: file, ppu: png.ppu, sure: +(fx.life * p.life).toFixed(3), ...(fx.kind === 'iz' ? { genislik: +(2 * fx.w * p.size).toFixed(3) } : { kare: FRAMES, sutun: COLS, hucre: CELL }), renkler: PALETTES[p.pal].c, ayar: p }); await new Promise((r) => png.toBlob((b) => { down(b, file); setTimeout(r, 250); })); }
    down(new Blob([JSON.stringify(info, null, 1)], { type: 'application/json' }), 'efektler.json'); say(`${ids.length} efekt ve efektler.json indirildi.`);
  }

  let last = 0;
  function tick(n) { const dt = Math.min(0.05, (n - last) / 1000) * (slow ? 0.25 : 1); last = n; if (playing) { t += dt; clock += dt; if (t >= moveOf().T) { t = 0; if (tour) { const ids = Object.keys(MOVES), ok = ids.filter((i) => EFFECTS.some((e) => e.move === i)), k = ok[(ok.indexOf(FX[cur].move) + 1) % ok.length]; cur = EFFECTS.find((e) => e.move === k).id; deal(); } } draw(); } requestAnimationFrame(tick); }
  window.STUDIO = { get state() { return state; }, scene, effect, pose, put, tint, outline, mk, ui, open, deal, sheet, change, fx: FX, cards: () => cards, seek(s) { playing = false; t = s; ui(); }, clockTo(s) { playing = false; clock = s; draw(); } };
  const src = { ...SPRITES.parts }; for (const k in SPRITES.strips) src[k] = SPRITES.strips[k].src;
  Promise.all(Object.entries(src).map(([k, v]) => new Promise((ok) => { const i = new Image(); i.onload = () => { img[k] = i; ok(); }; i.src = v; }))).then(() => { try { state = clean(JSON.parse(localStorage.getItem(KEY)) || {}); } catch { /* bozuk kayıt: boş başla */ } bg = ground(36, 14); build(); open(cur); requestAnimationFrame(tick); });
})();
