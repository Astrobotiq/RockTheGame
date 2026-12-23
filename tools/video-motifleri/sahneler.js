// Videolar için hareketli parçalar: geçiş, alt/üst dolgu, karakterli kısa gösteri.
// Karakter ve kafa çizimi Kapsül Stüdyosu 2'den gelir; palet oyunun menüsünden (beton, mürekkep, halkalar).
import { drawHero } from '../capsule-studio-v2/js/candy-draw.js';
import { drawHead } from '../capsule-studio-v2/js/head.js';
import { defaultPose, applyExpression } from '../capsule-studio-v2/js/rig.js';

export const W = 1080, H = 1920, FPS = 60;
const INK = '#140C1C', CREAM = '#fff8e6', RED = '#FC1E00', AMBER = '#FCAE04', COBALT = '#2343c8';
const TAU = Math.PI * 2, clamp = (x, a = 0, b = 1) => Math.min(b, Math.max(a, x)), mix = (a, b, t) => a + (b - a) * t;
const seg = (t, a, b) => clamp((t - a) / (b - a));
const outCubic = (u) => 1 - (1 - u) ** 3, inQuad = (u) => u * u;
const back = (u) => 1 + 2.7 * (u - 1) ** 3 + 1.7 * (u - 1) ** 2;
/** Çarpma sonrası sönen titreşim: 0'da 1, sonra 0'a iner. */
const ring = (d, f = 5, k = 9) => (d < 0 ? 0 : Math.exp(-k * d) * Math.cos(TAU * f * d));
const bump = (u) => (u <= 0 || u >= 1 ? 0 : 4 * u * (1 - u));
const rng = (s) => () => (s = (s * 16807) % 2147483647) / 2147483647;
const F = (n) => Math.round(n * 100) / 100;

/* ---------- Parçalar ---------- */
const rect = (x, y, w, h, fill, extra = '') => `<rect x="${F(x)}" y="${F(y)}" width="${F(Math.max(0, w))}" height="${F(Math.max(0, h))}" fill="${fill}" ${extra}/>`;
const inked = `stroke="${INK}" stroke-width="9" stroke-linejoin="round"`;
const RINGS = [['#4A74CB', 1], ['#6FB4E8', .77], ['#E08A86', .57], ['#2A9D98', .5], [CREAM, .43], ['#8A8A22', .34], [AMBER, .27], [RED, .17], ['#FFE14D', .08]];
function rings(cx, cy, R, t, pulse = 0) {
  return RINGS.map(([c, k], i) => { const a = t * TAU / 3 + i * .5, w = R * .012 * i; return `<circle cx="${F(cx + Math.cos(a) * w)}" cy="${F(cy + Math.sin(a) * w)}" r="${F(R * k * (1 + pulse * .1 * Math.sin(i * 1.1 + 1)))}" fill="${c}" ${i < 2 ? `stroke="${INK}" stroke-width="7"` : ''}/>`; }).join('');
}
/** Kalıp izli beton duvar */
function concrete() {
  let o = rect(0, 0, W, H, '#CDC9BC');
  for (let y = 60; y < H; y += 124) o += rect(0, y, W, 4, '#B9B5A7') + rect(0, y + 4, W, 3, '#DDDACF');
  return o;
}
/** Beton blok: ön yüz, ışıklı üst, gölgeli yan, kalıp delikleri */
function slab(x, y, w, h, [face, top, side]) {
  const holes = [.24, .76].map((k) => `<circle cx="${F(x + w * k)}" cy="${F(y + 92)}" r="9" fill="${INK}" opacity=".32"/>`).join('');
  return rect(x, y, w, h, face) + rect(x + w * .86, y, w * .14, h, side) + rect(x, y, w, 26, top) + holes + rect(x, y, w, h, 'none', inked);
}
const GREY = [['#A9A597', '#C6C2B5', '#8C887B'], ['#979386', '#B5B1A3', '#7B776B'], ['#B8B4A6', '#D5D1C5', '#99958A']], GOLD = [AMBER, '#FFD04A', '#D98A10'];

