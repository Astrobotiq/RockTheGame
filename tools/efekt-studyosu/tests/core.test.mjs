import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';
for (const f of ['core', 'moves', 'dunya', 'nesne']) vm.runInThisContext(readFileSync(new URL(`../js/${f}.js`, import.meta.url), 'utf8'));
const { STYLES, LIMITS, PALETTES, fit, random, mutate, drawPuff, drawBurst, drawTrail } = CORE;
let seed = 1; const rng = () => { seed = (seed * 16807) % 2147483647; return seed / 2147483647; };
// Sayı olmayan bir koordinatı yakalayan sahte tuval; çizim sayısını da tutar.
function fake() { const log = []; return { log, g: new Proxy({}, { get: (_, k) => (...a) => { for (const v of a) if (typeof v === 'number') assert.ok(Number.isFinite(v), `${String(k)}(${a})`); if (k === 'arc') assert.ok(a[2] >= 0, 'negatif yarıçap'); log.push(String(k) + a.join()); }, set: (_, k, v) => { if (typeof v === 'number') assert.ok(Number.isFinite(v), `${String(k)}=${v}`); return true; } }) }; }
const line = (L = 8) => Array.from({ length: 37 }, (_, i) => ({ x: L * i / 36, y: 1, age: 1 - i / 36, d: L * i / 36, v: 1 }));
const extremes = (style) => [0, 1].map((k) => fit({ style, ...Object.fromEntries(Object.entries(LIMITS).map(([n, l]) => [n, l[k]])) }));

test('her stil her şekli uç ayarlarda da geçerli çizer', () => {
  for (const s of STYLES) for (const p of [...extremes(s.id), ...Array.from({ length: 12 }, () => random(s.id, 'iz', rng))]) for (const f of [drawPuff, drawBurst]) { let n = 0; for (let q = 0; q < 1; q += 0.05) { const c = fake(); f(c.g, q, p); n += c.log.length; } assert.ok(n > 0, s.id); }
  for (const s of STYLES) for (const p of [...extremes(s.id), random(s.id, 'iz', rng)]) { const c = fake(); drawTrail(c.g, line(), p, 0.6); assert.ok(c.log.length > 0, s.id); }
});
test('aynı ayar aynı çizimi verir, bitince hiçbir şey çizmez', () => {
  for (const s of STYLES) { const p = random(s.id, 'toz', rng), a = fake(), b = fake(); drawPuff(a.g, 0.4, p); drawPuff(b.g, 0.4, p); assert.deepEqual(a.log, b.log); const e = fake(); drawPuff(e.g, 1, p); drawBurst(e.g, 1, p); assert.equal(e.log.length, 0); }
});
test('seçenekler sınırların içinde kalır, benzerler stili korur', () => {
  for (let i = 0; i < 400; i++) { const p = random(STYLES[i % 8].id, 'iz', rng), m = mutate(p, 'iz', rng); assert.equal(m.style, p.style); for (const k in LIMITS) for (const o of [p, m]) assert.ok(o[k] >= LIMITS[k][0] && o[k] <= LIMITS[k][1], k); assert.ok(PALETTES[m.pal]); }
});
test('bozuk kayıt düzelir', () => { const p = fit({ style: 'yok', size: 99, pal: -1 }); assert.equal(p.style, 'kagit'); assert.equal(p.size, LIMITS.size[1]); assert.ok(PALETTES[p.pal]); });
test('her efektin hareketinde gerçekten bir anı ya da izi var', () => {
  for (const e of EFFECTS) { const m = MOVES[e.move]; assert.ok(m, e.id); if (e.kind === 'iz') { const [a, b] = m.spans[e.id]; assert.ok(MOVE.sample(m, e, (a + b) / 2, e.life).length > 2, e.id); } else assert.ok(m.events.some((v) => v.fx === e.id), e.id); }
  for (const m of Object.values(MOVES)) for (const v of m.events) assert.ok(EFFECTS.some((e) => e.id === v.fx), v.fx);
});
test('hızlar oyundaki değerler', () => {
  const s = readFileSync(new URL('../../../Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset', import.meta.url), 'utf8'), v = (k) => +s.match(new RegExp(`\\b${k}: ([\\d.]+)`))[1], sp = (m, t) => (MOVE.at(m, t + 0.05).x - MOVE.at(m, t).x) / 0.05;
  assert.ok(Math.abs(sp(MOVES.kosu, 1) - v('MaxRun')) < 0.1); assert.ok(Math.abs(sp(MOVES.dash, 0.72) - v('DashDistance') / v('DashDuration')) < 0.5); assert.ok(Math.abs(sp(MOVES.sapan, 0.65) - v('SlingDashSpeed')) < 0.5);
});
test('su halkası: menzil halkası sabit, halkalar sıralı, dalga sonunda iz kalmaz', () => {
  const { rings, WAVES } = CORE, rest = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
  for (const p of [...WAVES.map((w) => fit(w.p)), ...extremes('kagit'), fit({ size: 1.8, count: 3, spread: 0.4, hard: 1 })]) for (const dir of [1, -1]) {
    assert.deepEqual(rings([[0, p, dir]]), rest); assert.deepEqual(rings([[1, p, dir]]), rest);
    let most = 0, prev = rest; for (let q = 0; q <= 1.0001; q += 1 / 240) { const R = rings([[q, p, dir]]); assert.equal(R[9], 10); for (let i = 1; i < 10; i++) assert.ok(R[i] > R[i - 1], 'halkalar kesişti'); R.forEach((r, i) => { most = Math.max(most, Math.abs(r - rest[i])); assert.ok(Math.abs(r - prev[i]) < 0.35, `sıçrama ${q} ${i}`); }); prev = R; }
    assert.ok(most > 0.1, 'dalga görünmüyor');
  }
});
test('nesne fikirleri uç ayarlarda geçerli çizer, bitince nesne bugünkü hâline döner', () => {
  const see = (m, t, p) => { const c = fake(); NESNE.draw(c.g, m, t, MOVE.at(m, t), p, {}); return c.log; };
  for (const e of EFFECTS.filter((f) => f.kind === 'fikir')) { const m = MOVES[e.move], n = NESNE.IDEAS[e.id].length; assert.equal(n, 3);
    for (let i = 0; i < n; i++) for (const p of extremes('kagit').map((x) => fit({ ...x, pal: i }))) { for (let t = 0; t <= m.T; t += 1 / 60) see(m, t, p); const seen = new Set(); for (let t = 0; t <= m.T; t += 1 / 60) seen.add(see(m, t, p).join()); assert.ok(seen.size > 5, e.id + i); }
    if (e.id === 'kir') for (let i = 0; i < 3; i++) assert.ok(!see(m, 1.85, fit({ pal: i })).some((l) => /^(fillRect|stroke)/.test(l)), 'blok izi kaldı');
  }
});
