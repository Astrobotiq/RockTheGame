# Eşik: kurulum listesi

Oda planı: [`oda-planlari-10-ziplama.html`](oda-planlari-10-ziplama.html) → 0. Eşik. Oda 32'nin sağına, Peşinden'in soluna girer. Ölçüler buradan alınır, haritadan okunmaz.

**Olay:** Oyuncu yüzen bloğun altından girer, asit tavana giren asansöre biner, tavana varmadan sağ kıyıya atlar. Yıldız isteyen Oda 32'nin yüzen bloğuna tırmanır ve aynı asansörü asit tavanın üstünde yakalar.

**Bitti demek:** "Kontrol" bölümünün her satırı gerçek çıktısıyla raporlandı. Hisse geliştirici karar verir.

## Kurallar

- Yalnız yeni prefab'a dokun: `Assets/Prefab/New/Room/RoomNew-46-Esik Variant.prefab`. Başka oda (Oda 32 dahil), sahne, script ve ayar asset'i değişmez.
- Unity işi `unity command eval` ile yapılır. `.unity` ve `.prefab` elle yazılmaz.
- Play Mode'a girmeden, sahne açmadan ve sahne kaydetmeden önce sor.
- Listede olmayan bir şey gerekirse sor. Ölçü tutmuyorsa ölçüyü değiştirme, raporla.
- Commit atma. `TASKS.md`'ye dokunma.

## Koordinatlar

- Sayılar odanın **sol alt köşesine** göredir, birim 1 karo. Oda 52 × 38, kökü ortada: `yerel = (x − 26, y − 19)`.
- Oda 32'nin yerel koordinatından çeviri: `x = x32 − 49`, `y = y32 + 9`.
- Oda 32'nin bu odada kullanılan karoları: yüzen blok `x 1–6, y 10–28`; giriş zemini `x 0–9, y 0–4` (üst yüzü y 4). **Bunlar yeni odaya boyanmaz**, Oda 32'de kalır.

## 1. Oda prefab'ı

`RoomNew.prefab`'dan variant; önizleme sahnesinde kur, `PrefabUtility.SaveAsPrefabAsset` ile kaydet.

