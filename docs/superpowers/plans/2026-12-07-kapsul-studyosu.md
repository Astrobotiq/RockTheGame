# Kapsül Stüdyosu Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Steam kapsüllerini kurmak için tarayıcı editörü: node/Bauhaus kütüphanesi, iskeletle pozlanan çizim tarzı şeker kahraman, Steam boyutlarında PNG dışa aktarım.

**Architecture:** Derlemesiz ES modülleri + SVG. Saf mantık (geometri, rig kinematiği, sahne modeli, serileştirme) DOM'suz modüllerde ve `node --test` ile test edilir; çizim modülleri bu modelden SVG string/elemanı üretir; editör yalnızca model değiştirir ve yeniden çizer. Kaynak repoda `tools/capsule-studio/`, `publish_files` ile artifact olarak yayımlanır.

**Tech Stack:** Vanilla JS (ES2022 modülleri), SVG, Canvas (yalnız PNG dışa aktarım), Node 22 `node:test`.

**Spec:** `docs/superpowers/specs/2026-12-07-kapsul-studyosu-design.md`

## Global Constraints

- Pixel art görünüm yok: `image-rendering: pixelated` yok, raster sprite büyütme yok, tüm karakter ve node'lar vektör.
- El ile node arasında ip/çizgi çizilmez.
- Palet: kâğıt `#F1E6C7`, mürekkep `#140C1C`/`#1d1a24`, kırmızı `#FC1E00`, sarı `#FCAE04`, mavi `#597DCE`, mor `#97338A`, kol `#FF6736`, sticker kremi `#fff8e6`, spiral çizgisi `#2343c8`.
- Boyutlar: Header 920×430, Main 1232×706, Small 462×174, Library 600×900, Vertical 748×896; önizleme 184×69 ve 120×45.
- Dış bağımlılık yok (CDN dahil), tek font istisnası Google Fonts.
- Arayüz metinleri Türkçe.

## Review Focus

1. Tuval boyutu değişince sahne nesneleri kaybolmamalı: nesneler oransal (0–1) koordinatta tutulur → Task 2 testi `resize keeps relative positions`.
2. El node'a kilitliyken node silinirse el serbest kalmalı, çökme olmamalı → Task 2 testi `deleting node unpins hands`.
3. Bozuk ya da eski sürüm JSON yüklenince uygulama açılmalı, varsayılana dönmeli → Task 2 testi `load rejects bad json`.
4. Kol omuz–el mesafesi sıfıra yakın olunca tüp NaN üretmemeli → Task 1 testi `armPath degenerate`.
5. Ezilme/uzama aşırı değerde (0 ya da negatif) gövde ters dönmemeli; 0.4–2.5 aralığına kırpılır → Task 1 testi `squash clamps`.

---

### Task 1: Geometri ve rig kinematiği

**Files:**
- Create: `tools/capsule-studio/js/geom.js`, `tools/capsule-studio/js/rig.js`
- Test: `tools/capsule-studio/tests/rig.test.mjs`

**Interfaces:**
- Produces:
  - `geom.js`: `rot(p,deg)`, `add(a,b)`, `lerp(a,b,t)`, `catmull(points) -> string` (SVG path d, kapalı değil), `armPath(shoulder, elbow, hand) -> {d:string, endAngle:number}` (dirsekten geçen kübik bezier; endAngle el ucundaki teğet, derece).
  - `rig.js`: `defaultPose(name:'dualSwing'|'release'|'poster') -> Pose`, `solve(pose) -> Solved`.
  - `Pose = {x,y,rot,scale,squash, crown:{rot,scale,pts:[[x,y]...]}, cape:{joints:[deg,deg,deg,deg], pts:[[x,y]...]}, wrapFront:{rot}, wrapBack:{rot}, arms:{L:Arm,R:Arm}, face:{look:[x,y], brow:deg, mouth:'grin'|'manic'|'oh'|'set', blush:bool}, colors:{body,crown,cape,arm}, outline:number}`; `Arm = {elbow:[x,y], hand:[x,y], front:bool, glove:'open'|'fist'|'palm'|'wall', gloveRot:number|null, pinnedTo:string|null, width:number}` (elbow/hand dünya koordinatı).
  - `Solved = {bodyMatrix, shoulders:{L:[x,y],R:[x,y]}, capeChain:[[x,y]x5], arms:{L:{d,endAngle},R:{d,endAngle}}}`.

