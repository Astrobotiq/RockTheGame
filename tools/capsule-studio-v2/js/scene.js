// Sahne modeli: katmanlar, boyut, geri al, JSON. DOM yok.
// Konum x,y tuvalin 0–1 oranı (genişlik, yükseklik); w,h tuval yüksekliğinin oranı.
// Böylece Steam boyutu değişince yerleşim oransal kalır.
import { defaultPose } from './rig.js';
import { defaultHead, headTop, FW, FH } from './head.js';
import { isArt } from './art.js';
import { buildStyle, styleOf, stylePalette } from './styles.js';

export const SIZES = {
  header: { w: 920, h: 430, label: 'Header' },
  main: { w: 1232, h: 706, label: 'Main' },
  small: { w: 462, h: 174, label: 'Small' },
  library: { w: 600, h: 900, label: 'Library 2:3' },
  vertical: { w: 748, h: 896, label: 'Vertical' },
  // Kütüphane arka planı 3840×1240 verilir; tuvalde yarı ölçekte çalışılır (out: dışa aktarım katsayısı).
  libhero: { w: 1920, h: 620, label: 'Library hero', noTitle: true, out: 2 },
  logo: { w: 1280, h: 720, label: 'Library logo', onlyTitle: true },
};
export const HERO_UNITS = 300; // kahramanın yerel yüksekliği (h=1 → tuval yüksekliği)
export const VERSION = 1;

let counter = 0;
const newId = (kind) => kind[0] + Date.now().toString(36).slice(-4) + (counter++).toString(36);
const clone = (o) => JSON.parse(JSON.stringify(o));

export function createScene(size = 'header') {
  return { v: VERSION, size, base: size, layouts: {}, style: null, bg: { color: '#F1E6C7', paper: true, crt: true, wobble: 0.35 }, layers: [], selected: null, poses: {} };
}

const DEFAULTS = {
  hero: { x: 0.72, y: 0.6, w: 0.7, h: 0.7, fill: null, stroke: null },
  head: { x: 0.8, y: 0.5, w: 0.9 * FW / FH, h: 0.9, fill: null, stroke: null },
  node: { x: 0.5, y: 0.3, w: 0.2, h: 0.2, fill: null, stroke: null },
  art: { x: 0.5, y: 0.5, w: 0.4, h: 0.4, fill: null, stroke: null },
  shape: { x: 0.5, y: 0.5, w: 0.3, h: 0.3, fill: '#597DCE', stroke: null },
  doodle: { x: 0.5, y: 0.5, w: 0.22, h: 0.22, fill: null, stroke: '#FCAE04' },
  logo: { x: 0.24, y: 0.5, w: 0.8, h: 0.5, fill: null, stroke: null },
  text: { x: 0.225, y: 0.5, w: 0.82, h: 0.8, fill: '#140C1C', stroke: null, ext: '#FC1E00', depth: 0.1, skew: 0 },
};

export function addLayer(scene, partial) {
  const kind = partial.kind || 'shape';
  const l = { id: newId(kind), kind, type: partial.type || kind, rot: 0, opacity: 1, hidden: false, locked: false, flip: false, ...DEFAULTS[kind], ...partial };
  if (kind === 'hero' && !l.pose) l.pose = defaultPose(partial.poseName || 'dualSwing');
  if (kind === 'head' && !l.pose) l.pose = defaultHead(scene.layers.find((o) => o.kind === 'hero')?.pose);
  delete l.poseName;
  scene.layers.push(l);
  scene.selected = l.id;
  return l.id;
}

export const getLayer = (scene, id) => scene.layers.find((l) => l.id === id) || null;

export function removeLayer(scene, id) {
  const gone = getLayer(scene, id);
  if (!gone) return;
  for (const l of scene.layers) {
    if (l.kind !== 'hero') continue;
    for (const k of ['L', 'R']) {
      if (l.pose.arms[k].pinnedTo === id) {
        l.pose.arms[k].hand = heroHand(scene, l, k);
        l.pose.arms[k].pinnedTo = null;
      }
    }
  }
  scene.layers = scene.layers.filter((l) => l.id !== id);
  if (scene.selected === id) scene.selected = null;
}

