// Kapsül Stüdyosu: tuval, tutamaçlar, paneller. Model scene.js'te, çizim render.js'te.
import { createScene, addLayer, removeLayer, moveLayer, duplicate, pinHand, unpinHand, setSize, toJSON, fromJSON, history,
  getLayer, canvasPx, layerCenterPx, canvasToHero, heroToCanvas, heroHand, SIZES, HERO_UNITS,
  capture, sceneFor, resetLayout, hasOwnLayout, applyStyle, isTitle, layerBox, onlyHere, headForHero } from './scene.js';
import { STYLES, styleOf } from './styles.js';
import { flow } from './title.js';
import { zip } from './zip.js';
import { FX_COLORS, poseForSpeed } from './fx.js';
import { LIGHT, EYE_GAP } from './head.js';
import { defaultPose, POSES, heroToBody, bodyToCrown, bodyToDress, clampSquash, CROWN_ANCHOR, DRESS_ANCHOR, HEAD, CROWN_PTS, DRESS_PTS, EXPRESSIONS, applyExpression } from './rig.js';
import { heroAnchors, eyeCenters, GLOVE_KINDS, GLOVE_LABELS, MOUTHS, MOUTH_LABELS, BROWS, BROW_LABELS } from './candy-draw.js';
import { LIBRARY, PALETTE, drawItem, SHARED_DEFS } from './library.js';
import { sceneInner, defsMarkup, esc, setFont } from './render.js';
import { exportPNG, rasterize, svgBlob, saveFile, warmDownloads } from './export.js';
import { rot, sub, add, dist, angleOf, DEG, r2 } from './geom.js';

{
const $ = (id) => document.getElementById(id);
const stage = $('stage');
const KEY = 'capsule-studio-v2', POSEKEY = 'capsule-studio-poses';
const store = {
  get(k) { try { return localStorage.getItem(k); } catch { return null; } },
  set(k, v) { try { localStorage.setItem(k, v); return true; } catch { return false; } },
};
const clamp = (v, a, b) => Math.min(b, Math.max(a, v));
const norm = (a) => ((((a + 180) % 360) + 360) % 360) - 180;
const clone = (o) => JSON.parse(JSON.stringify(o));

function defaultScene() {
  const s = createScene('header');
  addLayer(s, { kind: 'text', text: 'ROCK THE GAME', auto: true, stroke: '#fff8e6', skew: 4 });
  const n1 = addLayer(s, { kind: 'node', type: 'hookNode', x: 0.53, y: 0.2, w: 0.27, h: 0.27 });
  const n2 = addLayer(s, { kind: 'node', type: 'hookNode', x: 0.93, y: 0.15, w: 0.27, h: 0.27 });
  const h = addLayer(s, { kind: 'hero', x: 0.74, y: 0.6, h: 0.62, poseName: 'dualSwing' });
  pinHand(s, h, 'L', n1);
  const hero = getLayer(s, h), c = layerCenterPx(s, getLayer(s, n2));
  hero.pose.arms.R.hand = canvasToHero(s, hero, [c[0] - 38, c[1] + 34]);
  s.selected = h;
  applyStyle(s, 'psikedelik');
  return s;
}

const storageOk = store.set('capsule-studio-probe', '1');
try { localStorage.removeItem('capsule-studio-probe'); } catch {}
const scene = fromJSON(store.get(KEY)) || defaultScene();
// Eski sürüm pozları ayrı anahtarda tutuyordu: sahneye taşı.
try { const old = fromJSON(JSON.stringify({ v: scene.v, size: scene.size, layers: [], poses: JSON.parse(store.get(POSEKEY) || '{}') })); if (old) scene.poses = { ...old.poses, ...scene.poses }; } catch {}
if (store.get(POSEKEY) && store.set(KEY, toJSON(scene))) try { localStorage.removeItem(POSEKEY); } catch {}
const hist = history(scene);
const ui = { vector: false, vsel: null, safe: true, drag: null, pop: true, hoverNode: null, tab: 'pose', lib: 'styles', guides: [], gray: false, lastBind: -1, lastT: 0 };
const replaceScene = (s) => { const keep = scene.poses || {}; for (const k of Object.keys(scene)) delete scene[k]; Object.assign(scene, clone(s)); scene.poses = { ...keep, ...(s.poses || {}) }; ui.vsel = null; };

const status = (t) => { $('status').textContent = t; };
const K = () => canvasPx(scene).w / Math.max(1, stage.clientWidth);
function svgPt(e) {
  const m = stage.getScreenCTM();
  if (!m) return [0, 0];
  const p = new DOMPoint(e.clientX, e.clientY).matrixTransform(m.inverse());
  return [p.x, p.y];
}
const layerName = (l) => l.kind === 'hero' ? 'Kahraman' : l.kind === 'head' ? 'Kafa' : l.kind === 'logo' ? 'Logo' : l.kind === 'text' ? 'Yazı: ' + (l.text || '') :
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
  let o = ui.guides.map(([ax, v]) => (ax === 'x' ? line([[v, 0], [v, h]], '#ff3d8b', false, 1.5) : line([[0, v], [w, v]], '#ff3d8b', false, 1.5))).join('');
  if (ui.safe && !canvasPx(scene).onlyTitle) {
    const st = `fill="none" stroke="#140C1C" stroke-opacity=".45" stroke-width="${r2(1.5 * k)}" stroke-dasharray="${r2(8 * k)} ${r2(6 * k)}" pointer-events="none"`;
    const txt = (x, y, t) => `<text x="${r2(x)}" y="${r2(y)}" font-family="Inter,sans-serif" font-size="${r2(12 * k)}" fill="#140C1C" fill-opacity=".55" pointer-events="none">${t}</text>`;
    if (canvasPx(scene).noTitle) o += `<rect x="${r2(w / 2 - 430)}" y="${r2(h / 2 - 190)}" width="860" height="380" ${st}/>` + txt(w / 2 - 420, h / 2 - 172, 'her ekranda görünen alan');
    else if (w > h) o += `<rect x="${r2(10 * k)}" y="${r2(10 * k)}" width="${r2(w * 0.42)}" height="${r2(h - 20 * k)}" ${st}/>` + txt(18 * k, 26 * k, 'logo alanı');
    else o += `<rect x="${r2(10 * k)}" y="${r2(10 * k)}" width="${r2(w - 20 * k)}" height="${r2(h * 0.28)}" ${st}/>` + txt(18 * k, 26 * k, 'logo alanı') +
      `<line x1="0" x2="${w}" y1="${r2(h * 0.1)}" y2="${r2(h * 0.1)}" ${st}/><line x1="0" x2="${w}" y1="${r2(h * 0.9)}" y2="${r2(h * 0.9)}" ${st}/>`;
  }
  if (ui.hoverNode) {
    const n = getLayer(scene, ui.hoverNode);
    if (n) { const c = layerCenterPx(scene, n); o += `<circle cx="${r2(c[0])}" cy="${r2(c[1])}" r="${r2(n.h * h * 0.36)}" fill="none" stroke="#FC1E00" stroke-width="${r2(3 * k)}" stroke-dasharray="${r2(6 * k)} ${r2(4 * k)}" pointer-events="none"/>`; }
  }
  const l = getLayer(scene, scene.selected);
  if (!l || l.hidden || l.off || (canvasPx(scene).noTitle && isTitle(l)) || (canvasPx(scene).onlyTitle && !isTitle(l))) return o;
  return o + (l.kind === 'hero' ? heroOverlay(l) : boxOverlay(l));
}

