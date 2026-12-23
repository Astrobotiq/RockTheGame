// Ayrıntılı kafa: kahramandan bağımsız katman. Aynı yüz ve taç verisi, büyük boyda bakılacak kadar ayrıntı:
// ayarlanabilir ışık ve gölge, baskı noktaları, göz küresi gölgesi. Silüet, taç ve gözbebeği oyundaki gibi.
import { r2, smoothPath } from './geom.js';
import { HEAD, CROWN_ANCHOR, crownPoints, defaultPose } from './rig.js';
import { INK, CREAM, shade, eyeCenters, MOUTH_SVG, drawBrows } from './candy-draw.js';

/** Yerel çerçeve [x0, y0, x1, y1]; katmanın w:h oranı buradan gelir. Taç kapanınca kafa yerinden oynamaz. */
export const FRAME = [-97, -174, 113, 86];
export const FW = FRAME[2] - FRAME[0], FH = FRAME[3] - FRAME[1];
const NO_CROWN_TOP = -84;

/** Işık ve gölge. dir: 0 tepeden, eksi soldan, artı sağdan (derece). Miktarlar 0–1. */
export const LIGHT = { dir: -65, body: 0.24, size: 16, dots: true, socket: 0.6, eye: 0.6, gloss: 0.85, rim: true };
export const EYE_GAP = 26; // "Ayrı" düğmesinin aralığı

/** Göz merkezleri; aralık açılınca sol göz daha çok kayar, sağ göz kafadan kopmaz. */
export function headEyes(f) {
  const { r, c } = eyeCenters(f), g = Math.max(0, Math.min(40, f.eyeGap || 0));
  return { r, c: [[c[0][0] - g * 0.8, c[0][1]], [c[1][0] + g * 0.2, c[1][1]]] };
}

export function defaultHead(from) {
  const p = from || defaultPose('idle');
  return JSON.parse(JSON.stringify({ face: { ...p.face, eyeGap: 0 }, light: LIGHT, colors: p.colors, crown: { ...p.crown, on: true }, outline: p.outline ?? 1 }));
}
/** Görünen alanın üst sınırı, çerçeve yüksekliğinin oranı olarak (taçsızken üstteki boşluk). */
export const headTop = (pose) => (pose.crown.on ? 0 : (NO_CROWN_TOP - FRAME[1]) / FH);

function eye(cx, cy, r, f, col, id, tilt, skin, L, sun) {
  const k = r / 36, lx = (f.look?.[0] || 0) * r * 0.42, ly = (f.look?.[1] || 0) * r * 0.42;
  const pw = 23 * (f.pupil || 1) * k, ph = 36 * (f.pupil || 1) * k, px = cx + lx, py = cy + ly;
  const lt = Math.max(0, Math.min(0.95, f.lidTop || 0)), lb = Math.max(0, Math.min(0.95, f.lidBottom || 0));
  const ly1 = cy - r + 2 * r * lt, ly2 = cy + r - 2 * r * lb, c = `cx="${r2(cx)}" cy="${r2(cy)}"`;
  const lid = (y, h, a) => `<rect x="${r2(cx - 2 * r)}" y="${r2(y)}" width="${r2(4 * r)}" height="${r2(h)}" ${a}/>`;
  return `<clipPath id="${id}"><circle ${c} r="${r2(r)}"/></clipPath><circle ${c} r="${r2(r)}" fill="${shade('#a894dc', 1 - Math.min(1, L.eye * 0.92))}"/><g clip-path="url(#${id})">` +
    `<circle cx="${r2(cx + 6.4 * k * sun[0])}" cy="${r2(cy + 6.4 * k * sun[1])}" r="${r2(r)}" fill="#fff"/>` +
    `<rect x="${r2(px - pw / 2)}" y="${r2(py - ph / 2)}" width="${r2(pw)}" height="${r2(ph)}" ry="${r2(Math.min(ph / 2, pw * 0.62))}" rx="${r2(pw / 2)}" fill="#140C1C"/>` +
    `<rect x="${r2(px + pw * 0.06)}" y="${r2(py - ph * 0.36)}" width="${r2(pw * 0.25)}" height="${r2(ph * 0.36)}" rx="${r2(pw * 0.125)}" fill="#fff"/>` +
    `<g transform="rotate(${r2(tilt)} ${r2(cx)} ${r2(cy)})">` + lid(ly1 - 3 * r, 3 * r + 7 * k, 'fill="#5b3a8c" opacity="' + r2(L.eye * 0.47) + '"') +
    (lt > 0 ? lid(ly1 - 3 * r, 3 * r, `fill="${skin}"`) + lid(ly1 - 5.5 * k, 2.2 * k, 'fill="#fff" opacity=".5"') + lid(ly1 - 2 * k, 4 * k, `fill="${INK}"`) : '') + `</g>` +
    (lb > 0 ? `<g transform="rotate(${r2(-tilt * 0.4)} ${r2(cx)} ${r2(cy)})">` + lid(ly2, 3 * r, `fill="${shade(skin, -0.12)}"`) + lid(ly2 - 1.5 * k, 3 * k, `fill="${INK}"`) + `</g>` : '') +
    `</g><circle ${c} r="${r2(r)}" fill="none" stroke="${col}" stroke-width="${r2(6 * k)}"/>`;
}

