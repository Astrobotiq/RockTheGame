# Spiral kamerası: dönüş dairesini çerçevele (SK)

*Tasarım onayı: 2026-12-07 (kullanıcı). Uygulama: Sonnet oturumu, aşağıdaki SK1–SK3 görevleri.*

> **For agentic workers:** Görevleri sırayla uygula (SK1 → SK2 → SK3). Adımlar `- [ ]` kutularıyla izlenir. Play Mode'a girmeden/çıkmadan ve kullanıcının sahnesini/prefab'ını kaydetmeden önce kullanıcıya sor (Editor onun canlı oturumu).

> **Not (2026-12-27, KM9):** aşağıdaki 1. ve 2. kök neden, `CameraController`'ın o gün de çalışmayan koduna dayanıyordu (`docs/kamera-yenileme-plani.md`). Takip kodu artık `CameraRig`; spiral çerçevesi onda sabit odak olarak duruyor. Buradaki satır numaraları ve uygulama adımları tarihsel.

## Sorun ve niyet

Spiral node'a tutunan oyuncu çapanın etrafında sabit yarıçapta, ~32 u/s ile sürekli döner. Kamera her karede oyuncuyu kovaladığı için kamera da daire çizer; büyük odada (confiner devreye girmiyor) bu rahatsız edici. Kök nedenler (`Assets/Scripts/New-Scripts/Player/CameraController.cs`):

1. Hıza bağlı öne bakış (343–350): hız yönü dönünce takip hedefi oyuncunun ~4.8 birim önünde daire çizer.
2. Takip hızı hızla sertleşir (403–410): spiral hızında 2–3× sıkı takip, salınımı süzmez.
3. Swing'e özel tek ayar `swingFocusWeight` = 0.3.

**Niyet:** Spiral süresince kamera sakin dursun, dönüşün tamamı görünsün, hafif bir zoom out "açıldı" hissi versin; bırakınca oyuncuya yumuşakça dönsün.

## Kararlar (kullanıcıyla)

- **Yaklaşım B seçildi:** spiral süresince kamera çapaya bakar ve dönüş dairesini (çapa + ip uzunluğu + pay) kadraja sığdırır.
- **A şimdilik yok:** genel öne bakış, composer'ın kendi lookahead'i ve hıza bağlı takip sertleşmesi **değişmez**. Kullanıcı öne bakışı slingshot için yapmıştı; B denendikten sonra A'nın normal swing'e katkısına ayrıca karar verilecek.
- **Öne bakış yalnızca spiral motoru çalışırken** sıfıra iner (aksi halde çapaya bakmak işe yaramaz). Normal swing, çift kanca, slingshot etkilenmez.
- **Zoom out kabul edildi, ama oda sınırını aşmayacak:** kameranın görüş alanı odanın sınır collider'ından (`Room.RoomBounds`, confiner'ın `BoundingShape2D`'si) dışarı taşmaz.

## Davranış

