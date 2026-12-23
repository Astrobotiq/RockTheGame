// Kütüphane: oyun node'ları, Bauhaus/brütalist şekiller, titrek doodle'lar.
// drawItem(layer, H): merkez (0,0), boyut w*H × h*H piksel. Hepsi vektör.
import { r2 } from './geom.js';
import { ART_LIBRARY, drawArt } from './art.js';

export const HOOK_RINGS = ['#ffd23a', '#f4462a', '#ff8a2a', '#9fb83a', '#2bb5a6', '#fff8e6'];
export const PALETTE = ['#F1E6C7', '#140C1C', '#FC1E00', '#FCAE04', '#597DCE', '#97338A', '#FF6736', '#2bb5a6', '#ff3d8b', '#2343c8', '#30346D', '#fff8e6'];
const INK = '#1d1a24';

export const LIBRARY = [
  { group: 'Oyun', kind: 'node', type: 'hookNode', label: 'Kanca node', defaults: { w: 0.2, h: 0.2 } },
  { group: 'Oyun', kind: 'node', type: 'spiral', label: 'Spiral', defaults: { w: 0.2, h: 0.2 } },
  { group: 'Oyun', kind: 'node', type: 'spiralReverse', label: 'Ters spiral', defaults: { w: 0.2, h: 0.2 } },
  { group: 'Oyun', kind: 'node', type: 'voidSpikes', label: 'Boşluk + diken', defaults: { w: 0.9, h: 0.25 } },
  { group: 'Bauhaus', kind: 'shape', type: 'circle', label: 'Daire', defaults: { w: 0.5, h: 0.5, fill: '#597DCE' } },
  { group: 'Bauhaus', kind: 'shape', type: 'half', label: 'Yarım daire', defaults: { w: 0.5, h: 0.25, fill: '#FC1E00' } },
  { group: 'Bauhaus', kind: 'shape', type: 'quarter', label: 'Çeyrek', defaults: { w: 0.35, h: 0.35, fill: '#FCAE04' } },
  { group: 'Bauhaus', kind: 'shape', type: 'triangle', label: 'Üçgen', defaults: { w: 0.4, h: 0.35, fill: '#FCAE04' } },
  { group: 'Bauhaus', kind: 'shape', type: 'rect', label: 'Kare', defaults: { w: 0.35, h: 0.35, fill: '#FC1E00' } },
  { group: 'Bauhaus', kind: 'shape', type: 'bar', label: 'Çubuk', defaults: { w: 0.9, h: 0.045, fill: '#140C1C' } },
  { group: 'Bauhaus', kind: 'shape', type: 'arc', label: 'Yay', defaults: { w: 0.4, h: 0.4, fill: 'none', stroke: '#140C1C' } },
  { group: 'Bauhaus', kind: 'shape', type: 'zigzag', label: 'Zikzak', defaults: { w: 0.45, h: 0.12, fill: 'none', stroke: '#97338A' } },
  { group: 'Bauhaus', kind: 'shape', type: 'halftone', label: 'Halftone', defaults: { w: 0.4, h: 0.4, fill: '#140C1C' } },
  { group: 'Bauhaus', kind: 'shape', type: 'grid', label: 'Izgara', defaults: { w: 0.4, h: 0.4, fill: 'none', stroke: '#140C1C' } },
  { group: 'Doodle', kind: 'doodle', type: 'dCircle', label: 'Daire karalama', defaults: { w: 0.22, h: 0.22, stroke: '#FCAE04' } },
  { group: 'Doodle', kind: 'doodle', type: 'dTriangle', label: 'Üçgen karalama', defaults: { w: 0.2, h: 0.2, stroke: '#2bb5a6' } },
  { group: 'Doodle', kind: 'doodle', type: 'dZigzag', label: 'Zikzak karalama', defaults: { w: 0.3, h: 0.1, stroke: '#ff3d8b' } },
  { group: 'Doodle', kind: 'doodle', type: 'dSquare', label: 'Kare karalama', defaults: { w: 0.2, h: 0.2, stroke: '#FC1E00' } },
  ...ART_LIBRARY,
];

const n = (v) => r2(v);

function hookNode(R) {
  const k = R / 34;
  const radii = [6.5, 12.5, 18.5, 24, 29, 34];
  const rings = radii.map((r, i) => [r, HOOK_RINGS[i]]).reverse()
    .map(([r, c]) => `<circle r="${n(r * k)}" fill="${c}"/>`).join('');
  return `<circle r="${n(54 * k)}" fill="url(#nodeGlow)"/>${rings}` +
    `<circle r="${n(34 * k)}" fill="none" stroke="${INK}" stroke-width="${n(2.5 * k)}" opacity=".7"/>` +
    `<circle cx="${n(-2 * k)}" cy="${n(-3 * k)}" r="${n(2.5 * k)}" fill="#fff"/>`;
}

