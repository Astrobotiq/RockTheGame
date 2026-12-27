# Oda verisi ve toplu kurulum kuralları

Her `NN-ad.json` bir odanın ölçüsüdür. `NN` oda kimliğidir. Odayı kuran oturum ölçüyü buradan alır; HTML haritası yalnız resim içindir.

## Kurallar

- Yalnız yeni prefab'lara dokun: `Assets/Prefab/New/Room/RoomNew-<NN>-<Ad> Variant.prefab` (Ad ASCII). Var olan oda, sahne, script, ayar asset'i ve `TASKS.md` değişmez. Commit yok.
- Unity işi `unity command eval` ile. `.unity` ve `.prefab` elle yazılmaz. `NewScene` kaydedilmez, kirletilmez; önizleme sahnesinde kur (Kuyu, Eşik ve Peşinden'deki yol).
- Kullanıcı uyuyor. **Soru sorup bekleme.** Bir oda takılırsa onu atla, nedenini rapora yaz, sıradakine geç. Ölçüyü kendin değiştirme.
- JSON'u okuyan tek bir kurucu ve tek bir ölçücü yaz, her odada onları kullan; geçici dosyaların `Assets` dışında dursun.

## Koordinat

Sayılar odanın sol alt köşesine göredir. `yerel = (x − w/2, y − h/2)`. Dikdörtgen `[x, y, genişlik, yükseklik]`; x, y sol alt köşe. `a`, `b`, `c` merkezdir.

## Alanlar

| Alan | Kurulum |
|---|---|
| `w`, `h`, `id` | Kök `BoxCollider2D` size (w, h), offset 0; `Room.roomId` = id; `previousRoomId` = `prev` varsa o (0 da geçerli değerdir: halkayı kapatan oda), yoksa id − 1; başlık boş |
| `start` | `[x, zemin y]`: `Checkpoint1` merkezi (x, y + 1.5), `initialCheckpoint`. `cps` varsa ek checkpoint'ler aynı kuralla |
| `solid` | `Ground` Tilemap, `GymGround` karosu. Dikdörtgenler üst üste binebilir; birleşimlerini boya |
| `acid` | `Death/Acid.prefab`, merkez ve ölçek dikdörtgene göre; öldüren kutunun üstü `y + yükseklik`i geçmesin |
| `death` | Görünmez ölüm alanı: `Death/DeathArea.prefab`, `BoxCollider2D.size` ile boyutlandır (ölçek 1). Uçurum için odanın dibinin altında durur: `[0, -2.2, w, 2]` |
| `spikes` | `Death/SpikePath.prefab`, Duvar şekli, `style` = `Quartz`. `f` baktığı yön (R, L, U, D). R/L: yüz `x`, `y`den `len` kadar yukarı. U/D: yüz `y`, `x`ten `len` kadar sağa |
| `diken` | `sinir`: dikenin görüntüsü öldüren sınırda biter (`SpikePathSettingsFit`, `M_SpikePathFit`, boy 0,2). Yoksa dar görünüş (`...Tight`, boy 0,35). Collider ikisinde de aynı |
| `oneway` | `[x, üst yüz y, genişlik]`: `OneWayPlatform.prefab` |
| `haz` `box` | `Death/MovingDeath.prefab`, `Square` ölçeği (w, h). `b` yoksa durur (başlangıç = bitiş). `T` gidiş dönüş süresi, `ph` faz (sn) |
| `haz` `orb` | `Death/RotatingDeath Variant.prefab`'daki asit topu; merkez `c`, yarıçap `R`, top yarıçapı `r`, tur `T`, başlangıç açısı `ang`, `cw` 1 ise saat yönü, yoksa ters. Her `orb` tek toptur; prefab'ın fazla toplarını kapat |
| `mov` | Hep giden katı platform: `MovingPlatform-Transform Variant.prefab`, boyut (w, h). `a` = `b` ise duran katıdır |
| `trig` | Basınca kalkan platform: `TriggeredPlatformController` + `TransformPingPongStrategy` (örnek: `RoomNew-11 Variant`). `T` tam tur |
| `acc` (`mov`/`trig` içinde) | `T` yerine `[gidiş, bekleme, dönüş]` sn: `AcceleratingPingPongStrategy`, `jumpBoostMultiplier` 0 |
| `nodes` içinde `{trig, off}` | Node, `trig` dizisindeki o platformun çocuğudur; platform merkezine göre `off` kadar uzakta. Platformla birlikte gider |
| `tpads` | `[köşe x, köşe y, yön, kenar]`: `JumpPad/LaunchPad-LiquidLight-Triangle.prefab`. Dik köşe (x, y)'de. Yön 1: sağ yukarı atar, üçgen sağa ve yukarı uzanır; −1: aynası, sol yukarı atar. Algılama üçgeninin kenarı `kenar` olacak şekilde ölçekle. Kontrolde `transform.up` + `launchAngleOffset` ile atış yönünün 45° çapraz olduğunu ölç |
| `jars` | `Collectable/FairyJar.prefab` merkezi (yalnız dash kırar, yalnız sapan hakkını doldurur, ölene kadar kırık kalır) |
| `startSide`, `exitSide` | Oyuncunun girdiği ve çıktığı kenar; kurulumda değişiklik yapmaz |
| `zones` | `[x, y, genişlik, yükseklik, yön]`: `Gravity/GravityZone.prefab`, `BoxCollider2D.size` ile boyutlandır (ölçek 1). −1: yukarı, 1: aşağı. Altıncı değer 1 ise node çevirir (başlangıç yönü `yön`) |
| `nodes` içinde `{p, turn}` | Tam tur node'u, merkez `p`. `flip`: `Node-GravityFlip.prefab`, `zone` alanı odanın çevrilen bölgesi. `door`: `Node-EventTrigger.prefab`, `OnRotationCompleted` kalıcı dinleyicileri `open` listesindeki `tdoors` için `RoomDoor.Open()`, `close` listesindekiler için `RoomDoor.Close()` (örnek: `RoomNew-17 Variant`). Parametresiz sürümleri bağla. `FullRotationNode.restrictionMode` instance üzerinde `OncePerConnection` (0) olmalı: prefab varsayılanı ömürde bir kez, `tdoors` ise ölünce sıfırlanmıyor; varsayılanla oyuncu kilitlenir |
| `tdoors` | `[x, y, genişlik, yükseklik, açık başlar]`: `Door.prefab`, anahtarsız; son değer `startOpen`. `RoomKeyManager`'a bağlanmaz |
| `cpads` | `[x, y, r]`: `JumpPad/LaunchPad-LiquidLight-Circle.prefab`, merkez ve yarıçap; dışa doğru atar |
| `swap` | `a` ve `b`: `Platforms/SwapBlock/SwapBlockPair.prefab`'ın dolu ve boş çerçevesi (sol alt köşe, genişlik, yükseklik). `cols`/`rows` = boyut / `cellSize`. `a` dolu başlar |
| `wrap` | Akan bant: `Platforms/PlatformWrapper/WrappingPlatformManager.prefab`; `pad` 1 ise `WrappingLaunchPadManager Variant.prefab`. `leftBound` = `a`, `rightBound` = `b` (merkez), `minSpeed` = `maxSpeed` = `v`. `n` parça, boyut (w, h), başlangıç merkezleri `a + (b − a) · i / n`. Parçalar oda 15'teki gibi stratejisiz `PlatformController`; pedli bantta ped üst yüzü `merkez y + h/2`, yukarı atar |
| `nodes` içinde `{p, spin}` | Spiral, merkez `p`. `Node/Node-Spiral.prefab`; `rev` 1 ise `Node-SpiralReversing.prefab`. `spin` 1: saat yönünün tersi (`CounterClockwise`), −1: saat yönü. `targetSpeed` prefab değeri |
| `sun`, `sunAt` | `Clockwork/ClockworkSun.prefab`, odanın çocuğu. `RoomSunTimer.daySeconds` = `sun`; `sunAt` = `[x, y, eşit ölçek]` kök noktası |
| `gecit` | Ek kapı ağzı `[kenar, y]`; yalnız `rwall` hesabı içindir, kurma |
| `bagla`, `plan`, `planPrev` | Dizilim ve plan metni; kurma |
| `brk` | `SegmentedBreakablePlatform.prefab`, `n` blok, sol kenar `x`, üst yüz `y`, prefab gecikmeleri |
| `pads` | `[x, zemin y, genişlik]`: `JumpPad/LaunchPad-LiquidLight.prefab`, yukarı atar, zemine oturur |
| `nodes` | `Node/Node-Normal.prefab` merkezleri |
| `keys`, `door` | `Collectable-Keyshard` merkezleri, `Door.prefab` dikdörtgeni, `RoomKeyManager` (`Open`) hepsine bağlı |
| `star` | `Collectable-Star.prefab` merkezi |
| `shards` | Yıldız parçalarının merkezleri (oda 15, 14, 17, 26). Yalnız haritada gösterilir; `kur.cs` kurmuyor |
| `rwall` | `RoomExitMarker`, mod `Wall`, kutu dikdörtgene göre. **Yeni odada kullanma** (kullanıcı kararı, 2026-12-26): açık tavan açık kalır, tavana değen duvar sınırın 6 birim üstüne uzar ve tepesini diken sarar, yan duvar gerçek zemindir, üstte başka oda varsa tavan zeminle kapanır |
| `durum` | `taslak`: tasarımcı yazdı, henüz yargılanmadı. `hazir`: DENENMEYE HAZIR aldı. Çizim tahtası gösterir; kurma |
| `yol`, `yolY`, `wr`, `exit` | Çözücü içindir, kurma |

Dinamik objeler `DynamicContent` altındadır, `Checkpoint`'ler dahil. Şablonun örnek node'ları silinir.

## Kontrol

Kaydettikten sonra prefab'ı yeniden açıp ölç, farkı 0,05'ten büyük olan her şeyi yaz: oda kutusu ve kimlik; `Ground` hücreleri (eksik ve fazla 0); her objenin collider sınırı; hareketlilerin iki ucu, süresi, fazı; diken stili ve yüzü; anahtar-kapı bağı; checkpoint bağı; eksik script ya da prefab bağlantısı 0.

- `cift`: 1 ise odada çift kanca kullanılır. Yalnız çözücü içindir, prefab kurulurken yok sayılır.
