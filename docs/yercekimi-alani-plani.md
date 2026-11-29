# Yerçekimi alanları — uygulama planı

> **Uygulayan için:** ZORUNLU ALT SKILL: `superpowers:subagent-driven-development` (önerilen) ya da `superpowers:executing-plans`. Task task uygulanır, adımlar `- [ ]` ile işaretlenir. Önce tasarımı oku: [`superpowers/specs/2026-11-24-gravity-field-design.md`](superpowers/specs/2026-11-24-gravity-field-design.md). Sonra [`systems/movement-core.md`](systems/movement-core.md), [`systems/wall-movement.md`](systems/wall-movement.md), [`systems/grapple.md`](systems/grapple.md), [`systems/death-respawn.md`](systems/death-respawn.md).

**Hedef:** Oyuncunun yerçekimi yukarı/aşağı dönebilsin; bunu bölgeler (girince) ve bir node (bir tur dönünce odanın tek bölgesini çevirir) tetiklesin.

**Mimari:** `PlayerController.GravitySign` (+1/−1) tek doğruluk kaynağıdır. Oyuncu kodunda dikey yön içeren her hesap bu işaretle çarpılır (tasarım §4, yol A). Oyuncunun yönü her an "içinde olduğu en son girilen bölgenin o anki yönü, yoksa Down"dır; node'lu oda, odayı kaplayan tek bir bölgedir ve node o bölgenin yönünü çevirir.

**Teknoloji:** Unity 6000.3.10f1, kinematik `Rigidbody2D`, NUnit EditMode/PlayMode, UniTask, event channel SO.

**Spec:** `docs/superpowers/specs/2026-11-24-gravity-field-design.md`

## Genel kısıtlar

- Yalnızca yukarı/aşağı. Kamera dönmez; sol stick hep ekran-yönlü.
- Bölge sınırında hız **aynen korunur**; yalnızca çekim yönü değişir.
- Fizik anında döner; görsel ~0.15 sn'de hareket yönüne takla atarak döner (tunable SO alanı).
- Bölgeden çıkınca Down (karar 7).
- `PlayerStatsSO` değerleri değişmez. `GravitySign == +1` iken davranış bit bit aynı kalır: mevcut bütün EditMode ve PlayMode testleri her task'ta değişmeden yeşil.
- Yalnızca oyuncu etkilenir; düşman/asit/toplanabilir/ölüm parçaları/polen değişmez. Multiplayer kapsam dışı.
- CLAUDE.md kuralları: her `.cs` değişikliğinden sonra temiz derleme + `run_tests` çıktısı raporlanır; oyuncu kodu değişince PlayMode (`--async_tests true`) de koşulur. Sahne işi yalnızca `unity command eval`. Commit, kullanıcı isteyince.
- Yorum dili dosyanın diline uyar (oyuncu kodu Türkçe XML yorumlu).

## İnceleme odağı

