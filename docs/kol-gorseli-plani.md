# Tutunan kol: çubuktan lastiğe (KV)

*Tasarım onayı: 2026-12-07 (kullanıcı, mockup'tan katman seçimi). Uygulama: Sonnet oturumu, aşağıdaki KV1–KV9 görevleri.*

> **For agentic workers:** Görevleri sırayla uygula (KV1 → KV9). Adımlar `- [ ]` kutularıyla izlenir. Play Mode'a girmeden/çıkmadan ve kullanıcının sahnesini/prefab'ını kaydetmeden önce kullanıcıya sor (Editor onun canlı oturumu). His kullanıcının kararıdır: tüm sayılar başlangıç tahmini, gamepad testleri KV4 ve KV7.

Mockup: https://claude.ai/artifact/7QWjhN2XG7LVkSPxtgRKmF (tek kol, çift kol, spiral, tam tur sahneleri; solda bugünkü çubuk, sağda katmanlar).

## Sorun ve niyet

Kol bir node'a tutununca `ArmVisual` Bezier'in orta kontrol noktasını tam ortaya çeker (`progress` = 1) ve kol salınım boyunca dimdik bir çubuk olur. 10 birime kadar uzayan, gövdeden 10 kat uzun bir çubuk. Kullanıcı salınım fiziğinden memnun; istenen yalnızca **çizim**.

**Niyet:** Kol yalnızca gergin olması gerektiğinde dümdüz dursun. Gevşediğinde sarksın, hızlı geçişte arkada kalsın, tutunma/bırakma anlarında lastik gibi tepki versin. Yüzeyi de yükü göstersin.

## Seçilen katmanlar (kullanıcı)

| Katman | Grup | Görev |
|---|---|---|
| Gerilim sarkması | Şekil | KV1 |
| Sürüklenme yayı | Şekil | KV2 |
| Kamçı dalgası | Olay | KV3 |
| Yutkunma şişkinliği | Olay | KV3 |
| Halftone yük | Yüzey | KV5 |
| Süpürme izi | Yüzey | KV6 |

**Seçilmeyenler:** hacim koruma (uzayınca incelme), tutunma flaşı, gerilim halkaları, kayan parlama. Bunlar eklenmez; kol genişliği bugünkü `ShoulderWidth` → `HandWidth` konisinde kalır (şişkinlik dışında).

## Değişmezler (her görevde)

- **Fizik değişmez.** Anchor, ip boyu, hızlar, durum geçişleri aynı. Görsel taraf fizikten yalnızca okur.
- **El node'un üstünde kalır.** Her yan kayma iki uçta sıfırdır (`sin(π·s)` zarfı, `s` omuzda 0, elde 1). Eldiven yönü kolun son parçasından gelir.
- **Uzun kolda okunurluk:** yan kayma kol boyuyla sınırlanır ve sert bir tavanı vardır. Bir yay, ipin başka bir yere takıldığı izlenimi vermemeli.
- **Yerçekimi uzayı:** sarkma yönü `player.GravitySign` ile aynalanır (ters yerçekiminde kol yukarı sarkar).
- **Hit-stop ve pause:** efekt zamanlayıcıları `ArmVisual`'ın bugün kullandığı zamanla (`Time.deltaTime`) akar.
- **Kontur:** kol `LeftRope`/`RightRope` + `Outline` + `Hand` `PlayerOutline` biti taşır. Yeni yarı saydam parça (süpürme izi) **taşımaz** (`systems/player-outline.md`, hayaletlerle aynı kural).
- **Ayarlar** `ArmVisualSettingsSO`'da (`Player/Visual/`); gerekirse alt başlık (`[Header("Gerilim")]` vb.). Sabit sayı state'e ya da shader'a gömülmez.
- **Saf mantık** `ArmShapeMath`'e (ya da yanına `ArmTensionMath`) gider ve `ArmShapeMathTests`'e EditMode testi eklenir (CLAUDE.md kural 3).

## Ortak altyapı (KV1'de kurulur)

1. **Örnekleme:** tutunan kol bugün 3 noktalı Bezier. KV1 bunu "düz çizgi üzerinde N nokta + nokta başına dik kayma" yapısına çevirir (N = `settings.Resolution`, bugün 20). Serbest kol (bırakınca geri dönen, havada sarkan, yerde sürünen, duvarda) bugünkü Bezier'le çizilmeye devam eder. Olay dalgaları (KV3) her iki yolda da noktanın normaline eklenir.
2. **Gerilim (0–1):** tek kancada fizikten türetilir, görsel tarafta hesaplanır:
   `T = v⊥² / L + g · dot(gDown, (gövde − anchor) / L)`, `tension01 = clamp(T / (g · TensionReference), 0, 1)`.
   `v⊥` gövde hızının ipe dik bileşeni (`player.Velocity`), `g` tek kancanın yerçekimi (`PlayerStatsSO.SwingGravity`; nereden okunduğuna implementasyonda bak), `gDown` yerçekimi yönü. `TensionReference` başlangıç 2.5.
   - Spiralde motor hızı yüksek tuttuğu için `tension01` hep ~1 kalır, kol neredeyse düz durur. Bu doğru (mockup'ta görüldü).
   - Tam tur node'da tepede gerilim sıfıra yaklaşır, kol sarkar, inişte gerilir.
3. **Çift kancada gevşeklik:** ip boyu `DualSwingingState`'te private (`leftRopeLength`/`rightRopeLength`). `PlayerController`'a salt okunur bir erişim ekle (ör. `float? ArmRopeLength(ActiveArm)`; state girerken yazar, çıkarken temizler). Gevşeklik = `max(0, ipBoyu − mesafe)`, gerilim = `clamp((mesafe − ipBoyu) · DualSpringStiffness / (g · TensionReference), 0, 1)`. Tek kancada da aynı erişim `_ropeLength`'i verebilir (hop bitince), ama tek kanca gerilimi yukarıdaki formülle hesaplanır.

## Görevler

### KV1: Kol örnekleme ve gerilim sarkması `#code`

- [ ] `ArmVisual.LateUpdate`: tutunan kol için düz çizgi + dik kayma örneklemesi; serbest kol Bezier'de kalır. Uzanma (0,1 sn) sırasında kayma `progress` ile söner, yani bugünkü "gerilince düzleşsin" davranışı korunur.
- [ ] Saf fonksiyonlar: `SwingTension01(...)` (yukarıdaki formül), `SagTarget(tension01, length, gravityAlongNormal)` = `(1 − tension01) · min(SagPerLength · L, SagMax) · gProj`, `gProj = dot(gDown, normal)`.
- [ ] Sarkma miktarı **az sönümlü yayla** hedefe gider (gerilince hafifçe sekip otursun): başlangıç k 180, c 9.
- [ ] Ayarlar: `TensionReference` 2.5, `SagPerLength` 0.13, `SagMax` 0.95, `SagStiffness` 180, `SagDamping` 9.
- [ ] Testler: gerilim (dipte hızlı → ~1, tepede durgun → ~0, ters yerçekimi aynalı), sarkma hedefi (gerilim 1 → 0; dik ip → 0; tavan), zarf uçlarda 0.
- [ ] Derleme temiz + `ArmShapeMathTests`. `systems/grapple.md` kol paragrafı ve "Son kod doğrulaması" tarihi.

### KV2: Sürüklenme yayı ve çift kancada gevşek kol `#code`

- [ ] Yay hedefi: `clamp(−dot(v, normal) · BowPerSpeed, −BowMax, BowMax) · min(1, BowRefLength / L)`, kendi az sönümlü yayıyla (k 120, c 9). Sarkmayla toplanır.
- [ ] Ayarlar: `BowPerSpeed` 0.05, `BowMax` 0.6, `BowRefLength` 4, `BowStiffness`/`BowDamping` (mevcut `BowStiffness`/`BowDamping` boşta kol yayı için kullanılıyor; karışmasın diye yeni adlar, ör. `DragBowStiffness`).
- [ ] `PlayerController.ArmRopeLength(ActiveArm)` erişimi (`DualSwingingState` yazar). Gevşek kol: sarkma hedefi `sqrt(gevşeklik · L) · SlackSag + (1 − gerilim) · 0.05 · L`. Gevşekten gerilmeye geçişi `ArmVisual` algılar (KV3 bu anı kullanacak; şimdilik bir bool/olay olarak hazır dursun).
- [ ] Ayar: `SlackSag` 0.55.
- [ ] Testler: yay tavanı ve kol boyuyla küçülmesi, gevşeklik hesabı.
- [ ] Derleme temiz. State'e dokunduğu için **PlayMode suite** (CLAUDE.md kural 1, oyuncu kodu). `grapple.md`.

### KV3: Kamçı dalgası ve yutkunma şişkinliği `#code`

- [ ] Olaylar: **tutunma** (`ArmShapeMath.IsNewGrab`, mevcut `_punch.Kick` ile aynı an), **bırakma** (anchor null'a döner), **gevşekten gerilme** (KV2, yalnızca çift kanca). Kol başına küçük bir aktif dalga listesi (en fazla 2–3).
- [ ] Kamçı: noktanın normaline `A · e^(−yaş/τ) · sin(2π·3·(s − p)) · e^(−((s − p)/0.22)²) · sin(π·s)`; `p` tutunma ve gerilmede omuzdan ele (`yaş / süre`), bırakmada elden omuza. A: tutunma 0.38, bırakma 0.3, gerilme 0.26; τ 0.13, süre 0.22, ömür 0.35 sn.
- [ ] Şişkinlik: genişliğe `B · e^(−((s − p)/0.09)²)`; B 0.24, süre 0.16 sn; tutunmada omuzdan ele, bırakmada elden omuza (gerilmede yok). Ana çizgi ve `outlineLine` aynı genişlik eğrisini alır (dış çizgi + `OutlineExtra`). `widthCurve`'ü her kare yeniden kurmak yerine sabit sayıda anahtarı güncelle (GC yok).
- [ ] Ayarlar her sayı için `ArmVisualSettingsSO`'da (`[Header("Olaylar")]`).
- [ ] Testler: dalga ve şişkinlik profilinin uçlarda sıfır olması, yön (omuz→el / el→omuz), ömür bitince 0.
- [ ] Derleme temiz + ilgili testler. `grapple.md`.

### KV4: Şekil ve olay katmanları gamepad testi `#test`

- [ ] Tek kanca (kısa/uzun ip), çift kanca (gevşek kol), slingshot, spiral, ters dönen spiral, tam tur node, hareketli node, ters yerçekimi.
- [ ] Bakılacaklar: kol hâlâ node'u gösteriyor mu; tam turda tepedeki sarkma "düşeceğim" gibi mi okunuyor; uzun kolda yay yanıltıyor mu; dalga/şişkinlik spam gibi mi (hızlı tutun-bırak); kontur kolda dikiş bırakıyor mu.
- [ ] Değerler ve kararlar `feel-notlari.md`'ye. Kullanıcı değiştirmek isterse yalnızca SO değerleri (eski → yeni yaz).

### KV5: Halftone yük `#code`

- [ ] Ana kol çizgisi için yeni shader (ör. `Shader/ArmHalftone.shader`), `RisoDot.shader`'ın nokta fonksiyonunu temel alır (ortak kısım bir `.cginc`'e taşınabilir; platform görünümü bit düzeyinde aynı kalmalı). `outlineLine` dokunulmaz.
- [ ] Noktalar **dünya uzayına kilitli** (kol üstünde yüzmesin); `s` için `LineRenderer.textureMode = Stretch` ile UV.x. Nokta yarıçapı: `clamp(tension · 1.5 − (1 − s) · 1.1 + 0.15, 0, 1) · maxR`: yük arttıkça elin dibinden omza tırmanır. Gerilim ve renkler MPB ile (`_Tension`, `_DotColor` başlangıç #C8401A).
- [ ] CRT: nokta aralığı ve çapı oyunda en az 3–4 CRT pikseli (ortho 12'de ~15 CRT px/birim → aralık ≥ 0.25 birim). Alfa 1 kalmalı: kontur maskesi alfa > 0.5'e bakar.
- [ ] Serbest kolda gerilim 0 (nokta yok).
- [ ] Derleme temiz. Edit Mode kamera çekimi (ortho 12, seviye arka planı üstünde) önce/sonra. `grapple.md`.

### KV6: Süpürme izi `#code`

- [ ] Kol başına bir dinamik `Mesh` (üçgen yelpaze): merkez anchor, kenarlar son ~0.16 sn'deki omuz konumları (halka tampon, 8–10 örnek). Yaşa göre vertex alfası; tepe alfa 0.32, açısal hız eşiği 0.9 rad/sn üstünde açılır, `(|ω| − 0.9) / 1.2` ile güçlenir.
- [ ] Renk `ArmColor`, düz (bulanıklık yok; CRT zaten yumuşatıyor). Kolun **altında** çizilir (aynı sorting layer, daha düşük order). `PlayerOutline` biti **yok**. Bırakınca, respawn'da ve oda geçişinde tampon temizlenir.
- [ ] Ayarlar: `SmearDuration` 0.16, `SmearAlpha` 0.32, `SmearMinAngularSpeed` 0.9, `SmearFullAngularSpeed` 2.1.
- [ ] Spiralde iz sürekli açık kalır; gamepad testinde fazla mı bakılacak (KV7).
- [ ] Derleme temiz. `grapple.md` + `systems/player-outline.md` "bit taşımayanlar" listesine iz.

### KV7: Yüzey katmanları gözle ve gamepad testi `#test`

- [ ] Halftone: seviye arka planı ve platformların yanında okunuyor mu, CRT'de kayboluyor mu, kol eldivenle ve node halkasıyla yarışıyor mu.
- [ ] Süpürme izi: spiralde sürekli iz yorucu mu, çift kancada iki iz karışıyor mu, iz konturun altında doğru mu.
- [ ] Altı katman birlikte "fazla" mı; gerekiyorsa hangisinin kısılacağı kullanıcının kararı. `feel-notlari.md`.

### KV8: Dönen node olayları kolda `#code`

*Kullanıcı 2026-12-07'de ekletti. KV3'ün olay altyapısını kullanır; KV4'ten sonra yapılır.*

- [ ] **Ters dönen spiral:** `SpiralNode.Reversed` (mevcut olay) tetiklenince o node'u tutan kolda kamçı dalgası (omuzdan ele, A başlangıç 0.3). `ArmVisual` olaya node'a tutunurken abone olur, bırakınca ayrılır; ayrı bir yerde tutulan referans kalmasın.
- [ ] **Tam tur node:** `FullRotationNode.TriggerRotationEffect` içinde yeni bir C# olayı (ör. `public event System.Action Triggered`) ekle; tetiklenince tutan kolda **elden omuza** şişkinlik (ödül oyuncuya akıyor hissi, B başlangıç 0.24). Var olan efektler (`IFullRotationEffect`, `RotationEventTrigger`) değişmez.
- [ ] Ayarlar `ArmVisualSettingsSO` `[Header("Olaylar")]` altında (`ReverseWhipAmplitude`, `RotationRewardBulge`).
- [ ] Testler: profil yönleri KV3 testleriyle aynı fonksiyondan geçer; yeni saf mantık yoksa yeni test yazma.
- [ ] Derleme temiz + ilgili EditMode testleri. `grapple.md` (spiral ve dönen node bölümleri).

### KV9: Dönen node olayları ve spiral yayı gamepad testi `#test`

- [ ] Ters dönen spiral: çevrilme anındaki dalga kanat görseliyle (`_Curl`) aynı anda mı, fazla mı.
- [ ] Tam tur node (oda 17 kapısı, `Node-EventTrigger`): ödül şişkinliği fark ediliyor mu, kapı açılmasıyla çakışıyor mu.
- [ ] **Karar:** sürüklenme yayı yalnızca spiralde güçlensin mi (mockup'ta spiral çizgisine benziyordu)? Kullanıcı isterse ayrı bir `SpiralBowMultiplier` SO değeri olarak küçük bir görev açılır.
- [ ] `feel-notlari.md`.

## Kapsam dışı

- MP hayaletinin kolları (`GhostArms`) bu katmanları almaz.
