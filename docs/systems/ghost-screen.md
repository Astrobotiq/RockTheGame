# Hayalet ekranı

*Plan: [`../hayalet-ekran-plani.md`](../hayalet-ekran-plani.md) (HE1–HE8). Son kod doğrulaması: 2026-12-19 (HE3: tel kafes hayalet; Edit Mode testi ve çekimi, Play Mode'da bakılmadı).*

## Tasarım niyeti

Öğretici odada arka planda duran ekran CRT filtresinden **geçmez**; önünden geçen oyuncu, iris ve pause geçer.
Kayıt, oynatma ve tuş sırası henüz yok (HE4–HE7); panoyu ve ekran hayaletini oyunda henüz hiçbir oda kullanmıyor.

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

## Pano ve tel node (`GhostScreenPanel`)

`Configure(room, localRects, nodes)`: dikdörtgenler odanın yerelinde, node'lar her karede `Transform`'dan okunur.
En fazla 8 dikdörtgen ve 8 node; fazlası uyarı verir, ilk 8'i kullanılır. Pano taşınırsa ya da dikdörtgenler değişirse
`Configure` yeniden çağrılır. `SetGrabbed(i, on)` node'u beyazlatır ve küreyi %8 titretir. `ApplyClip(material)`
panonun dünya dikdörtgenlerini `RoomClip.cginc` kullanan bir materyale yazar (yumuşaklık 0).

- Tek mesh, `Background` 100, rendering layer `GhostScreen`. Açıkken kendini `GhostScreenCasters`'a yazar.
- `GhostScreenPanel.shader` her şeyi dünya koordinatında çizer ve panonun içinde alfa hep 1'dir: zemin `#04100c`,
  dışta 0,10 birim mürekkep, içinde 0,11 birim çerçeve `#2f9a5c`. Kenar testi dikdörtgenlerin birleşimine bakar,
  iç birleşime çizgi gelmez.
- Her node için gerçek dolu halkanın tel karşılığı: yarıçapı 1…10 birim 10 ince halka, renk `RampTex_10Rings`'ten
  (`#04586c` → `#1f8ba3`, `#362d70` → `#6a5fc4`), 0,4'ten sonra söner; 24 dönen ışın; 0,98 yarıçaplı tel küre ve
  dört köşe ayracı. Gerçek node'a dokunulmaz (`Default` 0, panonun önünde); dolu halka (`Background` -2) panonun
  altında kalır, dışarıda görünmeye devam eder.
- `shader` ve `ramp` alanları bileşen eklenirken (`Reset`) kendiliğinden dolar.
- Zemin ya da ufuk çizgisi yoktur.
- Yalnız `Node-Normal` içindir. Dışarıda `NodeHaloLink` ile birleşen halkalar (merkezleri yaklaşık 20 birimden
  yakın node'lar) içeride birleşmez, ayrı halka çizilir. Oda 10'un node'ları bundan uzak.

## Tel kafes hayalet (`GhostRole.Screen`)

Kayıt hayaletiyle aynı `GhostView`; `CreateFrom(..., role: GhostRole.Screen)` yalnız materyalleri, katmanı ve
eklentileri değiştirir. Hayalet ikinci bir oyuncu sanılmasın: dolu renk yok, tel.

- Yalnız gövde, gözler ve iki kol. Dash kopyası, iz, toz, işaret ve kâğıt kenar (`GhostOutlineCasters`) yok.
- Bütün parçalar `GhostScreen` rendering layer'ında, sorting layer `Background`; kendi sıralarıyla 200'den başlar
  (pano 100, tuşlar 900). Hayaleti `GhostScreenCasters`'a ayrıca yazmak gerekmez, pano yazıyor.
- `GhostWire.shader` (ışıksız, `LightMode` etiketsiz), dört mod: gövde, kol, el, düz.
  - Gövde: 2 ekran pikseli tam parlak siluet, `#04100c` dolgu, alfa 0,55 ince teller (enlem 0,17 birimde bir;
    boylam 0,55 yarıçaplı silindirin 22,5°'de biri, hayaletin dünya x'ine göre döner).
  - Kol: iki kenar ve 0,33 birimde bir enine tel. Bunun için kol çizgileri `LineTextureMode.Tile` (uv.x = dünya boyu).
  - El: yalnız siluet. Göz beyazı düz `#62ff9a`, göz bebeği ve kırpma `#04100c`.
  - Taç: 2 ekran piksellik `#ffc83d` çerçeve, içi `#04100c` (dolu değil); hak bitince çerçeve `#6f8f80`.
- Alfa vertex renginden; harmanlamada hedef alfa ayrı (`One OneMinusSrcAlpha`), panonun üstünde 1 kalır, yarı
  saydam pozda CRT'li sahne sızmaz.
- `GhostView.Materials`: pano kırpması için `panel.ApplyClip(material)`; yazılmazsa kırpma yoktur. Panonun dış
  kenarında kesilir (mürekkep ve çerçeve çizgisinin üstünden geçebilir).
- `SetFlash(true)`: göz bebeği dışında bütün teller beyaz.
- İç teller için gövde materyaline her karede `_WireOrigin` (gövdenin dünya konumu) yazılır. Aynı materyalle çizilen
  bir kopya (HE4'ün poz izi) kendi konumunu ve `_Flash`'ını `MaterialPropertyBlock` ile vermeli.
- Renkler ve `wireInnerAlpha`: `GhostVisualSettingsSO`.
- Edit Mode'da `GhostEyeSourceFactory.From` gözlerin varsayılan konumunu sıfır verir (`Awake` çalışmaz), gözler
  ayakta durur. Edit Mode önizlemesi (HE6) `GhostEyeSource`'un `Default...` alanlarını `null` yapmalı.

## Kod yolları

- `Assets/Scripts/New-Scripts/Player/Visual/GhostScreenCasters.cs`
- `Assets/Scripts/CRTEffect/GhostScreen/` (`GhostScreenFeature`, `GhostScreenPass`, `GhostScreenFrameData`),
  `Assets/Scripts/CRTEffect/CrtRenderPass.cs`
- `Assets/Scripts/New-Scripts/GhostScreen/GhostScreenPanel.cs` (assembly `RockTheGame.GhostScreen`,
  namespace `New_Scripts.GhostScreens`)
- `Assets/Scripts/New-Scripts/Multiplayer/Ghost/` (`GhostView`, `GhostInkMaterials`, `GhostArms`, `GhostVisualSettingsSO`)
- `Assets/Shader/GhostScreenPanel.shader`, `GhostWire.shader`, `GhostScreenMask.shader`, `CRTFilter.shader`
- Test: `Assets/Tests/EditMode/GhostScreen/` (`GhostScreenCastersTests`, `GhostScreenPanelTests`,
  `GhostScreenRoleTests`)