export function moveLayer(scene, id, delta) {
  const i = scene.layers.findIndex((l) => l.id === id);
  if (i < 0) return;
  const j = Math.max(0, Math.min(scene.layers.length - 1, i + delta));
  const [l] = scene.layers.splice(i, 1);
  scene.layers.splice(j, 0, l);
}

export function duplicate(scene, id) {
  const src = getLayer(scene, id);
  if (!src) return null;
  const c = clone(src);
  c.id = newId(c.kind);
  delete c.si; c.st = false;
  c.x = Math.min(1, c.x + 0.03); c.y = Math.min(1, c.y + 0.03);
  if (c.kind === 'hero') for (const k of ['L', 'R']) { c.pose.arms[k].hand = [...heroHand(scene, src, k)]; c.pose.arms[k].pinnedTo = null; }
  scene.layers.splice(scene.layers.indexOf(src) + 1, 0, c);
  scene.selected = c.id;
  return c.id;
}

// ---------------- Boyut başına yerleşim ----------------
// base boyutun yerleşimi ana yerleşimdir. Diğer boyutlar ondan türetilir; kullanıcının o boyutta
// elle değiştirdiği katmanlar layouts[boyut] içinde ayrı durur.
const LK = ['x', 'y', 'w', 'h', 'rot', 'flip', 'off'];
const pick = (l) => { const o = {}; for (const k of LK) o[k] = l[k] ?? (k === 'flip' || k === 'off' ? false : 0); return o; };
const same = (a, b) => a && b && LK.every((k) => (typeof a[k] === 'number' ? Math.abs(a[k] - b[k]) < 1e-4 : !!a[k] === !!b[k]));
export const isTitle = (l) => l.kind === 'logo' || l.kind === 'text';
const isCluster = (l) => l.kind === 'hero' || (l.kind === 'node' && l.type !== 'voidSpikes');
const unit = (c) => Math.sqrt(c.w * c.h) / c.h;

/** Kahramanın gerçek kapladığı alan (piksel): kafa, taç, elbise ve eller. */
export function heroBox(scene, l) {
  const pts = [[-95, -95], [100, 70], [0, -165], [-75, 155], [75, 155]], e = 32;
  for (const k of ['L', 'R']) { const h = heroHand(scene, l, k); pts.push([h[0] - e, h[1] - e], [h[0] + e, h[1] + e]); }
  const q = pts.map((p) => heroToCanvas(scene, l, p));
  return [Math.min(...q.map((p) => p[0])), Math.min(...q.map((p) => p[1])), Math.max(...q.map((p) => p[0])), Math.max(...q.map((p) => p[1]))];
}
export function layerBox(scene, l) {
  if (l.kind === 'hero') return heroBox(scene, l);
  const H = canvasPx(scene).h, [x, y] = layerCenterPx(scene, l), f = l.type === 'hookNode' ? 0.63 : 1, w = l.w * H * f / 2, h = l.h * H * f / 2;
  if (l.kind === 'head' && !l.rot) return [x - w, y - h + 2 * h * headTop(l.pose), x + w, y + h];
  return [x - w, y - h, x + w, y + h];
}
const union = (bs) => bs.reduce((a, b) => [Math.min(a[0], b[0]), Math.min(a[1], b[1]), Math.max(a[2], b[2]), Math.max(a[3], b[3])]);

