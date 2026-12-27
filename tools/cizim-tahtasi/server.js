// Çizim tahtası: node tools/cizim-tahtasi/server.js [--open] [--port 5318] [--cikti klasör] [--odalar klasör]
'use strict';
const http = require('http'), fs = require('fs'), path = require('path'), os = require('os'), crypto = require('crypto');
const { exec } = require('child_process');
const { svg } = require('./qr');

const arg = n => { const i = process.argv.indexOf('--' + n); return i < 0 ? null : process.argv[i + 1]; };
const kok = path.resolve(__dirname, '..', '..');
const port = Number(arg('port') || 5318);
const cikti = path.resolve(arg('cikti') || path.join(kok, 'docs', 'cizimler'));
const odaDizini = path.resolve(arg('odalar') || path.join(kok, 'docs', 'oda-verisi'));
const arkaplan = path.join(__dirname, 'arkaplan');
const anahtarDosyasi = path.join(__dirname, '.anahtar'); // kalıcı: tabletteki kısayol bozulmasın
const SINIR = 25e6;

if (!fs.existsSync(anahtarDosyasi)) fs.writeFileSync(anahtarDosyasi, crypto.randomBytes(9).toString('base64url'));
const anahtar = fs.readFileSync(anahtarDosyasi, 'utf8').trim();

const adresler = () => Object.entries(os.networkInterfaces())
  .flatMap(([ad, l]) => l.filter(a => a.family === 'IPv4' && !a.internal && !a.address.startsWith('169.254.')).map(a => ({ ad, ip: a.address })))
  .sort((a, b) => /virtual|vethernet|vpn|wsl/i.test(a.ad) - /virtual|vethernet|vpn|wsl/i.test(b.ad));

const send = (res, kod, govde, tur = 'application/json; charset=utf-8') => {
  res.writeHead(kod, { 'Content-Type': tur, 'Cache-Control': 'no-store', 'X-Content-Type-Options': 'nosniff', 'Referrer-Policy': 'no-referrer' });
  res.end(typeof govde === 'string' || Buffer.isBuffer(govde) ? govde : JSON.stringify(govde));
};
const oku = f => JSON.parse(fs.readFileSync(f, 'utf8'));
const ozet = s => crypto.createHash('sha1').update(s).digest('hex').slice(0, 12);
// Liste değişti mi: dosya adı + zaman + boy. Tablet birkaç saniyede bir sorar, o yüzden içerik okunmaz.
const surum = () => ozet([...liste(odaDizini).map(f => path.join(odaDizini, f)), ...liste(cikti).flatMap(d => ['cizim.json', 'oda.json'].map(f => path.join(cikti, d, f)))]
  .map(f => { const s = fs.statSync(f, { throwIfNoEntry: false }); return s ? f + s.mtimeMs + ':' + s.size : ''; }).join('|'));
const liste = d => (fs.existsSync(d) ? fs.readdirSync(d) : []);

function odalar() {
  const veri = liste(odaDizini).filter(f => /^\d+-.*\.json$/.test(f)).flatMap(f => {
    try {
      const metin = fs.readFileSync(path.join(odaDizini, f), 'utf8'), { plan, ...o } = JSON.parse(metin), id = parseInt(f);
      return o.w > 0 && o.h > 0 ? [{ anahtar: 'oda-' + id, dosya: f, id, ozet: ozet(metin), oda: o }] : [];
    } catch { return []; } // başka bir chat o an yazıyor olabilir; bitince gelir
  }).sort((a, b) => a.id - b.id);
  // İki chat aynı numarayı seçtiyse işaretler ve "Yeni" etiketi karışmasın.
  const sayi = Map.groupBy(veri, o => o.id);
  for (const o of veri) if (sayi.get(o.id).length > 1) o.anahtar = 'oda-' + o.dosya;
  const cizimler = liste(cikti).filter(d => fs.existsSync(path.join(cikti, d, 'cizim.json'))).sort().reverse().map(d => {
    const o = path.join(cikti, d, 'oda.json'), c = oku(path.join(cikti, d, 'cizim.json'));
    try { return { anahtar: 'cizim-' + d, klasor: d, ad: c.ad, tur: c.tur, oda: fs.existsSync(o) ? oku(o) : null }; }
    catch { return { anahtar: 'cizim-' + d, klasor: d, ad: c.ad, tur: c.tur, oda: null }; } // oda.json o an yazılıyor olabilir
  });
  const resimler = liste(arkaplan).filter(f => /\.(svg|png|jpe?g)$/i.test(f)).map(f => ({ anahtar: 'resim-' + f, dosya: f, ad: f.replace(/\.\w+$/, '') }))
    .sort((a, b) => a.ad.localeCompare(b.ad, 'tr', { numeric: true }));
  return { veri, cizimler, resimler };
}

const sade = s => String(s).toLowerCase().replace(/ı/g, 'i').normalize('NFD').replace(/\p{M}/gu, '').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 40) || 'cizim';

