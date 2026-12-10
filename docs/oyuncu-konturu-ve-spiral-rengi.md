# Spiral node rengi (S1) + oyuncu konturu (K2)

Karar: 2026-12-07, kullanıcı "S1 + K2". Mockup: [`ui-research/player-outline/renk-ve-kontur.html`](ui-research/player-outline/renk-ve-kontur.html).

**Sorun:** Spiral node'un çizgisi `#ff5104`, oyuncunun kolları ve kıyafeti `#FF6736` (`ArmVisualSettings.asset` → `ArmColor`). Karakter spiralin üstündeyken görünmüyor.

**Çözüm:**
- **S1:** spiral çizgisi Bauhaus kobalt `#2343c8` olur.
- **K2 "Çıkartma":** oyuncunun birleşik siluetinin çevresine iki halka çizilir. İçteki halka 1 CRT pikseli kâğıt beyazı `#fff8e6`, dıştaki 1 CRT pikseli mürekkep `#1d1a24`. Silueti gövde, gözler, kollar ve eller birlikte oluşturur.

---

**Uygulama (2026-12-07):** güncel hâli [`systems/player-outline.md`](systems/player-outline.md). Bu plandan ayrılanlar: kod `Assets/Scripts/CRTEffect/Outline/` altında (asmdef sınırı); oyuncunun prefab'ı yoktu, `Prefab/New/Player/Player.prefab` yapıldı; mürekkep halkası aşağıdaki `i² + j² ≤ 4.5` yerine mockup'ın `dilate` zinciriyle (5×5 eksi köşeler).

---

## OK1: Spiral çizgisi kobalt

- `Assets/Shader/Mat_SpiralNode.mat` → `_LineColor` = `#2343c8` (r 0.1373, g 0.2627, b 0.7843). Değişikliği Editör'den yap (`unity command eval`, `material.SetColor` + `AssetDatabase.SaveAssets`). `.mat` YAML'ını elle düzenleme.
- `Assets/Shader/SpiralNode.shader` içindeki `_LineColor` varsayılanını da aynı değere çek, yeni malzemeler eski turuncuyla başlamasın.
- **Dokunma:** zemin `_PaperColor`, merkez nokta ve `Mat_SpiralNodeReversing` (teal, A2) değişmez.
- **Belgeler:**
  - `docs/systems/grapple.md` "Spiral node" → "Görsel" satırına renkleri ekle (`#2343c8` / `#eeeac7`). Son kod doğrulaması tarihini güncelle.
  - `docs/ui-research/spiral-node/` notlarında turuncu geçiyorsa bir satırlık "2026-12-07: kobalt" notu düş.
- **Bitti:**
  - Play Mode ekran görüntüsü, ortho 12, Shapes arka planı: oyuncu spiral çizgisinin üstündeyken kolları ayrışıyor.
  - Ters dönen spiral yan yana konduğunda ondan ayırt ediliyor.
  - Play Mode'a girmeden önce kullanıcıya sor (`live-editor-shared-with-user`).

## OK2: Kontur maskesi (renderer feature, 1 halka)

Karakter tek sprite değil. Sprite başına bir outline shader'ı gözlerin etrafına çizgi çeker ve kolun gövdeye girdiği yerde dikiş bırakır. Bu yüzden kontur, ekran uzayında birleşik bir maskeden üretilir.

**Oyuncunun renderer'ları** (`TestRooms`/`NewScene`'deki oyuncudan okundu, hepsi sorting layer `Player`):

| Nesne | Tür | Konturda mı |
|---|---|---|
| `Animation` (gövde, `Mat_Player` / `Sprites/Custom/PaletteSwap`) | SpriteRenderer | evet |
| `EyeBg`, `Eye`, `EyeFg` | SpriteRenderer | evet (gövdenin içinde kalır, siluete katkısı yok ama dışarı taşarsa kapsansın) |
| `LeftRope`, `RightRope` (kol, `M_NewRope`) ve iki `Outline` (koyu kol çizgisi) | LineRenderer | evet |
| iki `Hand` | SpriteRenderer | evet |
| iki `Square` | SpriteRenderer | **kontrol et:** ne olduklarını bul (nişan/hedef göstergesi olabilir). Karakterin parçası değilse hayır |
| `Trail` | TrailRenderer | hayır |
| `FX_*Dust` | ParticleSystemRenderer | hayır |
| `Player` (kök, kapalı) | SpriteRenderer | hayır |

**Yapı:**