const REGION = {
  wide: { hero: [0.44, 0.03, 0.985, 0.97], title: [0.03, 0.1, 0.42, 0.9] },
  tall: { hero: [0.04, 0.31, 0.96, 0.965], title: [0.06, 0.035, 0.94, 0.285] },
};
const REG = { small: { hero: [0.55, 0.02, 0.985, 0.98], title: [0.025, 0.07, 0.54, 0.93] }, libhero: { hero: [0.28, 0.05, 0.72, 0.95], title: REGION.wide.title }, logo: { hero: REGION.wide.hero, title: [0.05, 0.08, 0.95, 0.92] } };
export const regionOf = (size) => REG[size] || REGION[SIZES[size].w > SIZES[size].h ? 'wide' : 'tall'];

/** src sahnesindeki (kendi boyutunda) yerleşimi başka bir boyuta uyarlar: id → yerleşim. */
export function adapt(src, size) {
  const a = canvasPx(src), b = SIZES[size], out = {}, reg = regionOf(size);
  if (src.size === size) { for (const l of src.layers) out[l.id] = pick(l); return out; }
  const s = unit(b) / unit(a), fresh = src.style ? buildStyle(src.style, b) : [], was = src.style ? buildStyle(src.style, a) : [];
  const live = src.layers.filter((l) => !l.hidden && !l.off);
  const real = live.filter((l) => l.kind === 'hero');
  // Kafa, kahraman yoksa onun yerine geçer; varsa kahramanı küçültmez.
  const heroes = real.length ? real : live.filter((l) => l.kind === 'head'), inCluster = (l) => isCluster(l) || (l.kind === 'head' && !real.length);
  const titles = live.filter(isTitle);
  const mid = (ls) => { const u = union(ls.map((l) => layerBox(src, l))); return (u[0] + u[2]) / 2 / a.w; };
  // Kahraman solda, başlık sağdaysa bölgeler aynalanır.
  const flip = b.w > b.h && !b.noTitle && !b.onlyTitle && a.w > a.h && heroes.length && titles.length && mid(heroes) < mid(titles);
  const box = (r) => { const q = flip ? [1 - r[2], r[1], 1 - r[0], r[3]] : r; return [q[0] * b.w, q[1] * b.h, q[2] * b.w, q[3] * b.h]; };
  const fit = (ls, r) => {
    const u = union(ls.map((l) => layerBox(src, l))), k = Math.min((r[2] - r[0]) / (u[2] - u[0]), (r[3] - r[1]) / (u[3] - u[1]));
    const cx = (u[0] + u[2]) / 2, cy = (u[1] + u[3]) / 2, tx = (r[0] + r[2]) / 2, ty = (r[1] + r[3]) / 2;
    return (l) => { const [x, y] = layerCenterPx(src, l), p = pick(l); return { ...p, x: (tx + (x - cx) * k) / b.w, y: (ty + (y - cy) * k) / b.h, w: l.w * a.h * k / b.h, h: l.h * a.h * k / b.h }; };
  };
  const place = heroes.length ? fit(live.filter(inCluster), box(reg.hero)) : null;
  const logos = titles.filter((l) => l.kind === 'logo'), tplace = logos.length ? fit(titles, box(reg.title)) : null;
  for (const l of src.layers) {
    const f = l.st && fresh[l.si], w = l.st && was[l.si];
    if (f && w && f.type === l.type) {
      // Elle oynanmış akım parçası, oynandığı kadar kaydırılmış gelir.
      out[l.id] = { ...pick(l), x: f.x + (l.x - w.x), y: f.y + (l.y - w.y), w: f.w * (l.w / w.w), h: f.h * (l.h / w.h) };
    } else if (place && inCluster(l)) out[l.id] = place(l);
    else if (tplace && isTitle(l)) out[l.id] = tplace(l);
    else if (l.kind === 'text' && titles.length === 1) { const r = box(reg.title); out[l.id] = { ...pick(l), x: (r[0] + r[2]) / 2 / b.w, y: (r[1] + r[3]) / 2 / b.h, w: (r[2] - r[0]) / b.h, h: (r[3] - r[1]) / b.h }; }
    else if (isTitle(l) && titles.length) out[l.id] = fit(titles, box(reg.title))(l);
    else out[l.id] = { ...pick(l), w: l.w * s, h: l.h * s };
  }
  return out;
}

