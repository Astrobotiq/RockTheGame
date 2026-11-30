# Door Strings (Teller ve Pena) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Kapı, gergin telli bir gövdeye; portakal anahtar gitar penasına dönüşür. Pena kapıya uçar, teli koparır, kapı o anda hareket eder.

**Architecture:** `RoomDoor` ve `Square` collider'ı olduğu gibi kalır. Yeni `DoorStringsVisual` (`Door` kökünün ölçeksiz çocuğu) döşenen sprite gövde ve `LineRenderer` telleri çizer, durumu `Collectible.IsCollected` ve `RoomDoor.IsOpen`'dan okur. `RoomKeyManager` eylemi pena uçuş süresi kadar geciktirir.

**Tech Stack:** Unity 6000.3.10f1, URP 2D, DOTween (mevcut hareket), SpriteRenderer + LineRenderer, NUnit.

**Spec:** `docs/superpowers/specs/2026-11-30-door-strings-design.md`

## Global Constraints

- Sahne, prefab ve asset işleri `unity command eval` ile yapılır; `.unity` / `.prefab` YAML'ı elle yazılmaz.
- `Door.prefab`'daki `Door`, `Pivot`, `Square`, `BoxCollider2D`, `RoomDoor`, `DoorJuicyVisual` silinmez, yeniden yaratılmaz (oda override'ları ve referanslar fileID'ye bağlı).
- 1 birim ≈ 15 CRT pikseli. Tel kalınlığı 0,2; tur kapısı teli 0,35 birim. Gövde 1 birim geniş, hiçbir parça collider genişliğini geçmez.
- Renkler: mürekkep `#140C1C`, kağıt `#F1E6C7`, teller sırayla `#FC1E00`, `#FCAE04`, `#597DCE`. Yeşil ve halka yok.
- Uçuş 0,4 sn (mesafeden bağımsız); titreme 0,14 birim, 7 Hz, sönüm 4/sn; kopma 0,33 sn.
- Zaman ölçekli (`Time.deltaTime`) ve `HitStopEvents.IsActive` iken durur.
- Sorting: kapı `Default` (gövde 0, tel 1, köprü 2); uçan pena `VFX`.
- Yeni ses yok, kamera sarsıntısı yok, parçacık yok.
- Ayar değerleri tek yerde: `DoorVisualSettingsSO`.
- Yorumlar Türkçe (çevredeki dosyalar gibi).
- Commit adımları: yalnızca kendi dosyalarını `git add` ile tek tek ekle; push yok.

## Review Focus

- Pena uçarken ölüm: kaydedilmemiş pena geri gelir, teli sağlam, kapı kıpırdamaz, uçan kopya kaybolur (Task 2 testi, Task 4 gözle).
- Uçuş sırasında checkpoint, ardından ölüm: kapı hemen eylemi alır (Task 2 testi).
- Pause / hit-stop sırasında pena: süre ilerlemez (Task 2 testi).
- Ceza sıfırlaması uçuş sırasında: bekleyen eylem iptal, sessiz, titreşimsiz (Task 2 testi).
- Uyuyan odadan dönüş: teller animasyonsuz doğru kurulur (Task 4, Play Mode adımı).

## Başlamadan önce

Çalışma kopyasında `feature/fairy-jar` dalında başka işlerin (peri, tek yönlü platform) commit edilmemiş dosyaları var ve Unity Editor bu klasöre bağlı. Geliştiriciye sor; onlar commit edilmeden dal değiştirme. Hazır olunca `feature/door-strings` dalını aç.

## File Structure

