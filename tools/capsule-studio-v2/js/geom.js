// Saf 2D vektör yardımcıları. DOM yok, node --test ile sınanır.
export const DEG = Math.PI / 180;
export const add = (a, b) => [a[0] + b[0], a[1] + b[1]];
export const sub = (a, b) => [a[0] - b[0], a[1] - b[1]];
export const mul = (a, k) => [a[0] * k, a[1] * k];
export const lerp = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t];
export const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);
export const angleOf = (v) => Math.atan2(v[1], v[0]) / DEG;
export const fromAngle = (deg, len = 1) => [Math.cos(deg * DEG) * len, Math.sin(deg * DEG) * len];
export function rot(p, deg) {
  const c = Math.cos(deg * DEG), s = Math.sin(deg * DEG);
  return [p[0] * c - p[1] * s, p[0] * s + p[1] * c];
}
export const r2 = (n) => (Math.round(n * 100) / 100);
export const fmt = (p) => r2(p[0]) + ' ' + r2(p[1]);

/** Kapalı ya da açık yumuşak eğri (Catmull-Rom → kübik bezier). */
export function catmull(pts, closed = false, tension = 1) {
  const n = pts.length;
  if (n < 2) return '';
  const P = (i) => closed ? pts[(i + n) % n] : pts[Math.max(0, Math.min(n - 1, i))];
  let d = 'M' + fmt(pts[0]);
  const last = closed ? n : n - 1;
  for (let i = 0; i < last; i++) {
    const p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2);
    const c1 = add(p1, mul(sub(p2, p0), tension / 6));
    const c2 = sub(p2, mul(sub(p3, p1), tension / 6));
    d += 'C' + fmt(c1) + ' ' + fmt(c2) + ' ' + fmt(p2);
  }
  return closed ? d + 'Z' : d;
}

/**
 * Omuzdan ele, dirsekten geçen eğri. Kuadratik bezier'in kontrol noktası
 * t=0.5'te dirseğe değecek şekilde seçilir: C = 2E - (S+H)/2.
 */
export function armPath(shoulder, elbow, hand) {
  const c = sub(mul(elbow, 2), mul(add(shoulder, hand), 0.5));
  let tan = sub(hand, c);
  if (Math.hypot(tan[0], tan[1]) < 1e-6) tan = sub(hand, shoulder);
  const endAngle = Math.hypot(tan[0], tan[1]) < 1e-6 ? 0 : angleOf(tan);
  const mid = add(add(mul(shoulder, 0.25), mul(c, 0.5)), mul(hand, 0.25));
  return { d: 'M' + fmt(shoulder) + 'Q' + fmt(c) + ' ' + fmt(hand), endAngle, mid, control: c };
}

/**
 * Nokta başına sivri/yumuşak köşeli yol. pts: [x, y, yumuşak(1)/sivri(0)].
 * Yumuşak noktada Catmull-Rom teğeti, sivri noktada kontrol noktası noktanın kendisi.
 */
export function smoothPath(pts, closed = true) {
  const n = pts.length;
  if (n < 2) return '';
  const P = (i) => closed ? pts[(i + n) % n] : pts[Math.max(0, Math.min(n - 1, i))];
  let d = 'M' + fmt(pts[0]);
  const last = closed ? n : n - 1;
  for (let i = 0; i < last; i++) {
    const p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2);
    const c1 = p1[2] ? add(p1, mul(sub(p2, p0), 1 / 6)) : p1;
    const c2 = p2[2] ? sub(p2, mul(sub(p3, p1), 1 / 6)) : p2;
    d += 'C' + fmt(c1) + ' ' + fmt(c2) + ' ' + fmt(p2);
  }
  return closed ? d + 'Z' : d;
}

/** Omuzda ince, elde kalın kol gövdesi (kapalı yol). */
export function taperedArm(shoulder, control, hand, wS, wH, steps = 14) {
  const L = [], R = [];
  for (let i = 0; i <= steps; i++) {
    const t = i / steps, u = 1 - t;
    const p = [u * u * shoulder[0] + 2 * u * t * control[0] + t * t * hand[0], u * u * shoulder[1] + 2 * u * t * control[1] + t * t * hand[1]];
    let tg = [2 * u * (control[0] - shoulder[0]) + 2 * t * (hand[0] - control[0]), 2 * u * (control[1] - shoulder[1]) + 2 * t * (hand[1] - control[1])];
    const len = Math.hypot(tg[0], tg[1]);
    tg = len < 1e-6 ? [1, 0] : [tg[0] / len, tg[1] / len];
    const w = (wS + (wH - wS) * t) / 2;
    L.push([p[0] - tg[1] * w, p[1] + tg[0] * w, 1]);
    R.push([p[0] + tg[1] * w, p[1] - tg[0] * w, 1]);
  }
  return smoothPath([...L, ...R.reverse()], true);
}
