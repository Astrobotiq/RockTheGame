// node ses.js <gecis|gosteri> <cikti.wav>: sesler kodla üretilir (kayıt ve lisans yok).
const fs = require('fs'), SR = 48000, TAU = Math.PI * 2;
(async () => {
  const { SHOW: E } = await import('./sahneler.js'), [kind, out] = process.argv.slice(2), len = kind === 'gecis' ? 1.3 : E.end, n = Math.round(len * SR), L = new Float32Array(n), R = new Float32Array(n);
  let sd = 991; const rnd = () => (sd = (sd * 16807) % 2147483647) / 2147483647, noise = () => rnd() * 2 - 1;
  const put = (t, d, pan, fn) => { const a = Math.round(t * SR); for (let i = 0; i < d * SR && a + i < n; i++) { const v = fn(i / SR) * Math.min(1, (d - i / SR) / .01); L[a + i] += v * Math.cos(pan * TAU / 4); R[a + i] += v * Math.sin(pan * TAU / 4); } };
  const band = (f0, f1, d, q) => { let lo = 0, bp = 0; return (t) => { const k = 2 * Math.sin(Math.PI * (f0 + (f1 - f0) * Math.min(1, t / d)) / SR); lo += k * bp; bp += k * (noise() - lo - bp / q); return bp; }; };
  const tone = (f) => { let p = 0; return (t) => Math.sin(p += TAU * f(t) / SR); };
  const thump = (t, a = .8, f = 52, pan = .5) => { const o = tone((x) => f * (1 + 2.6 * Math.exp(-x * 38))), z = band(1800, 300, .06, 1); put(t, .32, pan, (x) => a * (o(x) * Math.exp(-x * 12) + .35 * z(x) * Math.exp(-x * 60))); };
  const squish = (t, a, f, pan) => { const o = tone((x) => f * (.55 + 1.3 * Math.exp(-x * 34))), z = band(2400, 500, .3, 3.5); put(t, .3, pan, (x) => a * Math.min(1, x / .003) * (.8 * o(x) * Math.exp(-x * 20) + .3 * z(x) * Math.exp(-x * 22))); };
  const whoosh = (t, d, a, f0, f1) => { const z = band(f0, f1, d, 1.4); put(t, d, .5, (x) => a * z(x) * Math.sin(Math.PI * x / d) ** 2); };
  const boing = (t, a, f) => { const o = tone((x) => f * (1 + .9 * x) * (1 + .06 * Math.sin(TAU * 17 * x))); put(t, .4, .5, (x) => a * o(x) * Math.exp(-x * 8)); };
  const pluck = (t, f, a) => { const o = tone(() => f), q = tone(() => f * 2.01); put(t, .5, .5, (x) => a * (o(x) + .4 * q(x)) * Math.exp(-x * 9) * Math.min(1, x / .002)); };
  if (kind === 'gecis') {
    whoosh(0, .3, .5, 500, 2600);
    for (let i = 0; i < 13; i++) squish(.1 + i * .021 + rnd() * .012, .22, 110 + rnd() * 150, .15 + .7 * rnd());
    thump(.34, .55, 60); whoosh(.44, .5, .55, 2200, 260);
  } else {
    whoosh(0, .28, .3, 600, 3000); thump(E.square, .9, 50, .35); pluck(E.tri, 330, .2); thump(E.circle, .45, 82, .7);
    whoosh(E.land - .3, .28, .3, 2600, 700); thump(E.land, .75, 58, .35); squish(E.land, .4, 170, .35);
    pluck(E.ringIn, 440, .2); pluck(E.ringIn + .06, 554, .2); pluck(E.ringIn + .12, 659, .22);
    whoosh(E.grab - .16, .16, .4, 800, 3500); squish(E.grab, .3, 300, .5); whoosh(E.grab + .1, .85, .5, 400, 1700);
    thump(E.kick, .6, 95, .65); boing(E.kick, .22, 190); whoosh(E.release, .7, .35, 1500, 500);
    [0, 1, 2, 3].forEach((i) => thump(E.title + .16 + i * .05, .4, 70 + i * 8, .3 + i * .13));
    thump(E.top, 1, 46); squish(E.top, .45, 160, .7); boing(E.top, .16, 240); [440, 554, 659, 880].forEach((f, i) => pluck(E.sub + i * .0625, f, .2));
    // ince ritim: yarım vuruşta tık
    for (let t = .5; t < E.end - .4; t += .5) { const z = band(7000, 6000, .05, 2); put(t + .25, .05, .6, (x) => .1 * z(x) * Math.exp(-x * 90)); if (t >= E.ringIn) thump(t, .28, 48); }
  }
  const b = Buffer.alloc(44 + n * 4), w = (v) => Math.round(Math.tanh(v * 1.1) * .85 * 32767);
  b.write('RIFF', 0); b.writeUInt32LE(36 + n * 4, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(2, 22); b.writeUInt32LE(SR, 24); b.writeUInt32LE(SR * 4, 28); b.writeUInt16LE(4, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(n * 4, 40);
  for (let i = 0; i < n; i++) { b.writeInt16LE(w(L[i]), 44 + i * 4); b.writeInt16LE(w(R[i]), 46 + i * 4); } fs.writeFileSync(out, b);
})();
