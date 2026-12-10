# SpikePath: biriken collider noktası override'ları

Tarih: 2026-12-04. Task'lar: **SPO1** (#code), **SPO2** (#test) — `TASKS.md`.

## Sorun

Oda prefab'larına `Death/SpikePath.prefab` instance'ı olarak konan diken yolları, ürettikleri `EdgeCollider2D` noktalarını prefab override (`m_Points.Array.data[i].x/y`) olarak kaydediyor. Yol kısalınca ya da nokta sayısı düşünce `m_Points.Array.size` küçülüyor ama dizinin dışında kalan eski `data[i]` kayıtları dosyada duruyor.

Ölçüm (2026-12-04, override bloklarında `size` ile `data[i]` sayımı):

| Oda | Nokta override'ı | Dizi dışı (ölü) | Not |
|---|---|---|---|
| `RoomNew-2 Variant` | 2643 | 2408 (%91) | Yollardan biri bir ara ~1265 noktaya çıkmış; dosya 1183 KB → ~2.5 MB |
| `RoomNew-23 Variant` | ~640 | ~470 | 10 yol |

Build'e ve RAM'e etkisi yok: build'de prefab'lar düzleştirilir, ölü kayıtlar gitmez. Etkisi repo boyu, okunmaz diff'ler ve Editor'da yükleme süresi. Her yeni SpikePath odasında büyümeye devam eder.

Ayrıca noktaların kaydedilmesi zaten gereksiz: `SpikePath.OnEnable` → `Rebuild()` → `RebuildColliders()` collider'ı her uyanışta baştan kurar (`Assets/Scripts/New-Scripts/Death/SpikePath/SpikePath.cs:89`, `:136`, `SetPoints` `:156`).

## Kısıtlar

- `DeathZone` `[RequireComponent(typeof(Collider2D))]` taşıyor (`DeathZone.cs:11`): objede en az bir collider kalmalı; `RebuildColliders` bu yüzden son collider'ı silmek yerine kapatıyor.
- `SpikePath.prefab` tabanında tek bir `EdgeCollider2D` var (fileID `7130566285549684323`); ikinci ve sonraki collider'lar instance'a eklenen bileşen olarak varyanta tamamen yazılır.
- `[ExecuteAlways]` + `OnValidate` → `delayCall` ile editörde sık yeniden kuruluyor.
- Mevcut testler: `SpikePathMathTests`, `SpikePathComponentTests` (EditMode).

## Önerilen çözüm (uygulayıcı seçer, gerekçesini yazar)

**A. Ölü override'ları temizle (en küçük fark).** Yalnız editörde ve Play Mode dışında, `RebuildColliders` sonrası obje bir prefab instance'ıysa `PrefabUtility.GetPropertyModifications` ile kayıtları al, `m_Points.Array.data[i]` olup `i >= o collider'ın pointCount`'u olanları at, `SetPropertyModifications` ile geri yaz. Önce `PrefabUtility.RemoveUnusedOverrides`'ın dizi dışı elemanları da kapsayıp kapsamadığını dene; kapsıyorsa onu kullan. Editör kodu `#if UNITY_EDITOR` içinde kalmalı (runtime asmdef'i UnityEditor'a bağlanmasın).

**B. Noktaları hiç kaydetme.** Collider'ı kaydedilmeyecek şekilde kurmak. `DeathZone`'un istediği taban collider ve sahne kaydı/Undo ile çakışma riski yüksek; A işe yaramazsa düşün.

Her iki durumda **bir kerelik temizlik**: `RoomNew-2 Variant` ve `RoomNew-23 Variant` (ve SpikePath içeren başka prefab varsa) `unity command eval` ile açılıp temizlenir ve kaydedilir. `.prefab` YAML'ı elle düzenlenmez.

## Bitti sayılır

- İki odada dizi dışı `m_Points` override'ı **0** (aşağıdaki sayım komutu boş ya da hep `stale=0`).
- `RoomNew-2 Variant` dosyası ~1.3 MB civarına iner.
- Collider'lar hâlâ doğru: seçiliyken kırmızı öldürme alanı yolu izliyor, nokta sayıları temizlikten önceki değerlerle aynı (R2: 77/85/73).
- Compile temiz, `SpikePath*` EditMode testleri geçiyor; davranış değiştiyse `docs/systems/hazards.md` güncellenir.
- Bir yolu inspector'da uzatıp kısaltınca yeni ölü kayıt oluşmuyor (sayım tekrar 0).

Sayım komutu (Git Bash, repo kökünden):

```sh
awk '/^--- !u!1001/{if(blk)print size,total,stale; blk=1; size=-1; total=0; stale=0} /propertyPath: m_Points.Array.size/{getline; split($0,a,": "); size=a[2]+0} /propertyPath: m_Points.Array.data\[[0-9]+\].x/{match($0,/\[[0-9]+\]/); i=substr($0,RSTART+1,RLENGTH-2)+0; total++; if(size>=0 && i>=size) stale++} END{print size,total,stale}' "Assets/Prefab/New/Room/RoomNew-2 Variant.prefab" | awk '$2>0'
```

Sütunlar: `size toplam ölü`.

## SPO2 doğrulaması (kullanıcı, gamepad)

Room 2 ve Room 23'te dikenlere değ: öldürüyor mu, öldürme alanı eskisiyle aynı mı (uçlar ve boşluklar öldürmüyor). Room 2'de boru yanındaki 2 eski tilemap dikeni 2026-12-04'te silindi; orada diken olmaması doğru.
