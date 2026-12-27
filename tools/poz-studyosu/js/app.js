// Poz Stüdyosu arayüzü.
(function () {
  const { W, GROUND, ANKLE, clamp } = Poz, $ = (id) => document.getElementById(id), KEY = 'poz-studyosu-1';
  const copy = (o) => JSON.parse(JSON.stringify(o));
  const fresh = (id) => { const { loop, fps, frames, cloth, keys } = PozPresets[id]; return copy({ loop, fps, frames, cloth: { ...Poz.CLOTH, ...cloth }, keys }); };
  const blank = () => ({ v: 1, move: 'run2', look: { pixel: false, xray: false, onion: true, dress: true, head: true, feet: true, eyes: true, handles: true, turn: true }, size: 1024, pixelSize: 64, anims: Object.fromEntries(Object.keys(PozPresets).map((k) => [k, fresh(k)])) });
  const valid = (s) => s && s.v === 1 && s.anims && Object.keys(PozPresets).every((k) => !s.anims[k] || (s.anims[k].keys && s.anims[k].frames > 0));
  // İlk sürümün hazır hareketleri: kullanıcı dokunmadıysa yenisiyle değişir, dokunduysa pozları korunur.
  const OLD = {"run":1395534555,"walk":1419609238,"idle":3206665487,"jump":561860858,"fall":2854577791,"land":2879123886,"dash":853845097,"swing":3145387232};
  const hash = (t) => { let x = 5381; for (let i = 0; i < t.length; i++) x = (x * 33 ^ t.charCodeAt(i)) >>> 0; return x; };
  const upgrade = (s) => { let added = false; for (const k in PozPresets) { const a = s.anims[k]; if (!a) { s.anims[k] = fresh(k); if (!added || k === 'crouch') s.move = k; added = true; } else if (hash(JSON.stringify(a)) === OLD[k]) s.anims[k] = fresh(k); else a.cloth = { ...Poz.CLOTH, ...a.cloth }; } if (!PozPresets[s.move]) s.move = 'run2'; return s; };
  let st = blank(), cur = 0, playing = false, frames = [], clip = null, past = [], future = [], drag = null, scroll = 0;
  try { const s = JSON.parse(localStorage.getItem(KEY)); if (valid(s)) st = upgrade(s); } catch { /* bozuk kayıt: varsayılanla başla */ }
  const A = () => st.anims[st.move], say = (t) => { $('status').textContent = t; };
  const store = () => { try { localStorage.setItem(KEY, JSON.stringify(st)); } catch { say('Tarayıcı kaydedemedi. "Projeyi kaydet" ile dosyaya al.'); } };
  const mark = () => { past.push(JSON.stringify(st)); if (past.length > 80) past.shift(); future = []; };
  const jump = (from, to) => { if (!from.length) return; to.push(JSON.stringify(st)); st = JSON.parse(from.pop()); cur = Math.min(cur, A().frames - 1); refresh(true); };

  // --- çizim ---
  let cache = new Map();
  const opts = (S, extra) => ({ ...st.look, S, ...(PozPresets[st.move].noEyes ? { eyes: false } : {}), ...extra });
  const pic = (i, S, extra = {}) => { const k = i + '|' + S + JSON.stringify(extra); if (!cache.has(k)) cache.set(k, PozDraw.frame(frames[i], opts(S, extra))); return cache.get(k); };
  const view = () => { const b = $('box'), w = b.clientWidth, h = b.clientHeight, s = Math.max(4, Math.floor(Math.min(w / 58, h / 60))); return { w, h, s, x: Math.round(w / 2 - 32 * s), y: Math.round(h / 2 - 33 * s) }; };
  function handles() {
    const f = frames[cur], l = f.drape.legs;
    return [
      { id: 'head', p: [f.pose.hx + f.pose.lean, f.pose.hy - 12], c: '#ff51de', t: 'Kafa: yana eğ, yukarı aşağı ez ya da uzat' },
      { id: 'hem', p: f.drape.hemMid, c: '#ff6736', t: 'Etek: yana savur, yukarı kaldır' },
      { id: 'hip', p: [f.pose.hx, f.pose.hy], c: '#FCAE04', t: 'Kalça: bütün gövdeyi taşır, ayaklar yerinde kalır' },
      { id: 'kf', p: l.f.knee, c: '#597DCE', t: 'Uzak diz' }, { id: 'ff', p: l.f.foot, c: '#597DCE', t: 'Uzak ayak' },
      { id: 'kn', p: l.n.knee, c: '#fff8e6', t: 'Yakın diz' }, { id: 'fn', p: l.n.foot, c: '#fff8e6', t: 'Yakın ayak' },
    ];
  }
  function stage() {
    const v = view(), c = $('stage'), r = window.devicePixelRatio || 1;
    if (c.width !== Math.round(v.w * r) || c.height !== Math.round(v.h * r)) { c.width = Math.round(v.w * r); c.height = Math.round(v.h * r); c.style.width = v.w + 'px'; c.style.height = v.h + 'px'; }
    const g = c.getContext('2d'); g.setTransform(r, 0, 0, r, 0, 0); g.clearRect(0, 0, v.w, v.h);
    const scene = PozPresets[st.move].scene, gy = v.y + GROUND * v.s, rot = st.look.turn !== false ? frames[cur].pose.rot : 0; g.fillStyle = '#33424f';
    if (scene === 'push') { g.fillRect(0, gy, v.w, v.h); g.fillRect(v.x + Poz.WALL * v.s, 0, v.w, v.h); }
    if (scene === 'wall') g.fillRect(v.x + Poz.WALL * v.s, 0, v.w, v.h); else if (scene === 'ledge') g.fillRect(0, gy, v.x + Poz.LEDGE * v.s, v.h); else if (!scene) g.fillRect(0, gy, v.w, v.h);
    g.fillStyle = '#5d7488'; const step = 12 * v.s, off = (((scene === 'wall' ? v.y + scroll * v.s : v.x - scroll * v.s)) % step + step) % step, thick = Math.max(3, v.s * 0.6);
    if (scene === 'wall') for (let y = off - step; y < v.h; y += step) g.fillRect(v.x + Poz.WALL * v.s, y, thick, 3 * v.s);
    else if (!scene) for (let x = off - step; x < v.w; x += step) g.fillRect(x, gy, 3 * v.s, thick);
    // Yerçekimi oku: takla başlayınca yön değişir.
    if (scene === 'flip') { const up = cur > 0, x = v.x + 3 * v.s, y = v.h / 2, h = 9 * v.s * (up ? -1 : 1), a = 2.6 * v.s; g.fillRect(x - v.s * 0.5, Math.min(y - h / 2, y + h / 2), v.s, Math.abs(h)); g.beginPath(); g.moveTo(x - a, y + h / 2); g.lineTo(x + a, y + h / 2); g.lineTo(x, y + h / 2 + (up ? -a : a) * 1.3); g.fill(); }
    const put = (i, a, extra) => { g.globalAlpha = a; g.imageSmoothingEnabled = !st.look.pixel; g.drawImage(pic(i, st.look.pixel ? 1 : 12, extra), v.x, v.y, W * v.s, W * v.s); g.globalAlpha = 1; };
    const n = A().frames;
    if (st.look.onion && !playing) { const prev = cur ? cur - 1 : A().loop ? n - 1 : -1; if (prev >= 0 && prev !== cur) put(prev, 0.22, { xray: false, eyes: false }); }
    put(cur, 1);
    if (playing || !st.look.handles) return;
    const l = frames[cur].drape.legs, P = (b) => { const p = Poz.turn(b, rot); return [v.x + p[0] * v.s, v.y + p[1] * v.s]; };
    for (const [k, col] of [['f', '#597DCE'], ['n', '#fff8e6']]) for (const [w, s] of [[5, '#140C1C'], [2.5, col]]) { g.beginPath(); [l[k].hip, l[k].knee, l[k].foot].forEach((p, i) => g[i ? 'lineTo' : 'moveTo'](...P(p))); g.lineWidth = w; g.strokeStyle = s; g.lineJoin = 'round'; g.stroke(); }
    for (const h of handles()) { const [x, y] = P(h.p); g.beginPath(); g.arc(x, y, drag && drag.id === h.id ? 11 : 8, 0, 7); g.fillStyle = h.c; g.fill(); g.lineWidth = 2.5; g.strokeStyle = '#140C1C'; g.stroke(); }
  }
  const thumb = (c, i) => { c.width = c.height = 128; const g = c.getContext('2d'); g.imageSmoothingEnabled = !st.look.pixel; g.drawImage(pic(i, st.look.pixel ? 1 : 4, { xray: false }), 0, 0, 128, 128); };
  function film() {
    const a = A(), el = $('film');
    if (el.children.length !== a.frames) el.innerHTML = Array.from({ length: a.frames }, (_, i) => `<button type="button" data-i="${i}"><canvas></canvas><span></span></button>`).join('');
    [...el.children].forEach((b, i) => { b.className = a.keys[i] ? '' : 'auto'; b.setAttribute('aria-pressed', i === cur); b.lastChild.textContent = i + 1 + (a.keys[i] ? ' ana' : ' oto'); thumb(b.firstChild, i); });
    $('auto').disabled = !a.keys[cur] || Object.keys(a.keys).length < 2; $('paste').disabled = !clip; $('undo').disabled = !past.length; $('redo').disabled = !future.length;
  }
  const strips = {}; for (const k in PozSprites.strips) { const im = new Image(); im.onload = () => pair(); im.src = PozSprites.strips[k].src; strips[k] = im; }
  function pair() {
    const name = PozPresets[st.move].strip, n = PozSprites.strips[name].n, g = $('old').getContext('2d'), h = $('new').getContext('2d');
    g.imageSmoothingEnabled = false; g.clearRect(0, 0, 192, 192); g.drawImage(strips[name], (cur % n) * 64, 0, 64, 64, 0, 0, 192, 192);
    h.imageSmoothingEnabled = !st.look.pixel; h.clearRect(0, 0, 192, 192); h.drawImage(pic(cur, st.look.pixel ? 1 : 12, { xray: false }), 0, 0, 192, 192);
  }
  function rebuild() { frames = Poz.build(A(), PozSprites, {}); cache = new Map(); }
  function refresh(panels) { rebuild(); film(); if (panels) side(); stage(); pair(); store(); }

  // --- poz düzenleme ---
  const edit = () => { const a = A(); if (!a.keys[cur]) a.keys[cur] = Poz.poseAt(a.keys, cur, a.frames, a.loop); return a.keys[cur] = Poz.pose(a.keys[cur]); };
  const r1 = (v) => Math.round(v * 10) / 10;
  function move(id, q, d) {
    const grow = A().cloth.grow, bone = A().cloth.bone + grow / 2, k = edit(), s = d.start;
    if (id === 'hip') { k.hx = r1(clamp(q[0], 20, 44)); k.hy = r1(clamp(q[1] + grow, 38, 53)); }
    else if (id === 'fn' || id === 'ff') { const c = id[1]; k[c + 'x'] = r1(clamp(q[0], 6, 58)); k[c + 'y'] = r1(clamp(q[1], 38, ANKLE)); }
    else if (id === 'kn' || id === 'kf') { const o = Poz.dragKnee({ ...k, hy: k.hy - grow }, id[1], q, bone); for (const n in o) k[n] = r1(o[n]); }
    else if (id === 'hem') { k.sway = r1(clamp(s.sway + (q[0] - d.from[0]) * 1.3, -16, 16)); k.lift = r1(clamp(s.lift + d.from[1] - q[1], -1, 8)); }
    else { k.lean = r1(clamp(s.lean + q[0] - d.from[0], -6, 6)); k.squash = Math.round(clamp(s.squash + (d.from[1] - q[1]) / 24, 0.7, 1.3) * 100) / 100; }
  }
  const spot = (e) => { const b = $('stage').getBoundingClientRect(), v = view(); return Poz.turn([(e.clientX - b.left - v.x) / v.s, (e.clientY - b.top - v.y) / v.s], st.look.turn === false ? 0 : -frames[cur].pose.rot); };
  const hit = (q) => { const v = view(); let best = null, bd = 18 / v.s; for (const h of handles().reverse()) { const d = Math.hypot(h.p[0] - q[0], h.p[1] - q[1]); if (d < bd) { bd = d; best = h; } } return best; };
  $('stage').addEventListener('pointerdown', (e) => {
    if (playing) { toggle(); return; } if (!st.look.handles) return;
    const q = spot(e), h = hit(q); if (!h) return;
    mark(); $('stage').setPointerCapture(e.pointerId); drag = { id: h.id, from: q, grab: [h.p[0] - q[0], h.p[1] - q[1]], start: Poz.pose(edit()) }; say(h.t); stage();
  });
  $('stage').addEventListener('pointermove', (e) => {
    const q = spot(e);
    if (!drag) { const h = !playing && st.look.handles && hit(q); $('stage').style.cursor = h ? 'grab' : 'default'; if (h) say(h.t); return; }
    const own = drag.id === 'hem' || drag.id === 'head';
    move(drag.id, own ? q : [q[0] + drag.grab[0], q[1] + drag.grab[1]], drag); rebuild(); stage();
  });
  const drop = () => { if (drag) { drag = null; refresh(true); } };
  $('stage').addEventListener('pointerup', drop); $('stage').addEventListener('pointercancel', drop);
  $('stage').addEventListener('dblclick', (e) => { const h = hit(spot(e)); if (h && h.id[0] === 'k') { mark(); const k = edit(), b = h.id[1] + 'b'; k[b] = k[b] < 0 ? 1 : -1; refresh(true); say('Diz yönü çevrildi.'); } });

  // --- paneller ---
  function slider(box, label, get, set, min, max, step, live) {
    const id = 's' + Math.random().toString(36).slice(2, 8), d = document.createElement('div'); d.className = 'row';
    d.innerHTML = `<label for="${id}">${label}</label><input type="range" id="${id}" min="${min}" max="${max}" step="${step}"><output>${r2(get())}</output>`;
    const i = d.children[1]; i.value = get(); let held = false;
    i.addEventListener('input', () => { if (!held) { mark(); held = true; } set(+i.value); d.lastChild.textContent = r2(+i.value); if (live) live(); else { rebuild(); stage(); } });
    i.addEventListener('change', () => { held = false; refresh(false); }); $(box).append(d);
  }
  const NOTES = { flip: 'Oyun bu dönüşü kodla yapıyor: çizimi oyuna koyacaksan "Dönüşü çiz"i kapat, yoksa karakter iki kez döner. Arkadan görünüş olduğu için gözler çizilmez.',
    crouch: 'Oyun çömelirken gövdeyi zaten eziyor: bu çizimi oyuna koyarsan koddaki ezme kapatılmalı.' };
  const r2 = (v) => Math.round(v * 100) / 100;
  const press = (box, label, on, fn, title) => { const b = document.createElement('button'); b.type = 'button'; b.className = 'small'; b.textContent = label; if (title) b.title = title; b.setAttribute('aria-pressed', on); b.onclick = fn; $(box).append(b); };
  const hint = (box, t) => { const p = document.createElement('p'); p.className = 'hint'; p.textContent = t; $(box).append(p); };
  function side() {
    const a = A(), c = a.cloth; for (const x of ['look', 'cloth', 'pose', 'time']) $(x).replaceChildren();
    for (const [k, t] of [['pixel', 'Pixel art'], ['xray', 'Röntgen'], ['onion', 'Önceki kare'], ['handles', 'Tutamaçlar'], ['dress', 'Elbise'], ['feet', 'Bacaklar'], ['head', 'Kafa ve taç'], ['eyes', 'Gözler'], ...(Object.values(a.keys).some((k) => k.rot) ? [['turn', 'Dönüşü çiz']] : [])]) press('look', t, st.look[k], () => { mark(); st.look[k] = !st.look[k]; refresh(true); });
    hint('look', 'PNG, burada açık olan parçalarla ve seçili görünümle iner. Gözler oyunda ayrı bir parça.' + (NOTES[st.move] ? ' ' + NOTES[st.move] : ''));
    const size = document.createElement('div'); size.className = 'two'; size.id = 'size'; size.style.marginTop = '8px'; $('look').append(size);
    for (const s of st.look.pixel ? [64, 512, 1024] : [512, 1024, 2048]) press('size', s + ' px', outSize() === s, () => { st[st.look.pixel ? 'pixelSize' : 'size'] = s; store(); side(); }, 'İnen PNG\'de bir karenin boyu');
    slider('cloth', 'Etek boyu', () => c.len, (v) => { c.len = v; }, 7, 16, 0.5);
    slider('cloth', 'Bolluk', () => c.full, (v) => { c.full = v; }, 6.5, 18, 0.5);
    slider('cloth', 'Gecikme', () => c.lag, (v) => { c.lag = v; }, 0, 1, 0.05);
    slider('cloth', 'Esneme', () => c.bounce, (v) => { c.bounce = v; }, 0, 2, 0.05);
    slider('cloth', 'Kıvrım', () => c.fold, (v) => { c.fold = v; }, 0, 2, 0.05);
    slider('cloth', 'Bacak boyu', () => c.bone, (v) => { c.bone = v; }, 5, 9, 0.1);
    slider('cloth', 'Bacak gölgesi', () => c.leg, (v) => { c.leg = v; }, 0, 2, 0.05);
    slider('cloth', 'Boyu uzat', () => c.grow, (v) => { c.grow = v; }, 0, 6, 0.5);
    const k = frames[cur].pose, set = (n, f = (v) => v) => (v) => { edit()[n] = f(v); };
    slider('pose', 'Etek savrulma', () => k.sway, set('sway'), -16, 16, 0.5); slider('pose', 'Etek kalkma', () => k.lift, set('lift'), -1, 8, 0.5);
    slider('pose', 'Kafa eğimi', () => k.lean, set('lean'), -6, 6, 0.5); slider('pose', 'Ez / uzat', () => k.squash, set('squash'), 0.7, 1.3, 0.01); slider('pose', 'Dönme', () => k.rot, set('rot'), -360, 360, 1); slider('pose', 'Taç savrulma', () => k.crown, set('crown'), -0.4, 0.4, 0.02); slider('pose', 'Taç yüksekliği', () => k.hat, set('hat'), -3, 12, 0.5);
    slider('pose', 'Bakış, yan', () => k.look, set('look'), -3, 3, 0.5); slider('pose', 'Bakış, dikey', () => k.gaze, set('gaze'), -3, 3, 0.5); slider('pose', 'Göz kapağı', () => k.lid, set('lid'), 0, 1, 0.05);
    slider('time', 'Kare sayısı', () => a.frames, (v) => { a.frames = v; if (!Object.keys(a.keys).some((i) => +i < v)) a.keys[0] = {}; cur = Math.min(cur, v - 1); }, 2, 16, 1);
    slider('time', 'Kare / saniye', () => a.fps, (v) => { a.fps = v; }, 4, 60, 1);
    const d = document.createElement('div'); d.className = 'two'; d.id = 'loop'; $('time').append(d); press('loop', 'Başa sar', a.loop, () => { mark(); a.loop = !a.loop; refresh(true); });
    [...$('moves').children].forEach((b) => b.setAttribute('aria-pressed', b.dataset.m === st.move));
  }
  const pick = (i) => { cur = (i + A().frames) % A().frames; film(); side(); stage(); pair(); };
  for (const id in PozPresets) { const b = document.createElement('button'); b.type = 'button'; b.dataset.m = id; b.innerHTML = `<canvas width="104" height="104"></canvas><span>${PozPresets[id].name}<small>${PozPresets[id].note}</small></span>`; b.onclick = () => { st.move = id; cur = 0; scroll = 0; refresh(true); }; $('moves').append(b); b.firstChild.getContext('2d').drawImage(PozDraw.frame(Poz.build(fresh(id), PozSprites)[{ idle: 0, jump: 2, hop: 5, chain: 1, chainB: 1, land: 1, crouch: 3, climb: 1, swingF: 6, swingB: 3, look: 3, hat: 7, yawn: 5, push: 2, skid: 1, tired: 5, slide: 1, sling: 4, edge: 2, flip: 3 }[id] ?? (/^(run|walk)/.test(id) ? 4 : 1)], { S: 4, eyes: !PozPresets[id].noEyes }), 0, 0, 104, 104); }
  $('film').addEventListener('click', (e) => { const b = e.target.closest('[data-i]'); if (b) { if (playing) toggle(); pick(+b.dataset.i); } });

  // --- oynatma ---
  let last = 0;
  function tick(t) {
    if (!playing) return;
    const a = A(), gap = 1000 / a.fps, end = !a.loop && cur === a.frames - 1 ? gap * 4 : gap;
    if (t - last >= end) { last = t; cur = (cur + 1) % a.frames; scroll += PozPresets[st.move].speed; stage(); pair(); [...$('film').children].forEach((b, i) => b.setAttribute('aria-pressed', i === cur)); }
    requestAnimationFrame(tick);
  }
  function toggle() { playing = !playing; $('play').textContent = playing ? 'Durdur' : 'Oynat'; if (playing) { last = performance.now(); requestAnimationFrame(tick); } else { film(); side(); } stage(); }
  $('play').onclick = toggle;

  // --- düğmeler ---
  $('undo').onclick = () => jump(past, future); $('redo').onclick = () => jump(future, past);
  $('copy').onclick = () => { clip = copy(frames[cur].pose); clip.hy += A().cloth.grow; film(); say(`${cur + 1}. karenin pozu kopyalandı.`); };
  $('paste').onclick = () => { mark(); A().keys[cur] = copy(clip); refresh(true); };
  $('swap').onclick = () => { mark(); const k = edit(), hx = k.hx; const n = [k.nx - hx + 1.5, k.ny, k.nb], f = [k.fx - hx - 1.5, k.fy, k.fb]; [k.nx, k.ny, k.nb] = [hx - 1.5 + f[0], f[1], f[2]]; [k.fx, k.fy, k.fb] = [hx + 1.5 + n[0], n[1], n[2]]; refresh(true); say('Yakın ve uzak bacak yer değiştirdi.'); };
  $('auto').onclick = () => { mark(); delete A().keys[cur]; refresh(true); say('Bu kare artık komşu ana karelerden hesaplanıyor.'); };
  $('revert').onclick = () => { mark(); st.anims[st.move] = fresh(st.move); cur = 0; refresh(true); say('Hazır haline döndü. Geri ile vazgeçebilirsin.'); };
  function outSize() { return st.look.pixel ? st.pixelSize || 64 : st.size; }
  const down = (blob, name) => { const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = name; document.body.append(a); a.click(); a.remove(); setTimeout(() => URL.revokeObjectURL(a.href), 4000); };
  const NAMES = { run2: 'kosu-2', run: 'kosu', walk: 'yuruyus', idle: 'durma', jump: 'ziplama', hop: 'yerinde-ziplama', chain: 'seri-ziplama', chainB: 'seri-ziplama-obur-ayak', fall: 'dusme', land: 'inis', dash: 'dash', dashUF: 'dash-yukari-capraz', dashU: 'dash-yukari', dashDF: 'dash-asagi-capraz', dashD: 'dash-asagi', crouch: 'comelme', climb: 'tirmanma', swingF: 'sallanma-one', swingB: 'sallanma-geri', look: 'bekleme-bakinma', hat: 'bekleme-tac', yawn: 'bekleme-esneme', push: 'duvari-itme', skid: 'donus-kaymasi', tired: 'duvarda-yorulma', slide: 'duvardan-kayma', sling: 'sapan', edge: 'ucurum-kenari', flip: 'yercekimi-donusu' };
  function png(all) {
    // Tarayıcılar 16384 pikselden geniş tuvali çizemez; kare boyu sığana kadar yarılanır.
    let size = outSize(); if (all) while (size * A().frames > 16384) size /= 2;
    const o = opts(size / 64), c = all ? PozDraw.strip(frames, o) : PozDraw.frame(frames[cur], o);
    const name = `barda-${NAMES[st.move]}${all ? '' : '-' + (cur + 1)}${st.look.pixel ? '-pixel' : ''}-${size}.png`;
    c.toBlob((b) => { if (!b) return say('PNG oluşturulamadı. Daha küçük boyut dene.'); down(b, name); say(`${name} indi${size < outSize() ? '. Şerit sığsın diye kareler küçüldü' : ''}.`); });
  }
  $('one').onclick = () => png(false); $('all').onclick = () => png(true);
  $('save').onclick = () => down(new Blob([JSON.stringify(st)], { type: 'application/json' }), 'barda-pozlar.json');
  $('open').onchange = async (e) => { const f = e.target.files[0]; e.target.value = ''; if (!f) return; try { const s = JSON.parse(await f.text()); if (!valid(s)) throw 0; mark(); st = upgrade(s); cur = 0; refresh(true); say('Proje açıldı.'); } catch { say('Bu dosya bir Poz Stüdyosu projesi değil.'); } };
  addEventListener('keydown', (e) => {
    const k = e.key.toLowerCase();
    if (e.ctrlKey && (k === 'z' || k === 'y')) { e.preventDefault(); (k === 'y' || e.shiftKey ? $('redo') : $('undo')).click(); return; }
    if (e.target.matches('input,label') || e.ctrlKey) return;
    if (k === ' ' && !e.target.matches('button')) { e.preventDefault(); toggle(); } if (!playing && k === 'arrowright') pick(cur + 1); if (!playing && k === 'arrowleft') pick(cur - 1);
  });
  new ResizeObserver(() => { if (frames.length) stage(); }).observe($('box'));
  refresh(true); say('Yuvarlakları sürükle. Kesik çerçeveli kareler ana karelerden otomatik hesaplanır.');
})();