function spiral(R) {
  const turns = 3, steps = 140, rmax = R * 0.82;
  let d = '';
  for (let i = 0; i <= steps; i++) {
    const t = i / steps, a = t * turns * Math.PI * 2, r = rmax * (0.14 + 0.86 * t);
    d += (i ? 'L' : 'M') + n(Math.cos(a) * r) + ' ' + n(Math.sin(a) * r);
  }
  return `<circle r="${n(R)}" fill="#eeeac7" stroke="${INK}" stroke-width="${n(R * 0.05)}"/>` +
    `<path d="${d}" fill="none" stroke="#2343c8" stroke-width="${n(R * 0.07)}" stroke-linecap="round"/>` +
    `<circle r="${n(R * 0.12)}" fill="#2343c8"/>`;
}

function spiralReverse(R) {
  let wings = '';
  for (let i = 0; i < 5; i++) {
    const a0 = (i * 72) * Math.PI / 180;
    const pt = (a, r) => n(Math.cos(a0 + a) * r) + ' ' + n(Math.sin(a0 + a) * r);
    // Merkezde sivri, dışa doğru açılan ve ~110° burulan kama.
    wings += `<path d="M0 0Q${pt(0.55, R * 0.55)} ${pt(1.15, R * 0.95)}L${pt(1.75, R * 0.95)}Q${pt(0.9, R * 0.45)} 0 0Z" fill="#04586c"/>`;
  }
  return `<circle r="${n(R)}" fill="#f1e6c7" stroke="${INK}" stroke-width="${n(R * 0.05)}"/>${wings}`;
}

function voidSpikes(W, H) {
  const x0 = -W / 2, y0 = -H / 2;
  let spikes = `M${n(x0)} ${n(y0 + H * 0.3)}`;
  const count = Math.max(6, Math.round(W / (H * 0.35)));
  for (let i = 0; i < count; i++) {
    const xa = x0 + (i + 0.5) * W / count, xb = x0 + (i + 1) * W / count;
    spikes += `L${n(xa)} ${n(y0)}L${n(xb)} ${n(y0 + H * 0.3)}`;
  }
  spikes += `L${n(-x0)} ${n(-y0)}L${n(x0)} ${n(-y0)}Z`;
  return `<path d="${spikes}" fill="#4b3a9e" stroke="#7a62d8" stroke-width="3" filter="url(#fuzz)"/>` +
    `<rect x="${n(x0)}" y="${n(y0 + H * 0.3)}" width="${n(W)}" height="${n(H * 0.7)}" fill="url(#voidGrad)"/>`;
}

function shape(l, W, H) {
  const fill = l.fill || 'none', st = l.stroke || 'none';
  const sw = n(Math.max(2, Math.min(W, H) * 0.06));
  const a = `fill="${fill}" stroke="${st}" stroke-width="${st === 'none' ? 0 : sw}" stroke-linejoin="round"`;
  const x0 = n(-W / 2), y0 = n(-H / 2), x1 = n(W / 2), y1 = n(H / 2);
  switch (l.type) {
    case 'circle': return `<ellipse rx="${n(W / 2)}" ry="${n(H / 2)}" ${a}/>`;
    case 'half': return `<path d="M${x0} ${y1}A${n(W / 2)} ${n(H)} 0 0 1 ${x1} ${y1}Z" ${a}/>`;
    case 'quarter': return `<path d="M${x0} ${y1}L${x0} ${y0}A${n(W)} ${n(H)} 0 0 1 ${x1} ${y1}Z" ${a}/>`;
    case 'triangle': return `<path d="M${x0} ${y1}L0 ${y0}L${x1} ${y1}Z" ${a}/>`;
    case 'rect': case 'bar': return `<rect x="${x0}" y="${y0}" width="${n(W)}" height="${n(H)}" ${a}/>`;
    case 'arc': return `<path d="M${x0} ${y1}A${n(W)} ${n(H)} 0 0 1 ${x1} ${y0}" fill="none" stroke="${l.stroke || l.fill || INK}" stroke-width="${sw}" stroke-linecap="butt"/>`;
    case 'zigzag': {
      let d = `M${x0} ${y1}`; const k = 6;
      for (let i = 1; i <= k; i++) d += `L${n(-W / 2 + i * W / k)} ${i % 2 ? y0 : y1}`;
      return `<path d="${d}" fill="none" stroke="${l.stroke || l.fill || INK}" stroke-width="${sw}" stroke-linejoin="miter"/>`;
    }
    case 'halftone': {
      let s = ''; const cols = 9, rows = Math.max(2, Math.round(9 * H / W)), cw = W / cols, ch = H / rows;
      for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) {
        const t = (i + j) / (cols + rows - 2);
        s += `<circle cx="${n(-W / 2 + (i + 0.5) * cw)}" cy="${n(-H / 2 + (j + 0.5) * ch)}" r="${n(Math.min(cw, ch) * 0.48 * (0.15 + 0.85 * t))}"/>`;
      }
      return `<g fill="${fill === 'none' ? INK : fill}">${s}</g>`;
    }
    case 'grid': {
      let d = ''; const k = 6;
      for (let i = 0; i <= k; i++) d += `M${n(-W / 2 + i * W / k)} ${y0}V${y1}M${x0} ${n(-H / 2 + i * H / k)}H${x1}`;
      return `<path d="${d}" fill="none" stroke="${l.stroke || l.fill || INK}" stroke-width="${n(sw * 0.35)}"/>`;
    }
  }
  return '';
}

