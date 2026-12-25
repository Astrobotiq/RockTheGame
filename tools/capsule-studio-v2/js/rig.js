// Şeker kahramanın iskeleti (oyundaki Player sprite'ından okunan dikey karakter):
// üstte taç, ortada pembe kafa, sağa bakan iki büyük göz, altta turuncu elbise,
// kollar elbisenin başladığı yerden çıkar.
// Koordinatlar kahraman grubunun yerel biriminde; kafa merkezi (0,0), kafa yarıçapı ~72.
// Gövde açısı (rot) ve ezilme (squash) kafaya bağlı parçaları döndürür; eller ve dirsekler
// kahraman çerçevesinde durur, böylece gövde dönünce eller yerinde kalır.
import { add, rot, armPath, DEG } from './geom.js';

export const HEAD = { rx: 72, ry: 70 };
export const CROWN_ANCHOR = [0, -60];
export const DRESS_ANCHOR = [0, 56];
export const SHOULDER = { L: [-40, 62], R: [40, 62] };
export const SQUASH_MIN = 0.4, SQUASH_MAX = 2.5;

export const clampSquash = (s) => Math.min(SQUASH_MAX, Math.max(SQUASH_MIN, Number.isFinite(s) ? s : 1));

// Noktalar [x, y, yumuşak(1)/sivri(0)].
export const CROWN_PTS = [[-44, 8, 0], [-70, -58, 0], [-26, -24, 0], [-6, -46, 0], [12, -26, 0], [36, -86, 0], [46, 8, 0]];
export const DRESS_PTS = [[-26, 0, 0], [26, 0, 0], [42, 38, 1], [62, 80, 0], [30, 86, 1], [-2, 88, 1], [-34, 86, 1], [-62, 80, 0], [-44, 38, 1]];

const arm = (elbow, hand, glove) => ({ elbow, hand, front: false, glove, side: 'back', gloveRot: null, pinnedTo: null, width: 1 });
const copyPts = (pts) => pts.map((p) => [...p]);

export const POSES = {
  dualSwing: { label: 'Çift sallanma', rot: 10, sway: -18, L: arm([-130, -60], [-205, -205], 'fist'), R: arm([120, -50], [175, -225], 'open'), look: [0.6, -0.7] },
  release: { label: 'Bırakış', rot: 22, sway: -28, L: arm([-120, 70], [-170, 120], 'palm'), R: arm([130, -60], [215, -175], 'open'), look: [1, -0.5] },
  reach: { label: 'Uzanma', rot: -8, sway: 12, L: arm([-110, 0], [-150, -40], 'fist'), R: arm([140, 20], [240, -40], 'point'), look: [1, 0] },
  idle: { label: 'Duruş', rot: 0, sway: 0, L: arm([-62, 104], [-76, 140], 'open'), R: arm([64, 104], [80, 140], 'open'), look: [0.5, 0] },
  cheer: { label: 'Sevinç', rot: -4, sway: 6, L: arm([-110, 10], [-120, -110], 'thumb'), R: arm([110, 10], [125, -110], 'thumb'), look: [0.3, -0.6] },
};

// Hazır ifadeler: yalnızca ifade alanlarını değiştirir; bakış, göz boyu ve konum kalır.
export const EXPRESSIONS = {
  calm: { label: 'Sakin', lidTop: 0.15, lidBottom: 0.05, lidTilt: 0, pupil: 1, brow: 'none', mouth: 'none' },
  focused: { label: 'Odaklı', lidTop: 0.36, lidBottom: 0.08, lidTilt: 10, pupil: 0.9, brow: 'angry', mouth: 'flat' },
  angry: { label: 'Kızgın', lidTop: 0.4, lidBottom: 0.1, lidTilt: 24, pupil: 0.85, brow: 'angry', mouth: 'gritted' },
  happy: { label: 'Mutlu', lidTop: 0.08, lidBottom: 0.18, lidTilt: -6, pupil: 1, brow: 'raised', mouth: 'grin' },
  surprised: { label: 'Şaşkın', lidTop: 0, lidBottom: 0, lidTilt: 0, pupil: 0.7, brow: 'raised', mouth: 'oh' },
  worried: { label: 'Endişeli', lidTop: 0.22, lidBottom: 0.05, lidTilt: -18, pupil: 0.9, brow: 'worried', mouth: 'wobble' },
  smug: { label: 'Kendinden emin', lidTop: 0.4, lidBottom: 0.12, lidTilt: 4, pupil: 1, brow: 'skeptical', mouth: 'smirk' },
  shout: { label: 'Bağırış', lidTop: 0.12, lidBottom: 0, lidTilt: 20, pupil: 0.75, brow: 'angry', mouth: 'shout' },
};

