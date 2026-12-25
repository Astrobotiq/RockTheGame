// Şeker kahramanın çizimi: pozdan SVG string'i üretir. Oyundaki karakterin çizim hali:
// mürekkep kontur, düz renk + sağ yarıda gölge (ışık soldan), parlak vurgu,
// krem + mürekkep sticker kontur. Raster yok, pixel art yok.
import { add, sub, fmt, r2, smoothPath, taperedArm, armPath, fromAngle } from './geom.js';
import { GLOVE_ART } from './gloves.js';
import { solve, bodyToHero, crownPoints, dressPoints, dressToBody, HEAD, CROWN_ANCHOR, DRESS_ANCHOR, clampSquash } from './rig.js';

export const INK = '#1d1a24';
export const CREAM = '#fff8e6';
export const GLOVE_KINDS = ['open', 'fist', 'palm', 'point', 'thumb', 'wall'];
export const GLOVE_LABELS = { open: 'Açık', fist: 'Yumruk', palm: 'Avuç', point: 'İşaret', thumb: 'Başparmak', wall: 'Tutuş' };
export const MOUTHS = ['none', 'smile', 'grin', 'smirk', 'flat', 'frown', 'oh', 'gritted', 'shout', 'wobble', 'cat'];
export const MOUTH_LABELS = { none: 'Yok', smile: 'Gülümseme', grin: 'Sırıtış', smirk: 'Yan gülüş', flat: 'Düz', frown: 'Somurtma', oh: 'Ooo', gritted: 'Diş sıkma', shout: 'Bağırış', wobble: 'Titrek', cat: 'Kedi' };
export const BROWS = ['none', 'flat', 'angry', 'worried', 'raised', 'skeptical'];
export const BROW_LABELS = { none: 'Yok', flat: 'Düz', angry: 'Çatık', worried: 'Endişeli', raised: 'Kalkık', skeptical: 'Tek kaş' };

function hex2rgb(h) {
  const s = String(h || '#000').replace('#', '');
  const n = parseInt(s.length === 3 ? s.split('').map((c) => c + c).join('') : s, 16) || 0;
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
}
/** amt > 0 beyaza, < 0 siyaha karıştırır. */
export function shade(h, amt) {
  const t = amt < 0 ? 0 : 255, k = Math.abs(amt);
  return '#' + hex2rgb(h).map((c) => Math.round(c + (t - c) * k).toString(16).padStart(2, '0')).join('');
}

