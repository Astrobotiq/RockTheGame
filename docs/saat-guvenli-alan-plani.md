# Batan saat: güvenli tutunma alanı

*2026-12-09. Karar: **B, "dalga güvenli sınırda durur"**, dipte 2 tikte bir dalga. Task'lar `TASKS.md`'de GA1–GA3. Mockup: [`ui-research/saat-asit/guvenli-alan-mockup.html`](ui-research/saat-asit/guvenli-alan-mockup.html) (oda 27 arka planı, A/B/C ve şimdiki hal yan yana, sarkaç simülasyonlu).*

## Amaç

Saat asite doğru indikçe tik dalgası, oyuncunun **tutunup asılı kaldığında ölmeyeceği** alanı göstersin. Tutunma kuralı ve menzil değişmez; bu yalnızca bir gösterge.

## Hesap

İp boyu tutunulan andaki uzaklığa sabitlenir (`SwingingState.InitializePendulum`). Node'dan `d` uzakta tutunan oyuncunun sarkaçtaki en alçak noktası `node.y − d`. Bu yüzden güvenli alan yöne bağlı değil, bir **daire**:

```
güvenliYarıçap = clamp(node.y − asitÖlümÜstü − oyuncuYarıBoyu, 0, menzil)
```

- `asitÖlümÜstü`: saatin asidindeki `DeathZone` trigger collider'ının `bounds.max.y`. Görünen yüzey (`AcidReaction.SurfaceWorldY`) değil, öldüren sınır. Oda 27'de −3,1 (görünen yüzey ≈ −2,93).
- `oyuncuYarıBoyu`: oyuncunun DeathZone'a değen collider'ının yarı yüksekliği (bugün 1×1 kutu → 0,5). Bulunamazsa ayardaki yedek değer.
- Saatin altında asit yoksa (`ClockAcidSink` asit bulamadıysa) güvenli yarıçap = menzil, yani bugünkü davranış.
- Saat indikçe yarıçap iniş hızıyla (`dropDistance / duration`) küçülür.

"Güvenli" burada "asılı kalırsan ölmezsin" demek. Dipten önce bırakan oyuncu dairenin dışından da kurtulabilir; gösterge bilerek temkinli. Tutunduktan sonra da saat iner: dairenin içinden tutunan `(güvenliYarıçap − d) / iniş hızı` saniye sonra asite girer. Dalga her tikte biraz daha küçük çıktığı için bunun okunması bekleniyor (GA3'te bakılacak).

## B'nin davranışı

- Her tik dalgası menzile değil **güvenli yarıçapa** yayılır. Kenar kalınlaşması, parıltı ve J3 flaşı o sınırda olur.
- Yarıçap **canlı** okunur: dalga yayılırken saat inerse hedef de küçülür (her karede `_Radius` yazılır). Shader değişmez; bugün de `_Radius` × ease-out çiziyor.
- Güvenli yarıçap menzile eşit ya da büyükse dalga bugünküyle piksel piksel aynı.
- Güvenli yarıçap `minSafeRadius`'un (0,3) altındaysa yeni dalga atılmaz. Tutunma dalgası (J4, `Emit`) da bu kurala uyar. Yoldaki dalga hedefiyle birlikte küçülüp söner.
- Tik sesi, J1 kadran nabzı ve J2 geri tepme değişmez.
- **Bilinçli kayıp:** ölümcül ama tutunulabilir alan (güvenli yarıçap ile menzil arası) artık gösterilmez.

## Dipte ne olsun (karar 2026-12-09: 2 tikte bir dalga)

Bugün `ClockDrop` saat dibe varınca dalgaları susturuyor (`ClockRangePulse.Silenced`). B ile:

- Saat asitte duruyorsa güvenli yarıçap 0 olduğu için dalga zaten çıkmaz; susturmanın etkisi yok.
- Saat **asidin üstünde** duruyorsa güvenli alan sabit kalır ama hiç gösterilmez. Oda 27'de bu gerçek bir durum: 8 saatin 3'ü (GrandfatherA, GothicWood, Alarm) asidin üstünde duruyor, güvenli yarıçapları ≈ 3,3 / 3,8 / 4,3.

Karar: dipte susmak yerine **her 2. tikte** dalga atılır, yalnızca güvenli yarıçap `minSafeRadius`'tan büyükse (`ClockPulseSettings.bottomTickEvery` = 2). Asitte duran saat dalgasız kalır.

## Kod planı

- `ClockAcidMath.SafeGrabRadius(nodeY, deathTopY, playerHalfHeight, range)`: saf hesap, `ClockAcidMathTests`'e test (menzil üstü kırpılır, 0 altı 0, asit yokken menzil).
- `ClockAcidSink`: mevcut `Acid` aramasını kullanan `TryGetDeathTop(out float y)` (asidin `DeathZone` collider'ı). Yeni asit araması yazılmaz.
- `ClockRangePulse`: aynı kökteki `ClockAcidSink`'e isteğe bağlı referans; oyuncu yarı boyunu `Start`'ta zaten bulunan oyuncudan okur. `Draw` sabit `_range` yerine o anki güvenli yarıçapı yazar; `Emit` yarıçap `minSafeRadius` altındaysa dalga atmaz. Quad ölçeği menzile göre kalır.
- `ClockPulseSettingsSO`: `minSafeRadius` (0,3), `playerHalfHeightFallback` (0,5), `bottomTickEvery` (2, GA2).
- Kapsam dışı: çift kanca (yay fiziği, hesap uymaz), ters yerçekimi (asılma noktası node'un üstünde; formül normal yerçekimini varsayar, belgeye bilinen sınır olarak yazılır), editördeki `ClockDropPreview`'a güvenli yarıçap çizimi (istenirse ayrı iş).

## Task'lar

- **GA1 `#code` Güvenli yarıçap ve dalga.** Hesap + test, `TryGetDeathTop`, `ClockRangePulse`'ta canlı yarıçap ve `minSafeRadius`. **Bitti:** compile temiz, `ClockAcidMathTests` + `ClockPulseMathTests` yeşil; oda 27'de Play Mode çekimlerinde (Play'e girmeden önce kullanıcıya sor) dalga başta menzile, sonra güvenli yarıçapa yayılıyor, asitteki saatte dalga yok.
- **GA2 `#code` Dipte davranış ve belge.** `bottomTickEvery`: dipte ve güvenli yarıçap `minSafeRadius` üstündeyken her 2. tikte dalga. `systems/grapple.md` "Saat node'u", `systems/hazards.md` "Batan saat" ve tunable tabloları, "Son kod doğrulaması" tarihleri.
- **GA3 `#test` Güvenli alan gamepad testi.** Oda 27: küçülen dalga okunuyor mu; dalganın hemen içinden tutunup asılınca asite değmeden kalıyor mu, hemen dışından ölüyor mu; asidin üstünde duran üç saat dipte; CRT'de küçük halka; tutunduktan sonraki "kalan süre" hissediliyor mu. `feel-notlari.md`.
