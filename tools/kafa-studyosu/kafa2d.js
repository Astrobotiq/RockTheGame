// 2D önizleme çizimi. Onaylanan mockup'tan alındı: docs/ui-research/kafa-dongu/index.html
window.Kafa2D = (() => {
'use strict';
const W = 1080, H = 1920, TAU = Math.PI * 2, N = 72;
const S = { mat: 'jole', face: 'canli', crown: true, bg: 'kobalt', soft: 1 };
const BG = { kobalt: ['#3458e6', '#1c36a6'], krem: ['#fff8e6', '#eedfc0'], sari: ['#ffe14d', '#f5b91c'] };
const clamp = (x, a = 0, b = 1) => Math.min(b, Math.max(a, x)), lerp = (a, b, t) => a + (b - a) * t;
const smooth = (x) => { x = clamp(x); return x * x * (3 - 2 * x); };

/* ---------- Kafa: dünya açısına göre yarıçap tablosu + yerel yüz noktaları ---------- */
const superTab = (hw, hh, n) => Float32Array.from({ length: N }, (_, i) => {
  const a = i / N * TAU; return Math.pow(Math.pow(Math.abs(Math.cos(a)) / hw, n) + Math.pow(Math.abs(Math.sin(a)) / hh, n), -1 / n);
});
const samp = (tab, a) => { let f = (a / TAU % 1 + 1) % 1 * N; const i = Math.floor(f) % N; f -= Math.floor(f); return lerp(tab[i], tab[(i + 1) % N], f); };
const P = (h, x, y) => { const r = Math.hypot(x, y), a = Math.atan2(y, x) + h.rot, R = samp(h.tab, a) * r; return [h.cx + Math.cos(a) * R, h.cy + Math.sin(a) * R]; };

function outline(g, h) {
  g.beginPath();
  const q = (i) => { const a = i / N * TAU, r = h.tab[(i + N) % N]; return [h.cx + Math.cos(a) * r, h.cy + Math.sin(a) * r]; };
  let p = q(0), l = q(N - 1); g.moveTo((p[0] + l[0]) / 2, (p[1] + l[1]) / 2);
  for (let i = 0; i < N; i++) { p = q(i); const n = q(i + 1 === N ? 0 : i + 1); g.quadraticCurveTo(p[0], p[1], (p[0] + n[0]) / 2, (p[1] + n[1]) / 2); }
  g.closePath();
}
function radial(g, x, y, r, stops) { const G = g.createRadialGradient(x, y, 0, x, y, r); for (const [o, c] of stops) G.addColorStop(o, c); return G; }

const CROWN = [[-44, 14], [-70, -58], [-26, -24], [-6, -46], [12, -26], [36, -86], [46, 14]]; // rig.js CROWN_PTS
function drawCrown(g, h) {
  const [ax, ay] = P(h, 0, -0.8), k = h.s * 1.15 / 72;
  g.save(); g.translate(ax, ay); g.rotate(h.rot + (h.crownTilt || 0)); g.scale(k * h.asp, k / h.asp * (h.crownH ?? 1));
  g.lineJoin = 'round'; g.lineWidth = 12;
  const path = () => { g.beginPath(); CROWN.forEach((p, i) => i ? g.lineTo(...p) : g.moveTo(...p)); g.closePath(); };
  g.save(); g.translate(7, 5); path(); g.fillStyle = g.strokeStyle = '#d98a10'; g.fill(); g.stroke(); g.restore();
  const G = g.createLinearGradient(-60, -70, 50, 20); G.addColorStop(0, '#fffbb0'); G.addColorStop(.4, '#fff157'); G.addColorStop(1, '#ffc21f');
  path(); g.fillStyle = g.strokeStyle = G; g.fill(); g.stroke();
  if (S.mat !== 'hamur') { g.beginPath(); g.moveTo(-60, -48); g.lineTo(-44, 0); g.strokeStyle = 'rgba(255,255,255,.85)'; g.lineWidth = 6; g.lineCap = 'round'; g.stroke(); }
  g.restore();
}

function drawBody(g, h) {
  let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
  for (let i = 0; i < N; i++) { const a = i / N * TAU, x = Math.cos(a) * h.tab[i], y = Math.sin(a) * h.tab[i]; x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  g.save(); outline(g, h); g.clip();
  g.translate(h.cx + (x0 + x1) / 2, h.cy + (y0 + y1) / 2); g.scale((x1 - x0) / 2, (y1 - y0) / 2);
  const fill = (f) => { g.fillStyle = f; g.fillRect(-1.6, -1.6, 3.2, 3.2); };
  const M = S.mat;
  if (M === 'hamur') {
    fill(radial(g, -.35, -.45, 1.95, [[0, '#ff8fe9'], [.35, '#ff62e0'], [.65, '#ea3fc6'], [1, '#9c1f8e']]));
    fill(radial(g, -.42, -.55, .75, [[0, 'rgba(255,235,250,.5)'], [1, 'rgba(255,235,250,0)']]));
    fill(radial(g, .35, 1.05, .7, [[0, 'rgba(255,150,120,.35)'], [1, 'rgba(255,150,120,0)']]));
  } else if (M === 'jole') {
    fill(radial(g, -.3, -.4, 1.9, [[0, '#ff7be8'], [.45, '#f02ccb'], [1, '#8a0f86']]));
    fill(radial(g, .4, .62, .95, [[0, 'rgba(255,190,240,.95)'], [.5, 'rgba(255,120,225,.45)'], [1, 'rgba(255,90,220,0)']]));
    g.globalAlpha = 1 - smooth(((h.n || 2) - 2) / 2.5); fill(radial(g, 0, 0, 1.12, [[.8, 'rgba(255,200,245,0)'], [.97, 'rgba(255,215,248,.6)'], [1, 'rgba(255,215,248,.3)']])); g.globalAlpha = 1;
  } else {
    fill(radial(g, -.35, -.45, 1.9, [[0, '#ff74e6'], [.45, '#ff45da'], [.72, '#d01fae'], [1, '#6f0c70']]));
    g.globalAlpha = 1 - smooth(((h.n || 2) - 2) / 2.5); fill(radial(g, 0, 0, 1.1, [[.86, 'rgba(120,170,255,0)'], [1, 'rgba(150,190,255,.75)']])); g.globalAlpha = 1;
  }
  if (M !== 'hamur') {
    g.fillStyle = M === 'vinil' ? 'rgba(255,255,255,.95)' : 'rgba(255,255,255,.85)';
    g.save(); g.translate(-.5, -.62); g.rotate(-.62); g.beginPath(); g.ellipse(0, 0, M === 'vinil' ? .27 : .2, M === 'vinil' ? .1 : .075, 0, 0, TAU); g.fill(); g.restore();
    g.beginPath(); g.ellipse(-.76, -.3, .05, .06, 0, 0, TAU); g.fill();
  }
  // Cama basan düz bölge (C)
  if (h.glass > 0) { const a = h.glass; fill(radial(g, 0, .02, 1, [[0, `rgba(255,190,240,${.42 * a})`], [.8, `rgba(255,170,236,${.36 * a})`], [.87, `rgba(255,235,250,${.5 * a})`], [.9, 'rgba(255,170,236,0)']])); }
  g.restore();
}

const eyeGeo = (h, side) => {
  const t = h.turn || 0, [x, y] = P(h, (side ? .86 : .055) - .46 * t, -.05), e = h.s * .46;
  const k = Math.pow(h.asp, .7), lk = h.look || [.5, 0], small = S.face === 'saskin' ? .72 : 1;
  const rx = e * k, ry = e / k;
  return { x, y, rx, ry, px: x + rx * (.1 + lk[0] * .32), py: y + ry * lk[1] * .35, pw: rx * .33 * small, ph: ry * .52 * small };
};
function drawEye(g, h, side) {
  const e = eyeGeo(h, side);
  g.save(); g.translate(e.x, e.y); g.rotate(h.rot);
  // yuva gölgesi
  g.save(); g.translate(e.rx * .1, e.ry * .13); g.scale(e.rx * 1.2, e.ry * 1.2); g.fillStyle = radial(g, 0, 0, 1, [[.72, 'rgba(110,8,96,.6)'], [1, 'rgba(110,8,96,0)']]); g.beginPath(); g.arc(0, 0, 1, 0, TAU); g.fill(); g.restore();
  g.beginPath(); g.ellipse(0, 0, e.rx, e.ry, 0, 0, TAU); g.clip();
  g.save(); g.scale(e.rx, e.ry); g.fillStyle = radial(g, -.3, -.35, 1.5, [[0, '#fff'], [.5, '#fbf6ff'], [.82, '#cbbaf0'], [1, '#8f78c8']]); g.fillRect(-1, -1, 2, 2); g.restore();
  const px = e.px - e.x, py = e.py - e.y;
  if (S.face === 'olu') {
    g.strokeStyle = '#140C1C'; g.lineCap = 'round'; g.lineWidth = e.rx * .2; const a = e.rx * .38, b = e.ry * .38, m = e.rx * .1;
    g.beginPath(); g.moveTo(m - a, -b); g.lineTo(m + a, b); g.moveTo(m + a, -b); g.lineTo(m - a, b); g.stroke();
    if (h.portal && !side) h.portal(g, m, 0, e.rx * .3, e.ry * .5);
  } else {
    g.fillStyle = '#140C1C'; g.beginPath(); g.ellipse(px, py, e.pw, e.ph, 0, 0, TAU); g.fill();
    if (h.portal && !side) h.portal(g, px, py, e.pw, e.ph);
    g.globalAlpha *= 1 - (h.dive || 0); g.fillStyle = '#fff'; g.beginPath(); g.ellipse(px - e.pw * .3, py - e.ph * .5, e.pw * .32, e.ph * .24, 0, 0, TAU); g.fill();
    if (S.mat !== 'hamur') { g.beginPath(); g.ellipse(-e.rx * .5, -e.ry * .55, e.rx * .13, e.ry * .1, -.6, 0, TAU); g.fill(); }
    g.globalAlpha = 1;
    const lid = Math.max(S.face === 'saskin' ? 0 : .12, h.lid || 0);
    if (lid > 0 && !h.dive) { const y = -e.ry + 2 * e.ry * lid;
      const G = g.createLinearGradient(0, -e.ry, 0, y); G.addColorStop(0, '#ff7fe6'); G.addColorStop(1, '#e53cc3');
      g.fillStyle = 'rgba(70,30,110,.28)'; g.fillRect(-e.rx, -e.ry, 2 * e.rx, y + e.ry * 1.12); g.fillStyle = G; g.fillRect(-e.rx, -e.ry, 2 * e.rx, y + e.ry);
      if (lid > .6) { g.strokeStyle = '#5a0a4c'; g.lineWidth = e.rx * .1; g.lineCap = 'round'; g.beginPath(); g.moveTo(-e.rx * .7, e.ry * .3); g.quadraticCurveTo(0, e.ry * .75, e.rx * .7, e.ry * .3); g.stroke(); } }
  }
  g.restore();
}
function drawMouth(g, h) {
  const [x, y] = P(h, .4 - .46 * (h.turn || 0), .68), k = h.s / 72, oh = S.face === 'saskin' || (h.ouch || 0) > .25;
  g.save(); g.translate(x, y); g.rotate(h.rot); g.scale(k * h.asp, k / h.asp); g.lineCap = 'round'; g.strokeStyle = '#5a0a4c'; g.lineWidth = 5;
  if (S.face === 'olu') {
    g.fillStyle = '#ff7d8f'; g.beginPath(); g.roundRect(2, 0, 12, 17, [0, 0, 6, 6]); g.fill();
    g.beginPath(); g.moveTo(-17, 0); g.lineTo(17, 0); g.stroke();
  } else if (oh) {
    const o = .8 + .5 * clamp(h.ouch || 0);
    g.fillStyle = '#4a0b26'; g.beginPath(); g.ellipse(0, 1, 8 * o, 10 * o, 0, 0, TAU); g.fill(); g.fillStyle = '#ff5c7c'; g.beginPath(); g.ellipse(0, 6 * o, 5 * o, 3.6 * o, 0, 0, TAU); g.fill();
  } else { g.beginPath(); g.moveTo(-14, -4); g.quadraticCurveTo(0, 10, 14, -4); g.stroke(); }
  g.restore();
}
function drawHead(g, h, parts = 'cb') {
  if (h.s < 1) return;
  if (S.crown && parts.includes('c')) drawCrown(g, h);
  if (parts.includes('b')) { drawBody(g, h); drawMouth(g, h); drawEye(g, h, 1); drawEye(g, h, 0); }
}
const mk = (cx, cy, hw, hh, n, o = {}) => ({ cx, cy, n, tab: superTab(hw, hh, n), s: Math.sqrt(hw * hh), asp: Math.pow(hw / hh, .5), rot: 0, ...o });

function drawBg(g) { const b = BG[S.bg]; g.fillStyle = radial(g, W / 2, H * .38, 1500, [[0, b[0]], [1, b[1]]]); g.fillRect(-W * 9, -H * 9, W * 19, H * 19); }
function floorShadow(g, x, w, a) { g.save(); g.translate(x, H - 6); g.scale(w, 46); g.fillStyle = radial(g, 0, 0, 1, [[0, `rgba(12,8,40,${a})`], [1, 'rgba(12,8,40,0)']]); g.beginPath(); g.arc(0, 0, 1, 0, TAU); g.fill(); g.restore(); }
/** Bir kareyi çizer. sim: KafaSim.simulate sonucu, set: { mat, face, crown, bg, soft }. */
function draw(g, sim, f, set) {
  Object.assign(S, set); const face = S.face, FPS = sim.fps, FACES = ['canli', 'saskin', 'olu'];
  drawBg(g);
  const fr = sim.frames[f], open = f > sim.open, hs = [];
  for (const o of fr) {
    if (o.y - o.r > H + 200) continue;
    const planes = [[1, 0, W - o.x], [-1, 0, o.x]]; if (!open) planes.push([0, 1, H - o.y]);
    for (const q of fr) { if (q === o) continue; const dx = q.x - o.x, dy = q.y - o.y, D = Math.hypot(dx, dy); if (D < (o.r + q.r) * 1.35 && D > 1) planes.push([dx / D, dy / D, (D * D + o.r * o.r - q.r * q.r) / (2 * D) - 1]); }
    const table = (R) => Float32Array.from({ length: N }, (_, i) => { const a = i / N * TAU, c = Math.cos(a), s = Math.sin(a); let r = R; for (const p of planes) { const k = c * p[0] + s * p[1]; if (k > .05) r = Math.min(r, p[2] / k); } return Math.max(r, o.r * .3); });
    let tab = table(o.r); const m = tab.reduce((a, b) => a + b) / N / o.r; tab = table(o.r * (1.02 + .5 * S.soft * smooth(o.near / 4.5)));
    for (let k = 0; k < 3; k++) tab = tab.map((v, i) => (tab[(i + N - 1) % N] + 2 * v + tab[(i + 1) % N]) / 4);
    const sp = Math.hypot(o.vx, o.vy), st = clamp((sp - 500) / 9000, 0, .2) * S.soft, va = Math.atan2(o.vy, o.vx);
    if (st) tab = tab.map((v, i) => v * (1 + st * Math.cos(2 * (i / N * TAU - va))));
    const T = f / FPS + o.bl * 3;
    hs.push({ face: face === 'karisik' ? FACES[o.id % 3] : face, cx: o.x, cy: o.y, tab, s: o.r * .98, asp: 1, rot: o.rot, turn: .85, look: [lerp(o.look[0], .2, o.fall), lerp(o.look[1], .8, o.fall)], lid: (T % 1.9) < .12 ? .95 : 0, ouch: o.ouch ? clamp(.3 + (1 - m) * 4 + o.fall * .3) : 0 });
  }
  for (const h of hs) drawHead(g, h, 'c');
  for (const h of hs) { S.face = h.face; drawHead(g, h, 'b'); }
}

return { draw };
})();
