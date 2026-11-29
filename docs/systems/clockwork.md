# Çarklı güneş makinesi ve güneş saati

Son kod doğrulaması: 2026-11-29

Görsel kaynak (onaylanan maket): [`../ui-research/carkli-gunes.html`](../ui-research/carkli-gunes.html), "Da Vinci çizimi" açık hali.

## Tasarım niyeti

Arka planda bir makineye bağlı güneş **odanın süresini gösterir**: oyuncu odaya girince ya da oda sıfırlanınca güneş soldan doğar; batana kadar odadan çıkılmazsa oyuncu ölür ve baştan başlar. Eski Da Vinci çizimi gibi: mürekkep, opak dolgu, solak taraması. Collider yok.

Göz sırası: **güneş canlı, makine geride.** Çarklar, gövde ve kol oyuncunun dikkatini dağıtmasın diye arka plan tonuna yaklaştırılır; saydamlaşmaz, opak kalır.

- `M_Clockwork` (çarklar, gövde, kol): `_Calm` = **0,45**. 0 = tam koyu mürekkep, 1 = düz parşömen tonu. Gölge, tarama ve pergel izleri de bu oranda geri çekilir. `_Haze` yaklaşılan ton.
- `M_ClockworkSun` (güneş diski, ışınlar, parşömen): `_Calm` = 0.
- Kol quad'ı `sizePx` = 418 × 24 (kiriş 14 px kalınlığında).

## Bir seviyeye koyma

Güneş birçok seviyede kullanılacak; hiçbir parçası belli bir odaya bağlı değil. Şu an `NewScene`'de instance yok.

1. Prefab'ı odanın **çocuğu** olarak ekle (en güveniliri; sahne köküne konursa kök noktası oda sınırının içinde olmalı).
2. Kökü yerleştir ve eşit ölçekle. Gökyüzü ya da gövde odaya yetmiyorsa o instance'ta `Parchment` / `Body` quad'ının `sizePx` değerini değiştir.
3. `RoomSunTimer.daySeconds` ile bu seviyenin süresini ver.
4. Odaya giren kapıların `associatedCheckpoint`'i atanmış olmalı; yoksa oyuncu oda dışında doğar ama saat işlemeye devam eder.

Her instance kendi saatini tutar. Işık yalnız o anki odanın güneşinden gelir; güneşli odadan güneşli odaya geçişte sönüp yanmadan devredilir. Her makine `SortingGroup` ile tek parça çizilir, iki komşu makinenin parçaları birbirine karışmaz.

## Nasıl çalışır

- `Assets/Prefab/New/Clockwork/ClockworkSun.prefab`'ı odaya sürükle. Kök nokta ana çarkın milidir (güneşin ufku da orası).
- Boyut yaklaşık 22,8 × 14,1 birim (bir ekran eni). Kökü eşit oranda ölçeklemek çizgileri de ölçekler. Kökü döndürme: güneşin ufuk kırpması dünya y'sine göre.
- `ClockworkMachine` çarkları ve iki ışın katmanını `Time.time`'dan sürer (pause'da durur). Güneşin doğuş-batış konumunu dışarıdan alır (`SetSunProgress`, 0 = doğuş, 1 = batış).

## Gökyüzü

Parşömen gökyüzüdür. Rengi güneşin yüksekliğine (kol açısının sinüsü) göre `ClockworkMath.SkyColor` ile değişir: 0,5 ve üstü gündüz, 0 (ufuk) alacakaranlık, -0,4 gece. 30 saniyelik turda yaklaşık son çeyrekte turunculaşır, son 3 saniyede kararır. Oda henüz oynanmıyorken güneş doğuşta olduğu için gökyüzü turuncudur.

Çarklar, gövde ve kol aynı tonla çarpılır (`_Ambient`); güneşin kendisi canlı kalır. Seviye arka planı (kameraya bağlı quad) ve oda objeleri etkilenmez.

## Güneş ışığı (`RoomSunLight`, prefab kökünde)

- İki URP 2D ışığı: `Sun/Head/SunLight` (sıcak nokta ışığı, güneşle gider, ufkun altında söner) ve `AmbientLight` (global; gökyüzü tonuna `dimAmount` kadar uyar). Gölge yok.
- Prefab'da ışıklar **kapalıdır**; yalnız oyuncu güneşin odasındayken açılır, `fadeSeconds` içinde söner. Kapalıyken sahnede hiç ışık kalmadığı için diğer odalar eskisi gibi çizilir. Edit Mode'da ışık görünmez.
- Işık alanlar yalnız `Sprite-Lit-Default` kullanan sprite ve tilemap'ler. Özel shader'lılar (karakter, asit, bounce pad, riso bloklar, çiçekler, makinenin kendisi) parlak kalır.
- `RoomSunLight`'ı kapatmak ışığı tamamen kaldırır; saat ve gökyüzü çalışmaya devam eder.
- Sahneye başka bir global `Light2D` eklenirse bununla çakışır (sorting layer başına tek global ışık).

## Güneş saati (`RoomSunTimer`, prefab kökünde)

