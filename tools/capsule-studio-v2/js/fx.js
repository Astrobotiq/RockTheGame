// Kahramanın hız efektleri. Kahraman çerçevesinde çizilir; render.js başlığın ve node'ların arkasına koyar.
// Akış: karakterin kendi renkleri yol boyunca ışık şeridi gibi süner, gövdenin gerisi içinde erir.
// Dash: oyundaki gibi geride kalan düz renk kopyalar. Sapan: gövdeden kopan sivri iz ve birkaç hız çizgisi.
import { r2, DEG } from './geom.js';
import { silhouette, drawHero, INK, shade } from './candy-draw.js';

export const FX_COLORS = { dash: '#7b6cff', sling: '#FCAE04', flow: '#5B7FD4' };
const CREAM = '#fff8e6';

function dash(p, f) {
  const n = Math.max(1, Math.min(6, Math.round(f.count))), gap = 82 * f.power, a = f.dir * DEG, body = silhouette(p);
  let o = '';
  for (let i = n; i >= 1; i--) o += `<g transform="translate(${r2(-Math.cos(a) * gap * i)} ${r2(-Math.sin(a) * gap * i)})" opacity="${r2(0.95 - 0.7 * (i - 1) / n)}"><g stroke="${CREAM}" stroke-width="14" stroke-linejoin="round">${body}</g>${body}</g>`;
  return `<g fill="${f.color}">${o}</g>`;
}

// [geri uzaklık (boyun oranı), yan konum]; tek sayılar uç, çiftler uçlar arası girinti.
const TAIL = [[-0.1, -40], [0.1, -88], [0.62, -104], [0.36, -76], [0.86, -58], [0.46, -34], [1, -6], [0.5, 22], [0.8, 48], [0.34, 70], [0.6, 100], [0.1, 88], [-0.1, 40]];
const LINES = [[0.3, 0.72, -138, 6], [0.92, 1.2, -84, 6], [0.9, 1.15, 78, 6], [0.24, 0.6, 136, 6]];

const MOVING = { sling: 1, flow: 1 };
/** Çevrenin bulanıklık miktarı; yalnız sapan ve akışta vardır. */
export const blurOf = (p) => (MOVING[p.fx?.kind] ? p.fx.blur ?? 0 : 0);

// Tek yönlü bulanıklık: grup yola döndürülür, x ekseninde bulanır. B: [x, y, w, h] filtre alanı.
const blurDef = (id, sx, sy, B, rich = '') => `<filter id="${id}" filterUnits="userSpaceOnUse" x="${r2(B[0])}" y="${r2(B[1])}" width="${r2(B[2])}" height="${r2(B[3])}" color-interpolation-filters="sRGB"><feGaussianBlur stdDeviation="${r2(sx)} ${r2(sy)}"/>${rich}</filter>`;
const HERO_BOX = [-2600, -700, 3800, 1400];

/** Kahramanın yol boyunca sünmüş kopyası; shift kadar geriye kaydırılır. */
function smear(p, o, id, sd, side, shift) {
  const q = { ...p, outline: 0 };
  return `<defs>${blurDef(id, sd, side, HERO_BOX)}</defs><g transform="rotate(${r2(p.fx.dir)})"><g filter="url(#${id})"><g transform="translate(${r2(-shift)} 0) rotate(${r2(-p.fx.dir)})">${drawHero(q, { uid: id + 'h', hands: o.hands })}</g></g></g>`;
}

// Işık şeritleri: [yan konum, kalınlık, öne uzanma, geriye uzanma, renk]
const BANDS = [[-330, 150, 40, 1500, 'fx'], [-215, 120, -120, 1500, 'fxDark'], [-150, 60, 160, 900, 'fx'], [-96, 74, -60, 1500, 'dressDark'], [-40, 70, 60, 1300, 'dress'], [4, 20, 240, 700, 'crown'], [46, 84, -20, 1500, 'dress'], [104, 50, -160, 1500, 'dressDark'], [140, 26, 200, 800, 'body'], [196, 110, 80, 1300, 'dress'], [300, 130, -80, 1500, 'fxDark'], [390, 90, 120, 1100, 'fx']];
// Bulanıklık renkleri griye çeker; doygunluk ve karşıtlık geri verilir.
const RICH = '<feColorMatrix type="saturate" values="1.5"/><feComponentTransfer>' + ['R', 'G', 'B'].map((c) => `<feFunc${c} type="linear" slope="1.35" intercept="-0.16"/>`).join('') + '</feComponentTransfer>';
function flow(p, f, o) {
  const id = o.uid + 'f', dark = (c) => shade(c, -0.72), C = { fx: f.color, fxDark: dark(f.color), dress: p.colors.dress, dressDark: dark(p.colors.dress), crown: p.colors.crown, body: p.colors.body };
  const bands = BANDS.map(([y, h, a, b, k]) => `<rect x="${r2(-b * f.power)}" y="${y - h / 2}" width="${r2(b * f.power + a)}" height="${h}" fill="${C[k]}"/>`).join('');
  return `<defs>${blurDef(id + 'b', 170 * f.power, 12, HERO_BOX, RICH)}${blurDef(id + 'g', 90, 70, HERO_BOX)}<linearGradient id="${id}l"><stop offset=".0" stop-color="${INK}" stop-opacity=".85"/><stop offset=".5" stop-color="${INK}" stop-opacity="0"/><stop offset=".74" stop-color="#fff" stop-opacity="0"/><stop offset="1" stop-color="#fff" stop-opacity=".9"/></linearGradient></defs><g transform="rotate(${r2(f.dir)})">` +
    `<ellipse cx="190" rx="260" ry="190" fill="#fff" opacity=".85" filter="url(#${id}g)"/><g filter="url(#${id}b)" opacity=".98">${bands}<rect x="${r2(-720 * f.power)}" y="-420" width="${r2(720 * f.power + 330)}" height="870" fill="url(#${id}l)"/></g></g>` + smear(p, o, id + 's', 120 * f.power, 5, 190 * f.power);
}