function kaydet(g) {
  if (!g || !Array.isArray(g.ogeler) || typeof g.ad !== 'string') throw new Error('eksik çizim');
  const png = /^data:image\/png;base64,([A-Za-z0-9+/=]+)$/.exec(g.resim || '');
  if (!png) throw new Error('resim yok');
  const d = new Date(), p = n => String(n).padStart(2, '0');
  const taban = `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}-${p(d.getHours())}${p(d.getMinutes())}${p(d.getSeconds())}-${sade(g.ad)}`;
  let ad = taban;
  for (let i = 2; fs.existsSync(path.join(cikti, ad)); i++) ad = `${taban}-${i}`;
  fs.mkdirSync(path.join(cikti, ad), { recursive: true });
  const { resim, ...veri } = g;
  fs.writeFileSync(path.join(cikti, ad, 'resim.png'), Buffer.from(png[1], 'base64'));
  fs.writeFileSync(path.join(cikti, ad, 'cizim.json'), JSON.stringify(veri));
  console.log('Çizim geldi:', ad);
  return { klasor: ad };
}

const SAYFA = { '/': ['index.html', 'text/html'], '/cizim.js': ['cizim.js', 'text/javascript'], '/harita.js': ['harita.js', 'text/javascript'] };

function baglan() {
  const l = adresler().map(a => ({ ...a, url: `http://${a.ip}:${port}/#k=${anahtar}` }));
  return `<!DOCTYPE html><html lang="tr"><meta charset="utf-8"><title>Tableti bağla</title><style>body{margin:0;background:#f4efe2;color:#15121a;font:18px/1.5 system-ui}main{max-width:760px;margin:auto;padding:40px 20px}h1{font-size:44px;line-height:1.05;margin:0 0 12px}svg{width:300px;border:4px solid #15121a;display:block}section{margin:28px 0}a{color:#15121a;overflow-wrap:anywhere}</style><main><h1>Tableti bağla</h1><p>Tablet aynı Wi-Fi'da olsun. Kamerayla QR kodu okut, sayfayı ana ekrana ekle.</p>${l.map(a => `<section><b>${a.ad}</b>${svg(a.url)}<a href="${a.url}">${a.url}</a></section>`).join('') || '<p><b>Ağ bağlantısı bulunamadı.</b></p>'}<p>Tablette açılmıyorsa Windows güvenlik duvarı node.js'i engelliyordur.</p><p><a href="/#k=${anahtar}">Bu bilgisayarda aç</a></p></main></html>`;
}

const server = http.createServer((req, res) => {
  try {
    const yol = decodeURIComponent(req.url.split('?')[0]);
    if (req.method === 'GET' && SAYFA[yol]) return send(res, 200, fs.readFileSync(path.join(__dirname, SAYFA[yol][0])), SAYFA[yol][1] + '; charset=utf-8');
    if (req.method === 'GET' && yol === '/baglan') {
      // Anahtarı gösteren tek sayfa: yalnız bu bilgisayardan.
      const yerel = /^(::1|127\.|::ffff:127\.)/.test(req.socket.remoteAddress || '') && /^(localhost|127\.0\.0\.1):/.test(req.headers.host || '');
      return yerel ? send(res, 200, baglan(), 'text/html; charset=utf-8') : send(res, 403, { error: 'yalnız bu bilgisayar' });
    }
    if (!yol.startsWith('/api/')) return send(res, 404, { error: 'yok' });
    if (req.headers['x-anahtar'] !== anahtar) return send(res, 403, { error: 'anahtar' });
    if (req.method === 'GET' && yol === '/api/odalar') return send(res, 200, odalar());
    if (req.method === 'GET' && yol === '/api/surum') return send(res, 200, { surum: surum() });
    if (req.method === 'GET' && yol.startsWith('/api/resim/')) {
      const f = yol.slice(11);
      if (!liste(arkaplan).includes(f)) return send(res, 404, { error: 'yok' });
      return send(res, 200, fs.readFileSync(path.join(arkaplan, f)), /svg$/i.test(f) ? 'image/svg+xml' : /png$/i.test(f) ? 'image/png' : 'image/jpeg');
    }
    if (req.method === 'POST' && yol === '/api/cizim') {
      const parca = []; let boy = 0, dur = false;
      req.on('data', c => { if (dur) return; boy += c.length; if (boy > SINIR) { dur = true; send(res, 413, { error: 'çizim çok büyük' }); req.destroy(); } else parca.push(c); });
      req.on('end', () => { if (dur) return; try { send(res, 200, kaydet(JSON.parse(Buffer.concat(parca).toString('utf8')))); } catch (e) { send(res, 400, { error: e.message }); } });
      return;
    }
    send(res, 404, { error: 'yok' });
  } catch (e) { send(res, 500, { error: e.message }); }
});

const ac = () => process.argv.includes('--open') && exec(`start "" "http://localhost:${port}/baglan"`);
server.on('error', e => { if (e.code !== 'EADDRINUSE') throw e; console.log('Çizim tahtası zaten açık.'); ac(); });
server.listen(port, '0.0.0.0', () => { console.log(`Çizim tahtası: http://localhost:${port}/baglan\nÇizimler: ${cikti}\nKapatmak için bu pencereyi kapat.`); ac(); });
