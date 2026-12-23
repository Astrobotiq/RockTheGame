// Akımlar: her biri zemin rengi, üç renk dizisi, düzen ve başlık tavrı taşır.
// build() sırası ve sayısı boyuttan bağımsızdır; yalnızca konumlar yatay/dikey tuvale göre değişir.
import { rng } from './art.js';

const I = '#140C1C', C = '#fff8e6', P = '#F1E6C7', R = '#FC1E00', Y = '#FCAE04', B = '#2343c8', L = '#597DCE', T = '#2bb5a6', K = '#ff3d8b', N = '#30346D';

/** a: yatay tuval, b: dikey tuval, c: kütüphane arka planı (başlık yok, odak ortada). */
const G = (type, a, b, c, o = {}) => ({ type, a, b, c: c || a, ...o });
const FOCUS = [[.74, .52], [.5, .63], [.5, .5]];
const full = (type, cols, o = {}) => G(type, ...FOCUS, { full: true, cols, ...o });

// Kurallar: akım başına tek büyük fikir, en çok üç renk, başlığın arkası boş.
// Kahraman pembe, turuncu ve sarı olduğu için arkasına yalnızca soğuk ya da nötr ton gelir.
export const STYLES = [
  { key: 'oyun', label: 'Oyunun kâğıdı', era: 'Oyun içi', about: 'Tek iri keçeli kalem halkası, kâğıda yakın tonda. Oyunun kendi zemini.',
    pals: [{ bg: P, c: ['#dcc992'], t: [I, C, R] }, { bg: '#d5e2ee', c: ['#b3c9dd'], t: [B, C, I] }, { bg: N, c: ['#434891'], t: [C, I, R] }],
    build: (c) => [
      G('dCircle', [.8, .42, .95, .95], [.62, .66, 1, 1], [.5, .5, 1.05, 1.05], { stroke: c[0] })] },
  { key: 'bauhaus', label: 'Bauhaus', era: '1919–1933', about: 'Tek büyük daire ve onu dengeleyen küçük nokta. Oyunun menüsüyle aynı dil.',
    pals: [{ bg: P, c: [L, R, I], t: [I, C, R] }, { bg: '#e6e2da', c: [B, Y, I], t: [I, C, Y] }, { bg: '#1c1f4a', c: ['#3d5fc4', Y, C], t: [C, I, R] }],
    build: (c) => [
      G('circle', [.79, .6, 1.42, 1.42], [.6, .72, 1.42, 1.42], [.5, .62, 1.4, 1.4], { fill: c[0] }),
      G('circle', [.468, .87, .15, .15], [.12, .9, .17, .17], [.2, .74, .24, .24], { fill: c[1] })] },
  { key: 'konstruktivizm', label: 'Konstrüktivizm', era: '1915–1934', about: 'Tuvali kesen tek eğik düzlem. Sapan fırlatışının yönü.',
    pals: [{ bg: P, c: ['#1f2a5c', R], t: [I, C, R] }, { bg: '#e6e2da', c: ['#157a70', I], t: [I, C, '#157a70'] }, { bg: R, c: [P, I], t: [C, I, I] }],
    build: (c) => [full('fPlane', [c[0], c[1]])] },
  { key: 'destijl', label: 'De Stijl', era: '1917–1931', about: 'Bir büyük renk, iki küçük vurgu, gerisi beyaz. Mondrian’ın 1930 düzeni.',
    pals: [{ bg: '#f7f4ec', c: [B, Y, R], t: [I, C, R] }, { bg: '#f7f4ec', c: ['#8fb4e8', R, I], t: [I, C, R] }, { bg: '#f7f4ec', c: ['#d9d6cf', R, B], t: [I, C, B] }],
    build: (c, sd) => [full('fMondrian', c, { seed: sd })] },
  { key: 'kesik', label: 'Kâğıt kesik', era: 'Matisse, 1940’lar', about: 'Tek renk kâğıttan kesilmiş iri bir yaprak. Hayaletin kâğıt görünüşüyle akraba.',
    pals: [{ bg: '#f4eddc', c: [B, R], t: [B, C, R] }, { bg: '#cfe3df', c: ['#0f6b63', '#f4eddc'], t: [I, C, '#0f6b63'] }, { bg: '#23285e', c: ['#4a63c8', '#f4eddc'], t: [C, I, '#4a63c8'] }],
    build: (c) => [
      G('cLeaf', [.965, .5, .72, 1.25], [.93, .72, .72, 1.25], [.84, .5, .85, 1.3], { cols: [c[0]], rot: 16 })] },
  { key: 'brutalizm', label: 'Brütalizm', era: '1950’ler–1970’ler', about: 'Sert ışık alan beton kütleler. Menüdeki “beton ve boya” yönünün betonu; boyası başlıkta.',
    pals: [{ bg: '#d8d5cf', c: ['#d8d5cf', '#c3bfb8', '#a9a59e', '#77736e', R], t: [I, C, R] }, { bg: '#cdd6df', c: ['#cdd6df', '#afbcc9', '#8d9cac', '#5b6877', Y], t: [I, C, Y] }, { bg: '#3a3f55', c: ['#3a3f55', '#4c526c', '#30354a', '#1f2233', R], t: [C, I, R] }],
    build: (c, sd) => [full('fMonument', c.slice(0, 4), { seed: sd })] },
  { key: 'pop', label: 'Pop art', era: '1956–1969', about: 'Kahramanın çevresinde yoğunlaşıp başlığa doğru sönen Ben-Day noktaları.',
    pals: [{ bg: '#8ec5f0', c: ['#4d8fd6', C], t: [C, I, R] }, { bg: '#f4eddc', c: ['#7db4e6', I], t: [R, I, I] }, { bg: '#1c2f8f', c: ['#3f5fd0', Y], t: [Y, I, R] }],
    build: (c) => [full('fHalo', [c[0]])] },
  { key: 'op', label: 'Op art', era: '1960’lar', about: 'Vasarely’nin şişen daması, birbirine yakın iki tonda ve yalnızca kahramanın arkasında.',
    pals: [{ bg: '#2a2f78', c: ['#353b8e'], t: [C, I, R] }, { bg: '#d9e4ec', c: ['#bccfdd'], t: [I, C, R] }, { bg: '#0f6b63', c: ['#157a70'], t: [C, I, Y] }],
    build: (c) => [full('fCheck', [c[0]], { disc: true })] },
  { key: 'psikedelik', label: 'Psikedelik afiş', era: 'San Francisco, 1966', about: 'Kahramandan yayılan tek dalga. Rock konser afişlerinin titreşimi, iki komşu tonda.',
    pals: [{ bg: N, c: ['#30346D', '#454a95'], t: [Y, I, R] }, { bg: '#0f6b63', c: ['#0f6b63', '#1f8f83'], t: [C, I, R] }, { bg: '#4b1f5e', c: ['#4b1f5e', '#6b2f80'], t: [Y, I, K] }],
    build: (c) => [full('fRipple', c, { disc: true })] },
  { key: 'memphis', label: 'Memphis', era: 'Milano, 1981', about: 'Şeritli tek kemer ve zeminle aynı tonda Bacterio deseni. Oyunun şeker dünyasına yakın.',
    pals: [{ bg: '#c3ebe4', c: ['#a5dcd2', C, '#2bb5a6', B], t: [I, C, K] }, { bg: '#cfd6f5', c: ['#b3bdeb', C, B, Y], t: [B, C, K] }, { bg: '#2b2f6b', c: ['#3a3f85', C, T, K], t: [C, I, K] }],
    build: (c, sd) => [full('fBacteria', [c[0]], { seed: sd, disc: true }),
      G('mTube', [.955, .74, .34, .62], [.88, .84, .36, .64], [.8, .7, .5, .9], { cols: [c[1], c[2]] })] },
];

