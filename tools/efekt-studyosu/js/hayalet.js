// Hayalet görünümü: aynı hareketi üç panelde oynatır. Hayalet zamanda biraz önde ya da geride; hayaletin efektleri her panelde başka netlikte.
(function () {
  const S = window.STUDIO, { PALETTES } = CORE, { at } = MOVE, $ = (id) => document.getElementById(id), KEY = 'efekt-studyosu-hayalet-v1';
  // Oyundaki GhostVisualSettings renkleri ve oyunda bağlı olan onaylı efektler.
  const ROLES = { rakip: '#18a3c8', kayit: '#3a3746' }, CROWN = [[255, 255, 88], [215, 188, 23], [184, 159, 16]];
  const APPROVED = {"kosu":{"style":"cizgi","size":1.35,"count":7,"life":1.25,"spread":0.85,"hard":0.45,"copies":0,"pal":4,"seed":675},"inis":{"style":"cizgi","size":1,"count":3,"life":1.2,"spread":1.1,"hard":1,"copies":0,"pal":4,"seed":620},"sert":{"style":"cizgi","size":1.35,"count":6,"life":1.25,"spread":1.4,"hard":0,"copies":0,"pal":1,"seed":827},"dogma":{"style":"kagit","size":1.25,"count":5,"life":1.1,"spread":0.65,"hard":0.3,"copies":0,"pal":4,"seed":234},"zipla":{"style":"cizgi","size":0.95,"count":5,"life":0.95,"spread":0.75,"hard":0.35,"copies":0,"pal":4,"seed":892},"donus":{"style":"cizgi","size":1.35,"count":4,"life":1.1,"spread":1.3,"hard":0.55,"copies":0,"pal":4,"seed":441},"dashp":{"style":"kagit","size":1.15,"count":3,"life":1.1,"spread":1.2,"hard":0.95,"copies":0,"pal":4,"seed":491},"dashi":{"style":"kagit","size":1.1,"count":4,"life":1.3,"spread":1.1,"hard":0.65,"copies":0,"pal":0,"seed":654},"hyper":{"style":"firca","size":0.95,"count":8,"life":0.95,"spread":0.95,"hard":0.1,"copies":2,"pal":2,"seed":52},"sekme":{"style":"cizgi","size":0.95,"count":4,"life":0.95,"spread":1.05,"hard":0.15,"copies":0,"pal":7,"seed":597},"salla":{"style":"kagit","size":1.15,"count":7,"life":0.85,"spread":0.8,"hard":0.9,"copies":3,"pal":1,"seed":155},"birak":{"style":"cizgi","size":1.25,"count":7,"life":1.1,"spread":1.45,"hard":0.75,"copies":0,"pal":1,"seed":59},"sapanp":{"style":"kagit","size":0.9,"count":2,"life":1.4,"spread":1,"hard":0.65,"copies":0,"pal":1,"seed":746},"sapani":{"style":"kurdele","size":1.4,"count":6,"life":1.35,"spread":1,"hard":0.5,"copies":0,"pal":1,"seed":165},"carpma":{"style":"cizgi","size":1.4,"count":2,"life":1.15,"spread":1,"hard":0.45,"copies":0,"pal":1,"seed":447},"dzipla":{"style":"cizgi","size":1.15,"count":4,"life":0.85,"spread":0.95,"hard":0.3,"copies":0,"pal":4,"seed":272},"hizli":{"style":"kagit","size":0.95,"count":9,"life":1.5,"spread":1,"hard":0,"copies":0,"pal":0,"seed":493},"pad":{"style":"kagit","size":0.75,"count":3,"life":0.5,"spread":1.1,"hard":0.45,"copies":2,"pal":0,"seed":761}};
  const QUIET = ['donus', 'birak', 'dogma']; // yarışta bilgi vermeyenler
  const BASE = [
    { id: 'silik', ad: 'Daha silik', alpha: 0.3, width: 0.55, life: 0.5, flat: true },
    { id: 'onerilen', ad: 'Önerilen', alpha: 0.55, width: 0.75, life: 0.65, flat: true },
    { id: 'net', ad: 'Daha net', alpha: 0.9, width: 1, life: 1, flat: false },
  ];
  const DIALS = [['alpha', 'Görünürlük', 0.1, 1], ['width', 'Boy', 0.3, 1.2], ['life', 'Süre', 0.3, 1.2]];
  let role = 'rakip', lead = 0.2, pick = '', forms = BASE.map((f) => ({ ...f }));
  try { const d = JSON.parse(localStorage.getItem(KEY)); if (d) { role = ROLES[d.role] ? d.role : role; lead = Number.isFinite(d.lead) ? d.lead : lead; pick = d.pick || ''; forms = BASE.map((f, i) => { const o = { ...f }; for (const [k] of DIALS) if (d.forms[i][k] > 0) o[k] = d.forms[i][k]; return o; }); } } catch { /* bozuk kayıt: ilk değerler */ }
  const save = () => { try { localStorage.setItem(KEY, JSON.stringify({ role, lead, pick, forms })); } catch { /* yer yok */ } };
  const mix = (a, b, k) => '#' + [1, 3, 5].map((i) => Math.round(parseInt(a.slice(i, i + 2), 16) * (1 - k) + parseInt(b.slice(i, i + 2), 16) * k).toString(16).padStart(2, '0')).join('');

  // Düz renk gövde, sarı taç, gözler, kâğıt kenar.
  const bodies = new Map();
  function body(r) {
    const p = S.pose(r), key = role; let m = bodies.get(p); if (!m) bodies.set(p, m = {}); if (m[key]) return m[key];
    const w = p.raw.width, h = p.raw.height, flat = S.mk(w, h), g = flat.getContext('2d'), out = S.mk(w, h), o = out.getContext('2d');
    g.drawImage(S.tint(p.raw, ROLES[role]), 0, 0);
    const src = p.body.getContext('2d').getImageData(0, 0, w, h), px = g.getImageData(0, 0, w, h);
    for (let i = 0; i < src.data.length; i += 4) if (src.data[i + 3] > 128 && CROWN.some((c) => Math.hypot(c[0] - src.data[i], c[1] - src.data[i + 1], c[2] - src.data[i + 2]) < 57)) for (let k = 0; k < 4; k++) px.data[i + k] = src.data[i + k];
    g.putImageData(px, 0, 0); p.eyes(g); S.outline(o, flat, 1.8, CORE.PAPER); o.drawImage(flat, 0, 0); return m[key] = out;
  }

  const layer = S.mk(1080, 405), lg = layer.getContext('2d');
  // Tek renkte mürekkep çizgiler boşluk olur; yoksa kurdelenin telleri ve bulutların kıvrımı düz lekeye karışır.
  let cut = false;
  for (const k of ['strokeStyle', 'fillStyle']) { const d = Object.getOwnPropertyDescriptor(CanvasRenderingContext2D.prototype, k); Object.defineProperty(lg, k, { get() { return d.get.call(this); }, set(v) { d.set.call(this, v); this.globalCompositeOperation = cut && k === 'strokeStyle' && v === CORE.INK ? 'destination-out' : 'source-over'; } }); }
  function ghost(c, m, t, form) {
    if (t < 0 || t > m.T) return; const r = at(m, t); cut = form.flat;
    lg.setTransform(1, 0, 0, 1, 0, 0); lg.globalCompositeOperation = 'source-over'; lg.globalAlpha = 1; lg.clearRect(0, 0, layer.width, layer.height); lg.setTransform(c.getTransform());
    const list = EFFECTS.filter((f) => f.move === m.id && fx(f.id) && !(form.flat && QUIET.includes(f.id))).sort((a, b) => (b.kind === 'iz') - (a.kind === 'iz'));
    for (const f of list) {
      const p = { ...fx(f.id), life: fx(f.id).life * form.life, copies: form.flat ? 0 : fx(f.id).copies }, e = { ...f };
      if (f.kind === 'iz') e.w = f.w * form.width; else e.scale = f.scale * form.width;
      const old = PALETTES[p.pal], ink = ROLES[role]; PALETTES[p.pal] = { ...old, c: [ink, mix(ink, '#fff8e6', 0.65), mix(ink, '#fff8e6', 0.3)] };
      lg.save(); try { S.effect(lg, m, e, p, t); } finally { PALETTES[p.pal] = old; lg.restore(); }
    }
    lg.setTransform(1, 0, 0, 1, 0, 0); if (form.flat) { lg.fillStyle = ROLES[role]; lg.globalCompositeOperation = 'source-in'; lg.fillRect(0, 0, layer.width, layer.height); }
    c.save(); c.setTransform(1, 0, 0, 1, 0, 0); c.globalAlpha = form.alpha; c.drawImage(layer, 0, 0); c.restore();
    if (r.hide) return; if (r.rope) for (const [x, y] of r.rope) for (const [w, col] of [[0.34, CORE.PAPER], [0.24, ROLES[role]]]) { c.beginPath(); c.moveTo(r.x, r.y + 0.75); c.lineTo(x, y); c.lineWidth = w; c.strokeStyle = col; c.stroke(); }
    S.put(c, body(r), r);
  }
  const fx = (id) => S.state.sel[id] || APPROVED[id];
  const view = { w: 24, x: (r) => r.x - 9, y: (r, h) => Math.max(-1.1, r.y + 1 - h * 0.55) };
  const canvases = [];
  const G = window.GHOST = {
    on: false, approved: APPROVED, get pick() { return pick; }, get forms() { return forms; },
    draw(m, t) { const mine = EFFECTS.filter((f) => f.move === m.id && fx(f.id)).sort((a, b) => (b.kind === 'iz') - (a.kind === 'iz')).map((f) => [f, fx(f.id)]); canvases.forEach((cv, i) => S.scene(cv, m, t, view, mine, false, (c) => ghost(c, m, t + lead, forms[i]))); $('scrub').value = t / m.T * 1000; },
    show(on) { G.on = on; document.body.classList.toggle('ghost', on); $('ghost').setAttribute('aria-pressed', on); S.ui(); if (on) $('status').textContent = 'Renkli olan sensin. Soldan hareketi, üstten hayaletin yerini değiştir.'; },
  };
  const slider = (name, min, max, value, set) => { const l = document.createElement('label'), i = document.createElement('input'), o = document.createElement('output'), show = () => { o.textContent = (+i.value).toFixed(2).replace('.', ','); }; Object.assign(i, { type: 'range', min, max, step: 0.05, value }); i.oninput = () => { set(+i.value); show(); save(); S.ui(); }; show(); l.append(name, i, o); return l; };
  function build() {
    const box = $('ghosts'), top = document.createElement('div'); top.className = 'top'; box.textContent = ''; canvases.length = 0;
    for (const [id, ad] of [['rakip', 'Rakip'], ['kayit', 'Kendi kaydın']]) { const b = document.createElement('button'); b.type = 'button'; b.textContent = ad; b.setAttribute('aria-pressed', role === id); b.onclick = () => { role = id; save(); build(); S.ui(); }; top.append(b); }
    top.append(slider('Hayalet geride / önde (sn)', -0.5, 0.5, lead, (v) => { lead = v; })); const reset = document.createElement('button'); reset.type = 'button'; reset.textContent = 'İlk ayarlara dön'; reset.onclick = () => { forms = BASE.map((f) => ({ ...f })); save(); build(); S.ui(); }; top.append(reset); box.append(top);
    for (const f of forms) { const fig = document.createElement('figure'), cv = S.mk(1080, 290), cap = document.createElement('figcaption'), h = document.createElement('h2'), b = document.createElement('button'); cv.setAttribute('role', 'img'); cv.setAttribute('aria-label', f.ad); h.textContent = f.ad; cap.append(h); for (const [k, ad, a, z] of DIALS) cap.append(slider(ad, a, z, f[k], (v) => { f[k] = v; })); b.type = 'button'; b.className = 'pick'; b.textContent = pick === f.id ? 'Seçildi' : 'Bunu seç'; b.setAttribute('aria-pressed', pick === f.id); b.onclick = () => { pick = pick === f.id ? '' : f.id; save(); build(); S.ui(); }; cap.append(b); fig.append(cv, cap); box.append(fig); canvases.push(cv); }
  }
  build(); $('ghost').onclick = () => G.show(!G.on);
})();