- Oda: `room` alanı; boşsa üst objedeki `Room`, o da yoksa `RoomBounds`'u makinenin kök noktasını içeren oda. Bulunamazsa uyarı verip kapanır.
- Yalnız oda şu anki odayken (`Room.IsCurrent`) **ve kontrol oyuncudayken** sayar: ölüm, respawn, oda geçişi, hitstop, balon cezası ve pause'da bekler. `timeScale` yavaşlarsa (swing tutorial) güneş de yavaşlar.
- Güneş batınca `PlayerHealth.Kill()`. Her ölümde (sebebi ne olursa olsun) iris kapalıyken doğuşa döner (`IResettable`).
- Odadan çıkmak başarı sayılır; süre sıfırlanır. Geri girince yeniden doğuştan başlar (girilen kapıdan geri çıkmak da sıfırlar).
- Saf mantık `SunClock`, testi `Assets/Tests/EditMode/SunClockTests.cs`.
- Makineyi yalnız dekor olarak kullanmak için `RoomSunTimer`'ı kapat; güneş doğuşta durur (gündüz rengi için `skyReacts`'i de kapat).
- `ClockworkGear` yalnız diş sayısını, kol sayısını, süren çarkı, bağlantı türünü (dişli / aynı mil) ve yönü bilir; yarıçap, konum, hız ve diş hizası hesaplanır. Süren çarkla aynı parent altında olmalı.
- **Yeni çark:** bir çarkı çoğalt, `driver` ve `directionDegrees` ver, `ClockworkMachine.gears` listesine ekle (listede olmayan çark dönmez). Sorting order'ını elle ver.
- Her parça `ClockworkQuad` + tek shader (`Assets/Shader/Clockwork.shader`, materyaller `M_Clockwork` ve `M_ClockworkSun`). Ölçüler maket pikselidir (720 px = 12,8 birim).
- Kökte `SortingGroup` (`Background`, -100). Grup içi sıra: parşömen -100, kol -92, gövde -80, çarklar -70…-65, **güneş -64…-62 (çarkların önünde)**; kol çarkların arkasında kalır. Hepsi seviye arka planının önünde, oynanışın arkasında.
- `Parchment` çocuğu kapatılırsa makine doğrudan seviye arka planının üstünde durur.

## Tunable'lar (prefab'daki değerler)

`RoomSunTimer`:

| Alan | Değer | Ne yapar |
|---|---|---|
| `daySeconds` | 30 | Doğuştan batışa süre; oda başına instance üzerinde değiştirilir |
| `room` | boş | Süresi tutulan oda (boşsa kendisi bulur) |

`RoomSunLight`:

| Alan | Değer | Ne yapar |
|---|---|---|
| `dimAmount` | 0,3 | Genel tonun gökyüzüne uyma payı (batışta en fazla %20 kadar kararır) |
| `sunIntensity` | 0,45 | Güneş ışığının şiddeti |
| `sunRadiusPx` | 720 | Erim, maket pikseli (2,66 ölçekte ≈ 34 birim) |
| `fadeSeconds` | 0,5 | Odaya girip çıkarken açılma/kapanma |

`ClockworkMachine`:

| Alan | Değer | Ne yapar |
|---|---|---|
| `gearDegreesPerSecond` | 27 | Ana çarkın hızı |
| `tickMode` | kapalı | Çarklar saat gibi diş diş atlar |
| `sunriseDegrees` | 180 | Doğuşta kolun açısı (sol ufuk, disk yarı görünür) |
| `sunsetDegrees` | -18 | Batışta kolun açısı (ışınlar da ufkun altında) |
| `previewProgress` | 0,25 | Yalnız Edit Mode: 0 doğuş, 1 batış |
| `skyReacts` | açık | Kapalıysa parşömen hep gündüz renginde |
| `daySky` / `duskSky` / `nightSky` | (240,228,196) / (226,128,94) / (38,36,66) | Gökyüzü tonları; `daySky` parşömenin kendi rengi olmalı |

`ClockworkSun.armLengthPx` = 410 (kol quad'ının boyu 418; uzunluğu değiştirirsen `Arm`'ın `sizePx.x`'ini de 8 fazlasına getir).

## Kod yolları

- `Assets/Scripts/New-Scripts/Clockwork/`: `ClockworkMath` (saf hesap), `ClockworkQuad`, `ClockworkGear`, `ClockworkSun`, `ClockworkMachine`, `SunClock`, `RoomSunTimer`, `RoomSunLight`
- `Assets/Tests/EditMode/ClockworkMathTests.cs`

## Bilinen kenar durumlar

- Güneş çarkların önünde ama ufukta (gövdenin üst kirişi hizasında) düz bir çizgiyle kesilir; çarkların üstünden geçerken de.
- İki güneşli komşu odanın parşömenleri üst üste binerse biri diğerini örter.
- Makine dünyaya sabit, kamerayla gitmiyor: büyük odada güneş ekran dışında kalabilir.
- Süreli odada kapı checkpoint'i dışında ara checkpoint olursa, ölünce oradan **tam süreyle** devam edilir.
- Batışa yaklaşırken uyarı (ses, yanıp sönme) yok.
- Gamepad ve CRT filtresiyle henüz bakılmadı; ince pergel ve tarama çizgileri CRT'de titreyebilir.
- `gears` listesinin ilk elemanı ana çark olmalı (tık tık adımı onun diş sayısından).
