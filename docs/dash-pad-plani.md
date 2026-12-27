# Dash'li pad zıplaması planı

*2026-12-25 · Durum (2026-12-26): mekanik (DP1), görsel (DP3) ve ses/titreşim (DP4) yazıldı; üç mekanik değeri kaldı; ses ve titreşim değerleri kulak ve gamepad testini bekliyor; oda kontrolü (DP5) ölçüldü: 16 temiz, 3 kestirme (7, 14, 23), 1 belirsiz (75); kullanıcı kararı: sorun yok, oda 14 zaten yeniden tasarlanacak, bkz. [`dash-pad-oda-kontrolu.md`](dash-pad-oda-kontrolu.md); son gamepad testi (DP6) açık · İlgili: [`systems/platforms.md`](systems/platforms.md) (Launch pad), [`systems/movement-core.md`](systems/movement-core.md), mockup: [`ui-research/bounce-pad/dash-ziplama.html`](ui-research/bounce-pad/dash-ziplama.html)*

## 1. Amaç

Kullanıcı (2026-12-25): karakter bounce pad'e doğru dash attığında daha hızlı zıplasın; bu zıplama normalden hem mekanik hem görsel olarak ayrılsın.

**Başarısızlık sayılır:** ek tuş gerekmesi; pad'in üstünden yatay geçerken istemeden güçlü zıplama; art arda yapınca yüksekliğin birikmesi; var olan bir odanın bu yolla atlanması.

**Kapsam dışı:** rakip hayalette ayrı efekt (bugünkü pad izini çizmeye devam eder), pad başına hız ayarı, bu mekaniği kullanan yeni oda.

## 2. Mekanik

| | Normal | Dash'li |
|---|---|---|
| Fırlatma hızı | `LaunchPadSpeed` 36 | 36 × `LaunchPadDashMultiplier` **1,25** = 45 |
| Düz pad'de tepe (mockup benzetimi) | 12,3 birim | 16,9 birim |
| Çarpma donması | yok | `LaunchPadDashFreeze` **0,05 sn** |
| Yenilenen haklar, yatay kilit, zıplama tutması | bugünkü | aynı |

Üç yeni değer `PlayerStatsSO`'ya girer. Yalnızca hızı artırıp yüksekliği 12'de tutmak denenmedi: hesapla tepeye varış ~0,03 sn kısalır, hissedilmez.

**Ne zaman dash'li sayılır** (ikisi birden):
1. Oyuncu `DashState`'te ya da dash'i kendi süresi dolarak en çok `LaunchPadDashGrace` (**0,1 sn**) önce bitti. Süre fizik adımında sayılır, hit-stop'ta azalmaz. Araya kanca, sapan, duvar, iniş ya da başka fırlatma girerse silinir.
2. Dash yönü pad'e bakıyor: `dot(dashYönü, −fırlatmaYönü) ≥ 0,5`. Düz pad'de aşağı ve çapraz aşağı sayılır, yatay sayılmaz. Çapraz, daire ve ters duran pad'lerde aynı kural çözülmüş fırlatma yönüyle çalışır.

**Hyper ile çakışma:** çapraz aşağı dash + zıplama pad'in üstünde hyper'a dönüşebilir, çünkü `LaunchPad` ile `PlayerController`'ın `FixedUpdate` sırası bugün belirtilmemiş. Pad önce çalışmalı: `LaunchPad`'e `[DefaultExecutionOrder(-10)]` (hareketli platformlar −100, yani yine onlardan sonra). Aynı kural super için de geçerli.

**Donma:** `HitStopEvents.RequestHitStop` doğrudan çağrılır. `FreezeForImpact()` kullanılmaz, ayrıca `HighImpact` titreşimi verir. Oyuncu durum ve hızını temasta alır, donma bitince hareket eder.

## 3. Görsel: B "Çift halka"

Bugünkü kaleydoskop patlaması aynen kalır, arkasından daha hızlı ve geniş ikinci dalga gelir.

**Bilinen ödün:** ilk ~0,1 sn normal zıplamaya benzer; pad'deki fark ikinci dalgayla gelir. Kullanıcı bunu bilerek seçti. Erken ayrımı donma, ezilme ve çerçeve taşır; başka pad efekti eklenmez.

Zaman sırası (0 = temas):

