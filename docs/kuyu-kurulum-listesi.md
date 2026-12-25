# Kuyu: kurulum listesi

Oda planı: [`oda-planlari-10-ziplama.html`](oda-planlari-10-ziplama.html) → 2. Kuyu. Bu dosya odayı kuracak modele yazıldı. Ölçüler buradan alınır, haritadan okunmaz.

**Olay:** Oyuncu sol üstten girer, kuyunun duvarlarından kayarak iner, üç anahtar parçasını sırayla alır, dipteki kapıdan sağa çıkar.

**Bitti demek:** aşağıdaki "Kontrol" bölümünün her satırı gerçek çıktısıyla raporlandı. Odanın iyi hissettirip hissettirmediğine geliştirici karar verir.

## Kurallar

- Yalnız yeni oda prefab'ına dokun: `Assets/Prefab/New/Room/RoomNew-45-Kuyu Variant.prefab`. Var olan oda, sahne, script ve ayar asset'lerini değiştirme.
- Bütün Unity işi `unity command eval` ile yapılır. `.unity` ve `.prefab` dosyasını elle yazma.
- Editor geliştiricinin canlı oturumu. Play Mode'a girmeden, sahne açmadan ve sahne kaydetmeden önce sor.
- Zemini geliştirici boyar. 2. adımdan sonra dur ve bekle.
- Listede olmayan bir şey gerekiyorsa ekleme, sor. Ölçü tutmuyorsa ölçüyü değiştirme, raporla.
- Commit atma. `TASKS.md`'ye dokunma.

## Koordinatlar

- Aşağıdaki bütün sayılar odanın **sol alt köşesine** göredir, birim 1 karo.
- Oda 44 × 38. Oda kökü tam ortadadır: `yerel = (x − 22, y − 19)`.
- Dikdörtgenler `x aralığı, y aralığı` olarak yazılır; `x 0–15` karo 0'dan 14'e kadar 15 karodur.

## 1. Oda prefab'ı

`Assets/Prefab/New/Room/RoomNew.prefab`'dan variant. `RoomCreator` komşu oda istediği için kullanılmaz; prefab'ı önizleme sahnesinde (`EditorSceneManager.NewPreviewScene`) kur, `PrefabUtility.SaveAsPrefabAsset` ile kaydet, önizleme sahnesini kapat.

