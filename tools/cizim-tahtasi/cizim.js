'use strict';
const $ = id => document.getElementById(id);
// Öğe türleri: cizgi {t,k,g,p:[[x,y,basınç]]} · hucre {t,k,c:["x,y"]} (k 'sil' ise siler) · damga {t,k,x,y}
const KALEM = {
  sevdim: { ad: 'Sevdim', r: '#0a8f3c', t: 'cizgi', g: .35 },
  begenmedim: { ad: 'Beğenmedim', r: '#e02020', t: 'cizgi', g: .35 }, ekle: { ad: 'Şunu ekle', r: '#8a1fd1', t: 'cizgi', g: .35 },
  yol: { ad: 'Oyuncu yolu', r: '#2343c8', t: 'cizgi', g: .3 }, not: { ad: 'Not', r: '#15121a', t: 'cizgi', g: .2 },
  zemin: { ad: 'Zemin', r: '#aa6e4a', t: 'hucre' }, asit: { ad: 'Asit', r: '#22b822', t: 'hucre' },
  diken: { ad: 'Diken', r: '#4a4654', t: 'cizgi', g: .6 }, platform: { ad: 'Platform', r: '#7d5fc4', t: 'cizgi', g: .6 }, ped: { ad: 'Ped', r: '#e6007a', t: 'cizgi', g: .6 },
  hareket: { ad: 'Hareketli', r: '#e07800', t: 'cizgi', g: .3 },
  node: { ad: 'Node', r: '#ff5a1f', t: 'damga' }, yildiz: { ad: 'Yıldız', r: '#ffb000', t: 'damga', h: '★' }, giris: { ad: 'Giriş', r: '#00a0dc', t: 'damga', h: 'G' }, cikis: { ad: 'Çıkış', r: '#00a0dc', t: 'damga', h: 'Ç' },
  silgi: { ad: 'Silgi', r: '#fff', t: 'silgi' },
};
const TAKIM = { duzelt: ['sevdim', 'begenmedim', 'ekle', 'yol', 'not', 'silgi'], yeni: ['zemin', 'asit', 'diken', 'platform', 'ped', 'hareket', 'node', 'yildiz', 'giris', 'cikis', 'yol', 'not', 'silgi'] };
const MENZIL = 10;

let anahtar = new URLSearchParams(location.hash.slice(1)).get('k');
if (anahtar) localStorage.setItem('cizim-anahtar', anahtar); else anahtar = localStorage.getItem('cizim-anahtar');
const api = async (yol, o = {}) => {
  const r = await fetch('/api/' + yol, { ...o, headers: { 'X-Anahtar': anahtar || '', ...o.headers } });
  if (!r.ok) throw new Error(r.status === 403 ? 'Bu tablet bağlı değil. Bilgisayardaki QR kodu yeniden okut.' : (await r.json().catch(() => ({}))).error || 'Sunucu hatası');
  return r;
};
let mesajSaat;
const mesaj = (m, sn = 4) => { $('mesaj').textContent = m; $('mesaj').hidden = false; clearTimeout(mesajSaat); mesajSaat = setTimeout(() => ($('mesaj').hidden = true), sn * 1000); };
const ele = (t, o = {}, ...c) => { const e = Object.assign(document.createElement(t), o); e.append(...c); return e; };