| Ne | Değer |
|---|---|
| Kök | (0, 0, 0), ölçek 1 |
| Kökteki `BoxCollider2D` | size (52, 38), offset (0, 0) |
| `Room.roomId` | 46 (2026-12-24'te boştu; kurmadan önce yeniden bak). 33 dolu: `RoomNew-SwingGear` |
| `Room.previousRoomId` | 32 (kimlikler ardışık olmadığı için elle) |
| `Room.roomTitle` | boş |
| `DynamicContent` örnekleri | `Grid` ve iki `Checkpoint` kalır, ötekiler silinir |
| `Checkpoint1` | merkez (3, 5.5); `Room.initialCheckpoint` buna bağlı |
| `Checkpoint2` | merkez (3.5, 29.5); yüzen bloğun tepesi, yıldız denemesinin başı |

## 2. Oda 32'nin sınırı

**Dokunma.** Bu kutu kameranın da sınırı; küçültmek Oda 32'nin görüşünü daraltır. İlk sürüm sağ kenarı 50'ye çekiyordu, geliştirici geri aldı ve sınırı kendisi ayarlıyor.

## 3. Zemin

Tilemap `Ground`, öteki odaların kullandığı `GymGround` karosu. Toplam 590 hücre.

| Parça | x | y |
|---|---|---|
| Sol kıyı | 9–14 | 0–4 |
| Sağ kıyı | 30–52 | 0–12 |
| Yıldız bloğu | 34–44 | 18–31 |
| Sağ duvar | 48–52 | 18–36 |
| Tavan | 0–52 | 36–38 |

Boş kalanlar: çıkış `x 52, y 12–18`; baca `x 44–48, y 18–36`.

## 4. Asit

| Obje | Prefab | Yer |
|---|---|---|
| `Pool` | `Death/Acid.prefab` | merkez (22, 1.5), kök ölçeği (16, 3) |
| `AcidCeiling` | `Death/MovingDeath.prefab` | merkez (23, 19); `Square` ölçeği (22, 2), yani x 12–34, y 18–20 |

`AcidCeiling` durur: `StartPos` ve `EndPos` aynı yerde, (23, 19).

## 5. Asansör ve tente

| Obje | Prefab | Değer |
|---|---|---|
| `Lift` | `Platforms/MovingPlatform-Transform Variant.prefab` | genişlik 3, kalınlık prefab'daki gibi; merkez x 22; **üst yüzü** başta y 4.5, sonda y 27; basınca kalkar (`TriggeredPlatformController` + `AcceleratingPingPongStrategy`): 4,5 sn çıkış, 2 sn bekleme, 3,5 sn iniş, `jumpBoostMultiplier` 0 |
| `Awning` | `Platforms/OneWayPlatform/OneWayPlatform.prefab` | x 6–9, üst yüzü y 12 |

Asansör asit tavanın içinden geçer. Bu bilerek böyledir: platform zarar görmez, üstündeki oyuncu ölür.

## 6. Dikenler

`Death/SpikePath.prefab`, Şekil = Duvar, boy 1, aralık 0.6, **`style` = `SpikeStyle.Quartz`** (prefab `Soft` gelir). `SpikeSurfaceEditing.Create` ile ekle, `style`, `surfaceStart`, `surfaceEnd`'i yaz, `Rebuild()` çağır.

| Diken | Yüz | y | Bakış |
|---|---|---|---|
| Yıldız bloğu sol | x = 34 | 20–30 | sola |
| Baca sol | x = 44 | 18–28 | sağa |
| Baca sağ | x = 48 | 18–28 | sola |

İlki bloğa sağ kıyıdan tırmanmayı, öteki ikisi bacadan yukarı çıkmayı kapatır.

## 7. Yıldız

`Collectable/Collectable-Star.prefab`, `DynamicContent` altında, merkez (39, 32.5).

## 8. Kontrol

| Kontrol | Beklenen |
|---|---|
| Yeni oda sınırı | size (52, 38), offset (0, 0), `roomId` 46, `previousRoomId` 32 |
| `Ground` hücreleri | tabloyla birebir, 590 |
| `Lift` üst yüzü | başta 4.5, sonda 27; genişlik 3; basınca kalkar (`TriggeredPlatformController` + `AcceleratingPingPongStrategy`): 4,5 sn çıkış, 2 sn bekleme, 3,5 sn iniş, `jumpBoostMultiplier` 0 |
| `AcidCeiling` collider'ı | x 12–34, y 18–20; başlangıç ve bitiş aynı |
| `Pool` | x 14–30, üstü y 3'ü geçmiyor |
| Dikenler | üçü de `Quartz`, doğru yüzde, çıkıntı en çok 0.45 |
| Checkpoint | iki tane, `initialCheckpoint` = `Checkpoint1` |
| Eksik script ya da prefab bağlantısı | 0 |

## 9. Geliştiriciye kalanlar

1. Odayı `NewScene`'e koy. Oda 32 bugün (1062, 201)'de; Eşik'in kökü **(1137, 211)** olur.
2. Peşinden kurulunca giriş zemini Eşik'in çıkış zeminiyle (y 12, dünya y 204) aynı yükseklikte olmalı.
3. `Rock The Game → Oda bağlantılarını denetle`'yi çalıştır.
4. Gamepad'le oyna. Ayar yerleri:
   - Yarış kolay ya da zor: `endDelay` 2 sn'yi kısalt ya da uzat.
   - Asansörü yukarıda yakalamak kolay ama yıldıza geçiş zor: yıldız bloğunu 31'den 30'a indir (aralık 1,1 sn → 1,5 sn).
   - Bacada dikene çok değiliyor: dikenleri 18–24'e kısalt.

## Dayanak ölçüler (hesaplandı, oynanmadı)

| Geçiş | Pay |
|---|---|
| **Aşağıdaki asansör satırları eskidir** (2026-12-25'e kadar hep gidip gelen, `period` 7) | Yeni: basıştan tepeye en hızlı bulunan yol 4,3 sn, asansör 6,5. sn'ye kadar tepede |
| Sol kıyı → asansör, dash'siz | 7 sn'de 1,0 sn |
| Sol kıyı → asansör, dash ile | 7 sn'de 2,8 sn |
| Asansör → sağ kıyı, dash'siz | 1,8 sn |
| Bloğun tepesi → üstteki asansör | 7 sn'de 2,8 sn |
| Asansörün asit tavanın üstünde kaldığı süre | 2,2 sn |
| Üstteki asansör → yıldız bloğu | bu sürenin 1,1 sn'si |
| Tenteden bloğun tepesine tırmanma | yaklaşık 12 birim, dayanıklılığın %76'sı |

Asansörün hızının zıplamaya kattığı itme hesaba girmedi; yukarı giderken zıplamak gerçekte daha yükseğe çıkarabilir.