// Sarının siyahla koyulaşması hakiye kaçar; altın tonlar turuncuya doğru gölgelenir.
function gold(h, amt) {
  const [r, g, b] = [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
  if (h.length !== 7 || !(r > 190 && g > 140 && b < g)) return shade(h, -amt);
  return '#' + [r * (1 - amt * 0.12), g * (1 - amt), b * (1 - amt * 2.4)].map((v) => Math.round(Math.max(0, v)).toString(16).padStart(2, '0')).join('');
}

/** Kahramandaki tacın aynısı: düz renk, ışığın ters yanında tek gölge, kontur. */
const crownArt = (p, d, uid, side) => `<g data-part="crown"><path d="${d}" fill="${p.colors.crown}"/>` +
  (p.crown.shade !== false ? `<g clip-path="url(#${uid}-cc)"><rect transform="translate(${CROWN_ANCHOR.join(' ')}) rotate(${r2(p.crown.rot || 0)}) scale(${r2(p.crown.scale || 1)})" x="${side > 0 ? 6 : -206}" y="-200" width="200" height="300" fill="${gold(p.colors.crown, 0.2)}"/></g>` : '') +
  `<path d="${d}" fill="none" stroke="${INK}" stroke-width="4" stroke-linejoin="round"/></g>`;

export function drawHead(p, uid) {
  const L = { ...LIGHT, ...p.light }, ang = (L.dir - 90) * Math.PI / 180, sun = [Math.cos(ang), Math.sin(ang)], turn = r2(L.dir - LIGHT.dir);
  const c = p.colors, f = p.face, ol = Math.max(0, p.outline ?? 1), { r, c: ec } = headEyes(f), { rx, ry } = HEAD;
  const d = smoothPath(crownPoints(p).map((q, i) => [q[0], q[1], p.crown.pts[i][2] || 0]), true), dark = shade(c.body, -L.body), ox = sun[0] * L.size, oy = sun[1] * L.size;
  const sil = (fill, w) => `<g fill="${fill}" stroke="${fill}" stroke-width="${r2(w)}" stroke-linejoin="round">${p.crown.on ? `<path d="${d}"/>` : ''}<ellipse rx="${rx}" ry="${ry}"/>${ec.map((e) => `<circle cx="${r2(e[0])}" cy="${r2(e[1])}" r="${r2(r + 3)}"/>`).join('')}</g>`;
  // Işıktan gölgeye geçiş: gölge kenarına yaklaştıkça büyüyen baskı noktaları.
  let dots = '';
  if (L.dots && L.body > 0 && L.size > 0) for (let i = -16; i <= 16; i++) for (let j = -16; j <= 16; j++) {
    const x = (i + j) * 4.4, y = (i - j) * 4.4, t = (1 - Math.hypot((x - ox) / rx, (y - oy) / (ry + 3))) * rx;
    if (y > -30 && t > -4 && t < 24 && -(x * sun[0] + y * sun[1]) > 14) dots += `<circle cx="${r2(x)}" cy="${r2(y)}" r="${r2(3.3 * (1 - Math.max(0, t) / 25))}"/>`;
  }
  const tilt = Math.max(-40, Math.min(40, f.lidTilt || 0)), k = r / 36;
  const mx = (ec[0][0] + ec[1][0]) / 2 - 4 + (f.look?.[0] || 0) * 5 + (f.mouthX || 0), my = ec[0][1] + r + 15 + (f.mouthY || 0);
  const ms = 1.2 * Math.max(0.4, Math.min(2.5, f.mouthScale || 1));
  const blush = (x, y, w) => `<ellipse cx="${r2(x)}" cy="${y}" rx="${w}" ry="7" fill="#ffa6cf"/><path d="M${r2(x - 6)} ${y + 3}l4-6M${r2(x + 1)} ${y + 3}l4-6" stroke="${dark}" stroke-width="2.2" stroke-linecap="round"/>`;
  return `<g data-part="head"><defs><clipPath id="${uid}-cc"><path d="${d}"/></clipPath><clipPath id="${uid}-hc"><ellipse rx="${rx}" ry="${ry}"/></clipPath></defs>` +
    (ol > 0 ? sil(INK, 20 * ol) + sil(CREAM, 10 * ol) : '') + (p.crown.on ? crownArt(p, d, uid, sun[0] > 0.2 ? -1 : 1) : '') +
    `<ellipse rx="${rx}" ry="${ry}" fill="${dark}"/><g clip-path="url(#${uid}-hc)"><ellipse cx="${r2(ox)}" cy="${r2(oy)}" rx="${rx}" ry="${ry + 3}" fill="${c.body}"/><g fill="${dark}">${dots}</g>` +
    (L.rim ? `<path transform="rotate(${turn})" d="M-30 60Q24 74 58 36" fill="none" stroke="${shade(c.body, 0.35)}" stroke-width="4.5" stroke-linecap="round" opacity=".75"/>` : '') +
    (L.socket > 0 ? `<g fill="${shade(c.body, -0.38)}" opacity="${r2(L.socket)}">${ec.map((e) => `<circle cx="${r2(e[0] - 5.8 * k * sun[0])}" cy="${r2(e[1] - 5.8 * k * sun[1])}" r="${r2(r + 4 * k)}"/>`).join('')}</g>` : '') +
    (L.gloss > 0 ? `<g transform="rotate(${turn})" opacity="${r2(L.gloss)}"><path d="M-58-14Q-54-40-32-52" fill="none" stroke="#fff" stroke-width="11" stroke-linecap="round"/><circle cx="-58" cy="3" r="4.5" fill="#fff"/></g>` : '') + `</g>` +
    `<ellipse rx="${rx}" ry="${ry}" fill="none" stroke="${INK}" stroke-width="4"/>` +
    (f.blush ? blush(-34, 38, 14) : '') +
    (MOUTH_SVG[f.mouth] ? `<g data-mouth="${f.mouth}" transform="translate(${r2(mx)} ${r2(my)}) scale(${r2(ms)})">${MOUTH_SVG[f.mouth]}</g>` : '') +
    eye(ec[1][0], ec[1][1], r, f, c.eye, uid + '-e2', -tilt, c.body, L, sun) + eye(ec[0][0], ec[0][1], r, f, c.eye, uid + '-e1', tilt, c.body, L, sun) + drawBrows(f.brow, ec, r) + `</g>`;
}
