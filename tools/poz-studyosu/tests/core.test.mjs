import { test } from 'node:test';
import assert from 'node:assert/strict';
import '../js/core.js';
import '../js/sprites.js';
import '../js/presets.js';
const { Poz, PozPresets, PozSprites } = globalThis;
const hem = (f) => f.drape.hem[1][0] - f.drape.hem[0][0];
const still = (o, cloth = {}) => Poz.build({ loop: true, frames: 1, keys: { 0: o }, cloth }, PozSprites)[0];

test('bacak kemikleri uzamaz, ayak zeminin altına inmez', () => {
  for (const id in PozPresets) for (const f of Poz.build(PozPresets[id], PozSprites)) for (const s of ['n', 'f']) {
    const l = f.drape.legs[s], bone = f.cloth.bone, d = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);
    assert.ok(Math.abs(d(l.hip, l.knee) - bone) < 0.01, `${id} üst bacak`);
    assert.ok(Math.abs(d(l.knee, l.foot) - bone) < 0.01, `${id} alt bacak`);
    assert.ok(l.foot[1] <= Poz.ANKLE + 0.001, `${id} ayak`);
  }
});
test('diz sürüklenince diz istenen yöne gider', () => {
  const p = Poz.pose(), k = Poz.solve({ ...p, ...Poz.dragKnee(p, 'n', [40, 47]) }).n.knee;
  assert.ok(k[0] > 35 && Math.abs(k[1] - 47) < 1.5, String(k));
});
test('döngüde ara kare son ana kareden başa sarar', () => {
  const keys = { 0: { hx: 30 }, 4: { hx: 34 } };
  assert.ok(Math.abs(Poz.poseAt(keys, 6, 8, true).hx - 32) < 0.01);
  assert.equal(Poz.poseAt(keys, 6, 8, false).hx, 34);
});
test('açılan bacak eteği iter ve gölgeyi değiştirir', () => {
  const o = { nx: 40, fx: 23, fy: 53 }, a = still({}, { full: 6.5 }), b = still(o, { full: 6.5 }), l = b.drape.legs;
  assert.ok(hem(b) > hem(a) + 3);
  assert.ok(b.drape.hem[0][0] < l.f.foot[0] && b.drape.hem[1][0] > l.n.foot[0]);
  const flat = still(o, { full: 8.5, leg: 0 }).pixels, lit = still(o, { full: 8.5, leg: 1 }).pixels;
  assert.ok(flat.filter((v, i) => v !== lit[i]).length > 10);
});
test('gecikme eteği önceki kareye yakın tutar', () => {
  const mk = (lag) => Poz.build({ loop: false, frames: 2, keys: { 0: {}, 1: { sway: 12 } }, cloth: { lag } }, PozSprites)[1].drape.hem[1][0];
  assert.ok(mk(0.8) < mk(0) - 1);
});
test('ayaklar dururken gizli, koşuda görünür', () => {
  const feet = (f) => f.pixels.filter((v, i) => i >= 64 * 50 && (v === 2 || v === 3)).length;
  assert.equal(feet(Poz.build(PozPresets.idle, PozSprites)[0]), 0);
  for (const k of ['run', 'run2']) { const n = Poz.build(PozPresets[k], PozSprites).map(feet); assert.ok(n.filter((v) => v > 3).length >= 6, k + ' ' + n); }
});
test('durma pozu oyundaki çizime yakın', () => {
  const px = Poz.build(PozPresets.idle, PozSprites)[0].pixels;
  let head = 0; PozSprites.head.forEach((r, y) => [...r].forEach((v, x) => { if (+v && px[y * 64 + x] !== +v) head++; }));
  assert.equal(head, 0);
});
test('koşuda etek açılıp daralır, gövde yükselirken uzar', () => {
  const run = Poz.build(PozPresets.run2, PozSprites), w = run.map(hem), h = run.map((f) => f.drape.hemMid[1] - f.pose.hy);
  assert.ok(Math.max(...w) - Math.min(...w) >= 7, w.join(' '));
  assert.ok(Math.max(...h) - Math.min(...h) >= 3, h.join(' '));
});
test('kumaş hiçbir hazır harekette kendini dolamaz ve zemine girmez', () => {
  for (const id in PozPresets) for (const f of Poz.build(PozPresets[id], PozSprites)) {
    assert.ok(hem(f) > 8, id); assert.ok(f.drape.poly.every((q) => q.every(Number.isFinite) && q[1] <= Poz.GROUND + 0.6), id);
  }
});
test('tırmanmada hiçbir parça duvarın içine girmez, bir ayak hep duvarda', () => {
  for (const f of Poz.build(PozPresets.climb, PozSprites)) {
    const l = f.drape.legs;
    for (const q of [...f.drape.poly, l.n.knee, l.f.knee]) assert.ok(q[0] <= Poz.WALL + 0.3, String(q));
    assert.ok(Math.max(l.n.heel[0], l.f.heel[0]) > Poz.WALL - 2.2);
    f.pixels.forEach((v, i) => assert.ok(!v || i % 64 < Poz.WALL + 1, 'piksel ' + i % 64));
  }
});
test('iki sallanma uç uca eklenir', () => {
  const F = PozPresets.swingF.keys, B = PozPresets.swingB.keys;
  assert.deepEqual(F[6], B[0]); assert.deepEqual(B[6], F[0]);
});
test('yerçekimi dönüşü baş aşağı biter ve dönme gidip gelince aynı noktaya varır', () => {
  assert.equal(Poz.build(PozPresets.flip, PozSprites).at(-1).pose.rot, 180);
  const q = Poz.turn(Poz.turn([10, 50], 73), -73); assert.ok(Math.hypot(q[0] - 10, q[1] - 50) < 1e-9);
});
test('çömelince gövde alçalır, etek yere yayılır', () => {
  const c = Poz.build(PozPresets.crouch, PozSprites); assert.ok(c[3].pose.hy > c[0].pose.hy + 3); assert.ok(hem(c[2]) > hem(c[0]) + 3);
});
test('yerinde zıplamada karakter yana kaymaz, havalanır ve kare dışına taşmaz', () => {
  const h = Poz.build(PozPresets.hop, PozSprites);
  assert.ok(h.every((f) => f.pose.hx === 32));
  assert.ok(h.slice(3, 7).every((f) => Math.max(f.drape.legs.n.foot[1], f.drape.legs.f.foot[1]) < Poz.ANKLE - 1));
  for (const f of h) assert.ok(!f.pixels.slice(0, 64).some(Boolean), 'taç üstten taşıyor');
});
test('uçurum kenarında yakın ayak yerden kopmaz, uzak ayak boşluğa taşar', () => {
  const e = Poz.build(PozPresets.edge, PozSprites);
  for (const f of e) { const n = f.drape.legs.n.foot; assert.ok(Math.abs(n[0] - 29.5) < 0.1 && Math.abs(n[1] - Poz.ANKLE) < 0.1, String(n)); assert.ok(f.drape.legs.n.toe[0] < Poz.LEDGE); }
  assert.ok(e.some((f) => f.drape.legs.f.foot[0] > Poz.LEDGE + 3));
});
test('sapan önce geri gerilir, sonra öne fırlar', () => {
  const x = Poz.build(PozPresets.sling, PozSprites).map((f) => f.pose.hx); assert.ok(x[2] < x[0] - 3 && x[4] > x[0] + 2);
});
test('duvarda yorulma ve kayma: duvara girmez, yakın ayak duvarda kalır', () => {
  for (const k of ['tired', 'slide']) for (const [i, f] of Poz.build(PozPresets[k], PozSprites).entries()) {
    assert.ok(f.drape.legs.n.foot[0] > 42.8, k + i + ' ' + f.drape.legs.n.foot);
    f.pixels.forEach((v, j) => assert.ok(!v || j % 64 < Poz.WALL, k + i));
  }
});
test('bekleme hareketleri durma pozunda başlar ve biter, taç havalanıp yerine oturur', () => {
  const rest = Poz.pose({});
  for (const k of ['look', 'hat', 'yawn']) { const b = Poz.build(PozPresets[k], PozSprites); assert.deepEqual(b[0].pose, rest, k); assert.deepEqual(b.at(-1).pose, rest, k); for (const f of b) assert.ok(!f.pixels.slice(0, 64).some(Boolean), k + ' taç taşıyor'); }
  assert.ok(Poz.build(PozPresets.hat, PozSprites).some((f) => f.pose.hat >= 5));
});
test('duvarı iterken karakter duvara değer ama içine girmez', () => {
  let best = 0; for (const f of Poz.build(PozPresets.push, PozSprites)) f.pixels.forEach((v, j) => { if (v) { best = Math.max(best, j % 64); assert.ok(j % 64 < Poz.WALL); } });
  assert.ok(best >= Poz.WALL - 2, 'en sağ ' + best);
});
test('seri zıplama yere değerek başlar, zıplamanın son pozunda biter, taç taşmaz', () => {
  const side = { chain: 'n', chainB: 'f' };
  for (const k in side) {
    const b = Poz.build(PozPresets[k], PozSprites); assert.ok(b[0].drape.legs[side[k]].foot[1] > Poz.ANKLE - 0.1);
    for (const f of b) assert.ok(!f.pixels.slice(0, 64).some(Boolean), k);
  }
  assert.deepEqual(Poz.build(PozPresets.chain, PozSprites)[3].pose, Poz.build(PozPresets.jump, PozSprites)[4].pose);
});
test('yönlü dashler: kareden taşmaz, sürüşte bacaklar gidişin tersinde (aşağıda önde) kalır', () => {
  const feet = (k) => { const f = Poz.build(PozPresets[k], PozSprites)[2], l = f.drape.legs; return (l.n.foot[0] + l.f.foot[0]) / 2 - f.pose.hx; };
  for (const k of ['dashUF', 'dashU', 'dashDF', 'dashD']) {
    const b = Poz.build(PozPresets[k], PozSprites); assert.equal(b.length, PozPresets.dash.frames, k);
    for (const f of b) { assert.equal(f.pose.rot, 0, k); assert.ok(!f.pixels.slice(0, 64).some(Boolean), k + ' taç taşıyor'); }
  }
  assert.ok(feet('dashUF') < -5); assert.ok(Math.abs(feet('dashU')) < 2); assert.ok(feet('dashDF') > 5); assert.ok(Math.abs(feet('dashD')) < 2);
});
