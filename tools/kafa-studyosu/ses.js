// Ezilme sesleri: çarpmalar hareket hesabından okunur, ses kodla üretilir (kayıt yok, lisans yok).
// Kuyruklar başa sarar, bu yüzden ses de görüntüyle aynı yerden döngülenir.
(function (root) {
  const SR = 48000, TAU = Math.PI * 2, clamp = (x) => Math.min(1, Math.max(0, x));
  /** [{ f, power 0–1, pan 0–1, r }] */
  function hits(sim) {
    const prev = new Map(), last = new Map(), out = [];
    sim.frames.forEach((fr, f) => {
      const g = (f < sim.open ? 4300 : 6500) / sim.fps;
      for (const p of fr) {
        const q = prev.get(p.id); prev.set(p.id, p);
        if (!q || p.y < -p.r || p.y - p.r > sim.H) continue;
        const power = clamp((Math.hypot(p.hvx - q.hvx, p.hvy - q.hvy - g) - 300) / 1900);
        if (power > .05 && f - (last.get(p.id) ?? -99) > 9) { last.set(p.id, f); out.push({ f, power, pan: clamp(p.x / sim.W), r: p.r }); }
      }
    });
    return out;
  }
  function synth(sim) {
    const len = Math.round(sim.frames.length / sim.fps * SR), L = new Float32Array(len), R = new Float32Array(len);
    let sd = 4242; const rnd = () => (sd = (sd * 16807) % 2147483647) / 2147483647, noise = () => rnd() * 2 - 1;
    const put = (at, n, pan, fn) => { const gl = Math.cos(pan * Math.PI / 2), gr = Math.sin(pan * Math.PI / 2); for (let i = 0; i < n; i++) { const v = fn(i / SR, i), k = (at + i) % len; L[k] += v * gl; R[k] += v * gr; } };
    /** Süpürülen bant geçiren gürültü: ıslak, yapışkan kısım */
    const wet = (from, to, tau, q) => { let lo = 0, bp = 0; return (t) => { const fc = to + (from - to) * Math.exp(-t / tau), k = 2 * Math.sin(Math.PI * fc / SR); lo += k * bp; bp += k * (noise() - lo - bp / q); return bp; }; };
    for (const h of hits(sim)) {
      const at = Math.round(h.f / sim.fps * SR), s = h.power, amp = .12 + .5 * s, base = 24000 / h.r * (.9 + .2 * rnd()), pan = .2 + .6 * h.pan;
      let ph = 0; const nz = wet(2400 + 900 * s, 420, .05, 3.5);
      put(at, Math.round(SR * .34), pan, (t) => {
        ph += TAU * base * (.55 + 1.3 * Math.exp(-t * 34)) / SR;
        const body = Math.sin(ph) * Math.exp(-t * 20), squish = nz(t) * (Math.exp(-t * 24) + .55 * Math.exp(-(((t - .12) / .035) ** 2)));
        return amp * Math.min(1, t / .003) * Math.min(1, (.34 - t) / .03) * (.8 * body + .34 * squish);
      });
      for (let b = 0, n = 1 + Math.round(3 * s + rnd()); b < n; b++) { // küçük baloncuklar: tizleşen kısa bipler
        const f0 = 500 + 1300 * rnd(), d = .018 + .03 * rnd(); let p = 0;
        put(at + Math.round(SR * (.02 + .17 * rnd())), Math.round(SR * d), pan, (t) => { p += TAU * f0 * (1 + 1.1 * t / d) / SR; return amp * .2 * Math.sin(p) * Math.sin(Math.PI * t / d); });
      }
    }
    let ph = 0; const wh = wet(300, 1500, .5, 1.1); // zemin açılınca: çekilme
    put(Math.round(sim.open / sim.fps * SR), Math.round(SR * 1.2), .5, (t) => { ph += TAU * (210 - 110 * t) / SR; const e = Math.sin(Math.PI * t / 1.2) ** 2; return e * (.2 * wh(t) + .1 * Math.sin(ph + 3 * Math.sin(t * 40))); });
    for (let i = 0; i < len; i++) { L[i] = Math.tanh(L[i] * 1.1) * .9; R[i] = Math.tanh(R[i] * 1.1) * .9; }
    return { sr: SR, L, R };
  }
  /** 16 bit stereo WAV. from: başlangıç örneği (döner), times: kaç kez üst üste */
  function wav({ sr, L, R }, from = 0, times = 1, gain = 1) {
    const n = L.length * times, b = Buffer.alloc(44 + n * 4), soft = (v) => { const a = Math.abs(v); return a < .6 ? v : Math.sign(v) * (.6 + .28 * Math.tanh((a - .6) / .28)); }, w = (v) => Math.round(soft(v * gain) * 32767); // tepeler yumuşakça -1 dB altında kalır
    b.write('RIFF', 0); b.writeUInt32LE(36 + n * 4, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(2, 22);
    b.writeUInt32LE(sr, 24); b.writeUInt32LE(sr * 4, 28); b.writeUInt16LE(4, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(n * 4, 40);
    for (let i = 0; i < n; i++) { const k = (i + from) % L.length; b.writeInt16LE(w(L[k]), 44 + i * 4); b.writeInt16LE(w(R[k]), 46 + i * 4); }
    return b;
  }
  root.KafaSes = { hits, synth, wav };
  if (typeof module !== 'undefined') module.exports = root.KafaSes;
})(typeof window !== 'undefined' ? window : globalThis);
