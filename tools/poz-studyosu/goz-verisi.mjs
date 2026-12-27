// Oyundaki göz takibi için kare verisi: node tools/poz-studyosu/goz-verisi.mjs  ->  goz-verisi.json
// Sonra Unity'de "Rock The Game/Barda Kliplerini Üret". Stüdyo pozu değişip şeritler yeniden alınınca tekrar çalıştır.
// eyeX/eyeY: gözlerin barda-durma 0. karesine göre kayması, sprite pikseli (sağa ve YUKARI artı).
import fs from 'node:fs';
import zlib from 'node:zlib';

for (const f of ['core.js', 'sprites.js', 'presets.js']) await import(new URL(`js/${f}`, import.meta.url));
const { Poz, PozPresets, PozSprites } = globalThis;

// preset anahtarı -> Assets/Sprites/Candy/PozStudyosu/barda-<ad>.png
const NAMES = {
  run2: 'kosu-2', run: 'kosu', walk: 'yuruyus', idle: 'durma', jump: 'ziplama', hop: 'yerinde-ziplama',
  chain: 'seri-ziplama', chainB: 'seri-ziplama-obur-ayak', fall: 'dusme', land: 'inis', dash: 'dash', dashUF: 'dash-yukari-capraz', dashU: 'dash-yukari', dashDF: 'dash-asagi-capraz', dashD: 'dash-asagi', crouch: 'comelme',
  climb: 'tirmanma', swingF: 'sallanma-one', swingB: 'sallanma-geri', look: 'bekleme-bakinma', hat: 'bekleme-tac',
  yawn: 'bekleme-esneme', push: 'duvari-itme', skid: 'donus-kaymasi', tired: 'duvarda-yorulma', slide: 'duvardan-kayma',
  sling: 'sapan', edge: 'ucurum-kenari', flip: 'yercekimi-donusu',
};
const STRIPS = new URL('../../Assets/Sprites/Candy/PozStudyosu/', import.meta.url);
const SIZE = 64;

// Stüdyonun dışa aktardığı 8 bit RGBA PNG.
function readPng(url) {
  const d = fs.readFileSync(url), idat = [];
  let w, h;
  for (let o = 8; o < d.length; o += 12 + d.readUInt32BE(o)) {
    const type = d.toString('ascii', o + 4, o + 8), body = d.subarray(o + 8, o + 8 + d.readUInt32BE(o));
    if (type === 'IHDR') { w = body.readUInt32BE(0); h = body.readUInt32BE(4); if (body[8] !== 8 || body[9] !== 6) throw new Error(`${url}: 8 bit RGBA değil`); }
    if (type === 'IDAT') idat.push(body);
  }
  const raw = zlib.inflateSync(Buffer.concat(idat)), stride = w * 4, out = Buffer.alloc(h * stride);
  for (let y = 0; y < h; y++) for (let x = 0; x < stride; x++) {
    const filter = raw[y * (stride + 1)], a = x >= 4 ? out[y * stride + x - 4] : 0, b = y ? out[(y - 1) * stride + x] : 0, c = x >= 4 && y ? out[(y - 1) * stride + x - 4] : 0;
    const q = a + b - c, pa = Math.abs(q - a), pb = Math.abs(q - b), pc = Math.abs(q - c);
    const p = [0, a, b, (a + b) >> 1, pa <= pb && pa <= pc ? a : pb <= pc ? b : c][filter];
    out[y * stride + x] = (raw[y * (stride + 1) + 1 + x] + p) & 255;
  }
  return { w, h, data: out };
}

// Yalnız kafa (taçsız) çizilir: kafa en son boyandığı için her pikseli şeritte aynen durmalı.
const headOnly = { head: PozSprites.head, crown: PozSprites.head.map((r) => '0'.repeat(r.length)) };
const rgb = Poz.PALETTE.map((h) => h && [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16)));
function headFits(png, frame, f, pose) {
  const buf = Poz.paint(f.drape, pose, f.cloth, headOnly, { dress: false, feet: false });
  return buf.every((v, i) => {
    if (!v) return true;
    const o = (Math.floor(i / SIZE) * png.w + frame * SIZE + (i % SIZE)) * 4;
    return rgb[v].every((c, k) => c === png.data[o + k]);
  });
}

// Şerit, presets.js'ten sonra stüdyoda elle ayarlanmış olabilir: o karede kafanın yerini PNG'den bul (preset'e en yakın eşleşme).
function findHead(png, frame, f) {
  const p = f.pose;
  if (headFits(png, frame, f, p)) return { x: Math.round(p.hx + p.lean), y: Math.round(p.hy + 1 - 13 * p.squash), fitted: false };
  let best = null;
  for (let dy = -5; dy <= 5; dy++) for (let dx = -4; dx <= 4; dx++) for (let s = 80; s <= 120; s++) {
    const pose = { ...p, hx: p.hx + dx, hy: p.hy + dy, squash: s / 100 };
    const cost = Math.abs(dx) + Math.abs(dy) + Math.abs(pose.squash - p.squash);
    if (best && cost >= best.cost) continue;
    if (headFits(png, frame, f, pose)) best = { cost, x: Math.round(pose.hx + pose.lean), y: Math.round(Math.round(pose.hy + 1) - 13 * pose.squash), fitted: true };
  }
  return best;
}

// Gözler, app.js'in pixel art önizlemesiyle aynı yerde (draw.js → pixelEyes).
const frames = (key) => Poz.build(PozPresets[key], PozSprites);
const zero = findHead(readPng(new URL('barda-durma.png', STRIPS)), 0, frames('idle')[0]);
const strips = Object.entries(NAMES).map(([preset, name]) => {
  const anim = PozPresets[preset], png = readPng(new URL(`barda-${name}.png`, STRIPS)), built = frames(preset);
  if (png.w !== anim.frames * SIZE || png.h !== SIZE) throw new Error(`barda-${name}: ${png.w / SIZE} kare, preset ${anim.frames}`);
  const heads = built.map((f, i) => {
    const head = findHead(png, i, f);
    if (!head) throw new Error(`barda-${name} kare ${i}: kafa bulunamadı`);
    return head;
  });
  const fitted = heads.flatMap((h, i) => (h.fitted ? [i] : []));
  if (fitted.length) console.log(`barda-${name}: ${fitted.join(', ')}. karelerde kafa preset'ten farklı, yeri PNG'den alındı`);
  return {
    name, preset, fps: anim.fps, loop: anim.loop, frames: anim.frames,
    eyeX: heads.map((h) => (anim.noEyes ? 0 : h.x - zero.x)),
    eyeY: heads.map((h) => (anim.noEyes ? 0 : zero.y - h.y)),
    look: built.map((f) => +f.pose.look.toFixed(2)),
    gaze: built.map((f) => +f.pose.gaze.toFixed(2)),
    lid: built.map((f) => +Poz.clamp(f.pose.lid, 0, 1).toFixed(2)),
  };
});
const missing = Object.keys(PozPresets).filter((k) => !NAMES[k]);
if (missing.length) throw new Error(`Eşlemede olmayan preset: ${missing}`);

const json = `{\n  "strips": [\n${strips.map((s) => `    ${JSON.stringify(s)}`).join(',\n')}\n  ]\n}\n`;
fs.writeFileSync(new URL('goz-verisi.json', import.meta.url), json);
console.log(`${strips.length} şerit yazıldı.`);