/** Akışta etek yola karışır: net çizimi geriye doğru solar, altından sünmüş renkler görünür. Yüz, kollar ve eller net kalır. */
export function meltHero(p, o) {
  if (p.fx?.kind !== 'flow') return drawHero(p, o);
  const id = o.uid + 'm', box = 'x="-900" y="-900" width="1800" height="1800"';
  return `<defs><linearGradient id="${id}g" gradientUnits="userSpaceOnUse" x1="-70" y1="0" x2="-215" y2="0" gradientTransform="rotate(${r2(p.fx.dir)})"><stop offset="0" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient><mask id="${id}" maskUnits="userSpaceOnUse" ${box}><rect ${box} fill="url(#${id}g)"/></mask></defs>${drawHero(p, { ...o, melt: id })}`;
}

/** Zemini gidiş yönünde bulandırır; araya sakin, uzun ışık çizgileri koyar. angle: tuvaldeki yön. */
export function panBackdrop(inner, angle, amount, w, h, color) {
  const D = Math.hypot(w, h), cx = w / 2, cy = h / 2, B = [cx - D, cy - D, 2 * D, 2 * D], T = `rotate(${r2(angle)} ${cx} ${cy})`;
  let lines = '';
  for (let i = 0; i < 26; i++) {
    const n = (k) => { const v = Math.sin(i * 12.9898 + k * 78.233) * 43758.5453; return v - Math.floor(v); };
    lines += `<rect x="${r2(cx - D + n(1) * 1.7 * D)}" y="${r2(cy - D / 2 + (i + n(2)) / 26 * D)}" width="${r2((0.18 + n(3) * 0.4) * D)}" height="${r2((0.003 + n(4) * n(4) * 0.022) * D)}" fill="${n(5) > 0.45 ? '#fff' : n(5) > 0.2 ? '#140C1C' : color}" opacity="${r2(0.12 + n(6) * 0.3)}"/>`;
  }
  const big = `x="${r2(-D)}" y="${r2(-D)}" width="${r2(3 * D)}" height="${r2(3 * D)}"`;
  return `<defs>${blurDef('panA', 0.09 * D * amount, 0.0012 * D * amount, B)}${blurDef('panB', 0.07 * D, 0.0008 * D, B)}</defs>` +
    `<g data-pan="1" transform="${T}"><g filter="url(#panA)"><g transform="rotate(${r2(-angle)} ${cx} ${cy})">${inner(big)}</g></g><g filter="url(#panB)" opacity="${r2(Math.min(1, amount))}" pointer-events="none">${lines}</g></g>`;
}

function sling(p, f, o) {
  const L = 470 * f.power;
  const tail = (len, wide) => 'M' + TAIL.map(([x, y]) => `${r2(-x * len)} ${r2(y * wide)}`).join('L') + 'Z';
  const lines = LINES.map(([a, b, y, w]) => `<path d="M${r2(-a * L)} ${y - w}Q${r2(-a * L + w * 1.6)} ${y} ${r2(-a * L)} ${y + w}L${r2(-b * L)} ${y}Z"/>`).join('');
  const b = blurOf(p), id = o.uid + 'v', haze = b > 0 ? `<defs>${blurDef(id, 95 * b, 9 * b, HERO_BOX)}</defs><path transform="translate(${r2(-70 * b)} 0)" d="${tail(L * 1.25, 1.35)}" fill="${f.color}" filter="url(#${id})"/>` : '';
  return (b > 0 ? smear(p, o, id + 's', 110 * b, 4, 150 * b) : '') + `<g transform="translate(0 18) rotate(${r2(f.dir)})">${haze}<path d="${tail(L, 1)}" fill="${f.color}"/><path d="${tail(L * 0.66, 0.66)}" fill="${CREAM}"/><g fill="${f.color}">${lines}</g></g>`;
}

export const drawFx = (p, o = { uid: 'x' }) => ({ dash, sling, flow }[p.fx?.kind]?.(p, p.fx, o) ?? '');

/** Gövdeyi gidiş yönüne çevirir: taç önde, etek ve kollar geride, boyu uzamış. */
export function poseForSpeed(p) {
  const a = p.fx.dir * DEG, back = (d, side) => [Math.round(-Math.cos(a) * d - Math.sin(a) * side), Math.round(-Math.sin(a) * d + Math.cos(a) * side)];
  let r = p.fx.dir + 90; if (r > 180) r -= 360;
  // Tam yatarsa yüz yere bakar: gövde yolun bir kısmı kadar döner, etek kalanını tamamlar.
  p.rot = Math.round(r * 0.62); p.squash = p.fx.kind === 'dash' ? 0.92 : 0.84;
  p.dress.sway = Math.max(-45, Math.min(45, Math.round(p.rot - r))); p.dress.length = Math.max(1.25, p.dress.length);
  // Taç yönü öne bakınca gövdenin solu, gidişin eksi yanına düşer.
  for (const [k, s] of [['L', -1], ['R', 1]]) Object.assign(p.arms[k], { elbow: back(165, 92 * s), hand: back(265, 74 * s), pinnedTo: null, gloveRot: null, glove: 'open' });
  const see = (p.fx.dir - p.rot) * DEG; p.face.look = [r2(0.9 * Math.cos(see)), r2(0.9 * Math.sin(see))];
}