const place = (x, y, s, inner) => `<g transform="translate(${F(x)} ${F(y)}) scale(${s})">${inner}</g>`;
/** hands: tuval koordinatında el noktaları ya da null */
function hero(uid, x, y, s, o) {
  const p = defaultPose('idle'); applyExpression(p, o.exp || 'calm');
  Object.assign(p, { rot: o.rot || 0, squash: o.squash || 1 }); p.dress.sway = o.sway || 0; p.crown.rot = o.crown || 0;
  if (o.look) p.face.look = o.look; if (o.blink) { p.face.lidTop = .8; p.face.lidBottom = 0; p.colors.eye = '#d93bbb'; }
  for (const k of ['L', 'R']) if (o[k]) Object.assign(p.arms[k], o[k]);
  for (const k of ['L', 'R']) if (o.at?.[k]) { const h = [(o.at[k][0] - x) / s, (o.at[k][1] - y) / s]; p.arms[k].hand = h; const b = o.bow?.[k] ?? 0; p.arms[k].elbow = [h[0] / 2 + b, (h[1] + 62) / 2]; }
  return place(x, y, s, drawHero(p, { uid }));
}
/** Alt noktası (x, y) olan kafa; sq ezilme, flip sola bakış */
function head(uid, x, y, s, { exp = 'calm', look = [0, 0], sq = 1, flip, blink, rot = 0, mouth } = {}) {
  const p = defaultPose('idle'); applyExpression(p, exp); p.face.look = look; p.face.eyeGap = 0; if (mouth) p.face.mouth = mouth; if (blink) p.face.lidTop = .8; p.crown.on = true;
  return `<g transform="translate(${F(x)} ${F(y)}) scale(${F(s * (flip ? -1 : 1) / sq * 1) } ${F(s * sq)}) rotate(${F(rot)}) translate(0 -76)">${drawHead(p, uid)}</g>`;
}
const blinkAt = (t, off, per) => ((t + off) % per) < .11;
/** Menüdeki logo gibi: düz kırmızı, mürekkep blok gölge */
const logo = (x, y, size, txt, fill = RED, d = size * .07, extra = '') => {
  const T = (dx, dy, c, st = '') => `<text x="${F(x + dx)}" y="${F(y + dy)}" font-family="JostH" font-size="${size}" fill="${c}" ${st} ${extra}>${txt}</text>`;
  let o = ''; for (let i = d; i > 0; i -= 3) o += T(i, i, INK, `stroke="${INK}" stroke-width="6" stroke-linejoin="round"`);
  return o + T(0, 0, fill, `stroke="${INK}" stroke-width="6" stroke-linejoin="round" paint-order="stroke"`);
};

/* ---------- 1. Geçiş: kafa yağmuru ---------- */
const FACES = ['happy', 'surprised', 'calm', 'smug', 'shout', 'worried'];
const HS = 2.55, SW = 260 * HS, SH = 300 * HS;
const R0 = rng(4711), HEADS = [];
for (let row = 0; row < 11; row++) for (let i = 0; i < 6; i++) HEADS.push({
  row, x: -60 + i * 250 + (row % 2) * 125 + (R0() - .5) * 26, y: H + 40 - row * 212 + (R0() - .5) * 20, rot: (R0() - .5) * .7, flip: R0() < .5,
  land: 13 + row * .85 + R0() * 2.4, go: 27 + row * .8 + R0() * 2.4, face: Math.floor(R0() * FACES.length),
});
const FALL = 9;
export const CUT = 24; // bu karede ekran tamamen kapalı: sahne burada değişir
export const spriteSvgs = () => FACES.map((e, i) => `<g transform="translate(${SW / 2} ${SH * .64}) scale(${HS})">${(() => { const p = defaultPose('idle'); applyExpression(p, e); p.face.eyeGap = 0; p.crown.on = true; return drawHead(p, 's' + i); })()}</g>`);
export const spriteSize = [SW, SH];
function drawRain(g, f, sprites) {
  for (const h of HEADS) {
    if (f < h.land - FALL) continue;
    const u = clamp((f - h.land + FALL) / FALL), d = Math.max(0, f - h.land) / FPS, out = Math.max(0, f - h.go);
    const y = h.y - (1 - u * u) * (H + 700) + 17 * out * out; if (y > H + 460) continue;
    const q = u < 1 ? 1.12 : out ? 1 + Math.min(.16, out * .02) : 1 - .13 * ring(d, 4.5, 8);
    g.save(); g.translate(h.x, y); g.rotate(h.rot + out * .015 * (h.flip ? 1 : -1)); g.scale((h.flip ? -1 : 1) * (2 - q), q);
    g.drawImage(sprites[h.face], -SW / 2, -SH * .64, SW, SH); g.restore();
  }
}

