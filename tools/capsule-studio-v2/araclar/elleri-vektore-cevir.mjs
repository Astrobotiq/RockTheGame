// kaynak/eller-chatgpt.webp → js/gloves.js. Kullanım:
//   ffmpeg -i kaynak/eller-chatgpt.webp -f rawvideo -pix_fmt rgb24 h.rgb
//   node araclar/elleri-vektore-cevir.mjs h.rgb <genişlik> <yükseklik>
// Dört düz renk ayrılır, sınırları alt piksel hassasiyetinde izlenir, Bézier eğrisine oturtulur.
import fs from 'node:fs';
const [, , file, w0, h0] = process.argv, W = +w0, H = +h0, px = fs.readFileSync(file);
const at = (x, y, c) => px[(y * W + x) * 3 + c];
const KINDS = ['open', 'fist', 'palm', 'point', 'thumb', 'wall'], UNIT = 0.225;

const green = new Float32Array(W * H), luma = new Float32Array(W * H), gch = new Float32Array(W * H);
for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
  const [r, g, b] = [0, 1, 2].map((c) => at(x, y, c)), i = y * W + x;
  green[i] = (g - Math.max(r, b)) / 255; luma[i] = (r * 0.3 + g * 0.59 + b * 0.11) / 255; gch[i] = g;
}
const blur = (src, n) => { let a = src; for (let k = 0; k < n; k++) for (const s of [1, W]) { const b = new Float32Array(a); for (let i = s; i < a.length - s; i++) b[i] = (a[i - s] + 2 * a[i] + a[i + s]) / 4; a = b; } return a; };

/** Bağlı bölgeler. */
function regions(mask) {
  const id = new Int32Array(W * H), out = []; let n = 0;
  for (let s = 0; s < id.length; s++) if (mask(s) && !id[s]) {
    n++; const st = [s], r = { n, px: [], x0: W, x1: 0, y0: H, y1: 0 }; id[s] = n;
    while (st.length) { const i = st.pop(), x = i % W, y = (i / W) | 0; r.px.push(i); r.x0 = Math.min(r.x0, x); r.x1 = Math.max(r.x1, x); r.y0 = Math.min(r.y0, y); r.y1 = Math.max(r.y1, y);
      for (const [j, ok] of [[i - 1, x > 0], [i + 1, x < W - 1], [i - W, y > 0], [i + W, y < H - 1]]) if (ok && mask(j) && !id[j]) { id[j] = n; st.push(j); } }
    out.push(r);
  }
  return { id, out };
}

/** f > 0.5 bölgesinin sınırları (marching squares, doğrusal ara değer). */
function contours(f, b) {
  const seg = new Map(), key = (p) => p[2], T = 0.5; // nokta kimliği ızgara kenarıdır: çakışan koordinatlar zinciri koparmaz
  const v = (x, y) => (x <= b.x0 - 3 || y <= b.y0 - 3 || x >= b.x1 + 3 || y >= b.y1 + 3 ? 0 : f[y * W + x]);
  for (let y = b.y0 - 3; y < b.y1 + 3; y++) for (let x = b.x0 - 3; x < b.x1 + 3; x++) {
    const a = v(x, y), c = v(x + 1, y), d = v(x + 1, y + 1), e = v(x, y + 1), k = (a > T) | ((c > T) << 1) | ((d > T) << 2) | ((e > T) << 3);
    if (!k || k === 15) continue;
    const t = (p, q) => (T - p) / (q - p), id = (X, Y, v) => (Y * W + X) * 2 + v, N = [x + t(a, c), y, id(x, y, 0)], E = [x + 1, y + t(c, d), id(x + 1, y, 1)], S = [x + t(e, d), y + 1, id(x, y + 1, 0)], O = [x, y + t(a, e), id(x, y, 1)];
    for (const [p, q] of { 1: [[O, N]], 2: [[N, E]], 3: [[O, E]], 4: [[E, S]], 5: [[O, N], [E, S]], 6: [[N, S]], 7: [[O, S]], 8: [[S, O]], 9: [[S, N]], 10: [[N, E], [S, O]], 11: [[S, E]], 12: [[E, O]], 13: [[E, N]], 14: [[N, O]] }[k]) seg.set(key(p), [p, q]);
  }
  const out = [];
  while (seg.size) { const s = seg.keys().next().value; let k = s; const pts = []; while (seg.has(k)) { const [p, q] = seg.get(k); seg.delete(k); pts.push([p[0], p[1]]); k = key(q); } if (k !== s) throw Error('açık sınır'); if (pts.length > 8) out.push(pts); }
  return out;
}
const area = (p) => p.reduce((s, a, i) => { const b = p[(i + 1) % p.length]; return s + a[0] * b[1] - b[0] * a[1]; }, 0) / 2;

