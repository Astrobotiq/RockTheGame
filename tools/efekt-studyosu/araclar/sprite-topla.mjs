// Barda karelerini, ellerini ve göz konumlarını oyundan alıp js/sprites.js üretir. Çalıştır: node tools/efekt-studyosu/araclar/sprite-topla.mjs
import { readFileSync, writeFileSync } from 'node:fs';
const root = new URL('../../../', import.meta.url), at = (p) => new URL(p, root);
const png = (p) => 'data:image/png;base64,' + readFileSync(at('Assets/Sprites/' + p)).toString('base64');
const names = ['kosu', 'dash', 'sapan', 'dusme', 'ziplama', 'inis', 'durma', 'sallanma-one', 'sallanma-geri', 'duvardan-kayma', 'donus-kaymasi'];
const eyes = JSON.parse(readFileSync(at('tools/poz-studyosu/goz-verisi.json'), 'utf8')).strips;
const strips = {};
for (const n of names) { const e = eyes.find((s) => s.name === n); strips[n] = { n: e.frames, ex: e.eyeX, ey: e.eyeY, look: e.look, lid: e.lid, src: png(`Candy/PozStudyosu/barda-${n}.png`) }; }
const parts = { eb: png('Candy/Eye-BG.png'), ey: png('Candy/Eye-Default.png'), acik: png('Arm/El_Acik_Dis.png'), yumruk: png('Arm/El_Yumruk_Dis.png'), kirik: png('Platform/Platform_Breakable.png') };
writeFileSync(at('tools/efekt-studyosu/js/sprites.js'), '// Üretildi: araclar/sprite-topla.mjs\nglobalThis.SPRITES=' + JSON.stringify({ strips, parts }) + ';\n');
for (const n in strips) console.log(n, strips[n].n, 'göz', strips[n].ex.join(','), '|', strips[n].ey.join(','), 'bak', strips[n].look.join(','));