export const styleOf = (key) => STYLES.find((s) => s.key === key) || null;

const KIND = (t) => (/^d[A-Z]/.test(t) ? 'doodle' : ['circle', 'half', 'quarter', 'triangle', 'rect', 'bar', 'arc', 'zigzag', 'halftone', 'grid'].includes(t) ? 'shape' : 'art');

/** Bir akımın verilen tuval için katmanları (kimliksiz). size: {w, h, noTitle}. */
export function buildStyle(st, size) {
  const S = styleOf(st?.key); if (!S) return [];
  const pal = S.pals[st.pal] || S.pals[0], seed = st.seed || 1, R = rng(seed * 7 + 1);
  const slot = size.noTitle ? 'c' : size.w > size.h ? 'a' : 'b';
  // Ölçüler Header yüksekliğine göre yazıldı; diğer tuvallerde alan oranıyla uyarlanır.
  const k = (Math.sqrt(size.w * size.h) / size.h) / 1.463;
  return S.build(pal.c, seed).map((g, si) => {
    const { a, b, c, type, ...o } = g, q = g[slot]; void a; void b; void c;
    const j = seed > 1 && !g.full && si > 0 ? [(R() - .5) * .05, (R() - .5) * .08, (R() - .5) * 24, .88 + R() * .28] : (R(), R(), R(), R(), [0, 0, 0, 1]);
    return { kind: KIND(type), type, si, st: true, locked: true, rot: 0, ...o, x: q[0] + j[0], y: q[1] + j[1], w: (q[2] ?? .4) * k * j[3], h: (q[3] ?? .4) * k * j[3], ...(j[2] ? { rot: (o.rot || 0) + j[2] } : {}) };
  });
}
export const stylePalette = (st) => { const S = styleOf(st?.key); return S ? S.pals[st.pal] || S.pals[0] : null; };