- [ ] **Step 1: Testleri yaz**: `shoulders rotate with body` (rot 90 → sol omuz gövde merkezinin üstüne gelir, ±0.01), `cape chain length constant` (eklem açıları değişse de ardışık noktalar arası mesafe sabit), `armPath passes near elbow` (t≈0.5 noktası dirseğe 2 px içinde), `armPath degenerate` (shoulder==hand==elbow → d içinde `NaN` yok), `squash clamps` (squash 0 ve -1 → 0.4; 9 → 2.5), `defaultPose dualSwing hands differ` (L.hand ≠ R.hand).
- [ ] **Step 2:** `node --test tools/capsule-studio/tests/` → FAIL (modül yok).
- [ ] **Step 3:** `geom.js` ve `rig.js` yaz. Omuzlar gövde elipsinin (rx 95, ry 86, A.svg ölçüleri) ±40° üst kenarında; ambalaj uçları ±90/124 x'te; pelerin segment boyu 34. `dualSwing` A.svg pozunu kopyalar.
- [ ] **Step 4:** Testler PASS.
- [ ] **Step 5:** Commit `feat(capsule-studio): rig geometrisi ve kinematik`.

### Task 2: Sahne modeli, geri al, serileştirme

**Files:**
- Create: `tools/capsule-studio/js/scene.js`
- Test: `tools/capsule-studio/tests/scene.test.mjs`

**Interfaces:**
- Consumes: `defaultPose`, `Pose` (Task 1).
- Produces: `createScene(sizeKey) -> Scene`; `Scene = {v:1, size:'header'|..., bg:{color,paper:bool,crt:bool,wobble:number}, layers:Layer[], selected:string|null}`; `Layer = {id, kind:'hero'|'node'|'shape'|'doodle'|'logo'|'text', type, x,y (0–1), w,h (0–1, tuval yüksekliğine göre), rot, fill, stroke, hidden, locked, pose?, src?, text?}`; `SIZES` sabiti; `addLayer(scene, partial) -> id`, `removeLayer(scene,id)`, `moveLayer(scene,id,delta)`, `duplicate(scene,id) -> id`, `pinHand(scene, heroId, side, nodeId)`, `nodeCenterPx(scene,id) -> [x,y]`, `toJSON(scene) -> string`, `fromJSON(str) -> Scene|null`, `history(scene) -> {push(), undo(), redo()}` (snapshot tabanlı, en fazla 80).

- [ ] **Step 1: Testleri yaz**: `resize keeps relative positions` (size header→library, katman x,y aynı), `deleting node unpins hands` (pinnedTo null olur), `load rejects bad json` (`fromJSON('{')` ve `{v:99}` → null), `undo restores`, `duplicate gets new id`, `moveLayer order`.
- [ ] **Step 2:** FAIL.
- [ ] **Step 3:** `scene.js` yaz. Hero el koordinatları piksel değil 0–1 tutulur; `pinHand` el konumunu node merkezine eşitler ve glove `'fist'` yapar.
- [ ] **Step 4:** PASS.
- [ ] **Step 5:** Commit `feat(capsule-studio): sahne modeli ve kayıt`.

### Task 3: Karakter çizimi

**Files:**
- Create: `tools/capsule-studio/js/candy-draw.js`
- Test: `tools/capsule-studio/tests/draw.test.mjs`