// ---------- Eldivenler: +x yönünü gösterir (parmaklar kol doğrultusunda) ----------
// Her el parçalardan (kapsül parmak, elips avuç, manşet) kurulur ve tek silüet gibi çizilir:
// önce hepsinin krem sticker'ı, sonra mürekkep konturu, sonra beyaz dolgusu; böylece parçaların
// birleştiği yerde iç çizgi kalmaz. Gölge alt kenarda (lila), ayrıntılar ince mürekkep çizgi.
const SHADE = '#d9d0ee', OL = 3.5, ST = 6;
const cap = (a, b, w) => ({ t: 'cap', a, b, w });
const ell = (cx, cy, rx, ry, rot = 0) => ({ t: 'ell', cx, cy, rx, ry, rot });
const shp = (d) => ({ t: 'path', d });
function partSvg(q, fill, grow, dy = 0, shrink = 1) {
  if (q.t === 'cap') {
    const d = `M${r2(q.a[0])} ${r2(q.a[1] + dy)}L${r2(q.b[0])} ${r2(q.b[1] + dy)}`;
    return `<path d="${d}" fill="none" stroke="${fill}" stroke-width="${r2(q.w * shrink + 2 * grow)}" stroke-linecap="round"/>`;
  }
  const extra = grow > 0 ? ` stroke="${fill}" stroke-width="${r2(2 * grow)}" stroke-linejoin="round"` : '';
  if (q.t === 'ell') return `<ellipse cx="${r2(q.cx)}" cy="${r2(q.cy + dy)}" rx="${r2(q.rx * shrink)}" ry="${r2(q.ry * shrink)}" transform="rotate(${q.rot} ${r2(q.cx)} ${r2(q.cy)})" fill="${fill}"${extra}/>`;
  return `<path d="${q.d}" fill="${fill}"${extra}${dy ? ` transform="translate(0 ${dy})"` : ''}/>`;
}
const pass = (parts, fill, grow, dy, shrink) => parts.map((q) => partSvg(q, fill, grow, dy, shrink)).join('');
/** Parçaları birleşik silüet olarak çizer. sticker=false: başka bir parçanın üstüne binen katman. */
function unit(parts, sticker = true) {
  if (!sticker) return pass(parts, INK, OL) + pass(parts, '#fff', 0); // üstte duran parça: gölgesiz, düz beyaz
  return (sticker ? pass(parts, CREAM, OL + ST) : '') + pass(parts, INK, OL) + pass(parts, SHADE, 0) +
    // Beyaz, gölgenin üstünde biraz yukarı kaydırılmış: alt kenarda lila şerit kalır.
    parts.map((q) => q.t === 'path' ? '' : partSvg(q, '#fff', 0, q.t === 'cap' ? -q.w * 0.14 : -Math.min(q.rx, q.ry) * 0.16, q.t === 'cap' ? 0.74 : 0.86)).join('') +
    parts.filter((q) => q.t === 'path').map((q) => partSvg(q, '#fff', 0)).join('');
}
const det = (d, w = 2.4) => `<path d="${d}" fill="none" stroke="${INK}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;
const shine = (x, y) => `<ellipse cx="${x}" cy="${y}" rx="4.5" ry="2.4" fill="#fff" transform="rotate(-20 ${x} ${y})"/>`;

const CUFF = [shp('M-11-13L-25-17Q-30 0-25 17L-11 13Z')];
const CUFF_DET = det('M-19-15Q-23 0-19 15', 2.2);
const PALM = ell(2, 0, 16, 15);
const FIST = ell(5, 0, 18, 17);
// Kıvrık parmak boğumları (yumruğun ön yüzü).
const KNUCK = [cap([17, -10], [21, -10], 11), cap([18, 0], [22, 0], 11), cap([17, 10], [21, 10], 11)];
const KNUCK_DET = det('M15-5Q20-4 25-5') + det('M15 5Q20 6 25 5');
// Yumruğun önüne sarılan başparmak.
const WRAP_THUMB = [cap([0, -10], [12, -4], 9)];

const GLOVES = {
  open: unit([...CUFF, PALM, cap([-2, -12], [-6, -27], 11), cap([12, -9], [24, -22], 10), cap([15, -3], [31, -7], 10), cap([15, 4], [30, 9], 10), cap([11, 10], [22, 21], 9)]) +
    CUFF_DET + shine(-2, -6),
  fist: unit([...CUFF, FIST, ...KNUCK]) + KNUCK_DET + unit(WRAP_THUMB, false) + CUFF_DET,
  palm: unit([...CUFF, PALM, cap([-1, -12], [7, -25], 10), cap([12, -10], [31, -11], 9), cap([14, -3.4], [34, -3.4], 9), cap([14, 3.4], [33, 3.4], 9), cap([12, 10], [28, 11], 8.5)]) +
    det('M17-6.8L31-7.4M18 0L33 0M17 6.8L30 7.4', 2) + det('M-4 5Q2 9 9 6', 2) + CUFF_DET + shine(-3, -6),
  point: unit([...CUFF, FIST, cap([14, -8], [40, -9], 10), cap([18, 1], [22, 1], 11), cap([17, 10], [21, 10], 11)]) +
    det('M15 6Q20 7 25 6') + det('M18-3Q22-3 24-4', 2) + unit(WRAP_THUMB, false) + CUFF_DET,
  thumb: unit([...CUFF, FIST, ...KNUCK, cap([0, -12], [1, -34], 12)]) + KNUCK_DET + det('M-5-12Q1-9 7-12', 2) + CUFF_DET + shine(-4, -4),
  wall: unit([...CUFF, PALM, cap([12, -11], [25, -14], 9), cap([25, -14], [29, -5], 9), cap([14, -2], [28, -3], 9), cap([28, -3], [30, 6], 9),
    cap([12, 8], [25, 10], 8.5), cap([25, 10], [26, 17], 8.5), cap([-2, 12], [12, 20], 10)]) +
    det('M15-6Q22-8 27-9M16 3Q23 2 28 1', 2) + CUFF_DET + shine(-2, -6),
};

/** Çizilmiş takım (js/gloves.js): sticker, dolgu, lila gölge, mürekkep. */
function artGlove(k, side) {
  const g = GLOVE_ART[side === 'palm' ? 'palm' : 'back'][k];
  return `<path d="${g.sil}" fill="${CREAM}" stroke="${CREAM}" stroke-width="3" stroke-linejoin="round"/><path d="${g.fill}" fill="#fff"/><path d="${g.lilac}" fill="${SHADE}"/>` +
    `<path d="${g.ink}" fill="${INK}" fill-rule="evenodd"/>`;
}
/** set 'old': ilk el çizimi takım. side: 'back' el sırtı, 'palm' avuç içi (yalnızca yeni takımda). */
export function drawGlove(kind, mirror, set = 'new', side = 'back') {
  const k = GLOVES[kind] ? kind : 'open';
  return `<g data-glove="${k}"${mirror ? ' transform="scale(1 -1)"' : ''}>${set === 'old' ? GLOVES[k] : artGlove(k, side)}</g>`;
}

// ---------- Kollar ----------
function armBody(side, a, sv, color, ol) {
  const w = Math.max(0.3, a.width || 1);
  const d = taperedArm(sv.shoulders[side], sv.arms[side].control, a.hand, 10 * w, 24 * w);
  const layers = [[INK, 3.5 + 12 * ol, INK], [CREAM, 1 + 6 * ol, CREAM], [color, 3.5, INK]]
    .map(([fill, sw, st]) => `<path data-armstroke="1" d="${d}" fill="${fill}" stroke="${st}" stroke-width="${r2(sw)}" stroke-linejoin="round"/>`).join('');
  return `<g data-arm="${side}">${layers}</g>`;
}
function glove(side, a, sv, set) {
  const w = Math.max(0.3, a.width || 1);
  const ang = a.gloveRot ?? sv.arms[side].endAngle;
  return `<g transform="translate(${fmt(a.hand)}) rotate(${r2(ang)}) scale(${r2(1.25 * (0.8 + 0.2 * w))})">${drawGlove(a.glove, side === 'L', set, a.side)}</g>`;
}

// ---------- Yüz (gövde çerçevesinde) ----------
export const eyeCenters = (f) => {
  const r = 36 * (f.eyeScale || 1);
  return { r, c: [[4 + (f.eyeX || 0), -2], [4 + (f.eyeX || 0) + 58 * (f.eyeScale || 1), -2]] };
};

function drawEye(cx, cy, r, f, col, id, tilt = 0) {
  const lx = (f.look?.[0] || 0) * r * 0.42, ly = (f.look?.[1] || 0) * r * 0.42;
  const pw = 16 * (f.pupil || 1) * (r / 36), ph = 30 * (f.pupil || 1) * (r / 36);
  const top = cy - r, lt = Math.max(0, Math.min(0.95, f.lidTop || 0)), lb = Math.max(0, Math.min(0.95, f.lidBottom || 0));
  return `<clipPath id="${id}"><circle cx="${r2(cx)}" cy="${r2(cy)}" r="${r2(r)}"/></clipPath>` +
    `<circle cx="${r2(cx)}" cy="${r2(cy)}" r="${r2(r)}" fill="#fff"/>` +
    `<g clip-path="url(#${id})">` +
    `<rect x="${r2(cx + lx - pw / 2 + 8 * r / 36)}" y="${r2(cy + ly - ph / 2)}" width="${r2(pw)}" height="${r2(ph)}" rx="${r2(pw / 2)}" fill="#140C1C"/>` +
    `<rect x="${r2(cx + lx + 8 * r / 36 + pw * 0.05)}" y="${r2(cy + ly - ph / 2 + 4)}" width="${r2(pw * 0.32)}" height="${r2(ph * 0.3)}" rx="${r2(pw * 0.16)}" fill="#fff"/>` +
    (lt > 0 ? `<g transform="rotate(${r2(tilt)} ${r2(cx)} ${r2(cy)})"><rect x="${r2(cx - 2 * r)}" y="${r2(top - r)}" width="${r2(4 * r)}" height="${r2(r + 2 * r * lt)}" fill="${col}"/>` +
      `<path d="M${r2(cx - 2 * r)} ${r2(top + 2 * r * lt)}H${r2(cx + 2 * r)}" stroke="${INK}" stroke-width="${r2(4 * r / 36)}"/></g>` : '') +
    (lb > 0 ? `<g transform="rotate(${r2(-tilt * 0.4)} ${r2(cx)} ${r2(cy)})"><rect x="${r2(cx - 2 * r)}" y="${r2(cy + r - 2 * r * lb)}" width="${r2(4 * r)}" height="${r2(r + 2 * r * lb)}" fill="${col}"/>` +
      `<path d="M${r2(cx - 2 * r)} ${r2(cy + r - 2 * r * lb)}H${r2(cx + 2 * r)}" stroke="${INK}" stroke-width="${r2(3 * r / 36)}"/></g>` : '') +
    `</g><circle cx="${r2(cx)}" cy="${r2(cy)}" r="${r2(r)}" fill="none" stroke="${col}" stroke-width="${r2(6 * r / 36)}"/>`;
}

// Ağızlar küçük ve çizgi ağırlıklı: gözlerin altına, kafanın içine sığar (merkez 0,0; ~±16 birim).
const MI = '#3a0f1e', TONGUE = '#ff5c7c';
const line = (d, w = 4.5) => `<path d="${d}" fill="none" stroke="${INK}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;
export const MOUTH_SVG = {
  smile: line('M-13-3Q0 9 13-3'),
  grin: `<path d="M-16-4Q0 18 16-4Z" fill="${MI}"/><path d="M-14-3.5H14L11 1.5H-11Z" fill="#fff"/><path d="M-6 9Q0 5 6 9Q0 12-6 9Z" fill="${TONGUE}"/>` +
    `<path d="M-16-4Q0 18 16-4Z" fill="none" stroke="${INK}" stroke-width="4" stroke-linejoin="round"/>`,
  smirk: line('M-12 1Q2 5 13-5') + line('M11-7L15-3', 3.5),
  flat: line('M-11 0H11'),
  frown: line('M-12 5Q0-5 12 5'),
  oh: `<ellipse rx="6.5" ry="8.5" fill="${MI}" stroke="${INK}" stroke-width="4"/><ellipse cy="4" rx="3.5" ry="2.5" fill="${TONGUE}"/>`,
  gritted: `<rect x="-16" y="-7" width="32" height="14" rx="6" fill="#fff" stroke="${INK}" stroke-width="4"/>` +
    `<path d="M-16 0H16M-6-7V7M5-7V7" stroke="${INK}" stroke-width="2.2"/>`,
  shout: `<path d="M-15-7Q0-10 15-7Q13 15 0 15Q-13 15-15-7Z" fill="${MI}"/><path d="M-9 11Q0 4 9 11Q0 16-9 11Z" fill="${TONGUE}"/>` +
    `<path d="M-13-6.5H13L12-2.5H-12Z" fill="#fff"/><path d="M-15-7Q0-10 15-7Q13 15 0 15Q-13 15-15-7Z" fill="none" stroke="${INK}" stroke-width="4" stroke-linejoin="round"/>`,
  wobble: line('M-14 2Q-10.5-3-7 2T0 2T7 2T14 2', 4),
  cat: line('M-12-2Q-6 7 0-1Q6 7 12-2', 4),
};

