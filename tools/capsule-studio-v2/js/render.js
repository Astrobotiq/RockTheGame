// Sahneyi SVG string'ine çevirir. Tuval, önizlemeler ve PNG dışa aktarım aynı çıktıyı kullanır.
import { drawHero } from './candy-draw.js';
import { drawItem, SHARED_DEFS } from './library.js';
import { canvasPx, layerCenterPx, heroScale, heroHand, isTitle } from './scene.js';
import { drawHead, FRAME, FW, FH } from './head.js';
import { drawTitle } from './title.js';
import { r2 } from './geom.js';

export const esc = (t) => String(t).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

export function layerMarkup(scene, l) {
  const C = canvasPx(scene), Hc = C.h;
  if (l.hidden || l.off || (C.noTitle && isTitle(l)) || (C.onlyTitle && !isTitle(l))) return '';
  const [cx, cy] = layerCenterPx(scene, l);
  const t = `translate(${r2(cx)} ${r2(cy)})${l.full ? '' : ` rotate(${r2(l.rot || 0)})`}${l.flip && !l.full ? ' scale(-1 1)' : ''}`;
  let inner = '';
  if (l.kind === 'hero') {
    const s = heroScale(scene, l);
    inner = `<g transform="scale(${r2(s * 1000) / 1000})">${drawHero(l.pose, { uid: 'h' + l.id, hands: { L: heroHand(scene, l, 'L'), R: heroHand(scene, l, 'R') } })}</g>`;
  } else if (l.kind === 'head') {
    inner = `<g transform="scale(${r2(l.h * Hc / FH * 1000) / 1000}) translate(${-FRAME[0] - FW / 2} ${-FRAME[1] - FH / 2})">${drawHead(l.pose, 'k' + String(l.id).replace(/[^\w-]/g, ''))}</g>`;
  } else if (l.kind === 'logo') {
    const W = l.w * Hc, H = l.h * Hc;
    const src = typeof l.src === 'string' && /^data:image\/(png|jpeg|webp|gif|svg\+xml);/.test(l.src) ? l.src : '';
    inner = src ? `<image href="${esc(src)}" x="${r2(-W / 2)}" y="${r2(-H / 2)}" width="${r2(W)}" height="${r2(H)}" preserveAspectRatio="xMidYMid meet"/>`
      : `<rect x="${r2(-W / 2)}" y="${r2(-H / 2)}" width="${r2(W)}" height="${r2(H)}" fill="none" stroke="#140C1C" stroke-dasharray="10 8" stroke-width="2.5" opacity=".5"/>`;
  } else if (l.kind === 'text') {
    inner = drawTitle(l, l.w * Hc, l.h * Hc, esc);
  } else {
    inner = drawItem(l, Hc, { cw: C.w, ch: C.h, cx, cy });
  }
  return `<g data-id="${esc(l.id)}" transform="${t}"${(l.opacity ?? 1) < 1 ? ` opacity="${r2(l.opacity)}"` : ''}>${inner}</g>`;
}

export function sceneInner(scene, opts = {}) {
  const { w, h } = canvasPx(scene);
  const bg = scene.bg || {};
  const wob = !opts.fast && (bg.wobble || 0) > 0.02;
  const clear = canvasPx(scene).onlyTitle; // logo dosyası saydam çıkar
  const layers = opts.noTitle ? scene.layers.filter((l) => !isTitle(l)) : scene.layers;
  return (clear ? '' : `<rect width="${w}" height="${h}" fill="${esc(bg.color || '#F1E6C7')}"/>`) +
    (bg.paper && !clear ? `<rect width="${w}" height="${h}" filter="url(#paper)"/>` : '') +
    `<g${wob ? ' filter="url(#drawn)"' : ''}>${layers.map((l) => layerMarkup(scene, l)).join('')}</g>` +
    (bg.crt && !clear ? `<rect width="${w}" height="${h}" fill="url(#scan)" pointer-events="none"/>` : '');
}

export const defsMarkup = (scene) => { const { w, h } = canvasPx(scene); return `<defs>${SHARED_DEFS(scene.bg?.wobble ?? 0.35, Math.sqrt(w * h) / 629, w, h)}</defs>`; };

// Dışa aktarılan SVG sayfanın fontlarını göremez; başlık fontu içine gömülür.
let fontCss = '';
export const setFont = (dataUri) => { fontCss = `<style>@font-face{font-family:'Jost Heavy';src:url(${dataUri})}</style>`; };

export function sceneSVG(scene, scale = 1, opts = {}) {
  const { w, h } = canvasPx(scene);
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${w * scale}" height="${h * scale}" viewBox="0 0 ${w} ${h}">${scene.layers.some((l) => l.kind === 'text') && !canvasPx(scene).noTitle && !opts.noTitle ? fontCss : ''}${defsMarkup(scene)}${sceneInner(scene, opts)}</svg>`;
}