function boxOverlay(l) {
  const H = canvasPx(scene).h, k = K(), c = layerCenterPx(scene, l);
  if (l.full) return hd('focus', 0, c, '#FCAE04', 'Desenin odağını taşı', 10);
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

/** Tuval ortasına ve diğer katmanların merkezine yapışır. Alt basılıyken kapalı. */
function snap(l, C) {
  ui.guides = [];
  if (ui.alt) return;
  const others = scene.layers.filter((o) => o !== l && !o.hidden && !o.off && !o.full);
  for (const [ax, full] of [['x', C.w], ['y', C.h]]) {
    let best = null, bd = 6 * K();
    for (const v of [0.5, ...others.map((o) => o[ax])]) { const d = Math.abs(v - l[ax]) * full; if (d < bd) { bd = d; best = v; } }
    if (best !== null) { l[ax] = best; ui.guides.push([ax, best * full]); }
  }
}

function applyDrag(p, shift) {
  const d = ui.drag, l = getLayer(scene, scene.selected), C = canvasPx(scene);
  if (!l) return;
  if (d.type === 'move') {
    l.x = clamp(d.x0 + (p[0] - d.p0[0]) / C.w, -0.5, 1.5); l.y = clamp(d.y0 + (p[1] - d.p0[1]) / C.h, -0.5, 1.5); snap(l, C); return;
  }
  if (d.type === 'focus') { l.x = clamp(p[0] / C.w, 0, 1); l.y = clamp(p[1] / C.h, 0, 1); return; }
  if (d.type === 'scale') {
    const q = rot(sub(p, layerCenterPx(scene, l)), -(l.rot || 0));
    let w = Math.abs(q[0]) * 2 / C.h, h = Math.abs(q[1]) * 2 / C.h;
    if (shift || l.kind === 'head' || (l.kind === 'node' && l.type !== 'voidSpikes')) { const ratio = l.w / l.h; if (w / h > ratio) h = w / ratio; else w = h * ratio; }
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
      P.crown.rot = r2(norm(angleOf(v) - angleOf(base))); P.crown.scale = r2(clamp(Math.hypot(v[0], v[1]) / (Math.hypot(base[0], base[1]) || 1), 0.4, 2.5)); break;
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
  // Kilitli katmanlar tıklamayı geçirir: alttaki ilk kilitsiz katman seçilir.
  const g = document.elementsFromPoint(e.clientX, e.clientY).map((n) => n.closest?.('#root > g > [data-id]')).find((n) => n && !getLayer(scene, n.dataset.id)?.locked);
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
  ui.alt = e.altKey;
  applyDrag(svgPt(e), e.shiftKey);
  render(true);
});
function endDrag() {
  if (!ui.drag) return;
  const d = ui.drag, l = getLayer(scene, scene.selected);
  if (d.type === 'hand' && l && ui.hoverNode) { pinHand(scene, l.id, d.key, ui.hoverNode); status((d.key === 'L' ? 'Sol' : 'Sağ') + ' el node\'a tutundu. Node\'u taşırsan el de gelir.'); }
  ui.hoverNode = null; ui.drag = null; ui.guides = [];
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
  const full = !!it.defaults.full, id = addLayer(scene, { kind: it.kind, type: it.type, ...clone(it.defaults), x, y, ...(full ? { locked: true } : {}) });
  // Yeni parça kahramanın ve başlığın önüne değil, akım zemininin üstüne girer.
  if (it.kind !== 'node') { const l = scene.layers.pop(); const at = full ? 0 : scene.layers.findIndex((o) => o.kind === 'hero' || o.kind === 'node' || isTitle(o)); scene.layers.splice(at < 0 ? scene.layers.length : at, 0, l); scene.selected = id; }
  ui.pop = true; render(); renderPanels();
  status(it.label + ' eklendi.');
}
function buildLibrary() {
  const groups = [...new Set(LIBRARY.map((i) => i.group))];
  const gname = (g) => ({ Oyun: 'Oyunun node\'ları', Bauhaus: 'Bauhaus', Doodle: 'Karalamalar' }[g] || styleOf(g)?.label || g);
  const openG = new Set(['Oyun', { bauhaus: 'Bauhaus', oyun: 'Doodle' }[scene.style?.key] || scene.style?.key]);
  const thumb = (it) => {
    const m = Math.max(it.defaults.w, it.defaults.h);
    // Küçük resim tanımları ayrı id alır: aynı id'ler tuvalin filtrelerini gölgeliyordu.
    return `<svg viewBox="-50 -50 100 100" aria-hidden="true"><defs>${SHARED_DEFS(0.3).replace(/id="/g, 'id="t-')}</defs>${drawItem({ kind: it.kind, type: it.type, ...it.defaults }, 84 / m, { cw: 100, ch: 100, cx: 50, cy: 50 }).replace(/clipPath id="/g, 'clipPath id="t-').replace(/url\(#/g, 'url(#t-')}</svg>`;
  };
  $('lib').innerHTML = `<div class="libacts"><button type="button" id="addHero" class="hot">Kahraman ekle</button><button type="button" id="addHead" class="hot">Kafa ekle</button><button type="button" id="addLogo">Logo yükle</button><button type="button" id="addText">Yazı ekle</button></div>` +
    groups.map((g) => `<details class="pgroup"${openG.has(g) ? ' open' : ''}><summary>${esc(gname(g))}</summary><div class="grid">` +
      LIBRARY.map((it, i) => it.group === g ? `<button type="button" class="item" draggable="true" data-lib="${i}" title="${esc(it.label)}" aria-label="${esc(it.label)} ekle">${thumb(it)}</button>` : '').join('') + `</div></details>`).join('') +
    `<p class="hint">Tıkla ya da tuvale sürükle.</p>`;
}
$('lib').addEventListener('click', (e) => {
  const b = e.target.closest('[data-lib]');
  if (b) return addItem(LIBRARY[+b.dataset.lib]);
  if (e.target.closest('#addHero')) { hist.push(); addLayer(scene, { kind: 'hero', poseName: 'idle', x: 0.6, y: 0.55, h: 0.6 }); ui.pop = true; render(); renderPanels(); }
  if (e.target.closest('#addHead')) { hist.push(); ui.tab = 'head'; const id = addLayer(scene, { kind: 'head' }), solo = scene.layers.some((o) => o.kind === 'hero'); if (solo) onlyHere(scene, id); ui.pop = true; render(); renderPanels(); status('Kafa eklendi.' + (solo ? ' Yalnızca bu boyutta görünüyor.' : '')); }
  if (e.target.closest('#addLogo')) { ui.logoTarget = null; $('logoFile').click(); }
  if (e.target.closest('#addText')) { hist.push(); addLayer(scene, { kind: 'text', text: 'ROCK THE GAME', auto: true }); ui.pop = true; render(); renderPanels(); }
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
  const tabs = [['pose', 'Poz'], ['arms', 'Kollar'], ['outfit', 'Kıyafet'], ['face', 'Yüz'], ['fx', 'Hız'], ['color', 'Renk']];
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
    const old = P.gloveSet === 'old';
    h += `<h3>Eldiven takımı</h3><div class="two">${btn('Yeni', () => { P.gloveSet = 'new'; }, !old)}${btn('Eski', () => { P.gloveSet = 'old'; }, old)}</div>`;
    for (const s of ['L', 'R']) {
      const a = P.arms[s];
      h += `<div class="arm"><h2>${s === 'L' ? 'Sol kol' : 'Sağ kol'}</h2><div class="chips">` +
        GLOVE_KINDS.map((g) => btn(GLOVE_LABELS[g], () => { a.glove = g; }, a.glove === g)).join('') + `</div>` +
        (old ? '' : `<div class="two">${btn('El sırtı', () => { a.side = 'back'; }, a.side !== 'palm')}${btn('Avuç içi', () => { a.side = 'palm'; }, a.side === 'palm')}</div>`) +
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
    h += facePanel(P);
  } else if (ui.tab === 'fx') {
    h += fxPanel(P);
  } else {
    const Co = P.colors;
    h += swatches('Kafa', () => Co.body, (v) => { Co.body = v; }) + swatches('Taç', () => Co.crown, (v) => { Co.crown = v; }) +
      swatches('Elbise', () => Co.dress, (v) => { Co.dress = v; }) + swatches('Kollar', () => Co.arm, (v) => { Co.arm = v; }) +
      swatches('Göz konturu', () => Co.eye, (v) => { Co.eye = v; }) +
      `<div class="two" style="margin-top:8px">${btn('Oyun renklerine dön', () => { P.colors = clone(defaultPose().colors); })}</div>`;
  }
  return h;
}

function fxPanel(P) {
  const X = P.fx, set = (k) => () => { X.kind = k; if (FX_COLORS[k]) X.color = FX_COLORS[k]; };
  let h = `<h3>Hız efekti</h3><div class="two">${btn('Yok', set('none'), X.kind === 'none')}${btn('Dash', set('dash'), X.kind === 'dash')}${btn('Sapan', set('sling'), X.kind === 'sling')}${btn('Akış', set('flow'), X.kind === 'flow')}</div>`;
  if (X.kind === 'none') return h + '<p class="hint">Dash arkada kopyalar bırakır. Sapan uzun bir hız izi bırakır, çevre bulanıklaşır. Akışta karakterin renkleri ışık gibi süner.</p>';
  h += slider('Gidiş yönü', () => X.dir, (v) => { X.dir = +v; }, -180, 180, 1, (v) => r2(v) + '°') + '<p class="hint">0 sağa, eksi 90 yukarı, artı 90 aşağı, 180 sola.</p>' +
    (X.kind === 'dash' ? '' : slider('Çevre bulanıklığı', () => X.blur ?? 0, (v) => { X.blur = +v; }, 0, 1.5, 0.01)) +
    slider(X.kind === 'dash' ? 'Aralık' : 'İz boyu', () => X.power, (v) => { X.power = +v; }, 0.3, 2, 0.01) + (X.kind === 'dash' ? slider('Kopya sayısı', () => X.count, (v) => { X.count = +v; }, 1, 6, 1) : '') + swatches('Renk', () => X.color, (v) => { X.color = v; });
  return h + `<div class="two" style="margin-top:8px">${btn('Pozu yöne uydur', () => poseForSpeed(P), false, 'hot')}</div><p class="hint">Tacı öne, eteği ve kolları geriye alır; eller node'dan ayrılır. Geri ile dönersin.</p>`;
}

function facePanel(P) {
  const F = P.face;
  return `<h3>Hazır ifadeler</h3><div class="two">` + Object.entries(EXPRESSIONS).map(([k, v]) => btn(v.label, () => applyExpression(P, k))).join('') + `</div>` +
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
}

function headPanel(l) {
  const P = l.pose, Cr = P.crown, tab = ['face', 'light', 'color'].includes(ui.tab) ? ui.tab : 'head';
  let h = `<div class="tabs" role="tablist">` + [['head', 'Kafa'], ['face', 'Yüz'], ['light', 'Gölge'], ['color', 'Renk']].map(([k, t]) => `<button type="button" role="tab" data-tab="${k}" aria-pressed="${tab === k}">${t}</button>`).join('') + `</div>`;
  if (tab === 'face') { const F = P.face, g = F.eyeGap || 0;
    return h + `<h3>Göz arası</h3><div class="two">${btn('Bitişik', () => { F.eyeGap = 0; }, g === 0)}${btn('Ayrı', () => { F.eyeGap = EYE_GAP; }, g > 0)}</div>` + slider('Aralık', () => F.eyeGap || 0, (v) => { F.eyeGap = +v; }, 0, 40, 1) + facePanel(P); }
  if (tab === 'light') { const G = P.light = { ...LIGHT, ...P.light }, amt = (t, k, max = 1) => slider(t, () => G[k], (v) => { G[k] = +v; }, 0, max, 0.01);
    return h + `<h3>Işık</h3>` + slider('Işık yönü', () => G.dir, (v) => { G.dir = +v; }, -180, 180, 1, (v) => r2(v) + '°') + `<p class="hint">0 tepeden, eksi soldan, artı sağdan.</p><h3>Kafa</h3>` + amt('Gölge koyuluğu', 'body', 0.7) + slider('Gölge genişliği', () => G.size, (v) => { G.size = +v; }, 0, 50, 1) + amt('Parlak vurgu', 'gloss') +
      `<div class="two">${btn('Baskı noktaları', () => { G.dots = !G.dots; }, G.dots)}${btn('Alt kenar ışığı', () => { G.rim = !G.rim; }, G.rim)}</div><h3>Gözler</h3>` + amt('Göz çevresi', 'socket') + amt('Gözün içi', 'eye') +
      `<h3>Taç</h3><div class="two">${btn('Taç gölgesi', () => { Cr.shade = !Cr.shade; }, Cr.shade)}</div><h3>Hepsi</h3><div class="two">${btn('Gölgesiz', () => { Object.assign(G, { body: 0, socket: 0, eye: 0, dots: false, rim: false }); Cr.shade = false; })}${btn('İlk hâline dön', () => { Object.assign(G, LIGHT); Cr.shade = true; })}</div>`; }
  if (tab === 'color') return h + swatches('Kafa', () => P.colors.body, (v) => { P.colors.body = v; }) + (Cr.on ? swatches('Taç', () => P.colors.crown, (v) => { P.colors.crown = v; }) : '') + swatches('Göz konturu', () => P.colors.eye, (v) => { P.colors.eye = v; }) +
    `<div class="two" style="margin-top:8px">${btn('Oyun renklerine dön', () => { P.colors = clone(defaultPose().colors); })}</div>`;
  h += `<h3>Taç</h3><div class="two">${btn('Taç açık', () => { Cr.on = true; }, Cr.on)}${btn('Taç kapalı', () => { Cr.on = false; }, !Cr.on)}</div>`;
  if (Cr.on) h += slider('Taç boyu', () => Cr.scale, (v) => { Cr.scale = +v; }, 0.4, 2.5, 0.01) + slider('Taç açısı', () => Cr.rot, (v) => { Cr.rot = +v; }, -60, 60, 1, (v) => r2(v) + '°');
  if (scene.layers.some((o) => o.kind === 'hero' && !o.hidden && !o.off)) h += `<h3>Bu boyut</h3><div class="two">${btn('Kahramanın yerine koy', () => { headForHero(scene, l.id); status('Kahraman ve node\'lar yalnızca bu boyutta kapandı.'); }, false, 'hot')}</div><p class="hint">Yalnızca bu boyutta kahramanı ve node'ları kapatır, kafayı büyütür. Öteki boyutlar değişmez.</p>`;
  return h + `<h3>Kafa</h3>` + slider('Boyut', () => l.h, (v) => { l.w *= +v / l.h; l.h = +v; }, 0.1, 3, 0.01) + slider('Açı', () => l.rot || 0, (v) => { l.rot = +v; }, -180, 180, 1, (v) => r2(v) + '°') +
    slider('Kontur', () => P.outline, (v) => { P.outline = +v; }, 0, 2, 0.05) + slider('Opaklık', () => l.opacity ?? 1, (v) => { l.opacity = +v; }, 0.05, 1, 0.01) + `<div class="two">${btn('Aynala', () => { l.flip = !l.flip; }, l.flip)}</div>`;
}

function layerPanel(l) {
  if (l.full) return colorsPanel(l) + slider('Opaklık', () => l.opacity ?? 1, (v) => { l.opacity = +v; }, 0.05, 1, 0.01) + `<p class="hint">Zemin tuvali her boyutta kendisi doldurur. Sarı noktayla odağını taşı.</p>` + keepBtn(l);
  let h = slider('Açı', () => l.rot || 0, (v) => { l.rot = +v; }, -180, 180, 1, (v) => r2(v) + '°') +
    slider('Genişlik', () => l.w, (v) => { l.w = +v; }, 0.02, 2.5, 0.01) +
    slider('Yükseklik', () => l.h, (v) => { l.h = +v; }, 0.02, 2.5, 0.01) +
    slider('Opaklık', () => l.opacity ?? 1, (v) => { l.opacity = +v; }, 0.05, 1, 0.01);
  if (l.kind === 'art') h += colorsPanel(l);
  if (l.st) h += keepBtn(l);
  if (l.kind === 'text') h += `<h3>Yazı</h3><input type="text" data-b="${B((v) => { l.text = v; })}" value="${esc(l.text || '')}" maxlength="60" aria-label="Başlık yazısı"><p class="hint">Satırlar kutuya göre bölünür. Kendin bölmek için araya / koy.</p>` +
    slider('Blok gölge', () => l.depth ?? 0, (v) => { l.depth = +v; }, 0, 0.35, 0.01) + slider('Tırmanış', () => l.skew || 0, (v) => { l.skew = +v; }, -14, 14, 0.5, (v) => r2(v) + '°') +
    `<div class="two">${btn('Rengi akımdan al', () => { l.auto = !l.auto; const s = scene.style, P = s && styleOf(s.key).pals[s.pal]; if (l.auto && P) [l.fill, l.stroke, l.ext] = P.t; }, l.auto)}</div>`;
  if (l.kind === 'logo') h += `<div class="two" style="margin-top:8px">${btn(l.src ? 'Görseli değiştir' : 'Görsel seç', () => { ui.logoTarget = l.id; $('logoFile').click(); })}</div><p class="hint">Steam kuralı: kapsülde yalnızca oyunun adı ya da logosu olabilir.</p>`;
  if (l.kind === 'shape' || l.kind === 'text') h += swatches('Dolgu', () => l.fill, (v) => { l.fill = v; }, true);
  if (l.kind === 'shape' || l.kind === 'doodle' || l.kind === 'text') h += swatches('Kontur', () => l.stroke, (v) => { l.stroke = v === 'none' ? null : v; }, l.kind !== 'doodle');
  if (l.kind === 'text') h += swatches('Gölge rengi', () => l.ext, (v) => { l.ext = v; l.auto = false; });
  h += `<div class="two" style="margin-top:8px">${btn('Aynala', () => { l.flip = !l.flip; }, l.flip)}</div>`;
  return h;
}
const colorsPanel = (l) => { const def = LIBRARY.find((i) => i.type === l.type)?.defaults.cols || []; return def.map((c, i) => swatches(def.length > 1 ? 'Renk ' + (i + 1) : 'Renk', () => l.cols?.[i] || c, (v) => { l.cols = def.map((d, j) => l.cols?.[j] || d); l.cols[i] = v; })).join(''); };
const keepBtn = (l) => (l.st ? `<div class="two" style="margin-top:8px">${btn('Akım değişince de kalsın', () => { l.st = false; delete l.si; l.locked = false; })}</div>` : '');

function scenePanel() {
  const bg = scene.bg;
  return `<h2>Sahne</h2>` + swatches('Zemin', () => bg.color, (v) => { bg.color = v; }) +
    `<div class="two" style="margin-top:8px">${btn('Kâğıt doku', () => { bg.paper = !bg.paper; }, bg.paper)}${btn('CRT tarama', () => { bg.crt = !bg.crt; }, bg.crt)}${btn('Güvenli alan', () => { ui.safe = !ui.safe; }, ui.safe)}</div>` +
    slider('Çizim titremesi', () => bg.wobble, (v) => { bg.wobble = +v; }, 0, 1, 0.01) +
    `<p class="hint">Kahramana tıkla: mavi tutamaçlar gövde, sarı dirsek ve taç, kırmızı el, turuncu etek. Boş yere tıklayınca seçim kalkar. Kısayollar: Ctrl+Z, Ctrl+Y, Ctrl+D çoğalt, Delete sil, oklar kaydırır, V noktalar. Taşırken Alt hizalamayı kapatır. Kilitli zemin parçalarını katman listesinden seç.</p>`;
}

function renderPanels() {
  binds = [];
  const l = getLayer(scene, scene.selected);
  let h;
  if (!l) h = scenePanel();
  else {
    h = `<h2>${esc(layerName(l))}</h2>` + (l.kind === 'hero' ? heroPanel(l) : l.kind === 'head' ? headPanel(l) : layerPanel(l)) +
      `<h3>Katman</h3><div class="two">${btn('Öne', () => moveLayer(scene, l.id, 1))}${btn('Arkaya', () => moveLayer(scene, l.id, -1))}${btn('Çoğalt', () => duplicate(scene, l.id))}` +
      `${btn('Kilitle', () => { l.locked = !l.locked; }, l.locked)}${btn('Gizle', () => { l.hidden = !l.hidden; }, l.hidden)}${btn('Bu boyutta gizle', () => { l.off = !l.off; }, l.off)}${btn('Sil', () => removeLayer(scene, l.id))}</div>`;
  }
  $('props').innerHTML = h;
  $('layers').innerHTML = scene.layers.slice().reverse().map((x) =>
    `<li data-id="${esc(x.id)}" class="${x.id === scene.selected ? 'sel' : ''}"><span>${esc(layerName(x))}</span>` +
    `<button type="button" data-lact="hide" aria-pressed="${!!x.hidden}" title="Gizle">${x.hidden ? 'Gizli' : 'Göz'}</button>` +
    `<button type="button" data-lact="up" title="Öne">▲</button><button type="button" data-lact="down" title="Arkaya">▼</button></li>`).join('');
  for (const b of $('sizes').children) b.setAttribute('aria-pressed', b.dataset.size === scene.size);
  $('stage').classList.toggle('clear', !!canvasPx(scene).onlyTitle);
  renderStyles();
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
  if (b.dataset.size === scene.size) return;
  hist.push(); setSize(scene, b.dataset.size);
  status(canvasPx(scene).noTitle ? 'Kütüphane arka planında yazı olmaz; başlık bu boyutta kendiliğinden gizlenir.' : canvasPx(scene).onlyTitle ? 'Yalnızca başlık, saydam zeminle çıkar. Kütüphane arka planının üstüne biner.' : 'Burada yaptığın taşıma ve boyutlandırma yalnızca bu boyutta kalır. Poz ve renk hepsinde ortaktır.');
  fit(); ui.pop = true; render(); renderPanels();
});

// ---------------- Üst çubuk ----------------
const doUndo = (redo) => { if (redo ? hist.redo() : hist.undo()) { ui.vsel = null; fit(); render(); renderPanels(); } };
$('undo').onclick = () => doUndo(false);
$('redo').onclick = () => doUndo(true);
async function png(scale) {
  const { w: w0, h: h0, out = 1 } = canvasPx(scene), w = w0 * out, h = h0 * out;
  status('PNG hazırlanıyor…');
  await fontReady;
  try {
    const blob = await exportPNG(scene, scale);
    status(await saveFile(`rock-the-game-${scene.size}-${w * scale}x${h * scale}.png`, blob));
  } catch (err) { status('PNG üretilemedi: ' + err.message); }
}
$('png1').onclick = () => png(1);
$('png2').onclick = () => png(2);
$('pack').onclick = async () => {
  const b = $('pack'); b.disabled = true;
  try {
    await fontReady; capture(scene);
    const files = [], enc = new TextEncoder(), snap = clone(scene), names = Object.entries(SIZES);
    for (const [i, [k, v]] of names.entries()) {
      status(`Steam paketi: ${v.label} (${i + 1}/${names.length})`);
      if (v.onlyTitle && !hasTitle(snap)) continue;
      const png = await exportPNG(sceneFor(snap, k)), m = v.out || 1;
      files.push({ name: `${k}_${v.w * m}x${v.h * m}.png`, data: new Uint8Array(await png.arrayBuffer()) });
    }
    files.push({ name: 'sahne.json', data: enc.encode(toJSON(snap)) });
    status(await saveFile('rock-the-game-steam.zip', new Blob([zip(files)], { type: 'application/zip' })));
  } catch (err) { status('Steam paketi üretilemedi: ' + err.message); }
  b.disabled = false;
};
$('saveJson').onclick = async () => { capture(scene); status(await saveFile('rock-the-game-kapsul.json', toJSON(scene))); };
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
  if ($('shopDlg').open) return;
  if (e.target instanceof Element && e.target.closest('input,textarea')) return;
  const mod = e.ctrlKey || e.metaKey;
  if (mod && e.key.toLowerCase() === 'z') { e.preventDefault(); doUndo(e.shiftKey); return; }
  if (mod && e.key.toLowerCase() === 'y') { e.preventDefault(); doUndo(true); return; }
  const l = getLayer(scene, scene.selected);
  if (!l) return;
  if (mod && e.key.toLowerCase() === 'd') { e.preventDefault(); hist.push(); duplicate(scene, l.id); render(); renderPanels(); return; }
  if (e.key === 'Delete' || e.key === 'Backspace') { e.preventDefault(); if (l.locked) return status('Katman kilitli. Silmek için önce kilidini aç.'); hist.push(); removeLayer(scene, l.id); render(); renderPanels(); return; }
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
    capture(scene); film().then(check);
  }, 500);
}