// ---- Bézier oturtma (Schneider) ----
const sub = (a, b) => [a[0] - b[0], a[1] - b[1]], add = (a, b) => [a[0] + b[0], a[1] + b[1]], mul = (a, k) => [a[0] * k, a[1] * k], dot = (a, b) => a[0] * b[0] + a[1] * b[1], len = (a) => Math.hypot(...a), unit = (a) => mul(a, 1 / (len(a) || 1));
const bez = (c, t) => { const u = 1 - t; return add(add(mul(c[0], u * u * u), mul(c[1], 3 * u * u * t)), add(mul(c[2], 3 * u * t * t), mul(c[3], t * t * t))); };
function fit(p, t1, t2, err) {
  const n = p.length, d = len(sub(p[n - 1], p[0]));
  if (n < 3) return [[p[0], add(p[0], mul(t1, d / 3)), add(p[n - 1], mul(t2, d / 3)), p[n - 1]]];
  let u = [0]; for (let i = 1; i < n; i++) u.push(u[i - 1] + len(sub(p[i], p[i - 1]))); const arc = u[n - 1]; u = u.map((v) => v / arc);
  let c, worst, wi;
  for (let it = 0; it < 5; it++) {
    let a = 0, b = 0, e = 0, x = 0, y = 0;
    for (let i = 0; i < n; i++) { const t = u[i], s = 1 - t, A = mul(t1, 3 * s * s * t), B = mul(t2, 3 * s * t * t), q = sub(p[i], add(mul(p[0], s * s * s + 3 * s * s * t), mul(p[n - 1], t * t * t + 3 * s * t * t))); a += dot(A, A); b += dot(A, B); e += dot(B, B); x += dot(A, q); y += dot(B, q); }
    const D = a * e - b * b; let l = Math.abs(D) > 1e-9 ? (x * e - y * b) / D : 0, r = Math.abs(D) > 1e-9 ? (a * y - b * x) / D : 0;
    if (l < d * 1e-3 || r < d * 1e-3 || l > arc * 0.75 || r > arc * 0.75) l = r = d / 3; // uzun tutamaç eğriyi halkaya çevirir
    c = [p[0], add(p[0], mul(t1, l)), add(p[n - 1], mul(t2, r)), p[n - 1]];
    worst = 0; wi = n >> 1; for (let i = 1; i < n - 1; i++) { const q = len(sub(bez(c, u[i]), p[i])); if (q > worst) { worst = q; wi = i; } }
    if (worst < err) return [c];
    u = u.map((t, i) => { const s = 1 - t, q = sub(bez(c, t), p[i]), d1 = add(add(mul(sub(c[1], c[0]), 3 * s * s), mul(sub(c[2], c[1]), 6 * s * t)), mul(sub(c[3], c[2]), 3 * t * t)), m = dot(d1, d1); return m ? Math.max(0, Math.min(1, t - dot(q, d1) / m)) : t; });
  }
  const m = unit(sub(p[Math.max(0, wi - 3)], p[Math.min(n - 1, wi + 3)]));
  return [...fit(p.slice(0, wi + 1), t1, m, err), ...fit(p.slice(wi), mul(m, -1), t2, err)];
}
function toPath(p, T, err) {
  const n = p.length, P = (i) => p[(i + n * 4) % n], R = 5;
  const turn = p.map((_, i) => { const a = unit(sub(P(i), P(i - R))), b = unit(sub(P(i + R), P(i))); return Math.acos(Math.max(-1, Math.min(1, dot(a, b)))); });
  let cs = []; for (let i = 0; i < n; i++) if (turn[i] > 1.05 && turn[i] >= Math.max(...Array.from({ length: 13 }, (_, j) => turn[(i + j - 6 + n) % n]))) if (!cs.length || i - cs[cs.length - 1] > 5) cs.push(i);
  const smooth = !cs.length; if (smooth) cs = [0];
  let d = '';
  cs.forEach((s, k) => {
    const e = k + 1 < cs.length ? cs[k + 1] : cs[0] + n, q = []; for (let i = s; i <= e; i++) q.push(P(i));
    const g = Math.min(3, q.length - 1), m = unit(sub(P(3), P(-3)));
    const cv = fit(q, smooth ? m : unit(sub(q[g], q[0])), smooth ? mul(m, -1) : unit(sub(q[q.length - 1 - g], q[q.length - 1])), err);
    if (!d) d = 'M' + T(cv[0][0]); for (const c of cv) d += 'C' + T(c[1]) + ' ' + T(c[2]) + ' ' + T(c[3]);
  });
  return d + 'Z';
}