const withLayout = (scene, size, map) => ({ ...scene, size, layers: scene.layers.map((l) => ({ ...l, ...(map[l.id] || {}) })) });
const derive = (scene, size) => adapt(withLayout(scene, scene.base, scene.layouts[scene.base] || {}), size);

/** Tuvaldeki yerleşimi modele yazar. Boyut değişmeden ve toplu çizimden önce çağrılır. */
export function capture(scene) {
  scene.layouts ||= {};
  if (!SIZES[scene.base]) scene.base = scene.size;
  const cur = Object.fromEntries(scene.layers.map((l) => [l.id, pick(l)]));
  if (scene.size === scene.base) { scene.layouts[scene.base] = cur; return; }
  const base = scene.layouts[scene.base] ||= {};
  const missing = scene.layers.filter((l) => !base[l.id]);
  if (missing.length) {
    const s = unit(SIZES[scene.base]) / unit(canvasPx(scene));
    for (const l of missing) base[l.id] = { ...pick(l), w: l.w * s, h: l.h * s };
  }
  const d = derive(scene, scene.size), own = {};
  for (const [id, p] of Object.entries(cur)) if (!same(p, d[id])) own[id] = p;
  scene.layouts[scene.size] = own;
}
export const placements = (scene, size) => (size === scene.base ? { ...scene.layouts[size] } : { ...derive(scene, size), ...(scene.layouts[size] || {}) });
export const hasOwnLayout = (scene, size) => size !== scene.base && Object.keys(scene.layouts?.[size] || {}).some((id) => scene.layers.some((l) => l.id === id));

/** Başka bir boyutun görünümü; sahneyi değiştirmez. Önce capture() çağrılmış olmalı. */
export const sceneFor = (scene, size) => (size === scene.size ? scene : withLayout(scene, size, placements(scene, size)));

export function setSize(scene, size) {
  if (!SIZES[size] || size === scene.size) return;
  capture(scene);
  const p = placements(scene, size);
  scene.size = size;
  for (const l of scene.layers) Object.assign(l, p[l.id]);
}
/** Bu boyutta elle yapılan yerleşimi siler, ana boyuttan yeniden türetir. */
export function resetLayout(scene) {
  if (scene.size === scene.base) return;
  capture(scene); scene.layouts[scene.size] = {};
  const p = placements(scene, scene.size);
  for (const l of scene.layers) Object.assign(l, p[l.id]);
}

/** Katmanı yalnızca açık olan boyutta gösterir; öteki boyutlar olduğu gibi kalır. */
export function onlyHere(scene, id) {
  capture(scene);
  if (scene.size !== scene.base) { scene.layouts[scene.base][id].off = true; return; }
  for (const k of Object.keys(SIZES)) if (k !== scene.base) (scene.layouts[k] ||= {})[id] = { ...placements(scene, k)[id], off: true };
}

