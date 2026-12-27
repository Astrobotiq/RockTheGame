// Kamera karşılaştırma modeli. Tarayıcıda ve node'da çalışır.
// Eski: CameraController.cs + Cinemachine PositionComposer + Confiner2D hesabının taşınmış hâli (OyunSirasi sahnesindeki değerler).
// Yeni: önerilen tek yaylı kamera. Oyuncu fiziği yaklaşıktır, hızlar PlayerStats.asset'ten alınmıştır.
(function (root) {
const clamp = (v, a, b) => Math.max(a, Math.min(b, v)), lerp = (a, b, t) => a + (b - a) * t;
const ASPECT = 16 / 9, FIX = 1 / 60;
const S = { maxRun: 12.857, accel: 142.9, reduce: 57.1, air: .65, jump: 15, grav: 128.6, half: 5.7, varJump: .2, maxFall: 22.857,
  dash: 33.33, dashT: .15, swingG: 18.75, pump: 7.5, maxSwing: 29.4, sling: 70, slingT: .3, slingEnd: 45 };

// ---- Oda ----
const ROOM = { x0: -24, y0: -10, x1: 152, y1: 64 };
const SOLIDS = [ // x, y (sol alt), en, boy
  [-24, -10, 54, 16], [30, -10, 8, 18], [38, -10, 16, 16], [54, -10, 26, 12], [80, -10, 14, 16], [94, -10, 58, 14],
  [-24, 6, 14, 58], [138, 4, 14, 60], [-10, 60, 148, 4],
  [12, 10, 6, 1], [22, 14, 6, 1], [12, 18, 5, 1], [21, 22, 5, 1], [90, 34, 18, 1.5], [-10, 26, 26, 1.5]];
const SPIKES = [[54, 2, 26], [116, 4, 7]];
const NODES = [[46, 18], [56, 19], [66, 18], [76, 19.5], [22, 39], [44, 54], [64, 40], [74, 40]];

function player(x, y) {
  return { x, y, px: x, py: y, vx: 0, vy: 0, ground: false, groundY: y - 1, face: 1, mode: 'normal', t: 0, node: null, node2: null, len2: 0, sling: null, slingOk: true, stop: 0, len: 0,
    dashReady: true, jumpT: 0, prev: {}, dead: 0, sx: x, sy: y, sdx: 1, sdy: 0 };
}
function step(p, i, ev) {
  const dt = FIX, hit = k => i[k] && !p.prev[k];
  p.px = p.x; p.py = p.y; if (p.stop > 0) { p.stop -= dt; return; } p.t += dt;
  if (Math.abs(i.x) > .3 && p.mode !== 'dash') p.face = Math.sign(i.x);
  if (hit('dash') && p.dashReady && p.mode !== 'sling' && p.mode !== 'pull') {
    let dx = Math.abs(i.x) > .3 ? Math.sign(i.x) : 0, dy = Math.abs(i.y) > .3 ? Math.sign(i.y) : 0; if (!dx && !dy) dx = p.face;
    const l = Math.hypot(dx, dy); p.sdx = dx / l; p.sdy = dy / l; p.mode = 'dash'; p.t = 0; p.dashReady = false; p.node = null; ev && ev('dash', p.sdx, p.sdy);
  }
  const near = ex => { let b = null, bd = 99; for (const n of NODES) { const d = Math.hypot(n[0] - p.x, n[1] - p.y); if (n === ex || d > 10 || n[1] < p.y - 2) continue;
    const w = d - 4 * Math.sign((n[0] - p.x) * p.face); if (w < bd) { bd = w; b = n; } } return b; };
  if (hit('grab') && p.mode === 'normal') { const b = near(p.last); if (b) { p.node = b; p.len = Math.hypot(b[0] - p.x, b[1] - p.y); p.mode = 'swing'; p.ground = false; } }
  // Öbür kol: başka node -> çift kanca, aynı node -> sapan (SlingshotState)
  if (hit('dual') && p.mode === 'swing') { const b = near(p.node); if (b) { p.node2 = b; p.len2 = Math.hypot(b[0] - p.x, b[1] - p.y); p.mode = 'dual'; } }
  if (hit('sling') && p.mode === 'swing' && p.slingOk) { const dx = p.node[0] - p.x, dy = p.node[1] - p.y, l = Math.hypot(dx, dy); p.sdx = dx / l; p.sdy = dy / l; p.mode = 'pull'; p.t = 0; p.slingOk = false;
    p.sling = [p.x + p.sdx * 20, p.y + p.sdy * 20]; }
  if (p.mode === 'dash') { p.vx = p.sdx * S.dash; p.vy = p.sdy * S.dash; if (p.t >= S.dashT) { p.mode = 'normal'; p.vx *= .667; p.vy *= .5; } }
  else if (p.mode === 'pull') { p.vx = -p.sdx * 10; p.vy = -p.sdy * 10; if (p.t >= .1) { p.last = p.node; p.node = null; p.mode = 'sling'; p.t = 0; p.stop = .05; ev && ev('sling', p.sdx, p.sdy); } }
  else if (p.mode === 'sling') { p.vx = p.sdx * S.sling; p.vy = p.sdy * S.sling; if (p.t >= S.slingT) { p.mode = 'normal'; p.sling = null; p.vx = p.sdx * S.slingEnd; p.vy = p.sdy * S.slingEnd * (p.sdy > 0 ? .75 : 1); } }
  else if (p.mode === 'dual') {
    p.dashReady = true; if (!i.grab && !i.dual) { p.mode = 'normal'; p.node = p.node2 = null; }
    else { p.vy -= 25 * dt; p.vx += i.x * 20 * dt; for (const [n, L] of [[p.node, p.len], [p.node2, p.len2]]) { const dx = n[0] - p.x, dy = n[1] - p.y, d = Math.hypot(dx, dy); if (d > L) { const ux = dx / d, uy = dy / d, f = ((d - L) * 40 - (p.vx * ux + p.vy * uy) * 5.5) * dt; p.vx += ux * f; p.vy += uy * f; } } }
  }
  else if (p.mode === 'swing') {
    p.dashReady = true;
    if (!i.grab) { p.mode = 'normal'; p.last = p.node; p.node = null; }
    else {
      const rx = (p.x - p.node[0]) / p.len, ry = (p.y - p.node[1]) / p.len, tx = -ry, ty = rx;
      let vt = p.vx * tx + p.vy * ty; vt += (-S.swingG * ty + i.x * S.pump * Math.sign(tx || 1)) * dt; vt = clamp(vt, -S.maxSwing, S.maxSwing);
      const a = Math.atan2(ry, rx) + vt / p.len * dt, nx = p.node[0] + Math.cos(a) * p.len, ny = p.node[1] + Math.sin(a) * p.len;
      p.vx = (nx - p.x) / dt; p.vy = (ny - p.y) / dt;
    }
  }
  if (p.mode === 'normal') {
    const want = Math.abs(i.x) > .3 ? Math.sign(i.x) * S.maxRun : 0, m = p.ground ? 1 : S.air;
    const over = Math.abs(p.vx) > S.maxRun && Math.sign(p.vx) === Math.sign(want || p.vx);
    const d = (over ? S.reduce : S.accel) * m * dt; p.vx += clamp(want - p.vx, -d, d);
    if (hit('jump') && p.ground) { p.vy = S.jump; p.jumpT = S.varJump; p.ground = false; }
    if (p.jumpT > 0 && i.jump) { p.vy = Math.max(p.vy, S.jump); p.jumpT -= dt; }
    else { p.jumpT = 0; const g = S.grav * (Math.abs(p.vy) < S.half && i.jump ? .5 : 1); p.vy = Math.max(p.vy - g * dt, -S.maxFall); }
  }
  const wasG = p.ground; p.ground = false;
  p.x += p.vx * dt; for (const [x, y, w, h] of SOLIDS) if (p.x + .5 > x && p.x - .5 < x + w && p.y + 1 > y && p.y - 1 < y + h) { p.x = p.vx > 0 ? x - .5 : x + w + .5; p.vx = 0; }
  p.y += p.vy * dt; for (const [x, y, w, h] of SOLIDS) if (p.x + .5 > x && p.x - .5 < x + w && p.y + 1 > y && p.y - 1 < y + h) { if (p.vy <= 0) { p.y = y + h + 1; p.ground = true; p.groundY = y + h; p.dashReady = p.slingOk = true; p.last = null; } else p.y = y - 1; p.vy = 0; p.jumpT = 0; if (p.mode === 'sling') { p.mode = 'normal'; p.sling = null; } }
  if (wasG && !p.ground && p.vy <= 0 && p.mode === 'normal') p.vy = Math.min(p.vy, 0);
  p.prev = { ...i };
}

// ---- Eski kamera ----
class OldCam {
  constructor(p, room = ROOM) { this.room = room; this.size = 12; this.fx = p.x; this.fy = p.y; this.lx = this.ly = 0; this.rx = p.x; this.ry = p.y; const c = this.conf(p.x, p.y); this.x = c[0]; this.y = c[1]; this.lfx = p.x; this.lfy = p.y; this.ddx = this.ddy = 0; this.pdx = this.x - this.rx; this.pdy = this.y - this.ry; }
  conf(x, y) { const r = this.room, h = this.size, w = h * ASPECT; return [r.x1 - r.x0 <= 2 * w ? (r.x0 + r.x1) / 2 : clamp(x, r.x0 + w, r.x1 - w), r.y1 - r.y0 <= 2 * h ? (r.y0 + r.y1) / 2 : clamp(y, r.y0 + h, r.y1 - h)]; }
  snap(p) { this.fx = p.x; this.fy = p.y; } // OnSlingshotLaunch -> SnapToTarget
  update(p, dt) { // p.x/p.y = rigidbody.position (fizik adımı, enterpolasyonsuz)
    // Oyuncu kinematik ve MovePosition ile taşınıyor: targetRigidbody.linearVelocity 0 okunur, kodun öne bakışı ve hızla artan takibi hiç çalışmaz.
    const LV = this.lv || 0, sp = LV * Math.hypot(p.vx, p.vy), cap = lerp(2, 12, clamp(sp / 70, 0, 1)), m = Math.min(sp * .15, cap), k = sp > 0 ? m / sp : 0, a = clamp(dt * 5, 0, 1);
    this.lx = lerp(this.lx, p.vx * k, a); this.ly = lerp(this.ly, p.vy * k, a);
    let cx = p.x, cy = p.y; if (p.node) { const n = p.node, m = p.node2 || n; cx = lerp(cx, (n[0] + m[0]) / 2, .3); cy = lerp(cy, (n[1] + m[1]) / 2, .3); }
    const f = clamp(dt * lerp(5, 20, clamp(sp / 70, 0, 1)), 0, 1); this.fx = lerp(this.fx, cx + this.lx, f); this.fy = lerp(this.fy, cy + this.ly, f);
    const r = this.room; this.fx = clamp(this.fx, r.x0, r.x1); this.fy = clamp(this.fy, r.y0, r.y1);
    // PositionComposer: öne bakış 0.3 sn, ölü bölge %10, sönüm 1 sn, sert sınır %60
    const tx = this.fx + (this.fx - this.lfx) / dt * .3, ty = this.fy + (this.fy - this.lfy) / dt * .3; this.lfx = this.fx; this.lfy = this.fy;
    const h = this.size, w = h * ASPECT, off = (d, l) => d > l ? d - l : d < -l ? d + l : 0, q = 1 - Math.exp(-4.60517 * dt);
    let ox = off(tx - this.rx, .1 * w) * q, oy = off(ty - this.ry, .1 * h) * q;
    ox += off(this.fx - this.rx - ox, .6 * w); oy += off(this.fy - this.ry - oy, .6 * h); this.rx += ox; this.ry += oy;
    // Confiner2D: kenara yaklaşırken yavaşlatma (5 birim) + sönüm 0.3
    let [nx, ny] = this.conf(this.rx, this.ry), dx = nx - this.x, dy = ny - this.y, l = Math.hypot(dx, dy);
    if (l > 1e-4) { const b = [r.x0 + w, r.x1 - w, r.y0 + h, r.y1 - h], ux = dx / l, uy = dy / l; let d = 5; if (ux > 1e-6) d = Math.min(d, (b[1] - this.x) / ux); if (ux < -1e-6) d = Math.min(d, (b[0] - this.x) / ux); if (uy > 1e-6) d = Math.min(d, (b[3] - this.y) / uy); if (uy < -1e-6) d = Math.min(d, (b[2] - this.y) / uy);
      const t = clamp(d / 5, 0, 1), z = Math.min(1, t * t * t + .05); nx = lerp(this.x, nx, z); ny = lerp(this.y, ny, z); }
    let qx = nx - this.rx, qy = ny - this.ry; const pl = Math.hypot(this.pdx, this.pdy), ql = Math.hypot(qx, qy);
    if (pl > .1 && ql > 1e-4 && (this.pdx * qx + this.pdy * qy) / pl / ql < Math.cos(10 * Math.PI / 180)) { this.ddx += qx - this.pdx; this.ddy += qy - this.pdy; }
    this.pdx = qx; this.pdy = qy; const e = Math.exp(-4.60517 * dt / .3); this.ddx *= e; this.ddy *= e; this.x = this.rx + qx - this.ddx; this.y = this.ry + qy - this.ddy;
  }
}

// ---- Yeni kamera ----
// Başlangıç değerleri: sahnelerin tamamında aranarak bulundu, gamepad'le denenecek.
const FREE = { fT: .5, fk: .24, fcap: 2, dx: 1.6, dy: 2.4, fallV: 6, fallK: .6, fallCap: 9, fallT: .24 };
const Q = { Tx: .4, Ty: .28, lead: 4.5, leadT: .4, hold: 7, look: 1.5, lookT: .3, aimT: .34, lim: .68, limAim: .85, wIn: .12, wOut: .45, px: .2, py: .25, up: 1.5 };
const OPT = { free: true, dir: false, floor: false, swing: true, fall: true, sling: true, spring: true, lead: 1, smooth: 1 };
class NewCam {
  constructor(p, opt = OPT, room = ROOM) { this.o = opt; this.room = room; this.size = 12; this.dir = p.face; this.turn = 0; this.lead = p.face * 3.5; this.gy = p.y - 1; this.svx = 0; this.svy = 0; this.lx = p.x; this.look = 0; this.w = 0; this.ax = p.x; this.ay = p.y; const c = this.conf(p.x + this.lead, this.gy + 3); this.x = c[0]; this.y = c[1]; this.vx = this.vy = 0; }
  conf(x, y) { return OldCam.prototype.conf.call(this, x, y); }
  snap() {}
  spring(k, target, T, dt, max) { const v = 'v' + k, om = 2 / T, d = this[k] - target, e = Math.exp(-om * dt), t = (this[v] + om * d) * dt; this[v] = (this[v] - om * t) * e; this[k] = target + (d + t) * e; }
  update(p, dt) { // p.x/p.y = enterpolasyonlu transform
    const o = this.o, ease = T => 1 - Math.exp(-dt / T);
    const vm = p.mode === 'dash' || p.mode === 'pull' ? S.maxRun : 60, sv = Math.hypot(p.vx, p.vy), vk = sv > vm ? vm / sv : 1; // dash 5 birimlik kısa bir hamle: hızını kovalamaz
    this.svx = lerp(this.svx, p.vx * vk, ease(.08)); this.svy = lerp(this.svy, p.vy * vk, ease(.08));
    // 1) Yön kilidi: yeni yönde 6 birim gidilene kadar kamera bekler (oyuncu kadrajda dolaşır)
    const mv = p.x - this.lx; this.lx = p.x;
    if (!p.node) { if (mv * this.dir < 0) { this.turn += Math.abs(mv); if (this.turn > (this.q || Q).hold || !o.dir) { this.dir = Math.sign(mv); this.turn = 0; } } else if (mv * this.dir > 0) this.turn = Math.max(0, this.turn - 2 * Math.abs(mv)); }
    const q = this.q || Q, Tx = q.Tx * o.smooth, Ty = q.Ty * o.smooth, sp = Math.abs(this.svx), fast = clamp((sp - 13) / 32, 0, 1);
    const moving = this.svx * this.dir > 0 ? sp : 0;
    const wantLead = this.dir * (lerp(q.lead, q.lead * 2, fast) * o.lead + moving * Tx); this.lead = lerp(this.lead, wantLead, ease(q.leadT));
    const hold = o.dir && !p.node && this.turn > 0;
    // 2) Zemin kilidi: küçük zıplama kamerayı oynatmaz
    const feet = p.y - 1; if (o.floor) { if (p.ground) this.gy = p.groundY; else if (feet > this.gy + 5) this.gy = feet - 5; else if (feet < this.gy) this.gy = feet; } else this.gy = feet;
    // 3) Düşüş bakışı
    const below = p.ground || feet > this.gy + .05 ? 0 : 1; // yalnız kalkılan zeminin altına inince
    const fall = o.fall && !p.node && below ? clamp((-this.svy - 8) / 12, 0, 1) : 0; this.look = lerp(this.look, fall, ease(q.lookT));
    let tx = p.x + this.lead, ty = this.gy + q.up - this.look * q.look + (!p.ground && (below || !o.floor || feet >= this.gy + 4.9) ? this.svy * Ty : 0);
    // 4) Sallanma çerçevesi: kanca ve yay kadrajda, oyuncu yay içinde gezer
    if (p.node) { const n = p.node, m = p.node2 || n; this.ax = (n[0] + m[0]) / 2; this.ay = (n[1] + m[1]) / 2; this.al = p.len; this.gy = p.y - 1; this.dir = Math.sign(p.vx) || this.dir; this.turn = 0; }
    this.w = lerp(this.w, p.node && o.swing ? 1 : 0, ease(p.node ? q.wIn : q.wOut));
    if (p.node && !o.swing) { tx = p.x; ty = p.y; }
    const sx = lerp(this.ax, p.x, q.px), sy = lerp(this.ay - (this.al || 8) * .55, p.y, q.py); tx = lerp(tx, sx, this.w); ty = lerp(ty, sy, this.w);
    // Sapan: varış noktası gerilme başlarken bellidir; kamera oraya tek yumuşak hareketle gider
    const aim = o.sling && p.sling && (p.mode === 'pull' || p.mode === 'sling'); if (aim) { tx = p.sling[0] + p.sdx * 4; ty = p.sling[1] + p.sdy * 2; this.gy = p.y - 1; }
    if (o.free) { const F = this.F || FREE, e = ease(F.fT); this.fx = lerp(this.fx || 0, p.node ? 0 : p.vx * vk, e); this.fy = lerp(this.fy || 0, p.node ? 0 : p.vy * vk, e);
      const cl = v => clamp(v * F.fk, -F.fcap, F.fcap), wx = p.x + cl(this.fx), wy = p.y + (this.fy < -F.fallV ? Math.max(cl(this.fy) + (this.fy + F.fallV) * F.fallK, -F.fallCap) : cl(this.fy)); if (this.qx === undefined) { this.qx = wx; this.qy = wy; }
      this.qx = clamp(this.qx, wx - F.dx, wx + F.dx); this.qy = clamp(this.qy, wy - F.dy, wy + F.dy); tx = lerp(this.qx, sx, this.w); ty = lerp(this.qy, sy, this.w); if (aim) { tx = p.sling[0] + p.sdx * 4; ty = p.sling[1] + p.sdy * 2; } }
    // Sıradaki hedefe çekim: oyuncu elle konan bölgedeyken kamera hedefe doğru kayar, güvenli alanı aşmaz
    const z = o.pull; if (z) { const inn = !p.node && p.x > z.x0 && p.x < z.x1 && p.y > z.y0 && p.y < z.y1; this.pw = lerp(this.pw || 0, inn ? z.w : 0, ease(.45)); tx = lerp(tx, z.x, this.pw); ty = lerp(ty, z.y, this.pw); }
    // 5) Güvenli alan: oyuncu kadrajın iç %62'sinde kalır (sınırdan ÖNCE hedefe uygulanır)
    const h = this.size, w = h * ASPECT; if (hold && !o.free && !aim && !(this.pw > .02)) tx = this.hx; else this.hx = tx;
    if (!aim) tx = clamp(tx, p.x - .5 * w - moving * Tx, p.x + .5 * w + moving * Tx);
    // Sakin kamera: öne bakış yok; oyuncu ortadaki pencerede (±6 x ±3.5) gezerken kamera durur
    if (o.calm && !aim) { const bx = p.x, by = this.gy + 1 + q.up; if (this.kx === undefined) { this.kx = this.x; this.ky = this.y; } this.kx = clamp(this.kx, bx - 6, bx + 6); this.ky = clamp(this.ky, by - 3.5, by + 3.5); tx = p.node ? lerp(this.kx, tx, this.w) : this.kx; ty = p.node ? lerp(this.ky, ty, this.w) : this.ky; }
    [tx, ty] = this.conf(tx, ty);
    if (o.spring) { this.spring('x', tx, aim ? q.aimT : Tx, dt); this.spring('y', ty, aim ? q.aimT : o.free && this.fy < -(this.F || FREE).fallV ? Math.min(Ty, FREE.fallT) : Ty, dt); } else { this.x = lerp(this.x, tx, ease(.12)); this.y = lerp(this.y, ty, ease(.12)); }
    this.lim = lerp(this.lim || q.lim, aim ? q.limAim : q.lim, ease(aim ? .02 : .25)); const gx = this.lim * w, gy = this.lim * h, c = this.conf(clamp(this.x, p.x - gx, p.x + gx), clamp(this.y, p.y - gy, p.y + gy));
    this.x = c[0]; this.y = c[1];
  }
}

// ---- Otomatik hareketler ----
const K = o => ({ x: 0, y: 0, jump: false, dash: false, grab: false, dual: false, sling: false, ...o });
const pumpX = p => Math.sign(p.vx) || 1;
const SCENES = {
  swing: { ad: 'Tek node', x: 40, y: 13, T: 6, init: p => { p.vx = 8; }, input: (t, p) => K({ grab: t > .02, x: p.node ? pumpX(p) * .4 : 1 }) },
  chain: { ad: "Node'dan node'a", x: 38, y: 14, T: 5.2, init: p => { p.vx = 13; p.vy = 3; p.auto = 0; }, input: (t, p) => { // yayın ileri ucunda bırak, sonraki node'u yakala
    if (p.node) { p.auto = (p.x > p.node[0] + p.len * .55 && p.vx > 0 && p.node[0] < 75) ? -1 : 1; } else p.auto = p.auto < 0 ? p.auto - 1 : 1; if (p.auto < -8) p.auto = 1; return K({ grab: p.auto > 0, x: p.node ? pumpX(p) : 1 }); } },
  dual: { ad: 'Çift kanca', x: 60, y: 32, T: 5.5, init: p => { p.vx = 7; }, input: (t, p) => K({ grab: t > .02, dual: t > 1.2 && t < 4.2, x: p.node2 ? (Math.floor(t / .55) % 2 ? -1 : 1) : p.node ? pumpX(p) * .5 : 1 }) },
  sling: { ad: 'Sapan', x: 15, y: 33, T: 4.4, init: p => { p.vx = 9; }, input: (t, p) => { // sallan, geri uçta sapana gir, varınca sonraki node'u yakala
    if (p.mode === 'swing' && p.slingOk && t > 1.1 && p.x < p.node[0] - 4.5 && p.y < p.node[1] - 3.5) p.go = 1; return K({ grab: p.slingOk || (p.mode === 'normal' && Math.floor(t * 12) % 2 === 0) || !!p.node, sling: !!p.go && p.slingOk, x: p.node ? pumpX(p) * .6 : 1 }); } },
  hop: { ad: 'Koş ve zıpla', x: 4, y: 7, T: 4.2, input: (t) => K({ x: t > .3 ? 1 : 0, jump: t > .5 && (t % .62) < .16, dash: t > 2.6 && t < 2.7 }) },
  zig: { ad: 'Sağa sola dön', x: 14, y: 7, T: 5, input: (t) => K({ x: t < .3 ? 0 : Math.floor((t - .3) / .38) % 2 ? -1 : 1, jump: (t % .9) > .5 && (t % .9) < .62 }) },
  next: { ad: 'Sıradaki hedef', gizli: true, x: 9, y: 7, T: 5.4, input: (t) => K({ x: (t > .4 && t < .9) || t > 3.4 ? 1 : 0, jump: t > 4 && t < 4.2 }) },
  fall: { ad: 'Yüksekten düş', x: 100, y: 36.5, T: 3.6, input: (t) => K({ x: t > .3 && t < 1.35 ? 1 : 0 }) },
};
/** Bir sahneyi verilen kare hızında çalıştırır; kare başına oyuncu ve kamera konumu döner. */
function run(name, Cam, hz = 144, opt) {
  const s = SCENES[name], p = player(s.x, s.y); s.init && s.init(p); let cam = null, out = [], acc = 0, tf = 0, launched = false;
  for (let n = 0; n < 30 && !s.init; n++) step(p, K({})); p.px = p.x; p.py = p.y;
  cam = new Cam(p, opt); for (let n = 0; n < hz * 1.5; n++) cam.update({ ...p, vx: 0, vy: 0 }, 1 / hz);
  for (let t = 0; t < s.T; t += 1 / hz) { acc += 1 / hz; while (acc >= FIX) { acc -= FIX; step(p, s.input(tf, p), e => { if (e === 'sling') launched = true; }); tf += FIX; }
    const a = acc / FIX, rx = lerp(p.px, p.x, a), ry = lerp(p.py, p.y, a); if (launched) { cam.snap(p); launched = false; }
    cam.update(Cam === OldCam ? p : { ...p, x: rx, y: ry }, 1 / hz); out.push({ t, x: rx, y: ry, vx: p.vx, vy: p.vy, cx: cam.x, cy: cam.y, node: p.node, node2: p.node2, mode: p.mode, face: p.face }); }
  return out;
}
/** Konfor ölçüleri. */
function metrics(tr, hz = 144) {
  const v = [], R = ROOM, fr = f => [f.cx > R.x0 + 21.4 && f.cx < R.x1 - 21.4, f.cy > R.y0 + 12.05 && f.cy < R.y1 - 12.05]; let rev = 0, last = [0, 0], path = 0, vmax = 0, acc = 0, amax = 0, jud = 0, edge = 1, ahead = 9, off = 0;
  for (let i = 1; i < tr.length; i++) { v.push([(tr[i].cx - tr[i - 1].cx) * hz, (tr[i].cy - tr[i - 1].cy) * hz]); path += Math.hypot(tr[i].cx - tr[i - 1].cx, tr[i].cy - tr[i - 1].cy); }
  for (const u of v) { vmax = Math.max(vmax, Math.hypot(...u)); for (const k of [0, 1]) if (Math.abs(u[k]) > 1.5) { const s = Math.sign(u[k]); if (last[k] && s !== last[k]) rev++; last[k] = s; } }
  // İvme 50 ms pencerede: tek karelik sayısal gürültü değil, gözün göreceği hız değişimi
  const wn = Math.round(hz * .05); let c = 0; for (let i = wn; i < v.length; i++) { const a = Math.hypot(v[i][0] - v[i - wn][0], v[i][1] - v[i - wn][1]) / .05; acc += a * a; amax = Math.max(amax, a); c++; }
  for (const f of tr) { const dx = f.x - f.cx, dy = f.y - f.cy; edge = Math.min(edge, 1 - Math.max(Math.abs(dx) / (12 * ASPECT), Math.abs(dy) / 12)); off += Math.hypot(dx, dy);
    const sp = Math.hypot(f.vx, f.vy); if (sp > 10) { const X = f.vx ? ((f.vx > 0 ? 1 : -1) * 12 * ASPECT - dx) / f.vx : 9, Y = f.vy ? ((f.vy > 0 ? 1 : -1) * 12 - dy) / f.vy : 9; ahead = Math.min(ahead, X, Y); } }
  for (let i = 2; i < v.length; i++) jud += Math.hypot(v[i][0] - 2 * v[i - 1][0] + v[i - 2][0], v[i][1] - 2 * v[i - 1][1] + v[i - 2][1]);
  // Oyuna özgü: menzildeki (10 birim) node kadraj dışında kaldı mı; sapanın varışı fırlatıştan ne kadar önce göründü
  let hid = 0, near = 0, seen = null, go = null; const H = 12, W = H * ASPECT;
  for (const f of tr) { for (const n of NODES) if (Math.hypot(n[0] - f.x, n[1] - f.y) < 10) { near++; if (Math.abs(n[0] - f.cx) > W || Math.abs(n[1] - f.cy) > H) hid++; } }
  const si = tr.findIndex(f => f.mode === 'sling'), ei = si < 0 ? -1 : si + tr.slice(si).findIndex(f => f.mode !== 'sling');
  if (si >= 0) { const E = tr[ei]; go = tr[ei].t - tr[si].t; for (let i = si; i <= ei; i++) if (Math.abs(E.x - tr[i].cx) < W && Math.abs(E.y - tr[i].cy) < H) { seen = E.t - tr[i].t; break; } }
  return { hid: near ? hid / near : 0, seen, go, rev: rev / tr[tr.length - 1].t, path, vmax, arms: Math.sqrt(acc / c), amax, edge, ahead, off: off / tr.length, jud: jud / v.length };
}
const api = { S, ROOM, SOLIDS, SPIKES, NODES, ASPECT, FIX, player, step, OldCam, NewCam, OPT, Q, FREE, SCENES, run, metrics, lerp, clamp };
if (typeof module !== 'undefined') module.exports = api; else root.KAM = api;
})(this);