/* ---------- 2. Dolgu: beton sahne, halkaya asılı Barda, seyirci kafalar ---------- */
export const WIN = { y: 560, h: 810 };
const HIT = 3; // vurgu anı (sn)
function filler(t) {
  const a = t - HIT, node = [862, 165], pulse = ring(a, 3, 4);
  let bg = concrete() + rings(...node, 345, t, pulse * .9) + rect(62, 0, 20, WIN.y, INK);
  bg += rect(0, WIN.y - 20, W, WIN.h + 40, INK);
  // Barda: halkanın ortasına asılı, oyunu izliyor
  const cheer = seg(a, 0, .12) * (1 - seg(a, 1.15, 1.45)), th = (8 * Math.sin(t * TAU / 3) + 9 * cheer * Math.sin(a * 9)) * Math.PI / 180, L = 292 - 46 * bump(a / .5);
  const x = node[0] + Math.sin(th) * L, y = node[1] + Math.cos(th) * L, gaze = Math.sin(t * TAU / 6 + 1);
  let fg = hero('b', x, y, 1.12, {
    rot: -th * 180 / Math.PI * .9, sway: -16 * Math.cos(t * TAU / 3) - 20 * cheer * Math.cos(a * 9), squash: 1 - .1 * ring(a, 4, 6), crown: 8 * pulse,
    exp: cheer > .5 ? 'happy' : 'calm', look: cheer > .5 ? [-.3, .5] : [-.75 + .35 * gaze, .85], blink: blinkAt(t, .4, 3) && cheer < .1,
    at: { L: node }, bow: { L: -58 }, L: { glove: 'fist' },
    R: { hand: [mix(104, 128, cheer), mix(118 + 6 * Math.sin(t * TAU / 3), -96 + 22 * Math.sin(a * 16), cheer)], elbow: [mix(92, 132, cheer), mix(92, 6, cheer)], glove: 'open' },
  });
  // Beton basamaklar ve seyirciler
  const cols = [[1655, GREY[0]], [1585, GREY[1]], [1725, GOLD], [1600, GREY[2]], [1680, GREY[0]]], w = W / 5;
  const order = [2, 1, 3, 0, 4]; // vurgu ortadan yanlara yayılır
  cols.forEach(([top, c], i) => {
    const d = a - order.indexOf(i) * .045, up = -78 * bump(d / .42), ty = top + up, cx = (i + .5) * w;
    const jump = 190 * bump((d - .16) / .5), land = ring(d - .66, 4.5, 7), breathe = .018 * Math.sin(t * TAU / 2 + i * 1.7), sq = clamp(1 + breathe - .2 * land - .16 * bump(d / .16) + .1 * bump((d - .16) / .3), .7, 1.2);
    const on = d > .1 && d < 1.3;
    if (i === 2) { // Bauhaus topu: sürekli küçük zıplama
      const r = 74, u = (t % 1) , b = 46 * bump(u) + jump * 1.1, s = 1 - .13 * (b < 4 ? 1 : 0);
      fg += `<g transform="translate(${cx} ${F(ty - b)}) scale(${F(2 - s)} ${F(s)})"><circle cy="${-r}" r="${r}" fill="${RED}" ${inked}/><path d="M0 ${-2 * r}A${r} ${r} 0 0 1 0 0Z" fill="#B81500"/><circle cy="${-r}" r="${r}" fill="none" ${inked}/></g>`;
    } else {
      const flip = i > 2, gx = (flip ? -1 : 1) * (.35 * gaze) + .25;
      fg += head('k' + i, cx - (flip ? -8 : 8), ty - jump, 1.04, { exp: on ? (i % 3 ? 'happy' : 'surprised') : 'calm', mouth: on ? undefined : (i === 1 ? 'cat' : i === 4 ? 'oh' : 'smile'), look: [gx, -.9], sq, flip, rot: (flip ? -1 : 1) * 5 * Math.sin(t * TAU / 3 + i), blink: !on && blinkAt(t, i * .73, 3) });
    }
    fg += slab(i * w, ty, w, H - ty + 90, c);
  });
  return [bg, { clear: [0, WIN.y, W, WIN.h] }, fg];
}
const sampleText = () => [logo(112, 330, 74, 'two hands.', RED, 9) + logo(112, 420, 74, 'two hooks.', RED, 9)];

