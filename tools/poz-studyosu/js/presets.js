// Hazır hareketler. Yakın bacak "n", uzak bacak "f". Ayak değerleri bilek noktasıdır (zeminde y = 56.5).
(function (root) {
  const G = root.Poz.ANKLE;
  // Bir adım döngüsü: ayak yolu [x farkı, yerden yükseklik]; uzak bacak yarım döngü geriden gelir.
  const cycle = (path, bob, extra = {}, beat = [{}]) => {
    const n = path.length, keys = {};
    for (let i = 0; i < n; i++) {
      const a = path[i], b = path[(i + n / 2) % n], hy = 46 - bob[i % bob.length];
      keys[i] = { hy, nx: 30.5 + a[0], ny: G - a[1], fx: 33.5 + b[0], fy: G - b[1], ...extra, ...beat[i % beat.length] };
    }
    return keys;
  };
  // Tırmanma: ayaklar sırayla duvarı aşağı iter, sonra duvardan ayrılıp yukarı uzanır.
  // Seri zıplama: iniş ve kalkış aynı an. Etek düşüşten havada gelir, son kare Zıplama'nın son pozudur. İkinci hali bacakları değişmiş.
  const CHAIN = {
    0: { hy: 47, nx: 30, ny: 56.5, fx: 37, fy: 52, squash: 0.92, lift: 4.5, crown: 0.08 }, 1: { hy: 43.5, nx: 27.5, ny: 55.5, fx: 39.5, fy: 48.5, squash: 1.13, lift: 1, crown: -0.06 },
    2: { hy: 43, nx: 25, ny: 53.5, fx: 40.5, fy: 48, squash: 1.08, sway: -1, crown: -0.04 }, 3: { hy: 44, nx: 27, ny: 52, fx: 38.5, fy: 50 } };
  const swapLegs = (keys) => Object.fromEntries(Object.entries(keys).map(([i, k]) => [i, { ...k, nx: k.fx, ny: k.fy, fx: k.nx, fy: k.ny }]));
  const CHAIN_CLOTH = { len: 11, full: 10.5, lag: 0.5, bone: 7.4 };
  const climbKeys = () => {
    const foot = [[43.5, 46], [43.5, 48.5], [43.5, 52], [43.5, 54.5], [43.5, 56.5], [39.5, 56], [37.5, 52], [40.5, 47.5]], bob = [46.5, 44.5, 42.5, 44.5], keys = {};
    for (let i = 0; i < 8; i++) { const a = foot[i], b = foot[(i + 4) % 8]; keys[i] = { hy: bob[i % 4], hx: 30, nx: a[0], ny: a[1], fx: b[0], fy: b[1], wall: 1, lean: 1 + [0, 0.3, 0.6, 0.3][i % 4], sway: -1.5, squash: [0.95, 1, 1.05, 1][i % 4], crown: [-0.02, -0.05, -0.02, 0.03][i % 4] }; }
    return keys;
  };
  // Sallanmanın iki ucu: öne gidiş BACK'te başlar FRONT'ta biter, geri geliş tersi. Uç uca eklenince takılmaz.
  const SWING = { len: 12, full: 10, lag: 0.45, bone: 6.6 };
  const BACK = { hy: 43.5, nx: 22, ny: 50.5, fx: 25.5, fy: 52, lean: 0.5, sway: -5, crown: 0, squash: 0.97 }, FRONT = { hy: 43.5, nx: 41.5, ny: 50, fx: 44.5, fy: 48, lean: -1, sway: 6, crown: 0, squash: 0.97 };
  root.PozPresets = {
    run2: { name: 'Koşu 2', note: '8 kare, yaylı ve havadar', strip: 'Run', loop: true, fps: 12, frames: 8, speed: 5, cloth: { len: 13, full: 11, lag: 0.35, bone: 7.5 },
      keys: cycle([[9.5, 0.6], [4.5, 0], [-2, 0], [-9.5, 0.8], [-13, 5], [-8, 8], [2, 7], [11, 3.5]], [1, -0.5, 2, 5], { sway: -1.5, lean: 0.6 },
        [{ squash: 1, crown: 0.02 }, { squash: 0.94, crown: -0.05 }, { squash: 1, crown: -0.08 }, { squash: 1.05, crown: -0.03 }]) },
    run: { name: 'Koşu', note: '8 kare, daha sakin', strip: 'Run', loop: true, fps: 12, frames: 8, speed: 5, cloth: { len: 11.5, full: 10.5, lag: 0.35, bone: 7.5 },
      keys: cycle([[9.5, 0.6], [4.5, 0], [-2, 0], [-9.5, 0.8], [-13, 5], [-8, 8], [2, 7], [11, 3.5]], [0.5, -0.5, 1.2, 3], { sway: -1.5, lean: 0.6 },
        [{ squash: 1, crown: 0.02 }, { squash: 0.94, crown: -0.05 }, { squash: 1, crown: -0.08 }, { squash: 1.05, crown: -0.03 }]) },
    skid: { name: 'Dönüş kayması', note: '5 kare, ters yöne fren', strip: 'Run', loop: false, fps: 20, frames: 5, speed: -4, cloth: { len: 10.5, full: 10.5, lag: 0.4, bone: 9 }, keys: {
      0: { hx: 31, hy: 47, nx: 21, fx: 28, fy: 55.5, lean: 1, sway: -6, squash: 0.95, crown: 0.14 }, 1: { hx: 32.5, hy: 48.5, nx: 17.5, fx: 25, lean: 3, sway: -8, squash: 0.9, crown: 0.2 }, 2: { hx: 33, hy: 48.5, nx: 18, fx: 26, lean: 3.5, sway: -6, squash: 0.91, crown: 0.12 },
      3: { hx: 33, hy: 46.5, nx: 24, fx: 34, fy: 53, lean: 2.5, sway: -3, squash: 1, crown: -0.04 }, 4: { hx: 32.5, hy: 45, nx: 25, ny: 55.5, fx: 39, fy: 54, lean: 1.5, sway: 1, squash: 1.05, crown: -0.1 } } },
    walk: { name: 'Yürüyüş', note: '8 kare, sakin adım', strip: 'Run', loop: true, fps: 9, frames: 8, speed: 2.9, cloth: { len: 12.2, full: 11, lag: 0.4, bone: 6.6 },
      keys: cycle([[5.5, 0.3], [3, 0], [0, 0], [-3, 0], [-6, 0.6], [-4, 2.6], [0.5, 2.6], [4.5, 1.6]], [0, -0.6, 1, 2]) },
    idle: { name: 'Durma', note: '5 kare, nefes', strip: 'Idle', loop: true, fps: 8, frames: 5, speed: 0, cloth: { len: 13, full: 13, lag: 0.3 },
      keys: { 0: {}, 2: { hy: 47 } } },
    look: { name: 'Bekleme: bakınma', note: '14 kare, öne, arkaya bakar', strip: 'Idle', loop: false, fps: 8, frames: 14, speed: 0, cloth: { len: 13, full: 12.5, lag: 0.4 }, keys: {
      0: {}, 1: { hy: 46.5, squash: 0.97, lid: 0.5 }, 2: { hx: 33, hy: 45.5, lean: 2, squash: 1.03, look: 2, gaze: -1.5, sway: -1, crown: -0.06 }, 3: { hx: 33, hy: 45.5, lean: 2.5, squash: 1.04, look: 2.5, gaze: -1.5, crown: 0.02 }, 5: { hx: 33, hy: 45.7, lean: 2.5, squash: 1.03, look: 2.5, gaze: -1 },
      6: { hy: 47, squash: 0.95, lid: 0.7, look: 0, sway: 1 }, 7: { hx: 31, hy: 45.5, lean: -2.5, squash: 1.03, look: -3, gaze: -0.5, sway: 2, crown: 0.1 }, 8: { hx: 31, hy: 45.5, lean: -3, squash: 1.04, look: -3, crown: 0.02 }, 10: { hx: 31, hy: 45.7, lean: -3, squash: 1.03, look: -3, gaze: 1 }, 11: { hy: 46.8, squash: 0.96, lid: 0.7, sway: -1 }, 12: { hy: 45.7, squash: 1.02 }, 13: {} } },
    hat: { name: 'Bekleme: taç düzeltme', note: '14 kare, silkeler, oturtur', strip: 'Idle', loop: false, fps: 10, frames: 14, speed: 0, cloth: { len: 13, full: 12.5, lag: 0.4 }, keys: {
      0: {}, 1: { crown: -0.12, hat: -0.5, gaze: -1.5, look: 1 }, 2: { hy: 46.3, crown: -0.26, hat: -1.5, gaze: -2.5, look: 1.5, squash: 0.98 }, 3: { hy: 46.3, crown: -0.3, hat: -2, gaze: -2.5, look: 1.5, squash: 0.98 },
      4: { lean: -2.5, crown: -0.1, hat: -1.5, sway: 2.5, lid: 0.8 }, 5: { lean: 2.5, crown: -0.34, hat: -1.5, sway: -2.5, lid: 0.8 }, 6: { hy: 49, nx: 29, fx: 35.5, squash: 0.86, crown: -0.2, hat: -1, lid: 0.6 },
      7: { hy: 44.8, squash: 1.1, crown: -0.08, hat: 3, gaze: -2.5 }, 8: { hy: 46.5, squash: 1, crown: 0.06, hat: 5.5, gaze: -3 }, 9: { hy: 47, squash: 0.96, crown: 0.04, hat: 4, gaze: -2.5 }, 10: { hy: 48, squash: 0.9, hat: -0.5, lid: 0.9 }, 11: { hy: 45.3, squash: 1.05, lid: 0.3 }, 12: { hy: 46.3, squash: 0.98 }, 13: {} } },
    yawn: { name: 'Bekleme: esneme', note: '14 kare, uzar, çöker', strip: 'Idle', loop: false, fps: 8, frames: 14, speed: 0, cloth: { len: 13, full: 12, lag: 0.4, bone: 7 }, keys: {
      0: {}, 1: { hy: 46.8, squash: 0.96, lid: 0.4 }, 2: { hy: 47.5, squash: 0.92, lid: 0.6, lean: 0.5 }, 3: { hy: 45, squash: 1.05, lid: 0.8, lean: -1, crown: 0.06 }, 4: { hy: 44.3, ny: 55.8, fy: 55.8, squash: 1.1, lid: 1, lean: -2, crown: 0.14, sway: 1 }, 5: { hy: 44, ny: 55.5, fy: 55.5, squash: 1.12, lid: 1, lean: -2.5, crown: 0.16, sway: 1 }, 7: { hy: 44.2, ny: 55.6, fy: 55.6, squash: 1.12, lid: 1, lean: -2, crown: 0.14, sway: 1 },
      8: { hy: 47, squash: 0.96, lid: 0.8, lean: 0.5, crown: -0.04 }, 9: { hy: 48.5, nx: 29.5, fx: 34.5, squash: 0.89, lid: 0.6, lean: 1 }, 10: { hy: 48, nx: 29.5, fx: 34.5, squash: 0.91, lid: 0.7, lean: 0.8 }, 11: { hy: 46.8, squash: 0.97, lid: 0.3 }, 12: { hy: 45.7, squash: 1.02 }, 13: {} } },
    push: { name: 'Duvarı itme', note: '8 kare, ayağı kayar', strip: 'Run', scene: 'push', loop: true, fps: 9, frames: 8, speed: 0, cloth: { len: 11, full: 10.5, lag: 0.4, bone: 9 }, keys: {
      0: { hx: 29.5, hy: 47.5, nx: 27, fx: 17, lean: 3, sway: -3, squash: 0.95, crown: 0.02, lid: 0.35, look: 1 }, 1: { hx: 29.8, hy: 46.8, nx: 24.5, fx: 18.5, fy: 53.5, lean: 3, sway: -3.5, squash: 0.98, lid: 0.35, look: 1 }, 2: { hx: 30, hy: 46.3, nx: 21.5, fx: 24, fy: 52.5, lean: 3, sway: -4, squash: 1.01, crown: -0.04, lid: 0.45, look: 1 }, 3: { hx: 29.8, hy: 47, nx: 19, fx: 28, fy: 55, lean: 3, sway: -3, squash: 0.98, lid: 0.5, look: 1 },
      4: { hx: 29.5, hy: 47.5, nx: 17, fx: 27, lean: 3, sway: -3, squash: 0.95, crown: 0.02, lid: 0.35, look: 1 }, 5: { hx: 29.8, hy: 46.8, nx: 18.5, ny: 53.5, fx: 24.5, lean: 3, sway: -3.5, squash: 0.98, lid: 0.35, look: 1 }, 6: { hx: 30, hy: 46.3, nx: 24, ny: 52.5, fx: 21.5, lean: 3, sway: -4, squash: 1.01, crown: -0.04, lid: 0.45, look: 1 }, 7: { hx: 29.8, hy: 47, nx: 28, ny: 55, fx: 19, lean: 3, sway: -3, squash: 0.98, lid: 0.5, look: 1 } } },
    jump: { name: 'Zıplama', note: '5 kare, çömel ve fırla', strip: 'Jump', loop: false, fps: 9, frames: 5, speed: 0, cloth: { len: 12, full: 11, lag: 0.5, bone: 6.6 },
      keys: { 0: { hy: 49, nx: 28, fx: 36, squash: 0.88 }, 1: { hy: 43.5, nx: 28, ny: 55.5, fx: 34, fy: 55, squash: 1.1 }, 2: { hy: 43, nx: 26, ny: 53, fx: 38, fy: 50.5, squash: 1.06 }, 4: { hy: 44, nx: 27, ny: 52, fx: 38.5, fy: 50 } } },
    hop: { name: 'Yerinde zıplama', note: '10 kare, dik zıpla ve in', strip: 'Jump', loop: true, fps: 11, frames: 10, speed: 0, cloth: { len: 12.5, full: 12, lag: 0.4, bone: 6.6 }, keys: {
      0: {}, 1: { hy: 50.5, nx: 27.5, fx: 36.5, squash: 0.85, lift: 0.5 }, 2: { hy: 43.5, nx: 30, fx: 34, squash: 1.1 }, 3: { hy: 42.5, nx: 30, ny: 54.5, fx: 34, fy: 53.5, squash: 1.07 },
      4: { hy: 42, nx: 29, ny: 51.5, fx: 34.5, fy: 50.5, squash: 1.01 }, 5: { hy: 42, nx: 28.5, ny: 50, fx: 35, fy: 49, squash: 0.96, lift: 1.5 }, 6: { hy: 42.5, nx: 29, ny: 52.5, fx: 35, fy: 51.5, squash: 1, lift: 3.5 },
      7: { hy: 43.5, nx: 29.5, ny: 55.5, fx: 34.5, fy: 55, squash: 1.05, lift: 3.5 }, 8: { hy: 51, nx: 26.5, fx: 37.5, squash: 0.82, lift: 0.5 }, 9: { hy: 45, nx: 29.5, fx: 34.5, squash: 1.04 } } },
    chain: { name: 'Seri zıplama', note: '4 kare, değer değmez fırlar', strip: 'Jump', loop: false, fps: 14, frames: 4, speed: 0, cloth: CHAIN_CLOTH, keys: CHAIN },
    chainB: { name: 'Seri zıplama, öbür ayak', note: '4 kare, bacaklar değişik', strip: 'Jump', loop: false, fps: 14, frames: 4, speed: 0, cloth: CHAIN_CLOTH, keys: swapLegs(CHAIN) },
    fall: { name: 'Düşme', note: '4 kare, etek havalanır', strip: 'Jump', loop: true, fps: 9, frames: 4, speed: 0, cloth: { len: 12, full: 13.5, lag: 0.5 },
      keys: { 0: { hy: 43, nx: 27.5, ny: 53, fx: 37.5, fy: 51.5, lift: 3, squash: 1.04, crown: 0.04 }, 2: { hy: 43, nx: 26.5, ny: 51.5, fx: 38.5, fy: 53, lift: 4.5, sway: 1, squash: 1.04, crown: -0.04 } } },
    land: { name: 'İniş', note: '5 kare, yaylanma', strip: 'Jump', loop: false, fps: 11, frames: 5, speed: 0, cloth: { len: 12.5, full: 13, lag: 0.4 },
      keys: { 0: { hy: 44.5, nx: 28, ny: 56, fx: 36.5, fy: 55.5, lift: 3 }, 1: { hy: 50, nx: 26, fx: 38.5, squash: 0.85 }, 2: { hy: 49, nx: 26.5, fx: 38, squash: 0.93 }, 3: { hy: 45.5, nx: 29, fx: 35, squash: 1.04 }, 4: {} } },
    dash: { name: 'Dash', note: '4 kare, bacaklar geride', strip: 'Dash', loop: false, fps: 14, frames: 4, speed: 0, cloth: { len: 12, full: 7.5, lag: 0.3 },
      keys: { 0: { hy: 47.5, nx: 26, fx: 37, lean: 1, sway: -2 }, 1: { hy: 46.5, nx: 21, ny: 53, fx: 25, fy: 55, lean: 3, sway: -9, crown: -0.18, squash: 0.94 }, 2: { hy: 46.5, nx: 20.5, ny: 51.5, fx: 24, fy: 54, lean: 3, sway: -10, crown: -0.2, squash: 0.94 }, 3: { hy: 46, nx: 27, fx: 38, sway: -3 } } },
    // Dash 8 yön: sola gidenler aynalanır, bu yüzden 5 çizim yeter. Hepsi 'dash' ile aynı düzende: 0 hazırlık, 1-2 sürüş, 3 çıkış. Dönme (rot) yok: oyunda gözler ayrı parça.
    dashUF: { name: 'Dash, yukarı çapraz', note: '4 kare, bacaklar geri aşağıda', strip: 'Dash', scene: 'air', loop: false, fps: 14, frames: 4, speed: 0, cloth: { len: 10.5, full: 7, lag: 0.3, bone: 7.2 }, keys: {
      0: { hx: 31, hy: 48.5, nx: 27, fx: 36, lean: 0.5, sway: -1, squash: 0.92, crown: 0.06, gaze: -1 }, 1: { hx: 34.5, hy: 43, nx: 22.5, ny: 51.5, fx: 27, fy: 54.5, lean: 3, sway: -8, squash: 1.05, crown: -0.14, look: 1, gaze: -2 },
      2: { hx: 34.5, hy: 43, nx: 21.5, ny: 50.5, fx: 26, fy: 54, lean: 3, sway: -9, squash: 1.04, crown: -0.16, look: 1, gaze: -2 }, 3: { hx: 32.5, hy: 44, nx: 27, ny: 53.5, fx: 36, fy: 52, lean: 1, sway: -3, crown: -0.04 } } },
    dashU: { name: 'Dash, yukarı', note: '4 kare, dik ve ince uzar', strip: 'Dash', scene: 'air', loop: false, fps: 14, frames: 4, speed: 0, cloth: { len: 10.5, full: 7, lag: 0.3, bone: 7 }, keys: {
      0: { hy: 50, nx: 27.5, fx: 36.5, squash: 0.86, lift: 0.5, gaze: -1.5 }, 1: { hy: 42.5, nx: 30.5, ny: 56.5, fx: 33, fy: 55, squash: 1.06, gaze: -2.5 },
      2: { hy: 42.5, nx: 31, ny: 56, fx: 32.5, fy: 54, squash: 1.06, gaze: -2.5 }, 3: { hy: 43.5, nx: 28, ny: 53, fx: 37, fy: 51, squash: 1.02 } } },
    dashDF: { name: 'Dash, aşağı çapraz', note: '4 kare, ayaklar önde tekme', strip: 'Dash', scene: 'air', loop: false, fps: 14, frames: 4, speed: 0, cloth: { len: 11, full: 8, lag: 0.3, bone: 7.4 }, keys: {
      0: { hx: 31, hy: 43.5, nx: 29, ny: 51, fx: 36, fy: 50, lean: -0.5, lift: 1, squash: 0.95 }, 1: { hx: 30.5, hy: 45, nx: 41.5, ny: 54.5, fx: 35.5, fy: 55, lean: -1, sway: -5, lift: 4.5, squash: 1.04, crown: -0.14, hat: 1, look: 1, gaze: 2 },
      2: { hx: 30.5, hy: 45, nx: 42, ny: 54.5, fx: 36, fy: 55.5, lean: -1, sway: -6, lift: 5, squash: 1.04, crown: -0.18, hat: 1.5, look: 1, gaze: 2 }, 3: { hx: 31.5, hy: 45, nx: 30, ny: 55, fx: 37, fy: 53, sway: -2, lift: 2, crown: -0.04 } } },
    dashD: { name: 'Dash, aşağı', note: '4 kare, etek yukarı, ayaklar altta', strip: 'Dash', scene: 'air', loop: false, fps: 14, frames: 4, speed: 0, cloth: { len: 11, full: 10, lag: 0.3, bone: 6.8 }, keys: {
      0: { hy: 43.5, nx: 28.5, ny: 50.5, fx: 35.5, fy: 49.5, squash: 0.93, lift: 1 }, 1: { hy: 44, nx: 31, ny: 56.5, fx: 33.5, fy: 55, squash: 1.06, lift: 5.5, hat: 1.5, gaze: 2.5 },
      2: { hy: 44, nx: 31, ny: 56.5, fx: 33.5, fy: 55.5, squash: 1.06, lift: 6.5, hat: 2, gaze: 2.5 }, 3: { hy: 44.5, nx: 28.5, ny: 55, fx: 36, fy: 54, lift: 3 } } },
    crouch: { name: 'Çömelme', note: '8 kare, çömel, bekle, kalk', strip: 'Idle', loop: false, fps: 11, frames: 8, speed: 0, cloth: { len: 13, full: 12.5, lag: 0.3 },
      keys: { 0: {}, 1: { hy: 48.5, nx: 28.5, fx: 35.5, squash: 0.95 }, 2: { hy: 51.5, nx: 24, fx: 40, squash: 0.8, lift: 1 }, 3: { hy: 50, nx: 25, fx: 39.5, squash: 0.87, lift: 1 }, 4: { hy: 50.6, nx: 25, fx: 39.5, squash: 0.85, lift: 1 }, 5: { hy: 49, nx: 28, fx: 36, squash: 0.95 }, 6: { hy: 44.5, nx: 30, fx: 34, squash: 1.08 }, 7: {} } },
    climb: { name: 'Tırmanma', note: '8 kare, duvar sağda', strip: 'Idle', scene: 'wall', loop: true, fps: 10, frames: 8, speed: 2.2, cloth: { len: 11, full: 9, lag: 0.35, bone: 9.2 }, keys: climbKeys() },
    tired: { name: 'Duvarda yorulma', note: '8 kare, titrer, ayağı kayar', strip: 'Idle', scene: 'wall', loop: true, fps: 12, frames: 8, speed: 0, cloth: { len: 11, full: 9, lag: 0.35, bone: 9.2 }, keys: {
      0: { hx: 29, hy: 45.5, nx: 43.5, ny: 55, fx: 43.5, fy: 48, wall: 1, lean: -0.5, sway: -1.5, crown: 0.06 }, 1: { hx: 29.8, hy: 45.8, nx: 43.5, ny: 55, fx: 43.5, fy: 48, wall: 1, lean: 0.3, sway: -1, crown: 0.0 },
      2: { hx: 28.8, hy: 46, nx: 43.5, ny: 55, fx: 43.5, fy: 48.3, wall: 1, lean: -0.8, sway: -2, crown: 0.08, squash: 0.98 }, 3: { hx: 29.6, hy: 46.4, nx: 43.5, ny: 55, fx: 43.5, fy: 50, wall: 1, lean: 0.2, sway: -1, crown: 0.02, squash: 0.97 },
      4: { hx: 28, hy: 47.8, nx: 43.3, ny: 55.8, fx: 42, fy: 55, wall: 1, lean: -1.8, sway: 1.5, crown: 0.16, squash: 0.94 }, 5: { hx: 28, hy: 48.2, nx: 43.3, ny: 55.8, fx: 39.5, fy: 55.5, wall: 1, lean: -2, sway: 2, crown: 0.18, squash: 0.93 },
      6: { hx: 29, hy: 47, nx: 43.5, ny: 55.3, fx: 41, fy: 50, wall: 1, lean: -0.8, sway: -1, crown: 0.06, squash: 0.97 }, 7: { hx: 29.8, hy: 45.6, nx: 43.5, ny: 55, fx: 43.5, fy: 47.5, wall: 1, lean: 0.4, sway: -2, crown: -0.03, squash: 1.02 } } },
    slide: { name: 'Duvardan kayma', note: '4 kare, etek havalanır', strip: 'Jump', scene: 'wall', loop: true, fps: 10, frames: 4, speed: -3, cloth: { len: 10.5, full: 11, lag: 0.35, bone: 9 }, keys: {
      0: { hx: 30, hy: 44, nx: 43.5, ny: 54.5, fx: 43.5, fy: 49, wall: 1, lean: -0.6, sway: -4, lift: 3.5, crown: 0.05, squash: 1.02 }, 1: { hx: 30, hy: 44.4, nx: 43.5, ny: 54.1, fx: 43.5, fy: 48.6, wall: 1, lean: -0.8, sway: -5, lift: 4.5, crown: 0.08, squash: 1.01 },
      2: { hx: 30, hy: 44.6, nx: 43.5, ny: 54.4, fx: 43.5, fy: 48.9, wall: 1, lean: -0.6, sway: -4.5, lift: 3.8, crown: 0.06, squash: 1 }, 3: { hx: 30, hy: 44.2, nx: 43.5, ny: 54.8, fx: 43.5, fy: 49.3, wall: 1, lean: -0.4, sway: -3.5, lift: 3, crown: 0.03, squash: 1.01 } } },
    swingF: { name: 'Sallanma, öne', note: '7 kare, geriden öne', strip: 'Jump', scene: 'air', loop: false, fps: 10, frames: 7, speed: 0, cloth: SWING, keys: {
      0: BACK, 1: { hy: 44.5, nx: 24, ny: 53, fx: 27.5, fy: 54, lean: 1, sway: -5, crown: -0.1 }, 2: { hy: 45.5, nx: 24.5, ny: 55.5, fx: 28.5, fy: 56.5, lean: 1.5, sway: -7, crown: -0.18, squash: 1.04 },
      3: { hy: 46, nx: 29, ny: 57, fx: 33, fy: 57, lean: 1, sway: -5, crown: -0.18, squash: 1.06 }, 4: { hy: 45, nx: 37, ny: 55, fx: 40.5, fy: 53.5, lean: 0, sway: -1, crown: -0.08, squash: 1.02 }, 5: { hy: 44, nx: 41, ny: 51.5, fx: 44, fy: 49.5, lean: -1, sway: 5, crown: 0.06 }, 6: FRONT } },
    swingB: { name: 'Sallanma, geri', note: '7 kare, önden geriye', strip: 'Jump', scene: 'air', loop: false, fps: 10, frames: 7, speed: 0, cloth: SWING, keys: {
      0: FRONT, 1: { hy: 44.5, nx: 39.5, ny: 53, fx: 42, fy: 51.5, lean: -1, sway: 5, crown: 0.1 }, 2: { hy: 45.5, nx: 36.5, ny: 55.5, fx: 40, fy: 55, lean: -1.5, sway: 7, crown: 0.18, squash: 1.04 },
      3: { hy: 46, nx: 32, ny: 57, fx: 36, fy: 57, lean: -1, sway: 5, crown: 0.18, squash: 1.06 }, 4: { hy: 45, nx: 26, ny: 55.5, fx: 30, fy: 56, lean: 0, sway: 1, crown: 0.08, squash: 1.02 }, 5: { hy: 44, nx: 22.5, ny: 52, fx: 26, fy: 53.5, lean: 0.8, sway: -5, crown: -0.06 }, 6: BACK } },
    sling: { name: 'Sapan', note: '9 kare, geril, fırla, süzül', strip: 'Dash', scene: 'air', loop: false, fps: 14, frames: 9, speed: 0, cloth: { len: 12, full: 9, lag: 0.4, bone: 6.8 }, keys: {
      0: { hy: 45, nx: 30, ny: 56, fx: 35, fy: 55 }, 1: { hx: 29.5, hy: 46, nx: 32, ny: 54.5, fx: 37.5, fy: 53, lean: -1.5, sway: 4, squash: 0.94, crown: 0.08 }, 2: { hx: 27, hy: 47, nx: 33, ny: 53, fx: 38, fy: 51, lean: -2.5, sway: 7, squash: 0.86, crown: 0.16 },
      3: { hx: 33.5, hy: 45, nx: 24, ny: 54, fx: 28, fy: 55.5, lean: 2.5, sway: -7, squash: 0.95, crown: -0.16 }, 4: { hx: 35, hy: 44.5, nx: 21.5, ny: 50, fx: 23.5, fy: 53, lean: 4, sway: -13, squash: 0.9, crown: -0.26 }, 5: { hx: 35, hy: 44.5, nx: 21.5, ny: 52, fx: 23, fy: 49.5, lean: 4, sway: -11, squash: 0.92, crown: -0.22 },
      6: { hx: 35, hy: 44.5, nx: 21.5, ny: 50, fx: 23.5, fy: 53, lean: 3.5, sway: -13, squash: 0.92, crown: -0.25 }, 7: { hx: 33.5, hy: 44, nx: 26, ny: 54.5, fx: 30, fy: 54, lean: 1.5, sway: -4, squash: 1.02, crown: -0.08 }, 8: { hx: 32, hy: 44, nx: 29, ny: 54.5, fx: 36, fy: 52.5, sway: 3, squash: 1.02, crown: 0.06 } } },
    edge: { name: 'Uçurum kenarı', note: '8 kare, dengede sallanır', strip: 'Idle', scene: 'ledge', loop: true, fps: 9, frames: 8, speed: 0, cloth: { len: 10.8, full: 9.5, lag: 0.4, bone: 8 }, keys: {
      0: { hx: 32, nx: 29.5, fx: 38.5, lean: 0.5 }, 1: { hx: 33.5, hy: 45.5, nx: 29.5, fx: 43.5, fy: 55, lean: 2, sway: -3, crown: -0.08 }, 2: { hx: 35, hy: 45, nx: 29.5, fx: 47.5, fy: 51.5, lean: 3.5, sway: -5, squash: 1.04, crown: -0.14 }, 3: { hx: 34, hy: 45, nx: 29.5, fx: 46.5, fy: 54.5, lean: 1.5, sway: -1, squash: 1.02, crown: 0.02 },
      4: { hx: 31, hy: 45.5, nx: 29.5, fx: 43.5, fy: 52, lean: -1.5, sway: 3, crown: 0.12 }, 5: { hx: 29, hy: 46.5, nx: 29.5, fx: 42, fy: 50.5, lean: -3, sway: 5, squash: 0.95, crown: 0.14 }, 6: { hx: 30, hy: 47, nx: 29.5, fx: 41, fy: 54, lean: -1.5, sway: 2, squash: 0.95, crown: 0.02 }, 7: { hx: 31.3, hy: 46.5, nx: 29.5, fx: 38.5, squash: 0.97, crown: -0.03 } } },
    flip: { name: 'Yerçekimi dönüşü', note: '8 kare, 180° takla', strip: 'Jump', scene: 'flip', noEyes: true, loop: false, fps: 14, frames: 8, speed: 0, cloth: { len: 12, full: 11, lag: 0.45, bone: 6.6 }, keys: {
      0: { hy: 45, nx: 29, ny: 56, fx: 35, fy: 55.5, lift: 1 }, 1: { hy: 46, nx: 28, ny: 54, fx: 36, fy: 53, lift: 4, squash: 0.94, rot: 12, crown: 0.04 }, 2: { hy: 45.5, nx: 28, ny: 52, fx: 36.5, fy: 51, lift: 4, squash: 0.9, rot: 50, crown: 0.1 },
      3: { hy: 45, nx: 28.5, ny: 51.5, fx: 37, fy: 50.5, lift: 3, squash: 0.9, rot: 95, crown: 0.14 }, 4: { hy: 44.5, nx: 28.5, ny: 53, fx: 36.5, fy: 52, lift: 1.5, squash: 0.96, rot: 140, crown: 0.12 }, 5: { hy: 44, nx: 28.5, ny: 55.5, fx: 35.5, fy: 55, squash: 1.05, rot: 172, crown: 0.05 },
      6: { hy: 44.5, nx: 29, fx: 35, rot: 186, squash: 1.04, crown: -0.06 }, 7: { hy: 46, nx: 29, fx: 35, rot: 180 } } },
  };
})(globalThis);
