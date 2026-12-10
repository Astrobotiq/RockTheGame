// Kapsül Stüdyosu: tuval, tutamaçlar, paneller. Model scene.js'te, çizim render.js'te.
import { createScene, addLayer, removeLayer, moveLayer, duplicate, pinHand, unpinHand, setSize, toJSON, fromJSON, history,
  getLayer, canvasPx, layerCenterPx, canvasToHero, heroToCanvas, heroHand, SIZES, HERO_UNITS } from './scene.js';
import { defaultPose, POSES, heroToBody, bodyToCrown, bodyToDress, clampSquash, CROWN_ANCHOR, DRESS_ANCHOR, HEAD, CROWN_PTS, DRESS_PTS, EXPRESSIONS, applyExpression } from './rig.js';
import { heroAnchors, eyeCenters, GLOVE_KINDS, GLOVE_LABELS, MOUTHS, MOUTH_LABELS, BROWS, BROW_LABELS } from './candy-draw.js';
import { LIBRARY, PALETTE, drawItem, SHARED_DEFS } from './library.js';
import { sceneInner, defsMarkup, esc } from './render.js';
import { exportPNG, svgBlob, saveFile, warmDownloads } from './export.js';
import { rot, sub, add, dist, angleOf, DEG, r2 } from './geom.js';