// Görünen her küçük resim aynı SVG çıktısından gelir; eski blob adresi yenisi yüklenince bırakılır.
async function show(img, sc, scale) {
  const url = URL.createObjectURL(svgBlob(sc, scale)), old = img.dataset.url;
  img.dataset.url = url; img.src = url;
  try { await img.decode(); } catch {}
  if (old) URL.revokeObjectURL(old);
}
let filmRun = 0;
async function film() {
  const run = ++filmRun;
  for (const [k, v] of Object.entries(SIZES)) {
    if (run !== filmRun) return;
    const b = $('sizes').querySelector(`[data-size="${k}"]`); if (!b) continue;
    b.classList.toggle('own', hasOwnLayout(scene, k));
    await show(b.querySelector('img'), sceneFor(scene, k), 200 / v.h);
  }
  $('relayout').hidden = !hasOwnLayout(scene, scene.size);
  const store = sceneFor(scene, 'small');
  await Promise.all([show($('p184'), store), show($('p120'), store)]);
}
function buildFilm() {
  $('sizes').innerHTML = Object.entries(SIZES).map(([k, v]) => `<button type="button" data-size="${k}" aria-pressed="false" title="${v.label} ${v.w * (v.out || 1)}×${v.h * (v.out || 1)}"><img alt="" style="aspect-ratio:${v.w}/${v.h}"><span>${v.label}<small>${v.w * (v.out || 1)}×${v.h * (v.out || 1)}</small></span></button>`).join('');
}
$('relayout').onclick = () => { hist.push(); resetLayout(scene); ui.pop = true; render(); renderPanels(); status('Bu boyut ' + SIZES[scene.base].label + ' yerleşiminden yeniden kuruldu.'); };

