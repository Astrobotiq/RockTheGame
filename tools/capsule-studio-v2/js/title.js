// Başlık dizgisi: satırları kutuya göre kendisi böler, her satırı aynı genişliğe yaslar.
import { r2 } from './geom.js';
// Jost Heavy harf genişlikleri (em).
const ADV = {"0":0.681,"1":0.527,"2":0.682,"3":0.643,"4":0.733,"5":0.669,"6":0.697,"7":0.626,"8":0.651,"9":0.697," ":0.3,"!":0.356,"&":0.775,"-":0.226,".":0.329,":":0.329,"?":0.648,"A":0.757,"B":0.696,"C":0.705,"D":0.749,"E":0.619,"F":0.569,"G":0.826,"H":0.808,"I":0.342,"J":0.357,"K":0.74,"L":0.551,"M":0.915,"N":0.799,"O":0.83,"P":0.645,"Q":0.885,"R":0.673,"S":0.648,"T":0.59,"U":0.723,"V":0.757,"W":1.087,"X":0.725,"Y":0.69,"Z":0.642,"Ç":0.705,"Ğ":0.826,"İ":0.342,"Ö":0.83,"Ş":0.648,"Ü":0.723};
const CAP = 0.7, GAP = 0.09;
const adv = (s) => [...s].reduce((a, c) => a + (ADV[c] ?? ADV[c.toLocaleUpperCase('tr')] ?? 0.7), 0);

function layout(lines, W, H) {
  const min = Math.min(...lines.map((l) => W / adv(l)));
  const fs = lines.map((l) => Math.min(W / adv(l), min * 1.75));
  const total = fs.reduce((a, f) => a + f * CAP, 0) + GAP * min * (lines.length - 1);
  const k = Math.min(1, H / total);
  return { lines, fs: fs.map((f) => f * k), gap: GAP * min * k, total: total * k, area: fs.reduce((a, f) => a + f * f * k * k, 0) };
}

/** Kutuyu en iyi dolduran satır bölünmesi. "/" elle satır başıdır. */
export function flow(text, W, H) {
  const t = (text || 'ROCK THE GAME').trim() || 'ROCK THE GAME';
  if (t.includes('/')) return layout(t.split('/').map((s) => s.trim()).filter(Boolean).slice(0, 6), W, H);
  const words = t.split(/\s+/).slice(0, 8); let best = null;
  for (let m = 0; m < 1 << (words.length - 1); m++) {
    const L = [words[0]];
    for (let i = 1; i < words.length; i++) if (m >> (i - 1) & 1) L.push(words[i]); else L[L.length - 1] += ' ' + words[i];
    const r = layout(L, W, H);
    if (!best || r.area > best.area * 1.001) best = r;
  }
  return best;
}

export function drawTitle(l, W, H, esc) {
  const f = flow(l.text, W, H), base = Math.min(...f.fs);
  let y = -f.total / 2; const rows = f.lines.map((s, i) => { y += f.fs[i] * CAP; const r = `<text x="0" y="${r2(y)}" font-size="${r2(f.fs[i])}">${esc(s)}</text>`; y += f.gap; return r; }).join('');
  const depth = base * (l.depth ?? 0), steps = depth > 0.5 ? Math.min(14, Math.max(3, Math.ceil(depth / 2.5))) : 0;
  const sw = l.stroke && l.stroke !== 'none' ? base * 0.13 : 0, ext = l.ext || '#FC1E00';
  let o = '';
  // Blok gölge: kontur dahil tüm silüet kademeli kayar.
  for (let i = steps; i > 0; i--) o += `<g transform="translate(${r2(depth * i / steps)} ${r2(depth * i / steps)})" fill="${ext}" stroke="${ext}" stroke-width="${r2(sw)}">${rows}</g>`;
  if (sw) o += `<g fill="${l.stroke}" stroke="${l.stroke}" stroke-width="${r2(sw)}">${rows}</g>`;
  o += `<g fill="${l.fill || '#140C1C'}">${rows}</g>`;
  return `<g text-anchor="middle" font-family="Jost Heavy, Jost, Arial Black, sans-serif" font-weight="800" stroke-linejoin="round"${l.skew ? ` transform="skewY(${r2(-l.skew)})"` : ''}>${o}</g>`;
}