// ---------- liste ----------
function kutu(ad, alt, resim, tikla) { const b = ele('button', { className: 'kutu', type: 'button', onclick: tikla }, resim, ele('span', {}, ad, ele('small', { textContent: alt }))); return b; }
function kucuk(oda) {
  const c = ele('canvas', { width: 420, height: 260 }), g = c.getContext('2d'), s = Math.min(420 / oda.w, 260 / oda.h);
  g.setTransform(s, 0, 0, -s, (420 - oda.w * s) / 2, (260 + oda.h * s) / 2); haritaCiz(g, oda, false); return c;
}
const resimler = new Map();
const resimYukle = f => { if (!resimler.has(f)) resimler.set(f, resimGetir(f).catch(e => { resimler.delete(f); throw e; })); return resimler.get(f); };
const resimGetir = async f => {
  const r = await api('resim/' + encodeURIComponent(f)), url = URL.createObjectURL(await r.blob()), im = new Image();
  im.src = url; await im.decode(); return im;
};
const BIRIM = 24; // arkaplan resimleri 24 piksel = 1 birim
async function listele() {
  $('tahta').hidden = true; $('liste').hidden = false;
  const K = $('kutular');
  let L;
  try { L = await (await api('odalar')).json(); } catch (e) { K.replaceChildren(ele('p', { textContent: e.message })); return; }
  // Tabletin gördüğü oda sürümleri: ilk açılışta hepsi görülmüş sayılır, sonra gelen "Yeni", içeriği değişen "Değişti".
  let gorulen = JSON.parse(localStorage.getItem('cizim-gorulen') || 'null');
  if (!gorulen) localStorage.setItem('cizim-gorulen', JSON.stringify(gorulen = Object.fromEntries(L.veri.map(o => [o.anahtar, o.ozet]))));
  const bol = (b, k) => (k.length ? [ele('h2', { textContent: b }), ele('div', { className: 'kutular' }, ...k)] : []);
  const anlasilan = L.cizimler.filter(c => c.oda).map(c => kutu(c.ad, "Claude'un anladığı", kucuk(c.oda), () => ac({ anahtar: c.anahtar, ad: c.ad, tur: 'duzelt', w: c.oda.w, h: c.oda.h, oda: c.oda, kaynak: 'docs/cizimler/' + c.klasor + '/oda.json' })));
  const eski = L.resimler.map(r => {
    const yer = ele('img', { alt: '' }), yuk = resimYukle(r.dosya); yuk.then(im => (yer.src = im.src), () => {});
    return kutu(r.ad, 'senin odan', yer, async () => { try { const im = await yuk; ac({ anahtar: r.anahtar, ad: r.ad, tur: 'duzelt', w: im.naturalWidth / BIRIM, h: im.naturalHeight / BIRIM, im, kaynak: 'tools/cizim-tahtasi/arkaplan/' + r.dosya }); } catch (e) { mesaj(e.message); } });
  });
  const DURUM = { taslak: 'taslak', hazir: 'denenmeye hazır' };
  const odaKutu = o => kutu(`${o.id}. ${o.oda.name}`, [gorulen[o.anahtar] === o.ozet ? '' : gorulen[o.anahtar] ? 'Değişti' : 'Yeni', `${o.oda.w} × ${o.oda.h}`, DURUM[o.oda.durum]].filter(Boolean).join(' · '), kucuk(o.oda), () => {
    localStorage.setItem('cizim-gorulen', JSON.stringify({ ...gorulen, [o.anahtar]: o.ozet }));
    const eskiTaslak = JSON.parse(localStorage.getItem('cizim:' + o.anahtar) || 'null');
    if (eskiTaslak?.b.ozet && eskiTaslak.b.ozet !== o.ozet) mesaj('Bu oda, işaretlerini koyduğundan beri değişti. Gerekirse Temizle.', 7);
    ac({ ozet: o.ozet, anahtar: o.anahtar, ad: `${o.id} ${o.oda.name}`, tur: 'duzelt', w: o.oda.w, h: o.oda.h, oda: o.oda, kaynak: 'docs/oda-verisi/' + o.dosya });
  });
  const taze = L.veri.filter(o => gorulen[o.anahtar] !== o.ozet).reverse(), veri = L.veri.filter(o => gorulen[o.anahtar] === o.ozet);
  const yarim = Object.keys(localStorage).filter(k => k.startsWith('cizim:yeni-')).map(k => { const t = JSON.parse(localStorage[k]); return kutu(t.b.ad, `${t.b.w} × ${t.b.h}, bu tablette`, kucuk({ w: t.b.w, h: t.b.h, ...hucreOda(t.o) }), () => ac(t.b)); });
  K.replaceChildren(...bol('Yeni ve değişen odalar', taze.map(odaKutu)), ...bol('Yarım çizimlerin', yarim), ...bol('Onayını bekleyenler', anlasilan), ...bol('Eski odaların', eski), ...bol("Claude'un odaları", veri.map(odaKutu)));
}
$('yeni').onsubmit = e => { e.preventDefault(); ac({ anahtar: 'yeni-' + Date.now(), ad: $('yAd').value.trim() || 'Adsız oda', tur: 'yeni', w: +$('yW').value, h: +$('yH').value, kaynak: 'boş kâğıt' }); };
$('resimAc').onclick = () => $('dosya').click();
$('dosya').onchange = async e => {
  const f = e.target.files[0]; e.target.value = ''; if (!f) return;
  try { const im = new Image(); im.src = URL.createObjectURL(f); await im.decode(); const w = 60; ac({ anahtar: 'foto-' + f.name + f.size, ad: f.name.replace(/\.\w+$/, ''), tur: 'duzelt', w, h: w * im.naturalHeight / im.naturalWidth, im, olceksiz: true, kaynak: 'tabletten resim (ölçek bilinmiyor)' }); }
  catch { mesaj('Bu resim açılamadı.'); }
};