/** Kafayı bu boyutta kahramanın yerine koyar: kahraman ve node'lar burada kapanır, başlık açılan yere büyür. */
export function headForHero(scene, id) {
  const head = getLayer(scene, id), size = scene.size, C = canvasPx(scene);
  if (!head) return;
  capture(scene);
  const swap = scene.layers.filter(isCluster), titles = scene.layers.filter((l) => isTitle(l) && !l.hidden && !l.off);
  if (size === scene.base) for (const k of Object.keys(SIZES)) { // türeyen boyutlar ana boyuttaki kapanmadan etkilenmesin
    if (k === size) continue;
    const p = placements(scene, k), own = scene.layouts[k] ||= {};
    for (const l of [...swap, ...titles]) own[l.id] = p[l.id];
  }
  const wide = C.w > C.h, reg = regionOf(size), mid = (ls) => ls.reduce((a, l) => a + l.x, 0) / ls.length, seen = swap.filter((l) => l.kind === 'hero' && !l.off);
  const left = wide && seen.length && titles.length && mid(seen) < mid(titles);
  for (const l of swap) l.off = true;
  const r = reg.hero, top = headTop(head.pose), boxH = wide ? C.h * 0.94 : (r[3] - r[1]) * C.h, boxW = (r[2] - r[0]) * C.w;
  const H = Math.min(boxH / (1 - top), boxW * FH / FW), W = H * FW / FH;
  const cx = wide && !C.noTitle ? (left ? C.w * 0.02 + W / 2 : C.w * 0.98 - W / 2) : (r[0] + r[2]) / 2 * C.w;
  const cy = (wide ? C.h / 2 : (r[1] + r[3]) / 2 * C.h) - top * H / 2;
  Object.assign(head, { off: false, hidden: false, rot: 0, x: cx / C.w, y: cy / C.h, h: H / C.h, w: W / C.h });
  if (!wide || C.noTitle || !titles.length) return;
  const a = left ? cx + W / 2 + C.w * 0.015 : C.w * 0.025, b = left ? C.w * 0.975 : cx - W / 2 - C.w * 0.015, t = [a, C.h * 0.08, b, C.h * 0.92];
  if (titles.length === 1 && titles[0].kind === 'text') { Object.assign(titles[0], { x: (t[0] + t[2]) / 2 / C.w, y: 0.5, w: (t[2] - t[0]) / C.h, h: (t[3] - t[1]) / C.h }); return; }
  const u = union(titles.map((l) => layerBox(scene, l))), k = Math.min((t[2] - t[0]) / (u[2] - u[0]), (t[3] - t[1]) / (u[3] - u[1]));
  for (const l of titles) Object.assign(l, { x: ((t[0] + t[2]) / 2 + (l.x * C.w - (u[0] + u[2]) / 2) * k) / C.w, y: (C.h / 2 + (l.y * C.h - (u[1] + u[3]) / 2) * k) / C.h, w: l.w * k, h: l.h * k });
}

/** Akımı uygular: eski akım parçaları gider, kahraman, node, logo ve elle eklenenler kalır. */
export function applyStyle(scene, key, pal = 0, seed = 1) {
  const S = styleOf(key); if (!S) return;
  capture(scene);
  scene.style = { key, pal: S.pals[pal] ? pal : 0, seed };
  const P = stylePalette(scene.style);
  scene.bg.color = P.bg;
  const keep = scene.layers.filter((l) => !l.st);
  const mk = (size) => buildStyle(scene.style, SIZES[size]);
  const add = mk(scene.size).map((g) => ({ opacity: 1, hidden: false, flip: false, fill: null, stroke: null, ...g, id: newId(g.kind) }));
  for (const [i, g] of mk(scene.base).entries()) (scene.layouts[scene.base] ||= {})[add[i].id] = pick(g);
  for (const l of keep) if (l.kind === 'text' && l.auto) { [l.fill, l.stroke, l.ext] = P.t; }
  scene.layers = [...add, ...keep];
  if (!getLayer(scene, scene.selected)) scene.selected = null;
}

export const canvasPx = (scene) => SIZES[scene.size] || SIZES.header;

export function layerCenterPx(scene, l) {
  const c = canvasPx(scene);
  return [l.x * c.w, l.y * c.h];
}

/** Kahraman yerel biriminin piksel karşılığı. */
export const heroScale = (scene, hero) => (hero.h * canvasPx(scene).h) / HERO_UNITS;

/** Tuval pikselini kahraman yerel çerçevesine çevirir (flip ve döndürme dahil). */
export function canvasToHero(scene, hero, p) {
  const [cx, cy] = layerCenterPx(scene, hero);
  const s = heroScale(scene, hero);
  let x = (p[0] - cx) / s, y = (p[1] - cy) / s;
  const r = -(hero.rot || 0) * Math.PI / 180;
  [x, y] = [x * Math.cos(r) - y * Math.sin(r), x * Math.sin(r) + y * Math.cos(r)];
  if (hero.flip) x = -x;
  return [x, y];
}

