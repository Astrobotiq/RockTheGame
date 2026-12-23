# Oyuncu konturu

*Karar ve mockup: [`../oyuncu-konturu-ve-spiral-rengi.md`](../oyuncu-konturu-ve-spiral-rengi.md) (K2 "Çıkartma"). Son kod doğrulaması: 2026-12-12 (hayaletin kâğıt kenarı, ikinci feature).*

## Tasarım niyeti

Karakter her zeminde hemen bulunsun. Oyuncunun **birleşik** siluetinin çevresinde iki halka var: içte 1 CRT pikseli kâğıt beyazı `#fff8e6`, dışta 1 CRT pikseli mürekkep `#1d1a24`. Açık zeminde mürekkep, koyu zeminde kâğıt okunur.

Kontur sprite başına değil, ekran uzayında tek maskeden üretilir: sprite başına outline gözlerin çevresine çizgi çeker ve kolun gövdeye girdiği yerde dikiş bırakır.

Kolun içindeki koyu çizgi (`ArmVisual.outlineLine`) ayrı bir şeydir ve duruyor.

## Nasıl çalışır

`PlayerOutlineFeature` (`New Universal Render Pipeline Asset_Renderer`, 2D Renderer) iki parçadan oluşur:

1. **Maske (sprite'lardan önce):** `BeforeRenderingTransparents`'ta feature'ın rendering layer'ındaki renderer'lar `Hidden/PlayerOutlineMask` ile R8 bir dokuya çizilir (alfa > 0.5 ise 1) ve halkanın materyaline `_PlayerOutlineMask` olarak bağlanır (global doku değil: iki feature birbirini ezerdi). Dokunun boyu `CrtFilterVolume.pixelResolution` (oyunda 480×360), yani 1 maske pikseli = 1 CRT pikseli. Doku kalıcı bir `RTHandle`: 2D çizim geçişi global dokuları render graph'a bildirmiyor.
2. **Halka (sahnenin içinde):** `PlayerOutlineRing`, feature'ın kurduğu gizli ve kaydedilmeyen bir renderer (`HideAndDontSave`, sahnede/prefab'ta yok). Sorting layer `Player`, order feature ayarında (oyuncu 32767). `Hidden/PlayerOutlineComposite` ekranı kaplayan bir üçgenle maskenin **dışındaki** piksellere halka basar, siluetin içine dokunmaz. Kâğıt: siluetten kare uzaklıkla `paperWidth` içinde. Mürekkep: kâğıt halkasından yuvarlak `inkWidth` içinde (1+1'de 5×5 komşuluk eksi dört köşe; mockup'taki `dilate` zinciri).

Halka sıralamaya girdiği için sonraki sorting layer'lar (`VFX`, `UI`: iris geçişi, HUD, pause) konturu doğal olarak örter. CRT en sonda çalıştığından konturu da pikselleştirir; post-processing de sahnenin geri kalanı gibi halkaya uygulanır.

Yalnız `CameraType.Game` kameralarında çalışır; Scene view ve önizlemelerde halka `forceRenderingOff` olur.

**Sprite dokusu ve SRP Batcher:** maske override shader'la çizildiği için SRP Batcher sprite dokusunu draw'lar arasında yeniden bağlamaz; bir sprite ötekinin dokusuyla maskelenir (gözün yanında içi boş halka, eldivenin içinde fazladan çizgi). Konturlu her `SpriteRenderer` bu yüzden `OutlineMaskFix.Apply`'dan geçer (property block'lu renderer batcher dışında çizilir): gövde `PlayerAnimationController`, gözler `PlayerEyesController`, eller `ArmVisual`, hayalet `GhostInkMaterials.Outline`. `SetPropertyBlock(null)` bunu siler; bloğu `GetPropertyBlock` ile okuyup yaz. Test: `EveryOutlinedPlayerSpriteIsUnbatched`.

## Rendering layer kuralı

**Oyuncunun yeni bir görsel parçası konturda olacaksa `Player.prefab`'ta renderer'ın Rendering Layer Mask'ine `PlayerOutline` ekle.** `SpriteRenderer` ise ayrıca `OutlineMaskFix.Apply` çağır (yukarıda).

Biti taşıyanlar (13): gövde (`Visual/Animation`), `EyeBg` / `Eye` / `EyeFg` (iki göz), `LeftRope` / `RightRope`, altlarındaki `Outline` ve `Hand`.

