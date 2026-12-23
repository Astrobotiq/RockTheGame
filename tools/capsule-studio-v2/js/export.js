// PNG/JSON dışa aktarım. Artifact içinde indirme yalnızca `downloads` yeteneğiyle olur;
// yerel önizlemede <a download> kullanılır.
import { sceneSVG } from './render.js';
import { canvasPx } from './scene.js';

export function svgBlob(scene, scale = 1, opts) {
  return new Blob([sceneSVG(scene, scale, opts)], { type: 'image/svg+xml;charset=utf-8' });
}

/** Sahneyi canvas'a çizer (kontrol ölçümleri ve PNG aynı yoldan geçer). */
export async function rasterize(scene, scale = 1, opts) {
  const { w, h } = canvasPx(scene);
  const url = URL.createObjectURL(svgBlob(scene, scale, opts));
  try {
    const img = new Image();
    img.decoding = 'sync';
    await new Promise((ok, bad) => { img.onload = ok; img.onerror = () => bad(new Error('SVG yüklenemedi')); img.src = url; });
    const c = document.createElement('canvas');
    c.width = Math.round(w * scale); c.height = Math.round(h * scale);
    c.getContext('2d').drawImage(img, 0, 0, c.width, c.height);
    return c;
  } finally { URL.revokeObjectURL(url); }
}

export async function exportPNG(scene, scale = 1) {
  const c = await rasterize(scene, scale * (canvasPx(scene).out || 1));
  return new Promise((ok, bad) => c.toBlob((b) => (b ? ok(b) : bad(new Error('PNG üretilemedi'))), 'image/png'));
}

let dl = null, dlTried = false;
async function downloadsApi() {
  if (dlTried) return dl;
  dlTried = true;
  try { dl = window.claude?.use ? await window.claude.use('downloads') : null; } catch { dl = null; }
  return dl;
}
// Sayfa açılır açılmaz yeteneği iste; tıklamada beklemeyelim.
export const warmDownloads = () => { downloadsApi(); };

/** Dosyayı kullanıcıya verir. Dönen metin durum satırında gösterilir. */
export async function saveFile(filename, data) {
  const api = await downloadsApi();
  if (api) {
    try { await api.save({ filename, data }); return filename + ' kaydedildi'; }
    catch (e) {
      if (e?.code === 'declined') return 'İndirme iptal edildi';
      if (e?.code === 'rate_limited') return 'Bir indirme penceresi zaten açık, biraz sonra tekrar dene';
      return 'İndirme bu görünümde çalışmıyor (' + (e?.code || 'hata') + ')';
    }
  }
  if (window.claude) return 'İndirme bu görünümde kullanılamıyor';
  const blob = data instanceof Blob ? data : new Blob([data]);
  const a = document.createElement('a');
  a.href = URL.createObjectURL(blob); a.download = filename;
  document.body.appendChild(a); a.click(); a.remove();
  setTimeout(() => URL.revokeObjectURL(a.href), 2000);
  return filename + ' indirildi';
}