// ---------- tahta ----------
let B, O = [], gecmis = [], ileri = [], kalem = 'begenmedim', G = { s: 1, x: 0, y: 0 }, menzil = false, kalemVar = localStorage.getItem('cizim-kalem') === '1', dpr = 1;
const zc = $('zemin').getContext('2d'), lc = $('canli').getContext('2d'); // desynchronized kullanma: Android'de saydam katman ilk çizgide siyah oluyor
function ac(b) {
  B = b; gecmis = []; ileri = []; O = [];
  try { O = JSON.parse(localStorage.getItem('cizim:' + b.anahtar))?.o || []; } catch { /* bozuk taslak */ }
  $('liste').hidden = true; $('tahta').hidden = false; $('baslik').textContent = `${b.ad}${b.olceksiz ? '' : ` · ${Math.round(b.w)} × ${Math.round(b.h)}`}`;
  sec(b.tur === 'yeni' ? 'zemin' : 'begenmedim'); boyut(); sigdir(); parmakYaz(); history.pushState({ t: 1 }, '');
}
function sec(k) {
  kalem = k; $('kalemler').classList.toggle('iki', B.tur === 'yeni');
  $('kalemler').replaceChildren(...TAKIM[B.tur].map(a => { const e = ele('button', { className: KALEM[a].t, onclick: () => sec(a) }, ele('i'), KALEM[a].ad); e.style.setProperty('--r', KALEM[a].r); e.setAttribute('aria-pressed', a === k); return e; }));
}
function hucreler(ogeler) { const m = new Map(); for (const o of ogeler) if (o.t === 'hucre') for (const c of o.c) if (o.k === 'sil') m.delete(c); else m.set(c, o.k); return m; }
function hucreOda(ogeler) { const s = [], a = []; for (const [c, k] of hucreler(ogeler)) { const [x, y] = c.split(',').map(Number); (k === 'zemin' ? s : a).push([x, y, 1, 1]); } return { solid: s, acid: a }; }
function degis(yeni) { gecmis.push(O); if (gecmis.length > 200) gecmis.shift(); ileri = []; O = yeni; sakla(); ciz(); }
function sakla() {
  try { const { im, oda, ...b } = B; if (O.length) localStorage.setItem('cizim:' + B.anahtar, JSON.stringify({ b, o: O })); else localStorage.removeItem('cizim:' + B.anahtar); }
  catch { mesaj('Tabletin saklama alanı doldu. Çizimi gönder, yoksa sayfa kapanınca kaybolur.', 8); }
}
$('al').onclick = () => { if (gecmis.length) { ileri.push(O); O = gecmis.pop(); sakla(); ciz(); } };
$('ver').onclick = () => { if (ileri.length) { gecmis.push(O); O = ileri.pop(); sakla(); ciz(); } };
$('temizle').onclick = () => { if (O.length) { degis([]); mesaj('Temizlendi. Geri almak için ↶'); } };
$('sigdir').onclick = () => { sigdir(); };
$('menzil').onclick = () => { menzil = !menzil; $('menzil').setAttribute('aria-pressed', menzil); $('menzil').classList.toggle('ana', menzil); ciz(); };
$('parmak').onclick = () => { kalemVar = !kalemVar; localStorage.setItem('cizim-kalem', kalemVar ? '1' : '0'); parmakYaz(); };
const parmakYaz = () => ($('parmak').textContent = kalemVar ? 'Parmak: kaydırır' : 'Parmak: çizer');
$('geri').onclick = () => history.back();
addEventListener('popstate', () => { if (!$('tahta').hidden) listele(); });
addEventListener('resize', () => { if (B && !$('tahta').hidden) { const w = $('zemin').width; boyut(); w === $('zemin').width ? ciz() : sigdir(); } }); // tablet dönünce sığdır, klavye açılınca elleme