export function heroToCanvas(scene, hero, p) {
  const [cx, cy] = layerCenterPx(scene, hero);
  const s = heroScale(scene, hero);
  let [x, y] = p;
  if (hero.flip) x = -x;
  const r = (hero.rot || 0) * Math.PI / 180;
  [x, y] = [x * Math.cos(r) - y * Math.sin(r), x * Math.sin(r) + y * Math.cos(r)];
  return [cx + x * s, cy + y * s];
}

/** Elin kahraman yerel konumu; node'a kilitliyse node merkezinden hesaplanır. */
export function heroHand(scene, hero, side) {
  const a = hero.pose.arms[side];
  const n = a.pinnedTo && getLayer(scene, a.pinnedTo);
  return n ? canvasToHero(scene, hero, layerCenterPx(scene, n)) : a.hand;
}

export function pinHand(scene, heroId, side, nodeId) {
  const hero = getLayer(scene, heroId), node = getLayer(scene, nodeId);
  if (!hero || !node) return;
  const a = hero.pose.arms[side];
  a.pinnedTo = nodeId;
  a.glove = 'fist';
  a.hand = canvasToHero(scene, hero, layerCenterPx(scene, node));
}

export function unpinHand(scene, heroId, side) {
  const hero = getLayer(scene, heroId);
  if (!hero) return;
  const a = hero.pose.arms[side];
  a.hand = heroHand(scene, hero, side);
  a.pinnedTo = null;
}

export const toJSON = (scene) => JSON.stringify(scene);