**Interfaces:**
- Consumes: `solve`, `Pose`, `armPath` (Task 1).
- Produces: `drawHero(pose, {px}) -> string` (bir `<g>` SVG string'i); `drawGlove(kind, mirror) -> string`.

Katman sırası: arka kollar → sticker silüet (mürekkep kalın, sonra krem ince; A.svg'deki `<use>` iki stroke tekniği, kolları da kapsar) → pelerin → arka uç → taç → ön uç → gövde (radial gradient, parlak vurgu) → yüz → ön kollar. Kol: 4 katman stroke (mürekkep 30, krem 24, mürekkep 19, turuncu 13, ölçekli `width`) + açık vurgu çizgisi. Eldivenler A.svg dilinde 4 hâl, `endAngle` (ya da `gloveRot`) ile döner.

- [ ] **Step 1: Testleri yaz**: `no NaN in output`, `fist glove when pinned` (glove 'fist' → çıktıda `data-glove="fist"`), `arm behind body order` (front:false kolun string indeksi gövdeden önce), `no rope` (çıktıda `data-rope` ya da el–node çizgisi yok; kol path sayısı tam 2×4).
- [ ] **Step 2:** FAIL.
- [ ] **Step 3:** `candy-draw.js` yaz.
- [ ] **Step 4:** PASS.
- [ ] **Step 5:** Commit `feat(capsule-studio): çizim tarzı karakter`.

### Task 4: Kütüphane çizimleri

**Files:**
- Create: `tools/capsule-studio/js/library.js`
- Test: `tools/capsule-studio/tests/library.test.mjs`

**Interfaces:**
- Produces: `LIBRARY = [{group:'Oyun'|'Bauhaus'|'Doodle', type, label, defaults:{w,h,fill,stroke}}]`; `drawItem(layer, px) -> string`. Tipler: `hookNode, spiral, spiralReverse, voidSpikes`; `circle, half, quarter, triangle, rect, bar, arc, zigzag, halftone, grid`; `dCircle, dTriangle, dZigzag, dSquare` (doodle'lar `filter="url(#wob)"`).

- [ ] **Step 1: Testler**: her `LIBRARY` tipi için `drawItem` boş olmayan, NaN'sız string döner; `hookNode` 6 halka renk sırası `#ffd23a,#f4462a,#ff8a2a,#9fb83a,#2bb5a6,#fff8e6`.
- [ ] **Step 2:** FAIL. **Step 3:** yaz (spiral B2 nokta+kobalt çizgi, ters spiral A2 kanat). **Step 4:** PASS.
- [ ] **Step 5:** Commit `feat(capsule-studio): node ve Bauhaus kütüphanesi`.

### Task 5: Editör arayüzü ve etkileşim

**Files:**
- Create: `tools/capsule-studio/index.html`, `css/studio.css`, `js/editor.js`, `js/app.js`

**Interfaces:**
- Consumes: Task 1–4'ün tamamı.
- Produces: `render(scene)` ve kullanıcı etkileşimi; `localStorage['capsule-studio-v1']` otomatik kayıt.

Düzen: solda kütüphane (tıkla/sürükle ekle), ortada tuval (boyut sekmeleri, güvenli alan aç/kapa), sağda özellikler + katmanlar, altta 184×69 / 120×45 canlı önizleme. Bauhaus+brütalist sade panel dili, giriş animasyonu ve seçim hareketi (ui-must-be-alive).
Etkileşim: nesne seç/taşı/döndür/ölçekle tutamaçları; hero seçiliyken kemik tutamaçları (gövde merkez + döndürme halkası, uç ve taç, pelerin eklemleri, iki dirsek, iki el, bakış); "Vektör" düğmesiyle taç/pelerin noktaları; el bırakılınca 40 px içindeki node'a `pinHand`; Ctrl+Z / Ctrl+Y, Delete, Ctrl+D; poz kaydet/uygula (adlı liste, 3 hazır).

- [ ] **Step 1:** Yaz.
- [ ] **Step 2: Doğrula** (in-app browser, `tools/capsule-studio` statik sunucu `.claude/launch.json` girdisiyle): konsol hatasız; kolu el tutamacından sürükle → kol esner; eli node'a bırak → yumruk; node'u taşı → el izler; pelerin eklemini çevir; vektör noktası çek; boyut değiştir → yerleşim korunur; sayfayı yenile → sahne geri gelir. Ekran görüntüsü.
- [ ] **Step 3:** Commit `feat(capsule-studio): editör arayüzü`.

### Task 6: Dışa aktarım, efektler, yayın

**Files:**
- Create: `tools/capsule-studio/js/export.js`; Modify: `js/app.js`

**Interfaces:**
- Produces: `exportPNG(scene, scale:1|2) -> Promise<Blob>` (SVG serialize → Image → canvas), JSON indir/yükle, logo PNG/SVG yükleme (data URL), CRT tarama ve wobble filtresi.

- [ ] **Step 1:** Yaz.
- [ ] **Step 2: Doğrula:** 920×430 ve 2x PNG indir, boyutlar doğru, logo dahil; JSON indir → yeniden yükle aynı.
- [ ] **Step 3:** `publish_files` ile artifact "Kapsül Stüdyosu" olarak yayımla, yayındaki sayfada konsol hatası yok.
- [ ] **Step 4:** Commit `feat(capsule-studio): PNG dışa aktarım`.