// Kaşlar: her göz için iç uç (gözlerin arası) ve dış uç yüksekliği; eksi = yukarı.
const BROW_SHAPE = {
  flat: { L: [0, 0], R: [0, 0], arch: 0 },
  angry: { L: [-6, 6], R: [-6, 6], arch: 0 },
  worried: { L: [5, -7], R: [5, -7], arch: -2 },
  raised: { L: [-8, -8], R: [-8, -8], arch: -5 },
  skeptical: { L: [0, 0], R: [-10, -6], arch: -4 },
};
export function drawBrows(kind, c, r) {
  const b = BROW_SHAPE[kind];
  if (!b) return '';
  const k = r / 36, y0 = c[0][1] - r - 9 * k;
  const one = (e, side) => {
    const inner = side === 'L' ? 1 : -1; // sol gözün iç ucu sağda
    const [di, do_] = b[side];
    const xi = e[0] + inner * r * 0.55, xo = e[0] - inner * r * 0.6;
    const yi = y0 + di * k, yo = y0 + do_ * k;
    const d = `M${r2(xo)} ${r2(yo)}Q${r2((xi + xo) / 2)} ${r2((yi + yo) / 2 + (b.arch - 3) * k)} ${r2(xi)} ${r2(yi)}`;
    return `<path d="${d}" fill="none" stroke="${CREAM}" stroke-width="${r2(12 * k)}" stroke-linecap="round"/>` +
      `<path d="${d}" fill="none" stroke="${INK}" stroke-width="${r2(7 * k)}" stroke-linecap="round"/>`;
  };
  return `<g data-brow="${kind}">${one(c[1], 'R')}${one(c[0], 'L')}</g>`;
}

