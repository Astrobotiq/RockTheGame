// Sahneyi SVG string'ine çevirir. Tuval, önizlemeler ve PNG dışa aktarım aynı çıktıyı kullanır.
import { drawItem, SHARED_DEFS } from './library.js';
import { canvasPx, layerCenterPx, heroScale, heroHand, isTitle } from './scene.js';
import { drawFx, meltHero, panBackdrop, blurOf } from './fx.js';
import { drawHead, FRAME, FW, FH } from './head.js';
import { drawTitle } from './title.js';
import { r2 } from './geom.js';

export const esc = (t) => String(t).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

const heroOpts = (scene, l, pre) => ({ uid: pre + String(l.id).replace(/[^\w-]/g, ''), hands: { L: heroHand(scene, l, 'L'), R: heroHand(scene, l, 'R') } });
const unseen = (C, l) => l.hidden || l.off || (C.noTitle && isTitle(l)) || (C.onlyTitle && !isTitle(l));

/** Kahramanın hız efekti: kahramanla aynı yerde ama başlık ve node'ların arkasında. */
function fxMarkup(scene, l) {
  if (l.kind !== 'hero' || unseen(canvasPx(scene), l)) return '';
  const fx = drawFx(l.pose, heroOpts(scene, l, 'x')), [cx, cy] = layerCenterPx(scene, l);
  return fx && `<g data-fx="${l.pose.fx.kind}" pointer-events="none" transform="translate(${r2(cx)} ${r2(cy)}) rotate(${r2(l.rot || 0)})${l.flip ? ' scale(-1 1)' : ''} scale(${r2(heroScale(scene, l) * 1000) / 1000})"${(l.opacity ?? 1) < 1 ? ` opacity="${r2(l.opacity)}"` : ''}>${fx}</g>`;
}

export function layerMarkup(scene, l) {
  const C = canvasPx(scene), Hc = C.h;
  if (unseen(C, l)) return '';
  const [cx, cy] = layerCenterPx(scene, l);
  const t = `translate(${r2(cx)} ${r2(cy)})${l.full ? '' : ` rotate(${r2(l.rot || 0)})`}${l.flip && !l.full ? ' scale(-1 1)' : ''}`;
  let inner = '';
  if (l.kind === 'hero') {
    const s = heroScale(scene, l);
    inner = `<g transform="scale(${r2(s * 1000) / 1000})">${meltHero(l.pose, heroOpts(scene, l, 'h'))}</g>`;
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
  const cut = layers.findIndex((l) => !l.st && !l.full), at = cut < 0 ? layers.length : cut, draw = (ls) => ls.map((l) => layerMarkup(scene, l)).join('');
  const fill = esc(bg.color || '#F1E6C7'), back = draw(layers.slice(0, at));
  // Karakter hızlıysa zemin onun yönünde akar; başlık, node'lar ve karakter net kalır.
  const mover = clear ? null : layers.find((l) => l.kind === 'hero' && !unseen(canvasPx(scene), l) && blurOf(l.pose) > 0.01);
  const backdrop = mover ? panBackdrop((big) => `<rect ${big} fill="${fill}"/>${back}`, (l => (l.rot || 0) + (l.flip ? 180 - l.pose.fx.dir : l.pose.fx.dir))(mover), blurOf(mover.pose), w, h, mover.pose.fx.color) : back;
  return (clear ? '' : `<rect width="${w}" height="${h}" fill="${fill}"/>`) +
    (bg.paper && !clear ? `<rect width="${w}" height="${h}" filter="url(#paper)"/>` : '') +
    `<g${wob ? ' filter="url(#drawn)"' : ''}>${backdrop}${layers.map((l) => fxMarkup(scene, l)).join('')}${draw(layers.slice(at))}</g>` +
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