Testlerin doğrudan vurmadığı, en çok ısırması muhtemel durumlar (her biri aşağıda sahibi olan task'a test olarak eklendi):

1. **Sınırda inip çıkma:** kenarı açık Up bölgesinde oyuncu sınırda salınır; her geçişte `GravityChanged` ve takla tekrarlanır, ama oyuncu takılmaz, titremez, sonsuz döngüde hız büyümez → GF5 `G10b`.
2. **Yerdeyken dönüş:** yerde dururken yön dönünce coyote başlar, tamponlu zıplama korunur, dash yenilenmez → GF2 `G4`, `G4b`.
3. **Ters yerçekiminde tek yönlü platform:** alttan (yerçekimi tarafından) inilir, üstten geçilir → GF1 `G2`.
4. **Respawn'da yanlış yön:** bölgenin içinde ölüp dışında doğmak ya da tersi; trigger exit/enter sırası bozulsa bile yön doğru → GF5 `G11`, GF6 `G13`.
5. **Sallanırken dönüş:** ip kopmaz, sarkaç yeni yöne salınmaya başlar → GF4 `G8`.

---

## Dosya haritası

| Dosya | Sorumluluk | Task |
|---|---|---|
| `Player/PlayerController.cs` (değişir) | `GravitySign`, `SetGravitySign`, `GravityChanged`; kenar algılama (`:590–650`) | GF1, GF3 |
| `Player/KinematicPhysicsHandler.cs` (değişir) | zemin/tavan sensörü, tek yönlü platform, tavan köşe düzeltmesi, yüzey taşıma | GF1 |
| `Player/States/NormalState.cs`, `AirEntry.cs`, `SurfaceCarry` (değişir) | yerçekimi, zıplama, apex/fall çarpanları, coyote | GF2 |
| `Player/States/WallSlidingState.cs`, `WallClimbingState.cs`, `LedgeClimbState.cs` (değişir) | duvar ve kenar | GF3 |
| `Player/States/SwingingState.cs`, `DualSwingingState.cs` (değişir) | sarkaç yerçekimi, S1 eğim kontrolü | GF4 |
| `Gravity/GravityDirection.cs` (yeni) | `enum GravityDirection { Down, Up }` + `ToSign()` | GF5 |
| `Gravity/GravityZoneSelection.cs` (yeni, saf C#) | bölge önceliği mantığı | GF5 |
| `Gravity/GravityZone.cs` (yeni) | trigger + yön; `Flip()`, `ResetToAuthored()` | GF5, GF6 |
| `Gravity/GravityZoneTracker.cs` (yeni, oyuncuda) | girilen bölgeler → `SetGravitySign` | GF5 |
| `Gravity/GravityDirectionEventChannelSO.cs` (yeni) | bölge yönü değişti kanalı | GF6 |
| `Player/Nodes/Rotation/GravityFlipRotationEffect.cs` (yeni) | node → bölgeyi çevir | GF6 |
| `Player/Visual/PlayerGravityVisual.cs` (yeni) | görsel kök takla | GF7 |
| `Gravity/GravityArrowsVisual.cs` + shader (yeni) | yer tutucu ok deseni | GF7 |
| `Tests/PlayMode/GravityRulesTests.cs` (yeni) | G kuralları | GF1–GF6 |
| `Tests/EditMode/GravityZoneSelectionTests.cs` (yeni) | saf seçim mantığı | GF5 |

Yollar `Assets/Scripts/New-Scripts/` altındadır (testler `Assets/Tests/`). `Gravity/` klasörü `RockTheGame.Runtime` assembly'sine girer; yeni asmdef gerekmez.

**Test yardımcıları:** `GravityRulesTests : PlayerRuleTestBase`. Taban sınıfta `SpawnFloor(topY)` var; GF1 buna `SpawnCeiling(bottomY)` ekler (aynı kutu, alt yüzü `bottomY`'de). Diğer yardımcılar mevcut: `ResetPlayerAt`, `WaitForGround`, `WaitForAir`, `PressJump`, `PressDash`, `SlideOnRightWall`, `GrabWithRight`, `MeasureRotation`, `WaitFixedSteps`.

**Kural tablosu:** test adları `docs/bozulmamali-davranislar.md`'ye yeni bir **"G — Yerçekimi"** bölümü olarak GF8'de eklenir. Plan onayı = bu testlerin onayı (CLAUDE.md kural 3).

---

### GF1: Çekirdek işaret ve fizik sensörleri `#code`

**Dosyalar:** Değişir: `Player/PlayerController.cs`, `Player/KinematicPhysicsHandler.cs` (`:101–105`, `:173–233`, `:247–255`, `:286–319`). Test: `Tests/PlayMode/GravityRulesTests.cs` (yeni), `PlayerRuleTestBase.cs` (`SpawnCeiling`).

**Arayüzler — üretir:**
- `int PlayerController.GravitySign { get; }` (varsayılan +1)
- `void PlayerController.SetGravitySign(int sign)` — ±1 dışını reddeder (`Debug.LogError`, değiştirmez); aynı değerse hiçbir şey yapmaz; değişince `GravityChanged` yayınlar. Hıza dokunmaz.
- `event Action<int> PlayerController.GravityChanged`
- `KinematicPhysicsHandler`, işareti bir `GravitySign` property'si ile alır (`PlayerController` her `FixedUpdate`'te ya da `SetGravitySign`'da yazar). `IsGrounded` = yerçekimi tarafındaki yüzey, `IsTouchingCeiling` = karşı taraf.

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
// G1: Ters yerçekiminde (yerçekimi yokken kendiliğinden yön değişmez; işareti test elle verir)
// oyuncu tavana "düşer" ve orada yerde sayılır.
[UnityTest] public IEnumerator G1_FlippedGravity_LandsOnCeiling() {
    SpawnCeiling(Origin.y + 3f); yield return ResetPlayerAt(Origin);
    Player.SetGravitySign(-1); EnterAir(Vector2.zero, AirEntry.Fall());
    yield return WaitForGround();          // 2 sn sınır
    AssertOnGround(); Assert.That(Player.PlayerRigidbody.position.y, Is.GreaterThan(Origin.y + 2f));
}
// G2: Ters yerçekiminde tek yönlü platform yerçekimine göre çalışır.
// (a) Oyuncu platformun altında, Velocity=(0,+4) (yerçekimi yönünde) → platformun alt yüzünde durur, IsGrounded.
// (b) Oyuncu platformun üstünde, Velocity=(0,-4) (yerçekimine karşı) → platformdan geçer, alt tarafa çıkar.
[UnityTest] public IEnumerator G2_FlippedGravity_OneWayPlatformMirrored() { }
// G2b: SetGravitySign hıza dokunmaz ve aynı değerle event yayınlamaz.
[UnityTest] public IEnumerator G2b_SetGravitySign_KeepsVelocity_NoDuplicateEvent() { /* Velocity=(3,-5) → SetGravitySign(-1) → Velocity (3,-5); event sayısı 1; tekrar -1 → event sayısı hâlâ 1; SetGravitySign(0) → GravitySign hâlâ -1 */ }
```

G1/G2'de oyuncunun yerçekimi `NormalState` GF2'ye kadar hâlâ aşağı çektiği için **G1 GF2'den sonra yeşile döner**; GF1'in kabulü G2b + sensörlerin doğru yöne ışın atması (G1'i GF1'de `[Ignore("GF2")]` ile beklet ya da sensörü doğrudan test et: `Velocity=(0,+2)` verip tavana değince `IsGrounded == true`).

- [ ] **Adım 2: Koş, düştüğünü gör** — `unity command run_tests --mode playmode --async_tests true`, `test_status` ile bekle; `TestResults.xml`'de G2b FAIL (`GravitySign` yok → derleme hatası da sayılır).
- [ ] **Adım 3: Uygula** — `PlayerController`'a arayüzü ekle. `KinematicPhysicsHandler`'da `Vector2.down`/`Vector2.up` sensörleri `-sign`/`+sign` yönüne; tek yönlü kontrol (`:191`, `:297`) "yerçekimi yönünde ilerlerken engel" olacak şekilde işaretle; tavan köşe düzeltmesi (`:217–233`) "yerçekimine karşı ilerlerken" (`desired.y * sign > 0`) çalışsın; dash köşe düzeltmesi dikey yönden bağımsız, dokunma. Hareketli yüzey taşıma `IsGrounded` üzerinden zaten doğru.
- [ ] **Adım 4: Koş, yeşil** — G2, G2b PASS; mevcut bütün PlayMode + EditMode testleri PASS (sayılarıyla raporla).
- [ ] **Adım 5:** Commit yalnızca kullanıcı isterse: `feat(gravity): oyuncuda GravitySign ve aynalanan fizik sensörleri (GF1)`.

---

### GF2: Hava hareketi `#code`

**Dosyalar:** `Player/States/NormalState.cs` (`:129–140`, `:264–286`, `:340–412`, `:456`, `:525`), `Player/States/AirEntry.cs`, `SurfaceCarry.JumpAddition`.

**Arayüzler — tüketir:** GF1'in `GravitySign`, `GravityChanged`.

Kural: `NormalState` içindeki her `_currentVelocity.y` okuması/yazması "yerçekimine göre dikey hız" `vUp = velocity.y * sign` üzerinden yapılır; yerçekimi adımı `velocity.y += Gravity * mult * dt * sign`. Zıplama hızları da `* sign`. En küçük diff için bir yardımcı (`float UpComponent(Vector2 v)` / `Vector2 WithUp(Vector2 v, float up)`) `NormalState` içinde ya da `PlayerController`'da tanımlanabilir (uygulayan seçer).

**Yerde dönüş (tasarım §5.5b):** `GravityChanged` geldiğinde `IsOnGround` ise kenardan yürüyerek düşme yoluna girer (`AirEntry.WalkOff(coyote)`, kenardan düşerken kullanılan değerle); tamponlanmış zıplama silinmez; dash/duvar dayanıklılığı yenilenmez.

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
// G3 (H1 aynası): tavanda tam zıplama, normal tam zıplamayla aynı yüksekliği aşağı doğru verir (±0.05).
[UnityTest] public IEnumerator G3_CeilingFullJump_MirrorsNormalHeight() { /* önce normal: zeminden tam zıplama tepe yüksekliği h; sonra SpawnCeiling + SetGravitySign(-1), tavanda dur, tam zıplama → en alçak nokta = tavan - h ±0.05 */ }
// G3b (D2 aynası): tavana inmek dash hakkını yeniler.
[UnityTest] public IEnumerator G3b_LandingOnCeiling_RefillsDash() { /* havada dash harca, SetGravitySign(-1), tavana in → dash hakkı 1 */ }
// G4: yerdeyken yön dönerse coyote süresi içinde zıplanır.
[UnityTest] public IEnumerator G4_FlipWhileGrounded_CoyoteJumpWorks() { /* zeminde dur, SetGravitySign(-1), 2 fizik adımı sonra PressJump → zıplama verildi (vUp > 0 yani velocity.y < 0) */ }
// G4b: yerdeyken yön dönerse dash yenilenmez, tamponlu zıplama korunur.
// (a) Zeminde dur, dash hakkını test alanıyla 0'a çek (SetField), SetGravitySign(-1), 2 adım → dash hakkı hâlâ 0 (havada; tavana inene kadar).
// (b) Zemine düşerken (normal) jump bas (buffer içinde), aynı adımda SetGravitySign(-1); tavan yakınsa (0.5 birim) tavana inince buffer zıplaması tetiklenir (velocity.y < 0).
[UnityTest] public IEnumerator G4b_FlipWhileGrounded_NoRefill_BufferKept() { }
// G4c: tavana kafa vurmak (ters yerçekiminde zemine) yükselişi keser.
[UnityTest] public IEnumerator G4c_Flipped_HeadHitOnFloor_CutsRise() { /* SetGravitySign(-1), tavandan zıpla, altta yakın zemin → zemine değince velocity.y >= 0 */ }
```

- [ ] **Adım 2:** Koş, G3–G4c FAIL.
- [ ] **Adım 3:** Uygula (yukarıdaki kural). GF1'de bekletilen G1'in `[Ignore]`'unu kaldır.
- [ ] **Adım 4:** Koş: G1, G3–G4c PASS; `AirEntryTests` (EditMode), `AirEntryRulesTests`, `DashRulesTests`, `ToleranceRulesTests` dahil hepsi PASS.
- [ ] **Adım 5:** Commit (istenirse): `feat(gravity): hava hareketi yerçekimi yönüne göre (GF2)`.

---

### GF3: Duvar ve kenar `#code`

**Dosyalar:** `Player/States/WallSlidingState.cs` (`:66`, `:77`, `:143`), `WallClimbingState.cs` (`:77`, `:104`, zıplama), `LedgeClimbState.cs`, `PlayerController.cs` kenar algılama (`:590–650`).

Stick ekran-yönlü kalır (tırmanırken stick yukarı = ekranın yukarısı). Kayma yerçekimi yönüne (`-WallSlideMaxSpeed * sign`). Duvar zıplamasının dikey bileşeni `* sign`. Kenar ters yerçekiminde duvarın **alt** ucundadır: algılama ışınları ve `ClimbTarget` dikeyde aynalanır; W6'daki "köşeden çıkmak için stick yukarı" ters yerçekiminde "stick aşağı" olur (ekran-yönlü stick + yerçekimine göre yukarı).

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
// G5 (W5/kayma aynası): ters yerçekiminde duvarda kayma yukarı doğrudur, hızı WallSlideMaxSpeed'i geçmez.
[UnityTest] public IEnumerator G5_Flipped_WallSlideGoesUp() { /* SetGravitySign(-1), SlideOnRightWall → 0.5 sn sonra velocity.y > 0 ve ≤ WallSlideMaxSpeed + 0.01 */ }
// G5b: ters yerçekiminde kayarken zıplamak duvardan dışarı ve aşağı atar.
[UnityTest] public IEnumerator G5b_Flipped_WallJumpGoesOutAndDown() { /* velocity.x < 0, velocity.y < 0 */ }
// G6: ters yerçekiminde duvarın alt ucundan kenar tırmanma biter, oyuncu duvarın alt yüzüne "çıkar".
[UnityTest] public IEnumerator G6_Flipped_LedgeClimbAtBottomEdge() { /* SpawnWall'un ters versiyonu: duvar Origin.y'den yukarı uzanır, alt ucu Origin.y; ClimbRightWall + stick aşağı → LedgeClimbState → bitince IsGrounded, konum duvarın alt yüzünün altında */ }
// G6b: duvardayken yön dönerse duvarda kalınır.
[UnityTest] public IEnumerator G6b_FlipOnWall_StaysOnWall() { /* SlideOnRightWall, SetGravitySign(-1), 3 adım sonra hâlâ WallSlidingState ya da WallClimbingState */ }
```

- [ ] **Adım 2:** Koş, FAIL.
- [ ] **Adım 3:** Uygula.
- [ ] **Adım 4:** Koş: G5–G6b + `WallRulesTests` (W1–W9) PASS.
- [ ] **Adım 5:** Commit (istenirse): `feat(gravity): duvar ve kenar tırmanma ters yerçekiminde (GF3)`.

---

### GF4: Sallanma `#code`

**Dosyalar:** `Player/States/SwingingState.cs` (`:312`, `:348`, `:528`), `DualSwingingState.cs` (`:122`, `:145`). Spiral (`SpiralDriveMath`) yerçekimine karşı motor; işaretle çarpılması gerekip gerekmediğine SP1 testi karar verir, gerekmiyorsa dokunma.

Yerçekimi adımları `* sign`. S1/S2'nin eğim kontrolü `Vector2.Angle(hit.normal, Vector2.up * sign)`.

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
// G7: ters yerçekiminde durgun tutunan oyuncu node'un üstünde dinlenmeye gelir.
[UnityTest] public IEnumerator G7_Flipped_SwingSettlesAboveAnchor() { /* SetGravitySign(-1), node Origin+(0,-2)... oyuncu yana açıyla bırakılır, 4 sn sonra oyuncu.y > anchor.y ve |x - anchor.x| < 0.5 */ }
// G8: sallanırken yön dönerse ip kopmaz ve sarkaç yeni yöne salınır.
[UnityTest] public IEnumerator G8_FlipMidSwing_KeepsRope_ReversesPendulum() { /* GrabWithRight, 1 sn salın, SetGravitySign(-1), 2 sn: hâlâ SwingingState, RightAnchor != null, oyuncu anchor'ın üstüne doğru yükseliyor */ }
// G8b (S1 aynası): ters yerçekiminde sallanırken tavana (yerçekimi tarafı) 45°'den az eğik çarpınca iner.
[UnityTest] public IEnumerator G8b_Flipped_SwingIntoCeiling_Lands() { }
```

- [ ] **Adım 2:** Koş, FAIL.
- [ ] **Adım 3:** Uygula.
- [ ] **Adım 4:** Koş: G7–G8b + `SwingRulesTests`, `SlingshotRulesTests`, `MovingNodeRulesTests`, `SpiralNodeRulesTests`, `FlowerNodeRulesTests` PASS.
- [ ] **Adım 5:** Commit (istenirse): `feat(gravity): tek ve çift kanca ters yerçekiminde (GF4)`.

---

### GF5: Yerçekimi bölgesi `#code`

**Dosyalar:** Yeni: `Gravity/GravityDirection.cs`, `Gravity/GravityZoneSelection.cs`, `Gravity/GravityZone.cs`, `Gravity/GravityZoneTracker.cs`. Test: `Tests/EditMode/GravityZoneSelectionTests.cs`, `GravityRulesTests.cs`.

**Arayüzler — üretir:**
- `public enum GravityDirection { Down, Up }`, `public static int ToSign(this GravityDirection d)` (Down → +1, Up → −1)
- `public sealed class GravityZoneSelection<TZone>`: `void Enter(TZone z)`, `void Exit(TZone z)`, `void Clear()`, `bool TryGetActive(out TZone z)` — en son girilen ve hâlâ içinde olunan; aynı bölgeye ikinci `Enter` onu en sona taşır.
- `public class GravityZone : MonoBehaviour` — `[SerializeField] GravityDirection direction`; `GravityDirection Current { get; }`; `event Action<GravityZone> DirectionChanged`. `BoxCollider2D` trigger zorunlu (`RequireComponent`). Uyuyan odada (`OnDisable`) tracker'a çıkış bildirir.
- `public class GravityZoneTracker : MonoBehaviour` (oyuncuda) — trigger'larla seçimi günceller, aktif bölgenin `Current.ToSign()`'ını, yoksa +1'i `SetGravitySign`'a verir; aktif bölgenin `DirectionChanged`'ini dinler; `public void Recompute()` — listeyi temizler, `Physics2D.OverlapBox` ile oyuncunun kutusundaki bölgeleri yeniden toplar (respawn için).
- Respawn: tracker `PlayerHealth`/`RespawnManager` respawn sonrası `Recompute()` çağırır (kanca noktası `docs/systems/death-respawn.md`'den seçilir).

- [ ] **Adım 1: EditMode testleri yaz**

```csharp
[Test] public void Empty_HasNoActive() { Assert.False(sel.TryGetActive(out _)); }
[Test] public void LastEntered_Wins() { sel.Enter(a); sel.Enter(b); Assert.AreEqual(b, Active()); }
[Test] public void ExitLast_FallsBackToPrevious() { sel.Enter(a); sel.Enter(b); sel.Exit(b); Assert.AreEqual(a, Active()); }
[Test] public void ReEnter_MovesToTop() { sel.Enter(a); sel.Enter(b); sel.Enter(a); Assert.AreEqual(a, Active()); }
[Test] public void ExitUnknown_NoOp() { sel.Enter(a); sel.Exit(b); Assert.AreEqual(a, Active()); }
```

- [ ] **Adım 2: PlayMode testleri yaz**

```csharp
// G9: Up bölgesine düşerek girince hız korunur, yön döner.
[UnityTest] public IEnumerator G9_EnterUpZone_KeepsVelocity_FlipsGravity() { /* bölge Origin altında; Velocity (2,-6) ile gir; giriş adımında |ΔV| < bir yerçekimi adımı; GravitySign == -1 */ }
// G10: bölgeden çıkınca Down.
[UnityTest] public IEnumerator G10_ExitZone_ReturnsToDown() { }
// G10b (inceleme odağı 1): kenarı açık Up bölgesinde 5 sn salınım: oyuncu takılmaz, |velocity.y| bir giriş hızını %10'dan fazla aşmaz, GravitySign yalnızca ±1.
[UnityTest] public IEnumerator G10b_OpenEdgeZone_BobsWithoutGrowth() { }
// G11 (inceleme odağı 4): bölgenin içinde Teleport + Recompute → bölgenin yönü; dışında → Down.
[UnityTest] public IEnumerator G11_Recompute_AfterTeleport_DerivesFromPosition() { }
// G11b: üst üste iki bölge, son girilen kazanır; ondan çıkınca alttaki geçerli.
[UnityTest] public IEnumerator G11b_OverlappingZones_LastEnteredWins() { }
```

- [ ] **Adım 3:** Koş, FAIL. **Adım 4:** Uygula. **Adım 5:** Koş: hepsi PASS (EditMode + PlayMode, sayılarıyla).
- [ ] **Adım 6:** Commit (istenirse): `feat(gravity): yerçekimi bölgesi ve oyuncu takipçisi (GF5)`.

---

### GF6: Yerçekimi node'u `#code`

**Dosyalar:** Yeni: `Player/Nodes/Rotation/GravityFlipRotationEffect.cs`, `Gravity/GravityDirectionEventChannelSO.cs` + asset `Gravity/SO/GravityDirectionChanged.asset`; `GravityZone.cs`'e `Flip()` ve `ResetToAuthored()`. Prefab: `Prefab/New/Node/Node-FullRotation.prefab`'ın varyantı `Node-GravityFlip.prefab` (`unity command eval` ile).

**Arayüzler:**
- `GravityZone.Flip()` — `Current`'ı tersine çevirir, `DirectionChanged` + kanal (`Raise(this, Current)`) yayınlar.
- `GravityZone.ResetToAuthored()` — yazılan yöne döner, değiştiyse aynı yayınları yapar. `PlayerHealth.OnDeath`'e abone (collectible kalıbı), **respawn'daki `Recompute`'tan önce** çalışmalı; sıra gerekçesi bir satır yorumla.
- `GravityDirectionEventChannelSO : ScriptableObject` — `event Action<GravityZone, GravityDirection> OnRaised`, `void Raise(GravityZone, GravityDirection)` (`TransformEventChannelSO` kalıbı).
- `GravityFlipRotationEffect : MonoBehaviour, IFullRotationEffect` — `[SerializeField] GravityZone zone`; `OnFullRotationCompleted() => zone.Flip()`. Node `restrictionMode = OncePerConnection`.

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
// G12: oda bölgesinin içinde node etrafında 360° → GravitySign döner, ip kopmaz.
[UnityTest] public IEnumerator G12_FullRotation_FlipsRoomZone() { /* odayı kaplayan Down bölgesi + FullRotationNode + effect; GrabExistingWithRight; tam tur (MeasureRotation ile ≥ 360) → zone.Current == Up, GravitySign == -1, SwingingState */ }
// G12b: aynı tutunuşta ikinci 360° yeniden çevirmez (OncePerConnection); bırak-tutun sonra çevirir.
[UnityTest] public IEnumerator G12b_OncePerConnection() { }
// G13: ölünce bölge yazıldığı yöne, oyuncu da respawn konumuna göre yöne döner.
[UnityTest] public IEnumerator G13_Death_ResetsZone_ThenRecomputes() { }
// G13b: odadan çıkınca Down; geri dönünce bölgenin son yönü (ölüm yoksa korunur).
[UnityTest] public IEnumerator G13b_LeaveAndReturn_ZoneKeepsDirection() { }
```

- [ ] **Adım 2:** Koş, FAIL. **Adım 3:** Uygula, prefab varyantını kur. **Adım 4:** Koş, hepsi PASS.
- [ ] **Adım 5:** Commit (istenirse): `feat(gravity): bir tur dönülünce oda bölgesini çeviren node (GF6)`.

---

### GF7: Görsel takla ve yer tutucu oklar `#code`

**Dosyalar:** Yeni: `Player/Visual/PlayerGravityVisual.cs`, `Gravity/GravityArrowsVisual.cs`, `Shader/UiGravityArrows.shader` (ya da proje shader klasörünün adlandırmasına uy) + material. Değişir: `PlayerAnimationController.cs` (`:98–115` flipX), `PlayerEyesController.cs` (`:228`, `:249`), görsel ayar SO'su (`PlayerStatsSO` ya da mevcut bir görsel SO; uygulayan seçer): `GravityFlipVisualDuration = 0.15f`.

- **Görsel kök:** sprite/göz/kol görsellerinin ebeveyni; Rigidbody'li obje döndürülmez. Sahnede yoksa `unity command eval` ile "Visual" çocuğu kurulur (Player sahne objesi; prefab değil).
- `PlayerGravityVisual` `GravityChanged`'i dinler; hedef açı (+1 → 0°, −1 → 180°), dönüş yönü yatay hız işaretinden (≈0 ise baktığı yön). Yarıda yön değişirse mevcut açıdan yeni hedefe yay; baştan başlamaz (`UiSpring` değil, sabit süreli yay; DOTween ya da elle — uygulayan seçer).
- 180°'de X de aynalandığı için `flipX` hesabı `GravitySign < 0` iken tersine çevrilir; gözler aynı.
- `GravityArrowsVisual`: bir `GravityZone`'a bağlı; bölgenin boyutunda bir quad, shader yerçekimi yönünde kayan ok deseni (UiConcrete/UiDither kalıbı; yeni texture yok). Kanalı dinler, yön değişince desen yönü ve renk (mavi aşağı, kırmızı yukarı — yer tutucu) değişir. Son görünüş ayrı bir `#art` task'ı.

- [ ] **Adım 1:** `PlayerGravityVisual`'in saf açı mantığı ayrılabiliyorsa (`GravityFlipVisualMath.Step(current, target, dir, dt, duration)`) EditMode testi: `Step` 0.15 sn'de 0→180, yarıda hedef 0 olursa geri döner, hedef aynıysa sabit.
- [ ] **Adım 2:** Uygula.
- [ ] **Adım 3:** Play Mode çekimi: tavanda yürüyen oyuncu (`capture_game_view`) + Up/Down bölgeleri; PNG'leri `docs/` dışına, scratch'e; rapora koy.
- [ ] **Adım 4:** Derleme + bütün testler PASS.
- [ ] **Adım 5:** Commit (istenirse): `feat(gravity): takla görseli ve yer tutucu ok deseni (GF7)`.

---

### GF8: Test odası ve doküman `#level`

- Test odası (mevcut bir test sahnesi ya da yeni oda, `unity command eval`): (a) kenarı açık Up bölgesi, (b) tavan + taban koridoru, ters duvar ve kenar, (c) node'lu oda (odayı kaplayan bölge + `Node-GravityFlip`), (d) ters yerçekimiyle yukarı oda geçişi + üst odanın girişinde Up bölgesi, (e) ters yerçekiminde tek yönlü ve hareketli platform, launch pad.
- Kontrol et ve rapora yaz: `RoomTransitionTrigger` yukarı geçiş desteği ters yerçekiminde yanlış yöne itiyor mu; kamerada dikey önden bakma var mı. Varsa ayrı task öner, düzeltme.
- Doküman: yeni `docs/systems/gravity.md` (mekanik başına bir dosya; `systems/README.md`'ye satır), GDD §6.2'ye satır, `bozulmamali-davranislar.md`'ye "G — Yerçekimi" bölümü (G1–G13b, tarihleriyle), `movement-core.md`/`wall-movement.md`/`grapple.md`'ye birer "ters yerçekimi" notu ve "Son kod doğrulaması" tarihi.

### GF9: Gamepad his testi `#test`

İnsan yapar. Bakılacaklar: dönüş okunuyor mu (takla 0.15 sn yeterli mi), sınırda salınım eğlenceli mi rahatsız mı, tavanda zıplama/coyote/duvar aynı his mi, node'un 360° çevirmesi sallanırken iyi hissettiriyor mu, OncePerConnection doğru mu. Notlar `feel-notlari.md`'ye.

---

## Önerilen takvim (TASKS.md'ye eklemeden önce kullanıcı onayı)

| Gün | Task'lar (mevcutla toplam ≤ 4) |
|---|---|
| 2026-11-29 Paz | GF1, GF2, GF3 |
| 2026-11-30 Pzt | GF4, GF5, GF6 |
| 2026-12-01 Sal | GF7, GF8, GF9 |
| 2026-12-02 Çar | tampon önerisi |

Her `#code` task kendi otomatik testleriyle gelir; insan doğrulaması GF9.