1. **Rendering layer:** projeye `PlayerOutline` adında bir rendering layer ekle (Project Settings → Tags and Layers → Rendering Layers). Yukarıda "evet" olan renderer'larda `renderingLayerMask`'e bu biti ekle. Oyuncu prefab'ında yap, sahnedeki örnekte değil. Prefab'ı kaydetmeden önce kullanıcıya sor.
2. **Yeni feature:** `Assets/Scripts/New-Scripts/Player/Visual/Outline/PlayerOutlineFeature.cs` (+ `PlayerOutlinePass.cs`), `ScriptableRendererFeature`, RenderGraph API (`RecordRenderGraph`, `CrtRenderPass.cs` ile aynı stil). Renderer: `Assets/Settings/New Universal Render Pipeline Asset_Renderer.asset` (URP 2D Renderer). Feature'ı CRT'den **önce** çalışacak şekilde ekle: `CrtRendererFeature`'ın `injectionPoint`'ine bak, kontur ondan önceki bir event'te olsun ki CRT pikselleştirmesi ve tarama çizgileri konturu da kapsasın.
3. **Maske geçişi:** `PlayerOutline` rendering layer'ındaki renderer'ları bir maske RT'ye çiz. Override malzeme: yeni bir `Hidden/PlayerOutlineMask` shader'ı. Çıktı `_MainTex.a * vertexColor.a > 0.5 ? 1 : 0`, tek kanal (R8).
   - **Maske RT'nin çözünürlüğü CRT çözünürlüğüdür** (`CrtFilterVolume.pixelResolution`, oyunda 480×360). CRT shader'ı UV'yi `floor(uv * _PixelResolution)` ile kırpıyor (`CRTFilter.shader:164`). RT aynı ızgarada olursa 1 RT pikseli = tam 1 CRT pikseli olur ve kontur titremez.
   - Volume'u `VolumeManager.instance.stack` üzerinden oku. KC4 aynı okumayı kamera yığınına çeviriyor; o önce bitmişse onun yolunu kullan.
   - Maske çizimi için `renderGraph.CreateRendererList` + `RendererListDesc` (`renderingLayerMask` filtresi, shader tag'leri `Universal2D`, `UniversalForward`, `SRPDefaultUnlit`) kullan. 2D Renderer'da bu liste boş gelirse, nedenini bulmadan geçici çözüm kurma: önce kullanıcıya rapor et.
4. **Birleştirme geçişi** (bu task'ta tek halka, renk sabit mürekkep):
   - Kamera rengine tam ekran bir geçiş, yeni `Hidden/PlayerOutlineComposite` shader'ı. Maskeyi point filter ile örnekler.
   - Piksel maskenin dışındaysa ve 8 komşusundan biri içerdeyse mürekkep basar. Siluetin içine hiçbir şey çizmez, yani karakteri örtmez.
5. **Kapsam:** Oyun kamerası ve Game view. Scene view'da (`cameraType == SceneView`) ve önizleme kameralarında çalışmasın. `KC5`'in dikey kamerası gelirse orada da çalışmalı. Kamera başına RT boyu CRT çözünürlüğü olduğu için ek bir şey gerekmez, KC5 sırasında kontrol edilir.

- **Bitti:**
  - Derleme temiz.
  - Play Mode ekran görüntüsü (`--source screen`): gövde, kollar ve eller tek siluet olarak 1 px mürekkep konturlu, gözlerin çevresinde ve kol–gövde birleşiminde çizgi yok.
  - Trail ve toz konturlu değil.
  - Bir swing anında (kol uzunken) da ekran görüntüsü al.

## OK3: K2 iki halka, ayarlar ve belge

- Birleştirme shader'ını iki halkaya çıkar. Mesafe 1 olan dış pikseller (8 komşu) kâğıt `#fff8e6` olur. Mesafe 2 olanlar (5×5 komşuluk, köşeler dahil değil: `i² + j² ≤ 4.5`, mockup'taki `dilate(…, 1, round)` gibi) mürekkep `#1d1a24` olur.
- **Ayarlar:** feature'ın serileştirilmiş ayar bloğu: `paperColor`, `inkColor`, `paperWidth` (1), `inkWidth` (1, CRT pikseli), `renderingLayer`. Genişlikler 0–2 arasında olsun, sabit kodlama olmasın.
- **Mevcut kol konturu** (`ArmVisual.outlineLine`, `ArmVisualSettings.OutlineColor` `#2b1410`): kalır, kolun içindeki koyu çizgi olarak okunuyor (mockup'ta öyle seçildi). Kaldırma.
- **Hayalet ve rakip:**
  - Çok oyunculu rakip aynı prefab'tan geliyorsa o da kontur alır. Bu doğru, okunurluk onun için de geçerli.
  - Kayıt hayaleti (KR) ve MP hayaleti yarı saydam çizilir. Onların renderer'larında `PlayerOutline` biti **olmamalı**. Kontrol et ve bulduğunu belgeye yaz.
- **Ölüm, geçiş, I-frame:**
  - Oyuncu ölünce veya oda geçişinde gizlenince renderer kapanır, kontur da kendiliğinden kaybolur. Kontrol et.
  - `PlayerColorController.SetFlash` (beyaz flaş) konturu etkilemez. Bu doğru.
- **Belge:** `docs/systems/player-outline.md` (ne, neden, yapı, ayarlar, rendering layer kuralı: "oyuncunun yeni bir görsel parçası konturda olacaksa `PlayerOutline` bitini al"). `docs/systems/README.md`'ye satır ekle.
- **Bitti:**
  - Derleme temiz, EditMode yeşil.
  - Dört Play Mode ekran görüntüsü:
    - kobalt spiral üstünde,
    - normal node'a swing ederken,
    - koyu bir zeminde (asit ya da diken yanında),
    - ters yerçekiminde.
  - Görüntüleri kullanıcıya göster.

## OK4: Kontur ve spiral rengi gözle + gamepad kontrolü (#test, kullanıcı)

- Oda 1–3 ve spiral olan odalar, Shapes ve Tarama arka planlarında:
  - karakter her zeminde hemen bulunuyor mu,
  - kontur dikkat dağıtıyor mu, kalınlık doğru mu,
  - hızlı hareket ve dash'te titreme veya kırık piksel var mı.
- Kobalt spiral, ters dönen teal spiralden ayırt ediliyor mu?
- Notlar `feel-notlari.md`'ye. İstenen değişiklikler (renk, genişlik) feature ayarlarından yapılır.
