import { test } from 'node:test';
import assert from 'node:assert/strict';
import { armPath, rot, dist } from '../js/geom.js';
import { defaultPose, solve, clampSquash, dressPoints, crownPoints, POSES, dressToBody, bodyToDress } from '../js/rig.js';

test('shoulders rotate with body', () => {
  const p = defaultPose('dualSwing');
  p.rot = 0;
  const a = solve(p).shoulders.L;
  p.rot = 90;
  const b = solve(p).shoulders.L;
  const exp = rot(a, 90);
  assert.ok(Math.abs(b[0] - exp[0]) < 0.01 && Math.abs(b[1] - exp[1]) < 0.01);
});

test('dress sway keeps the waist fixed and moves the hem', () => {
  const p = defaultPose('idle');
  const a = dressPoints(p);
  p.dress.sway = 30;
  const b = dressPoints(p);
  assert.ok(dist(a[0], b[0]) < 0.001, 'waist point moved');
  const hem = a.reduce((m, q, i) => (q[1] > a[m][1] ? i : m), 0);
  assert.ok(dist(a[hem], b[hem]) > 10, 'hem did not move');
});

test('dress length and flare scale the hem', () => {
  const p = defaultPose('idle');
  const a = dressPoints(p);
  p.dress.length = 1.5; p.dress.flare = 0.5;
  const b = dressPoints(p);
  const maxY = (pts) => Math.max(...pts.map((q) => q[1]));
  const width = (pts) => Math.max(...pts.map((q) => q[0])) - Math.min(...pts.map((q) => q[0]));
  assert.ok(maxY(b) > maxY(a) + 20);
  assert.ok(width(b) > width(a) + 10);
});

test('crown follows its rotation', () => {
  const p = defaultPose('idle');
  const a = crownPoints(p);
  p.crown.rot = 20;
  const b = crownPoints(p);
  assert.ok(dist(a[5], b[5]) > 5);
});

test('armPath passes near elbow', () => {
  const r = armPath([0, 0], [100, -60], [200, 0]);
  assert.ok(dist(r.mid, [100, -60]) < 2, 'mid ' + r.mid);
});

test('armPath degenerate', () => {
  const r = armPath([5, 5], [5, 5], [5, 5]);
  assert.ok(!r.d.includes('NaN'));
  assert.ok(Number.isFinite(r.endAngle));
});

test('squash clamps', () => {
  assert.equal(clampSquash(0), 0.4);
  assert.equal(clampSquash(-1), 0.4);
  assert.equal(clampSquash(9), 2.5);
  assert.equal(clampSquash(1.2), 1.2);
});

test('presets exist and dualSwing hands differ', () => {
  const p = defaultPose('dualSwing');
  assert.notDeepEqual(p.arms.L.hand, p.arms.R.hand);
  for (const n of Object.keys(POSES)) assert.ok(defaultPose(n).arms.L, n);
  assert.ok(Object.keys(POSES).length >= 4);
});

test('negative flare stays invertible deep in the hem', () => {
  const p = defaultPose('idle');
  p.dress.flare = -0.6;
  const b = dressToBody(p, [40, 200]);
  const back = bodyToDress(p, b);
  assert.ok(Math.abs(back[0] - 40) < 0.01 && Math.abs(back[1] - 200) < 0.01, String(back));
  assert.ok(dressToBody(p, [40, 200])[0] - 56 * 0 > 0, 'mirrored');
});