/* ---------- 3. Gösteri: Bauhaus şekilleri, beton, Barda, isim ---------- */
const FLOOR = 1430, NODE = [560, 500], START = [270, 866], ARM = Math.hypot(NODE[0] - START[0], NODE[1] - START[1]), TH0 = Math.atan2(START[0] - NODE[0], START[1] - NODE[1]);
const TS = 430, BASE = 1330; let glyph = null; // harf genişlikleri: main.js ölçer
export const setGlyphs = (m) => { glyph = m; };
export const TITLE_SIZE = TS;
// Vuruşlar 120 BPM ızgarasında (0,25 sn = yarım vuruş); ses.js aynı listeyi okur.
export const SHOW = { square: .5, tri: .75, circle: 1, land: 1.25, ringIn: 1.75, grab: 2.25, kick: 2.75, release: 3.25, title: 3.25, top: 4, sub: 4.25, end: 6 };
function show(t) {
  const E = SHOW, S = 1.38, feet = 146 * S;
  const shake = 15 * (ring(t - E.square, 9, 13) + ring(t - E.land, 9, 12) * .8 + ring(t - E.top, 9, 12)) ;
  let o = '';
  // beton basamaklar arkada
  [[760, 620, 0], [890, 900, 1], [1020, 1180, 2]].forEach(([x, h, i]) => { const u = outCubic(seg(t, .1 + i * .08, .46 + i * .08)); /* beton yaylanmaz */ o += slab(x, FLOOR - (h - 260) * u + inQuad(seg(t, E.title - .1 + i * .04, E.title + .24 + i * .04)) * 1000, 134, h, GREY[i]); });
  // halka
  const rg = back(seg(t, E.ringIn, E.ringIn + .26)) * (1 + .06 * ring(t - E.grab, 6, 8)), big = outCubic(seg(t, E.release, E.release + .4));
  if (rg > 0) o += rings(mix(NODE[0], 380, big), mix(NODE[1], 560, big), mix(300, 360, big) * rg, t, ring(t - E.top, 3, 5));
  // çizgiler
  o += rect(70, 0, 22, H * outCubic(seg(t, 0, .26)), INK);
  // üçgen, kare, daire
  const hop = (d) => 46 * bump((t - E.land - d) / .26), leave = inQuad(seg(t, E.title - .05, E.title + .22)) * 760;
  const tr = back(seg(t, E.tri, E.tri + .22));
  o += `<g transform="translate(560 ${F(FLOOR - hop(.05) + leave)}) scale(1 ${F(Math.max(.001, tr))})"><path d="M-150 0L0-330L150 0Z" fill="${RED}" ${inked}/><path d="M0-330L150 0H40Z" fill="#B81500"/><path d="M-150 0L0-330L150 0Z" fill="none" ${inked}/></g>`;
  const sqf = inQuad(seg(t, E.square - .22, E.square)), sqs = 1 - .16 * ring(t - E.square, 5, 10) - .14 * ring(t - E.land, 5, 9);
  const sqTop = 350; // karenin boyu
  o += `<g transform="translate(270 ${F(FLOOR - (1 - sqf) * 1700 + leave)}) scale(${F(2 - sqs)} ${F(sqs)})">${rect(-175, -sqTop, 350, sqTop, AMBER)}${rect(105, -sqTop, 70, sqTop, '#D98A10')}${rect(-175, -sqTop, 350, sqTop, 'none', inked)}</g>`;
  const ci = outCubic(seg(t, E.circle - .4, E.circle + .05)), k = Math.max(0, t - E.kick), cx = mix(1400, 775, ci) + 1900 * k, cy = FLOOR - 165 - hop(.1) - 1500 * k + 2600 * k * k;
  if (cx < 1400) o += `<g transform="translate(${F(cx)} ${F(cy)}) rotate(${F((cx - 775) / 165 * 57.3)})"><circle r="165" fill="${COBALT}" ${inked}/><path d="M0-165A165 165 0 0 1 0 165Z" fill="${CREAM}"/><circle r="165" fill="none" ${inked}/></g>`;
  // isim
  let xx = 0; const kTop = BASE - (glyph?.kUp || 330);
  const total = glyph ? glyph.w.reduce((p, q) => p + q, 0) : 900, x0 = 540 - total / 2 + 4, kx = x0 + total - (glyph?.w[3] || 200) * .52;
  if (t > E.title) [...'rock'].forEach((c, i) => {
    const u = back(seg(t, E.title + i * .05, E.title + .28 + i * .05)), hit = i === 3 ? ring(t - E.top, 5, 8) : .35 * ring(t - E.top - .03 * (3 - i), 5, 8), sq = 1 - .13 * hit;
    o += `<g transform="translate(${F(x0 + xx)} ${F(BASE + (1 - u) * 900)}) scale(1 ${F(sq)})">${logo(0, 0, TS, c, RED, 30)}</g>`; xx += glyph ? glyph.w[i] : 225;
  });
  // zemin
  o += rect(0, FLOOR, W, H - FLOOR, '#B8B4A6');
  for (let y = FLOOR + 110; y < H; y += 124) o += rect(0, y, W, 4, '#A19D90') + rect(0, y + 4, W, 3, '#CDC9BC');
  o += rect(W * (1 - outCubic(seg(t, .08, .34))), FLOOR - 4, W, 24, INK);
  const su = back(seg(t, E.sub, E.sub + .2)); if (t > E.sub) o += `<g transform="translate(${F(mix(-700, x0 + 6, su))} 1600)">${`<text font-family="JostH" font-size="128" fill="${INK}">the game</text>`}</g>`;
  // Barda
  const top = FLOOR - sqTop - feet; let x = START[0], y = top, h = { exp: 'calm', look: [.4, .2] };
  const settle = ring(t - E.land, 4.5, 7), idleL = { hand: [-92, 128], elbow: [-74, 100] }, idleR = { hand: [96, 128], elbow: [78, 100] };
  if (t < E.land) { const u = seg(t, E.land - .28, E.land); y = mix(-500, top, inQuad(u)); h = { exp: 'surprised', look: [.2, .9], squash: .88, L: { hand: [-120, -110], elbow: [-120, -10] }, R: { hand: [125, -110], elbow: [120, -10] } }; }
  else if (t < E.grab) {
    const up = seg(t, E.ringIn, E.ringIn + .1), rch = outCubic(seg(t, E.grab - .16, E.grab)), wind = seg(t, E.grab - .3, E.grab - .16) * (1 - rch), s0 = [x + 96 * S, y + 128 * S];
    y += 50 * clamp(settle, -.2, 1) + 26 * wind; h = { exp: up > .5 ? 'surprised' : 'calm', look: [mix(.2, .8, up), mix(.3, -.9, up)], squash: 1 + .24 * settle + .1 * wind, sway: 10 * settle, crown: 12 * settle, L: idleL, R: { ...idleR, glove: 'open' }, blink: t > 1.56 && t < 1.67 };
    if (rch > 0) h.at = { R: [mix(s0[0], NODE[0], rch), mix(s0[1], NODE[1], rch)] };
  } else if (t < E.release) {
    const u = seg(t, E.grab, E.release), e = (1 - Math.cos(Math.PI * u)) / 2, a = mix(TH0, -TH0 * 1.08, e), v = Math.sin(Math.PI * u), l = mix(ARM * 1, ARM * .96, v);
    x = NODE[0] + Math.sin(a) * l; y = NODE[1] + Math.cos(a) * l; // kalkış noktası karenin üstü
    y = mix(top, y, seg(u, 0, .25));
    h = { exp: 'happy', look: [1, 0], rot: -a * 57.3 * .8, sway: 46 * v, squash: 1 - .06 * v, crown: -12 * v, at: { R: NODE }, bow: { R: 26 }, R: { glove: 'fist' }, L: { hand: [-150, 60 + 40 * v], elbow: [-100, 70], glove: 'palm' } };
  } else {
    const a = -TH0 * 1.08, p0 = [NODE[0] + Math.sin(a) * ARM, NODE[1] + Math.cos(a) * ARM], u = seg(t, E.release, E.top), ty = kTop - feet + 10, wv = seg(t, E.top + .2, E.top + .34), ld = ring(t - E.top, 4.5, 7);
    x = mix(p0[0], kx, u); y = mix(p0[1], ty, u) - 430 * bump(u);
    if (u < 1) h = { exp: 'shout', look: [.6, .3], rot: -a * 57.3 * .8 * (1 - u) + 360 * u * u * (3 - 2 * u), sway: -24, squash: .94, L: { hand: [-128, 10], elbow: [-110, 60] }, R: { hand: [130, 10], elbow: [110, 60] } };
    else { y += 42 * clamp(ld, -.2, 1) + 6 * Math.sin((t - E.top) * TAU / .9) * wv;
      h = { exp: 'happy', look: [-.2, .1], squash: 1 + .22 * ld, crown: 12 * ld, sway: 10 * ld, rot: -5 * wv, blink: t > 5.1 && t < 5.21, L: { hand: [mix(-92, -136, wv), mix(128, -112, wv) ], elbow: [mix(-74, -128, wv), mix(100, 6, wv)], glove: 'open', gloveRot: wv > .5 ? -100 + 26 * Math.sin((t - E.top) * 15) : null }, R: { hand: [92, 74], elbow: [104, 78], glove: 'fist' } }; }
  }
  const heroS = t > E.land - .3 ? hero('b', x, y, S, h) : '';
  return [concrete() + `<g transform="translate(0 ${F(shake)})">${o}${heroS}</g>`];
}

/* ---------- Liste ---------- */
export const SCENES = {
  gecis: { frames: 54, blur: 16, rain: drawRain },
  dolgu: { frames: 6 * FPS, layers: (f) => filler(f / FPS) },
  yazi: { frames: 1, layers: sampleText },
  gosteri: { frames: Math.round(SHOW.end * FPS), layers: (f) => show(f / FPS) },
};
