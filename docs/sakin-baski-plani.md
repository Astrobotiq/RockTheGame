# Sakin Baskı: oda 98 ve oda 56

**Durum:** 2026-12-27, kullanıcı iki oda için de "Sakin Baskı" yönünü seçti; önce kopyalarda kuruldu, kullanıcı beğenince asıl oda prefab'larına uygulandı. Önceki hâlleri `docs/ui-research/oda-98-56/yedek/` içinde. Gamepad testi yapılmadı.

**Görseller:** `docs/ui-research/oda-98-56/mevcut/` içindeki `98-B-*` ve `56-B-*`. Karşılaştırma sayfası aynı klasörde `yonler.html`.

## Neden

Kullanıcının üç şikâyeti: noktalı platformlar iri ve odaya ait değil, parçalar üst üste, stiller uyumsuz. Oda 98'de aynı anda inen dört levha tek bir damga gibi, oda 56'da sütunlar sade ve düz köşeli görünmeli.

## Değişmeyecekler

- Collider'lar, öldüren alanlar, konumlar, yollar, zamanlama.
- Ortak dosyalar: `M_RisoSlab`, `RisoSlabSettings.asset`, `MovingPlatform.prefab`, shader'lar, kod.
- Asıl oda prefab'ları ve sahneler.

## Yeni dosyalar

Materyaller `Assets/Material/Platform/SakinBaski/` altında, hepsi `M_RisoSlab` kopyası:

Hepsinde ortak: `_TopRadiusMin`, `_TopRadiusFactor`, `_BottomRadiusFactor`, `_EdgeWobble`, `_GrainAmount`, `_PaperBlotch` = 0; `_PaperColor` #F6C78D, `_YellowInk` #F2C9A0, `_PinkInk` ve `_TealInk` beyaz, `_DotPitch` 0.9.

| Materyal | Farkı | Nerede |
|---|---|---|
| `M_SakinLevha` | `_MinLineWidth` 0.2, `_LineWidthFactor` 0, `_CleanTopFactor` 0 | 56: Mov1, Mov2 |
| `M_SakinMurekkep` | `_PaperColor` #140C1C, `_InkOpacity` 0, `_LineWidthFactor` 0 | 98: Mov1–4'ün kendi renderer'ı (çizgi tabanı) |
| `M_SakinTabla` | `_LineColor` = kâğıt rengi, `_MinLineWidth` 0, `_LineWidthFactor` 0, `_InkOpacity` 0 | 98: üst dolgu |
| `M_SakinAyak` | `_LineColor` = kâğıt rengi, `_MinLineWidth` 0, `_LineWidthFactor` 0, `_CleanTopFactor` 0.25 | 98: ayak dolguları |

`Assets/Scripts/New-Scripts/Platform/SO/RisoSlabSettings-Sakin.asset`: `RisoSlabSettings.asset` kopyası; yalnız iz renkleri değişir (`tealInk`, `yellowInk`, `pinkInk` sakin paletin turuncu/şeftali tonları). `RisoSlabVisual` ve `HalftoneTrailEmitter` bu kopyayı kullanır.

Oda kopyaları `Assets/Prefab/New/RoomDeneme/` altında: `RoomNew-98-Damga Sakin.prefab`, `RoomNew-56-Dev-Duvar Sakin.prefab` (`AssetDatabase.CopyAsset`; varyant bağı korunur).

## Oda 98

1. Mov1–4 `Square` renderer'ları `M_SakinMurekkep`, sıra -1.
2. Her `Square` altına yalnız görsel `Dolgu` çocuğu: aynı 1x1 sprite, sıra 0, collider ve script yok. Dünya boyu: üst 23.5 × 2.6 (ortada); ayaklar (genişlik − 0.4) × 3.6, 0.25 yukarıda. Dört parça tek silüet okunur, aralarında çizgi kalmaz.
3. `RisoSlabVisual.targetRenderer` = o parçanın `Dolgu`'su; oyuncu tepkisi görünen yüzeyde çalışır.
4. Dikenler: `M_SpikePathTight` + `SpikePathSettingsTight.asset`, `spikeHeight` 0.35, `spacing` 0.5, `coreThickness` 0.16 kalır. Öldüren bant öncekiyle aynı çıkmalı (önce 1 × 0.25; sonra oran ayardan). Aynı değilse dur ve bildir.

## Oda 56

1. Mov1, Mov2 renderer'ı `M_SakinLevha`. Ek çocuk yok.
2. Haz1–Haz7 **asit kalır** (tehlikenin türü değişmez). Yalnız ince şeritlerin (Haz1–Haz5) ezik `Core` görseli gizlenir. Haz8, Haz9'a dokunulmaz.

## Bitti sayılması için

- Asıl iki oda ile kopyaları karşılaştırılır: her `Collider2D`'nin türü, sınırı, noktaları, trigger ve etkin hali; hareket stratejilerinin alanları; Start/End konumları. Fark: 0.
- Ortak dosyalar ve asıl prefab'lar değişmedi; açık sahne temiz.
- İki oda için oyun kamerası (orto 12, CRT, gerçek arka plan) görüntüleri, hareketin iki ucunda.

## Açık

- Hareket hâlinde görünüm ve his: gamepad testi kullanıcıda.
- 56'da noktalar hâlâ geniş bir alanı kaplıyor; testte rahatsız ederse ilk ayar `_DotPitch` ya da `_InkOpacity`.
