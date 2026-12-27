// Oda verisini (docs/oda-verisi/README.md) tuvale çizer. Koordinat: oda birimi, sol alt (0,0), y yukarı.
// Renkler ve biçimler .claude/skills/seviye-tasarimi/scripts/plan_html.py ile aynı.
'use strict';
const RENK = { solid: '#aa6e4a', acid: '#22b822', spike: '#4a4654', node: '#ff5a1f', spiral: '#2343c8', key: '#ffb000', door: '#5a2d0c', star: '#e6007a', one: '#7d5fc4', pad: '#e6007a', cp: '#00a0dc', haz: '#22b822', gok: '#aad8ee', ink: '#15121a' };

function haritaCiz(c, d, rota = true) {
  const I = RENK.ink;
  const rc = (r, f, s, w = .13) => { if (f) { c.fillStyle = f; c.fillRect(r[0], r[1], r[2], r[3]); } if (s) { c.strokeStyle = s; c.lineWidth = w; c.strokeRect(r[0], r[1], r[2], r[3]); } };
  const po = (P, f, s) => { c.beginPath(); P.forEach((p, i) => (i ? c.lineTo(...p) : c.moveTo(...p))); c.closePath(); if (f) { c.fillStyle = f; c.fill(); } if (s) { c.strokeStyle = s; c.lineWidth = .13; c.stroke(); } };
  const da = (x, y, r, f, s, w = .13) => { c.beginPath(); c.arc(x, y, r, 0, 7); if (f) { c.fillStyle = f; c.fill(); } if (s) { c.strokeStyle = s; c.lineWidth = w; c.stroke(); } };
  const li = (P, s, w, dash) => { c.beginPath(); P.forEach((p, i) => (i ? c.lineTo(...p) : c.moveTo(...p))); c.strokeStyle = s; c.lineWidth = w; c.setLineDash(dash || []); c.stroke(); c.setLineDash([]); };
  const mr = (m, p = m.a) => [p[0] - m.w / 2, p[1] - m.h / 2, m.w, m.h];
  const yolu = m => { if (m.b && (m.b[0] !== m.a[0] || m.b[1] !== m.a[1])) { li([m.a, m.b], I, .18, [.45, .45]); if (m.w) { c.setLineDash([.3, .3]); rc(mr(m, m.b), null, I, .1); c.setLineDash([]); } } };
  const A = k => d[k] || [];
  c.lineCap = 'butt';
  for (const z of A('zones')) { c.globalAlpha = .28; rc(z, z[4] < 0 ? '#e2453c' : '#2343c8'); c.globalAlpha = 1; }
  for (const r of A('acid')) rc(r, RENK.acid);
  for (const p of A('shards')) { c.beginPath(); c.arc(p[0], p[1], .8, 0, 7); c.fillStyle = RENK.star; c.globalAlpha = .55; c.fill(); c.globalAlpha = 1; } // yıldız parçaları
  for (const r of A('death')) { // görünmez ölüm alanı; oda dibinin altındaysa uçurum gibi kararan boşluk
    if (r[1] + r[3] > 0) { c.globalAlpha = .35; rc(r, I); c.globalAlpha = 1; continue; }
    const g = c.createLinearGradient(0, 0, 0, 4); g.addColorStop(0, '#15121acc'); g.addColorStop(1, '#15121a00'); rc([r[0], 0, r[2], 4], g);
  }
  for (const r of A('solid')) rc(r, RENK.solid, RENK.solid, .06);
  for (const q of A('spikes')) {
    const n = Math.max(1, Math.round(q.len)), t = .6;
    for (let i = 0; i < n; i++) {
      const a = i * q.len / n, b = (i + 1) * q.len / n, m = (a + b) / 2, { x, y, f } = q;
      po('LR'.includes(f) ? [[x, y + a], [x, y + b], [x + (f === 'R' ? t : -t), y + m]] : [[x + a, y], [x + b, y], [x + m, y + (f === 'U' ? t : -t)]], RENK.spike);
    }
  }
  for (const r of A('oneway')) rc([r[0], r[1] - .4, r[2], .4], RENK.one);
  for (const b of A('brk')) for (let j = 0; j < b.n; j++) rc([b.x + j + .06, b.y - 1, .88, 1], '#e0a070', I);
  for (const r of A('swap')) { rc(r.a, '#ff5ab2'); c.setLineDash([.6, .4]); rc(r.b, null, '#4d8cff', .27); c.setLineDash([]); }
  for (const r of A('pads')) rc([r[0], r[1], r[2], .5], RENK.pad);
  for (const [a, b, k, l] of A('tpads')) po([[a, b], [a + k * l, b], [a, b + l]], RENK.pad);
  for (const [a, b, r] of A('cpads')) da(a, b, r, RENK.pad);
  for (const t of A('tdoors')) rc(t, t[4] ? '#2343c8' : '#e2453c');
  for (const q of A('wrap')) {
    li([q.a, q.b], q.pad ? RENK.pad : I, .18, [.3, .45]);
    for (let i = 0; i < q.n; i++) { const u = i / q.n; rc(mr(q, [q.a[0] + (q.b[0] - q.a[0]) * u, q.a[1] + (q.b[1] - q.a[1]) * u]), q.pad ? RENK.pad : RENK.one, I); }
    const L = Math.hypot(q.b[0] - q.a[0], q.b[1] - q.a[1]), tx = (q.b[0] - q.a[0]) / L, ty = (q.b[1] - q.a[1]) / L, [px, py] = q.b;
    po([[px, py], [px - tx - ty * .6, py - ty + tx * .6], [px - tx + ty * .6, py - ty - tx * .6]], I);
  }
  for (const m of [...A('mov'), ...A('trig')]) { yolu(m); rc(mr(m), RENK.one, I); }
  for (const m of A('haz')) {
    if (m.k === 'orb') { const a = (m.ang || 0) * Math.PI / 180; c.setLineDash([.4, .45]); da(...m.c, m.R, null, I); c.setLineDash([]); da(m.c[0] + m.R * Math.cos(a), m.c[1] + m.R * Math.sin(a), m.r, RENK.haz, I); }
    else { yolu(m); rc(mr(m), RENK.haz, I); }
  }
  const yazi = (t, x, y, boy, f, s) => { c.save(); c.translate(x, y); c.scale(1, -1); c.font = `800 ${boy}px system-ui`; c.textAlign = 'center'; c.textBaseline = 'middle'; if (s) { c.strokeStyle = s; c.lineWidth = .15; c.strokeText(t, 0, 0); } c.fillStyle = f; c.fillText(t, 0, 0); c.restore(); };
  for (const n of A('nodes')) {
    const p = nodeYeri(d, n);
    if (n.b) yolu(n);
    da(...p, .9, n.spin ? RENK.spiral : RENK.node, I, .18);
    if (n.spin || n.turn) yazi(n.spin ? (n.rev ? '⇄' : n.spin > 0 ? '↺' : '↻') : '⟳', p[0], p[1] + 1.9, 2, I);
  }
  if (d.door) rc(d.door, RENK.door);
  for (const [a, b] of A('keys')) po([[a - .8, b + .6], [a + .8, b + .6], [a, b - .9]], RENK.key, I);
  for (const [a, b] of A('jars')) da(a, b, .8, '#c026d3', I);
  if (d.star) yazi('★', ...d.star, 2.6, RENK.star, I);
  for (const [a, b] of [...(d.start ? [d.start] : []), ...A('cps')]) da(a, b + .7, .55, RENK.cp, I);
  if (d.exit) { c.setLineDash([.4, .3]); rc(d.exit, null, RENK.cp, .2); c.setLineDash([]); }
  const y = d.yol || d.yolY;
  if (rota && y && d.start) {
    c.globalAlpha = .75; li([[d.start[0], d.start[1] + .7], ...y], I, .22, [.27, .55]); c.globalAlpha = 1;
    y.forEach(([a, b], i) => { da(a, b, .7, '#fff', I, .1); yazi(String(i + 1), a, b, .9, I); });
  }
}

