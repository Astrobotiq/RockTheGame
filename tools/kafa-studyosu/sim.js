// Kafa yağmurunun hareketi: sabit tohumlu 2D fizik. 2D önizleme ve Blender aynı kareleri kullanır.
// Birim: 1080×1920 tuval pikseli, y aşağı. node sim.js <cikti.json> ile dışa aktarılır.
(function (root) {
  const W = 1080, H = 1920, FPS = 60;
  const DEFAULTS = { seed: 77, count: 34, rMin: 118, rMax: 192, size: 1, seconds: 7 };
  const step = (x) => { x = Math.min(1, Math.max(0, x)); return x * x * (3 - 2 * x); };
  /**
   * Çizim için titremesiz değerler. Konum ve dönme zamanda hafifçe yumuşatılır (gecikme yok, iki yana bakar).
   * near: kaç yüzeye değiyor (kesirli; tam sayı olsa kafa tek karede şişer), fall: düşüyor mu 0–1,
   * ouch: ağız açık mı (en az HOLD kare sürer). hvx/hvy: ham hız, çarpma sesleri için.
   */
  function settle(frames, W, H, open) {
    const HOLD = 24, tracks = new Map();
    frames.forEach((fr, f) => { for (const p of fr) { if (!tracks.has(p.id)) tracks.set(p.id, { f0: f, a: [] }); tracks.get(p.id).a.push(p); } });
    const blur = (a, key, sig) => {
      const n = Math.ceil(sig * 2.5), w = Array.from({ length: n + 1 }, (_, i) => Math.exp(-i * i / (2 * sig * sig))), v = a.map((p) => p[key]);
      a.forEach((p, i) => { let s = 0, t = 0; const m = Math.min(n, i, a.length - 1 - i); for (let k = -m; k <= m; k++) { s += v[i + k] * w[Math.abs(k)]; t += w[Math.abs(k)]; } p[key] = s / t; });
    };
    for (const { a } of tracks.values()) { for (const p of a) { p.hvx = p.vx; p.hvy = p.vy; } for (const k of ['x', 'y', 'rot', 'vx', 'vy']) blur(a, k, 1.6); }
    frames.forEach((fr, f) => { for (const p of fr) {
      let n = 0; const add = (d) => { n += step((1.1 * p.r - d) / (.14 * p.r)); };
      add(W - p.x); add(p.x); if (f <= open) add(H - p.y);
      for (const q of fr) { if (q === p) continue; const D = Math.hypot(q.x - p.x, q.y - p.y); if (D > 1 && D < (p.r + q.r) * 1.35) add((D * D + p.r * p.r - q.r * q.r) / (2 * D) - 1); }
      p.near = n; p.fall = step((Math.hypot(p.vx, p.vy) - 600) / 700);
    } });
    for (const { a } of tracks.values()) {
      blur(a, 'near', 4); blur(a, 'fall', 4);
      let on = true, t = HOLD; for (const p of a) { const want = p.fall > (on ? .3 : .7) || p.near > (on ? 5 : 5.8); if (want !== on && t >= HOLD) { on = want; t = 0; } t++; p.ouch = on; }
    }
  }
  /** Boşalma süresi önce ölçülür, sonra zemin olabildiğince geç açılır: sonda uzun boş ekran kalmaz. */
  function simulate(opt) {
    const a = run(opt, 144); let last = a.open;
    a.frames.forEach((fr, f) => { if (fr.some((p) => p.y - p.r * 2.6 <= H)) last = f; });
    for (const extra of [6, 16, 30]) { const d = last - a.open + extra; if (d >= 144) break; const s = run(opt, d); if (s.clean) return s; }
    return a;
  }
  function run(opt, drain) {
    const o = { ...DEFAULTS, ...opt }, FB = Math.round(o.seconds * FPS), open = FB - drain;
    let sd = o.seed; const rnd = () => (sd = (sd * 16807) % 2147483647) / 2147483647;
    const gap = open * (5.4 * 39 / 276) / Math.max(1, o.count - 1);
    const b = Array.from({ length: o.count }, (_, i) => {
      const r = (o.rMin + rnd() * (o.rMax - o.rMin)) * o.size;
      return { id: i, r, x: r + rnd() * (W - 2 * r), y: -r * 1.6, px: 0, py: 0, rot: (rnd() - .5) * 1.6, w: (rnd() - .5) * 5, born: Math.round(2 + i * gap), look: [(rnd() - .3) * 1.2, rnd() - .4], bl: rnd() };
    });
    const sub = 4, dt = 1 / FPS / sub, frames = [], DAMP = .03, FR = .004, PACK = .86, /* 1'den küçük: kafalar iç içe geçer, ezilir, boşluk kapanır */ lim = (v, m) => Math.max(-m * dt, Math.min(m * dt, v));
    for (let f = 0; f < FB; f++) {
      // Yer varsa doğar; yığın yukarı taştıysa hiç eklenmez, yoksa içeride doğan kafa yığını iter ve titretir.
      for (const p of b) if (f === p.born) {
        const free = (x) => b.every((q) => !q.live || Math.hypot(q.x - x, q.y - p.y) > (q.r + p.r) * .95);
        const xs = [p.x, ...Array.from({ length: 24 }, (_, i) => p.r + i / 23 * (W - 2 * p.r)).sort((a, c) => Math.abs(a - p.x) - Math.abs(c - p.x))], x = xs.find(free);
        if (x === undefined) continue; p.live = true; p.x = p.px = x; p.py = p.y - 900 * dt;
      }
      const on = b.filter((p) => p.live);
      for (let s = 0; s < sub; s++) {
        for (const p of on) { const vx = lim((p.x - p.px) * .998, 1500), vy = Math.max(-500 * dt, (p.y - p.py) * .998); /* sıkışan kafa fırlamasın */ p.px = p.x; p.py = p.y; p.x += vx; p.y += vy + (f < open ? 4300 : 6500) * dt * dt; p.hit = 0; }
        for (let it = 0; it < 5; it++) {
          for (let i = 0; i < on.length; i++) for (let j = i + 1; j < on.length; j++) {
            const p = on[i], q = on[j], dx = q.x - p.x, dy = q.y - p.y, d = Math.hypot(dx, dy) || 1, ov = (p.r + q.r) * PACK - d; if (ov <= 0) continue;
            const k = ov * .22 / d; p.x -= dx * k; p.y -= dy * k; q.x += dx * k; q.y += dy * k; p.hit = q.hit = 1;
          }
          for (const p of on) {
            if (p.x < p.r) { p.x += (p.r - p.x) * .5; p.hit = 1; } if (p.x > W - p.r) { p.x -= (p.x - W + p.r) * .5; p.hit = 1; }
            if (f < open && p.y > H - p.r) { p.y -= (p.y - H + p.r) * .5; p.hit = 1; }
          }
        }
        // Jöle sönümü: değen çiftlerin hız farkı azalır, yığın durulur; birlikte düşüş yavaşlamaz.
        for (let i = 0; i < on.length; i++) for (let j = i + 1; j < on.length; j++) {
          const p = on[i], q = on[j]; if (Math.hypot(q.x - p.x, q.y - p.y) > (p.r + q.r) * PACK) continue;
          const ax = ((q.x - q.px) - (p.x - p.px)) * DAMP, ay = ((q.y - q.py) - (p.y - p.py)) * DAMP; p.px -= ax; p.py -= ay; q.px += ax; q.py += ay;
        }
        for (const p of on) { if (p.hit) { const k = f < open && p.y > H - p.r * 1.05 ? .12 : FR; p.px += (p.x - p.px) * k; p.py += (p.y - p.py) * k; p.w += ((p.x - p.px) / dt / p.r - p.w) * .06; } p.rot += p.w * dt; }
      }
      frames.push(on.map((p) => ({ id: p.id, x: p.x, y: p.y, r: p.r, rot: p.rot, vx: (p.x - p.px) / dt, vy: (p.y - p.py) / dt, look: p.look, bl: p.bl })));
    }
    settle(frames, W, H, open);
    // Son karede ekranda kafa (ya da tacı) kaldıysa döngü dikişi görünür.
    const clean = frames[FB - 1].every((p) => p.y - p.r * 2.6 > H);
    return { W, H, fps: FPS, open, count: o.count, clean, frames };
  }
  root.KafaSim = { simulate, DEFAULTS };
  if (typeof module !== 'undefined') module.exports = root.KafaSim;
  if (typeof require !== 'undefined' && require.main === module) require('fs').writeFileSync(process.argv[2], JSON.stringify(simulate(JSON.parse(process.argv[3] || '{}'))));
})(typeof window !== 'undefined' ? window : globalThis);