function drawFace(f, col, uid) {
  const { r, c } = eyeCenters(f);
  const tilt = Math.max(-40, Math.min(40, f.lidTilt || 0));
  const ms = 1.2 * Math.max(0.4, Math.min(2.5, f.mouthScale || 1));
  const mx = (c[0][0] + c[1][0]) / 2 - 4 + (f.look?.[0] || 0) * 5 + (f.mouthX || 0);
  const my = c[0][1] + r + 15 + (f.mouthY || 0);
  return `<g data-part="face">` +
    (f.blush ? `<ellipse cx="-34" cy="38" rx="14" ry="7" fill="#ff9fc8" opacity=".85"/><ellipse cx="${r2(c[1][0] + 4)}" cy="40" rx="12" ry="6" fill="#ff9fc8" opacity=".85"/>` : '') +
    (MOUTH_SVG[f.mouth] ? `<g data-mouth="${f.mouth}" transform="translate(${r2(mx)} ${r2(my)}) scale(${r2(ms)})">${MOUTH_SVG[f.mouth]}</g>` : '') +
    // Sağ göz önce çizilir: üst üste binen yerde soldaki göz önde kalır.
    drawEye(c[1][0], c[1][1], r, f, col, uid + '-e2', -tilt) + drawEye(c[0][0], c[0][1], r, f, col, uid + '-e1', tilt) +
    drawBrows(f.brow, c, r) + `</g>`;
}