// ---------------- Akımlar ----------------
function buildStyles() {
  $('styles').innerHTML = `<div class="cards">` + STYLES.map((s) => `<button type="button" class="card" data-style="${s.key}" aria-pressed="false"><img alt=""><b>${s.label}</b><small>${s.era}</small></button>`).join('') + `</div><div id="styleinfo"></div>`;
}
function renderStyles() {
  const s = scene.style, S = styleOf(s?.key);
  for (const c of $('styles').querySelectorAll('.card')) c.setAttribute('aria-pressed', c.dataset.style === s?.key);
  $('styleinfo').innerHTML = !S ? '<p class="hint">Bir akım seç: zemin, şekiller ve başlık rengi değişir. Kahraman, node\'lar ve kendi eklediklerin kalır.</p>' :
    `<p class="about">${S.about}</p><div class="pals" role="group" aria-label="Renk dizisi">` + S.pals.map((p, i) => `<button type="button" data-pal="${i}" aria-pressed="${s.pal === i}" aria-label="Renk dizisi ${i + 1}">${[p.bg, ...p.c.slice(0, 4)].map((c) => `<i style="background:${c}"></i>`).join('')}</button>`).join('') + `</div>` +
    `<div class="two"><button type="button" class="small" id="shuffle">Yeniden diz</button><button type="button" class="small" id="lucky" title="Akımı, rengi, dizilimi ve yüz ifadesini rastgele seçer">Şaşırt beni</button>${s.seed > 1 ? '<button type="button" class="small" id="unshuffle">İlk dizilim</button>' : ''}</div><p class="hint">Küçük resimler senin sahnenle çizilir. Akım değişince yalnızca akımın kendi parçaları değişir.</p>`;
}
function setStyle(key, pal, seed) {
  hist.push(); applyStyle(scene, key, pal, seed); ui.pop = true; render(); renderPanels(); buildLibrary();
  status(styleOf(key).label + ' uygulandı. Beğenmezsen Geri ile dön.');
}
$('styles').addEventListener('click', (e) => {
  const c = e.target.closest('[data-style]'), p = e.target.closest('[data-pal]'), s = scene.style;
  if (c && c.dataset.style !== s?.key) setStyle(c.dataset.style, 0, 1);
  else if (p) setStyle(s.key, +p.dataset.pal, s.seed);
  else if (e.target.closest('#lucky')) {
    const any = (a) => a[Math.floor(Math.random() * a.length)], S = any(STYLES.filter((x) => x.key !== s.key)), ex = any(Object.keys(EXPRESSIONS));
    setStyle(S.key, Math.floor(Math.random() * S.pals.length), 1 + Math.floor(Math.random() * 40));
    for (const l of scene.layers) if (l.kind === 'hero' || l.kind === 'head') applyExpression(l.pose, ex);
    render(); renderPanels(); status(`${S.label}, ${EXPRESSIONS[ex].label.toLocaleLowerCase('tr')} yüz. Beğendiysen taslak yap, beğenmediysen Geri.`);
  }
  else if (e.target.closest('#shuffle')) setStyle(s.key, s.pal, s.seed + 1);
  else if (e.target.closest('#unshuffle')) setStyle(s.key, s.pal, 1);
});
let cardKey = '', cardRun = 0;
async function cards() {
  if (ui.lib !== 'styles' || ui.drag) return;
  // Akım dışı her şey aynıysa kartları yeniden çizmeye gerek yok.
  const mine = clone({ ...scene, selected: null, poses: {}, layers: scene.layers.filter((l) => !l.st) });
  for (const l of mine.layers) if (l.kind === 'logo' && (l.src || '').length > 4e5) l.hidden = true;
  const own = new Set(mine.layers.map((l) => l.id));
  for (const m of Object.values(mine.layouts)) for (const id of Object.keys(m)) if (!own.has(id)) delete m[id];
  const key = JSON.stringify([mine.layers.map(({ fill, stroke, ext, ...l }) => (l.auto ? l : { fill, stroke, ext, ...l })), mine.style, mine.bg.wobble, mine.bg.paper, mine.bg.crt]);
  if (key === cardKey) return;
  cardKey = key; const run = ++cardRun;
  for (const s of STYLES) {
    if (run !== cardRun) return;
    const c = clone(mine), on = scene.style?.key === s.key;
    applyStyle(c, s.key, on ? scene.style.pal : 0, on ? scene.style.seed : 1); capture(c);
    await show($('styles').querySelector(`[data-style="${s.key}"] img`), sceneFor(c, 'header'), 0.3);
  }
}
$('libtabs').addEventListener('click', (e) => {
  const b = e.target.closest('[data-lib-tab]'); if (!b) return;
  ui.lib = b.dataset.libTab;
  for (const x of $('libtabs').children) x.setAttribute('aria-pressed', x === b);
  $('styles').hidden = ui.lib !== 'styles'; $('lib').hidden = ui.lib !== 'parts';
  cards();
});