function boyut() { dpr = Math.min(devicePixelRatio || 1, 2); const r = $('alan').getBoundingClientRect(); for (const c of [$('zemin'), $('canli')]) { c.width = r.width * dpr; c.height = r.height * dpr; } }
function sigdir() { const W = $('zemin').width / dpr, H = $('zemin').height / dpr, alt = B.tur === 'yeni' ? 6 : 0; G.s = Math.min(W / (B.w + 4), H / (B.h + 4 + alt)); G.x = (W - B.w * G.s) / 2; G.y = (H + (B.h - alt) * G.s) / 2; ciz(); }
const oda = (px, py) => [(px - G.x) / G.s, (G.y - py) / G.s];
const donusum = c => c.setTransform(G.s * dpr, 0, 0, -G.s * dpr, G.x * dpr, G.y * dpr);

function cizgi(c, o, bas = 0) {
  const P = o.p; c.strokeStyle = c.fillStyle = KALEM[o.k].r; c.lineCap = c.lineJoin = 'round';
  if (P.length === 1) { c.beginPath(); c.arc(P[0][0], P[0][1], o.g * .6, 0, 7); c.fill(); return; }
  for (let i = Math.max(1, bas); i < P.length; i++) { c.beginPath(); c.lineWidth = o.g * (.55 + .9 * P[i][2]); c.moveTo(P[i - 1][0], P[i - 1][1]); c.lineTo(P[i][0], P[i][1]); c.stroke(); }
}
function damga(c, o) {
  const k = KALEM[o.k]; c.beginPath(); c.arc(o.x, o.y, .9, 0, 7); c.fillStyle = k.r; c.fill(); c.strokeStyle = '#15121a'; c.lineWidth = .18; c.stroke();
  if (k.h) metin(c, k.h, o.x, o.y, 1.3, o.k === 'yildiz' ? '#15121a' : '#fff');
}
function metin(c, t, x, y, boy, r, hiza = 'center') { c.save(); c.translate(x, y); c.scale(1, -1); c.font = `800 ${boy}px system-ui`; c.textAlign = hiza; c.textBaseline = 'middle'; c.fillStyle = r; c.fillText(t, 0, 0); c.restore(); }
function sahne(c, ogeler, px) { // px: 1 birim kaç piksel
  c.fillStyle = B.tur === 'yeni' ? '#fff' : RENK.gok; c.fillRect(0, 0, B.w, B.h);
  if (B.im) { c.save(); c.translate(0, B.h); c.scale(1, -1); c.drawImage(B.im, 0, 0, B.w, B.h); c.restore(); }
  if (!B.olceksiz) {
    const adim = B.tur === 'yeni' && px > 7 ? 1 : 5;
    for (const [n, dik] of [[B.w, 1], [B.h, 0]]) for (let i = 0; i <= n; i += adim) { c.beginPath(); c.strokeStyle = i % 5 ? '#15121a18' : '#15121a40'; c.lineWidth = 1 / px; dik ? (c.moveTo(i, 0), c.lineTo(i, B.h)) : (c.moveTo(0, i), c.lineTo(B.w, i)); c.stroke(); }
  }
  if (B.oda) haritaCiz(c, B.oda);
  for (const [h, k] of hucreler(ogeler)) { const [x, y] = h.split(',').map(Number); c.fillStyle = KALEM[k].r; c.fillRect(x - .01, y - .01, 1.02, 1.02); }
  c.strokeStyle = '#15121a'; c.lineWidth = Math.max(.12, 2 / px); c.strokeRect(0, 0, B.w, B.h);
  if (menzil) { c.setLineDash([.6, .5]); c.strokeStyle = '#ff5a1f'; c.lineWidth = .15; for (const p of [...(B.oda?.nodes || []).map(n => nodeYeri(B.oda, n)), ...ogeler.filter(o => o.k === 'node').map(o => [o.x, o.y])]) { c.beginPath(); c.arc(...p, MENZIL, 0, 7); c.stroke(); } c.setLineDash([]); }
  for (const o of ogeler) if (o.t === 'cizgi') cizgi(c, o); else if (o.t === 'damga') damga(c, o);
  if (!B.olceksiz) { const b = Math.max(.9, Math.min(1.4, 12 / px)); for (let i = 0; i <= B.w; i += 5) metin(c, String(i), i, -b * .8, b, '#15121a'); for (let i = 5; i <= B.h; i += 5) metin(c, String(i), -b * .5, i, b, '#15121a', 'right'); }
  if (B.tur === 'yeni') { // ölçek: scripts/olcu.py tablo, 2026-12-25
    const y = -5.5; c.fillStyle = '#15121a'; c.fillRect(0, y, 1, 1); metin(c, 'oyuncu', 1.4, y + .5, .9, '#15121a', 'left');
    let x = 7; for (const [ad, en] of [['zıplama 8,5', 8.5], ['zıpla + dash 14', 14.1]]) { c.fillStyle = '#2343c8'; c.fillRect(x, y, en, .35); metin(c, ad, x, y + 1.1, .9, '#15121a', 'left'); x += en + 2; }
    c.fillStyle = '#2343c8'; c.fillRect(x, y, .35, 3.8); metin(c, 'zıplama boyu 3,8', x + .8, y + .5, .9, '#15121a', 'left');
  }
}
let bekle = 0;
const ciz = () => { $('al').disabled = !gecmis.length; $('ver').disabled = !ileri.length; $('gonder').disabled = !O.length; if (!bekle) bekle = requestAnimationFrame(() => { bekle = 0; zc.setTransform(1, 0, 0, 1, 0, 0); zc.clearRect(0, 0, zc.canvas.width, zc.canvas.height); donusum(zc); sahne(zc, O, G.s); }); };
const canliSil = () => { lc.setTransform(1, 0, 0, 1, 0, 0); lc.clearRect(0, 0, lc.canvas.width, lc.canvas.height); donusum(lc); };