// ---------- Editör tutamaçları için noktalar (kahraman çerçevesi) ----------
export function heroAnchors(pose) {
  const sv = solve(pose);
  const H = (p) => bodyToHero(p, pose);
  const crown = crownPoints(pose);
  const top = crown.reduce((m, q, i) => (q[1] < crown[m][1] ? i : m), 0);
  const { c } = eyeCenters(pose.face);
  const mid = [(c[0][0] + c[1][0]) / 2, c[0][1]];
  return {
    shoulders: sv.shoulders,
    rotHandle: H([0, -200]),
    squash: H([-HEAD.rx - 34, 0]),
    crownRot: H(crown[top]), crownTopIndex: top,
    crownPts: crown.map(H),
    dressPts: dressPoints(pose).map(H),
    hem: H(dressToBody(pose, [0, 96])),
    look: H([mid[0] + (pose.face.look[0] || 0) * 34, mid[1] + (pose.face.look[1] || 0) * 34]),
    elbowCtrl: { L: sv.arms.L.control, R: sv.arms.R.control },
  };
}

/** Elbise, taç, kafa ve gözlerin birleşik silüeti; rengi saran grup verir. */
export function silhouette(p) {
  const s = clampSquash(p.squash), H = (q) => bodyToHero(q, p), { r, c } = eyeCenters(p.face);
  const path = (pts, src) => `<path d="${smoothPath(pts.map((q, i) => [...H(q), src[i][2] || 0]), true)}"/>`;
  return path(dressPoints(p), p.dress.pts) + path(crownPoints(p), p.crown.pts) +
    `<g transform="rotate(${r2(p.rot)}) scale(${r2(s * 1000) / 1000} ${r2(1000 / s) / 1000})"><ellipse rx="${HEAD.rx}" ry="${HEAD.ry}"/>${c.map((e) => `<circle cx="${r2(e[0])}" cy="${r2(e[1])}" r="${r2(r + 3)}"/>`).join('')}</g>`;
}