| Ne | Değer |
|---|---|
| Kök konumu | (0, 0, 0), ölçek 1 |
| Kökteki `BoxCollider2D` (oda sınırı) | size (44, 38), offset (0, 0) |
| `Room.roomId` | 45 (2026-12-24'te boştu; kurmadan önce yeniden bak) |
| `Room.roomTitle` | boş bırak, geliştirici yazar |
| `DynamicContent` içindeki örnekler | `Grid` ve bir `Checkpoint` kalır, ötekiler silinir (`RoomCreator.StripSamples` ile aynı kural) |
| `Checkpoint` | merkez (5, 29.5); `Room.initialCheckpoint` buna bağlı |

Checkpoint kutusu 3 × 3; bu yükseklikte altı zemine değer.

## 2. Zemin (geliştirici boyar)

Tilemap: `Ground`. Boyanacak dikdörtgenler:

| Parça | x | y |
|---|---|---|
| Taban | 0–44 | 0–4 |
| Sol blok (üstü giriş rafı) | 0–15 | 4–28 |
| Sağ blok | 23–44 | 9–38 |
| Tavan | 0–23 | 36–38 |
| Giriş üstü | 0–3 | 32–36 |

Boş kalanlar: giriş `x 0, y 28–32`; kuyu `x 15–23` (8 birim genişlik); çıkış koridoru `x 23–44, y 4–9` (5 birim yükseklik).

**Burada dur.** Geliştiriciye tabloyu ver, boyamasını bekle, sonra hücreleri `Ground` Tilemap'inden okuyup tabloyla karşılaştır.

## 3. Dikenler

İki duvar dikeni: `Assets/Prefab/New/Death/SpikePath.prefab`, Şekil = Duvar, prefab'ın kendi diken boyu (1) ve aralığı (0.6). **Stili elle `SpikeStyle.Quartz` yap:** prefab `Soft` gelir, onun öldürme bandı iki kat kalındır ve 6. bölümdeki ölçüler tutmaz. `SpikeSurfaceEditing.Create(ground, nokta, out hata)` ile ekle, sonra `style`, `surfaceStart` ve `surfaceEnd`'i yaz, `Rebuild()` çağır.

| Diken | Yüz | y aralığı | Bakış |
|---|---|---|---|
| Sol | x = 15 | 17–19 | sağa |
| Sağ | x = 23 | 26–36 | sola |

- `surfaceStart` / `surfaceEnd` diken objesinin yerel uzayındadır; hücre uzayına `SpikeSurfaceEditing.CellOffset(path)` eklenir.
- Yol iki uç arasında dış hattın yanlış tarafından dolaşırsa `surfaceForward`'ı çevir. Kısa olan, yalnız bu yüzde kalan yol doğrudur.
- Sağ dikenin üst ucu tavana dayanır.

## 4. Anahtarlar ve kapı

Hepsi `DynamicContent` altında, prefab örneği olarak.

| Obje | Prefab | Merkez |
|---|---|---|
| `Key1` | `Collectable/Collectable-Keyshard.prefab` | (16.2, 20.5) |
| `Key2` | aynı | (21.8, 12.5) |
| `Key3` | aynı | (16.2, 6.5) |
| `Door` | `Door/Door.prefab` | (26.5, 6.5) |
| `RoomKeyManager` | `Managers/RoomKeyManager.prefab` | (22, 19) |

(Klasörler `Assets/Prefab/New/` altında.)

- Anahtarın prefab ölçeği 8'dir, değiştirme; toplama kutusu yaklaşık 1 × 1 olur.
- Kapı 1 × 5'tir ve 5 birimlik koridoru tam doldurur. Ölçeğini değiştirme.
- `RoomKeyManager.keys` = Key1, Key2, Key3; `door` = `Door` üstündeki `RoomDoor`; `actionType` = `Open`; `visualSettings` prefab'daki gibi kalır.
- `RoomDoor.startOpen` = false ve kapı collider'ı **açık** (enabled) olmalı.

## 5. Kontrol

Her satırın gerçek çıktısını yaz. Tutmayan satır varsa oda bitmemiştir.

| Kontrol | Beklenen |
|---|---|
| Oda sınırı | size (44, 38) |
| `Ground` hücreleri | 2. adımdaki tabloyla birebir, fazla ya da eksik hücre yok |
| Kuyu genişliği | y 9–28 arasında 8 boş hücre (x 15–22) |
| Koridor yüksekliği | x 23–43 arasında 5 boş hücre (y 4–8) |
| Diken bantları (`PolygonCollider2D` sınırı) | sol: x = 15 yüzünde, y yaklaşık 17–19; sağ: x = 23 yüzünde, y yaklaşık 26–36; başka yüze taşma yok; stil `Quartz`, bandın duvardan çıkıntısı en çok 0,45 |
| Key1–3 ve Door konumu | 4. adımdaki tablo, sapma en çok 0,01 |
| Kapı collider'ı | açık; dünya boyu 1 × 5, y 4–9 |
| `RoomKeyManager` | 3 dolu anahtar satırı, kapı bağlı, `Open` |
| `initialCheckpoint` | bağlı |
| `DynamicContent` | örnek node ve ikinci checkpoint yok |
| Eksik script ya da boş prefab bağlantısı | 0 |

`Rock The Game/Oda bağlantılarını denetle` yalnız sahnedeki odalara bakar. Geliştirici odayı sahneye koyunca çalıştır: `AnahtarBağsız`, `DinamikDışı`, `CheckpointTehlikede`, `KaroDışarıda` ve `DikenCebi` satırı beklenmez. Tek başına duran odada `Komşusuz` ve ana yol satırları normaldir.

## 6. Oynanışın dayandığı ölçüler

Bunlar oyunun hareket değerleriyle **hesaplandı**, oyunda denenmedi. Kurarken değiştirilmez.

| Hareket | Neden bu ölçü |
|---|---|
| Key1'den sağa tam basılı duvar zıplaması | Oyuncunun merkezi y 19.5–21.5 arasındayken güvenli. Daha yukarıdan zıplayan sağ dikene çarpar, daha aşağı kayan sol dikene değer. |
| Key2'den sola tam basılı duvar zıplaması | Merkez y 9.5–12.8 arasındayken güvenli. Daha yukarıdan zıplayan sol dikene çarpar. |
| Duvar zıplaması | 8 birimlik kuyuda karşıya 3,4 birim yukarıda varır |
| Kısa basılan duvar zıplaması | Karşıya 5 birim aşağıda varır; iki yerde de güvenlidir |
| Parça kaçırıp dibe inen | Dip güvenli. Duvardan duvara sekerek üç parçaya da geri çıkılır. |

## 7. Geliştiriciye kalan

1. Zemini boyamak (2. adım), sonra odayı sahneye koymak.
2. Oda başlığı, komşu odanın duvarında geçit, yarış bayrağı.
3. Gamepad'le oynayıp bakmak:
   - Parçayı görünce erken mi zıplanıyor?
   - Sağdaki ilk diken haksız mı geliyor, yoksa "biraz daha kay" mı dedirtiyor?
   - Eksik parçayla dibe inince geri çıkmak sıkıyor mu?

**İlk gevşetme ayarları:** erken zıplayan çok ölüyorsa sağ dikenin alt ucunu 26'dan 28'e al. Key2'den sonra sol diken çok öldürüyorsa sol dikeni 18–19'a kısalt.
