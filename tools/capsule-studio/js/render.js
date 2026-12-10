// Sahneyi SVG string'ine çevirir. Tuval, önizlemeler ve PNG dışa aktarım aynı çıktıyı kullanır.
import { drawHero } from './candy-draw.js';
import { drawItem, SHARED_DEFS } from './library.js';
import { canvasPx, layerCenterPx, heroScale, heroHand } from './scene.js';
import { r2 } from './geom.js';

export const esc = (t) => String(t).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

export function layerMarkup(scene, l) {
  if (l.hidden) return '';
  const { h: Hc } = canvasPx(scene);
  const [cx, cy] = layerCenterPx(scene, l);
  const t = `translate(${r2(cx)} ${r2(cy)}) rotate(${r2(l.rot || 0)})${l.flip ? ' scale(-1 1)' : ''}`;
  let inner = '';
  if (l.kind === 'hero') {
    const s = heroScale(scene, l);
    inner = `<g transform="scale(${r2(s * 1000) / 1000})">${drawHero(l.pose, { uid: 'h' + l.id, hands: { L: heroHand(scene, l, 'L'), R: heroHand(scene, l, 'R') } })}</g>`;
  } else if (l.kind === 'logo') {
    const W = l.w * Hc, H = l.h * Hc;
    const src = typeof l.src === 'string' && /^data:image\/(png|jpeg|webp|gif|svg\+xml);/.test(l.src) ? l.src : '';
    inner = src ? `<image href="${esc(src)}" x="${r2(-W / 2)}" y="${r2(-H / 2)}" width="${r2(W)}" height="${r2(H)}" preserveAspectRatio="xMidYMid meet"/>`
      : `<rect x="${r2(-W / 2)}" y="${r2(-H / 2)}" width="${r2(W)}" height="${r2(H)}" fill="none" stroke="#140C1C" stroke-dasharray="10 8" stroke-width="2.5" opacity=".5"/>`;
  } else if (l.kind === 'text') {
    inner = `<text text-anchor="middle" dominant-baseline="central" font-family="Unbounded, 'Arial Black', sans-serif" font-weight="800" font-size="${r2(l.h * Hc * 0.8)}" fill="${esc(l.fill || '#140C1C')}"${l.stroke ? ` stroke="${esc(l.stroke)}" stroke-width="${r2(l.h * Hc * 0.06)}" paint-order="stroke"` : ''}>${esc(l.text || 'ROCK THE GAME')}</text>`;
  } else {
    inner = drawItem(l, Hc);
  }
  return `<g data-id="${esc(l.id)}" transform="${t}"${(l.opacity ?? 1) < 1 ? ` opacity="${r2(l.opacity)}"` : ''}>${inner}</g>`;
}

export function sceneInner(scene, opts = {}) {
  const { w, h } = canvasPx(scene);
  const bg = scene.bg || {};
  const wob = !opts.fast && (bg.wobble || 0) > 0.02;
  return `<rect width="${w}" height="${h}" fill="${esc(bg.color || '#F1E6C7')}"/>` +
    (bg.paper ? `<rect width="${w}" height="${h}" filter="url(#paper)"/>` : '') +
    `<g${wob ? ' filter="url(#drawn)"' : ''}>${scene.layers.map((l) => layerMarkup(scene, l)).join('')}</g>` +
    (bg.crt ? `<rect width="${w}" height="${h}" fill="url(#scan)" pointer-events="none"/>` : '');
}

export const defsMarkup = (scene) => `<defs>${SHARED_DEFS(scene.bg?.wobble ?? 0.35)}</defs>`;

export function sceneSVG(scene, scale = 1) {
  const { w, h } = canvasPx(scene);
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${w * scale}" height="${h * scale}" viewBox="0 0 ${w} ${h}">${defsMarkup(scene)}${sceneInner(scene)}</svg>`;
}
