// Sanat akımlarının parçaları. drawArt(layer, W, H, ctx): merkez (0,0), boyut W×H piksel.
// "full" parçalar tuvali her boyutta doldurur; ctx = tuval ölçüsü ve odak noktası (cw, ch, cx, cy).
// Renkler layer.cols dizisinden gelir (sıra her parçada LIBRARY.colNames ile açıklanır).
import { r2 as n, smoothPath } from './geom.js';

const INK = '#140C1C';
const TAU = Math.PI * 2;

/** Aynı tohum her zaman aynı dizilimi verir: dışa aktarım ile tuval birebir aynı çıkar. */
export function rng(seed = 1) {
  let a = (seed * 2654435761) >>> 0;
  return () => {
    a = (a + 0x6D2B79F5) >>> 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const poly = (pts) => 'M' + pts.map((p) => n(p[0]) + ' ' + n(p[1])).join('L') + 'Z';
const open = (pts) => 'M' + pts.map((p) => n(p[0]) + ' ' + n(p[1])).join('L');
const dot = (x, y, r) => `M${n(x - r)} ${n(y)}a${n(r)} ${n(r)} 0 1 0 ${n(2 * r)} 0a${n(r)} ${n(r)} 0 1 0 ${n(-2 * r)} 0Z`;
const pol = (a, r) => [Math.cos(a) * r, Math.sin(a) * r];
const F = (d, fill, extra = '') => `<path d="${d}" fill="${fill}"${extra}/>`;
const S = (d, stroke, w, extra = '') => `<path d="${d}" fill="none" stroke="${stroke}" stroke-width="${n(w)}"${extra}/>`;
const inkLine = (w) => ` stroke="${INK}" stroke-width="${n(w)}" stroke-linejoin="round"`;
const clip = (id, d, body) => `<clipPath id="${id}"><path d="${d}"/></clipPath><g clip-path="url(#${id})">${body}</g>`;

/** Ben-Day noktaları: merkezden uzaklaştıkça ya da bir yöne doğru büyür. */
function dots(x0, y0, x1, y1, step, size) {
  let d = '';
  for (let j = 0, y = y0; y <= y1 + step; y += step * 0.866, j++)
    for (let x = x0 + (j % 2) * step / 2; x <= x1 + step; x += step) { const r = size(x, y) * step; if (r > step * 0.06) d += dot(x, y, r); }
  return d;
}

// ---------------- Tuvali dolduran zeminler ----------------
const FULL = {
  // Konstrüktivist düzlem: tuvali eğik bir çizgiyle ikiye böler, kahraman renkli yarıda kalır
  fPlane(l, b) {
    const wide = b.cw > b.ch, r = b.R * 2, e = b.u;
    const at = (off, w) => (wide ? poly([[off - r * .28, r], [off + r * .28, -r], [off + w + r * .28, -r], [off + w - r * .28, r]]) : poly([[-r, off + r * .2], [r, off - r * .2], [r, off + w - r * .2], [-r, off + w + r * .2]]));
    return F(at(-e * .62, r * 2), l.cols[0]) + F(at(-e * .74, e * .05), l.cols[1]);
  },
  // Wes Wilson: kahramanın çevresinde yayılan tek dalga
  fRipple(l, b) {
    const s = b.u * .2, k = l.disc ? 4 : Math.ceil(b.R / s) + 2; let o = '';
    for (let i = k; i >= 1; i--) {
      const p = Array.from({ length: 72 }, (_, j) => { const a = j / 72 * TAU, r = i * s * (1 + .13 * Math.sin(a * 5 + i * .55)); return [...pol(a, r), 1]; });
      o += F(smoothPath(p, true), l.cols[(i + (l.disc ? 1 : 0)) % l.cols.length]);
    }
    return o;
  },
  // Kahramanın çevresinde yoğun, başlığa doğru sönen noktalar
  fHalo(l, b) {
    const s = b.u / 19;
    return F(dots(b.x0, b.y0, b.x1, b.y1, s, (x, y) => Math.max(0, .47 - Math.hypot(x, y) / b.u * .4)), l.cols[0]);
  },
  // Mondrian 1930: tek büyük renk, iki küçük vurgu, gerisi beyaz
  fMondrian(l, b) {
    const R = rng(l.seed || 1), j = () => (l.seed > 1 ? (R() - .5) * .07 : 0), lw = b.u * .03, wide = b.cw > b.ch, mid = Math.abs(b.x0 + b.x1) < b.cw * .06 && wide;
    const A = (wide ? (mid ? .27 : .475) : .14) + j(), B = (wide ? (mid ? .75 : .945) : 1), C = (wide ? .12 : .3) + j(), D = (wide ? .87 : .93) + j() * .5;
    const r = (x, y, X, Y, c) => `<rect x="${n(b.x0 + x * b.cw)}" y="${n(b.y0 + y * b.ch)}" width="${n((X - x) * b.cw)}" height="${n((Y - y) * b.ch)}" fill="${c}"/>`;
    const h = (y, x, X) => `M${n(b.x0 + x * b.cw)} ${n(b.y0 + y * b.ch)}H${n(b.x0 + X * b.cw)}`, v = (x, y, Y) => `M${n(b.x0 + x * b.cw)} ${n(b.y0 + y * b.ch)}V${n(b.y0 + Y * b.ch)}`;
    return r(A, C, B, wide ? 1 : D, l.cols[0]) + (wide ? r(0, D, A * .3, 1, l.cols[1]) + r(B, D - .22, 1, 1, l.cols[2]) : r(0, D, A, 1, l.cols[1]) + r(.72, D, 1, 1, l.cols[2])) +
      S(h(C, wide ? A : 0, 1) + v(A, wide ? 0 : C, 1) + (wide ? h(D, 0, A) + v(A * .3, D, 1) + v(B, 0, 1) + h(D - .22, B, 1) : h(D, 0, 1) + v(.72, D, 1) + h(.62, 0, A)), INK, lw);
  },
  // Sottsass "Bacterio": zeminle aynı tonda küçük kıvrımlar
  fBacteria(l, b) {
    const R = rng(l.seed || 1), s = b.u * .085; let d = '';
    for (let y = b.y0, q = 0; y < b.y1 + s; y += s, q++) for (let x = b.x0 + (q % 2) * s / 2; x < b.x1 + s; x += s) {
      const near = Math.hypot(x, y) / b.u; if (l.disc && near + R() * .22 > 1) { R(); R(); R(); R(); R(); continue; }
      const a = R() * TAU, z = s * (.2 + R() * .12), c = Math.cos(a) * z, e = Math.sin(a) * z, m = R() > .5 ? 1 : -1, X = x + (R() - .5) * s * .3, Y = y + (R() - .5) * s * .3;
      d += `M${n(X - c)} ${n(Y - e)}Q${n(X - c * .4 - e * m)} ${n(Y - e * .4 + c * m)} ${n(X)} ${n(Y)}T${n(X + c)} ${n(Y + e)}`;
    }
    return S(d, l.cols[0], s * .15, ' stroke-linecap="round"');
  },
  // Beton kütleler: üç gri ve tek yönden gelen sert ışık, doku yok
  fMonument(l, b) {
    const [wall, lit, shade, dark] = l.cols, wide = b.cw > b.ch, e = b.u; let o = `<rect x="${n(b.x0)}" y="${n(b.y0)}" width="${n(b.cw)}" height="${n(b.ch)}" fill="${wall}"/>`;
    const R = rng(l.seed || 1), slab = (x, w, top) => { const y = -e * top, H = b.y1 - y + 2; o += F(poly([[x + w, y], [x + w + e * .16, y + e * .1], [x + w + e * .16, y + H], [x + w, y + H]]), dark) + `<rect x="${n(x)}" y="${n(y)}" width="${n(w)}" height="${n(H)}" fill="${lit}"/>` + F(poly([[x, y + e * .16], [x + w, y + e * .16 + w * .7], [x + w, y + H], [x, y + H]]), shade); };
    const m = l.seed > 1 ? (R() - .5) * .3 : 0;
    [[-.62, .26, .1 - m], [-.28, .62, .62], [.44, .34, .4 + m], [.86, .5, .12 - m], ...(b.x1 > e * 1.4 ? [[1.44, .4, .34]] : [])].filter((q) => wide || Math.abs(q[0]) < .9).forEach(([x, w, t]) => slab(x * e, w * e, t));
    return o;
  },
  // Işınlar: konstrüktivist afiş / pop patlaması
  fBurst(l, b) {
    const k = 13, R = b.R; let d = '';
    for (let i = 0; i < k; i++) { const a = (i / k) * TAU - 0.12; d += poly([[0, 0], pol(a, R), pol(a + TAU / k / 2, R)]); }
    return F(d, l.cols[0]);
  },
  // Dalgalı ışınlar: 1966 San Francisco konser afişi
  fPsy(l, b) {
    const k = 12, cs = l.cols, R = b.R, amp = 0.2; let o = '';
    const edge = (a) => Array.from({ length: 25 }, (_, i) => { const r = (i / 24) * R; return pol(a + Math.sin((i / 24) * TAU * R / b.ch * 0.85) * amp * Math.min(1, i / 5), r); });
    for (let i = 0; i < k; i++) o += F(poly([...edge(i / k * TAU), ...edge((i + 1.04) / k * TAU).reverse()]), cs[i % cs.length]);
    return o;
  },
  fDots(l, b) {
    const s = b.ch / (b.cw > b.ch ? 21 : 34), D = Math.hypot(b.cw, b.ch) * 0.62;
    return F(dots(b.x0, b.y0, b.x1, b.y1, s, (x, y) => Math.min(0.46, 0.05 + 0.5 * Math.hypot(x, y) / D)), l.cols[0]);
  },
  fStripes(l, b) {
    const w = b.u * 0.09; let d = '';
    for (let x = -b.R; x < b.R; x += w * 2) d += poly([[x, -b.R], [x + w, -b.R], [x + w, b.R], [x, b.R]]);
    return `<g transform="rotate(34)">${F(d, l.cols[0])}</g>`;
  },
  // Vasarely: odakta şişen dama
  fCheck(l, b) {
    const s = b.u / 11, Rb = b.u * (l.disc ? 0.7 : 0.62);
    const warp = (x, y) => { const r = Math.hypot(x, y) / Rb; if (r >= 1 || r === 0) return [x, y]; const k = Math.sin(r * Math.PI / 2) / r; return [x * k, y * k]; };
    let d = '';
    for (let j = Math.floor(b.y0 / s) - 1; j * s < b.y1; j++) for (let i = Math.floor(b.x0 / s) - 1; i * s < b.x1; i++) {
      if ((i + j) & 1) continue;
      const P = [[0, 0], [.5, 0], [1, 0], [1, .5], [1, 1], [.5, 1], [0, 1], [0, .5]].map(([u, v]) => warp((i + u) * s, (j + v) * s));
      d += poly(P);
    }
    if (!l.disc) return F(d, l.cols[0]);
    return clip('c-' + String(l.id || 'lib').replace(/[^\w-]/g, ''), dot(0, 0, Rb * .985), F(d, l.cols[0]));
  },
  // Riley: kalınlığı nefes alan dalgalı şeritler
  fWaves(l, b) {
    const s = b.u / 12; let d = '';
    for (let y = b.y0 - s * 3; y < b.y1 + s * 3; y += s) {
      const top = [], bot = [];
      for (let i = 0; i <= 48; i++) {
        const x = b.x0 + (b.x1 - b.x0) * i / 48, q = x / b.u;
        const yy = y + Math.sin(q * 5.2) * s * 1.5 + Math.sin(q * 2.1 + 1) * s * 0.8, t = s * (0.27 + 0.17 * Math.sin(q * 5.2 + 1.2));
        top.push([x, yy - t]); bot.push([x, yy + t]);
      }
      d += poly([...top, ...bot.reverse()]);
    }
    return F(d, l.cols[0]);
  },
  // Mondrian: tohumla bölünen dikdörtgenler
  fGrid(l, b) {
    const R = rng(l.seed || 1), lw = b.u * 0.026, cells = [];
    const split = (x, y, w, h, deep) => {
      const horiz = w / b.u > h / b.u * 0.95;
      if (deep === 0 || (horiz ? w : h) < b.u * 0.24) { cells.push([x, y, w, h]); return; }
      const t = 0.28 + R() * 0.44;
      if (horiz) { split(x, y, w * t, h, deep - 1); split(x + w * t, y, w * (1 - t), h, deep - 1); }
      else { split(x, y, w, h * t, deep - 1); split(x, y + h * t, w, h * (1 - t), deep - 1); }
    };
    split(b.x0, b.y0, b.cw, b.ch, 4);
    let o = '', c = Math.floor(R() * l.cols.length);
    // Renkler dengeli dağılsın: yan yana aynı renk gelmesin, çoğu hücre boş kalsın.
    cells.forEach(([x, y, w, h], i) => {
      const on = i % 5 === 0 || i % 5 === 2;
      if (on) o += `<rect x="${n(x)}" y="${n(y)}" width="${n(w)}" height="${n(h)}" fill="${l.cols[c++ % l.cols.length]}"/>`;
    });
    return o + S(cells.map(([x, y, w, h]) => `M${n(x)} ${n(y)}h${n(w)}v${n(h)}h${n(-w)}Z`).join(''), INK, lw);
  },
  // Memphis konfetisi
  fConfetti(l, b) {
    const R = rng(l.seed || 1), s = b.u * 0.2, c = l.cols; let o = '', i = 0;
    for (let y = b.y0; y < b.y1 + s / 2; y += s) for (let x = b.x0; x < b.x1 + s / 2; x += s, i++) {
      const px = x + (R() - 0.5) * s * 0.5, py = y + (R() - 0.5) * s * 0.5, a = n(R() * 180), k = Math.floor(R() * 5), z = s * 0.17, col = c[Math.floor(R() * c.length)];
      const t = `<g transform="translate(${n(px)} ${n(py)}) rotate(${a})">`;
      if (k === 0) o += t + S(`M${n(-z * 1.5)} 0q${n(z * .5)} ${n(-z * 1.4)} ${n(z)} 0t${n(z)} 0t${n(z)} 0`, col, z * 0.42, ' stroke-linecap="round"') + '</g>';
      else if (k === 1) o += t + F(poly([[-z, z * .8], [0, -z], [z, z * .8]]), col) + '</g>';
      else if (k === 2) o += t + S(`M${n(-z)} 0H${n(z)}M0 ${n(-z)}V${n(z)}`, col, z * 0.45) + '</g>';
      else if (k === 3) o += t + F(dot(0, 0, z * .32) + dot(z, 0, z * .32) + dot(-z, 0, z * .32), col) + '</g>';
      else o += t + `<rect x="${n(-z * 1.2)}" y="${n(-z * .25)}" width="${n(z * 2.4)}" height="${n(z * .5)}" fill="${col}"/></g>`;
    }
    return o;
  },
  // Kalıp izli beton duvar
  fConcrete(l, b) {
    const R = rng(l.seed || 1), pw = b.u * 0.62, ph = b.u * 0.42; let o = '', seams = '', holes = '';
    for (let y = b.y0; y < b.y1; y += ph) for (let x = b.x0; x < b.x1; x += pw) {
      o += `<rect x="${n(x)}" y="${n(y)}" width="${n(pw + 1)}" height="${n(ph + 1)}" fill="${R() > 0.5 ? '#ffffff' : '#000000'}" opacity="${n(R() * 0.1)}"/>`;
      seams += `M${n(x)} ${n(y)}h${n(pw)}M${n(x)} ${n(y)}v${n(ph)}`;
      for (const [i, j] of [[.14, .2], [.86, .2], [.14, .8], [.86, .8]]) holes += dot(x + pw * i, y + ph * j, b.u * 0.0095);
    }
    return `<rect x="${n(b.x0)}" y="${n(b.y0)}" width="${n(b.cw)}" height="${n(b.ch)}" fill="${l.cols[0]}"/>${o}` +
      S(seams, INK, b.u * 0.006, ' opacity=".38"') + F(holes, INK, ' opacity=".5"') +
      `<rect x="${n(b.x0)}" y="${n(b.y0)}" width="${n(b.cw)}" height="${n(b.ch)}" filter="url(#concrete)"/>`;
  },
  // Matisse'in renk panoları: makasla kesilmiş, tam düz olmayan kâğıtlar
  fPanels(l, b) {
    const R = rng(l.seed || 1), wide = b.cw > b.ch, cols = wide ? Math.round(b.cw / b.ch * 2) : 2, rows = wide ? 2 : 3;
    const w = b.cw / cols, h = b.ch / rows, j = b.u * 0.022, q = () => (R() - 0.5) * j; let o = '';
    for (let y = 0; y < rows; y++) for (let x = 0; x < cols; x++) {
      const X = b.x0 + x * w, Y = b.y0 + y * h;
      o += F(poly([[X - j + q(), Y - j + q()], [X + w + j + q(), Y - j + q()], [X + w + j + q(), Y + h + j + q()], [X - j + q(), Y + h + j + q()]]), l.cols[(x + y * 2 + (l.seed || 1)) % l.cols.length]);
    }
    return o;
  },
};

// ---------------- Tek parçalar ----------------
const cutShadow = (d, W) => F(d, INK, ` opacity=".22" transform="translate(${n(W * 0.025)} ${n(W * 0.035)})"`);
const spiky = (k, W, H, inner, seed, jitter = 0.12) => {
  const R = rng(seed), p = [];
  for (let i = 0; i < k * 2; i++) { const a = i / (k * 2) * TAU, r = (i % 2 ? inner : 1) * (1 - R() * jitter); p.push([Math.cos(a) * r * W / 2, Math.sin(a) * r * H / 2]); }
  return poly(p);
};

const ITEM = {
  // --- Memphis ---
  mSquig(l, W, H) {
    const k = 4, st = W / k * 0.84, y = H * 0.27; let d = `M${n(-W * .42)} ${n(y)}`;
    for (let i = 0; i < k; i++) { const s = i % 2 ? 1 : -1, x = -W * .42 + i * st; d += `C${n(x + st * .1)} ${n(s * y * 1.9)} ${n(x + st * .9)} ${n(s * y * 1.9)} ${n(x + st)} ${n(i % 2 ? y : -y)}`; }
    const w = Math.min(H * .3, W * .1);
    return S(d, INK, w * 1.4, ' stroke-linecap="round" stroke-linejoin="round"') + S(d, l.cols[0], w, ' stroke-linecap="round" stroke-linejoin="round"');
  },
  mStair(l, W, H) {
    const k = 5; const p = [[-W / 2, H / 2]];
    for (let i = 0; i < k; i++) p.push([-W / 2 + i * W / k, H / 2 - (i + 1) * H / k], [-W / 2 + (i + 1) * W / k, H / 2 - (i + 1) * H / k]);
    p.push([W / 2, H / 2]);
    return `<g transform="translate(${n(W * .05)} ${n(H * .05)})">${F(poly(p), l.cols[1])}</g>` + F(poly(p), l.cols[0], inkLine(W * .018));
  },
  mTri(l, W, H, c, id) {
    const p = poly([[-W / 2, H / 2], [0, -H / 2], [W / 2, H / 2]]);
    return `<g transform="translate(${n(W * .07)} ${n(H * .06)})">${F(p, l.cols[1])}</g>` + F(p, l.cols[0]) +
      clip(id, p, F(dots(-W / 2, -H / 2, W / 2, H / 2, W / 9, () => .2), INK)) + F(p, 'none', inkLine(W * .018));
  },
  mTube(l, W, H, c, id) {
    const r = W / 2, q = W * .24, d = `M${n(-r)} ${n(H / 2)}V${n(-H / 2 + r)}A${n(r)} ${n(r)} 0 0 1 ${n(r)} ${n(-H / 2 + r)}V${n(H / 2)}H${n(q - 0)}V${n(-H / 2 + r)}A${n(q)} ${n(q)} 0 0 0 ${n(-q)} ${n(-H / 2 + r)}V${n(H / 2)}Z`;
    let s = ''; for (let y = -H; y < H; y += H * .16) s += `M${n(-W)} ${n(y)}L${n(W)} ${n(y + W * .7)}`;
    return F(d, l.cols[0]) + clip(id, d, S(s, l.cols[1], H * .06)) + F(d, 'none', inkLine(W * .022));
  },
  mPill(l, W, H, c, id) {
    const r = Math.min(W, H) / 2, d = `M${n(-W / 2 + r)} ${n(-H / 2)}H${n(W / 2 - r)}A${n(r)} ${n(r)} 0 0 1 ${n(W / 2 - r)} ${n(H / 2)}H${n(-W / 2 + r)}A${n(r)} ${n(r)} 0 0 1 ${n(-W / 2 + r)} ${n(-H / 2)}Z`;
    const s = H / 3; let k = ''; for (let j = 0; j < 3; j++) for (let i = 0; i * s < W; i++) if ((i + j) % 2 === 0) k += `M${n(-W / 2 + i * s)} ${n(-H / 2 + j * s)}h${n(s)}v${n(s)}h${n(-s)}Z`;
    return F(d, l.cols[0]) + clip(id, d, F(k, l.cols[1])) + F(d, 'none', inkLine(H * .06));
  },
  // --- Pop art ---
  pBoom(l, W, H, c, id) {
    const a = spiky(13, W, H, .68, l.seed || 3), b = spiky(13, W * .8, H * .8, .68, l.seed || 3);
    return F(a, l.cols[1], inkLine(W * .018)) + F(b, l.cols[0], inkLine(W * .01)) +
      clip(id, b, F(dots(-W / 2, -H / 2, W / 2, H / 2, W / 22, (x, y) => Math.max(0, Math.hypot(x / W, y / H) * 1.5 - .16)), l.cols[2] || l.cols[1]));
  },
  pCloud(l, W, H) {
    const cs = [[-.3, .1, .2], [-.12, -.12, .25], [.14, -.14, .27], [.33, .06, .18], [.08, .12, .24], [-.14, .16, .2]];
    const m = Math.min(W, H * 1.5), d = cs.map(([x, y, r]) => dot(x * W, y * H * 1.3, r * m * .72)).join('');
    return F(d, INK, ` stroke="${INK}" stroke-width="${n(W * .045)}"`) + F(d, l.cols[0]) + S(`M${n(-W * .2)} ${n(-H * .02)}q${n(W * .06)} ${n(-H * .14)} ${n(W * .15)} ${n(-H * .1)}`, l.cols[1], W * .018, ' stroke-linecap="round"');
  },
  // Baskı kayması olan nokta top: renk plakası kontura tam oturmaz
  pBall(l, W, H, c, id) {
    const d = `M${n(-W / 2)} 0A${n(W / 2)} ${n(H / 2)} 0 1 0 ${n(W / 2)} 0A${n(W / 2)} ${n(H / 2)} 0 1 0 ${n(-W / 2)} 0Z`;
    return `<g transform="translate(${n(W * .035)} ${n(-H * .025)})">${F(d, l.cols[0])}${clip(id, d, F(dots(-W / 2, -H / 2, W / 2, H / 2, W / 15, (x, y) => Math.max(0, Math.min(.5, .22 + (x + y) / W * .42))), l.cols[1]))}</g>` + F(d, 'none', inkLine(W * .022));
  },
  pBolt(l, W, H) {
    const p = poly([[.1, -.5], [-.42, .08], [-.06, .06], [-.24, .5], [.42, -.12], [.06, -.08], [.34, -.5]].map(([x, y]) => [x * W, y * H]));
    return `<g transform="translate(${n(W * .07)} ${n(H * .035)})">${F(p, l.cols[1], inkLine(W * .03))}</g>` + F(p, l.cols[0], inkLine(W * .03));
  },
  pFocus(l, W, H) {
    const R = rng(l.seed || 5); let d = '';
    for (let i = 0; i < 46; i++) { const a = (i + R() * .7) / 46 * TAU, r = .54 + R() * .2, t = .012 + R() * .022; d += poly([[Math.cos(a) * r * W / 2, Math.sin(a) * r * H / 2], [Math.cos(a - t) * W / 2, Math.sin(a - t) * H / 2], [Math.cos(a + t) * W / 2, Math.sin(a + t) * H / 2]]); }
    return F(d, l.cols[0]);
  },
  // --- Op art ---
  oSphere(l, W, H, c, id) {
    const k = 11, Rr = Math.min(W, H) / 2; let d = '';
    const w = (u, v) => { const r = Math.hypot(u, v); if (!r) return [0, 0]; const q = Math.sin(Math.min(1, r) * Math.PI / 2) / r; return [u * q * Rr, v * q * Rr]; };
    for (let j = 0; j < k; j++) for (let i = 0; i < k; i++) if ((i + j) % 2 === 0) { const g = (a) => (a / k) * 2 - 1; d += poly([[0, 0], [.5, 0], [1, 0], [1, .5], [1, 1], [.5, 1], [0, 1], [0, .5]].map(([a, b]) => w(g(i + a), g(j + b)))); }
    const o = dot(0, 0, Rr);
    return F(o, l.cols[1]) + clip(id, o, F(d, l.cols[0])) + F(o, 'none', inkLine(Rr * .03));
  },
  oRings(l, W, H) {
    let o = ''; const k = 9, R = Math.min(W, H) / 2;
    for (let i = 0; i < k; i++) { const t = i / k; o += `<circle cx="${n(R * .32 * t)}" cy="${n(-R * .22 * t)}" r="${n(R * (1 - t))}" fill="${l.cols[i % 2]}"/>`; }
    return o;
  },
  oSquares(l, W, H) {
    let o = ''; for (let i = 0; i < 12; i++) { const s = Math.pow(.83, i); o += `<rect x="${n(-W / 2 * s)}" y="${n(-H / 2 * s)}" width="${n(W * s)}" height="${n(H * s)}" fill="${l.cols[i % 2]}" transform="rotate(${i * 6})"/>`; }
    return o;
  },
  oCubes(l, W, H) {
    const s = W / 5.2, h = s * .866, v = s / 2; let o = '';
    const cube = (x, y) => F(poly([[x, y - s], [x + h, y - v], [x, y], [x - h, y - v]]), l.cols[0]) + F(poly([[x - h, y - v], [x, y], [x, y + s], [x - h, y + v]]), l.cols[1]) + F(poly([[x + h, y - v], [x, y], [x, y + s], [x + h, y + v]]), l.cols[2] || INK);
    const rows = Math.max(1, Math.round((H - s / 2) / (s * 1.5)));
    for (let j = 0; j < rows; j++) for (let i = 0; i < (j % 2 ? 2 : 3); i++) o += cube((i - (j % 2 ? .5 : 1)) * 2 * h, (j - (rows - 1) / 2) * s * 1.5);
    return o;
  },
  // --- Konstrüktivizm / süprematizm ---
  kWedge: (l, W, H) => F(poly([[-W / 2, -H / 2], [W / 2, H * .06], [-W * .42, H / 2]]), l.cols[0]),
  kBars(l, W, H) {
    return [[-.5, -.5, 1, .2, 0], [-.3, -.2, .8, .11, 1], [-.44, .02, .62, .26, 0], [-.1, .36, .6, .08, 1]].map(([x, y, w, h, c]) => `<rect x="${n(x * W)}" y="${n(y * H)}" width="${n(w * W)}" height="${n(h * H)}" fill="${l.cols[c]}"/>`).join('');
  },
  kDisc(l, W, H) {
    const r = Math.min(W, H) / 2;
    return F(dot(0, 0, r), l.cols[0]) + F(`M0 ${n(-r)}A${n(r)} ${n(r)} 0 0 1 0 ${n(r)}Z`, l.cols[1]) + F(dot(0, 0, r * .3), l.cols[1]) + F(`M0 ${n(-r * .3)}A${n(r * .3)} ${n(r * .3)} 0 0 1 0 ${n(r * .3)}Z`, l.cols[0]);
  },
  kCross: (l, W, H) => [[-.42, -.3, .7, .22, l.cols[0], -14], [-.1, -.5, .16, .95, l.cols[1], 12], [.1, .1, .34, .3, l.cols[2] || INK, -8], [-.46, .22, .3, .07, l.cols[1], -14]]
    .map(([x, y, w, h, c, a]) => `<rect x="${n(x * W)}" y="${n(y * H)}" width="${n(w * W)}" height="${n(h * H)}" fill="${c}" transform="rotate(${a})"/>`).join(''),
  kLadder(l, W, H) {
    const w = W * .09; let d = `M${n(-W * .32)} ${n(-H / 2)}V${n(H / 2)}M${n(W * .32)} ${n(-H / 2)}V${n(H / 2)}`;
    for (let i = 0; i < 7; i++) d += `M${n(-W / 2)} ${n(-H * .43 + i * H * .143)}H${n(W / 2)}`;
    return S(d, l.cols[0], w);
  },
  // --- De Stijl ---
  sPlate(l, W, H) {
    const lw = Math.min(W, H) * .055, x = -W / 2, y = -H / 2;
    const r = (a, b, w, h, c) => `<rect x="${n(x + a * W)}" y="${n(y + b * H)}" width="${n(w * W)}" height="${n(h * H)}" fill="${c}"/>`;
    return r(0, 0, 1, 1, l.cols[3] || '#fff8e6') + r(.32, 0, .68, .62, l.cols[0]) + r(0, .62, .32, .38, l.cols[1]) + r(.8, .8, .2, .2, l.cols[2]) +
      S(`M${n(x)} ${n(y)}h${n(W)}v${n(H)}h${n(-W)}ZM${n(x + .32 * W)} ${n(y)}v${n(H)}M${n(x)} ${n(y + .62 * H)}h${n(W)}M${n(x)} ${n(y + .3 * H)}h${n(.32 * W)}M${n(x + .8 * W)} ${n(y + .62 * H)}v${n(.38 * H)}M${n(x + .8 * W)} ${n(y + .8 * H)}h${n(.2 * W)}`, INK, lw);
  },
  // Broadway Boogie Woogie: renkli karelerle atan ızgara
  sBoogie(l, W, H) {
    const R = rng(l.seed || 2), t = Math.min(W, H) * .07, V = [-.38, -.08, .1, .4], Q = [-.4, -.12, .2, .42]; let o = '';
    V.forEach((v) => { o += `<rect x="${n(v * W - t / 2)}" y="${n(-H / 2)}" width="${n(t)}" height="${n(H)}" fill="${l.cols[0]}"/>`; });
    Q.forEach((q) => { o += `<rect x="${n(-W / 2)}" y="${n(q * H - t / 2)}" width="${n(W)}" height="${n(t)}" fill="${l.cols[0]}"/>`; });
    const sq = (x, y) => `<rect x="${n(x - t / 2)}" y="${n(y - t / 2)}" width="${n(t)}" height="${n(t)}" fill="${l.cols[1 + Math.floor(R() * (l.cols.length - 1))]}"/>`;
    V.forEach((v) => { for (let y = -H / 2 + t; y < H / 2; y += t * 2) if (R() > .45) o += sq(v * W, y); });
    Q.forEach((q) => { for (let x = -W / 2 + t; x < W / 2; x += t * 2) if (R() > .45) o += sq(x, q * H); });
    return o;
  },
  sSteps(l, W, H) {
    return [[-.5, -.1, .46, .6, 0], [-.04, -.5, .3, .4, 1], [-.04, .16, .54, .34, 2]].map(([x, y, w, h, c]) => `<rect x="${n(x * W)}" y="${n(y * H)}" width="${n(w * W)}" height="${n(h * H)}" fill="${l.cols[c]}"${inkLine(Math.min(W, H) * .05)}/>`).join('');
  },
  // --- Psikedelik ---
  yFlower(l, W, H) {
    let o = ''; const R = Math.min(W, H) / 2;
    [1, .72, .46].forEach((k, j) => {
      const p = []; for (let i = 0; i < 64; i++) { const a = i / 64 * TAU, r = R * k * (.8 + .2 * Math.cos(a * 7 + j * .9)); p.push([...pol(a, r), 1]); }
      o += F(smoothPath(p, true), l.cols[j % l.cols.length], j ? '' : inkLine(R * .04));
    });
    return o + F(dot(0, 0, R * .16), INK);
  },
  yArch(l, W, H) {
    let o = ''; const k = l.cols.length + 1;
    for (let i = 0; i < k; i++) { const t = 1 - i * .17, r = W / 2 * t; o += F(`M${n(-r)} ${n(H / 2)}V${n(-H / 2 + W / 2)}A${n(r)} ${n(r)} 0 0 1 ${n(r)} ${n(-H / 2 + W / 2)}V${n(H / 2)}Z`, i === k - 1 ? INK : l.cols[i]); }
    return o;
  },
  yDrip(l, W, H) {
    const L = [.55, .9, .4, 1, .62, .82, .45], k = L.length, w = W / k; let d = `M${n(-W / 2)} ${n(-H / 2)}`;
    L.forEach((v, i) => { const x = -W / 2 + i * w, r = w * .3, yb = -H / 2 + v * H - r, yt = -H / 2 + H * .22; d += `V${n(yb)}a${n(r)} ${n(r)} 0 0 0 ${n(2 * r)} 0V${n(yt)}a${n(w * .2)} ${n(w * .2)} 0 0 1 ${n(w * .4)} 0`; void x; });
    return F(d + `V${n(-H / 2)}Z`, l.cols[0]) + L.map((v, i) => `<ellipse cx="${n(-W / 2 + i * w + w * .2)}" cy="${n(-H / 2 + v * H - w * .42)}" rx="${n(w * .05)}" ry="${n(w * .16)}" fill="${l.cols[1]}"/>`).join('');
  },
  yFlame(l, W, H) {
    const fl = (k) => smoothPath([[0, -.5, 0], [.12, -.2, 1], [.34, -.3, 0], [.4, .1, 1], [.3, .42, 1], [0, .5, 1], [-.3, .42, 1], [-.42, .1, 1], [-.3, -.16, 0], [-.14, -.06, 1]].map(([x, y, s]) => [x * W * k, (y - .5) * H * k + H / 2, s]), true);
    return [1, .7, .42].map((k, i) => F(fl(k), l.cols[i % l.cols.length], i ? '' : inkLine(W * .025))).join('');
  },
  // --- Kâğıt kesik ---
  cLeaf(l, W, H) {
    const k = 5, R = [], L = [];
    for (let i = 0; i < k; i++) {
      const y = .42 - i * .19, w = .5 * (1 - Math.pow(i / k, 2) * .55);
      R.push([w * .8, y - .02, 1], [w, y - .13, 1], [w * .72, y - .16, 1], [.1, y - .1, 1]); L.push([-w * .84, y - .06, 1], [-w, y - .17, 1], [-w * .7, y - .19, 1], [-.1, y - .13, 1]);
    }
    const p = [[.05, .5, 0], ...R, [0, -.5, 1], ...L.reverse(), [-.05, .5, 0]].map(([x, y, s]) => [x * W, y * H, s]);
    const d = smoothPath(p, true); return cutShadow(d, W) + F(d, l.cols[0]);
  },
  cBlob(l, W, H) {
    const R = rng(l.seed || 4), p = Array.from({ length: 9 }, (_, i) => { const a = i / 9 * TAU, r = .5 * (.7 + R() * .3); return [Math.cos(a) * r * W, Math.sin(a) * r * H, i % 4 === 0 ? 0 : 1]; });
    const d = smoothPath(p, true); return cutShadow(d, W) + F(d, l.cols[0]);
  },
  cStar(l, W, H) { const d = spiky(6, W, H, .42, l.seed || 6, .24); return cutShadow(d, W) + F(d, l.cols[0]); },
  cSun(l, W, H) {
    const d = spiky(14, W, H, .74, l.seed || 8, .16), e = spiky(9, W * .5, H * .5, .92, 3, .1);
    return cutShadow(d, W) + F(d, l.cols[0]) + cutShadow(e, W) + F(e, l.cols[1]);
  },
  cWave(l, W, H) {
    const k = 5, t = [], b = [];
    for (let i = 0; i <= k * 2; i++) { const x = (i / (k * 2) - .5) * W; t.push([x, (i % 2 ? -.5 : -.08) * H, 1]); b.push([x + W * .012, (i % 2 ? .1 : .5) * H, 1]); }
    const d = smoothPath([...t, ...b.reverse()], true); return cutShadow(d, W * .5) + F(d, l.cols[0]);
  },
  // --- Brütalizm ---
  bSlab(l, W, H) {
    const e = Math.min(W, H) * .16, x = -W / 2, y = -H / 2; const m = Math.min(W, H);
    const face = `M${n(x)} ${n(y)}h${n(W)}v${n(H)}h${n(-W)}Z`;
    return F(poly([[x + W, y], [x + W + e, y + e], [x + W + e, y + H + e], [x + e, y + H + e], [x, y + H], [x + W, y + H]]), INK) + F(face, l.cols[0]) +
      F([[.1, .14], [.9, .14], [.1, .86], [.9, .86]].map(([a, b]) => dot(x + a * W, y + b * H, m * .025)).join(''), INK, ' opacity=".55"') + S(`M${n(x)} 0h${n(W)}`, INK, m * .012, ' opacity=".35"') +
      `<rect x="${n(x)}" y="${n(y)}" width="${n(W)}" height="${n(H)}" filter="url(#concrete)"/>`;
  },
  bStairs(l, W, H) {
    const k = 6; let o = '';
    for (let i = 0; i < k; i++) { const x = -W / 2 + i * W / k, y = H / 2 - (i + 1) * H / k; o += `<rect x="${n(x)}" y="${n(y)}" width="${n(W / k + .5)}" height="${n(H / 2 - y)}" fill="${l.cols[0]}"/><rect x="${n(x)}" y="${n(y + H / k * .34)}" width="${n(W / k * .22)}" height="${n(H / 2 - y - H / k * .34)}" fill="${INK}" opacity=".78"/>`; }
    return o;
  },
  bTower(l, W, H) {
    let win = ''; const x = -W / 2, y = -H / 2, c = 4, r = Math.max(4, Math.round(H / W * 4));
    for (let j = 0; j < r; j++) for (let i = 0; i < c; i++) win += `M${n(x + W * (.09 + i * .225))} ${n(y + H * (.06 + j * .92 / r))}h${n(W * .15)}v${n(H * .55 / r)}h${n(-W * .15)}Z`;
    return F(poly([[x, y], [x + W, y], [x + W, y + H], [x, y + H]]), l.cols[0]) + F(win, l.cols[1]) + `<rect x="${n(x + W)}" y="${n(y)}" width="${n(W * .16)}" height="${n(H)}" fill="${INK}"/>`;
  },
  bArch(l, W, H) {
    const w = W / 3; let holes = '', d = `M${n(-W / 2)} ${n(-H / 2)}h${n(W)}v${n(H)}h${n(-W)}Z`;
    for (let i = 0; i < 3; i++) { const x = -W / 2 + i * w + w * .16, r = w * .34; holes += `M${n(x)} ${n(H / 2)}V${n(-H * .12)}A${n(r)} ${n(r)} 0 0 1 ${n(x + 2 * r)} ${n(-H * .12)}V${n(H / 2)}Z`; }
    return F(d, l.cols[0]) + F(holes, l.cols[1]) + S(`M${n(-W / 2)} ${n(-H * .36)}h${n(W)}`, INK, H * .03, ' opacity=".5"');
  },
};

const it = (group, type, label, w, h, cols, full) => ({ group, kind: 'art', type, label, defaults: { w, h, cols, ...(full ? { full: true } : {}) } });

export const ART_LIBRARY = [
  it('konstruktivizm', 'kWedge', 'Kama', .7, .4, ['#FC1E00']), it('konstruktivizm', 'kBars', 'Kirişler', .6, .45, ['#140C1C', '#FC1E00']),
  it('konstruktivizm', 'kDisc', 'Bölünmüş disk', .45, .45, ['#140C1C', '#FC1E00']), it('konstruktivizm', 'kCross', 'Süprematist çarpı', .5, .5, ['#FC1E00', '#140C1C', '#FCAE04']),
  it('konstruktivizm', 'kLadder', 'Merdiven', .2, .7, ['#140C1C']), it('konstruktivizm', 'fBurst', 'Işın zemini', .4, .4, ['#FC1E00'], true), it('konstruktivizm', 'fPlane', 'Eğik düzlem', .4, .4, ['#FC1E00', '#140C1C'], true),
  it('destijl', 'sPlate', 'Mondrian plakası', .5, .5, ['#FC1E00', '#2343c8', '#FCAE04', '#fff8e6']), it('destijl', 'sBoogie', 'Boogie ızgarası', .6, .6, ['#FCAE04', '#FC1E00', '#2343c8', '#fff8e6']),
  it('destijl', 'sSteps', 'Kaydırılmış bloklar', .5, .45, ['#2343c8', '#FCAE04', '#FC1E00']), it('destijl', 'fGrid', 'Izgara zemini', .4, .4, ['#FC1E00', '#2343c8', '#FCAE04'], true), it('destijl', 'fMondrian', 'Tek büyük blok', .4, .4, ['#2343c8', '#FCAE04', '#FC1E00'], true),
  it('kesik', 'cLeaf', 'Yosun yaprak', .3, .55, ['#2343c8']), it('kesik', 'cBlob', 'Kesik leke', .4, .35, ['#2bb5a6']), it('kesik', 'cStar', 'Eğri yıldız', .25, .25, ['#FCAE04']),
  it('kesik', 'cSun', 'Kesik güneş', .4, .4, ['#FCAE04', '#FC1E00']), it('kesik', 'cWave', 'Dalga şeridi', .8, .16, ['#30346D']), it('kesik', 'fPanels', 'Renk panoları', .4, .4, ['#2343c8', '#fff8e6', '#FCAE04', '#2bb5a6'], true),
  it('pop', 'pBoom', 'Patlama', .7, .6, ['#fff8e6', '#FC1E00', '#FCAE04']), it('pop', 'pBall', 'Noktalı top', .4, .4, ['#fff8e6', '#597DCE']), it('pop', 'pBolt', 'Şimşek', .22, .42, ['#FCAE04', '#FC1E00']),
  it('pop', 'pCloud', 'Duman', .5, .32, ['#fff8e6', '#597DCE']), it('pop', 'pFocus', 'Hız çizgileri', .9, .9, ['#140C1C']), it('pop', 'fDots', 'Ben-Day zemini', .4, .4, ['#FC1E00'], true), it('pop', 'fHalo', 'Nokta hâlesi', .4, .4, ['#597DCE'], true),
  it('op', 'oSphere', 'Şişen küre', .5, .5, ['#140C1C', '#fff8e6']), it('op', 'oRings', 'Kaçık halkalar', .45, .45, ['#140C1C', '#fff8e6']), it('op', 'oSquares', 'Dönen kareler', .45, .45, ['#140C1C', '#fff8e6']),
  it('op', 'oCubes', 'Küp yanılsaması', .5, .5, ['#fff8e6', '#597DCE', '#140C1C']), it('op', 'fCheck', 'Vasarely zemini', .4, .4, ['#140C1C'], true), it('op', 'fWaves', 'Riley dalgaları', .4, .4, ['#140C1C'], true),
  it('psikedelik', 'yFlower', 'Titreşen çiçek', .4, .4, ['#97338A', '#FCAE04', '#2bb5a6']), it('psikedelik', 'yArch', 'Gökkuşağı kemeri', .4, .5, ['#FC1E00', '#FCAE04', '#2bb5a6']),
  it('psikedelik', 'yDrip', 'Akan boya', .8, .3, ['#97338A', '#fff8e6']), it('psikedelik', 'yFlame', 'Alev', .3, .45, ['#FC1E00', '#FCAE04', '#fff8e6']), it('psikedelik', 'fPsy', 'Dalgalı ışınlar', .4, .4, ['#30346D', '#97338A', '#2bb5a6'], true), it('psikedelik', 'fRipple', 'Yayılan dalga', .4, .4, ['#30346D', '#3c4185'], true),
  it('memphis', 'mSquig', 'Solucan', .5, .2, ['#2bb5a6']), it('memphis', 'mStair', 'Basamak', .35, .35, ['#FCAE04', '#ff3d8b']), it('memphis', 'mTri', 'Benekli üçgen', .35, .32, ['#FCAE04', '#597DCE']),
  it('memphis', 'mTube', 'Şeritli kemer', .3, .4, ['#fff8e6', '#ff3d8b']), it('memphis', 'mPill', 'Damalı hap', .45, .13, ['#fff8e6', '#140C1C']), it('memphis', 'fConfetti', 'Konfeti zemini', .4, .4, ['#ff3d8b', '#2bb5a6', '#FCAE04', '#597DCE'], true), it('memphis', 'fBacteria', 'Bacterio deseni', .4, .4, ['#8fd6cb'], true),
  it('brutalizm', 'bSlab', 'Beton levha', .55, .4, ['#b9b2a6']), it('brutalizm', 'bStairs', 'Beton merdiven', .5, .45, ['#a59e93']), it('brutalizm', 'bTower', 'Blok', .28, .75, ['#a59e93', '#30346D']),
  it('brutalizm', 'bArch', 'Kemerli duvar', .7, .4, ['#b9b2a6', '#140C1C']), it('brutalizm', 'fConcrete', 'Kalıp izli duvar', .4, .4, ['#c9c2b4'], true), it('brutalizm', 'fMonument', 'Beton kütleler', .4, .4, ['#d8d5cf', '#c3bfb8', '#a9a59e', '#77736e'], true),
];

const FALLBACK = Object.fromEntries(ART_LIBRARY.map((i) => [i.type, i.defaults.cols]));
export const isArt = (type) => type in FALLBACK;
export const isFull = (type) => type in FULL;

export function drawArt(l, W, H, ctx) {
  const def = FALLBACK[l.type];
  if (!def) return '';
  const o = { ...l, cols: def.map((c, i) => l.cols?.[i] || c) };
  if (FULL[l.type]) {
    const c = ctx || { cw: W, ch: H, cx: W / 2, cy: H / 2 };
    const x0 = -c.cx, y0 = -c.cy, x1 = c.cw - c.cx, y1 = c.ch - c.cy;
    return FULL[l.type](o, { ...c, x0, y0, x1, y1, u: Math.sqrt(c.cw * c.ch) / 1.463, R: Math.hypot(Math.max(-x0, x1), Math.max(-y0, y1)) + 4 });
  }
  const id = 'a-' + String(l.id || 'lib-' + l.type).replace(/[^\w-]/g, '');
  return ITEM[l.type](o, W, H, ctx, id);
}
