// Poz Stüdyosu çekirdeği: iskelet, ara kare, kumaş ve 64x64 piksel çizimi. DOM kullanmaz.
// Koordinatlar sprite pikseli (y aşağı). Karakter sağa bakar, ışık soldan gelir.
(function (root) {
  const W = 64, GROUND = 59, ANKLE = 56.5, HIP_Y = 46, WAIST = 6.4, SS = 4;
  const PALETTE = [null, '#ff51de', '#c73fad', '#97338a', '#fff157', '#d7d044', '#bbb53b', '#ff6736', '#e25b2f', '#ce532b'];
  const CLOTH = { len: 13, full: 13, lag: 0.45, leg: 1, dither: 0.07, bone: 6, grow: 0, bounce: 1, fold: 1 };
  const POSE = { hx: 32, hy: HIP_Y, nx: 30.5, ny: ANKLE, fx: 33.5, fy: ANKLE, nb: 1, fb: 1, lean: 0, squash: 1, crown: 0, sway: 0, lift: 0, rot: 0, wall: 0, hat: 0, look: 0, gaze: 0, lid: 0 }; // hat: tacın kafadan yüksekliği; look/gaze: göz bebeği (yan/dikey); lid: göz kapağı 0-1
  const LEDGE = 36, WALL = 46, CENTER = [32, 34]; // duvar hizası (pose.wall = 1) ve gövdenin dönme merkezi
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v)), lerp = (a, b, t) => a + (b - a) * t;
  const smooth = (a, b, v) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
  const pose = (o) => ({ ...POSE, ...o });

  // Kalça + ayak hedefinden diz. Ayak uzanamayacağı yerdeyse bacak boyuna, zemindeyse zemine kırpılır.
  function leg(p, side, bone) {
    const hip = [p.hx + (side === 'n' ? -1.5 : 1.5), p.hy];
    let fx = p[side + 'x'], fy = Math.min(p[side + 'y'], ANKLE);
    let dx = fx - hip[0], dy = fy - hip[1], d = Math.hypot(dx, dy) || 0.001;
    const max = bone * 2 - 0.05;
    if (d > max) { fx = hip[0] + dx * max / d; fy = hip[1] + dy * max / d; dx = fx - hip[0]; dy = fy - hip[1]; d = max; }
    const h = Math.sqrt(Math.max(0, bone * bone - d * d / 4)) * (p[side + 'b'] < 0 ? -1 : 1);
    const knee = [hip[0] + dx / 2 + dy / d * h, hip[1] + dy / 2 - dx / d * h];
    const foot = [fx, fy], grip = p.wall * smooth(WALL - 6, WALL - 3, fx), shin = [(fx - knee[0]) / bone, (fy - knee[1]) / bone];
    const air = smooth(0.4, 2.5, ANKLE - fy);
    let dir = [lerp(lerp(1, shin[1], air), 0, grip), lerp(lerp(0, -shin[0], air), -1, grip)]; // duvarda taban duvara, burun yukarı
    const dl = Math.hypot(...dir) || 1; dir = [dir[0] / dl, dir[1] / dl];
    const heel = [fx - dir[1], fy + dir[0]];
    return { hip, knee, foot, heel, toe: [heel[0] + dir[0] * 3.3, heel[1] + dir[1] * 3.3] };
  }
  const solve = (p, bone = CLOTH.bone) => ({ n: leg(p, 'n', bone), f: leg(p, 'f', bone) });

  // Diz sürüklenince üst bacak döner, alt bacak yönünü korur.
  function dragKnee(p, side, to, bone = CLOTH.bone) {
    const l = leg(p, side, bone), dx = to[0] - l.hip[0], dy = to[1] - l.hip[1], d = Math.hypot(dx, dy) || 1;
    const k = [l.hip[0] + dx / d * bone, l.hip[1] + dy / d * bone];
    const foot = [k[0] + l.foot[0] - l.knee[0], Math.min(ANKLE, k[1] + l.foot[1] - l.knee[1])];
    const cross = (foot[0] - l.hip[0]) * (k[1] - l.hip[1]) - (foot[1] - l.hip[1]) * (k[0] - l.hip[0]);
    return { [side + 'x']: foot[0], [side + 'y']: foot[1], [side + 'b']: cross <= 0 ? 1 : -1 };
  }

  // Ana kareler arasını Catmull-Rom ile doldurur; döngüde son kareden başa sarar.
  function poseAt(keys, frame, frames, loop) {
    const ks = Object.keys(keys).map(Number).filter((k) => k < frames).sort((a, b) => a - b);
    if (!ks.length) return pose();
    if (keys[frame]) return pose(keys[frame]);
    if (ks.length === 1) return pose(keys[ks[0]]);
    const at = (i) => {
      const m = ks.length;
      if (loop) { const w = Math.floor(i / m); return { t: ks[i - w * m] + w * frames, p: pose(keys[ks[i - w * m]]) }; }
      const c = clamp(i, 0, m - 1); return { t: ks[c], p: pose(keys[ks[c]]) };
    };
    let i = -1; while (i + 1 < ks.length && ks[i + 1] < frame) i++;
    if (!loop) { if (i < 0) return at(0).p; if (i === ks.length - 1) return at(i).p; }
    const a = at(i - 1), b = at(i), c = at(i + 1), d = at(i + 2), span = c.t - b.t, u = (frame - b.t) / span, out = {};
    for (const k in POSE) {
      if (k === 'nb' || k === 'fb') { out[k] = u < 0.5 ? b.p[k] : c.p[k]; continue; }
      const m1 = c.t === a.t ? 0 : (c.p[k] - a.p[k]) / (c.t - a.t) * span, m2 = d.t === b.t ? 0 : (d.p[k] - b.p[k]) / (d.t - b.t) * span;
      const u2 = u * u, u3 = u2 * u;
      out[k] = (2 * u3 - 3 * u2 + 1) * b.p[k] + (u3 - 2 * u2 + u) * m1 + (-2 * u3 + 3 * u2) * c.p[k] + (u3 - u2) * m2;
    }
    out.ny = Math.min(out.ny, ANKLE); out.fy = Math.min(out.fy, ANKLE);
    return out;
  }

  // Bacağın, kalçadan kumaş boyu kadar aşağıdaki kısmı: kumaşı içeriden iten çizgi.
  function covered(l, len, bone) {
    const pts = [l.hip], d = clamp(len, 1, bone * 2);
    if (d <= bone) pts.push([lerp(l.hip[0], l.knee[0], d / bone), lerp(l.hip[1], l.knee[1], d / bone)]);
    else { const t = (d - bone) / bone; pts.push(l.knee, [lerp(l.knee[0], l.foot[0], t), lerp(l.knee[1], l.foot[1], t)]); }
    return pts;
  }

  // Kumaş: belden sarkan 7 şerit, her biri 5 eklemli. Bel gövdeye bağlıdır; aşağı indikçe şerit gevşer,
  // bu yüzden etek ucu geriden gelir, savrulur ve kıvrılır. Bacaklar dış şeritleri dışarı iter.
  const ST = 7, SEG = 5, SUB = 8, PAD = 2.3;
  // Şeritlerin o pozdaki dinlenme yeri. vy: gövdenin kare başına düşey hızı (aşağı +).
  function restCloth(p, c, vy, legs) {
    const pile = Math.max(0, p.hy + c.len - p.lift - GROUND) * 0.45; // çömelince fazla kumaş yere yayılır
    const full = Math.max(WAIST, pile + c.full * (1 + clamp(vy * 0.055 * c.bounce, -0.2, 0.2))), len = Math.max(4, c.len - p.lift);
    const cx = p.hx, a = legs.n.foot[0], b = legs.f.foot[0], open = smooth(8, 18, Math.abs(a - b)), mid = (a + b) / 2;
    return Array.from({ length: ST }, (_, j) => {
      const u = j / (ST - 1) * 2 - 1, w = [cx + u * WAIST, p.hy], v = [u * (full - WAIST) + p.sway, c.len];
      const n = Math.hypot(u * (full - WAIST), c.len) / Math.hypot(...v), ex = w[0] + v[0] * n;
      // Bacaklar açıkken aradaki kumaş yukarı toplanır.
      const tuck = open * 1.5 * Math.max(0, 1 - Math.abs(ex - mid) / 6), ey = w[1] + v[1] * n - (c.len - len) - tuck - clamp(vy, -5, 2) * 0.6 * c.bounce;
      return Array.from({ length: SEG + 1 }, (_, i) => { const t = i / SEG; return [lerp(w[0], ex, t), lerp(w[1], Math.min(GROUND, ey), t)]; });
    });
  }
  // Dış şeridi, içerideki bacağın dışında tutar.
  function pushOut(row, cov, s) {
    for (const side of ['n', 'f']) for (let j = 1; j < cov[side].length; j++) for (let k = 0; k <= 5; k++) {
      const A = cov[side][j - 1], B = cov[side][j], x = lerp(A[0], B[0], k / 5) + s * PAD, y = lerp(A[1], B[1], k / 5);
      for (let i = 1; i <= SEG; i++) { const dy = row[i][1] - y, near = dy < 0 ? 1 - smooth(1.2, 4.2, -dy) : 1 - smooth(5, 11, dy), over = (x - row[i][0]) * s; if (over > 0) row[i][0] += s * over * near; }
    }
  }
  const mixPose = (a, b, t) => { const o = { ...b }; for (const k in POSE) if (k !== 'nb' && k !== 'fb') o[k] = lerp(a[k], b[k], t); return o; };

  // Bir karenin kumaşı. mem: önceki karenin şeritleri, hızları ve pozu.
  function drape(p, c, mem) {
    const legs = solve(p, c.bone), len = Math.max(4, c.len - p.lift), first = !mem;
    const from = mem ? mem.pose : p, vy = p.hy - from.hy, K = 0.5 * Math.exp(-4.5 * c.lag), hold = lerp(0.5, 0.85, c.lag);
    const spin = clamp((p.rot - from.rot) * 0.14, -9, 9) * c.bounce; // dönerken etek geride kalır
    let pos, vel;
    if (first) { pos = restCloth(p, c, 0, legs); vel = pos.map((r) => r.map(() => [0, 0])); }
    else { pos = mem.pos.map((r) => r.map((q) => q.slice())); vel = mem.vel.map((r) => r.map((q) => q.slice())); }
    let cov = null;
    for (let step = 1; step <= SUB; step++) {
      const q = mixPose(from, p, step / SUB); q.sway += spin; const L = solve(q, c.bone), goal = restCloth(q, c, vy, L);
      cov = { n: covered(L.n, len - 1.2, c.bone), f: covered(L.f, len - 1.2, c.bone) };
      for (let j = 0; j < ST; j++) {
        for (let i = 0; i <= SEG; i++) {
          if (!i) { pos[j][0] = goal[j][0].slice(); continue; }
          if (c.lag <= 0) { pos[j][i] = goal[j][i].slice(); continue; }
          const k = lerp(Math.max(K, 0.5), K, Math.pow(i / SEG, 0.7));
          for (const d of [0, 1]) { const v = vel[j][i][d] * hold + (goal[j][i][d] - pos[j][i][d]) * k; vel[j][i][d] = v; pos[j][i][d] += v; }
        }
        // Şerit en çok bu kadar uzar: gövde yükselirken etek yerde kalıp esner.
        for (let i = 1; i <= SEG; i++) {
          const A = pos[j][i - 1], B = pos[j][i], r = Math.hypot(goal[j][i][0] - goal[j][i - 1][0], goal[j][i][1] - goal[j][i - 1][1]);
          const dx = B[0] - A[0], dy = B[1] - A[1], d = Math.hypot(dx, dy) || 0.01, max = r * (1.02 + 0.4 * c.bounce), min = r * 0.6;
          const f = d > max ? max / d : d < min ? min / d : 1;
          B[0] = A[0] + dx * f; B[1] = Math.min(GROUND, Math.max(q.hy + i * 0.7, A[1] + dy * f)); if (q.wall > 0.5) B[0] = Math.min(WALL, B[0]);
        }
      }
      pushOut(pos[0], cov, -1); pushOut(pos[ST - 1], cov, 1);
      for (let i = 1; i <= SEG; i++) for (let j = 1; j < ST - 1; j++) { // şeritler sırasını korur, komşusuna yaslanır
        const x = lerp(pos[0][i][0], pos[ST - 1][i][0], j / (ST - 1)); pos[j][i][0] = lerp(pos[j][i][0], x, 0.5);
      }
    }
    // Esneyen kumaş daralır (hacim korunur); bacağın ittiği yer yine dışarıda kalır.
    const out = pos.map((r) => r.map((q) => q.slice())), tall = (pos[3][SEG][1] - p.hy) / len, thin = clamp(1 - (tall - 1) * 0.75 * c.bounce, 0.8, 1.15);
    for (let i = 1; i <= SEG; i++) { const m = out[3][i][0]; for (let j = 0; j < ST; j++) out[j][i][0] = m + (out[j][i][0] - m) * lerp(1, thin, i / SEG); }
    pushOut(out[0], cov, -1); pushOut(out[ST - 1], cov, 1);
    if (p.wall > 0.5) for (const r of out) for (const q of r) q[0] = Math.min(WALL, q[0]);
    const L = curve(out[0]), R = curve(out[ST - 1]), low = curve(out.map((r) => r[SEG])).slice(1, -1).map((q) => [q[0], Math.min(GROUND, q[1])]);
    return { legs, cov, poly: [...L, ...low, ...R.reverse()], hem: [out[0][SEG], out[ST - 1][SEG]], hemMid: out[3][SEG], vy, stir: vel.reduce((m, r) => m + Math.hypot(...r[SEG]), 0) / ST * SUB, mem: { pos, vel, pose: p } };
  }
  // Noktalardan geçen yumuşak eğri (Catmull-Rom).
  function curve(pts, n = 5) {
    const o = [];
    for (let i = 0; i + 1 < pts.length; i++) {
      const a = pts[Math.max(0, i - 1)], b = pts[i], c = pts[i + 1], d = pts[Math.min(pts.length - 1, i + 2)];
      for (let k = 0; k < n; k++) { const t = k / n; o.push([0, 1].map((x) => 0.5 * (2 * b[x] + (c[x] - a[x]) * t + (2 * a[x] - 5 * b[x] + 4 * c[x] - d[x]) * t * t + (3 * b[x] - a[x] - 3 * c[x] + d[x]) * t * t * t))); }
    }
    o.push(pts[pts.length - 1].slice()); return o;
  }

  const segDist = (x, y, a, b) => {
    const dx = b[0] - a[0], dy = b[1] - a[1], t = clamp(((x - a[0]) * dx + (y - a[1]) * dy) / (dx * dx + dy * dy || 1), 0, 1);
    return Math.hypot(x - a[0] - dx * t, y - a[1] - dy * t);
  };
  const pathDist = (x, y, pts) => { let d = 1e9; for (let i = 1; i < pts.length; i++) d = Math.min(d, segDist(x, y, pts[i - 1], pts[i])); return d; };

  // Kumaş maskesi 4x çözünürlükte çizilir, yumuşatılır, sonra piksele indirilir: köşeler ve çukurlar temiz kalır.
  function clothField(d) {
    const N = W * SS, m = new Float32Array(N * N), top = Math.max(0, Math.floor((d.legs.n.hip[1]) * SS)), P = d.poly;
    for (let j = top; j < GROUND * SS; j++) {
      const y = (j + 0.5) / SS, xs = [];
      for (let i = 0; i < P.length; i++) {
        const a = P[i], b = P[(i + 1) % P.length];
        if ((a[1] <= y) !== (b[1] <= y)) xs.push(a[0] + (y - a[1]) / (b[1] - a[1]) * (b[0] - a[0]));
      }
      xs.sort((a, b) => a - b);
      for (let i = 0; i + 1 < xs.length; i += 2) for (let x = Math.max(0, Math.ceil(xs[i] * SS - 0.5)); x < Math.min(N, xs[i + 1] * SS - 0.5); x++) m[j * N + x] = 1;
      for (let x = 0; x < N; x++) if (!m[j * N + x]) { const px = (x + 0.5) / SS; if (pathDist(px, y, d.cov.n) < 1.9 || pathDist(px, y, d.cov.f) < 1.9) m[j * N + x] = 1; }
    }
    return m;
  }
  function clothMask(d) {
    const N = W * SS, m = clothField(d), top = Math.max(0, Math.floor(d.legs.n.hip[1] * SS)), out = new Uint8Array(W * W);
    for (let y = Math.floor(top / SS); y < GROUND; y++) for (let x = 0; x < W; x++) {
      let s = 0, n = 0;
      for (let j = -1; j <= SS; j++) for (let i = -1; i <= SS; i++) {
        const X = x * SS + i, Y = y * SS + j;
        if (X < 0 || X >= N || Y < top || Y >= GROUND * SS) continue;
        s += m[Y * N + X]; n++;
      }
      out[y * W + x] = s / n >= 0.5 ? 1 : 0;
    }
    for (let y = 1; y < W - 1; y++) for (let x = 1; x < W - 1; x++) {
      const i = y * W + x, k = out[i - 1] + out[i + 1] + out[i - W] + out[i + W];
      if (out[i] && k <= 1) out[i] = 0; else if (!out[i] && k === 4) out[i] = 1;
    }
    return out;
  }

  function paintLeg(buf, l, far) {
    const inside = (x, y) => segDist(x, y, l.heel, l.toe) < 1.45 || segDist(x, y, l.knee, l.foot) < 1.15 || segDist(x, y, l.hip, l.knee) < 1.3;
    for (let y = 40; y < GROUND; y++) for (let x = 0; x < W; x++) {
      let s = 0;
      for (let j = 0; j < SS; j++) for (let i = 0; i < SS; i++) if (inside(x + (i + 0.5) / SS, y + (j + 0.5) / SS)) s++;
      if (s >= 8) buf[y * W + x] = far || !inside(x + 1.1, y + 1.5) ? 3 : 2;
    }
  }

  // Kumaşın bir noktadaki karanlık değeri: koni ışığı + bacak kabartısı + bacak arası çukur.
  function shader(d, p, c) {
    const y0 = p.hy, L = d.legs, a = L.n.foot[0], b = L.f.foot[0], pull = {};
    // Bacak ne kadar açılmışsa kumaş o kadar gerilir; dik duran bacak iz bırakmaz.
    for (const s of ['n', 'f']) { const l = L[s]; pull[s] = c.leg * smooth(1.5, 6.5, Math.max(Math.abs(l.foot[0] - l.hip[0]), Math.abs(l.knee[0] - l.hip[0]) - 1.5, ANKLE - l.foot[1])); }
    const bump = (x, y) => {
      const m = pathDist(x, y, d.cov.n) / 2.7, k = pathDist(x, y, d.cov.f) / 2.7;
      return Math.max(pull.n * 2.4 * Math.exp(-m * m), pull.f * 1.5 * Math.exp(-k * k));
    };
    const spread = c.leg * smooth(5, 13, Math.abs(a - b)), lo = Math.min(a, b), hi = Math.max(a, b);
    const stir = c.fold * clamp((d.stir || 0) / 5 + spread * 0.5, 0, 1);
    return (X, Y, l, r, bottom) => {
      const t = clamp((Y - y0) / Math.max(4, bottom - y0), 0, 1), u = (X - (l + r) / 2) / Math.max(1, (r - l) / 2);
      const dn = pathDist(X, Y, d.cov.n), df = pathDist(X, Y, d.cov.f), between = smooth(lo - 0.5, lo + 1.5, X) * (1 - smooth(hi - 1.5, hi + 0.5, X));
      const fold = Math.sin((u + 0.12 * Math.sin(Y * 0.5)) * 7.2 + 0.9), ridge = Math.sign(fold) * Math.pow(Math.abs(fold), 1.5);
      return u + 0.62 * t + stir * 0.24 * ridge * smooth(0.15, 0.8, t) * (1 - 0.6 * Math.abs(u)) - (bump(X + 0.7, Y) - bump(X - 0.7, Y)) * 0.4 +
        spread * (between * 0.6 * smooth(1.6, 4, Math.min(dn, df)) * t + 0.22 * (1 - smooth(1.8, 3, df)) * smooth(2, 3.2, dn));
    };
  }

  function paintCloth(buf, d, p, c) {
    const mask = clothMask(d), shade = shader(d, p, c);
    let bottom = 0; for (let i = 0; i < W * W; i++) if (mask[i]) bottom = Math.max(bottom, Math.floor(i / W));
    for (let y = 0; y < W; y++) {
      let l = -1, r = -1;
      for (let x = 0; x < W; x++) if (mask[y * W + x]) { if (l < 0) l = x; r = x; }
      if (l < 0) continue;
      for (let x = l; x <= r; x++) if (mask[y * W + x]) {
        const v = shade(x + 0.5, y + 0.5, l, r + 1, bottom + 1) + ((x + y) & 1 ? 1 : -1) * c.dither;
        buf[y * W + x] = v < 0.36 ? 7 : v < 0.84 ? 8 : 9;
      }
    }
  }

  // Pürüzsüz kumaş: aynı maske ve gölge, S kat büyük, kenarları yumuşatılmış RGBA.
  function smoothCloth(d, p, c, S) {
    const N = W * SS, size = W * S, out = new Uint8ClampedArray(size * size * 4), shade = shader(d, p, c);
    let f = clothField(d);
    for (let pass = 0; pass < 2; pass++) for (const step of [1, N]) {
      const g = new Float32Array(N * N);
      for (let i = 2 * step; i < N * N - 2 * step; i++) g[i] = (f[i - 2 * step] + f[i - step] + f[i] + f[i + step] + f[i + 2 * step]) / 5;
      f = g;
    }
    const at = (x, y) => {
      const u = clamp(x * SS - 0.5, 0, N - 2), v = clamp(y * SS - 0.5, 0, N - 2), i = Math.floor(u), j = Math.floor(v), a = u - i, b = v - j, k = j * N + i;
      return (f[k] * (1 - a) + f[k + 1] * a) * (1 - b) + (f[k + N] * (1 - a) + f[k + N + 1] * a) * b;
    };
    const rgb = [7, 8, 9].map((i) => [1, 3, 5].map((k) => parseInt(PALETTE[i].slice(k, k + 2), 16)));
    const y0 = Math.max(0, Math.floor((p.hy - 2) * S)), y1 = Math.min(size, (GROUND + 2) * S), row = new Float32Array(size), soft = 0.55 / S;
    let bottom = GROUND; while (bottom > p.hy + 3) { let any = false; for (let x = 0; x < W * 2 && !any; x++) any = at(x / 2, bottom) > 0.5; if (any) break; bottom -= 0.25; }
    for (let y = y0; y < y1; y++) {
      const Y = (y + 0.5) / S; let l = -1, r = -1;
      for (let x = 0; x < size; x++) { row[x] = at((x + 0.5) / S, Y); if (row[x] > 0.5) { if (l < 0) l = x; r = x; } }
      if (l < 0) continue;
      for (let x = Math.max(0, l - 2); x <= Math.min(size - 1, r + 2); x++) {
        const alpha = clamp((row[x] - 0.5) * S * 0.8 + 0.5, 0, 1); if (!alpha) continue;
        const v = shade((x + 0.5) / S, Y, l / S, (r + 1) / S, bottom), a = smooth(0.36 - soft, 0.36 + soft, v), b = smooth(0.84 - soft, 0.84 + soft, v), o = (y * size + x) * 4;
        for (let k = 0; k < 3; k++) out[o + k] = lerp(lerp(rgb[0][k], rgb[1][k], a), rgb[2][k], b);
        out[o + 3] = alpha * 255;
      }
    }
    return out;
  }

  function paintSprite(buf, rows, cx, baseY, sx, sy, shear, skirt, tall = 1) {
    const root = baseY - 22 * sy;
    for (let y = 0; y < W; y++) for (let x = 0; x < W; x++) {
      let Y = Math.floor(skirt ? 25 + (y + 0.5 - root) / (sy * tall) : 47 + (y + 0.5 - baseY) / sy);
      const X = Math.floor(32 + (x + 0.5 - cx) / sx - Math.round((24 - Math.min(Y, 24)) * shear));
      if (skirt && Y > 24 && Y <= 26) Y = 24;
      if (Y < 0 || Y >= W || X < 0 || X >= W) continue;
      const v = +rows[Y][X]; if (v) buf[y * W + x] = v;
    }
  }

  // Tek karenin palet indeksleri. crownY: tacın geriden gelme payı (piksel).
  function paint(d, p, c, sprites, show = {}, crownY = 0, crownS = 1) {
    const buf = new Uint8Array(W * W), on = (k) => show[k] !== false;
    if (on('feet')) { paintLeg(buf, d.legs.f, true); paintLeg(buf, d.legs.n, false); }
    if (on('dress')) paintCloth(buf, d, p, c);
    if (on('head') && sprites) {
      const cx = Math.round(p.hx + p.lean), by = Math.round(p.hy + 1), sy = p.squash, sx = 1 / Math.sqrt(p.squash);
      paintSprite(buf, sprites.crown, cx, by + crownY - Math.round(p.hat), sx, sy, p.crown, true, crownS);
      paintSprite(buf, sprites.head, cx, by, sx, sy, 0, false);
    }
    return buf;
  }

  // Bütün hareketi çizer. Döngüde kumaş yerleşsin diye önce iki tur boş koşar.
  function build(anim, sprites, show) {
    const c = { ...CLOTH, ...anim.cloth }, n = anim.frames, poses = [];
    c.len += c.grow; c.bone += c.grow / 2;
    for (let i = 0; i < n; i++) { const p = poseAt(anim.keys, i, n, anim.loop); p.hy -= c.grow; poses.push(p); }
    let mem = null;
    if (anim.loop) for (let i = 0; i < n * 2; i++) mem = drape(poses[i % n], c, mem).mem;
    return poses.map((p, i) => {
      const d = drape(p, c, mem); mem = d.mem;
      const prev = poses[i ? i - 1 : anim.loop ? n - 1 : 0], late = clamp(Math.round((prev.hy - p.hy) * c.lag), -1, 1);
      const tall = 1 + clamp(d.vy, -5, 5) * 0.035 * c.bounce;
      return { pose: p, drape: d, cloth: c, late, tall, get pixels() { return paint(d, p, c, sprites, show, late, tall); } };
    });
  }

  // Gövde uzayı <-> ekran: pose.rot derece, saat yönü artı.
  const turn = (q, deg) => { const a = deg * Math.PI / 180, x = q[0] - CENTER[0], y = q[1] - CENTER[1]; return [CENTER[0] + x * Math.cos(a) - y * Math.sin(a), CENTER[1] + x * Math.sin(a) + y * Math.cos(a)]; };

  root.Poz = { LEDGE, WALL, CENTER, turn, W, GROUND, ANKLE, PALETTE, CLOTH, POSE, pose, solve, dragKnee, poseAt, drape, paint, smoothCloth, build, clamp };
})(globalThis);