Taşımayanlar:
- `LeftArmPivot/Square`, `RightArmPivot/Square`: kapalı duran sarı ve mavi dikdörtgen yer tutucular, hiçbir script alanı onlara bağlı değil.
- Kökteki kapalı `Player` sprite'ı, `Trail`, `FX_*Dust`.
- Kolun süpürme izi (`LeftRope/Smear`, `RightRope/Smear`; `ArmSmear` çalışırken kurar): yarı saydam, kontur almaz.
- Dash art görüntüleri (`Ghost.prefab`): yarı saydam, kontur almaz.
- MP rakibi / kayıt hayaleti oyuncunun konturunu **almaz**; kendi kâğıt kenarı var (aşağıda).

## Hayaletin kâğıt kenarı (ikinci feature)

*Karar: [`../hayalet-kagit-kesik-plani.md`](../hayalet-kagit-kesik-plani.md) (C "Kâğıt kesik").*

Aynı renderer asset'inde `GhostOutlineFeature` adıyla ikinci bir `PlayerOutlineFeature` var: aynı maske ve halka kodu, `GhostOutline` rendering layer'ı, kalın kâğıt kenar (mürekkep halkası yok) ve hafif gölge.

- **Biti kim alır:** `GhostView` kurarken gövdeye, göz renderer'larına, kol çizgilerine ve ellere `GhostVisualSettingsSO.outlineRenderingLayer` bitini ekler (`GhostInkMaterials.Outline`). Dash kopyaları, iz, toz ve ceza balonu almaz. Hayalet ekranının hayaleti (`GhostRole.Screen`) de almaz: aynı çağrı ona `GhostScreen` bitini verir ([`ghost-screen.md`](ghost-screen.md)).
- **Sıra:** halka order −3: hayaletin en üst parçasının (−4) üstünde, gerçek oyuncunun en alt parçasının (−2) altında. Oyuncu hayaleti ve kenarını örter. `GhostViewTests.GhostRing_SortsAboveGhost_BelowRealPlayer_PlayerRingUnchanged` bunu korur: oyuncuya daha alt sıralı bir parça eklenirse test düşer.
- **Hayalet yokken çalışmaz** (`onlyWithGhosts`): `GhostView` kendini `GhostOutlineCasters`'a yazar (Assembly-CSharp, Multiplayer assembly'sini göremez).
- İki hayalet birden varsa tek maskede birleşir; renkleri ayrı, kenarları ortak.

## Gizlenme

Maske yalnız görünen renderer'lardan çizilir. Ölümde oyuncu nesnesi kapanır (`PlayerHealth` → `SetActive(false)`), taklada gözler `forceRenderingOff` olur; kontur kendiliğinden uyar. `PlayerColorController.SetFlash` konturu etkilemez.

## Ayarlar (renderer asset'i → PlayerOutlineFeature)

| Alan | Oyuncu | Hayalet | Anlamı |
|---|---|---|---|
| `renderingLayer` | `PlayerOutline` | `GhostOutline` | silueti oluşturan layer |
| `paperColor` / `inkColor` | `#fff8e6` / `#1d1a24` | aynı | iç / dış halka |
| `paperWidth` / `inkWidth` | 1 / 1 | 2 / 0 | CRT pikseli, 0–2 |
| `sortingOrder` | 32767 | −3 | `Player` katmanında halkanın sırası |
| `shadowOffset` / `shadowColor` | yok (alfa 0) | (2, −2) / `#1d1a24` %30 | kaydırılmış kâğıtlı silüet, halkaların altında |
| `onlyWithGhosts` | kapalı | açık | hayalet yokken çalışma |

## Kod yolları

- `Assets/Scripts/CRTEffect/Outline/PlayerOutlineFeature.cs`, `PlayerOutlinePass.cs` (maske), `PlayerOutlineRing.cs` (halka renderer'ı). `New-Scripts` altında değil: `CrtFilterVolume` `Assembly-CSharp`'ta, `RockTheGame.Runtime` ona erişemez.
- `Assets/Shader/PlayerOutlineMask.shader`, `PlayerOutlineComposite.shader`.
- `Assets/Prefab/New/Player/Player.prefab` (2026-12-07'de `TestRooms` oyuncusundan yapıldı; `NewScene` ve `TestRooms` oyuncuları bu prefab'ın örneği).

## Bilinen kenar durumlar

- `Player` ve daha alttaki sorting layer'larda, oyuncunun önünde duran bir şeyin üstüne halka yine basılır (halka `Player` katmanının en üstünde; maske önündekini bilmez). `VFX` ve `UI` örter. 2026-12-07'ye kadar halka tam ekran geçişti ve iris kapalıyken respawn'da siyah ekranın üstünde görünüyordu.
- `KC5` dikey kamerası geldiğinde orada da kontrol edilmeli.
- `KC4` CRT'yi kamera Volume yığınından okumaya geçerse `PlayerOutlinePass` de aynı yola geçmeli.