- **Etkin olduğu an:** `SwingingState` spiral motoru çalışırken (`DriveSpiral` adımları; hop evresinde değil). Kanca bırakılınca, çift kancaya geçince, ölünce biter.
- **Yalnızca varsayılan takipte:** aktif override yoksa ya da odak tipi `Player` ise. Odanın/bölgenin `StaticPosition`, `TargetTransform`, `PlayerAndTransform` odağı ve `FrameArea` çerçeve kamerası her zaman kazanır (tasarımcı niyeti).
- **Odak:** çapa. Daire, en büyük izinli zoom'da bile sığmıyorsa odak oyuncuya doğru tam gerektiği kadar kayar ki oyuncu kenar payı içinde kalsın.
- **Öne bakış:** hedef sıfır; mevcut `lookAheadLerpSpeed` ile söner, bırakınca aynı hızla geri gelir (çıkış yönüne bakış kendiliğinden).
- **Zoom:** `taban = NormalOrthoSize(settings)` (oda zoom override'ı varsa o). Hedef ortho:
  `max(taban, min(max(taban × spiralMinZoomFactor, sığdırma), odaSınırıMax))`.
  Yani: en az %10 açılır, daire ekranın `spiralScreenFill` kadarını aşmasın diye gerekirse daha da açılır, oda sınırını asla aşmaz, tabandan asla küçülmez. Geçiş mevcut `zoomLerpSpeed` ile.
- **Dikdörtgen olmayan oda:** önce sınır collider'ının eksen hizalı kutusundan üst sınır; sonra odak noktasında görüş dikdörtgeninin dört köşesi `BoundingShape2D.OverlapPoint` ile denenir, dışarıda köşe varsa ortho küçültülür (birkaç adım ikili arama, taban altına inmez).

**Başlangıç değerleri (his kullanıcının kararı, gamepad testi SK3):** `spiralScreenFill` 0.7, `spiralMinZoomFactor` 1.1, `spiralFrameMargin` 1.5 birim. Örnek (taban 12, 16:9): R=6 → 13.2; R=10 → 16.4 (oda izin verirse).

## Kapsam dışı

A (genel öne bakış/takip değişiklikleri), yalnız dönüş hareketini süzme (C), elle konmuş spiral kamera bölgeleri (D), normal swing ve çift kanca kamerası.

## Global kısıtlar

- Değerler `CameraController` serialized alanı (kamerada SO yok; mevcut düzen).
- Saf hesap ayrı statik sınıfta, EditMode testli (CLAUDE.md kural 3; örnek: `CameraFraming` + `CameraFramingTests`).
- Yorum dili: dosyanın dili (Türkçe XML yorumları).
- Commit yok, kullanıcı isteyene kadar.

## Gözden geçirme odağı

1. Spiraldeyken ölmek: `ResetForRespawn` benzeri yol (`PlayerController.cs:520-522`) çapayı temizlemeli; yoksa respawn'dan sonra kamera eski çapaya bakar.
2. Spiralden çift kancaya geçiş: `ExitState` → `StopSpiralFeedback` çapayı temizler; kamera çift kanca orta noktası davranışına döner.
3. Hareketli node üstündeki spiral: çapa her motor adımında güncellenmeli (sabit kopya değil).
4. Küçük oda (sınır yüksekliği < 2 × taban): zoom tabanın altına inmez, odak kayması oyuncuyu kadrajda tutar.
5. Oda geçişi spiral sırasında: `isTransitioning` iken `LateUpdate` çalışmıyor; geçiş sonrası çapa yoksa normal takip.

---

## SK1: Spiral kamera hesabı (saf) + EditMode testleri

**Files:**
- Create: `Assets/Scripts/New-Scripts/Player/SpiralCameraMath.cs` (namespace `New_Scripts.Player`, `public static class`)
- Create: `Assets/Tests/EditMode/SpiralCameraMathTests.cs`

**Interfaces (Produces):**
- `float FitCircleOrtho(float radius, float aspect, float screenFill, float margin)` → `(radius + margin) / screenFill / Mathf.Min(1f, aspect)`; geçersiz aspect 16:9'a, `screenFill` (0,1]'e kenetlenir.
- `float MaxOrthoInBounds(Rect bounds, float aspect)` → `min(h/2, w/2/aspect)`.
- `float TargetOrtho(float baseOrtho, float minZoomFactor, float fitOrtho, float maxOrtho)` → `max(base, min(max(base × factor, fit), maxOrtho))`.
- `Vector2 Focus(Vector2 anchor, Vector2 player, float radius, float ortho, float aspect, float margin)` → `excess = (radius + margin) − min(ortho, ortho × aspect)`; `excess ≤ 0` ise `anchor`, değilse `Lerp(anchor, player, Clamp01(excess / radius))`.
- `float ShrinkToFit(Vector2 center, float ortho, float minOrtho, float aspect, System.Func<Vector2, bool> inside, int iterations)` → görüş dikdörtgeninin dört köşesi `inside` ise `ortho`; değilse `[minOrtho, ortho]` arasında ikili arama, köşeleri içeride kalan en büyük değer (hiçbiri değilse `minOrtho`).

- [ ] **Adım 1: Testleri yaz**
  - `FitCircleOrtho_Landscape_UsesHeight`: (6, 16/9, 0.7, 1.5) ≈ 10.714
  - `FitCircleOrtho_Portrait_UsesWidth`: aspect 0.5 → değer 2 kat
  - `MaxOrthoInBounds_WideRoom_LimitedByHeight`: Rect 0,0,100,20, 16/9 → 10
  - `MaxOrthoInBounds_TallRoom_LimitedByWidth`: Rect 0,0,20,100, 16/9 → 5.625
  - `TargetOrtho_SmallCircle_AppliesMinZoom`: (12, 1.1, 10.7, 50) → 13.2
  - `TargetOrtho_BigCircle_UsesFit`: (12, 1.1, 16.4, 50) → 16.4
  - `TargetOrtho_CappedByRoom`: (12, 1.1, 16.4, 14) → 14
  - `TargetOrtho_NeverBelowBase`: (12, 1.1, 16.4, 9) → 12
  - `Focus_CircleFits_ReturnsAnchor`: anchor (0,0), player (6,0), r 6, ortho 12 → (0,0)
  - `Focus_CircleTooBig_PlayerStaysInsideMargin`: r 12, ortho 10, margin 1.5, 16:9 → oyuncu–odak mesafesi ≈ 10 − 1.5
  - `ShrinkToFit_AllCornersInside_Unchanged`, `ShrinkToFit_LShape_ShrinksBelowStart_NotBelowMin` (`inside` = iki dikdörtgenin birleşimi lambda'sı)
- [ ] **Adım 2:** `unity command run_tests --mode EditMode --filter SpiralCameraMathTests` → derleme hatası/FAIL
- [ ] **Adım 3:** `SpiralCameraMath`'ı yaz (Türkçe XML yorumlar, `CameraFraming` stili)
- [ ] **Adım 4:** derleme temiz (`unity command recompile` + `recompile_status`; hata için `Editor.log`), aynı filtre → PASS. Çıktıyı raporla.

## SK2: Kamerayı ve SwingingState'i bağla + camera.md

**Files:**
- Modify: `Assets/Scripts/New-Scripts/Player/PlayerController.cs` (`SpiralFacingSign` yanına, ~166; ölüm temizliği ~521)
- Modify: `Assets/Scripts/New-Scripts/Player/States/SwingingState.cs` (`DriveSpiral` ~198, `StopSpiralFeedback` ~147)
- Modify: `Assets/Scripts/New-Scripts/Player/CameraController.cs` (`UpdateFollowTarget` 323–427)
- Modify: `docs/systems/camera.md`

**Interfaces:**
- Consumes: SK1'in beş fonksiyonu.
- Produces: `PlayerController.SpiralCameraAnchor { get; set; }` (`Vector2?`, null = spiral motoru çalışmıyor), `PlayerController.SpiralCameraRadius { get; set; }` (`float`).

- [ ] **Adım 1: PlayerController** — iki özellik (Türkçe özet: "Spiral motoru çalışırken kameranın çerçevelediği çapa ve ip uzunluğu; null = yok"). Ölüm temizliğinde (`SpiralFacingSign = 0;` satırının yanında) `SpiralCameraAnchor = null;`.
- [ ] **Adım 2: SwingingState** — `DriveSpiral` başında `_context.SpiralCameraAnchor = _anchorPoint; _context.SpiralCameraRadius = _ropeLength;` (her adım; hareketli node için güncel kalır). `StopSpiralFeedback` başında `_context.SpiralCameraAnchor = null;`.
- [ ] **Adım 3: CameraController** — üç serialized alan `[Header("Spiral Camera")]`: `spiralScreenFill` 0.7 (`Range(0.3f,1f)`), `spiralMinZoomFactor` 1.1, `spiralFrameMargin` 1.5. `UpdateFollowTarget`'ta:
  - `bool spiralFraming = playerController?.SpiralCameraAnchor != null && (settings == null || settings.focusType == CameraFocusType.Player);`
  - `spiralFraming` iken `targetLookAhead = Vector2.zero`.
  - Ortho: `taban = NormalOrthoSize(settings)`; `fit = FitCircleOrtho(radius, aspect, spiralScreenFill, spiralFrameMargin)`; `max = confiner?.BoundingShape2D != null ? MaxOrthoInBounds(bounds AABB, aspect) : float.MaxValue`; `hedef = TargetOrtho(...)`; `focus = Focus(anchor, playerPos, radius, hedef, aspect, spiralFrameMargin)`; sınır collider'ı varsa `hedef = ShrinkToFit(focus, hedef, taban, aspect, p => bounds.OverlapPoint(p), 6)`.
  - Odak: `spiralFraming` iken swing-focus dalı yerine `focus`; zoom bölümünde `normalOrthoSize` yerine `hedef`. Mevcut lerp'ler (`followLerpSpeed`, `zoomLerpSpeed`, `InvalidateLensCache`) aynen kullanılır.
  - `aspect`: `Camera.main != null ? Camera.main.aspect : 16f / 9f` (dosyadaki mevcut kalıp).
- [ ] **Adım 4:** derleme temiz; `unity command run_tests --mode EditMode` hepsi PASS.
- [ ] **Adım 5: PlayMode suite** (oyuncu kodu değişti, kural 1): kullanıcıya sorup `unity command run_tests --mode playmode --async_tests true`, `test_status` ile bekle, `TestResults.xml`'den sonuç. Sonucu raporla.
- [ ] **Adım 6: camera.md** — "Spiral kamerası" bölümü (davranış, üç değer, öncelik kuralı, oda sınırı); "Zoom: `minOrthoSize` (8)" satırını prefab değeri 12 ile düzelt; "Son kod doğrulaması" tarihini güncelle, "gamepad denemesi yapılmadı" notu kalsın. Plan linki: `../spiral-kamera-plani.md`.

## SK3: Spiral kamerası gamepad testi (kullanıcı)

Büyük bir odada normal ve ters dönen spiral, kısa ve uzun ip; küçük odada spiral; spiraldeyken ölmek; spiralden çift kancaya geçiş; bırakışta kamera dönüşü. Sorular: dönüş artık rahat mı, zoom miktarı (1.1 / 0.7) iyi mi, bırakışta geri dönüş sert mi, oda kenarından dışarısı görünüyor mu? Sonra: normal swing için A gerekli mi? Notlar `feel-notlari.md`'ye.