// ---------------- Taslaklar ----------------
const DKEY = 'capsule-studio-v2-drafts';
let drafts = [];
try { const d = JSON.parse(store.get(DKEY) || '[]'); if (Array.isArray(d)) drafts = d.filter((x) => typeof x?.json === 'string' && fromJSON(x.json)); } catch {}
const saveDrafts = () => { if (!store.set(DKEY, JSON.stringify(drafts))) status('Tarayıcı belleği yetmedi: taslaklar bu sekme kapanınca gider. "Sahneyi kaydet" ile dosyaya al.'); };
async function renderDrafts() {
  $('drafts').innerHTML = drafts.length ? drafts.map((d, i) => `<figure><button type="button" class="dopen" data-open="${i}" aria-label="${esc(d.name)} taslağını aç"><img alt=""></button><figcaption>${esc(d.name)}<button type="button" class="small" data-drop="${i}" aria-label="${esc(d.name)} taslağını sil">Sil</button></figcaption></figure>`).join('') : '<p class="hint">Farklı akımları taslak yap, burada aynı boyda yan yana karşılaştır.</p>';
  const imgs = [...$('drafts').querySelectorAll('img')], list = [...drafts];
  await fontReady;
  for (const [i, d] of list.entries()) { const s = fromJSON(d.json); if (s) await show(imgs[i], sceneFor(s, 'header'), 0.35); }
}
$('draftAdd').onclick = () => {
  if (drafts.length >= 8) return status('En fazla 8 taslak tutulur. Yer açmak için birini sil.');
  capture(scene);
  const S = styleOf(scene.style?.key), name = (S ? S.label : 'Taslak') + ' ' + (1 + Math.max(0, ...drafts.map((d) => +(d.name.match(/\d+$/)?.[0] || 0))));
  drafts.push({ name, json: toJSON({ ...scene, poses: {} }) });
  status('"' + name + '" taslaklara eklendi.'); saveDrafts(); renderDrafts();
};
$('drafts').addEventListener('click', (e) => {
  const o = e.target.closest('[data-open]'), x = e.target.closest('[data-drop]');
  if (o) { const d = drafts[+o.dataset.open]; hist.push(); replaceScene(fromJSON(d.json)); fit(); ui.pop = true; render(); renderPanels(); buildLibrary(); status('"' + d.name + '" açıldı. Önceki haline Geri ile dönersin.'); }
  if (x) { const [d] = drafts.splice(+x.dataset.drop, 1); status('"' + d.name + '" silindi.'); saveDrafts(); renderDrafts(); }
});