function nodeYeri(d, n) {
  if (Array.isArray(n)) return n;
  if (n.trig !== undefined) { const t = d.trig[n.trig]; return [t.a[0] + n.off[0], t.a[1] + n.off[1]]; }
  return n.p || n.a;
}

// Odadaki adlı parçalar ve kutuları: işaretin neye değdiğini söylemek için.
function parcalar(d) {
  const P = [], ek = (ad, x, y, w, h) => P.push({ ad, k: [x, y, x + w, y + h] }), A = k => d[k] || [];
  const mer = (ad, p, w, h = w) => ek(ad, p[0] - w / 2, p[1] - h / 2, w, h);
  A('solid').forEach((r, i) => ek(`solid[${i}]`, ...r)); A('acid').forEach((r, i) => ek(`acid[${i}]`, ...r)); A('death').forEach((r, i) => ek(`death[${i}]`, ...r)); A('zones').forEach((r, i) => ek(`zones[${i}]`, ...r.slice(0, 4)));
  A('spikes').forEach((q, i) => (q.f === 'R' || q.f === 'L' ? ek(`spikes[${i}]`, q.f === 'R' ? q.x : q.x - .6, q.y, .6, q.len) : ek(`spikes[${i}]`, q.x, q.f === 'U' ? q.y : q.y - .6, q.len, .6)));
  A('oneway').forEach((r, i) => ek(`oneway[${i}]`, r[0], r[1] - .4, r[2], .4)); A('brk').forEach((b, i) => ek(`brk[${i}]`, b.x, b.y - 1, b.n, 1));
  A('pads').forEach((r, i) => ek(`pads[${i}]`, r[0], r[1], r[2], .5)); A('cpads').forEach((r, i) => mer(`cpads[${i}]`, r, 2 * r[2]));
  A('tpads').forEach(([x, y, k, l], i) => ek(`tpads[${i}]`, k > 0 ? x : x - l, y, l, l)); A('tdoors').forEach((r, i) => ek(`tdoors[${i}]`, ...r.slice(0, 4)));
  A('swap').forEach((q, i) => { ek(`swap[${i}].a`, ...q.a); ek(`swap[${i}].b`, ...q.b); });
  for (const t of ['mov', 'trig', 'haz', 'wrap']) A(t).forEach((m, i) => {
    if (m.k === 'orb') return mer(`${t}[${i}] (yörünge)`, m.c, 2 * (m.R + m.r));
    const b = m.b || m.a; ek(`${t}[${i}] (yolu dahil)`, Math.min(m.a[0], b[0]) - m.w / 2, Math.min(m.a[1], b[1]) - m.h / 2, Math.abs(b[0] - m.a[0]) + m.w, Math.abs(b[1] - m.a[1]) + m.h);
  });
  A('nodes').forEach((n, i) => mer(`nodes[${i}]`, nodeYeri(d, n), 1.8)); A('keys').forEach((p, i) => mer(`keys[${i}]`, p, 1.6)); A('jars').forEach((p, i) => mer(`jars[${i}]`, p, 1.6));
  A('cps').forEach((p, i) => mer(`cps[${i}]`, [p[0], p[1] + .7], 1.2));
  if (d.start) mer('start', [d.start[0], d.start[1] + .7], 1.2);
  if (d.star) mer('star', d.star, 2); if (d.door) ek('door', ...d.door); if (d.exit) ek('exit', ...d.exit);
  return P;
}
if (typeof module !== 'undefined') module.exports = { haritaCiz, parcalar, nodeYeri };
