// Hareketler ve efekt listesi. Her hareket 240 Hz'lik bir tablodur; hızlar PlayerStats.asset'ten, sallanma ve duvar hareketleri yaklaşıktır.
// x yatay, y ayağın yerden yüksekliği. ev(): tek vuruşluk efekt anı. on(): izin açık olduğu an.
(function (root) {
  const DT = 1 / 240, RUN = 12.857, PI = Math.PI;
  // life: saniye. scale: toz/patlama boyu. w: izin yarı genişliği. mirror: iki yana. at: izin gövdedeki çıkış noktası.
  const EFFECTS = [
    { id: 'kosu', ad: 'Koşu adımı', g: 'Yer', kind: 'toz', move: 'kosu', life: 0.45, scale: 0.85 },
    { id: 'zipla', ad: 'Zıplama', g: 'Yer', kind: 'toz', move: 'zipla', life: 0.4, scale: 0.9, mirror: 1 },
    { id: 'inis', ad: 'Yumuşak iniş', g: 'Yer', kind: 'toz', move: 'zipla', life: 0.4, scale: 0.8, mirror: 1 },
    { id: 'sert', ad: 'Sert iniş', g: 'Yer', kind: 'toz', move: 'sert', life: 0.55, scale: 1.45, mirror: 1 },
    { id: 'donus', ad: 'Ani dönüş', g: 'Yer', kind: 'toz', move: 'donus', life: 0.45, scale: 1.05 },
    { id: 'dashp', ad: 'Dash çıkışı', g: 'Dash', kind: 'patlama', move: 'dash', life: 0.28, scale: 1 },
    { id: 'dashi', ad: 'Dash izi', g: 'Dash', kind: 'iz', move: 'dash', life: 0.25, w: 0.6 },
    { id: 'hyper', ad: 'Hyper izi', g: 'Dash', kind: 'iz', move: 'hyper', life: 0.3, w: 0.6 },
    { id: 'sekme', ad: 'Wallbounce', g: 'Dash', kind: 'patlama', move: 'sekme', life: 0.32, scale: 1.05 },
    { id: 'salla', ad: 'Sallanma izi', g: 'Kanca', kind: 'iz', move: 'salla', life: 0.32, w: 0.5 },
    { id: 'birak', ad: 'Kancayı bırakma', g: 'Kanca', kind: 'patlama', move: 'salla', life: 0.28, scale: 0.75 },
    { id: 'sapanp', ad: 'Sapan çıkışı', g: 'Sapan', kind: 'patlama', move: 'sapan', life: 0.36, scale: 1.35 },
    { id: 'sapani', ad: 'Sapan izi', g: 'Sapan', kind: 'iz', move: 'sapan', life: 0.34, w: 0.9 },
    { id: 'carpma', ad: 'Sapanla çarpma', g: 'Sapan', kind: 'toz', move: 'sapan', life: 0.5, scale: 1.5, mirror: 1 },
    { id: 'kayma', ad: 'Duvardan kayma', g: 'Duvar', kind: 'iz', move: 'duvar', life: 0.8, w: 0.34, at: [0.42, 0.5] },
    { id: 'dzipla', ad: 'Duvar zıplaması', g: 'Duvar', kind: 'toz', move: 'duvar', life: 0.4, scale: 1, mirror: 1 },
    { id: 'hizli', ad: 'Hızlı düşüş izi', g: 'Diğer', kind: 'iz', move: 'sert', life: 0.22, w: 0.45 },
    { id: 'pad', ad: 'Launch pad izi', g: 'Diğer', kind: 'iz', move: 'pad', life: 0.32, w: 0.65 },
    { id: 'dogma', ad: 'Yeniden doğma', g: 'Diğer', kind: 'patlama', move: 'dogma', life: 0.45, scale: 1.1, mirror: 1 },
    // Dünya nesneleri. fikir: çizimi js/nesne.js ve js/dunya.js'de. view: kart penceresi (sol, alt, genişlik).
    { id: 'tut', ad: "Node'a tutunma", g: 'Node (D1)', kind: 'dalga', move: 'node', life: 0.6, dir: 1, view: [0.5, 0.6, 21] },
    { id: 'nbirak', ad: "Node'u bırakma", g: 'Node (D1)', kind: 'dalga', move: 'node', life: 0.5, dir: -1, view: [0.5, 0.6, 21] },
    { id: 'kir', ad: 'Platforma basma ve kırılma', g: 'Kırılan platform (D2, D3)', kind: 'fikir', move: 'kir', life: 0.95, view: [6.8, 0.4, 9.4] },
    { id: 'pena', ad: 'Pena alma ve uçuş', g: 'Pena (D5)', kind: 'fikir', move: 'pena', life: 0.8, view: [7.6, 0.3, 14] },
    { id: 'sarmal', ad: "Spiral node'a tutunma ve bırakma", g: 'Spiral node (D1)', kind: 'fikir', move: 'sarmal', life: 1.5, view: [0.5, 0.6, 21] },
    { id: 'tam', ad: 'Tam turu tamamlama', g: "Tam tur node'u (D10)", kind: 'fikir', move: 'tam', life: 0.7, view: [0.5, 0, 24] },
    { id: 'ckpt', ad: 'Checkpoint alma', g: 'Checkpoint (D4)', kind: 'fikir', move: 'ckpt', life: 1.2, view: [5.6, -0.7, 9] },
    { id: 'takas', ad: 'Takas bloğundan dash', g: 'Takas bloğu (D6)', kind: 'fikir', move: 'takas', life: 0.7, view: [5.6, -0.7, 12.6] },
    { id: 'peri', ad: 'Perinin uçuşu', g: 'Peri (D8)', kind: 'fikir', move: 'peri', life: 1.6, view: [7.4, 1, 9.4] },
    { id: 'asit', ad: 'Asidin yüzeyi', g: 'Asit (D9)', kind: 'fikir', move: 'asit', life: 1.5, view: [7.4, -0.4, 10] },
    { id: 'kapi', ad: 'Kapının çarpması', g: 'Kapı (D10)', kind: 'fikir', move: 'kapi', life: 0.8, view: [7.4, -0.6, 9.6] },
    { id: 'tuzak', ad: 'Dash tuzağının çıkışı', g: 'Dash tuzağı (D10)', kind: 'fikir', move: 'tuzak', life: 1.0, view: [7.6, -0.6, 9] },
    { id: 'bayrak', ad: 'Bayrağı alma', g: 'Yarış bayrağı (D10)', kind: 'fikir', move: 'bayrak', life: 1.1, view: [8.6, -0.5, 8] },
    { id: 'cekim', ad: 'Yerçekimi sınırından geçme', g: 'Yerçekimi sınırı (D11)', kind: 'fikir', move: 'cekim', life: 0.9, view: [7, 0.3, 12] },
    { id: 'geri', ad: 'Yıldız parçasının dönüşü', g: 'Yıldız parçası (D12)', kind: 'fikir', move: 'geri', life: 1.2, view: [5.2, -0.4, 12.4] },
    { id: 'birles', ad: 'Yıldızın birleşmesi', g: 'Yıldız (D13)', kind: 'fikir', move: 'birles', life: 0.9, view: [8, 1.4, 8] },
    { id: 'diken', ad: 'Dikene çarpma', g: 'Diken (D14)', kind: 'fikir', move: 'diken', life: 0.9, view: [9, -0.5, 8.6] },
    { id: 'sarma', ad: 'Başa dönen platform', g: 'Başa dönen platform (D15)', kind: 'fikir', move: 'sarma', life: 0.9, view: [2.4, -0.4, 18.6] },
    { id: 'hava', ad: 'Odanın havası', g: 'Oda havası (D16)', kind: 'fikir', move: 'hava', life: 1.4, view: [3, -0.6, 14] },
  ];
  const run = (s, t, dir = 1) => { s.x += dir * RUN * DT; s.k = 'kosu'; s.f = t * 12; s.flip = dir < 0; };
  const fly = (s, g = 60) => { s.x += s.vx * DT; s.y += s.vy * DT; s.vy = Math.max(-22.86, s.vy - g * DT); s.k = s.vy > 0 ? 'ziplama' : 'dusme'; s.f = s.vy > 0 ? 2 : (s.af = (s.af || 0) + 9 * DT); };
  const stand = (s, t) => { s.k = 'durma'; s.f = t * 8; };
  const RAW = {
    kosu: { ad: 'Koşu', T: 2.2, len: 26, s: { x: -1, y: 0 }, st(s, t, e) { run(s, t); const n = Math.floor(t * 3); if (n !== s.n) { s.n = n; e.ev('kosu', s.x - 0.15, 0.02, 0, -1); } } },
    zipla: { ad: 'Zıplama', T: 1.9, len: 24, s: { x: 2, y: 0, m: 0 }, st(s, t, e) { if (s.m === 0) { run(s, t); if (t >= 0.45) { s.m = 1; s.vx = RUN; s.vy = 15; e.ev('zipla', s.x, 0.02); } } else if (s.m === 1) { fly(s, 46); if (s.y <= 0) { s.y = 0; s.m = 2; s.t0 = t; e.ev('inis', s.x, 0.02); } } else { run(s, t); if (t - s.t0 < 0.15) { s.k = 'inis'; s.f = 1 + (t - s.t0) * 14; } } } },
    sert: { ad: 'Sert iniş', T: 1.5, len: 24, s: { x: 12, y: 10, vx: 0, vy: -20, m: 0 }, st(s, t, e) { if (s.m === 0) { fly(s); e.on('hizli', t); if (s.y <= 0) { s.y = 0; s.m = 1; s.t0 = t; e.ev('sert', s.x, 0.02); } } else { const a = t - s.t0; s.k = a < 0.35 ? 'inis' : 'durma'; s.f = a < 0.35 ? 1 + a * 11 : a * 8; } } },
    donus: { ad: 'Ani dönüş', T: 1.7, len: 24, s: { x: 3, y: 0, m: 0 }, st(s, t, e) { if (t < 0.7) run(s, t); else if (t < 0.95) { const u = (t - 0.7) / 0.25; s.x += RUN * (1 - u) * DT; s.k = 'donus-kaymasi'; s.flip = true; s.f = u * 4.9; const n = Math.floor(u * 3); if (n !== s.m) { s.m = n; e.ev('donus', s.x + 0.35, 0.02); } } else run(s, t, -1); } },
    dash: { ad: 'Dash', T: 1.9, len: 24, s: { x: 1, y: 0, m: 0 }, st(s, t, e) { if (t < 0.4) run(s, t); else if (s.m === 0) { s.m = 1; s.vx = RUN; s.vy = 15; fly(s, 64); } else if (t < 0.63) fly(s, 64); else if (t < 0.68) { s.k = 'dash'; s.f = 0; } else if (t < 0.83) { if (s.m === 1) { s.m = 2; e.ev('dashp', s.x, s.y + 0.95, PI); } s.x += 5 / 0.15 * DT; s.k = 'dash'; s.f = 1 + (t - 0.68) * 14; s.vx = 22.86; s.vy = 0; e.on('dashi', t); } else if (s.m === 2) { fly(s, 64); s.vx = Math.max(RUN, s.vx - 60 * DT); if (s.y <= 0) { s.y = 0; s.m = 3; } } else run(s, t); } },
    hyper: { ad: 'Hyper', T: 1.6, len: 34, s: { x: 1, y: 0, m: 0 }, st(s, t, e) { if (t < 0.35) run(s, t); else if (t < 0.47) { s.x += 23.6 * DT; s.k = 'dash'; s.f = 1; } else { if (s.m === 0) { s.m = 1; s.vx = 46.4; s.vy = 7.5; } if (s.m === 1) { fly(s, 46); s.k = 'dash'; s.f = 2; e.on('hyper', t); if (s.y <= 0) { s.y = 0; s.m = 2; s.t0 = t; } } else { s.vx = Math.max(RUN, s.vx - 60 * DT); s.x += s.vx * DT; s.k = 'kosu'; s.f = t * 12; } } } },
    sekme: { ad: 'Wallbounce', T: 1.35, len: 24, walls: [[14, 1]], s: { x: 13.45, y: 0, m: 0 }, st(s, t, e) { if (t < 0.35) { s.k = 'durma'; s.f = t * 8; } else if (t < 0.45) { s.y += 33.3 * DT; s.k = 'ziplama'; s.f = 1; } else { if (s.m === 0) { s.m = 1; s.vx = -17; s.vy = 20; s.flip = true; e.ev('sekme', 13.8, s.y + 0.5, -2); } if (s.m === 1) { fly(s, 46); if (s.y <= 0) { s.y = 0; s.m = 2; } } else run(s, t, -1); } } },
    salla: { ad: 'Sallanma', T: 1.9, len: 30, node: [11, 7.6], s: { x: 5, y: 3, m: 0 }, st(s, t, e) { const A = 1.15, w = PI / 0.95, u = Math.max(0, t - 0.25); if (u * w < 0.76 * PI) { const th = -A * Math.cos(u * w), L = 5.6; s.x = 11 + Math.sin(th) * L; s.y = 7.6 - Math.cos(th) * L - 0.95; s.k = 'sallanma-one'; s.f = clampf(3 + th * 3, 0, 6.9); s.rope = [[11, 7.6]]; const om = A * w * Math.sin(u * w); s.vx = Math.cos(th) * L * om; s.vy = Math.sin(th) * L * om; if (u > 0) e.on('salla', t); } else { if (s.m === 0) { s.m = 1; s.rope = null; e.ev('birak', s.x, s.y + 0.95, Math.atan2(s.vy, s.vx) + PI); } if (s.m === 1) { fly(s, 46); if (s.y <= 0) { s.y = 0; s.m = 2; } } else run(s, t); } } },
    sapan: { ad: 'Sapan', T: 1.75, len: 32, walls: [[29, 1]], s: { x: 4, y: 3.2, m: 0 }, st(s, t, e) { if (t < 0.55) { s.k = 'sapan'; s.f = Math.min(2.9, t * 6); if (t > 0.42 && t < 0.5) s.x -= 12 * DT; s.rope = [[1.4, 7], [7.6, 7]]; } else if (s.m === 0) { if (s.rope) { s.rope = null; s.t0 = t; e.ev('sapanp', s.x, s.y + 0.95, PI); } s.x += (t - s.t0 < 0.3 ? 70 : 45) * DT; s.k = 'sapan'; s.f = 3 + (t - s.t0) * 14 % 4; e.on('sapani', t); if (s.x >= 28.45) { s.x = 28.45; s.m = 1; s.vx = -3; s.vy = 0; s.af = 0; e.ev('carpma', 28.98, s.y + 0.9, PI / 2); } } else if (s.m === 1) { fly(s, 46); s.vx *= 0.995; if (s.y <= 0) { s.y = 0; s.m = 2; s.t0 = t; } } else { s.k = 'inis'; s.f = Math.min(4.9, 1 + (t - s.t0) * 11); } } },
    duvar: { ad: 'Duvar', T: 1.8, len: 24, walls: [[14, 1]], s: { x: 13.45, y: 7.2, m: 0 }, st(s, t, e) { if (t < 0.95) { s.y -= Math.min(5, 1 + t * 10) * DT; s.k = 'duvardan-kayma'; s.f = t * 8 % 4; e.on('kayma', t); } else { if (s.m === 0) { s.m = 1; s.vx = -RUN; s.vy = 15; s.flip = true; e.ev('dzipla', 13.98, s.y + 0.35, PI / 2); } if (s.m === 1) { fly(s, 46); if (s.y <= 0) { s.y = 0; s.m = 2; } } else run(s, t, -1); } } },
    pad: { ad: 'Launch pad', T: 1.3, len: 24, pad: 12, s: { x: 12, y: 5, vx: 0, vy: -8, m: 0 }, st(s, t, e) { if (s.m === 0) { fly(s); if (s.y <= 0.3) { s.y = 0.3; s.m = 1; s.vy = 32; } } else { e.on('pad', t); s.y += s.vy * DT; s.vy -= 70 * DT; s.k = 'ziplama'; s.f = 1; if (s.vy < 0) { s.k = 'dusme'; s.f = 0; } } } },
    dogma: { ad: 'Yeniden doğma', T: 1.5, len: 24, s: { x: 12, y: 0, m: 0, hide: 1 }, st(s, t, e) { s.k = 'durma'; s.f = t * 8; if (t > 0.3 && s.m === 0) { s.m = 1; s.hide = 0; e.ev('dogma', s.x, 0.95); } } },
  };
  const PICK = [9.6, 3.6], DOOR = [20, 2.6];
  Object.assign(RAW, {
    node: { ad: 'Node', world: 1, T: 2.1, len: 30, node: [11, 7.6], s: { x: 2.9, y: 2.2, m: 0 }, st(s, t, e) { const A = 1.15, w = PI / 0.95, L = 5.6, G = 0.35, u = Math.max(0, t - G - 0.08), up = (o) => Math.atan2(7.6 - s.y - 0.95, 11 - s.x) + o;
      if (t < G) { const k = t / G; s.x = 2.9 + 2.99 * k; s.y = 2.2 + 2.163 * (1 - (1 - k) ** 2); s.k = 'ziplama'; s.f = 2; }
      else if (u * w < 0.76 * PI) { const th = -A * Math.cos(u * w); s.x = 11 + Math.sin(th) * L; s.y = 7.6 - Math.cos(th) * L - 0.95; s.k = 'sallanma-one'; s.f = clampf(3 + th * 3, 0, 6.9); if (!s.rope) { s.rope = [[11, 7.6]]; e.ev('tut', 11, 7.6, up(0)); } const om = A * w * Math.sin(u * w); s.vx = Math.cos(th) * L * om; s.vy = Math.sin(th) * L * om; if (u > 0) e.on('salla', t); }
      else { if (s.m === 0) { s.m = 1; s.rope = null; e.ev('birak', s.x, s.y + 0.95, Math.atan2(s.vy, s.vx) + PI); e.ev('nbirak', 11, 7.6, up(0)); } if (s.m === 1) { fly(s, 46); if (s.y <= 0) { s.y = 0; s.m = 2; e.ev('inis', s.x, 0.02); } } else run(s, t); } } },
    // Bloklar SegmentedBreakablePlatform gibi basılan bloktan iki yana 0,08 sn arayla, 20 kare/sn ile kırılır.
    kir: { ad: 'Kırılan platform', world: 1, T: 1.9, len: 24, blocks: [9, 4, 4], s: { x: 6, y: 4.6, vx: 12.857, vy: 8, m: 0 }, st(s, t, e) {
      if (s.m === 0) { fly(s, 46); if (s.vy < 0 && s.y <= 4) { s.y = 4; s.m = 1; s.t0 = t; s.hit = Math.floor(s.x - 9); this.start = Array.from({ length: 4 }, (_, i) => t + Math.abs(i - s.hit) * 0.08); e.ev('inis', s.x, 4.02); e.ev('kir', 9.5 + s.hit, 3.5); } }
      else if (s.m === 1) { s.k = 'inis'; s.f = 1 + (t - s.t0) * 11; if (t - s.t0 >= 0.25) { s.m = 2; s.vx = 0; s.vy = 0; } }
      else if (s.m === 2) { fly(s, 46); if (s.y <= 0) { s.y = 0; s.m = 3; s.t0 = t; e.ev('inis', s.x, 0.02); } } else { const a = t - s.t0; s.k = a < 0.35 ? 'inis' : 'durma'; s.f = a < 0.35 ? 1 + a * 11 : a * 8; } } },
    // Pena kapıya mesafeden bağımsız 0,4 sn'de uçar (DoorVisualSettings).
    pena: { ad: 'Pena', world: 1, T: 1.7, len: 24, door: DOOR, s: { x: 3, y: 0, m: 0, ox: PICK[0], oy: PICK[1] }, st(s, t, e) {
      if (s.m === 0) { run(s, t); if (t >= 0.25) { s.m = 1; s.vx = RUN; s.vy = 15; e.ev('zipla', s.x, 0.02); } } else if (s.m === 1) { fly(s, 46); if (s.y <= 0) { s.y = 0; s.m = 2; e.ev('inis', s.x, 0.02); } } else if (s.x < 17.8) run(s, t); else { s.k = 'durma'; s.f = t * 8; }
      if (!s.p && s.x > PICK[0] - 0.5) { s.p = t; e.ev('pena', ...PICK); } if (s.p) { const k = Math.min(1, (t - s.p) / 0.4), z = k * k * (3 - 2 * k); s.ox = PICK[0] + (DOOR[0] - PICK[0]) * z; s.oy = PICK[1] + (DOOR[1] - PICK[1]) * z + Math.sin(PI * z) * 1.1; } } },
  });
  Object.assign(RAW, {
    // D4-D16 sahneleri: nesneyi js/dunya.js çizer (obj). Süreler oyundaki değerler.
    sarmal: { ...RAW.node, node: undefined, obj: 'sarmal', tall: 1, hub: [11, 7.6], len: 30, st(s, t, e) { const w = Object.create(e); w.ev = (f, ...a) => e.ev(f === 'tut' || f === 'nbirak' ? 'sarmal' : f, ...a); RAW.node.st(s, t, w); } },
    tam: { obj: 'tam', tall: 1, hub: [12, 6], len: 32, T: 2.1, s: { x: 12, y: 0.35 }, st(s, t, e) { const u = Math.min(1, Math.max(0, (t - 0.25) / 0.9)), a = -PI / 2 + u * 2 * PI + (u === 1 ? 0.35 * Math.sin((t - 1.15) * 5) * Math.exp(-(t - 1.15) * 2) : 0); s.x = 12 + Math.cos(a) * 4.7; s.y = 6 + Math.sin(a) * 4.7 - 0.95; s.rope = [[12, 6]]; s.k = 'sallanma-one'; s.f = 3.5; if (u === 1 && !s.p) { s.p = 1; e.ev('tam', 12, 6); } } },
    ckpt: { obj: 'ckpt', T: 2.1, s: { x: 4, y: 0 }, st(s, t, e) { if (s.x < 15) run(s, t); else stand(s, t); if (!s.p && s.x >= 10) { s.p = 1; e.ev('ckpt', 10, 0); } } },
    takas: { obj: 'takas', frames: [8, 14], T: 1.7, s: { x: 3.5, y: 0, m: 0 }, st(s, t, e) { if (t < 0.2) run(s, t); else if (t < 0.36) { s.x += 8 * DT; s.y = 0.95 * Math.sin((t - 0.2) / 0.16 * PI / 2); s.k = 'ziplama'; s.f = 2; } else if (s.x < 11.6) { s.x += (s.x > 7.5 && s.x < 11 ? 16.7 : 33) * DT; s.k = 'dash'; s.f = 1; if (!s.p && s.x > 7.5) { s.p = 1; e.ev('takas', 8, 1.5); } } else if (s.m === 0) { s.vx = 5; if (!s.q) { s.q = 1; s.vy = 0; } fly(s, 46); if (s.y <= 0) { s.y = 0; s.m = 1; } } else stand(s, t); } },
    peri: { obj: 'peri', T: 2.2, s: { x: 4, y: 0, ox: 12, oy: 3.6 }, st(s, t, e) { stand(s, t); s.ox = 12 + 2.6 * Math.cos(t * 2.856); s.oy = 3.6 + 1.5 * Math.sin(t * 5.712); if (!s.p && t > 0.2) { s.p = 1; e.ev('peri', 12, 3.6); } } },
    asit: { obj: 'asit', pool: [8, 9, 1.8], T: 2.2, s: { x: 5.5, y: 0 }, st(s, t, e) { stand(s, t); if (!s.p && t > 0.2) { s.p = 1; e.ev('asit', 12, 1.8); } } },
    kapi: { obj: 'kapi', gate: 12, T: 1.9, s: { x: 7, y: 0, ox: 12, oy: 3.5 }, st(s, t, e) { if (s.x < 15.6) run(s, t); else stand(s, t); if (s.x > 13.2) { s.c = (s.c || 0) + DT; const u = Math.min(1, s.c / 0.25); s.oy = 3.5 * (1 - u ** 3); if (u === 1 && !s.p) { s.p = 1; e.ev('kapi', 12, 0); } } } },
    tuzak: { obj: 'tuzak', trap: [9, 15, 1.9], T: 1.7, s: { x: 4, y: 0 }, st(s, t, e) { if (t < 0.25) run(s, t); else stand(s, t); if (!s.p && t > 0.35) { s.p = 1; e.ev('tuzak', 12, 1.9); } } },
    bayrak: { obj: 'bayrak', flag: 11.5, T: 2, s: { x: 5, y: 0 }, st(s, t, e) { if (s.x < 16) run(s, t); else stand(s, t); if (!s.p && s.x >= 11) { s.p = 1; e.ev('bayrak', 11.5, 0); } } },
    cekim: { obj: 'cekim', zone: [12, 9, 6.6], T: 1.7, s: { x: 7, y: 0, m: 0 }, st(s, t, e) { if (s.m === 0) { run(s, t); if (t > 0.12) { s.m = 1; s.vx = RUN; s.vy = 13; } } else if (s.m === 1) { fly(s, 46); if (s.x >= 12) { s.m = 2; e.ev('cekim', 12, s.y); } } else if (s.m === 2) { s.x += s.vx * DT; s.vy += 46 * DT; s.y += s.vy * DT; s.up = 1; s.k = 'dusme'; s.f = t * 9; if (s.y >= 4.7) { s.y = 4.7; s.m = 3; } } else if (s.x < 18) run(s, t); else stand(s, t); } },
    geri: { obj: 'geri', home: [15, 4], T: 2.1, s: { x: 6, y: 3, vx: 5, vy: 2, m: 0, ox: 6, oy: 5 }, st(s, t, e) { if (s.m === 0) { fly(s, 46); s.ox = s.x + 1.2 * Math.cos(t * 4 + 1); s.oy = s.y + 1 + 1.2 * Math.sin(t * 4 + 1); if (s.y <= 0) { s.y = 0; s.m = 1; s.t0 = t; s.a = [s.ox, s.oy]; e.ev('geri', s.ox, s.oy); e.ev('inis', s.x, 0.02); } } else { stand(s, t); const u = Math.min(1, (t - s.t0) / 0.6), z = 1 - (1 - u) ** 2; s.ox = s.a[0] + (15 - s.a[0]) * z; s.oy = s.a[1] + (4 - s.a[1]) * z + 4 * 1.6 * z * (1 - z); } } },
    birles: { obj: 'birles', home: [12, 3.9], T: 2.3, s: { x: 8.6, y: 0 }, st(s, t, e) { stand(s, t); if (!s.p && t >= 1) { s.p = 1; e.ev('birles', 12, 3.9); } } },
    diken: { obj: 'diken', spikes: [10.2, 17.4], T: 1.7, s: { x: 5, y: 0, m: 0 }, st(s, t, e) { if (s.m === 0) { run(s, t); if (s.x > 8) { s.m = 1; s.vx = RUN; s.vy = 9; } } else if (s.m === 1) { fly(s, 46); if (s.vy < 0 && s.y <= 0.7) { s.m = 2; s.hide = 1; e.ev('diken', s.x, 0.7); } } } },
    sarma: { obj: 'sarma', wrap: [5.5, 18], T: 2.3, s: { x: 3.6, y: 0, ox: 12.4, oy: 3.4 }, st(s, t, e) { stand(s, t); s.ox += 5 * DT; if (!s.p && s.ox >= 18 - 5 * 0.35) { s.p = 1; e.ev('sarma', 18, 3.4); } if (s.ox >= 18) s.ox -= 12.5; } },
    hava: { obj: 'hava', T: 2.2, s: { x: 0, y: 0 }, st(s, t, e) { run(s, t); if (!s.p && t > 0.25) { s.p = 1; e.ev('hava', s.x, 1); } } },
  });
  const clampf = (v, a, b) => Math.max(a, Math.min(b, v));
  const MOVES = {};
  for (const id in RAW) {
    const m = RAW[id], s = { flip: false, k: 'durma', f: 0, ...m.s }, rows = [], events = [], spans = {}; let now = 0;
    const e = { ev: (fx, x, y, rot = 0, dir = 1) => events.push({ fx, t: now, x, y, rot, dir }), on: (fx, t) => { spans[fx] = spans[fx] || [t, t]; spans[fx][1] = t; } };
    for (let i = 0; i <= m.T / DT; i++) { now = i * DT; m.st(s, now, e); rows.push({ x: s.x, y: s.y, k: s.k, f: s.f, flip: s.flip, rope: s.rope, hide: s.hide, up: s.up, ox: s.ox, oy: s.oy }); }
    MOVES[id] = { ...(m.obj && { world: 1, len: 24, ad: EFFECTS.find((f) => f.id === id).ad }), ...m, id, rows, events, spans };
  }
  const at = (m, t) => m.rows[clampf(Math.round(t / DT), 0, m.rows.length - 1)];
  // İz örnekleri: en eskiden en yeniye. v: 25 birim/sn'yi 1 sayan hız oranı, izin genişliğini büyütür.
  function sample(m, fx, t, life, n = 36) {
    const sp = m.spans[fx.id]; if (!sp) return [];
    const a = Math.max(sp[0], t - life), b = Math.min(sp[1], t); if (b - a < DT * 2) return [];
    const o = fx.at || [0, 0.95], P = (s) => { const r = at(m, s); return [r.x + o[0], r.y + o[1]]; }, r = [];
    let d = 0, s0 = sp[0], q = P(s0); for (let s = sp[0] + DT; s < a; s += DT) { const w = P(s); d += Math.hypot(w[0] - q[0], w[1] - q[1]); q = w; }
    q = P(a);
    for (let i = 0; i <= n; i++) { const s = a + (b - a) * i / n, w = P(s), z = P(Math.min(s + 0.012, sp[1])), y = P(Math.max(s - 0.012, sp[0])); d += Math.hypot(w[0] - q[0], w[1] - q[1]); q = w; const v = Math.hypot(z[0] - y[0], z[1] - y[1]) / 0.024; r.push({ x: w[0], y: w[1], age: (t - s) / life, d, v: fx.id === 'kayma' ? 1 : clampf(v / 25, 0.35, 1.15) }); }
    return r;
  }
  root.MOVES = MOVES; root.EFFECTS = EFFECTS; root.MOVE = { DT, at, sample };
})(globalThis);
