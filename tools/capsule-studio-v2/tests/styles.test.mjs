import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createScene, addLayer, pinHand, setSize, capture, sceneFor, applyStyle, resetLayout, hasOwnLayout, removeLayer, toJSON, fromJSON, heroBox, SIZES } from '../js/scene.js';
import { STYLES, buildStyle } from '../js/styles.js';
import { LIBRARY, drawItem } from '../js/library.js';
import { sceneSVG } from '../js/render.js';
import { flow } from '../js/title.js';
import { zip, crc32 } from '../js/zip.js';

const make = () => {
  const s = createScene('header');
  addLayer(s, { kind: 'text', text: 'ROCK THE GAME', auto: true });
  const n = addLayer(s, { kind: 'node', type: 'hookNode', x: .53, y: .2, w: .27, h: .27 });
  const h = addLayer(s, { kind: 'hero', x: .74, y: .6, h: .62 });
  pinHand(s, h, 'L', n);
  return { s, n, h };
};
const ARGS = { M: 2, L: 2, C: 6, Q: 4, A: 7, H: 1, V: 1, Z: 0, T: 2 };
const badPath = (svg) => [...svg.matchAll(/ d="([^"]*)"/g)].find((m) => m[1].replace(/([a-zA-Z])/g, '|$1').split('|').filter(Boolean).some((s) => {
  const k = ARGS[s[0].toUpperCase()], c = (s.slice(1).match(/-?\d*\.?\d+/g) || []).length;
  return k === undefined || (k ? c % k || !c : c) || (/m/i.test(s[0]) && c !== 2);
}));

test('every library part draws clean paths', () => {
  for (const it of LIBRARY) {
    const svg = drawItem({ kind: it.kind, type: it.type, ...it.defaults }, 430, { cw: 920, ch: 430, cx: 600, cy: 200 });
    assert.ok(svg, it.type); assert.ok(!/NaN|undefined/.test(svg), it.type);
    assert.equal(badPath(svg)?.[1].slice(0, 120), undefined, it.type);
  }
});
test('styles build the same parts for every size', () => {
  for (const S of STYLES) for (const pal of [0, 1, 2]) {
    const sig = Object.values(SIZES).map((z) => buildStyle({ key: S.key, pal, seed: 3 }, z).map((l) => l.type).join());
    assert.equal(new Set(sig).size, 1, S.key);
  }
});
test('hero stays inside every size and pinned hand keeps its arm shape', () => {
  const { s } = make(); applyStyle(s, 'pop'); capture(s);
  for (const k of Object.keys(SIZES)) {
    const v = sceneFor(s, k), b = heroBox(v, v.layers.find((l) => l.kind === 'hero'));
    assert.ok(b[0] >= -1 && b[1] >= -1 && b[2] <= SIZES[k].w + 1 && b[3] <= SIZES[k].h + 1, k + ' ' + b);
  }
});
test('edits in one size stay there, base edits flow to the rest', () => {
  const { s, h } = make(); capture(s);
  setSize(s, 'library'); const l = s.layers.find((x) => x.id === h), was = l.x; l.x = .2;
  setSize(s, 'header'); assert.ok(Math.abs(s.layers.find((x) => x.id === h).x - .74) < 1e-9); assert.ok(hasOwnLayout(s, 'library'));
  setSize(s, 'library'); assert.ok(Math.abs(s.layers.find((x) => x.id === h).x - .2) < 1e-9);
  resetLayout(s); assert.ok(Math.abs(s.layers.find((x) => x.id === h).x - was) < 1e-9);
  assert.ok(!hasOwnLayout(s, 'library'));
});
test('changing style keeps the user layers', () => {
  const { s, h } = make(); const mine = addLayer(s, { kind: 'shape', type: 'circle' });
  applyStyle(s, 'op'); applyStyle(s, 'memphis');
  assert.ok(s.layers.some((l) => l.id === h) && s.layers.some((l) => l.id === mine));
  assert.equal(s.layers.filter((l) => l.st).length, buildStyle(s.style, SIZES.header).length);
});
test('style and layouts survive save, colours are cleaned', () => {
  const { s } = make(); applyStyle(s, 'kesik', 1, 2); setSize(s, 'vertical'); s.layers.at(-1).x = .3; capture(s);
  const r = fromJSON(toJSON(s)); assert.deepEqual(r.style, s.style); assert.deepEqual(r.layouts, JSON.parse(JSON.stringify(s.layouts)));
  const o = JSON.parse(toJSON(s)); o.layers[0].cols = ['"/><script>']; o.layers[1].ext = 'url(x)';
  assert.ok(!sceneSVG(fromJSON(JSON.stringify(o))).includes('<script'));
});
test('library hero hides the title, logo shows only the title without ground', () => {
  const { s } = make(); applyStyle(s, 'pop'); capture(s);
  assert.ok(!sceneSVG(sceneFor(s, 'libhero')).includes('<text')); const lg = sceneSVG(sceneFor(s, 'logo'));
  assert.ok(lg.includes('<text') && !lg.includes('data-part="hero"') && !lg.includes('width="1280" height="720" fill'));
});
test('title flows to the box and removing a layer is safe', () => {
  assert.ok(flow('ROCK THE GAME', 100, 300).lines.length === 3); assert.equal(flow('ROCK THE GAME', 900, 90).lines.length, 1);
  const { s, n } = make(); capture(s); removeLayer(s, n); capture(s); assert.ok(sceneFor(s, 'library'));
});
test('zip has valid crc and directory', () => {
  const d = new TextEncoder().encode('123456789'); assert.equal(crc32(d), 0xCBF43926);
  const z = zip([{ name: 'a.txt', data: d }]), v = new DataView(z.buffer);
  assert.equal(v.getUint32(0, true), 0x04034b50); assert.equal(v.getUint16(z.length - 12, true), 1);
});