// ---- Eller ----
const G = blur(green, 1), Y = blur(luma, 1), hands = regions((i) => G[i] < 0.5).out.filter((r) => r.px.length > 5000);
if (hands.length !== 12) throw Error('12 el bekleniyordu, bulunan: ' + hands.length);
hands.sort((a, b) => a.y0 + a.y1 - b.y0 - b.y1); const rows = [0, 3, 6, 9].flatMap((i) => hands.slice(i, i + 3).sort((a, b) => a.x0 - b.x0));
const out = { back: {}, palm: {} };
rows.forEach((h, k) => {
  const mine = new Uint8Array(W * H); for (const i of h.px) mine[i] = 1;
  const F = (fn) => { const f = new Float32Array(W * H); for (let y = h.y0 - 3; y <= h.y1 + 3; y++) for (let x = h.x0 - 3; x <= h.x1 + 3; x++) { const i = y * W + x; if (i >= 0 && x >= 0 && x < W && i < f.length) f[i] = fn(i); } return f; };
  // Yeşilin parlaklığı 0.59: mürekkep eşiğinin (0.5) aydınlık yanında kalır, maske gerekmez.
  const ink = contours(F((i) => 1 - Y[i]), h).filter((c) => Math.abs(area(c)) > 14);
  const outer = ink.reduce((m, c) => (Math.abs(area(c)) > Math.abs(area(m)) ? c : m));
  const sil = contours(F((i) => 1 - G[i]), h).reduce((m, c, _, a) => (!m || Math.abs(area(c)) > Math.abs(area(m)) ? c : m), null);
  // Lila: mürekkepten uzak piksellerde ölçülür, etiket mürekkebin altına doğru büyütülür.
  let lab = new Int8Array(W * H), q = [];
  for (const i of h.px) { let near = false; for (let dy = -3; dy <= 3 && !near; dy++) for (let dx = -3; dx <= 3; dx++) if (luma[i + dy * W + dx] < 0.72) { near = true; break; } if (!near && luma[i] > 0.75) { lab[i] = gch[i] < 233 ? 2 : 1; q.push(i); } }
  for (let r = 0; r < 9; r++) { const n = []; for (const i of q) for (const j of [i - 1, i + 1, i - W, i + W]) if (mine[j] && !lab[j]) { lab[j] = lab[i]; n.push(j); } q = n; }
  const L = blur(F((i) => (lab[i] === 2 ? 1 : 0)), 3), lil = contours(L, h).filter((c) => Math.abs(area(c)) > 60);
  // Manşet: en soldaki aydınlık bölge. Merkezi her elde aynı noktaya oturur, el değişince zıplamaz.
  const inner = regions((i) => mine[i] && luma[i] > 0.6 && i % W >= h.x0).out.filter((r) => r.px.length > 900);
  const cuff = inner.filter((r) => r.px.every((i) => true) && r.x1 - r.x0 < 110 && r.y1 - r.y0 > 90).sort((a, b) => a.x0 - b.x0)[0];
  if (!cuff) throw Error('manşet yok: ' + k);
  const cx = (cuff.x0 + cuff.x1) / 2, cy = (cuff.y0 + cuff.y1) / 2;
  const T = (p) => p.map((v, a) => { const r = Math.round((v - (a ? cy : cx)) * UNIT * 100) / 100 + (a ? 0 : -20); return String(Math.round(r * 100) / 100); }).join(' ');
  out[k < 6 ? 'back' : 'palm'][KINDS[k % 6]] = { sil: toPath(sil, T, 0.6), fill: toPath(outer, T, 0.5), lilac: lil.map((c) => toPath(c, T, 0.7)).join(''), ink: ink.map((c) => toPath(c, T, 0.45)).join('') };
  console.log(k < 6 ? 'sırt' : 'avuç', KINDS[k % 6], 'w', h.x1 - h.x0, 'h', h.y1 - h.y0, 'manşet', cx | 0, cy | 0, 'kontur', ink.length, 'lila', lil.length);
});
fs.writeFileSync('js/gloves.js', '// Üretilmiş dosya: araclar/elleri-vektore-cevir.mjs. Elle düzenleme.\n// sil: sticker silüeti, fill: elin dolgusu, lilac: gölge, ink: kontur ve çizgiler (evenodd).\nexport const GLOVE_ART = ' + JSON.stringify(out).replace(/"(back|palm|open|fist|point|thumb|wall)":\{/g, "\n$&") + ';\n');
