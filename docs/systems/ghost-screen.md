# Hayalet ekranı

*Plan: [`../hayalet-ekran-plani.md`](../hayalet-ekran-plani.md) (HE1–HE8). Son kod doğrulaması: 2026-12-19 (HE1: yalnız çizim temeli).*

## Tasarım niyeti

Öğretici odada arka planda duran ekran CRT filtresinden **geçmez**; önünden geçen oyuncu, iris ve pause geçer.
Pano, tel node, hayalet, kayıt ve tuş sırası henüz yok (HE2–HE7).

## CRT: ekran filtrenin dışında nasıl kalıyor

Ekran sahnede normal bir nesnedir. Aynı nesneler bir de ayrı bir dokuya çizilir ve CRT'den önce sahneyle
karşılaştırılır: aynı olan piksel "ekranın önü boş" demektir. Ekranın üstüne çizilen her şey kendiliğinden "ön"
olur, öndeki nesneleri etiketlemek gerekmez.

`GhostScreenFeature` (`New Universal Render Pipeline Asset_Renderer`), `BeforeRenderingPostProcessing`'de iki geçiş:

1. **Temiz doku:** kamera boyutunda `R8G8B8A8_UNorm`, saydam siyaha temizlenir; `GhostScreen` rendering layer'ındaki
   renderer'lar kendi shader'larıyla çizilir.
2. **Maske** (`Hidden/GhostScreenMask`): CRT çözünürlüğünde (`CrtFilterVolume.pixelResolution`, kameranın Volume
   yığınından) `R8_UNorm`. `temiz.a > 0.5` ve sahne ile temiz dokunun en büyük kanal farkı `< 0.02` ise 1.

Dokular global değil `GhostScreenFrameData` ile `CrtRenderPass`'e taşınır. CRT materyali paylaşıldığı için
`_GhostScreenOn` her karede yazılır. `CRTFilter.shader` renk ayarlarından sonra, maske 1 olan CRT pikselinde
**temiz dokuyu** basar (sahne değil: öndeki nesnenin filtresiz kenarı sızardı).

Sahnede açık ekran yoksa (`GhostScreenCasters.Any` false) iki geçiş de eklenmez. Yalnız `CameraType.Game`.

## Ekrana nesne eklerken

- Renderer'ın Rendering Layer Mask'ine `GhostScreen` (bit 8) ekle ve ekranı `GhostScreenCasters.Register` ile yaz
  (`OnEnable` / `OnDisable`).
- **Shader ışıksız olmalı** (2D ışık okuyan `Sprite-Lit` temiz dokuda sahnedekiyle aynı çıkmayabilir; o piksel
  CRT'li kalır).
- Alfa doğru yazılmalı: temiz dokuda alfa 0.5'i geçmeyen piksel CRT'li kalır.
- Temiz dokuya post-processing uygulanmaz.
- Yarı saydam ekran parçalarının arkasında sahne görünüyorsa renkler eşleşmez, o piksel CRT'li kalır.

## Kod yolları

- `Assets/Scripts/New-Scripts/Player/Visual/GhostScreenCasters.cs`
- `Assets/Scripts/CRTEffect/GhostScreen/` (`GhostScreenFeature`, `GhostScreenPass`, `GhostScreenFrameData`),
  `Assets/Scripts/CRTEffect/CrtRenderPass.cs`
- `Assets/Shader/GhostScreenMask.shader`, `CRTFilter.shader`
- Test: `Assets/Tests/EditMode/GhostScreen/GhostScreenCastersTests.cs`