const COLOR = /^(#[0-9a-fA-F]{3,8}|none)$/;
const okColor = (v, fb) => (typeof v === 'string' && COLOR.test(v) ? v : fb);
const num = (v) => typeof v === 'number' && Number.isFinite(v);

/** Eksik alanları varsayılandan doldurur; diziler olduğu gibi alınır, tip uyuşmazsa varsayılan kalır. */
function merge(def, val) {
  if (Array.isArray(def)) return Array.isArray(val) ? val : def;
  if (def && typeof def === 'object') {
    const o = {};
    const src = val && typeof val === 'object' && !Array.isArray(val) ? val : {};
    for (const k of new Set([...Object.keys(def), ...Object.keys(src)])) o[k] = k in def ? merge(def[k], src[k]) : src[k];
    return o;
  }
  if (def === null) return val ?? null;
  return typeof val === typeof def ? val : def;
}

function cleanPose(pose) {
  const p = merge(defaultPose('idle'), pose);
  for (const k of Object.keys(p.colors)) p.colors[k] = okColor(p.colors[k], defaultPose().colors[k] || '#ff51de');
  p.fx.color = okColor(p.fx.color, '#7b6cff');
  p.dress.hem.color = okColor(p.dress.hem.color, '#FCAE04');
  p.face.mouth = { set: 'gritted', manic: 'shout' }[p.face.mouth] || p.face.mouth; // eski ağız adları
  p.dress.patternColor = okColor(p.dress.patternColor, '#fff8e6');
  for (const k of ['L', 'R']) for (const f of ['elbow', 'hand']) if (!(p.arms[k][f]?.length === 2 && p.arms[k][f].every(num))) return null;
  for (const pts of [p.dress.pts, p.crown.pts]) if (!(pts.length >= 3 && pts.every((q) => Array.isArray(q) && num(q[0]) && num(q[1])))) return null;
  return p;
}

function cleanHead(pose) {
  const d = defaultHead(), p = merge(d, pose);
  for (const k of Object.keys(p.colors)) p.colors[k] = okColor(p.colors[k], d.colors[k] || '#ff51de');
  if (!(p.crown.pts.length >= 3 && p.crown.pts.every((q) => Array.isArray(q) && num(q[0]) && num(q[1])))) p.crown.pts = d.crown.pts;
  return p;
}

export function fromJSON(str) {
  try {
    const o = JSON.parse(str);
    if (!o || o.v !== VERSION || !Array.isArray(o.layers) || !SIZES[o.size]) return null;
    const base = createScene(o.size);
    const scene = { ...base, base: SIZES[o.base] ? o.base : o.size, style: styleOf(o.style?.key) ? { key: o.style.key, pal: o.style.pal | 0, seed: Math.max(1, o.style.seed | 0) } : null, bg: merge(base.bg, o.bg), layers: [], selected: typeof o.selected === 'string' ? o.selected : null };
    scene.bg.color = okColor(scene.bg.color, base.bg.color);
    for (const l of o.layers) {
      if (l?.kind === 'art' && !isArt(l.type)) continue;
      if (!l || typeof l.id !== 'string' || !DEFAULTS[l.kind] || !num(l.x) || !num(l.y)) return null;
      const c = { ...l };
      for (const k of ['w', 'h']) if (!num(c[k])) c[k] = DEFAULTS[l.kind][k];
      for (const k of ['rot', 'opacity']) if (!num(c[k])) c[k] = k === 'opacity' ? 1 : 0;
      c.fill = c.fill == null ? null : okColor(c.fill, null);
      c.stroke = c.stroke == null ? null : okColor(c.stroke, null);
      if (c.ext !== undefined) c.ext = okColor(c.ext, '#FC1E00');
      for (const k of ['depth', 'skew', 'seed', 'si']) if (c[k] !== undefined && !num(c[k])) delete c[k];
      if (c.cols !== undefined) c.cols = Array.isArray(c.cols) ? c.cols.slice(0, 8).map((v) => okColor(v, '#FC1E00')) : undefined;
      if (l.kind === 'hero') { if (!l.pose?.arms?.L || !l.pose?.dress?.pts || !l.pose?.crown?.pts) return null; c.pose = cleanPose(l.pose); if (!c.pose) return null; }
      if (l.kind === 'head') c.pose = cleanHead(l.pose);
      scene.layers.push(c);
    }
    for (const [size, map] of Object.entries(o.layouts && typeof o.layouts === 'object' ? o.layouts : {})) {
      if (!SIZES[size] || !map || typeof map !== 'object') continue;
      const m = scene.layouts[size] = {};
      for (const [id, p] of Object.entries(map)) if (p && ['x', 'y', 'w', 'h', 'rot'].every((k) => num(p[k]))) m[id] = pick(p);
    }
    if (o.poses && typeof o.poses === 'object' && !Array.isArray(o.poses)) {
      for (const [n, p] of Object.entries(o.poses)) {
        if (!p?.arms?.L || !p?.arms?.R || !p?.dress?.pts || !p?.crown?.pts) continue;
        const c = cleanPose(p);
        if (c) scene.poses[String(n).slice(0, 40)] = c;
      }
    }
    return scene;
  } catch { return null; }
}

/** Anlık görüntü tabanlı geri al. push() değişiklikten ÖNCE çağrılır. */
export function history(scene, limit = 80) {
  const undo = [], redo = [];
  // Kayıtlı pozlar geri almanın dışında: geri al bir pozu silmesin.
  const snap = () => { const { poses, ...rest } = scene; return clone(rest); };
  const restore = (s) => { const poses = scene.poses; for (const k of Object.keys(scene)) delete scene[k]; Object.assign(scene, clone(s), { poses }); };
  return {
    push() { undo.push(snap()); if (undo.length > limit) undo.shift(); redo.length = 0; },
    undo() { if (!undo.length) return false; redo.push(snap()); restore(undo.pop()); return true; },
    redo() { if (!redo.length) return false; undo.push(snap()); restore(redo.pop()); return true; },
  };
}