export function drawHero(pose, opts = {}) {
  const uid = String(opts.uid || 'h').replace(/[^a-zA-Z0-9_-]/g, '');
  const p = JSON.parse(JSON.stringify(pose));
  for (const k of ['L', 'R']) if (opts.hands?.[k]) p.arms[k].hand = opts.hands[k];
  const c = p.colors, d = p.dress;
  const sv = solve(p);
  const H = (q) => bodyToHero(q, p);
  const s = clampSquash(p.squash);
  const bodyT = `rotate(${r2(p.rot)}) scale(${r2(s * 1000) / 1000} ${r2(1000 / s) / 1000})`;
  const crownT = `${bodyT} translate(${fmt(CROWN_ANCHOR)}) rotate(${r2(p.crown.rot || 0)}) scale(${r2(p.crown.scale || 1)})`;
  const dressT = `${bodyT} translate(${fmt(DRESS_ANCHOR)}) rotate(${r2(d.rot || 0)}) skewX(${r2(Math.max(-75, Math.min(75, d.sway || 0)))}) scale(1 ${r2(Math.max(0.3, d.length ?? 1))})`;
  const ol = Math.max(0, p.outline ?? 1);

  const crownD = smoothPath(crownPoints(p).map((q, i) => [...H(q), p.crown.pts[i][2] || 0]), true);
  const dressD = smoothPath(dressPoints(p).map((q, i) => [...H(q), d.pts[i][2] || 0]), true);

  // Sticker silüeti: elbise, taç, kafa, gözler (kollar kendi katmanlarında konturlu).
  const sil = (fill, sw) => `<g fill="${fill}" stroke="${fill}" stroke-width="${r2(sw)}" stroke-linejoin="round">${silhouette(p)}</g>`;
  const sticker = ol > 0 ? sil(INK, 20 * ol) + sil(CREAM, 10 * ol) : '';

  // Elbise detayları elbisenin kendi çerçevesinde, elbise şekline kırpılmış.
  let pattern = '';
  if (d.pattern === 'stripes') {
    for (let y = 10; y < 130; y += 18) pattern += `<rect x="-200" y="${y}" width="400" height="7"/>`;
  } else if (d.pattern === 'dots') {
    for (let y = 12; y < 130; y += 16) for (let x = -120; x < 120; x += 16) pattern += `<circle cx="${x + ((y / 16) % 2) * 8}" cy="${y}" r="3.5"/>`;
  } else if (d.pattern === 'zigzag') {
    let z = '';
    for (let y = 20; y < 130; y += 24) { z += `M-200 ${y}`; for (let x = -200; x < 200; x += 16) z += `L${x + 8} ${y - 7}L${x + 16} ${y}`; }
    pattern = `<path d="${z}" fill="none" stroke="${d.patternColor}" stroke-width="4"/>`;
  }
  const nf = Math.max(0, Math.min(5, d.folds | 0));
  const folds = Array.from({ length: nf }, (_, i) => {
    const t = (i + 1) / (nf + 1), x0 = -20 + 40 * t, x1 = -56 + 112 * t;
    return `<path d="M${r2(x0)} 6Q${r2((x0 + x1) / 2 + 4)} 46 ${r2(x1)} 84" fill="none" stroke="${shade(c.dress, -0.32)}" stroke-width="3" stroke-linecap="round" opacity=".7"/>`;
  }).join('');
  const dressDetails = `<g clip-path="url(#${uid}-dc)">` +
    (d.shade !== false ? `<rect transform="${dressT}" x="6" y="-20" width="200" height="200" fill="${shade(c.dress, -0.16)}"/>` : '') +
    (pattern ? `<g data-part="pattern" transform="${dressT}" fill="${d.patternColor}" opacity=".85">${pattern}</g>` : '') +
    `<g transform="${dressT}">${folds}</g>` +
    (d.hem?.on ? `<rect data-part="hem" transform="${dressT}" x="-300" y="${r2(88 - (d.hem.width || 10))}" width="600" height="80" fill="${d.hem.color}"/>` : '') +
    `</g>`;

  const defs = `<defs><clipPath id="${uid}-dc"><path d="${dressD}"/></clipPath><clipPath id="${uid}-cc"><path d="${crownD}"/></clipPath>` +
    `<clipPath id="${uid}-hc"><ellipse rx="${HEAD.rx}" ry="${HEAD.ry}" transform="${bodyT}"/></clipPath></defs>`;

  const dress = `<g data-part="dress"><path d="${dressD}" fill="${c.dress}"/>${dressDetails}<path d="${dressD}" fill="none" stroke="${INK}" stroke-width="4" stroke-linejoin="round"/></g>`;
  const crown = `<g data-part="crown"><path d="${crownD}" fill="${c.crown}"/>` +
    (p.crown.shade !== false ? `<g clip-path="url(#${uid}-cc)"><rect transform="${crownT}" x="6" y="-200" width="200" height="300" fill="${shade(c.crown, -0.18)}"/></g>` : '') +
    `<path d="${crownD}" fill="none" stroke="${INK}" stroke-width="4" stroke-linejoin="round"/></g>`;
  const head = `<g data-part="body"><g transform="${bodyT}">` +
    `<ellipse rx="${HEAD.rx}" ry="${HEAD.ry}" fill="${shade(c.body, -0.22)}"/></g>` +
    `<g clip-path="url(#${uid}-hc)"><g transform="${bodyT}"><ellipse cx="-16" cy="-2" rx="${HEAD.rx}" ry="${HEAD.ry + 6}" fill="${c.body}"/>` +
    `<ellipse cx="-34" cy="-38" rx="20" ry="9" fill="#fff" opacity=".7" transform="rotate(-32 -34 -38)"/><circle cx="-14" cy="-54" r="4" fill="#fff" opacity=".8"/></g></g>` +
    `<g transform="${bodyT}"><ellipse rx="${HEAD.rx}" ry="${HEAD.ry}" fill="none" stroke="${INK}" stroke-width="4"/>${drawFace(p.face, c.eye, uid)}</g></g>`;

  const arms = { L: armBody('L', p.arms.L, sv, c.arm, ol), R: armBody('R', p.arms.R, sv, c.arm, ol) };
  const back = ['L', 'R'].filter((k) => !p.arms[k].front);
  const front = ['L', 'R'].filter((k) => p.arms[k].front);

  return `<g data-part="hero">${defs}${back.map((k) => arms[k]).join('')}${opts.melt ? `<g mask="url(#${opts.melt})">${sticker}${dress}</g>` : sticker + dress}${crown}${head}` +
    `${back.map((k) => glove(k, p.arms[k], sv, p.gloveSet)).join('')}${front.map((k) => arms[k] + glove(k, p.arms[k], sv, p.gloveSet)).join('')}</g>`;
}

export { armPath, add, sub, fromAngle };
