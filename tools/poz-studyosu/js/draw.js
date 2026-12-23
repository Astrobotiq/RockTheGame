// Bir kareyi tuvale çizer: pürüzsüz (vektör) ya da pixel art. Dışa aktarma da aynı çizimi kullanır.
(function (root) {
  const { W, PALETTE: C, GROUND } = root.Poz;
  const make = (w, h = w) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
  const poly = (g, pts, fill) => { g.beginPath(); pts.forEach((p, i) => g[i ? 'lineTo' : 'moveTo'](p[0], p[1])); g.closePath(); g.fillStyle = fill; g.fill(); g.strokeStyle = fill; g.lineWidth = 0.5; g.stroke(); };
  const line = (g, pts, w, color) => { g.beginPath(); pts.forEach((p, i) => g[i ? 'lineTo' : 'moveTo'](p[0], p[1])); g.lineWidth = w; g.strokeStyle = color; g.stroke(); };

  function leg(g, l, far) {
    const main = far ? C[3] : C[2];
    line(g, [l.hip, l.knee, l.foot], 2.5, main); line(g, [l.heel, l.toe], 3, main);
    if (!far) line(g, [[l.heel[0] + 0.3, l.heel[1] + 1], [l.toe[0] + 0.2, l.toe[1] + 1]], 1, C[3]);
  }
  // Idle 1. karedeki taç ve kafanın pürüzsüz hali.
  function head(g, f) {
    const p = f.pose, sy = p.squash, sx = 1 / Math.sqrt(sy);
    g.save(); g.translate(p.hx + p.lean, p.hy + 1); g.scale(sx, sy); g.translate(-32, -47);
    g.save(); g.translate(0, f.late * 0.8 - p.hat / p.squash); g.transform(1, 0, -p.crown, 1, p.crown * 24, 0); g.translate(0, 25); g.scale(1, f.tall); g.translate(0, -25);
    poly(g, [[17, 11], [26, 17.3], [27.7, 11], [33.4, 17.2], [38.5, 8], [38.2, 14], [36, 23], [34, 27], [26, 27]], C[4]);
    poly(g, [[17, 11], [26, 17.3], [25.2, 18.6], [20.5, 14.6]], C[6]);
    poly(g, [[38.5, 8], [33.4, 17.2], [33.4, 27], [34, 27], [36, 23], [38.2, 14]], C[5]);
    poly(g, [[38.5, 8.5], [38.2, 14], [36, 23], [35, 25], [37.3, 14]], C[6]);
    g.restore();
    const e = (x, y, rx, ry, c) => { g.beginPath(); g.ellipse(x, y, rx, ry, 0, 0, 7); g.fillStyle = c; g.fill(); };
    g.save(); g.beginPath(); g.ellipse(33, 35.7, 12, 11, 0, 0, 7); g.clip();
    e(33, 35.7, 12.2, 11.2, C[3]); e(29.4, 34.8, 12, 12, C[2]); e(26.2, 34.6, 12, 13, C[1]); g.restore();
    g.restore();
  }
  function eyes(g, f) {
    const p = f.pose; g.save(); g.translate(p.hx + p.lean, p.hy + 1); g.scale(1 / Math.sqrt(p.squash), p.squash);
    for (const x of [1, 10]) {
      g.beginPath(); g.arc(x, -13, 6.2, 0, 7); g.fillStyle = '#fff'; g.fill(); g.lineWidth = 1; g.strokeStyle = C[3]; g.stroke();
      g.beginPath(); g.ellipse(x + 1 + p.look, -13 + p.gaze, 2, 2.7, 0, 0, 7); g.fillStyle = '#0e0e0e'; g.fill();
      g.beginPath(); g.arc(x + 1.7 + p.look, -14.2 + p.gaze, 0.7, 0, 7); g.fillStyle = '#fff'; g.fill();
      if (p.lid > 0.02) { g.save(); g.beginPath(); g.arc(x, -13, 6.2, 0, 7); g.clip(); g.fillStyle = C[2]; g.fillRect(x - 7, -20, 14, 13.4 * p.lid); g.fillStyle = C[3]; g.fillRect(x - 7, -20.4 + 13.4 * p.lid, 14, 0.9); g.restore(); }
    }
    g.restore();
  }

  // Pixel art modunda gözler: 12 piksellik sert kenarlı daire ve 4x5 göz bebeği.
  function pixelEyes(g, f, S) {
    const p = f.pose, y0 = Math.round(p.hy + 1 - 13 * p.squash), x0 = Math.round(p.hx + p.lean);
    const dot = (x, y, w, h, c) => { g.fillStyle = c; g.fillRect(x * S, y * S, w * S, h * S); };
    for (const x of [x0 + 1, x0 + 10]) {
      for (let j = -6; j < 6; j++) for (let i = -6; i < 6; i++) { const d = Math.hypot(i + 0.5, j + 0.5); if (d < 6.1) dot(x + i, y0 + j, 1, 1, d < 5.1 ? '#fff' : C[3]); }
      const lx = x + Math.round(p.look), ly = y0 + Math.round(p.gaze), lid = Math.round(p.lid * 11);
      for (let j = ly - 2; j < ly + 3; j++) for (let i = lx - 1; i < lx + 3; i++) if (Math.hypot(i - x + 0.5, j - y0 + 0.5) < 5.1) dot(i, j, 1, 1, i === lx + 1 && j < ly ? '#fff' : '#0e0e0e');
      for (let j = -6; j < -6 + lid; j++) for (let i = -6; i < 6; i++) if (Math.hypot(i + 0.5, j + 0.5) < 5.1) dot(x + i, y0 + j, 1, 1, j === lid - 7 ? C[3] : C[2]);
    }
  }

  // o: { S, pixel, xray, dress, head, feet, eyes }
  function frame(f, o) {
    const flat = upright(f, o), deg = o.turn === false ? 0 : f.pose.rot; if (!deg) return flat;
    const n = flat.width, out = make(n), g = out.getContext('2d'), [cx, cy] = root.Poz.CENTER;
    if (!o.pixel) { g.translate(cx * o.S, cy * o.S); g.rotate(deg * Math.PI / 180); g.drawImage(flat, -cx * o.S, -cy * o.S); return out; }
    // Pixel art: her hedef piksel en yakın kaynağı alır, renkler karışmaz.
    const src = flat.getContext('2d').getImageData(0, 0, n, n).data, im = g.createImageData(n, n), S = o.S;
    for (let y = 0; y < W; y++) for (let x = 0; x < W; x++) {
      const q = root.Poz.turn([x + 0.5, y + 0.5], -deg), X = Math.floor(q[0] + 1e-6), Y = Math.floor(q[1] + 1e-6); if (X < 0 || Y < 0 || X >= W || Y >= W) continue;
      for (let j = 0; j < S; j++) for (let i = 0; i < S; i++) { const a = ((Y * S + j) * n + X * S + i) * 4, b = ((y * S + j) * n + x * S + i) * 4; for (let k = 0; k < 4; k++) im.data[b + k] = src[a + k]; }
    }
    g.putImageData(im, 0, 0); return out;
  }
  function upright(f, o) {
    const S = o.S, out = make(W * S), g = out.getContext('2d');
    g.lineCap = g.lineJoin = 'round';
    const px = (show) => {
      const buf = root.Poz.paint(f.drape, f.pose, f.cloth, root.PozSprites, show, f.late, f.tall), c = make(W), q = c.getContext('2d'), im = q.createImageData(W, W);
      buf.forEach((v, i) => { if (v) { for (let k = 0; k < 3; k++) im.data[i * 4 + k] = parseInt(C[v].slice(1 + k * 2, 3 + k * 2), 16); im.data[i * 4 + 3] = 255; } });
      q.putImageData(im, 0, 0); g.imageSmoothingEnabled = false; g.drawImage(c, 0, 0, W * S, W * S);
    };
    const vec = (fn) => { g.save(); g.scale(S, S); fn(); g.restore(); };
    const legs = () => vec(() => { leg(g, f.drape.legs.f, true); leg(g, f.drape.legs.n, false); });
    if (o.feet !== false) o.pixel ? px({ head: false, dress: false }) : legs();
    if (o.dress !== false) {
      g.globalAlpha = o.xray ? 0.45 : 1;
      if (o.pixel) px({ head: false, feet: false });
      else { const c = make(W * S); c.getContext('2d').putImageData(new ImageData(root.Poz.smoothCloth(f.drape, f.pose, f.cloth, S), W * S), 0, 0); g.drawImage(c, 0, 0); }
      g.globalAlpha = 1;
    }
    if (o.head !== false) { o.pixel ? px({ feet: false, dress: false }) : vec(() => head(g, f)); if (o.eyes) o.pixel ? pixelEyes(g, f, S) : vec(() => eyes(g, f)); }
    if (o.xray && S >= 4) vec(() => { for (const [k, c] of [['f', '#8fb4ff'], ['n', '#fff8e6']]) { const l = f.drape.legs[k]; line(g, [l.hip, l.knee, l.foot], 0.9, '#140C1C'); line(g, [l.hip, l.knee, l.foot], 0.45, c); line(g, [l.heel, l.toe], 0.45, c); } });
    return out;
  }
  function strip(frames, o) {
    const w = W * o.S, c = make(w * frames.length, w), g = c.getContext('2d');
    frames.forEach((f, i) => g.drawImage(frame(f, o), i * w, 0)); return c;
  }
  root.PozDraw = { frame, strip, make };
})(globalThis);
