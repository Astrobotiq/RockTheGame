# Peşinden: kurulum listesi

Oda planı: [`oda-planlari-10-ziplama.html`](oda-planlari-10-ziplama.html) → 1. Peşinden. Eşik'in sağına, Kuyu'nun soluna girer. Ölçüler buradan alınır, haritadan okunmaz.

**Olay:** Oyuncu soldan girer, bacada inip çıkan asit küpünün geçmesini bekler, arkasından sağ duvara tırmanır, küp dönmeden oyuğa saklanır. İki oyuktan sonra üstteki koridordan sağa çıkar.

**Bitti demek:** "Kontrol" bölümünün her satırı gerçek çıktısıyla raporlandı. Hisse geliştirici karar verir.

## Kurallar

- Yalnız yeni prefab'a dokun: `Assets/Prefab/New/Room/RoomNew-47-Pesinden Variant.prefab`. Var olan oda (32, Eşik ve Kuyu dahil), sahne, script ve ayar asset'i değişmez.
- Unity işi `unity command eval` ile yapılır. `.unity` ve `.prefab` elle yazılmaz.
- Play Mode'a girmeden, sahne açmadan ve sahne kaydetmeden önce sor.
- Listede olmayan bir şey gerekirse sor. Ölçü tutmuyorsa ölçüyü değiştirme, raporla.
- Commit atma. `TASKS.md`'ye dokunma.

## Koordinatlar

Sayılar odanın **sol alt köşesine** göredir, birim 1 karo. Oda 44 × 36, kökü ortada: `yerel = (x − 22, y − 18)`.

## 1. Oda prefab'ı

`RoomNew.prefab`'dan variant; önizleme sahnesinde kur, `PrefabUtility.SaveAsPrefabAsset` ile kaydet.

| Ne | Değer |
|---|---|
| Kök | (0, 0, 0), ölçek 1 |
| Kökteki `BoxCollider2D` | size (44, 36), offset (0, 0) |
| `Room.roomId` | 47 (2026-12-24'te boştu; kurmadan önce yeniden bak) |
| `Room.previousRoomId` | 46 (Eşik) |
| `Room.roomTitle` | boş |
| `DynamicContent` örnekleri | `Grid` ve bir `Checkpoint` kalır, ötekiler silinir |
| `Checkpoint1` | merkez (5, 5.5); `Room.initialCheckpoint` buna bağlı |

## 2. Zemin

Tilemap `Ground`, `GymGround` karosu. Toplam 1258 hücre; parçalar üst üste binmez.

| Parça | x | y |
|---|---|---|
| Taban | 0–44 | 0–4 |
| Sol blok | 0–16 | 8–34 |
| Tavan | 0–22 | 34–36 |
| Sağ blok, 1. oyuğun altı | 22–44 | 4–11 |
| 1. oyuğun arkası | 26–44 | 11–13 |
| İki oyuğun arası | 22–44 | 13–18 |
| 2. oyuğun arkası | 26–44 | 18–20 |
| Çıkışın altı | 22–44 | 20–24 |
| Çıkışın üstü | 22–44 | 27–36 |

Boş kalanlar: giriş `x 0–16, y 4–8`; baca `x 16–22, y 4–34`; oyuklar `x 22–26, y 11–13` ve `y 18–20`; çıkış koridoru `x 22–44, y 24–27`.

## 3. Asit küpü

`Death/MovingDeath.prefab`, adı `Chaser`.

| Ne | Değer |
|---|---|
| `Square` ölçeği | (2.4, 2.4) |
| Başlangıç merkezi | (20.4, 5.2) |
| Bitiş merkezi | (20.4, 28) |
| `period` | 3.8 (gidiş dönüş), `phaseOffset` 0 |

Küp x 19.2–21.6 arasını kaplar; oyuklara girmez.

## 4. Diken

`Death/SpikePath.prefab`, Şekil = Duvar, boy 1, aralık 0.6, **`style` = `SpikeStyle.Quartz`** (prefab `Soft` gelir). `SpikeSurfaceEditing.Create` ile ekle, `style`, `surfaceStart`, `surfaceEnd`'i yaz, `Rebuild()` çağır.

| Diken | Yüz | y | Bakış |
|---|---|---|---|
| Sol duvar | x = 16 | 8–34 | sağa |

## 5. Kontrol

| Kontrol | Beklenen |
|---|---|
| Oda sınırı | size (44, 36), offset (0, 0), `roomId` 47, `previousRoomId` 46 |
| `Ground` hücreleri | tabloyla birebir, 1258 |
| `Chaser` | 2.4 × 2.4, merkez y 5.2 → 28, x 20.4; `period` 3.8 |
| Diken | `Quartz`, x = 16, y 8–34, çıkıntı en çok 0.45 |
| Checkpoint | bir tane, `initialCheckpoint` ona bağlı |
| Eksik script ya da prefab bağlantısı | 0 |

## 6. Geliştiriciye kalanlar

1. Odayı `NewScene`'e, Eşik'in sağına koy. Kökü Eşik'in köküne göre **(+47, +7)**: giriş zemini Eşik'in çıkış zeminiyle aynı hizaya gelir, iki oda 1 birim üst üste biner. (Eşik'in sağ ya da alt sınırı değiştiyse hizayı zemine göre kur.)
2. Kuyu'yu bunun sağına koyunca Kuyu'nun `Room.previousRoomId`'sini 47 yap.
3. `Rock The Game → Oda bağlantılarını denetle`'yi çalıştır.
4. Gamepad'le oyna. Son geçiş zorsa `period` 3.8 → 4. Daha yavaşında oyuklara hiç girmeden çıkılabilir.

## Dayanak ölçüler (hesaplandı, oynanmadı)

| Geçiş | Küp geçtikten sonra pay |
|---|---|
| Zemin → 1. oyuk (7 birim) | tırmanarak 2,3 sn |
| 1. → 2. oyuk (7 birim) | tırmanarak 1,1 sn |
| 2. oyuk → çıkış (6 birim) | tırmanarak 0,2 sn, yukarı dash ile 0,6 sn |
| Zeminden doğrudan çıkışa, dash ile | yetişmez, 0,2 sn eksik |

Oyuktan çıkıp duvara dönmek yaklaşık 0,1 sn daha yer; tabloya eklenmedi.