{
const $ = (id) => document.getElementById(id);
const stage = $('stage');
const KEY = 'capsule-studio-v1', POSEKEY = 'capsule-studio-poses';
const store = {
  get(k) { try { return localStorage.getItem(k); } catch { return null; } },
  set(k, v) { try { localStorage.setItem(k, v); return true; } catch { return false; } },
};
const clamp = (v, a, b) => Math.min(b, Math.max(a, v));
const norm = (a) => ((((a + 180) % 360) + 360) % 360) - 180;
const clone = (o) => JSON.parse(JSON.stringify(o));

function defaultScene() {
  const s = createScene('header');
  addLayer(s, { kind: 'logo', x: 0.22, y: 0.5, w: 0.8, h: 0.75 });
  addLayer(s, { kind: 'doodle', type: 'dCircle', x: 0.69, y: 0.15, w: 0.22, h: 0.22, stroke: '#FCAE04', opacity: 0.35 });
  addLayer(s, { kind: 'doodle', type: 'dZigzag', x: 0.5, y: 0.55, w: 0.3, h: 0.1, stroke: '#ff3d8b', opacity: 0.35 });
  addLayer(s, { kind: 'doodle', type: 'dTriangle', x: 0.965, y: 0.55, w: 0.14, h: 0.2, stroke: '#2bb5a6', opacity: 0.35 });
  addLayer(s, { kind: 'node', type: 'voidSpikes', x: 0.92, y: 0.95, w: 1.1, h: 0.3, rot: -28 });
  const n1 = addLayer(s, { kind: 'node', type: 'hookNode', x: 0.53, y: 0.2, w: 0.27, h: 0.27 });
  const n2 = addLayer(s, { kind: 'node', type: 'hookNode', x: 0.93, y: 0.15, w: 0.27, h: 0.27 });
  const h = addLayer(s, { kind: 'hero', x: 0.74, y: 0.6, h: 0.62, poseName: 'dualSwing' });
  pinHand(s, h, 'L', n1);
  const hero = getLayer(s, h), c = layerCenterPx(s, getLayer(s, n2));
  hero.pose.arms.R.hand = canvasToHero(s, hero, [c[0] - 38, c[1] + 34]);
  s.selected = h;
  return s;
}

const storageOk = store.set('capsule-studio-probe', '1');
try { localStorage.removeItem('capsule-studio-probe'); } catch {}
const scene = fromJSON(store.get(KEY)) || defaultScene();
// Eski sürüm pozları ayrı anahtarda tutuyordu: sahneye taşı.
try { const old = fromJSON(JSON.stringify({ v: scene.v, size: scene.size, layers: [], poses: JSON.parse(store.get(POSEKEY) || '{}') })); if (old) scene.poses = { ...old.poses, ...scene.poses }; } catch {}
if (store.get(POSEKEY) && store.set(KEY, toJSON(scene))) try { localStorage.removeItem(POSEKEY); } catch {}
const hist = history(scene);
const ui = { vector: false, vsel: null, safe: true, drag: null, pop: true, hoverNode: null, tab: 'pose', lastBind: -1, lastT: 0 };
const replaceScene = (s) => { const keep = scene.poses || {}; for (const k of Object.keys(scene)) delete scene[k]; Object.assign(scene, clone(s)); scene.poses = { ...keep, ...(s.poses || {}) }; ui.vsel = null; };

const status = (t) => { $('status').textContent = t; };
const K = () => canvasPx(scene).w / Math.max(1, stage.clientWidth);
function svgPt(e) {
  const m = stage.getScreenCTM();
  if (!m) return [0, 0];
  const p = new DOMPoint(e.clientX, e.clientY).matrixTransform(m.inverse());
  return [p.x, p.y];
}
const layerName = (l) => l.kind === 'hero' ? 'Kahraman' : l.kind === 'logo' ? 'Logo' : l.kind === 'text' ? 'Yazı: ' + (l.text || '') :
  (LIBRARY.find((i) => i.type === l.type)?.label || l.type);

// ---------------- Tuval ----------------
function fit() {
  const { w, h } = canvasPx(scene);
  const box = $('stagebox');
  const aw = box.clientWidth - 36, ah = box.clientHeight - 36;
  let s = Math.min(aw / w, ah / h);
  if (!(s > 0.05)) s = aw / w;
  stage.setAttribute('viewBox', `0 0 ${w} ${h}`);
  stage.style.width = Math.floor(w * s) + 'px';
  stage.style.height = Math.floor(h * s) + 'px';
}

function render(fast = false) {
  stage.innerHTML = defsMarkup(scene) + `<g id="root">${sceneInner(scene, { fast })}</g><g id="ov"${ui.pop ? ' class="ov-pop"' : ''}>${overlay()}</g>`;
  ui.pop = false;
  scheduleSave();
}

const hd = (type, key, p, fill, title, size = 7, square = false) => {
  const k = K(), r = size * k;
  const shape = square
    ? `<rect class="hd" data-h="${type}" data-k="${key}" x="${r2(p[0] - r)}" y="${r2(p[1] - r)}" width="${r2(2 * r)}" height="${r2(2 * r)}" fill="${fill}" stroke="#140C1C" stroke-width="${r2(2 * k)}">`
    : `<circle class="hd" data-h="${type}" data-k="${key}" cx="${r2(p[0])}" cy="${r2(p[1])}" r="${r2(r)}" fill="${fill}" stroke="#140C1C" stroke-width="${r2(2 * k)}">`;
  return shape + `<title>${esc(title)}</title></${square ? 'rect' : 'circle'}>`;
};
const line = (pts, color, dash, wdt = 1.5) => `<polyline points="${pts.map((p) => r2(p[0]) + ',' + r2(p[1])).join(' ')}" fill="none" stroke="${color}" stroke-width="${r2(wdt * K())}"${dash ? ` stroke-dasharray="${r2(5 * K())} ${r2(4 * K())}"` : ''} pointer-events="none"/>`;

function overlay() {
  const { w, h } = canvasPx(scene), k = K();
  let o = '';
  if (ui.safe) {
    const st = `fill="none" stroke="#140C1C" stroke-opacity=".45" stroke-width="${r2(1.5 * k)}" stroke-dasharray="${r2(8 * k)} ${r2(6 * k)}" pointer-events="none"`;
    const txt = (x, y, t) => `<text x="${r2(x)}" y="${r2(y)}" font-family="Inter,sans-serif" font-size="${r2(12 * k)}" fill="#140C1C" fill-opacity=".55" pointer-events="none">${t}</text>`;
    if (w > h) o += `<rect x="${r2(10 * k)}" y="${r2(10 * k)}" width="${r2(w * 0.42)}" height="${r2(h - 20 * k)}" ${st}/>` + txt(18 * k, 26 * k, 'logo alanı');
    else o += `<rect x="${r2(10 * k)}" y="${r2(10 * k)}" width="${r2(w - 20 * k)}" height="${r2(h * 0.28)}" ${st}/>` + txt(18 * k, 26 * k, 'logo alanı') +
      `<line x1="0" x2="${w}" y1="${r2(h * 0.1)}" y2="${r2(h * 0.1)}" ${st}/><line x1="0" x2="${w}" y1="${r2(h * 0.9)}" y2="${r2(h * 0.9)}" ${st}/>`;
  }
  if (ui.hoverNode) {
    const n = getLayer(scene, ui.hoverNode);
    if (n) { const c = layerCenterPx(scene, n); o += `<circle cx="${r2(c[0])}" cy="${r2(c[1])}" r="${r2(n.h * h * 0.36)}" fill="none" stroke="#FC1E00" stroke-width="${r2(3 * k)}" stroke-dasharray="${r2(6 * k)} ${r2(4 * k)}" pointer-events="none"/>`; }
  }
  const l = getLayer(scene, scene.selected);
  if (!l || l.hidden) return o;
  return o + (l.kind === 'hero' ? heroOverlay(l) : boxOverlay(l));
}

function boxOverlay(l) {
  const H = canvasPx(scene).h, k = K(), c = layerCenterPx(scene, l);
  const W2 = l.w * H / 2, H2 = l.h * H / 2;
  const P = (x, y) => add(c, rot([x, y], l.rot || 0));
  const corners = [P(-W2, -H2), P(W2, -H2), P(W2, H2), P(-W2, H2)];
  let o = line([...corners, corners[0]], '#FCAE04', false, 2.5);
  if (l.locked) return o;
  corners.forEach((q, i) => { o += hd('scale', i, q, '#fff8e6', 'Boyutlandır (Shift: oranı koru)', 6, true); });
  const top = P(0, -H2 - 30 * k);
  o += line([P(0, -H2), top], '#FCAE04', false, 2) + hd('rot', 0, top, '#FCAE04', 'Döndür (Shift: 15° adım)');
  return o;
}

function heroOverlay(l) {
  const pose = clone(l.pose);
  for (const s of ['L', 'R']) pose.arms[s].hand = heroHand(scene, l, s);
  const A = heroAnchors(pose);
  const C = (q) => heroToCanvas(scene, l, q);
  let o = '';
  if (l.locked) return o;
  if (ui.vector) {
    const cp = A.crownPts.map(C), dp = A.dressPts.map(C);
    o += line([...cp, cp[0]], '#FC1E00', true) + line([...dp, dp[0]], '#FC1E00', true);
    const sel = (part, i) => ui.vsel && ui.vsel.part === part && ui.vsel.i === i;
    cp.forEach((q, i) => { o += hd('cpt', i, q, sel('crown', i) ? '#FC1E00' : (pose.crown.pts[i][2] ? '#fff8e6' : '#FCAE04'), 'Taç noktası ' + (i + 1) + ' (çift tık: sivri/yumuşak)', sel('crown', i) ? 7 : 5, !pose.crown.pts[i][2]); });
    dp.forEach((q, i) => { o += hd('dpt', i, q, sel('dress', i) ? '#FC1E00' : (pose.dress.pts[i][2] ? '#fff8e6' : '#ff6736'), 'Elbise noktası ' + (i + 1) + ' (çift tık: sivri/yumuşak)', sel('dress', i) ? 7 : 5, !pose.dress.pts[i][2]); });
    return o;
  }
  for (const s of ['L', 'R']) {
    const sh = C(A.shoulders[s]), el = C(pose.arms[s].elbow), ha = C(pose.arms[s].hand);
    o += line([sh, el, ha], '#597DCE', true, 2);
  }
  const head = C([0, 0]), rh = C(A.rotHandle);
  o += line([head, rh], '#597DCE', false, 1.5);
  for (const s of ['L', 'R']) {
    const name = s === 'L' ? 'Sol' : 'Sağ';
    o += hd('elbow', s, C(pose.arms[s].elbow), '#FCAE04', name + ' dirsek');
    o += hd('hand', s, C(pose.arms[s].hand), l.pose.arms[s].pinnedTo ? '#fff8e6' : '#FC1E00', name + ' el (node üstüne bırak: tutunur)', 9);
  }
  o += hd('brot', 0, rh, '#597DCE', 'Gövdeyi döndür (Shift: 15° adım)', 8);
  o += hd('squash', 0, C(A.squash), '#597DCE', 'Ez / uzat', 6, true);
  o += hd('crown', 0, C(A.crownRot), '#FCAE04', 'Tacı döndür ve büyüt', 7);
  o += hd('hem', 0, C(A.hem), '#ff6736', 'Etek: yana çek savur, aşağı çek uzat', 7);
  o += hd('look', 0, C(A.look), '#ffffff', 'Bakış yönü', 6);
  o += hd('hscale', 0, C([0, 190]), '#140C1C', 'Kahramanı büyüt / küçült', 6, true);
  return o;
}

// ---------------- Sürükleme ----------------
function nearestNode(p) {
  const H = canvasPx(scene).h;
  let best = null, bd = Infinity;
  for (const n of scene.layers) {
    if (n.kind !== 'node' || n.type === 'voidSpikes' || n.hidden) continue;
    const d = dist(p, layerCenterPx(scene, n));
    if (d < Math.max(40 * K(), n.h * H * 0.4) && d < bd) { bd = d; best = n.id; }
  }
  return best;
}

function applyDrag(p, shift) {
  const d = ui.drag, l = getLayer(scene, scene.selected), C = canvasPx(scene);
  if (!l) return;
  if (d.type === 'move') {
    l.x = clamp(d.x0 + (p[0] - d.p0[0]) / C.w, -0.5, 1.5); l.y = clamp(d.y0 + (p[1] - d.p0[1]) / C.h, -0.5, 1.5); return;
  }
  if (d.type === 'scale') {
    const q = rot(sub(p, layerCenterPx(scene, l)), -(l.rot || 0));
    let w = Math.abs(q[0]) * 2 / C.h, h = Math.abs(q[1]) * 2 / C.h;
    if (shift || (l.kind === 'node' && l.type !== 'voidSpikes')) { const ratio = l.w / l.h; if (w / h > ratio) h = w / ratio; else w = h * ratio; }
    l.w = Math.max(0.02, w); l.h = Math.max(0.02, h); return;
  }
  if (d.type === 'rot') {
    let a = angleOf(sub(p, layerCenterPx(scene, l))) + 90;
    if (shift) a = Math.round(a / 15) * 15;
    l.rot = r2(norm(a)); return;
  }
  const P = l.pose, local = canvasToHero(scene, l, p), body = heroToBody(local, P), s = d.key;
  switch (d.type) {
    case 'hand': P.arms[s].pinnedTo = null; P.arms[s].hand = local; ui.hoverNode = nearestNode(p); break;
    case 'elbow': P.arms[s].elbow = local; break;
    case 'brot': { let a = angleOf(local) + 90; if (shift) a = Math.round(a / 15) * 15; P.rot = r2(norm(a)); break; }
    case 'squash': { const q = rot(local, -P.rot); P.squash = r2(clampSquash(-q[0] / (HEAD.rx + 34))); break; }
    case 'crown': {
      const top = heroAnchors(P).crownTopIndex, base = P.crown.pts[top], v = sub(body, CROWN_ANCHOR);
      P.crown.rot = r2(norm(angleOf(v) - angleOf(base))); P.crown.scale = r2(clamp(Math.hypot(v[0], v[1]) / Math.hypot(base[0], base[1]), 0.4, 2.5)); break;
    }
    case 'hem': {
      const q = rot(sub(body, DRESS_ANCHOR), -(P.dress.rot || 0));
      P.dress.length = r2(clamp(q[1] / 96, 0.3, 2.5)); P.dress.sway = r2(clamp(Math.atan2(q[0], q[1]) / DEG, -60, 60)); break;
    }
    case 'look': {
      const { c } = eyeCenters(P.face), mid = [(c[0][0] + c[1][0]) / 2, c[0][1]];
      P.face.look = [r2(clamp((body[0] - mid[0]) / 34, -1, 1)), r2(clamp((body[1] - mid[1]) / 34, -1, 1))]; break;
    }
    case 'hscale': l.h = r2(clamp(dist(p, layerCenterPx(scene, l)) * HERO_UNITS / (190 * C.h), 0.1, 3)); break;
    case 'cpt': { const q = bodyToCrown(P, body); P.crown.pts[s][0] = r2(q[0]); P.crown.pts[s][1] = r2(q[1]); break; }
    case 'dpt': { const q = bodyToDress(P, body); P.dress.pts[s][0] = r2(q[0]); P.dress.pts[s][1] = r2(q[1]); break; }
  }
}

stage.addEventListener('pointerdown', (e) => {
  if (e.button > 0) return;
  const p = svgPt(e);
  const h = e.target.closest('[data-h]');
  if (h) {
    const key = /^\d+$/.test(h.dataset.k) ? +h.dataset.k : h.dataset.k;
    if (e.detail === 2 && (h.dataset.h === 'cpt' || h.dataset.h === 'dpt')) {
      // Çift tık: render() tutamacı yeniden kurduğu için dblclick olayı tutamağa ulaşmıyor; burada yakala.
      const l = getLayer(scene, scene.selected);
      if (l) { const pts = h.dataset.h === 'cpt' ? l.pose.crown.pts : l.pose.dress.pts; hist.push(); pts[key][2] = pts[key][2] ? 0 : 1; render(); renderPanels(); }
      return;
    }
    ui.drag = { type: h.dataset.h, key, p0: p, pushed: false };
    if (h.dataset.h === 'cpt' || h.dataset.h === 'dpt') { ui.vsel = { part: h.dataset.h === 'cpt' ? 'crown' : 'dress', i: key }; renderPanels(); }
    stage.setPointerCapture(e.pointerId); e.preventDefault(); render(); return;
  }
  const g = e.target.closest('#root [data-id]');
  if (g) {
    const id = g.dataset.id;
    if (scene.selected !== id) { scene.selected = id; ui.pop = true; ui.vsel = null; renderPanels(); }
    const l = getLayer(scene, id);
    if (l && !l.locked) { ui.drag = { type: 'move', p0: p, x0: l.x, y0: l.y, pushed: false }; stage.setPointerCapture(e.pointerId); }
    render(); return;
  }
  if (scene.selected) { scene.selected = null; ui.vsel = null; renderPanels(); render(); }
});
stage.addEventListener('pointermove', (e) => {
  if (!ui.drag) return;
  if (!ui.drag.pushed) { hist.push(); ui.drag.pushed = true; }
  applyDrag(svgPt(e), e.shiftKey);
  render(true);
});
function endDrag() {
  if (!ui.drag) return;
  const d = ui.drag, l = getLayer(scene, scene.selected);
  if (d.type === 'hand' && l && ui.hoverNode) { pinHand(scene, l.id, d.key, ui.hoverNode); status((d.key === 'L' ? 'Sol' : 'Sağ') + ' el node\'a tutundu. Node\'u taşırsan el de gelir.'); }
  ui.hoverNode = null; ui.drag = null;
  render(); if (d.pushed) renderPanels();
}
stage.addEventListener('pointerup', endDrag);
stage.addEventListener('pointercancel', endDrag);
stage.addEventListener('dragover', (e) => e.preventDefault());
stage.addEventListener('drop', (e) => {
  e.preventDefault();
  const i = parseInt(e.dataTransfer.getData('text/plain'), 10);
  const it = LIBRARY[i]; if (!it) return;
  const p = svgPt(e), C = canvasPx(scene);
  addItem(it, p[0] / C.w, p[1] / C.h);
});

// ---------------- Kütüphane ----------------
function addItem(it, x = 0.5, y = 0.5) {
  hist.push();
  addLayer(scene, { kind: it.kind, type: it.type, ...clone(it.defaults), x, y });
  ui.pop = true; render(); renderPanels();
  status(it.label + ' eklendi.');
}
function buildLibrary() {
  const groups = [...new Set(LIBRARY.map((i) => i.group))];
  const thumb = (it) => {
    const m = Math.max(it.defaults.w, it.defaults.h);
    // Küçük resim tanımları ayrı id alır: aynı id'ler tuvalin filtrelerini gölgeliyordu.
    return `<svg viewBox="-50 -50 100 100" aria-hidden="true"><defs>${SHARED_DEFS(0.3).replace(/id="/g, 'id="t-')}</defs>${drawItem({ kind: it.kind, type: it.type, ...it.defaults }, 84 / m).replace(/url\(#/g, 'url(#t-')}</svg>`;
  };
  $('lib').innerHTML = `<div class="libacts"><button type="button" id="addHero" class="hot">Kahraman ekle</button><button type="button" id="addLogo">Logo yükle</button><button type="button" id="addText">Yazı ekle</button></div>` +
    groups.map((g) => `<h2>${g === 'Oyun' ? 'Oyunun node\'ları' : g === 'Bauhaus' ? 'Bauhaus şekilleri' : 'Karalamalar'}</h2><div class="grid">` +
      LIBRARY.map((it, i) => it.group === g ? `<button type="button" class="item" draggable="true" data-lib="${i}" title="${esc(it.label)}" aria-label="${esc(it.label)} ekle">${thumb(it)}</button>` : '').join('') + `</div>`).join('') +
    `<p class="hint">Tıkla ya da tuvale sürükle.</p>`;
}
$('lib').addEventListener('click', (e) => {
  const b = e.target.closest('[data-lib]');
  if (b) return addItem(LIBRARY[+b.dataset.lib]);
  if (e.target.closest('#addHero')) { hist.push(); addLayer(scene, { kind: 'hero', poseName: 'idle', x: 0.6, y: 0.55, h: 0.6 }); ui.pop = true; render(); renderPanels(); }
  if (e.target.closest('#addLogo')) { ui.logoTarget = null; $('logoFile').click(); }
  if (e.target.closest('#addText')) { hist.push(); addLayer(scene, { kind: 'text', text: 'ROCK THE GAME' }); ui.pop = true; render(); renderPanels(); }
});
$('lib').addEventListener('dragstart', (e) => { const b = e.target.closest('[data-lib]'); if (b) e.dataTransfer.setData('text/plain', b.dataset.lib); });

$('logoFile').addEventListener('change', async (e) => {
  const f = e.target.files[0]; e.target.value = '';
  if (!f) return;
  if (f.size > 3 * 1024 * 1024) return status('Logo 3 MB\'tan büyük, tarayıcı belleğine sığmaz. Daha küçük bir PNG ya da SVG dene.');
  const src = await new Promise((ok) => { const r = new FileReader(); r.onload = () => ok(r.result); r.readAsDataURL(f); });
  const img = new Image();
  await new Promise((ok) => { img.onload = ok; img.onerror = ok; img.src = src; });
  const ratio = img.naturalWidth && img.naturalHeight ? img.naturalWidth / img.naturalHeight : 1.6;
  hist.push();
  const target = ui.logoTarget && getLayer(scene, ui.logoTarget);
  if (target) { target.src = src; target.w = target.h * ratio; }
  else {
    const ex = scene.layers.find((l) => l.kind === 'logo' && !l.src);
    if (ex) { ex.src = src; ex.w = Math.min(0.9, ex.h * ratio); ex.h = ex.w / ratio; scene.selected = ex.id; }
    else { const h = 0.4; addLayer(scene, { kind: 'logo', src, x: 0.24, y: 0.5, h, w: h * ratio }); }
  }
  render(); renderPanels(); status('Logo yerleştirildi.');
});

// ---------------- Paneller ----------------
let binds = [];
const B = (set, fmt) => { binds.push({ set, fmt }); return binds.length - 1; };
const slider = (label, get, set, min, max, step, fmt = (v) => r2(v)) => {
  const i = B(set, fmt), v = get();
  return `<div class="row"><label for="b${i}">${label}</label><input type="range" id="b${i}" data-b="${i}" min="${min}" max="${max}" step="${step}" value="${v}"><output id="o${i}">${fmt(v)}</output></div>`;
};
const btn = (label, fn, pressed, cls = 'small') => `<button type="button" class="${cls}" data-b="${B(fn)}"${pressed === undefined ? '' : ` aria-pressed="${!!pressed}"`}>${label}</button>`;
const swatches = (label, get, set, none = false) => {
  const v = get(), i = B(set);
  return `<h3>${label}</h3><div class="chips">` + (none ? `<button type="button" class="sw none" data-b="${i}" data-v="none" aria-pressed="${v === 'none' || !v}" aria-label="Yok"></button>` : '') +
    PALETTE.map((c) => `<button type="button" class="sw" style="background:${c}" data-b="${i}" data-v="${c}" aria-pressed="${v === c}" aria-label="${c}"></button>`).join('') +
    `<input type="color" data-b="${i}" value="${/^#[0-9a-f]{6}$/i.test(v) ? v : '#ffffff'}" aria-label="${label} özel renk"></div>`;
};
const savedPoses = () => scene.poses || (scene.poses = {});
const keepNote = () => (storageOk ? '' : ' Bu sayfada tarayıcı belleği kapalı: sekmeyi kapatmadan "Sahneyi kaydet" ile dosyaya al, pozlar onunla gelir.');

function applyPose(l, src) {
  const P = l.pose;
  P.rot = src.rot; P.squash = src.squash ?? 1;
  P.arms = clone(src.arms); for (const s of ['L', 'R']) P.arms[s].pinnedTo = null;
  P.face.look = [...(src.face?.look || P.face.look)];
  P.dress.sway = src.dress?.sway ?? P.dress.sway;
  if (src.crown) P.crown.rot = src.crown.rot;
}

function heroPanel(l) {
  const P = l.pose;
  const tabs = [['pose', 'Poz'], ['arms', 'Kollar'], ['outfit', 'Kıyafet'], ['face', 'Yüz'], ['color', 'Renk']];
  let h = `<div class="tabs" role="tablist">` + tabs.map(([k, t]) => `<button type="button" role="tab" data-tab="${k}" aria-pressed="${ui.tab === k}">${t}</button>`).join('') + `</div>`;
  if (ui.tab === 'pose') {
    const saved = savedPoses();
    h += `<h3>Hazır pozlar</h3><div class="two">` + Object.entries(POSES).map(([k, v]) => btn(v.label, () => applyPose(l, defaultPose(k)))).join('') + `</div>`;
    h += `<h3>Kaydettiğin pozlar</h3><div class="two">` + (Object.keys(saved).length ? Object.keys(saved).map((n) =>
      btn(esc(n), () => applyPose(l, savedPoses()[n])) + btn('×', () => { delete savedPoses()[n]; status('"' + n + '" silindi.'); })).join('') : '<span class="hint">Henüz yok.</span>') + `</div>`;
    h += `<div class="two" style="margin-top:8px"><input type="text" id="poseName" placeholder="Poz adı" maxlength="40" style="flex:1">${btn('Pozu kaydet', () => {
      const n = ($('poseName')?.value || '').trim() || 'Poz ' + (Object.keys(savedPoses()).length + 1);
      const s = savedPoses(); const pose = clone(P); for (const k of ['L', 'R']) pose.arms[k].hand = heroHand(scene, l, k);
      s[n] = pose; status('"' + n + '" kaydedildi.' + keepNote());
    })}</div>`;
    h += `<h3>Gövde</h3>` + slider('Gövde açısı', () => P.rot, (v) => { P.rot = +v; }, -180, 180, 1, (v) => r2(v) + '°') +
      slider('Ez / uzat', () => P.squash, (v) => { P.squash = +v; }, 0.4, 2.5, 0.01) +
      slider('Boyut', () => l.h, (v) => { l.h = +v; }, 0.1, 2, 0.01) +
      slider('Kontur', () => P.outline, (v) => { P.outline = +v; }, 0, 2, 0.05) +
      slider('Eğim', () => l.rot || 0, (v) => { l.rot = +v; }, -180, 180, 1, (v) => r2(v) + '°') +
      `<div class="two">${btn('Aynala', () => { l.flip = !l.flip; }, l.flip)}</div>`;
  } else if (ui.tab === 'arms') {
    for (const s of ['L', 'R']) {
      const a = P.arms[s];
      h += `<div class="arm"><h2>${s === 'L' ? 'Sol kol' : 'Sağ kol'}</h2><div class="chips">` +
        GLOVE_KINDS.map((g) => btn(GLOVE_LABELS[g], () => { a.glove = g; }, a.glove === g)).join('') + `</div>` +
        `<div class="two">${btn('Gövdenin önünde', () => { a.front = true; }, a.front)}${btn('Arkasında', () => { a.front = false; }, !a.front)}` +
        (a.pinnedTo ? btn('Node\'dan ayır', () => unpinHand(scene, l.id, s)) : '') + `</div>` +
        slider('Kalınlık', () => a.width, (v) => { a.width = +v; }, 0.4, 2.2, 0.05) +
        `<div class="two">${btn('Eldiven yönü otomatik', () => { a.gloveRot = a.gloveRot === null ? 0 : null; }, a.gloveRot === null)}</div>` +
        (a.gloveRot === null ? '' : slider('Eldiven açısı', () => a.gloveRot, (v) => { a.gloveRot = +v; }, -180, 180, 1, (v) => r2(v) + '°')) + `</div>`;
    }
    h += `<p class="hint">Tuvalde kırmızı nokta el, sarı nokta dirsek. Eli bir node'un üstüne bırakınca tutunur.</p>`;
  } else if (ui.tab === 'outfit') {
    const D = P.dress, Cr = P.crown;
    h += `<div class="two">${btn('Noktaları düzenle (V)', () => { ui.vector = !ui.vector; ui.vsel = null; }, ui.vector, 'hot')}</div>`;
    if (ui.vector) {
      h += `<p class="hint">Kare nokta sivri, yuvarlak nokta yumuşak. Çift tıkla değiştir.</p>`;
      if (ui.vsel) {
        const pts = ui.vsel.part === 'crown' ? Cr.pts : D.pts, i = ui.vsel.i;
        if (pts[i]) {
          h += `<h3>Seçili: ${ui.vsel.part === 'crown' ? 'taç' : 'elbise'} noktası ${i + 1}</h3><div class="two">` +
            btn(pts[i][2] ? 'Sivri yap' : 'Yumuşat', () => { pts[i][2] = pts[i][2] ? 0 : 1; }) +
            btn('Yanına nokta ekle', () => { const j = (i + 1) % pts.length; pts.splice(i + 1, 0, [(pts[i][0] + pts[j][0]) / 2, (pts[i][1] + pts[j][1]) / 2, 1]); ui.vsel = { part: ui.vsel.part, i: i + 1 }; }) +
            (pts.length > 3 ? btn('Noktayı sil', () => { pts.splice(i, 1); ui.vsel = null; }) : '') + `</div>`;
        }
      } else h += `<p class="hint">Bir noktaya tıkla: sonra yanına nokta ekleyebilir ya da silebilirsin.</p>`;
    }
    h += `<h3>Elbise</h3>` + slider('Boy', () => D.length, (v) => { D.length = +v; }, 0.3, 2.5, 0.01) +
      slider('Genişleme', () => D.flare, (v) => { D.flare = +v; }, -0.6, 1.5, 0.01) +
      slider('Savrulma', () => D.sway, (v) => { D.sway = +v; }, -60, 60, 1, (v) => r2(v) + '°') +
      slider('Açı', () => D.rot, (v) => { D.rot = +v; }, -45, 45, 1, (v) => r2(v) + '°') +
      slider('Kıvrım', () => D.folds, (v) => { D.folds = +v; }, 0, 5, 1) +
      `<div class="two">${btn('Gölge', () => { D.shade = !D.shade; }, D.shade)}${btn('Etek bandı', () => { D.hem.on = !D.hem.on; }, D.hem.on)}${btn('Elbiseyi sıfırla', () => { D.pts = clone(DRESS_PTS); D.length = 1; D.flare = 0; D.rot = 0; })}</div>` +
      (D.hem.on ? slider('Bant kalınlığı', () => D.hem.width, (v) => { D.hem.width = +v; }, 2, 40, 1) + swatches('Bant rengi', () => D.hem.color, (v) => { D.hem.color = v; }) : '') +
      `<h3>Desen</h3><div class="two">` + [['none', 'Yok'], ['stripes', 'Çizgili'], ['dots', 'Puantiyeli'], ['zigzag', 'Zikzak']].map(([k, t]) => btn(t, () => { D.pattern = k; }, D.pattern === k)).join('') + `</div>` +
      (D.pattern !== 'none' ? swatches('Desen rengi', () => D.patternColor, (v) => { D.patternColor = v; }) : '') +
      `<h3>Taç</h3>` + slider('Taç boyu', () => Cr.scale, (v) => { Cr.scale = +v; }, 0.4, 2.5, 0.01) +
      slider('Taç açısı', () => Cr.rot, (v) => { Cr.rot = +v; }, -60, 60, 1, (v) => r2(v) + '°') +
      `<div class="two">${btn('Gölge', () => { Cr.shade = !Cr.shade; }, Cr.shade)}${btn('Tacı sıfırla', () => { Cr.pts = clone(CROWN_PTS); Cr.rot = 0; Cr.scale = 1.15; })}</div>`;
  } else if (ui.tab === 'face') {
    const F = P.face;
    h += `<h3>Hazır ifadeler</h3><div class="two">` + Object.entries(EXPRESSIONS).map(([k, v]) => btn(v.label, () => applyExpression(P, k))).join('') + `</div>` +
      `<h3>Gözler</h3>` +
      slider('Göz boyu', () => F.eyeScale, (v) => { F.eyeScale = +v; }, 0.5, 1.6, 0.01) +
      slider('Göz konumu', () => F.eyeX, (v) => { F.eyeX = +v; }, -50, 30, 1) +
      slider('Göz bebeği', () => F.pupil, (v) => { F.pupil = +v; }, 0.4, 1.8, 0.01) +
      slider('Üst kapak', () => F.lidTop, (v) => { F.lidTop = +v; }, 0, 0.8, 0.01) +
      slider('Kapak eğimi', () => F.lidTilt || 0, (v) => { F.lidTilt = +v; }, -40, 40, 1, (v) => r2(v) + '°') +
      slider('Alt kapak', () => F.lidBottom, (v) => { F.lidBottom = +v; }, 0, 0.8, 0.01) +
      slider('Bakış yatay', () => F.look[0], (v) => { F.look[0] = +v; }, -1, 1, 0.01) +
      slider('Bakış dikey', () => F.look[1], (v) => { F.look[1] = +v; }, -1, 1, 0.01) +
      `<h3>Kaşlar (oyunda yok)</h3><div class="two">` + BROWS.map((k) => btn(BROW_LABELS[k], () => { F.brow = k; }, (F.brow || 'none') === k)).join('') + `</div>` +
      `<h3>Ağız (oyunda yok)</h3><div class="two">` + MOUTHS.map((k) => btn(MOUTH_LABELS[k], () => { F.mouth = k; }, (F.mouth || 'none') === k)).join('') + `</div>` +
      slider('Ağız boyu', () => F.mouthScale ?? 1, (v) => { F.mouthScale = +v; }, 0.5, 2, 0.01) +
      slider('Ağız yatay', () => F.mouthX || 0, (v) => { F.mouthX = +v; }, -40, 40, 1) +
      slider('Ağız dikey', () => F.mouthY || 0, (v) => { F.mouthY = +v; }, -20, 20, 1) +
      `<div class="two" style="margin-top:8px">${btn('Allık', () => { F.blush = !F.blush; }, F.blush)}</div>`;
  } else {
    const Co = P.colors;
    h += swatches('Kafa', () => Co.body, (v) => { Co.body = v; }) + swatches('Taç', () => Co.crown, (v) => { Co.crown = v; }) +
      swatches('Elbise', () => Co.dress, (v) => { Co.dress = v; }) + swatches('Kollar', () => Co.arm, (v) => { Co.arm = v; }) +
      swatches('Göz konturu', () => Co.eye, (v) => { Co.eye = v; }) +
      `<div class="two" style="margin-top:8px">${btn('Oyun renklerine dön', () => { P.colors = clone(defaultPose().colors); })}</div>`;
  }
  return h;
}

function layerPanel(l) {
  let h = slider('Açı', () => l.rot || 0, (v) => { l.rot = +v; }, -180, 180, 1, (v) => r2(v) + '°') +
    slider('Genişlik', () => l.w, (v) => { l.w = +v; }, 0.02, 2.5, 0.01) +
    slider('Yükseklik', () => l.h, (v) => { l.h = +v; }, 0.02, 2.5, 0.01) +
    slider('Opaklık', () => l.opacity ?? 1, (v) => { l.opacity = +v; }, 0.05, 1, 0.01);
  if (l.kind === 'text') h += `<h3>Yazı</h3><input type="text" data-b="${B((v) => { l.text = v; })}" value="${esc(l.text || '')}" maxlength="60">`;
  if (l.kind === 'logo') h += `<div class="two" style="margin-top:8px">${btn(l.src ? 'Görseli değiştir' : 'Görsel seç', () => { ui.logoTarget = l.id; $('logoFile').click(); })}</div><p class="hint">Steam kuralı: kapsülde yalnızca oyunun adı ya da logosu olabilir.</p>`;
  if (l.kind === 'shape' || l.kind === 'text') h += swatches('Dolgu', () => l.fill, (v) => { l.fill = v; }, true);
  if (l.kind === 'shape' || l.kind === 'doodle' || l.kind === 'text') h += swatches('Kontur', () => l.stroke, (v) => { l.stroke = v === 'none' ? null : v; }, l.kind !== 'doodle');
  h += `<div class="two" style="margin-top:8px">${btn('Aynala', () => { l.flip = !l.flip; }, l.flip)}</div>`;
  return h;
}

function scenePanel() {
  const bg = scene.bg;
  return `<h2>Sahne</h2>` + swatches('Zemin', () => bg.color, (v) => { bg.color = v; }) +
    `<div class="two" style="margin-top:8px">${btn('Kâğıt doku', () => { bg.paper = !bg.paper; }, bg.paper)}${btn('CRT tarama', () => { bg.crt = !bg.crt; }, bg.crt)}${btn('Güvenli alan', () => { ui.safe = !ui.safe; }, ui.safe)}</div>` +
    slider('Çizim titremesi', () => bg.wobble, (v) => { bg.wobble = +v; }, 0, 1, 0.01) +
    `<p class="hint">Kahramana tıkla: mavi tutamaçlar gövde, sarı dirsek ve taç, kırmızı el, turuncu etek. Boş yere tıklayınca seçim kalkar. Kısayollar: Ctrl+Z, Ctrl+Y, Ctrl+D çoğalt, Delete sil, oklar kaydırır, V noktalar.</p>`;
}

function renderPanels() {
  binds = [];
  const l = getLayer(scene, scene.selected);
  let h;
  if (!l) h = scenePanel();
  else {
    h = `<h2>${esc(layerName(l))}</h2>` + (l.kind === 'hero' ? heroPanel(l) : layerPanel(l)) +
      `<h3>Katman</h3><div class="two">${btn('Öne', () => moveLayer(scene, l.id, 1))}${btn('Arkaya', () => moveLayer(scene, l.id, -1))}${btn('Çoğalt', () => duplicate(scene, l.id))}` +
      `${btn('Kilitle', () => { l.locked = !l.locked; }, l.locked)}${btn('Gizle', () => { l.hidden = !l.hidden; }, l.hidden)}${btn('Sil', () => removeLayer(scene, l.id))}</div>`;
  }
  $('props').innerHTML = h;
  $('layers').innerHTML = scene.layers.slice().reverse().map((x) =>
    `<li data-id="${esc(x.id)}" class="${x.id === scene.selected ? 'sel' : ''}"><span>${esc(layerName(x))}</span>` +
    `<button type="button" data-lact="hide" aria-pressed="${!!x.hidden}" title="Gizle">${x.hidden ? 'Gizli' : 'Göz'}</button>` +
    `<button type="button" data-lact="up" title="Öne">▲</button><button type="button" data-lact="down" title="Arkaya">▼</button></li>`).join('');
  $('sizes').innerHTML = Object.entries(SIZES).map(([k, v]) => `<button type="button" data-size="${k}" aria-pressed="${scene.size === k}">${v.label} <small>${v.w}×${v.h}</small></button>`).join('');
}

$('props').addEventListener('input', (e) => {
  const i = e.target.dataset.b; if (i === undefined) return;
  const b = binds[+i]; if (!b) return;
  const now = Date.now();
  if (ui.lastBind !== +i || now - ui.lastT > 1200) hist.push();
  ui.lastBind = +i; ui.lastT = now;
  b.set(e.target.value);
  const o = $('o' + i); if (o && b.fmt) o.textContent = b.fmt(+e.target.value);
  render();
});
$('props').addEventListener('change', (e) => { if (e.target.type === 'color' || e.target.type === 'text') renderPanels(); });
$('props').addEventListener('click', (e) => {
  const t = e.target.closest('[data-tab]');
  if (t) { ui.tab = t.dataset.tab; renderPanels(); return; }
  const b = e.target.closest('button[data-b]');
  if (!b) return;
  hist.push();
  binds[+b.dataset.b]?.set(b.dataset.v);
  render(); renderPanels();
});
$('layers').addEventListener('click', (e) => {
  const li = e.target.closest('li'); if (!li) return;
  const id = li.dataset.id, act = e.target.closest('[data-lact]')?.dataset.lact;
  if (act) { hist.push(); const l = getLayer(scene, id); if (act === 'hide') l.hidden = !l.hidden; else moveLayer(scene, id, act === 'up' ? 1 : -1); }
  else { scene.selected = id; ui.pop = true; ui.vsel = null; }
  render(); renderPanels();
});
$('sizes').addEventListener('click', (e) => {
  const b = e.target.closest('[data-size]'); if (!b) return;
  hist.push(); setSize(scene, b.dataset.size); fit(); ui.pop = true; render(); renderPanels();
});

// ---------------- Üst çubuk ----------------
const doUndo = (redo) => { if (redo ? hist.redo() : hist.undo()) { ui.vsel = null; fit(); render(); renderPanels(); } };
$('undo').onclick = () => doUndo(false);
$('redo').onclick = () => doUndo(true);
async function png(scale) {
  const { w, h } = canvasPx(scene);
  status('PNG hazırlanıyor…');
  try {
    const blob = await exportPNG(scene, scale);
    status(await saveFile(`rock-the-game-${scene.size}-${w * scale}x${h * scale}.png`, blob));
  } catch (err) { status('PNG üretilemedi: ' + err.message); }
}
$('png1').onclick = () => png(1);
$('png2').onclick = () => png(2);
$('saveJson').onclick = async () => status(await saveFile('rock-the-game-kapsul.json', toJSON(scene)));
$('openJson').addEventListener('change', async (e) => {
  const f = e.target.files[0]; e.target.value = '';
  if (!f) return;
  const s = fromJSON(await f.text());
  if (!s) return status('Bu dosya bir Kapsül Stüdyosu sahnesi değil.');
  hist.push(); replaceScene(s); fit(); ui.pop = true; render(); renderPanels(); status('Sahne açıldı.');
});
let resetArmed = 0;
$('reset').onclick = () => {
  if (Date.now() - resetArmed > 3000) { resetArmed = Date.now(); $('reset').textContent = 'Emin misin?'; setTimeout(() => { $('reset').textContent = 'Yeni sahne'; }, 3000); return; }
  resetArmed = 0; $('reset').textContent = 'Yeni sahne';
  hist.push(); replaceScene(defaultScene()); fit(); ui.pop = true; render(); renderPanels(); status('Yeni sahne. Geri al ile eskisine dönebilirsin.');
};

document.addEventListener('keydown', (e) => {
  if (e.target instanceof Element && e.target.closest('input,textarea')) return;
  const mod = e.ctrlKey || e.metaKey;
  if (mod && e.key.toLowerCase() === 'z') { e.preventDefault(); doUndo(e.shiftKey); return; }
  if (mod && e.key.toLowerCase() === 'y') { e.preventDefault(); doUndo(true); return; }
  const l = getLayer(scene, scene.selected);
  if (!l) return;
  if (mod && e.key.toLowerCase() === 'd') { e.preventDefault(); hist.push(); duplicate(scene, l.id); render(); renderPanels(); return; }
  if (e.key === 'Delete' || e.key === 'Backspace') { e.preventDefault(); hist.push(); removeLayer(scene, l.id); render(); renderPanels(); return; }
  if (e.key.toLowerCase() === 'v' && l.kind === 'hero') { ui.vector = !ui.vector; ui.vsel = null; ui.tab = 'outfit'; render(); renderPanels(); return; }
  const step = (e.shiftKey ? 10 : 1), C = canvasPx(scene);
  const mv = { ArrowLeft: [-step, 0], ArrowRight: [step, 0], ArrowUp: [0, -step], ArrowDown: [0, step] }[e.key];
  if (mv && !l.locked) { e.preventDefault(); hist.push(); l.x += mv[0] / C.w; l.y += mv[1] / C.h; render(); }
});

// ---------------- Kayıt ve önizleme ----------------
let saveT = 0, prevT = 0, prevUrl = null;
function scheduleSave() {
  clearTimeout(saveT); saveT = setTimeout(() => { if (storageOk && !store.set(KEY, toJSON(scene))) status('Tarayıcı belleği doldu, sahne otomatik kaydedilmiyor. "Sahneyi kaydet" ile dosyaya al.'); }, 400);
  clearTimeout(prevT); prevT = setTimeout(() => {
    if (prevUrl) URL.revokeObjectURL(prevUrl);
    prevUrl = URL.createObjectURL(svgBlob(scene));
    $('p184').src = prevUrl; $('p120').src = prevUrl;
  }, 500);
}

buildLibrary();
try { renderPanels(); fit(); render(); }
catch (err) {
  // Kayıtlı sahne bozuksa boş ekranda kalma: varsayılana dön.
  replaceScene(defaultScene()); renderPanels(); fit(); render();
  status('Kayıtlı sahne açılamadı, yeni sahne başlatıldı.');
}
new ResizeObserver(() => { fit(); render(); }).observe($('stagebox'));
warmDownloads();
}
