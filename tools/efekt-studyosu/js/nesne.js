// Dünya nesneleri ve kendi fikirleri. Her nesnenin üç fikri vardır (p.pal: 0-2); p yoksa nesne bugünkü hâliyle çizilir.
// Fikirler karakterin stillerini kullanmaz: blok kendi karelerinden, pena kendi telinden tepki verir. Kalan nesneler js/dunya.js'de.
(function (root) {
  const { INK, PAPER, clamp, lerp, rnd } = CORE, { at } = MOVE, PI = Math.PI, out = (u) => 1 - (1 - clamp(u, 0, 1)) ** 3;
  const IDEAS = { kir: ['İçe kapanan kareler', 'Dönen karo', 'Dökülen çerçeveler'], pena: ['Titreşen tel', 'Akor vuruşu', 'Dönen pena'] };
  const begin = (m, id) => m.events.find((e) => e.fx === id);
  const inside = (g, x, y, f) => { g.save(); g.translate(x, y); f(); g.restore(); };

  /* ---- kırılan blok: iç içe dört kare. Collider kırılma başladıktan 0,25 sn sonra kapanır; o ana kadar dış kare durur ---- */
  const TILE = ['#ea4335', '#fbbc05', '#34a853', '#4285f3'], HALF = [0.5, 0.375, 0.25, 0.125], GONE = 0.25;
  const square = (g, c, h) => { if (h > 0.01) { g.fillStyle = c; g.fillRect(-h, -h, h * 2, h * 2); } };
  const tile = (g, k = () => 1) => TILE.forEach((c, i) => square(g, c, HALF[i] * k(i)));
  function frame(g, i, s) { const a = HALF[i] * s, b = i < 3 ? HALF[i + 1] * s : 0, box = () => { g.beginPath(); g.rect(-a, -a, a * 2, a * 2); if (b) { g.moveTo(-b, -b); g.lineTo(-b, b); g.lineTo(b, b); g.lineTo(b, -b); g.closePath(); } }; box(); g.lineJoin = 'round'; g.lineWidth = 0.055; g.strokeStyle = INK; g.stroke(); g.fillStyle = TILE[i]; g.fill(); }
  function block(g, a, p, i, n) {
    if (a < 0) return tile(g);
    const s = p.size, side = i - (n - 1) / 2 || 0.5;
    if (p.pal === 0) { // en içteki kareden başlayarak birer birer kapanır, en son dış kare
      const end = GONE + 0.1 * p.life; if (a >= end) return;
      return tile(g, (k) => { const u = k ? (a - (3 - k) * 0.045) / 0.1 : (a - 0.16) / (end - 0.16); return u <= 0 ? 1 : u >= 1 ? 0 : (1 + 0.45 * s * Math.sin(u * PI) * (k ? 1 : 0)) * (1 - u * u); });
    }
    const L = 0.5 * p.life, b = a - GONE, q = b / L;
    if (p.pal === 1) { // önce titrer, sonra karo gibi dönerek düşer; arkası kâğıt
      if (b < 0) { g.rotate(Math.sin(a * 55) * 0.09 * s * Math.min(1, a / 0.1)); return tile(g); } if (q >= 1) return;
      const f = Math.cos(b * 13), z = q > 0.7 ? (1 - q) / 0.3 : 1; g.translate(side * 1.1 * b * p.spread, 1.6 * b - 13 * b * b); g.rotate(side * b * 1.4); g.scale(z, z * (Math.abs(f) < 0.08 ? 0.08 : f)); g.fillStyle = INK; g.fillRect(-0.55, -0.55, 1.1, 1.1); if (f > 0) tile(g); else { square(g, PAPER, 0.5); square(g, TILE[0], 0.3); square(g, PAPER, 0.2); } return;
    }
    if (b < 0) return tile(g, (k) => 1 - (k ? 0.22 * s * Math.sin(clamp(a / GONE, 0, 1) * PI * 2.5 + k) * a / GONE : 0)); // kareler gevşer
    if (q >= 1) return;
    for (let k = 0; k < 4; k++) inside(g, side * (0.6 + k * 0.7) * b * p.spread * 1.8 + (rnd(i * 5 + k) - 0.5) * b * 5, (5.4 - k * 2.1) * b * s - 15 * b * b, () => { g.rotate((rnd(i * 7 + k) - 0.5) * 7 * b); frame(g, k, q > 0.7 ? (1 - q) / 0.3 : 1); });
  }
  function blocks(g, m, t, p, img) {
    const [x, y, n] = m.blocks;
    for (let i = 0; i < n; i++) { const a = t - m.start[i];
      if (p) { inside(g, x + i + 0.5, y - 0.5, () => block(g, a, p, i, n)); continue; }
      const f = Math.max(0, Math.floor(a * 20)); if (f < 4) inside(g, x + i, y, () => { g.scale(1, -1); g.imageSmoothingEnabled = false; g.drawImage(img.kirik, f * 16, 0, 16, 16, 0, 0, 1.01, 1); }); }
  }

  /* ---- pena ve teller ---- */
  const RED = '#fc1e00', FLY = 0.4;
  function pick(g, x, y, rot = 0, sx = 1, s = 1, back = false) { inside(g, x, y, () => { g.rotate(rot); g.scale((Math.abs(sx) < 0.1 ? 0.1 : sx) * s, -s); g.beginPath(); g.moveTo(-0.55, -0.45); g.quadraticCurveTo(0, -0.85, 0.55, -0.45); g.quadraticCurveTo(0.5, 0.25, 0, 0.7); g.quadraticCurveTo(-0.5, 0.25, -0.55, -0.45); g.closePath(); g.lineJoin = 'round'; g.strokeStyle = INK; g.lineWidth = 0.22; g.stroke(); g.fillStyle = back ? PAPER : RED; g.fill(); }); }
  const line = (g, P, w, c) => { g.beginPath(); P.forEach((q, i) => (i ? g.lineTo(...q) : g.moveTo(...q))); g.lineCap = g.lineJoin = 'round'; g.lineWidth = w; g.strokeStyle = c; g.stroke(); };
  const wire = (g, P, w = 0.1) => { if (P.length > 1) { line(g, P, w + 0.13, INK); line(g, P, w, RED); } };
  function door(g, m, t, r, p) {
    const [x] = m.door; g.fillStyle = INK; g.fillRect(x - 0.6, 4.7, 1.2, 0.5); g.fillRect(x - 0.6, 0, 1.2, 0.4); for (const o of [-0.35, 0, 0.35]) g.fillRect(x + o - 0.04, 0.4, 0.08, 4.3);
    const t0 = begin(m, 'pena').t, a = t - t0; if (!p || a < 0) return pick(g, r.ox, r.oy);
    const s = p.size, spot = (u) => { const q = at(m, t0 + clamp(u, 0, FLY)); return [q.ox, q.oy]; };
    if (p.pal === 0) { // alındığı yerle pena arasında gerilen, titreşen tel; varınca kapıya çekilir
      const pull = 0.3 * p.life, from = a < FLY ? 0 : out((a - FLY) / pull), P = [];
      if (from < 1) { const A = spot(0), B = spot(a), amp = 0.42 * s * Math.exp(-2.2 * a) * (1 - from), dx = B[0] - A[0], dy = B[1] - A[1], l = Math.hypot(dx, dy) || 1; for (let i = 0; i <= 40; i++) { const u = lerp(from, 1, i / 40), v = amp * Math.sin(i / 40 * PI * 3) * Math.cos(a * 70) * Math.min(1, l / 2); P.push([A[0] + dx * u - dy / l * v, A[1] + dy * u + dx / l * v]); } wire(g, P); }
      return pick(g, r.ox, r.oy, a < FLY ? Math.sin(a * 70) * 0.18 * s : 0);
    }
    if (p.pal === 1) { // pena yolda üç kez tele vurur gibi sallanır; her vuruş arkada titreyen üç kısa tel bırakır
      const HIT = [0.03, 0.15, 0.27], L = 0.32 * p.life;
      for (const h of HIT) { const q = (a - h) / L; if (q < 0 || q >= 1) continue; const [x0, y0] = spot(h), [x1, y1] = spot(h + 0.01), d = Math.atan2(y1 - y0, x1 - x0); inside(g, x0, y0, () => { g.rotate(d); for (let k = -1; k <= 1; k++) { const len = 0.8 * s * (1 - 0.25 * Math.abs(k)) * (1 - q * q), P = []; for (let i = 0; i <= 12; i++) { const u = i / 12 * 2 - 1; P.push([k * 0.36 + 0.22 * s * (1 - q) * Math.cos(u * PI / 2) * Math.cos(q * 26 + k), u * len]); } wire(g, P, 0.07); } }); }
      return pick(g, r.ox, r.oy, a < FLY ? -Math.sin(a / 0.12 * PI * 2) * 0.65 * s : 0);
    }
    // para gibi döner: kırmızı yüz, kâğıt arka; alınınca bir an büyür. Tur sayısı tam olduğu için kapıya düz oturur
    const f = a < FLY ? Math.cos(a / FLY * PI * 2 * Math.max(1, Math.round(3 * s))) : 1; pick(g, r.ox, r.oy, 0, f, 1 + 0.55 * s * Math.sin(clamp(a / (0.16 * p.life), 0, 1) * PI), f < 0);
  }

  root.NESNE = { IDEAS: { ...IDEAS, ...DUNYA.IDEAS }, draw(g, m, t, r, p, img) { if (m.blocks) blocks(g, m, t, p, img); if (m.door) door(g, m, t, r, p); if (m.obj) DUNYA.draw(g, m, t, r, p); } };
})(globalThis);