function doodle(l, W, H) {
  const st = l.stroke || '#FCAE04', sw = n(Math.max(3, Math.min(W, H) * 0.09));
  const a = `fill="none" stroke="${st}" stroke-width="${sw}" stroke-linecap="round" stroke-linejoin="round" filter="url(#wob)"`;
  const x0 = n(-W / 2), y0 = n(-H / 2), x1 = n(W / 2), y1 = n(H / 2);
  switch (l.type) {
    case 'dCircle': return `<path d="M${n(W * 0.42)} ${n(-H * 0.12)}A${n(W * 0.44)} ${n(H * 0.44)} 0 1 1 ${n(W * 0.3)} ${n(-H * 0.32)}" ${a}/>`;
    case 'dTriangle': return `<path d="M${x0} ${y1}L${n(W * 0.05)} ${y0}L${x1} ${n(H * 0.45)}Z" ${a}/>`;
    case 'dZigzag': {
      let d = `M${x0} 0`;
      for (let i = 1; i <= 4; i++) d += `C${n(-W / 2 + (i - 0.6) * W / 4)} ${i % 2 ? y0 : y1} ${n(-W / 2 + (i - 0.4) * W / 4)} ${i % 2 ? y0 : y1} ${n(-W / 2 + i * W / 4)} 0`;
      return `<path d="${d}" ${a}/>`;
    }
    case 'dSquare': return `<path d="M${x0} ${n(-H * 0.45)}L${n(W * 0.48)} ${y0}L${x1} ${n(H * 0.46)}L${n(-W * 0.46)} ${y1}Z" ${a}/>`;
  }
  return '';
}

export function drawItem(l, Hc, ctx) {
  const W = (l.w || 0.2) * Hc, H = (l.h || 0.2) * Hc;
  if (l.kind === 'node') {
    if (l.type === 'voidSpikes') return voidSpikes(W, H);
    const R = Math.min(W, H) / 2 / (l.type === 'hookNode' ? 54 / 34 : 1);
    if (l.type === 'spiral') return spiral(R);
    if (l.type === 'spiralReverse') return spiralReverse(R);
    return hookNode(R);
  }
  if (l.kind === 'art') return drawArt(l, W, H, ctx);
  if (l.kind === 'doodle') return doodle(l, W, H);
  return shape(l, W, H);
}

/** Sahnede bir kez tanımlanan ortak filtre ve gradyanlar. */
// k: tuvalin Header'a oranı. Filtreler piksel tabanlı olduğundan küçük boyutta aynı oranda küçülür.
export const SHARED_DEFS = (wobble = 0.35, k = 1, w = 920, h = 430) =>
  `<radialGradient id="nodeGlow"><stop offset=".45" stop-color="#ff9fb8" stop-opacity=".75"/><stop offset="1" stop-color="#ff9fb8" stop-opacity="0"/></radialGradient>` +
  `<linearGradient id="voidGrad" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#30346D"/><stop offset="1" stop-color="#141634"/></linearGradient>` +
  `<filter id="wob" x="-10%" y="-10%" width="120%" height="120%"><feTurbulence type="fractalNoise" baseFrequency="${n(0.03 / k * 100) / 100}" numOctaves="2" seed="4"/><feDisplacementMap in="SourceGraphic" scale="${n((4 + wobble * 8) * k)}"/></filter>` +
  `<filter id="fuzz" x="-10%" y="-20%" width="120%" height="140%"><feTurbulence type="fractalNoise" baseFrequency=".9" numOctaves="1" seed="2"/><feDisplacementMap in="SourceGraphic" scale="${n(4 * k)}"/></filter>` +
  `<filter id="drawn" filterUnits="userSpaceOnUse" x="-20" y="-20" width="${w + 40}" height="${h + 40}"><feTurbulence type="fractalNoise" baseFrequency="${n(0.045 / k * 1000) / 1000}" numOctaves="2" seed="7"/><feDisplacementMap in="SourceGraphic" scale="${n(wobble * 5 * k)}"/></filter>` +
  `<pattern id="scan" width="4" height="${n(Math.max(3, 4 * k))}" patternUnits="userSpaceOnUse"><rect width="4" height="${n(Math.max(1, 1.3 * k))}" fill="#140C1C" opacity=".06"/></pattern>` +
  `<filter id="paper" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".8" numOctaves="3" seed="11"/><feColorMatrix values="0 0 0 0 .08  0 0 0 0 .05  0 0 0 0 .1  0 0 0 .07 0"/></filter>` +
  `<filter id="concrete" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency="${n(0.035 / k * 1000) / 1000} ${n(0.09 / k * 1000) / 1000}" numOctaves="5" seed="9"/><feColorMatrix values="0 0 0 0 .1  0 0 0 0 .08  0 0 0 0 .08  0 .8 0 0 -.33"/></filter>`;