| Zaman | Ne olur |
|---|---|
| 0–0,05 sn | Donma. Pad ezilir (bugünkü 0,05 sn'lik ezilme buna denk gelir), karakter 1,4 × 0,6 ezilir, çerçeve kalınlaşır |
| 0,05 sn | Fırlatma. Karakter 0,5 × 1,5 uzar, birinci dalga çıkar |
| 0,14 sn | İkinci dalga çıkar (fırlatmadan 0,09 sn sonra) |

| Ayar | Birinci dalga (bugünkü) | İkinci dalga |
|---|---|---|
| Cephe hızı (birim/sn) | 5,082 | **9,5** |
| Simetri | notanın enstrümanından | **6** |
| Şiddet çarpanı | 1 | **1,25** |
| Cephe bandı çarpanı | 1 | **1,5** |
| Renk | nota rengi | aynı nota rengi |

- **Çerçeve:** vuruş kalınlığı 0,1506 → **0,24**; palet vuruş boyunca ters yöne, 2,2 kat hızlı döner. Dönüş açısı script'te biriktirilmeli; mockup'taki gibi çarpanı anında değiştirmek palette sıçrama yapar.
- **Karakter izi** (`LaunchPadDashTrail`, renkler `LaunchPadTrail` ile aynı):

| | `Seconds` | `HalfWidth` | `Spread` | `ToothLength` | `ToothDepth` | `CopyInterval` | `CopyLimit` |
|---|---|---|---|---|---|---|---|
| Bugün | 0,16 | 0,4875 | 1,1 | 1,975 | 0,233 | 0,3 | 2 |
| Dash'li | 0,24 | 0,6 | 1,2 | 1,975 | 0,284 | 0,1 | 4 |

- **Flaş güvenliği:** ikinci dalga `FlashLimiter`'dan ayrı izin alır. Yani bir dash'li zıplama saniyedeki iki tam flaşı doldurur, 1 sn içindeki sonraki pad kısık patlar.

**Ses ve titreşim** (öneri, kulak ve gamepad testiyle kesinleşir): aynı nota bir oktav üstten, ikinci dalgayla aynı anda bir kez daha çalar; titreşim yeni `LaunchPadDashProfile`'dan gelir, bugünkü `LaunchPadProfile`'dan güçlüdür. Oktav için `TryPlay` ikinci kez çağrılmaz (yeni nota seçer ve zinciri ilerletir); `BounceNotePlayerSO` verilen notayı `PitchMultiplier × 2` ile çalan ayrı bir yol sunar ve ses sınırına uyar.

## 4. Yapım yolu

- **Kural:** saf fonksiyon (dash yönü, fırlatma yönü, bitişten geçen süre → dash'li mi), `LaunchDirectionMath`'in yanında, EditMode testli.
- **Dash kaydı:** yön ve kalan tolerans `PlayerController`'da; `DashState.ExitDashSequence` yazar.
- **Havaya giriş:** `AirEntry.LaunchPad`'e `IsHyper` gibi bir bayrak eklenir. Yeni `AirEntryKind` açılmaz: seri zıplama, esneme ve iz bugün `LaunchPad` türüne bakıyor.
- **Olay:** `LaunchPad.Launched` dash'li olup olmadığını taşır; dinleyenler `LiquidLightPad` ve `LiquidLightBurst`.
- **İkinci dalga:** aynı shader ve script'le ikinci bir `Burst` çocuğu; script'e gecikme, "yalnız dash'li" ve sabit simetri alanı, shader'a bant çarpanı (varsayılan 1) eklenir. Eklenecek üç yer: `LaunchPad-LiquidLight` (üçgen ve daire bundan türer), `MovingLauncPad`, `WrappingLaunchPadManager Variant`. İki dalganın da başlangıcı donma kadar gecikir.
- **Editör:** pad seçiliyken yörünge gizmo'su dash'li yolu ikinci renkle çizer.
- Unity nesneleri `unity command eval` ile değiştirilir, `.unity` elle yazılmaz.

## 5. Adımlar

Sıra önemli: önce his, sonra görsel. Görevler `TASKS.md` Active listesinde (2026-12-25).

| Adım | İş | Bitti sayılması için |
|---|---|---|
| **DP1** #code | Mekanik, üç ayar, çalışma sırası, gizmo | Derleme temiz; aşağıdaki testler geçer |
| **DP2** #test | Mekaniğin gamepad testi | Kullanıcı 1,25, 0,1 sn ve 0,05 sn için karar verir |
| **DP3** #code | İkinci dalga, çerçeve, karakter ezilmesi ve izi | Oyun içi kareler mockup'la aynı anlarda karşılaştırılır |
| **DP4** #code | Oktav ve titreşim | Normal zıplamanın sesi ve titreşimi değişmez |
| **DP5** #level | Odalarda kestirme kontrolü | Aşağıdaki 19 oda için tek tek sonuç yazılır |
| **DP6** #test | Görsel, ses ve okunabilirlik testi | Kullanıcı gamepad ile dener |

**DP1 testleri**
- EditMode: aşağı ve çapraz dash sayılır, yatay ve yukarı sayılmaz; tolerans sınırı; 45° pad; ters duran pad.
- PlayMode: dash'li fırlatma 45, dash'siz 36; tolerans içinde ve dışında; dash sonrası kancaya tutunmak kaydı siler; çapraz dash + zıplama pad'de hyper vermez; üç kez art arda aynı tepe. Var olan H2 ve D2 pad testleri değişmeden geçer.
- Kod birleşmeden önce tam PlayMode paketi.

**DP5 odaları** (pad ya da pad taşıyan prefab içeren, 2026-12-25 taraması): 7, 11, 12, 13, 14, 15, 16, 20, 21, 22, 23, 54, 71, 72, 73, 74, 75, 76, 84. Ayrıca `RoomNew-GravityTest`. Kestirme bulunursa oda değiştirilir ya da kullanıcıya sorulur; pad'e özel hız eklenmez.

**Belgeler (DP1 ve DP3 ile):** `bozulmamali-davranislar.md`'ye yeni kural, `systems/platforms.md`, `systems/movement-core.md` (havaya giriş ve iz tabloları), `feel-notlari.md`, `ikili-kombinasyonlar.md`, `GDD.md` launch pad satırı.

## 6. Açık kalanlar

- Mekanik yazıldı (DP1). 1,25, 0,1 sn ve 0,05 sn 2026-12-26'da kullanıcı kararıyla kaldı.
- Görsel yazıldı (DP3); hissi ve okunabilirliği gamepad ile denenmedi (DP6).
- Ses ve titreşim yazıldı (DP4): oktav ikinci dalgayla çalar, `LaunchPadDashProfile` 0.16 sn, sol 0.9, sağ 0.65. Kulakla ve gamepad ile denenmedi (DP6).
- Mockup'ta zemin ve arka plan temsili, CRT filtresi yok; ikinci dalganın oyundaki okunabilirliği DP6'da görülür.
- Donma hareketli platformları ve tehlikeleri de durdurur (hit-stop'un bugünkü davranışı). Oda 12'nin akan pad'lerinde rahatsız edip etmediği için ayrıca sonuç bildirilmedi.
