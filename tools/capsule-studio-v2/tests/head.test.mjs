import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createScene, addLayer, getLayer, onlyHere, headForHero, sceneFor, setSize, capture, toJSON, fromJSON } from '../js/scene.js';
import { headEyes, LIGHT } from '../js/head.js';
import { layerMarkup } from '../js/render.js';

const make = () => {
  const s = createScene('header');
  const hero = addLayer(s, { kind: 'hero' }), node = addLayer(s, { kind: 'node', type: 'hookNode' }), title = addLayer(s, { kind: 'text', text: 'ROCK THE GAME' });
  return { s, hero, node, title };
};
const at = (s, size, id) => { const l = getLayer(sceneFor(s, size), id); return [l.x, l.y, l.w, l.h, !!l.off]; };

test('crown toggles and the head stays put', () => {
  const s = createScene('header'), l = getLayer(s, addLayer(s, { kind: 'head' }));
  const on = layerMarkup(s, l); l.pose.crown.on = false; const off = layerMarkup(s, l);
  assert.match(on, /data-part="crown"/); assert.doesNotMatch(off, /data-part="crown"/);
  assert.equal(on.match(/scale\([^)]*\) translate\([^)]*\)/)[0], off.match(/scale\([^)]*\) translate\([^)]*\)/)[0]);
  assert.doesNotMatch(on + off, /NaN|undefined/);
});

for (const size of ['small', 'header', 'library']) test('head swap in ' + size + ' leaves other sizes alone', () => {
  const { s, hero, node, title } = make();
  setSize(s, size); capture(s);
  const sizes = ['header', 'main', 'small', 'library', 'vertical'].filter((k) => k !== size), ids = [hero, node, title];
  const before = sizes.map((k) => ids.map((id) => at(s, k, id)));
  const head = addLayer(s, { kind: 'head' }); onlyHere(s, head); headForHero(s, head); capture(s);
  assert.deepEqual(sizes.map((k) => ids.map((id) => at(s, k, id))), before);
  for (const k of sizes) assert.equal(at(s, k, head)[4], true, k);
  assert.equal(getLayer(s, head).off, false); assert.equal(getLayer(s, hero).off, true);
  setSize(s, sizes[0]); setSize(s, size);
  assert.equal(getLayer(s, head).off, false); assert.equal(getLayer(s, hero).off, true);
});

test('head survives save and load, broken data is repaired', () => {
  const s = createScene('small'), id = addLayer(s, { kind: 'head' }); getLayer(s, id).pose.crown.on = false;
  assert.equal(getLayer(fromJSON(toJSON(s)), id).pose.crown.on, false);
  getLayer(s, id).pose = { crown: { pts: 'x' }, colors: { body: 'url(#a)' } };
  const p = getLayer(fromJSON(toJSON(s)), id).pose;
  assert.equal(p.colors.body, '#ff51de'); assert.ok(p.crown.pts.length >= 3);
});

test('a crown edited on the hero keeps its own shape on the head', () => {
  const s = createScene('header'), l = getLayer(s, addLayer(s, { kind: 'head' })), a = layerMarkup(s, l);
  l.pose.crown.pts[2] = [0, -20, 0]; const b = layerMarkup(s, l);
  assert.notEqual(a, b); assert.doesNotMatch(a + b, /NaN|undefined/);
});

test('eye gap separates the eyes, shadows can be switched off, old heads still draw', () => {
  const s = createScene('header'), id = addLayer(s, { kind: 'head' }), l = getLayer(s, id), P = l.pose;
  P.face.eyeGap = 26; const { r, c } = headEyes(P.face); assert.ok(c[1][0] - c[0][0] > 2 * r + 6);
  Object.assign(P.light, { body: 0, size: 0, dots: false, socket: 0, eye: 0, gloss: 0, rim: false }); assert.doesNotMatch(layerMarkup(s, l), /NaN|undefined/);
  delete P.light; delete P.face.eyeGap; assert.doesNotMatch(layerMarkup(s, l), /NaN|undefined/);
  assert.deepEqual(getLayer(fromJSON(toJSON(s)), id).pose.light, LIGHT);
});
