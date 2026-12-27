// Gelen çizimi yazıya döker: node tools/cizim-tahtasi/oku.js [klasör]   (boşsa en yenisi)
'use strict';
const fs = require('fs'), path = require('path'), { parcalar } = require('./harita');
const kesisir = (a, b, pay = 0) => a[0] - pay < b[2] && a[2] + pay > b[0] && a[1] - pay < b[3] && a[3] + pay > b[1];
const n = x => +x.toFixed(1);

// Kare fırçasını en az dikdörtgene yakın sayıda [x,y,w,h] kutuya toplar.
function dikdortgen(set) {
  const kalan = new Set(set), R = [];
  const sirali = [...set].map(c => c.split(',').map(Number)).sort((a, b) => a[1] - b[1] || a[0] - b[0]);
  for (const [x, y] of sirali) {
    if (!kalan.has(x + ',' + y)) continue;
    let w = 1, h = 1; while (kalan.has(x + w + ',' + y)) w++;
    const dolu = yy => { for (let i = 0; i < w; i++) if (!kalan.has(x + i + ',' + yy)) return false; return true; };
    while (dolu(y + h)) h++;
    for (let i = 0; i < w; i++) for (let j = 0; j < h; j++) kalan.delete(x + i + ',' + (y + j));
    R.push([x, y, w, h]);
  }
  return R;
}
function ozet(g) {
  const S = [`${g.ad} · ${g.tur} · ${n(g.w)} x ${n(g.h)} · kaynak: ${g.kaynak}`], P = g.oda ? parcalar(g.oda) : [];
  if (g.olceksiz) S.push('UYARI: ölçek bilinmiyor, koordinatlar oda birimi değil.');
  if (g.not) S.push('Yazılı not: ' + g.not);
  const h = new Map(); for (const o of g.ogeler) if (o.t === 'hucre') for (const c of o.c) o.k === 'sil' ? h.delete(c) : h.set(c, o.k);
  for (const k of ['zemin', 'asit']) { const R = dikdortgen([...h].filter(e => e[1] === k).map(e => e[0])); if (R.length) S.push(`${k} (kesin): ${JSON.stringify(R)}`); }
  for (const o of g.ogeler) if (o.t === 'damga') S.push(`${o.k}: [${o.x}, ${o.y}]`);
  // Yakın ve aynı renkli çizgiler tek işarettir (ör. çarpının iki kolu).
  const K = [];
  for (const o of g.ogeler) if (o.t === 'cizgi') {
    const xs = o.p.map(p => p[0]), ys = o.p.map(p => p[1]); let y = { k: o.k, s: [o], b: [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)] };
    for (let i = K.length - 1; i >= 0; i--) if (K[i].k === y.k && kesisir(K[i].b, y.b, .5)) { const q = K.splice(i, 1)[0]; y = { k: y.k, s: [...q.s, ...y.s], b: [Math.min(q.b[0], y.b[0]), Math.min(q.b[1], y.b[1]), Math.max(q.b[2], y.b[2]), Math.max(q.b[3], y.b[3])] }; }
    K.push(y);
  }
  for (const y of K) {
    const deg = P.filter(p => kesisir(y.b, p.k)).map(p => p.ad), a = y.s[0].p[0], z = y.s.at(-1).p.at(-1);
    S.push(`${y.k}: x ${n(y.b[0])}..${n(y.b[2])}, y ${n(y.b[1])}..${n(y.b[3])}, ${y.s.length} çizgi, [${n(a[0])}, ${n(a[1])}] -> [${n(z[0])}, ${n(z[1])}]` + (deg.length ? ` · kutusuna giren: ${deg.join(', ')}` : ''));
  }
  return S.join('\n');
}
if (require.main === module) {
  const kok = path.resolve(__dirname, '../../docs/cizimler');
  const d = process.argv[2] ? path.resolve(process.argv[2]) : path.join(kok, fs.readdirSync(kok).filter(f => fs.existsSync(path.join(kok, f, 'cizim.json'))).sort().at(-1) || '');
  console.log(d + '\n' + ozet(JSON.parse(fs.readFileSync(path.join(d, 'cizim.json'), 'utf8'))) + '\nResim: ' + path.join(d, 'resim.png'));
}
module.exports = { ozet, dikdortgen };