// ---------------- Mağazada gör ----------------
// Komşular bilerek adsız örnek bloklar: soru, kapağın kalabalıkta ilk bakışta seçilip seçilmediği.
const NEAR = [['#20344f', '#5fa8d3'], ['#4a1f1f', '#e0a05a'], ['#1d3b2a', '#a8c686'], ['#2b2440', '#c3b1e1'], ['#3a3a3a', '#d8d8d8'], ['#5b3a1e', '#f0d9a7']];
const near = (i, r) => { const [a, b] = NEAR[i % NEAR.length]; return `<span class="near" style="aspect-ratio:${r};background:${a}"><i style="background:${b}"></i><i style="background:${b}"></i></span>`; };
$('shop').onclick = async () => {
  await fontReady; capture(scene);
  const row = (i) => `<div class="srow${i < 0 ? ' me' : ''}">${i < 0 ? '<img data-s="small" alt="Kapağın">' : near(i, '462/174')}<span><b>${i < 0 ? 'Rock The Game' : 'Örnek oyun'}</b><small>${i < 0 ? 'Platform, zor, 2D' : 'Örnek etiketler'}</small></span></div>`;
  $('shopBody').innerHTML =
    `<section><h3>Arama sonuçları (Small)</h3>${[0, 1, -1, 2, 3].map(row).join('')}</section>` +
    `<section><h3>Öne çıkanlar (Main)</h3><div class="feat"><img data-s="main" alt="Kapağın"><div><b>Rock The Game</b>${near(4, '16/9')}${near(1, '16/9')}</div></div></section>` +
    `<section><h3>İstek listesi (Header)</h3><div class="wrow"><img data-s="header" alt="Kapağın"><span><b>Rock The Game</b><small>Yakında</small></span></div><div class="wrow">${near(2, '920/430')}<span><b>Örnek oyun</b><small>Yakında</small></span></div></section>` +
    `<section><h3>Kütüphane rafı (Library 2:3)</h3><div class="shelf">${near(3, '2/3')}${near(5, '2/3')}<img data-s="library" alt="Kapağın">${near(0, '2/3')}${near(2, '2/3')}</div></section>` +
    `<section class="wide"><h3>Oyunun kütüphane sayfası (Library hero + logo)</h3><div class="hero"><img data-s="libhero" alt="Arka planın"><img class="lg" data-s="logo" alt="Logon"></div></section>`;
  $('shopDlg').showModal();
  await Promise.all([...$('shopBody').querySelectorAll('img')].map((im) => show(im, sceneFor(scene, im.dataset.s), { library: 0.6, header: 0.8 }[im.dataset.s] || 1)));
};
$('shopX').onclick = () => $('shopDlg').close();
$('shopDlg').addEventListener('close', () => { for (const im of $('shopBody').querySelectorAll('img')) if (im.dataset.url) URL.revokeObjectURL(im.dataset.url); $('shopBody').innerHTML = ''; });
$('looks').addEventListener('click', (e) => { const b = e.target.closest('[data-look]'); if (!b) return; for (const x of $('looks').children) x.setAttribute('aria-pressed', x === b); $('shopBody').className = 'shop ' + b.dataset.look; });

