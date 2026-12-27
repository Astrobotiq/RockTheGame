// Küçük QR üretici: yalnız sürüm 4, düzeltme L, bayt kipi, maske 0 (en çok 78 bayt).
'use strict';
const N = 33, DATA = 80, ECC = 20;

function kalan(data) {
  const exp = [], log = [];
  for (let i = 0, x = 1; i < 255; i++) { exp[i] = x; log[x] = i; x <<= 1; if (x > 255) x ^= 0x11d; }
  const mul = (a, b) => (a && b ? exp[(log[a] + log[b]) % 255] : 0);
  let g = [1];
  for (let i = 0; i < ECC; i++) {
    const n = Array(g.length + 1).fill(0);
    g.forEach((c, j) => { n[j] ^= c; n[j + 1] ^= mul(c, exp[i]); });
    g = n;
  }
  const r = [...data, ...Array(ECC).fill(0)];
  for (let i = 0; i < data.length; i++) { const c = r[i]; if (c) g.forEach((v, j) => { r[i + j] ^= mul(v, c); }); }
  return r.slice(data.length);
}

function qr(text) {
  const bytes = [...Buffer.from(text, 'utf8')];
  if (bytes.length > 78) throw new Error('QR için adres uzun');
  let bits = '0100' + bytes.length.toString(2).padStart(8, '0') + bytes.map(b => b.toString(2).padStart(8, '0')).join('') + '0000';
  while (bits.length % 8) bits += '0';
  const data = bits.match(/.{8}/g).map(b => parseInt(b, 2)).slice(0, DATA);
  for (let i = 0; data.length < DATA; i++) data.push(i % 2 ? 0x11 : 0xec);
  const akis = [...data, ...kalan(data)].map(b => b.toString(2).padStart(8, '0')).join('');

  const m = Array.from({ length: N }, () => Array(N).fill(null));
  const koy = (x, y, v) => { if (x >= 0 && y >= 0 && x < N && y < N) m[y][x] = v ? 1 : 0; };
  for (const [cx, cy] of [[3, 3], [N - 4, 3], [3, N - 4]])
    for (let y = -4; y <= 4; y++) for (let x = -4; x <= 4; x++) {
      const d = Math.max(Math.abs(x), Math.abs(y));
      koy(cx + x, cy + y, d !== 2 && d !== 4);
    }
  for (let y = -2; y <= 2; y++) for (let x = -2; x <= 2; x++) koy(26 + x, 26 + y, Math.max(Math.abs(x), Math.abs(y)) !== 1);
  for (let i = 8; i < N - 8; i++) { koy(i, 6, i % 2 === 0); koy(6, i, i % 2 === 0); }
  const f = i => (0x77c4 >> i) & 1; // L, maske 0
  for (let i = 0; i < 6; i++) koy(8, i, f(i));
  koy(8, 7, f(6)); koy(8, 8, f(7)); koy(7, 8, f(8));
  for (let i = 9; i < 15; i++) koy(14 - i, 8, f(i));
  for (let i = 0; i < 8; i++) koy(N - 1 - i, 8, f(i));
  for (let i = 8; i < 15; i++) koy(8, N - 15 + i, f(i));
  koy(8, N - 8, 1);

  let k = 0;
  for (let sag = N - 1, yukari = true; sag > 0; sag -= 2, yukari = !yukari) {
    if (sag === 6) sag = 5;
    for (let s = 0; s < N; s++) {
      const y = yukari ? N - 1 - s : s;
      for (const x of [sag, sag - 1]) if (m[y][x] === null) m[y][x] = (k < akis.length ? +akis[k++] : 0) ^ ((x + y) % 2 === 0 ? 1 : 0);
    }
  }
  return m;
}

const svg = text => {
  const m = qr(text);
  const d = m.flatMap((r, y) => r.map((v, x) => (v ? `M${x + 4} ${y + 4}h1v1h-1z` : ''))).join('');
  return `<svg viewBox="0 0 ${N + 8} ${N + 8}" shape-rendering="crispEdges" role="img" aria-label="Tablet için QR kod"><rect width="100%" height="100%" fill="#fff"/><path d="${d}"/></svg>`;
};
module.exports = { qr, svg };