| Dosya | Sorumluluk |
|---|---|
| `Scripts/Door/DoorStringMath.cs` (yeni) | saf: tel düzeni, konum, titreme, kopma eğrisi |
| `Scripts/Door/DoorVisualSettingsSO.cs` (yeni) | bütün ayarlar |
| `Scripts/Door/DoorStringsVisual.cs` (yeni) | gövde, köprüler, teller, uçan pena, titreşim |
| `Scripts/Door/DoorJuicyVisual.cs` | ölçek tween'leri kalkar, `OnImpact` |
| `Scripts/Door/RoomDoor.cs` | yalnızca `IsSilentChange` |
| `Scripts/Collectible/RoomKeyManager.cs` | gecikmeli eylem |
| `Tests/EditMode/DoorStringMathTests.cs` (yeni) | saf mantık |
| `Tests/PlayMode/PenaltyFlowTests.cs` | beklemeler (geliştirici 2026-11-30'da onayladı) |
| `Tests/PlayMode/DoorKeyDelayTests.cs` (yeni) | gecikme kuralları |
| `Assets/Sprites/Door/`, `Assets/Material/Door/` (yeni) | sprite'lar, tel materyali, ayar asset'i |

`Scripts/` = `Assets/Scripts/New-Scripts/`, `Tests/` = `Assets/Tests/`.

Test komutları (hepsinde):
- Derleme: `unity command recompile`, sonra `unity command recompile_status` → `completed` / `up_to_date`; `unity command console_status` → `compilationFailed:false`.
- EditMode: `unity command run_tests --mode EditMode --filter RockTheGame.Tests.DoorStringMathTests`
- PlayMode: `unity command run_tests --mode playmode --async_tests true --filter <sınıf>`, `unity command test_status` ile bekle.

---

### Task 1: Saf tel mantığı ve ayarlar

**Files:**
- Create: `Scripts/Door/DoorStringMath.cs`, `Scripts/Door/DoorVisualSettingsSO.cs`
- Test: `Tests/EditMode/DoorStringMathTests.cs`

**Interfaces — Produces:** (namespace `New_Scripts.Door`)

```csharp
public enum DoorStringKind { Keyed, Fixed, Rotation }   // renkli penalı, hiç kopmayan kağıt, tek kalın kağıt

public static class DoorStringMath
{
    public const int MaxStrings = 3;
    public static DoorStringKind KindFor(int keyCount, bool startsOpen); // keyCount>0 → Keyed; yoksa startsOpen ? Fixed : Rotation
    public static int CountFor(DoorStringKind kind, int keyCount);       // Keyed: min(keyCount,3); Fixed: 3; Rotation: 1
    public static float OffsetX(int index, int count);                   // gövde merkezine göre, 1 birim genişlikte
    public static float Twang(float age, float amplitude, float frequencyHz, float decay); // amp*sin(2πfa)*e^(-decay*a); age<0 → 0
    // anchor'dan midpoint'e doğru uzanan yarım tel. progress 0 → anchor'dan direction*halfLength'e düz;
    // 1 → direction*min(0.55, halfLength) boyunda, ucu yana 0.28 kıvrık. points.Length nokta doldurur.
    public static void CutHalf(Vector3[] points, Vector2 anchor, float direction, float halfLength, float progress);
}

[CreateAssetMenu(menuName = "Door/Door Visual Settings")]
public class DoorVisualSettingsSO : ScriptableObject
{
    public float pickFlightSeconds = 0.4f, pickFlightArc = 1.5f;
    public float stringWidth = 0.2f, rotationStringWidth = 0.35f;
    public float twangAmplitude = 0.14f, twangFrequencyHz = 7f, twangDecay = 4f, snapSeconds = 0.33f;
    public Color paperColor;                 // #F1E6C7
    public Color[] stringColors;             // #FC1E00, #FCAE04, #597DCE
    public RumbleProfile snapRumble;         // 0.08 sn, sağ 0.5 → 0
    public RumbleProfile slamRumble;         // 0.14 sn, sol 0.6 → 0
    public Color ColorFor(int index);        // stringColors[index % Length]; dizi boşsa paperColor
}
```

- [ ] **Step 1: Başarısız testleri yaz** (`namespace RockTheGame.Tests`, sınıf `DoorStringMathTests`)

```csharp
[Test] public void Kind_FollowsKeysThenStartState()
{
    Assert.AreEqual(DoorStringKind.Keyed, DoorStringMath.KindFor(2, true));
    Assert.AreEqual(DoorStringKind.Fixed, DoorStringMath.KindFor(0, true));
    Assert.AreEqual(DoorStringKind.Rotation, DoorStringMath.KindFor(0, false));
}
[Test] public void Count_PerKind()
{
    Assert.AreEqual(2, DoorStringMath.CountFor(DoorStringKind.Keyed, 2));
    Assert.AreEqual(3, DoorStringMath.CountFor(DoorStringKind.Keyed, 5));
    Assert.AreEqual(3, DoorStringMath.CountFor(DoorStringKind.Fixed, 0));
    Assert.AreEqual(1, DoorStringMath.CountFor(DoorStringKind.Rotation, 0));
}
[TestCase(0, 1, 0f)]
[TestCase(0, 2, -0.2f)] [TestCase(1, 2, 0.2f)]
[TestCase(0, 3, -0.3f)] [TestCase(1, 3, 0f)] [TestCase(2, 3, 0.3f)]
public void OffsetX_Layout(int i, int n, float x) => Assert.AreEqual(x, DoorStringMath.OffsetX(i, n), 1e-4f);

[Test] public void Twang_StartsAtZeroAndDies()
{
    Assert.AreEqual(0f, DoorStringMath.Twang(0f, 0.14f, 7f, 4f), 1e-4f);
    Assert.AreEqual(0f, DoorStringMath.Twang(-1f, 0.14f, 7f, 4f));
    Assert.Less(Mathf.Abs(DoorStringMath.Twang(3f, 0.14f, 7f, 4f)), 0.001f);
}
[Test] public void CutHalf_ShrinksTowardsAnchor()
{
    var p = new Vector3[8];
    DoorStringMath.CutHalf(p, new Vector2(0f, 2.5f), -1f, 2.5f, 0f);
    Assert.AreEqual(2.5f, p[0].y, 1e-3f); Assert.AreEqual(0f, p[7].y, 1e-3f); Assert.AreEqual(0f, p[7].x, 1e-3f);
    DoorStringMath.CutHalf(p, new Vector2(0f, 2.5f), -1f, 2.5f, 1f);
    Assert.AreEqual(2.5f - 0.55f, p[7].y, 1e-3f); Assert.AreEqual(0.28f, p[7].x, 1e-3f);
}
```

- [ ] **Step 2: Derle, testin derlenmediğini gör.** Beklenen: `error CS0246 ... DoorStringMath` (`%LOCALAPPDATA%/Unity/Editor/Editor.log`).
- [ ] **Step 3: İki dosyayı yaz.** `CutHalf`: ikinci derece Bezier; `len = LerpUnclamped(halfLength, min(0.55, halfLength), outBack(progress))` (outBack sabiti 1.9), kontrol `anchor + (0.05, direction*len*0.6)`, uç `anchor + (0.28*outBack(progress), direction*len)`.
- [ ] **Step 4: Derle ve EditMode testini koş.** Beklenen: hepsi geçer.
- [ ] **Step 5: Commit** — `feat(door): tel düzeni matematiği ve ayarlar`

---

### Task 2: Gecikmeli kapı eylemi

**Files:**
- Modify: `Scripts/Collectible/RoomKeyManager.cs`
- Modify: `Tests/PlayMode/PenaltyFlowTests.cs`
- Create: `Tests/PlayMode/DoorKeyDelayTests.cs`
- Create (eval): `Assets/Material/Door/DoorVisualSettings.asset`; `RoomKeyManager.prefab`'ta alana ata

**Interfaces:**
- Consumes: `DoorVisualSettingsSO.pickFlightSeconds`
- Produces:

```csharp
[SerializeField] private DoorVisualSettingsSO visualSettings;   // null → gecikme 0 (bugünkü davranış)
public RoomDoor Door { get; }
public KeyActionType ActionType { get; }
public bool IsActionPending { get; }
```

**Kurallar**
- Son anahtar toplanınca (ve eylem ne yapılmış ne beklemede ise) geri sayım başlar; `Update` içinde `Time.deltaTime` ile azalır, `HitStopEvents.IsActive` iken azalmaz.
- Süre dolunca: `doorStateBeforeAction = door.IsOpen`, `wasActionExecuted = true`, mevcut `ExecuteDoorAction()`.
- `HandlePlayerDeath`, beklemedeyken: bütün anahtarlar `IsCollected && IsCommitted` ise eylem hemen uygulanır, değilse iptal. Sonra mevcut mantık değişmeden sürer. (Uygulanan eylem committed olduğu için geri alınmaz.)
- `OnDisable`, beklemedeyken: eylem hemen uygulanır.
- `ResetForRoomReentry`: önce bekleyen iptal.

- [ ] **Step 1: Başarısız PlayMode testlerini yaz** (`DoorKeyDelayTests`, `NewScene`, oda 8; kurulum ve `CollectKeys`/`RoomById` yardımcıları `PenaltyFlowTests`'teki kalıpla)

| Test | Adımlar | Assert |
|---|---|---|
| `LastKey_OpensAfterFlight` | anahtarları topla | hemen: `IsActionPending`, `!door.IsOpen`, collider açık; 0,6 sn sonra: `door.IsOpen`, `!IsActionPending` |
| `DeathDuringFlight_Uncommitted_Cancels` | topla, hemen `PlayerHealth.Kill()`, 1 sn bekle | `!IsActionPending`, `!door.IsOpen` |
| `DeathDuringFlight_Committed_Opens` | topla, `room.InitialCheckpoint.ActivateCheckpoint()`, hemen `Kill()` | aynı karede `door.IsOpen`, `!IsActionPending` |
| `TimeScaleZero_HoldsFlight` | topla, `Time.timeScale = 0`, `WaitForSecondsRealtime(0.8f)` (sonunda geri al) | hâlâ `IsActionPending` |
| `RoomReset_CancelsPending` | topla, `RoomStateReset.ResetRoom(room)`, 1 sn bekle | `!IsActionPending`, `!door.IsOpen` |

- [ ] **Step 2: Koş, başarısız olduğunu gör.** Beklenen: derleme hatası `IsActionPending` yok.
- [ ] **Step 3: `RoomKeyManager`'ı değiştir**, ayar asset'ini oluştur (renk ve rumble değerleri Task 1'deki yorumlar), prefab'a ata. Eval sonunda doğrula: sahnedeki 4 yöneticinin 4'ünde de `visualSettings` dolu (sahne/oda override'ı boşaltmıyor).
- [ ] **Step 4: `PenaltyFlowTests`'e beklemeyi ekle.** Yardımcı: `private static IEnumerator WaitDoor(RoomKeyManager m) { while (m.IsActionPending) yield return null; }`. Her `CollectKeys(x)` çağrısından sonra, assert'ten önce `yield return WaitDoor(x);`. Yürüyerek toplayan testte `foreach` döngüsünden sonra. Başka satır değişmez.
- [ ] **Step 5: Koş:** `DoorKeyDelayTests` ve `PenaltyFlowTests`. Beklenen: hepsi geçer.
- [ ] **Step 6: Commit** — `feat(door): kapı eylemi pena uçuşu kadar bekler`

---

### Task 3: Hareketten ezilip esnemeyi kaldır

**Files:**
- Modify: `Scripts/Door/DoorJuicyVisual.cs`, `Scripts/Door/RoomDoor.cs`

**Interfaces — Produces:**

```csharp
// RoomDoor: olaylar yayınlanırken ses istenmiyorsa true (ResetToInitial); open/close mantığı aynı
public bool IsSilentChange { get; private set; }
// DoorJuicyVisual
public event Action OnImpact;          // kapanma hareketi yerine oturunca; sessiz değişimde yayınlanmaz
public Transform GraphicTarget { get; }
```

- [ ] **Step 1:** `DoorJuicyVisual`'dan bütün `DOScale` tween'lerini, `_initialLocalScale`'i ve `TriggerImpactVFX`'i sil. Açılış: `AppendInterval(openDuration * 0.2f)` + mevcut `DOLocalMove` (`openDuration * 0.8f`, `OutBack`). Kapanış: mevcut `DOLocalMove` (`closeDuration`, `InCubic`) + `OnImpact` callback. `graphicTarget`, `openTargetX/Y`, `_initialLocalPosition` adları değişmez (test reflection ile okuyor).
- [ ] **Step 2: Derle; `PenaltyFlowTests` koş.** Beklenen: geçer.
- [ ] **Step 3: Commit** — `feat(door): ezilip esneme kalktı, çarpma olayı eklendi`

---

### Task 4: Tel görseli ve prefab

**Files:**
- Create: `Scripts/Door/DoorStringsVisual.cs`
- Create (eval): `Assets/Sprites/Door/DoorBody.png`, `DoorBridge.png`, `Assets/Material/Door/M_DoorString.mat`
- Modify (eval): `Assets/Prefab/New/Door/Door.prefab`
- Modify: `docs/systems/collectibles.md`

**Interfaces:**
- Consumes: `DoorStringMath`, `DoorVisualSettingsSO`, `RoomKeyManager.{Door, ActionType, Keys}`, `Collectible.{IsCollected, OnCollected}`, `RoomDoor.{IsOpen, StartsOpen, IsSilentChange, OnOpened}`, `DoorJuicyVisual.{OnImpact, GraphicTarget}`
- Produces: `public static class` üyesi yok; `DoorStringsVisual : MonoBehaviour` alanları `door`, `motion`, `settings`, `body` (SpriteRenderer), `topBridge`, `bottomBridge`, `stringMaterial`. Task 5 için `public Color ColorOf(Collectible key)`.

**Davranış**
- `Start`: `GetComponentInParent<Room>(true)` altındaki `RoomKeyManager`'lardan `Door == door` olanları al; sıra `Open`, `Toggle`, `Close`; her listedeki null olmayan anahtarlar tel sırasını ve rengini verir. `KindFor(keys.Count, door.StartsOpen)`.
- Konum ve boy: her `LateUpdate`'te `transform.position = motion.GraphicTarget.position`; boy `abs(GraphicTarget.lossyScale.y)`, yalnızca değişince gövde (`drawMode = Tiled`, `size = (1, boy)`) ve köprüler yeniden kurulur.
- Tel başına iki `LineRenderer` (üst, alt), 12 nokta, `useWorldSpace = false`. Sağlamken üst tel boydan boya çizilir, orta noktalar `sin(π u) * Twang` ile yana kayar; alt kapalı. Kopukken ikisi de `CutHalf`.
- Keyed tel kopuk = `key.IsCollected && uçuş bitti`. `IsCollected` false olunca (ölüm, ceza) uçan kopya silinir, tel sağlam.
- Rotation teli kopuk = `door.IsOpen`. Fixed tel hiç kopmaz.
- `key.OnCollected` → uçan pena: anahtarın `SpriteRenderer` sprite'ı ve rengi, sorting `VFX`; `pickFlightSeconds` boyunca `k = t²` ile kapıdaki telin ortasına, `pickFlightArc * sin(πk)` yayıyla. Varınca: tel kopar, kalan teller `Twang`, `snapRumble`.
- `motion.OnImpact` → bütün sağlam teller `Twang`, `slamRumble`.
- Sayaçlar `Time.deltaTime`; `HitStopEvents.IsActive` iken ilerlemez.
- `OnEnable` (oda uyanınca): uçan kopya yok, durum `IsCollected` / `IsOpen`'dan animasyonsuz kurulur. Anahtar abonelikleri `Start`/`OnDestroy`'da.
- Oda 8/9 üst üste: `Fixed` ve `Rotation` kapıların sorting order'ı +3.
- `HapticManager.Instance` null olabilir.

- [ ] **Step 1: Sprite ve materyal üret** (eval). `DoorBody.png` 16×16 px, PPU 16, `#140C1C`, sol ve sağ 1 px `#F1E6C7`, wrap Repeat, mesh `FullRect`, point filter. `DoorBridge.png` 16×5 px: `#F1E6C7`, 1 px mürekkep kenar. `M_DoorString`: `Universal Render Pipeline/2D/Sprite-Unlit-Default`.
- [ ] **Step 2: `DoorStringsVisual.cs`'i yaz, derle.** Beklenen: `compilationFailed:false`.
- [ ] **Step 3: Prefab'ı bağla** (eval, `PrefabUtility.LoadPrefabContents`): `Door` altına `Strings` çocuğu (+ `Body`, `TopBridge`, `BottomBridge`), alanlar dolu, `Square`'in `SpriteRenderer.enabled = false`. Doğrula: 7 oda örneğinde `Strings` var, `lossyScale == (1,1,1)`, `Square` renderer kapalı.
- [ ] **Step 4: Play Mode çekimleri.** Oda 8, 9, 11, 17, 20'de, `capture_game_view --source screen` ile (kamera boyu 12, takılı arka plan): başlangıç, 1 pena sonrası, açık. PNG'leri scratchpad'e taşı, `Assets` altındaki geçici klasör ve `.meta`'yı sil. Her karede tel sayısı ve rengi spec tablosuyla uyuşmalı; kapı genişliği collider kadar olmalı.
- [ ] **Step 5: Uyku/uyanma ve ölüm kontrolü (Play Mode, eval):** 8'de iki pena topla, iki oda uzağa geç, dön: iki tel kopuk, animasyon yok. Checkpoint'siz öl: üç tel sağlam.
- [ ] **Step 6: `docs/systems/collectibles.md`** "RoomDoor + DoorJuicyVisual" ve `RoomKeyManager` maddelerini güncelle (tel kuralı, gecikme, ölüm/checkpoint kuralı, ayar asset'i), "Son kod doğrulaması" tarihini ve "Kod" listesini güncelle.
- [ ] **Step 7: Commit** — `feat(door): telli kapı görseli`

---

### Task 5: Pena anahtar

**Files:**
- Create (eval): `Assets/Sprites/Door/Pick.png`
- Modify (eval): `Assets/Prefab/New/Collectable/Collectable-Keyshard.prefab`
- Modify: `Scripts/Door/DoorStringsVisual.cs`, `docs/GDD.md`

**Interfaces:** Consumes: `DoorStringsVisual.ColorOf(Collectible)`.

- [ ] **Step 1: `Pick.png` üret:** 64×64 px, aşağı bakan pena silueti, beyaz dolgu, 5 px `#140C1C` kontur, alfa kenar yumuşak, bilinear. PPU 341 (kök ölçeği 8 iken görünen boy ≈ 1,5 birim).
- [ ] **Step 2: Prefab'da sprite'ı değiştir.** Kök ölçeği ve `BoxCollider2D` değerlerine dokunma. Doğrula: collider dünya boyu hâlâ ≈ (1.01, 1.06); 8 sahne örneği yeni sprite'ı gösteriyor.
- [ ] **Step 3: `DoorStringsVisual`:** `Start`'ta her penanın `SpriteRenderer.color = ColorOf(key)`; `LateUpdate`'te toplanmamış penalar `sin` ile ±12° sallanır (yalnızca z dönüşü).
- [ ] **Step 4: Derle, `PenaltyFlowTests.Penalty_Room8_KeysCollectedByWalkingOpenTheDoor` koş, oda 8 / 11 / 20'de Play Mode çekimi al.** Beklenen: geçer; pena rengi teliyle aynı. HUD ikonu değişmez.
- [ ] **Step 5: GDD §6.2** "Anahtar parçaları" maddesini "Gitar penaları (anahtar): her biri kapının bir telini koparır; hepsi toplanınca kapı açılır (ya da kapanır)." yap.
- [ ] **Step 6: Tam PlayMode paketi** (`unity command run_tests --mode playmode --async_tests true`). Sonuçları `TestResults.xml`'den oku ve raporla.
- [ ] **Step 7: Commit** — `feat(door): anahtar yerine renkli gitar penası`
- [ ] **Step 8: Geliştiriciden gamepad denemesi iste:** 0,4 sn bekleme akışı bozuyor mu; titreşim gücü; tel okunurluğu ve kamera kayarken titreme; başlangıç değerlerini söyle. `TASKS.md`'ye test task'ı eklemeden önce sor.