// ---------------- Kontrol ----------------
const hasTitle = (sc) => sc.layers.some((l) => !l.hidden && (l.kind === 'text' || (l.kind === 'logo' && l.src)));
const lum = (r, g, b) => { const f = (v) => { v /= 255; return v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4; }; return 0.2126 * f(r) + 0.7152 * f(g) + 0.0722 * f(b); };
const hexLum = (h) => { const s = h.length === 4 ? [...h.slice(1)].map((c) => c + c).join('') : h.slice(1, 7); return lum(...[0, 2, 4].map((i) => parseInt(s.slice(i, i + 2), 16))); };
const ratio = (a, b) => (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
function headBox(sc, l) { if (l.kind === 'head') return layerBox(sc, l); const q = [[-90, 0], [90, 0], [0, -150], [0, 75]].map((p) => heroToCanvas(sc, l, p)); return [Math.min(...q.map((p) => p[0])), Math.min(...q.map((p) => p[1])), Math.max(...q.map((p) => p[0])), Math.max(...q.map((p) => p[1]))]; }
function titleBox(sc, l) {
  if (l.kind === 'logo') return layerBox(sc, l);
  const { h } = canvasPx(sc), c = layerCenterPx(sc, l), f = flow(l.text, l.w * h, l.h * h);
  return [c[0] - l.w * h / 2, c[1] - f.total / 2, c[0] + l.w * h / 2, c[1] + f.total / 2];
}
let checkRun = 0;
async function check() {
  const run = ++checkRun, out = [];
  if (!hasTitle(scene)) out.push([null, 'Başlık yok. Steam her kapakta oyunun adını ister: "Yazı ekle" ya da "Logo yükle".']);
  for (const [k, v] of Object.entries(SIZES)) {
    if (v.onlyTitle) continue;
    const sc = sceneFor(scene, k), vis = sc.layers.filter((l) => !l.hidden && !l.off), heroes = vis.filter((l) => l.kind === 'hero' || l.kind === 'head');
    for (const l of heroes) { const b = headBox(sc, l); if (b[0] < 0 || b[1] < 0 || b[2] > v.w || b[3] > v.h) out.push([k, 'Kahramanın başı kadrajdan taşıyor.']); }
    if (v.noTitle) continue;
    for (const t of vis.filter((l) => l.kind === 'text' || (l.kind === 'logo' && l.src))) {
      const b = titleBox(sc, t);
      if (b[0] < 0 || b[1] < 0 || b[2] > v.w || b[3] > v.h) out.push([k, 'Başlık kadrajdan taşıyor.']);
      if (heroes.some((l) => { const q = headBox(sc, l); return Math.min(b[2], q[2]) - Math.max(b[0], q[0]) > v.w * 0.015 && Math.min(b[3], q[3]) - Math.max(b[1], q[1]) > v.h * 0.015; })) out.push([k, 'Kahramanın başı başlığa biniyor.']);
      if (t.kind !== 'text') continue;
      if (k === 'small') { const px = Math.min(...flow(t.text, t.w * v.h, t.h * v.h).fs) * 0.7 * 120 / v.w; if (px < 7) out.push([k, `En küçük gösterimde harfler ${r2(px)} px kalıyor. Başlığı büyüt ya da kısalt.`]); }
      if (!t.fill || t.fill === 'none') continue;
      const s = 0.2, c = await rasterize(sc, s, { noTitle: true, fast: true }); if (run !== checkRun) return;
      const x = clamp(Math.floor(b[0] * s), 0, c.width - 1), y = clamp(Math.floor(b[1] * s), 0, c.height - 1);
      const px = c.getContext('2d').getImageData(x, y, clamp(Math.ceil((b[2] - b[0]) * s), 1, c.width - x), clamp(Math.ceil((b[3] - b[1]) * s), 1, c.height - y)).data;
      const f = hexLum(t.fill); let weak = 0;
      for (let i = 0; i < px.length; i += 4) if (ratio(f, lum(px[i], px[i + 1], px[i + 2])) < 3) weak++;
      const outlined = t.stroke && t.stroke !== 'none' && ratio(f, hexLum(t.stroke)) >= 3;
      if (!outlined && weak / (px.length / 4) > 0.25) out.push([k, `Başlığın altındaki zeminin %${Math.round(weak / (px.length / 4) * 100)} kadarı yazıya çok yakın tonda. Kontur ekle ya da rengi değiştir.`]);
    }
  }
  if (run !== checkRun) return;
  for (const b of $('sizes').children) b.classList.toggle('bad', out.some(([k]) => k === b.dataset.size));
  $('checks').innerHTML = out.length ? out.map(([k, t]) => `<li>${k ? `<button type="button" class="small" data-go="${k}">${SIZES[k].label}</button>` : ''}<span>${esc(t)}</span></li>`).join('') : '<li class="ok"><span>Başlık ve kahraman her boyutta kadrajda, birbirine binmiyor, yazı zeminden ayrılıyor.</span></li>';
  cards();
}
$('checks').addEventListener('click', (e) => { const b = e.target.closest('[data-go]'); if (b) $('sizes').querySelector(`[data-size="${b.dataset.go}"]`).click(); });
$('gray').onclick = () => { ui.gray = !ui.gray; $('gray').setAttribute('aria-pressed', ui.gray); $('previews').classList.toggle('gray', ui.gray); };

// Başlık fontu: tuvalde CSS'ten, dışa aktarımda SVG'nin içinden gelir.
const fontReady = (async () => {
  try {
    const buf = new Uint8Array(await (await fetch('fonts/Jost-800-Heavy.ttf')).arrayBuffer());
    let s = ''; for (let i = 0; i < buf.length; i += 0x8000) s += String.fromCharCode(...buf.subarray(i, i + 0x8000));
    const uri = 'data:font/ttf;base64,' + btoa(s), face = new FontFace('Jost Heavy', buf);
    document.fonts.add(await face.load()); setFont(uri);
  } catch { status('Başlık fontu yüklenemedi, yazı yedek fontla çizilecek.'); }
})();
fontReady.then(() => { cardKey = ''; render(); });
buildFilm(); buildStyles(); renderDrafts();

buildLibrary();
try { renderPanels(); fit(); render(); }
catch (err) {
  // Kayıtlı sahne bozuksa boş ekranda kalma: varsayılana dön.
  replaceScene(defaultScene()); renderPanels(); fit(); render();
  status('Kayıtlı sahne açılamadı, yeni sahne başlatıldı.');
}
new ResizeObserver(() => { fit(); render(true); }).observe($('stagebox'));
warmDownloads();
}