// ---------- kalem ve parmak ----------
let is = null, parmaklar = new Map(), tut = null, sonKalem = 0;
const yer = e => { const r = $('alan').getBoundingClientRect(); return [e.clientX - r.left, e.clientY - r.top]; };
const yuv = (n, k = 100) => Math.round(n * k) / k;
function ekle(e) {
  const [x, y] = oda(...yer(e));
  $('konum').textContent = B.olceksiz ? '' : `x ${x.toFixed(1)}  y ${y.toFixed(1)}`;
  if (is.t === 'cizgi') { const s = is.o.p.at(-1); if (s && Math.hypot(x - s[0], y - s[1]) * G.s < 1.5) return; is.o.p.push([yuv(x), yuv(y), e.pointerType === 'pen' ? yuv(e.pressure) : .5]); }
  else if (is.t === 'hucre') {
    const [ax, ay] = is.son || [x, y], n = Math.max(1, Math.ceil(Math.hypot(x - ax, y - ay) * 3));
    for (let i = 0; i <= n; i++) { const cx = Math.floor(ax + (x - ax) * i / n), cy = Math.floor(ay + (y - ay) * i / n), h = cx + ',' + cy; if (cx >= 0 && cy >= 0 && cx < B.w && cy < B.h && !is.c.has(h)) { is.c.add(h); lc.fillStyle = KALEM[is.k].r; lc.fillRect(cx, cy, 1, 1); } }
    is.son = [x, y];
  } else if (is.t === 'silgi') {
    const [ax, ay] = is.son || [x, y], n = Math.max(1, Math.ceil(Math.hypot(x - ax, y - ay) * 3)), r = Math.max(.5, 9 / G.s), dolu = hucreler(is.O);
    for (let i = 0; i <= n; i++) {
      const qx = ax + (x - ax) * i / n, qy = ay + (y - ay) * i / n;
      is.O = is.O.filter(o => !(o.t === 'cizgi' ? cizgiyeDeger(o.p, qx, qy, r) : o.t === 'damga' && Math.hypot(o.x - qx, o.y - qy) < r + .9));
      const h = Math.floor(qx) + ',' + Math.floor(qy); if (dolu.has(h)) is.c.add(h);
    }
    is.son = [x, y]; O = is.c.size ? [...is.O, { t: 'hucre', k: 'sil', c: [...is.c] }] : is.O; ciz();
  } else is.o = { t: 'damga', k: is.k, x: Math.round(x * 2) / 2, y: Math.round(y * 2) / 2 };
}
function cizgiyeDeger(P, x, y, r) {
  if (P.length === 1) return Math.hypot(P[0][0] - x, P[0][1] - y) < r;
  for (let i = 1; i < P.length; i++) { const [ax, ay] = P[i - 1], dx = P[i][0] - ax, dy = P[i][1] - ay, l = dx * dx + dy * dy, u = l ? Math.max(0, Math.min(1, ((x - ax) * dx + (y - ay) * dy) / l)) : 0; if (Math.hypot(ax + dx * u - x, ay + dy * u - y) < r) return true; }
  return false;
}
function basla(e) {
  const k = e.pointerType !== 'touch' && (e.buttons & 34 || e.button === 5) ? 'silgi' : kalem, t = KALEM[k].t;
  is = { id: e.pointerId, tip: e.pointerType, k, t, c: new Set(), O, once: O };
  if (t === 'cizgi') is.o = { t, k, g: yuv(KALEM[k].g * Math.max(.4, Math.min(1.6, 20 / G.s))), p: [] };
  canliSil(); ekle(e); canliCiz(0);
}
function canliCiz(bas) { if (is.t === 'cizgi') cizgi(lc, is.o, bas); else if (is.t === 'damga') { canliSil(); damga(lc, is.o); } }
function vazgec() { if (!is) return; O = is.once; is = null; canliSil(); ciz(); }
function bitir() {
  const b = is; is = null; canliSil();
  if (b.t === 'silgi') { const son = O; O = b.once; if (son.length !== O.length || b.c.size) degis(son); else ciz(); return; }
  if (b.t === 'hucre') { if (b.c.size) degis([...O, { t: 'hucre', k: b.k, c: [...b.c] }]); return; }
  // giriş ve çıkış tektir
  degis([...(b.k === 'giris' || b.k === 'cikis' ? O.filter(o => o.k !== b.k) : O), b.o]);
}
const alan = $('canli');
alan.addEventListener('pointerdown', e => {
  e.preventDefault(); try { alan.setPointerCapture(e.pointerId); } catch { /* kalem kalkmış olabilir */ }
  if (e.pointerType === 'pen') {
    if (!kalemVar) { kalemVar = true; localStorage.setItem('cizim-kalem', '1'); parmakYaz(); }
    if (is) vazgec(); parmaklar.clear(); tut = null; basla(e); return;
  }
  if (e.pointerType === 'mouse') { if (e.button === 1) { parmaklar.set(e.pointerId, yer(e)); tut = null; } else if (!is) basla(e); return; }
  if (is?.tip === 'pen' || performance.now() - sonKalem < 400) return; // avuç içi
  parmaklar.set(e.pointerId, yer(e)); tut = null;
  if (parmaklar.size === 1 && !kalemVar) basla(e); else vazgec();
});
alan.addEventListener('pointermove', e => {
  if (is && e.pointerId === is.id) {
    const bas = is.o?.p?.length || 0; for (const q of e.getCoalescedEvents?.().length ? e.getCoalescedEvents() : [e]) ekle(q);
    if (is.t !== 'cizgi' || is.o.p.length > bas) canliCiz(bas); return;
  }
  if (!parmaklar.has(e.pointerId)) return;
  parmaklar.set(e.pointerId, yer(e));
  const P = [...parmaklar.values()].slice(0, 2), m = P.reduce((a, p) => [a[0] + p[0] / P.length, a[1] + p[1] / P.length], [0, 0]), u = P.length > 1 ? Math.hypot(P[0][0] - P[1][0], P[0][1] - P[1][1]) : 0;
  if (tut && tut.n === P.length) { G.x += m[0] - tut.m[0]; G.y += m[1] - tut.m[1]; if (u && tut.u) yakin(u / tut.u, m); ciz(); }
  tut = { m, u, n: P.length };
});
const yakin = (k, [x, y]) => { const s = Math.max(2, Math.min(160, G.s * k)), q = s / G.s; G.x = x - (x - G.x) * q; G.y = y - (y - G.y) * q; G.s = s; };
for (const t of ['pointerup', 'pointercancel']) alan.addEventListener(t, e => {
  if (e.pointerType === 'pen') sonKalem = performance.now();
  parmaklar.delete(e.pointerId); tut = null;
  if (is && e.pointerId === is.id) t === 'pointerup' ? bitir() : vazgec();
});
alan.addEventListener('wheel', e => { e.preventDefault(); if (is) return; yakin(Math.exp(-e.deltaY * .0015), yer(e)); ciz(); }, { passive: false });
alan.addEventListener('contextmenu', e => e.preventDefault());

