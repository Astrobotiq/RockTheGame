# Oyuncu konturu

*Karar ve mockup: [`../oyuncu-konturu-ve-spiral-rengi.md`](../oyuncu-konturu-ve-spiral-rengi.md) (K2 "Çıkartma"). Son kod doğrulaması: 2026-12-11 (kolun süpürme izi).*

## Tasarım niyeti

Karakter her zeminde hemen bulunsun. Oyuncunun **birleşik** siluetinin çevresinde iki halka var: içte 1 CRT pikseli kâğıt beyazı `#fff8e6`, dışta 1 CRT pikseli mürekkep `#1d1a24`. Açık zeminde mürekkep, koyu zeminde kâğıt okunur.

Kontur sprite başına değil, ekran uzayında tek maskeden üretilir: sprite başına outline gözlerin çevresine çizgi çeker ve kolun gövdeye girdiği yerde dikiş bırakır.

Kolun içindeki koyu çizgi (`ArmVisual.outlineLine`) ayrı bir şeydir ve duruyor.

## Nasıl çalışır

`PlayerOutlineFeature` (`New Universal Render Pipeline Asset_Renderer`, 2D Renderer) iki parçadan oluşur:

1. **Maske (sprite'lardan önce):** `BeforeRenderingTransparents`'ta `PlayerOutline` rendering layer'ındaki renderer'lar `Hidden/PlayerOutlineMask` ile R8 bir dokuya çizilir (alfa > 0.5 ise 1) ve `_PlayerOutlineMask` olarak yayınlanır. Dokunun boyu `CrtFilterVolume.pixelResolution` (oyunda 480×360), yani 1 maske pikseli = 1 CRT pikseli. Doku kalıcı bir `RTHandle`: 2D çizim geçişi global dokuları render graph'a bildirmiyor.
2. **Halka (sahnenin içinde):** `PlayerOutlineRing`, feature'ın kurduğu gizli ve kaydedilmeyen bir renderer (`HideAndDontSave`, sahnede/prefab'ta yok). Sorting layer `Player`, order 32767. `Hidden/PlayerOutlineComposite` ekranı kaplayan bir üçgenle maskenin **dışındaki** piksellere halka basar, siluetin içine dokunmaz. Kâğıt: siluetten kare uzaklıkla `paperWidth` içinde. Mürekkep: kâğıt halkasından yuvarlak `inkWidth` içinde (1+1'de 5×5 komşuluk eksi dört köşe; mockup'taki `dilate` zinciri).

Halka sıralamaya girdiği için sonraki sorting layer'lar (`VFX`, `UI`: iris geçişi, HUD, pause) konturu doğal olarak örter. CRT en sonda çalıştığından konturu da pikselleştirir; post-processing de sahnenin geri kalanı gibi halkaya uygulanır.

Yalnız `CameraType.Game` kameralarında çalışır; Scene view ve önizlemelerde halka `forceRenderingOff` olur.

## Rendering layer kuralı

**Oyuncunun yeni bir görsel parçası konturda olacaksa `Player.prefab`'ta renderer'ın Rendering Layer Mask'ine `PlayerOutline` ekle.**

Biti taşıyanlar (13): gövde (`Visual/Animation`), `EyeBg` / `Eye` / `EyeFg` (iki göz), `LeftRope` / `RightRope`, altlarındaki `Outline` ve `Hand`.

Taşımayanlar:
- `LeftArmPivot/Square`, `RightArmPivot/Square`: kapalı duran sarı ve mavi dikdörtgen yer tutucular, hiçbir script alanı onlara bağlı değil.
- Kökteki kapalı `Player` sprite'ı, `Trail`, `FX_*Dust`.
- Kolun süpürme izi (`LeftRope/Smear`, `RightRope/Smear`; `ArmSmear` çalışırken kurar): yarı saydam, kontur almaz.
- Dash art görüntüleri (`Ghost.prefab`) ve MP rakibi / kayıt hayaleti: `GhostView`, `GhostEyes`, `GhostArms`, `GhostDashFx` renderer'ları kodla kurar, maske varsayılan kalır. Yarı saydam oldukları için kontur **almamalı**. Rakip aynı prefab'tan gelmiyor, yani onun da konturu yok.

## Gizlenme

Maske yalnız görünen renderer'lardan çizilir. Ölümde oyuncu nesnesi kapanır (`PlayerHealth` → `SetActive(false)`), taklada gözler `forceRenderingOff` olur; kontur kendiliğinden uyar. `PlayerColorController.SetFlash` konturu etkilemez.

## Ayarlar (renderer asset'i → PlayerOutlineFeature)

| Alan | Değer | Anlamı |
|---|---|---|
| `renderingLayer` | `PlayerOutline` | silueti oluşturan layer |
| `paperColor` / `inkColor` | `#fff8e6` / `#1d1a24` | iç / dış halka |
| `paperWidth` / `inkWidth` | 1 / 1 | CRT pikseli, 0–2 |

## Kod yolları

- `Assets/Scripts/CRTEffect/Outline/PlayerOutlineFeature.cs`, `PlayerOutlinePass.cs` (maske), `PlayerOutlineRing.cs` (halka renderer'ı). `New-Scripts` altında değil: `CrtFilterVolume` `Assembly-CSharp`'ta, `RockTheGame.Runtime` ona erişemez.
- `Assets/Shader/PlayerOutlineMask.shader`, `PlayerOutlineComposite.shader`.
- `Assets/Prefab/New/Player/Player.prefab` (2026-12-07'de `TestRooms` oyuncusundan yapıldı; `NewScene` ve `TestRooms` oyuncuları bu prefab'ın örneği).

## Bilinen kenar durumlar

- `Player` ve daha alttaki sorting layer'larda, oyuncunun önünde duran bir şeyin üstüne halka yine basılır (halka `Player` katmanının en üstünde; maske önündekini bilmez). `VFX` ve `UI` örter. 2026-12-07'ye kadar halka tam ekran geçişti ve iris kapalıyken respawn'da siyah ekranın üstünde görünüyordu.
- `KC5` dikey kamerası geldiğinde orada da kontrol edilmeli.
- `KC4` CRT'yi kamera Volume yığınından okumaya geçerse `PlayerOutlinePass` de aynı yola geçmeli.
