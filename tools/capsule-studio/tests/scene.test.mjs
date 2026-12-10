import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createScene, addLayer, removeLayer, moveLayer, duplicate, pinHand, setSize, toJSON, fromJSON, history, heroHand } from '../js/scene.js';

test('resize keeps relative positions', () => {
  const s = createScene('header');
  const id = addLayer(s, { kind: 'shape', type: 'circle', x: 0.3, y: 0.6 });
  setSize(s, 'library');
  const l = s.layers.find((l) => l.id === id);
  assert.equal(l.x, 0.3); assert.equal(l.y, 0.6); assert.equal(s.size, 'library');
});

test('deleting node unpins hands', () => {
  const s = createScene('header');
  const hero = addLayer(s, { kind: 'hero' });
  const node = addLayer(s, { kind: 'node', type: 'hookNode', x: 0.5, y: 0.2 });
  pinHand(s, hero, 'L', node);
  const h = s.layers.find((l) => l.id === hero);
  assert.equal(h.pose.arms.L.pinnedTo, node);
  assert.equal(h.pose.arms.L.glove, 'fist');
  removeLayer(s, node);
  assert.equal(h.pose.arms.L.pinnedTo, null);
  assert.ok(Number.isFinite(h.pose.arms.L.hand[0]));
});

test('pinned hand follows node', () => {
  const s = createScene('header');
  const hero = addLayer(s, { kind: 'hero', x: 0.7, y: 0.6 });
  const node = addLayer(s, { kind: 'node', type: 'hookNode', x: 0.5, y: 0.2 });
  pinHand(s, hero, 'R', node);
  const a = heroHand(s, s.layers.find((l) => l.id === hero), 'R');
  s.layers.find((l) => l.id === node).x = 0.4;
  const b = heroHand(s, s.layers.find((l) => l.id === hero), 'R');
  assert.ok(b[0] < a[0]);
});

test('load rejects bad json', () => {
  assert.equal(fromJSON('{'), null);
  assert.equal(fromJSON('{"v":99,"layers":[]}'), null);
  assert.equal(fromJSON('{"v":1}'), null);
  assert.equal(fromJSON('{"v":1,"size":"header","layers":[{"id":"h1","kind":"hero","pose":{"arms":{}}}]}'), null, 'old pose without dress');
  const s = createScene('header');
  addLayer(s, { kind: 'hero' });
  assert.deepEqual(fromJSON(toJSON(s)), s);
});

test('undo restores', () => {
  const s = createScene('header');
  const h = history(s);
  h.push();
  addLayer(s, { kind: 'shape', type: 'rect' });
  assert.equal(s.layers.length, 1);
  h.undo();
  assert.equal(s.layers.length, 0);
  h.redo();
  assert.equal(s.layers.length, 1);
});

test('duplicate gets new id', () => {
  const s = createScene('header');
  const a = addLayer(s, { kind: 'shape', type: 'rect' });
  const b = duplicate(s, a);
  assert.notEqual(a, b);
  assert.equal(s.layers.length, 2);
});

test('moveLayer order', () => {
  const s = createScene('header');
  const a = addLayer(s, { kind: 'shape', type: 'rect' });
  const b = addLayer(s, { kind: 'shape', type: 'circle' });
  moveLayer(s, b, -1);
  assert.deepEqual(s.layers.map((l) => l.id), [b, a]);
  moveLayer(s, b, -1);
  assert.deepEqual(s.layers.map((l) => l.id), [b, a]);
});

test('load fills missing fields so the app can render', () => {
  const s = fromJSON('{"v":1,"size":"header","layers":[{"id":"h1","kind":"hero","x":0.5,"y":0.5,"h":0.6,"w":0.6,"pose":{"arms":{"L":{"elbow":[0,0],"hand":[1,1]}},"dress":{"pts":[[0,0,0],[1,0,0],[1,1,0]]},"crown":{"pts":[[0,0,0],[1,0,0],[1,1,0]]}}}]}');
  assert.ok(s, 'should load');
  assert.equal(typeof s.bg.color, 'string');
  const p = s.layers[0].pose;
  assert.ok(p.arms.R && p.face && p.colors && p.dress.hem);
  assert.deepEqual(p.dress.pts, [[0, 0, 0], [1, 0, 0], [1, 1, 0]]);
});

test('saved poses travel with the scene and survive undo', () => {
  const s = createScene('header');
  assert.deepEqual(s.poses, {});
  const hero = addLayer(s, { kind: 'hero' });
  const h = history(s);
  h.push();
  addLayer(s, { kind: 'shape', type: 'rect' });
  s.poses['Uçuş'] = JSON.parse(JSON.stringify(s.layers.find((l) => l.id === hero).pose));
  h.undo();
  assert.ok(s.poses['Uçuş'], 'undo dropped the saved pose');
  const back = fromJSON(toJSON(s));
  assert.ok(back.poses['Uçuş'].arms.L.hand);
  const bad = fromJSON('{"v":1,"size":"header","layers":[],"poses":{"x":{"arms":"no"},"y":5}}');
  assert.ok(bad, 'bad poses must not reject the scene');
  assert.deepEqual(Object.keys(bad.poses), []);
});

test('load rejects non-numeric positions', () => {
  assert.equal(fromJSON('{"v":1,"size":"header","layers":[{"id":"a","kind":"shape","x":"left","y":0.5}]}'), null);
});

test('load strips colour injection', () => {
  const evil = '\\"/><image href=x onerror=alert(1) ';
  const s = fromJSON(`{"v":1,"size":"header","bg":{"color":"${evil}"},"layers":[{"id":"a","kind":"shape","type":"rect","x":0.5,"y":0.5,"w":0.2,"h":0.2,"fill":"${evil}","stroke":"#FC1E00"}]}`);
  assert.ok(s);
  assert.ok(!JSON.stringify(s).includes('onerror'));
  assert.equal(s.layers[0].stroke, '#FC1E00');
});

test('old mouth names load as their redrawn versions', () => {
  const s = createScene('header');
  const id = addLayer(s, { kind: 'hero' });
  s.layers[0].pose.face.mouth = 'manic';
  delete s.layers[0].pose.face.brow;
  const back = fromJSON(toJSON(s));
  assert.equal(back.layers[0].pose.face.mouth, 'shout');
  assert.equal(back.layers[0].pose.face.brow, 'none');
  assert.ok(id);
});
