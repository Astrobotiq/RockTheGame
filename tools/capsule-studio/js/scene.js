// Sahne modeli: katmanlar, boyut, geri al, JSON. DOM yok.
// Konum x,y tuvalin 0–1 oranı (genişlik, yükseklik); w,h tuval yüksekliğinin oranı.
// Böylece Steam boyutu değişince yerleşim oransal kalır.
import { defaultPose } from './rig.js';

export const SIZES = {
  header: { w: 920, h: 430, label: 'Header' },
  main: { w: 1232, h: 706, label: 'Main' },
  small: { w: 462, h: 174, label: 'Small' },
  library: { w: 600, h: 900, label: 'Library 2:3' },
  vertical: { w: 748, h: 896, label: 'Vertical' },
};
export const HERO_UNITS = 300; // kahramanın yerel yüksekliği (h=1 → tuval yüksekliği)
export const VERSION = 1;

let counter = 0;
const newId = (kind) => kind[0] + Date.now().toString(36).slice(-4) + (counter++).toString(36);
const clone = (o) => JSON.parse(JSON.stringify(o));

export function createScene(size = 'header') {
  return { v: VERSION, size, bg: { color: '#F1E6C7', paper: true, crt: true, wobble: 0.35 }, layers: [], selected: null, poses: {} };
}

const DEFAULTS = {
  hero: { x: 0.72, y: 0.6, w: 0.7, h: 0.7, fill: null, stroke: null },
  node: { x: 0.5, y: 0.3, w: 0.2, h: 0.2, fill: null, stroke: null },
  shape: { x: 0.5, y: 0.5, w: 0.3, h: 0.3, fill: '#597DCE', stroke: null },
  doodle: { x: 0.5, y: 0.5, w: 0.22, h: 0.22, fill: null, stroke: '#FCAE04' },
  logo: { x: 0.24, y: 0.5, w: 0.8, h: 0.5, fill: null, stroke: null },
  text: { x: 0.24, y: 0.5, w: 0.8, h: 0.22, fill: '#140C1C', stroke: null },
};

export function addLayer(scene, partial) {
  const kind = partial.kind || 'shape';
  const l = { id: newId(kind), kind, type: partial.type || kind, rot: 0, opacity: 1, hidden: false, locked: false, flip: false, ...DEFAULTS[kind], ...partial };
  if (kind === 'hero' && !l.pose) l.pose = defaultPose(partial.poseName || 'dualSwing');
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
  c.x = Math.min(1, c.x + 0.03); c.y = Math.min(1, c.y + 0.03);
  if (c.kind === 'hero') for (const k of ['L', 'R']) c.pose.arms[k].pinnedTo = null;
  scene.layers.splice(scene.layers.indexOf(src) + 1, 0, c);
  scene.selected = c.id;
  return c.id;
}

export const setSize = (scene, size) => { if (SIZES[size]) scene.size = size; };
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
  p.dress.hem.color = okColor(p.dress.hem.color, '#FCAE04');
  p.face.mouth = { set: 'gritted', manic: 'shout' }[p.face.mouth] || p.face.mouth; // eski ağız adları
  p.dress.patternColor = okColor(p.dress.patternColor, '#fff8e6');
  for (const k of ['L', 'R']) for (const f of ['elbow', 'hand']) if (!(p.arms[k][f]?.length === 2 && p.arms[k][f].every(num))) return null;
  for (const pts of [p.dress.pts, p.crown.pts]) if (!(pts.length >= 3 && pts.every((q) => Array.isArray(q) && num(q[0]) && num(q[1])))) return null;
  return p;
}

export function fromJSON(str) {
  try {
    const o = JSON.parse(str);
    if (!o || o.v !== VERSION || !Array.isArray(o.layers) || !SIZES[o.size]) return null;
    const base = createScene(o.size);
    const scene = { ...base, bg: merge(base.bg, o.bg), layers: [], selected: typeof o.selected === 'string' ? o.selected : null };
    scene.bg.color = okColor(scene.bg.color, base.bg.color);
    for (const l of o.layers) {
      if (!l || typeof l.id !== 'string' || !DEFAULTS[l.kind] || !num(l.x) || !num(l.y)) return null;
      const c = { ...l };
      for (const k of ['w', 'h']) if (!num(c[k])) c[k] = DEFAULTS[l.kind][k];
      for (const k of ['rot', 'opacity']) if (!num(c[k])) c[k] = k === 'opacity' ? 1 : 0;
      c.fill = c.fill == null ? null : okColor(c.fill, null);
      c.stroke = c.stroke == null ? null : okColor(c.stroke, null);
      if (l.kind === 'hero') { if (!l.pose?.arms?.L || !l.pose?.dress?.pts || !l.pose?.crown?.pts) return null; c.pose = cleanPose(l.pose); if (!c.pose) return null; }
      scene.layers.push(c);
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