// ---------- gönder ----------
function resim() {
  const alt = B.tur === 'yeni' ? 7 : 2, W = B.w + 4, H = B.h + 2 + alt, s = Math.min(24, 3000 / Math.max(W, H)), c = ele('canvas', { width: Math.round(W * s), height: Math.round(H * s) }), g = c.getContext('2d');
  g.fillStyle = '#f4efe2'; g.fillRect(0, 0, c.width, c.height); g.setTransform(s, 0, 0, -s, 3 * s, (B.h + 1) * s); sahne(g, O, s); return c.toDataURL('image/png');
}
$('gonder').onclick = () => { $('gAd').value = B.ad; $('gNot').value = ''; $('gonderKutu').returnValue = ''; $('gonderKutu').showModal(); };
$('gonderKutu').onclose = async () => {
  if ($('gonderKutu').returnValue !== 'gonder') return;
  const { im, oda, ...b } = B; $('gonder').disabled = true;
  try {
    const govde = JSON.stringify({ surum: 1, ad: $('gAd').value.trim() || B.ad, not: $('gNot').value.trim(), tur: B.tur, w: B.w, h: B.h, taban: b.anahtar, kaynak: B.kaynak, olceksiz: !!B.olceksiz, oda: oda || null, ogeler: O, resim: resim() });
    await api('cizim', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: govde });
    mesaj('Gönderildi. Claude\'a "çizime bak" yaz.', 6);
  } catch (e) { mesaj((e instanceof TypeError ? 'Bilgisayara ulaşılamadı.' : e.message) + ' Çizimin tablette duruyor.', 8); }
  $('gonder').disabled = false;
};
let surum = null;
setInterval(async () => { // liste açıkken başka chatlerde tasarlanan odalar kendiliğinden gelir
  if (document.hidden || $('liste').hidden) return;
  try { const y = (await (await api('surum')).json()).surum, eski = surum; surum = y; if (eski && eski !== y && !$('liste').hidden) listele(); } catch { /* PC kapalı; sonra yine sorar */ }
}, 5000);
listele();