export function applyExpression(pose, name) {
  const e = EXPRESSIONS[name];
  if (!e) return;
  for (const [k, v] of Object.entries(e)) if (k !== 'label') pose.face[k] = v;
}

export function defaultPose(name = 'dualSwing') {
  const P = POSES[name] || POSES.dualSwing;
  return {
    rot: P.rot, squash: 1,
    crown: { rot: 0, scale: 1.15, pts: copyPts(CROWN_PTS), shade: true },
    dress: { rot: 0, sway: P.sway, length: 1, flare: 0, pts: copyPts(DRESS_PTS), shade: true, folds: 2, hem: { on: false, color: '#FCAE04', width: 10 }, pattern: 'none', patternColor: '#fff8e6' },
    face: { look: [...P.look], eyeScale: 1, eyeX: 0, lidTop: 0.15, lidBottom: 0.05, lidTilt: 0, pupil: 1, brow: 'none', mouth: 'none', mouthScale: 1, mouthX: 0, mouthY: 0, blush: false },
    colors: { body: '#ff51de', crown: '#fff157', dress: '#ff6736', arm: '#ff6736', eye: '#97338a' },
    outline: 1, gloveSet: 'new',
    fx: { kind: 'none', dir: -35, power: 1, blur: 0.6, count: 3, color: '#7b6cff' },
    arms: { L: { ...P.L, elbow: [...P.L.elbow], hand: [...P.L.hand] }, R: { ...P.R, elbow: [...P.R.elbow], hand: [...P.R.hand] } },
  };
}

/** Gövde (kafa) çerçevesinden kahraman çerçevesine. */
export function bodyToHero(p, pose) {
  const s = clampSquash(pose.squash);
  return rot([p[0] * s, p[1] / s], pose.rot);
}
export function heroToBody(p, pose) {
  const s = clampSquash(pose.squash);
  const q = rot(p, -pose.rot);
  return [q[0] / s, q[1] * s];
}

/** Taç noktaları, gövde çerçevesinde. */
export function crownPoints(pose) {
  const c = pose.crown, s = c.scale || 1;
  return c.pts.map((p) => add(CROWN_ANCHOR, rot([p[0] * s, p[1] * s], c.rot || 0)));
}
export function crownToBody(pose, local) {
  const c = pose.crown;
  return add(CROWN_ANCHOR, rot(local.map((v) => v * (c.scale || 1)), c.rot || 0));
}
export function bodyToCrown(pose, body) {
  const c = pose.crown;
  return rot([body[0] - CROWN_ANCHOR[0], body[1] - CROWN_ANCHOR[1]], -(c.rot || 0)).map((v) => v / (c.scale || 1));
}

/** Elbise yerel noktasını gövde çerçevesine: boy, genişleme, savrulma, dönüş. */
export function dressToBody(pose, p) {
  const d = pose.dress;
  const len = Math.max(0.3, d.length ?? 1);
  const y = p[1] * len;
  const depth = Math.max(0, p[1]) / 88;
  const x = p[0] * Math.max(0.2, 1 + (d.flare || 0) * depth) + Math.tan((d.sway || 0) * DEG) * y;
  return add(DRESS_ANCHOR, rot([x, y], d.rot || 0));
}
export function bodyToDress(pose, b) {
  const d = pose.dress;
  const len = Math.max(0.3, d.length ?? 1);
  const q = rot([b[0] - DRESS_ANCHOR[0], b[1] - DRESS_ANCHOR[1]], -(d.rot || 0));
  const py = q[1] / len;
  const depth = Math.max(0, py) / 88;
  const px = (q[0] - Math.tan((d.sway || 0) * DEG) * q[1]) / Math.max(0.2, 1 + (d.flare || 0) * depth);
  return [px, py];
}
export const dressPoints = (pose) => pose.dress.pts.map((p) => dressToBody(pose, p));

export function solve(pose) {
  const shoulders = { L: bodyToHero(SHOULDER.L, pose), R: bodyToHero(SHOULDER.R, pose) };
  const arms = {};
  for (const k of ['L', 'R']) arms[k] = armPath(shoulders[k], pose.arms[k].elbow, pose.arms[k].hand);
  return { shoulders, arms };
}
