# Hyper dash / wavedash: uygulama planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Yerde (ya da dash sırasında yere değerek) çapraz aşağı dash + zıplama, alçak, uzun ve hızlı bir zıplama (`AirEntry.Hyper()`) versin. Hit-stop sırasında basılan zıplama kaybolmasın.

**Architecture:** Koşul `DashState.FixedUpdateState`'te, bitiş kontrolünden önce bakılır. Yön ve hız hesabı `DashState`'te iki saf statik metottur (EditMode testli). Hyper `NormalState`'e yeni `AirEntry.Hyper()` profiliyle geçer. Geç hyper'daki yenileme `NormalState.OnLand` ile ortak `PlayerController.RefillOnLand()`'dan gelir. Hit-stop buffer düzeltmesi `PlayerController.Update`'te yapılır. Respawn dondurması yeni `_isRespawning` bayrağıyla hit-stop'tan ayrılır.

**Tech Stack:** Unity 6000.3.10f1, C#, NUnit (EditMode + PlayMode), Unity Pipeline CLI (`unity command ...`).

**Spec:** `docs/superpowers/specs/2026-12-01-hyper-dash-design.md`

## Global Constraints

- Kod `Assets/Scripts/New-Scripts/Player/` altında, namespace `New_Scripts.Player` / `New_Scripts.Player.States`, assembly `RockTheGame.Runtime`. Yeni asmdef bağımlılığı yok.
- Yorumlar Türkçe XML doc (çevredeki dosyalar gibi), tanımlayıcılar İngilizce.
- Yeni `PlayerStatsSO` alanları `[Header("Hyper")]` altında, başlangıç değerleri spec'teki gibi: `HyperEnabled` true, `HyperSpeedX` 30, `HyperJumpYMultiplier` 0.5, `HyperRefillDelay` 0.1, `HyperMinAxis` 0.3.
- Kapsam dışı (spec "Hedef değil"): super, duvardan dash iptali, ters hyper, kenardan taşınca geç hyper, hareketli platform ek hızı, eğilme/hitbox, yeni görsel/ses. Bunlara dokunma.
- `HyperEnabled` kapalıyken oyunun hissi değişmemeli. Tek istisna hit-stop buffer düzeltmesi (ve bu planın eklediği respawn'da buffer temizliği, aşağıda "Spec'ten sapmalar").
- `docs/GDD.md`'ye dokunulmaz.
- Unity CLI komutları **Bash aracıyla** (Git Bash) çalıştırılır. PowerShell 5.1, `eval` kodundaki çift tırnakları bozar.
- Derleme: `unity command recompile`, sonra `unity command recompile_status` `completed` / `up_to_date` olana kadar sorgulanır. Hata satırları (`error CS`) `%LOCALAPPDATA%/Unity/Editor/Editor.log`'dan okunur.
- PlayMode: `unity command run_tests --mode playmode --async_tests true --filter <FullName>`, ardından `unity command test_status` bitene kadar sorgulanır. Test başına sonuç `%USERPROFILE%/AppData/LocalLow/Astrobotiq/RockTheGame/TestResults.xml`'dedir.
- Çalışma ağacında ilgisiz değişiklikler var (materyaller, URP asset'leri, ProjectSettings, `_Recovery`, `SpikeTuft`, `InitTestScene...`). **Her commit yalnızca adı verilen dosyaları `git add <yol>` ile ekler.** `git add -A` / `git add .` / `git commit -a` yok. Push yok. Commit mesajının sonuna oturumun kendi Co-Authored-By satırı eklenir.
- Mevcut bir test kırılırsa testi değiştirme. Dur ve raporla (CLAUDE.md kural 3: kural testleri geliştiricinin onayından geçer).
- Testler `PlayerStats.asset`'i değiştirilmiş bırakmaz. Test içinde değiştirilen her stat (`HyperEnabled`, `HitStopDuration`) `[UnityTearDown]`'da eski değerine döner. `SetDirty` çağrılmaz.

## Spec'ten sapmalar ve netleştirmeler (geliştiriciye bildirilecek)

1. **L2 ve W2 de değişmeli.** Spec yalnızca D2'ye hyper eklenmesini söylüyor. Ama L2 (slingshot) ve W2 (stamina) de yenileme kaynaklarını "yalnızca" diye sayıyor ve geç hyper ikisini de yeniliyor. Task 6 üçüne de aynı notu ekler.
2. **Geç yenileme penceresi 4 adım.** Spec "0.10–0.16, 3 fizik adımı" diyor. Kontrol dash zamanlayıcısı 0.10, 0.12, 0.14 ve 0.16'yken yapılır. Sonuncusu dash'in bitiş adımıdır ve hyper kontrolü bitişten önce geldiği için o adım da sayılır. Yani pencere 0.06 sn uzunluğunda ama 4 kontrol adımı var. Zamanlayıcı kayan nokta olduğu için karşılaştırma bitiş kontrolüyle aynı epsilon'u kullanır (`_dashTimer + 1e-4f >= HyperRefillDelay`).
3. **Respawn buffer'ı temizler.** Ölüm hit-stop'u (`PlayerHealth.PlayBurst`) oyuncu kapanmadan önce başlar. Düzeltmeyle o sırada basılan zıplama buffer'a yazılır, respawn dondurmasında azalmaz ve oyuncu doğunca zıplardı. Bu yüzden `OnStartRespawn` buffer'ı sıfırlar. Küçük bir davranış değişikliği: ölmeden hemen önce basılan zıplama da artık respawn'a taşınmaz.
4. **Hit-stop ile respawn ayrımı.** `_isPaused` hem hit-stop'ta hem respawn'da true oluyor. Hit-stop bayrağı tutmak yetmez: ölüm hit-stop'unun bitiş olayı, oyuncu kapandığı için (`OnDisable` aboneliği kaldırır) gelmeyebilir ve bayrak takılı kalır. Bu yüzden ayrım `OnStartRespawn`/`OnEndRespawn`'da tutulan yeni `_isRespawning` bayrağıyla yapılır.
5. **`CelesteVariableJump`.** `Hyper()` yerden zıplamayla aynı profil (`VariableJump` açık). Deneme modu açılırsa ilk dikey hız `HoldJumpSpeed` ile düşer, yani spec'teki "dikey hız = JumpVelocity × 0.5" yalnızca mod kapalıyken (bugünkü asset) birebir doğru. Testler beklenen değeri iki moda göre hesaplar.
6. **Aynı karede dash + zıplama.** `NormalState.UpdateGround`'da `CheckLeaveGround`, `CheckDashTransition`'dan önce çalışır. Yerde ikisine aynı karede basmak normal zıplama + hava dash'i verir, hyper vermez. Bu değiştirilmiyor, playtest listesinde.
7. **Ortak geri bildirim.** "Zıplama sesi, tozu ve titreşimi normal zıplamayla aynı" olsun diye `NormalState.CheckLeaveGround`'daki üç satır `PlayerController.PlayJumpFeedback()`'e taşınır ve iki yol da onu çağırır.

## Review Focus

1. **Zıplama dash'in son adımında, yani bitiş adımında geliyor.** Hyper bitişe üstün gelmeli ve gecikme dolduğu için yenilemeli. → Task 4: `HY3b_JumpOnLastDashStep_StillHyperWithRefill`.
2. **Erken hyper'dan hemen sonraki hava adımı.** Sensör hâlâ yeri görüyor olabilir. Oyuncu tekrar inmemeli (`OnLand` çalışırsa dash hakkı yanlışlıkla yenilenir). → Task 4: `HY3_EarlyJump_NoRefill_LateJump_Refills` içinde 3 adım sonra `IsInNormalAir` ve `!HasDashCharge`.
3. **Ölüm hit-stop'unda basılan zıplama respawn'dan sonra zıplatmamalı.** → Task 3: `HY2c_RespawnFreeze_DoesNotBufferJump_AndClearsBuffer`.
4. **`HyperEnabled` kapalıyken de hit-stop'ta basılan zıplama buffer'a yazılmalı** (düzeltme bayraktan bağımsız). → Task 3: `HY2b_HitStopBuffersJump_EvenWhenHyperDisabled`.
5. **Hyper mesafesi kare hızına bağlı olmamalı** (spec'in "başarısız sayılır" maddesi). → Task 5: `HY7b_HyperDistance_DoesNotDependOnFrameRate`.

## Güncelleme sırası (doğrulandı)

- Yerde dash `NormalState.UpdateGround` → `CheckDashTransition` ile **Update**'te başlar. `DashState.EnterState` → `NotifyImpact` → `HitStopEvents.RequestHitStop`. `HitStopManager.OnTriggerRequested` `HitStopStarted`'ı eşzamanlı yayınlar → `PlayerController.OnPauseStarted` (`_isPaused` true, hız önbelleğe). Hit-stop boyunca bugün hem `Update` hem `FixedUpdate` atlanıyor; bu yüzden o sırada basılan zıplama (`IsJumpPressed`, tek kare) kayboluyor.
- `JumpBufferTimer` `PlayerController.Update`'te yazılır ve `Time.deltaTime` ile azalır.
- `FixedUpdate` sırası: `CurrentState.FixedUpdateState()` → `physicsHandler.Move(...)`. Sensörler (`IsGrounded`) `Move` içinde `UpdateSensors` ile yenilenir. Dash adımında okunan `IsGrounded` bir önceki adımın `Move`'undan gelir. İlk dash adımında (zamanlayıcı 0) bu, dash öncesi yerdeki adımdır, yani doğru.
- Hyper geçişi `FixedUpdateState` içinden: `TransitionToState(new NormalState(..., AirEntry.Hyper()))` → `EnterState` → `ApplyAirVelocity` `Velocity`'yi yukarı hızla yazar. Aynı `FixedUpdate`'teki `Move` oyuncuyu yukarı taşır (`isDashing` false, `IsInNormalAir` true, yani tavan düzeltmesi açık).
- Sonraki adım `FixedUpdateAir`: iniş koşulu `IsGrounded && Up(_currentVelocity.y) <= 0.01f`. `_currentVelocity.y` 8 > 0 olduğu için sensör yeri görse bile iniş olmaz. Normal yerden zıplamayla aynı desen. Review Focus 2 bunu test eder.
- `DashState`'e giriş noktaları: `NormalState` (yer ve hava), `WallClimbingState`, `WallSlidingState`. Koşul hepsinde aynı çalışır.

---

### Task 1: Hyper alanları, `AirEntry.Hyper()` ve saf hyper matematiği

**Files:**
- Modify: `Assets/Scripts/New-Scripts/Player/PlayerStatsSO.cs` (Dash bloğundan sonra, `DashSpeed`'in altına)
- Modify: `Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset` (yalnızca `eval` ile yeniden serileştirilir, elle yazılmaz)
- Modify: `Assets/Scripts/New-Scripts/Player/States/AirEntry.cs`
- Modify: `Assets/Scripts/New-Scripts/Player/States/DashState.cs` (yalnızca iki statik metot, davranış yok)
- Modify: `Assets/Tests/EditMode/AirEntryTests.cs`
- Create: `Assets/Tests/EditMode/HyperDashMathTests.cs`
- Modify: `docs/superpowers/specs/2026-12-01-hyper-dash-design.md` (durum satırı)

**Interfaces:**
- Produces:
  - `PlayerStatsSO`: `[Header("Hyper")] public bool HyperEnabled = true; public float HyperSpeedX = 30f; public float HyperJumpYMultiplier = 0.5f; public float HyperRefillDelay = 0.1f; public float HyperMinAxis = 0.3f;`. Her birine Türkçe `[Tooltip]` (spec'teki "Not" sütunu).
  - `AirEntry`: `public readonly bool IsHyper;`, private kurucuya `bool isHyper = false` (son parametre), `public static AirEntry Hyper()` → `new AirEntry(true, variableJump: true, isHyper: true)`. Yani `Jump(false)` ile aynı alanlar + `IsHyper`. Sınıf özetindeki tabloya satır: `| Hyper | Jump(false) ile aynı tam kural, IsHyper | HY |`.
  - `DashState`:
    - `public static bool IsHyperDirection(Vector2 direction, int gravitySign, float minAxis)` → `-direction.y * gravitySign >= minAxis && Mathf.Abs(direction.x) >= minAxis`. `direction` normalize kabul edilir.
    - `public static Vector2 HyperVelocity(float directionX, float speedX, float jumpVelocity, float yMultiplier, int gravitySign)` → `(Mathf.Sign(directionX) * speedX, jumpVelocity * yMultiplier * gravitySign)`.

- [ ] **Step 1: `HyperDashMathTests` yaz** (namespace `RockTheGame.Tests.EditMode`)

```csharp
[TestCase(0.7071f, -0.7071f, 1, true)]    // 45° sağ-aşağı
[TestCase(-0.7071f, -0.7071f, 1, true)]   // 45° sol-aşağı
[TestCase(0.9397f, -0.3420f, 1, true)]    // 20°
[TestCase(0.9659f, -0.2588f, 1, false)]   // 15°: aşağı bileşen < 0.3
[TestCase(0.3420f, -0.9397f, 1, true)]    // 70°
[TestCase(0.2588f, -0.9659f, 1, false)]   // 75°: yatay bileşen < 0.3
[TestCase(1f, 0f, 1, false)]              // yatay
[TestCase(0f, -1f, 1, false)]             // düz aşağı
[TestCase(0.7071f, 0.7071f, 1, false)]    // çapraz yukarı
[TestCase(0.7071f, 0.7071f, -1, true)]    // ters yerçekiminde çapraz yukarı = "aşağı"
[TestCase(0.7071f, -0.7071f, -1, false)]
public void IsHyperDirection_DiagonalTowardGravityOnly(float x, float y, int g, bool expected) =>
    Assert.AreEqual(expected, DashState.IsHyperDirection(new Vector2(x, y), g, 0.3f));

[Test] public void HyperVelocity_IgnoresStickAngle_UsesSignOnly() {
    Assert.AreEqual(new Vector2(30f, 8f), DashState.HyperVelocity(0.34f, 30f, 16f, 0.5f, 1));
    Assert.AreEqual(new Vector2(30f, 8f), DashState.HyperVelocity(0.94f, 30f, 16f, 0.5f, 1));
    Assert.AreEqual(new Vector2(-30f, 8f), DashState.HyperVelocity(-0.7f, 30f, 16f, 0.5f, 1)); }
[Test] public void HyperVelocity_FlippedGravity_MirrorsY() =>
    Assert.AreEqual(new Vector2(30f, -8f), DashState.HyperVelocity(0.7f, 30f, 16f, 0.5f, -1));
```

`AirEntryTests`'e:
```csharp
[Test] public void Hyper_SameAsGroundJump_WithHyperFlag() {
    AssertEntry(AirEntry.Hyper(), true, variable: true);
    Assert.IsTrue(AirEntry.Hyper().IsHyper);
    Assert.IsFalse(AirEntry.Jump(false).IsHyper);
    Assert.IsFalse(AirEntry.Fall().IsHyper); }
```

- [ ] **Step 2:** `unity command recompile` → derleme hatası (`DashState.IsHyperDirection`, `AirEntry.Hyper` yok). `Editor.log`'da `error CS0117`/`CS0103`.
- [ ] **Step 3:** `PlayerStatsSO` alanlarını, `AirEntry.IsHyper`/`Hyper()`'ı ve iki statik metodu yukarıdaki imzalarla ekle.
- [ ] **Step 4:** Derle (temiz). `unity command run_tests --mode EditMode --filter RockTheGame.Tests.EditMode.HyperDashMathTests` ve `--filter RockTheGame.Tests.EditMode.AirEntryTests` → tümü PASS.
- [ ] **Step 5: Asset'e yeni alanları yaz.** Unity eksik alanları kodun varsayılanıyla yükler. Asset'in YAML'ına girmeleri için yeniden kaydet (Bash):

```bash
unity command eval 'var s = UnityEditor.AssetDatabase.LoadAssetAtPath<New_Scripts.Player.PlayerStatsSO>("Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset"); UnityEditor.EditorUtility.SetDirty(s); UnityEditor.AssetDatabase.SaveAssetIfDirty(s); return s.HyperEnabled + " " + s.HyperSpeedX + " " + s.HyperJumpYMultiplier + " " + s.HyperRefillDelay + " " + s.HyperMinAxis;'
```
Beklenen dönüş: `True 30 0.5 0.1 0.3`. Sonra `git diff Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset`: yalnızca 5 yeni satır (`HyperEnabled: 1`, `HyperSpeedX: 30`, `HyperJumpYMultiplier: 0.5`, `HyperRefillDelay: 0.1`, `HyperMinAxis: 0.3`). Başka bir alan değiştiyse dur ve raporla. Yalnızca `m_EditorClassIdentifier` satırı Unity tarafından yeniden yazıldıysa bırak ve commit mesajında belirt.
- [ ] **Step 6:** Spec'in 3. satırındaki "Durum: onay bekliyor"u "Durum: onaylandı (1 Aralık 2026)" yap.
- [ ] **Step 7: Commit** (spec ve plan ilk kez bu commit'e girer)

```bash
git add docs/superpowers/specs/2026-12-01-hyper-dash-design.md docs/superpowers/plans/2026-12-01-hyper-dash.md \
  Assets/Scripts/New-Scripts/Player/PlayerStatsSO.cs Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset \
  Assets/Scripts/New-Scripts/Player/States/AirEntry.cs Assets/Scripts/New-Scripts/Player/States/DashState.cs \
  Assets/Tests/EditMode/AirEntryTests.cs Assets/Tests/EditMode/HyperDashMathTests.cs Assets/Tests/EditMode/HyperDashMathTests.cs.meta
git commit -m "feat(hyper): ayarlar, Hyper hava profili ve yön/hız hesabı (davranış yok)"
```

### Task 2: Ortak yenileme ve zıplama geri bildirimi (davranış değişmez)

**Files:**
- Modify: `Assets/Scripts/New-Scripts/Player/PlayerController.cs` (Ability & Resource Management bölgesi)
- Modify: `Assets/Scripts/New-Scripts/Player/States/NormalState.cs` (`OnLand`, `CheckLeaveGround`)

**Interfaces:**
- Produces:
  - `public void PlayerController.RefillOnLand()`: tam olarak `OnLand`'in bugünkü sırası: `ResetDash(); ResetSlingshot(); RefillWallStamina(); ColorController.ResetAllColors(); ResetWallSlideTime();`. Özet yorumu: "Sıra D2/L2/W2'ye bağlı; NormalState.OnLand ve hyper (DashState) ortak kullanır."
  - `public void PlayerController.PlayJumpFeedback()`: `CheckLeaveGround`'daki üç satır (null kontrollü `Audio.PlayJump()`, `VFX.PlayJumpDust()`, `HapticManager.Instance.Vibrate(VibrationSettings.Jump)`).
- `NormalState.OnLand`: `IsOnGround`/`IsSlingshotFlight`/hız y=0/anchor'lar null aynı yerde kalır, beş satırın yerine `_context.RefillOnLand();`, iniş sesi/tozu/titreşimi aynı yerde kalır. `CheckLeaveGround`: üç satırın yerine `_context.PlayJumpFeedback();`. `HandleCoyoteJump`'a dokunma (orada toz yok).

- [ ] **Step 1:** Yeni test yok (saf refactor). Kanıt, mevcut kural testleri. Önce bugünkü durumu kaydet: `unity command run_tests --mode playmode --async_tests true --filter RockTheGame.Tests.PlayMode.DashRulesTests` ve aynısını `SlingshotRulesTests`, `WallRulesTests` için çalıştır. Hepsi PASS olmalı (değilse dur, raporla).
- [ ] **Step 2:** İki metodu ekle, `NormalState`'i onları çağıracak şekilde değiştir.
- [ ] **Step 3:** Derle (temiz). Step 1'deki üç filtre → PASS, sayılar Step 1 ile aynı.
- [ ] **Step 4: Commit**

```bash
git add Assets/Scripts/New-Scripts/Player/PlayerController.cs Assets/Scripts/New-Scripts/Player/States/NormalState.cs
git commit -m "refactor(player): iniş yenilemesi ve zıplama geri bildirimi ortak metotta (hyper ile paylaşılacak)"
```

### Task 3: Hit-stop sırasında zıplama buffer'a yazılır

**Files:**
- Modify: `Assets/Scripts/New-Scripts/Player/PlayerController.cs` (`Update`, `OnStartRespawn`, `OnEndRespawn`, yeni alan)
- Create: `Assets/Tests/PlayMode/HyperRulesTests.cs`

**Interfaces:**
- Produces (PlayerController):
  - `private bool _isRespawning;` → `OnStartRespawn`'da true + `ConsumeJumpBuffer()`, `OnEndRespawn`'da false (`_isPaused = false` ile aynı yerde).
  - `Update` sırası:
    ```
    if (PauseManager.BlocksGameplay || _isRespawning) return;      // pause menüsü ve respawn: yazma yok
    if (Input.IsJumpPressed) JumpBufferTimer = Stats.JumpBufferDuration;
    else if (!_isPaused && JumpBufferTimer > 0f) JumpBufferTimer -= Time.deltaTime;   // hit-stop'ta azalmaz
    if (_isPaused) return;                                          // hit-stop: durum güncellenmez
    CurrentState?.UpdateState();
    ```
    Bu noktada `_isPaused` yalnızca hit-stop'u gösterir. `IsPaused` özelliğinin anlamı değişmez.
- Produces (test dosyası, sonraki task'lar kullanır): `public class HyperRulesTests : PlayerRuleTestBase` (namespace `RockTheGame.Tests.PlayMode`), yardımcılar:
  - `void FillJumpBuffer(float seconds = 1f)`: `<JumpBufferTimer>k__BackingField`'ı yansımayla yazar (`PlayerRuleTestBase`'in `Input` alanı kalıbı). 1 sn, `WaitForFixedUpdate` ile sonraki adım arasında bir karenin buffer'ı bitirmesini önler.
  - `void DashNow(Vector2 stick)`: `Input.LeftStick = stick; Input.IsDashPressed = true; ApplyInputNow(); Input.IsDashPressed = false;` + `Assert.IsInstanceOf<DashState>`.
  - `IEnumerator StandOnFloor()`: `LandOnFloor()` + `WaitForHitStopEnd()`.
  - `[UnitySetUp] SaveStats` / `[UnityTearDown] RestoreStats`: `HyperEnabled` ve `HitStopDuration`'ı saklar ve geri yazar, ayrıca `Player.SetGravitySign(1)`.

- [ ] **Step 1: Testleri yaz**
  - `HY2b_HitStopBuffersJump_EvenWhenHyperDisabled`: `HitStopDuration = 0.5f`, `HyperEnabled = false`. `StandOnFloor`, `DashNow((1,-1).normalized)`, `Assert.IsTrue(Player.IsPaused, "hit-stop başlamadı")`. `Input.IsJumpPressed = true; yield return null; Input.IsJumpPressed = false;` → `Assert.IsTrue(Player.IsPaused)` ve `Assert.AreEqual(Player.Stats.JumpBufferDuration, Player.JumpBufferTimer, 1e-6f, "hit-stop'ta yazılmalı")`. İki kare daha bekle, hâlâ `IsPaused` iken aynı eşitlik ("donma boyunca azalmamalı").
  - `HY2c_RespawnFreeze_DoesNotBufferJump_AndClearsBuffer`: `FillJumpBuffer(); Player.OnStartRespawn();` → `Assert.AreEqual(0f, Player.JumpBufferTimer)`. `Input.IsJumpPressed = true; yield return null; Input.IsJumpPressed = false;` → hâlâ 0. `Player.OnEndRespawn();`.
- [ ] **Step 2:** `unity command run_tests --mode playmode --async_tests true --filter RockTheGame.Tests.PlayMode.HyperRulesTests` → iki test FAIL (buffer 0 kalır / buffer temizlenmez).
- [ ] **Step 3:** `PlayerController` değişikliklerini yap.
- [ ] **Step 4:** Derle (temiz). Aynı filtre → PASS. Ayrıca `--filter RockTheGame.Tests.PlayMode.ToleranceRulesTests` ve `--filter RockTheGame.Tests.PlayMode.SlingshotRulesTests` → PASS (buffer ve slingshot hit-stop'u).
- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/New-Scripts/Player/PlayerController.cs Assets/Tests/PlayMode/HyperRulesTests.cs Assets/Tests/PlayMode/HyperRulesTests.cs.meta
git commit -m "fix(player): hit-stop sırasında basılan zıplama kaybolmuyor; respawn buffer'ı temizler"
```

### Task 4: Hyper geçişi (`DashState`) ve `NormalState.IsHyperFlight`

**Files:**
- Modify: `Assets/Scripts/New-Scripts/Player/States/DashState.cs`
- Modify: `Assets/Scripts/New-Scripts/Player/States/NormalState.cs` (`BeginAir`, yeni alan/özellik)
- Modify: `Assets/Tests/PlayMode/HyperRulesTests.cs`

**Interfaces:**
- Consumes: Task 1 (`HyperEnabled`, `HyperSpeedX`, `HyperJumpYMultiplier`, `HyperRefillDelay`, `HyperMinAxis`, `AirEntry.Hyper()`, `IsHyperDirection`, `HyperVelocity`), Task 2 (`RefillOnLand`, `PlayJumpFeedback`), Task 3 (yardımcılar).
- Produces:
  - `DashState.Elapsed` → `public float Elapsed => _dashTimer;` (test ve teşhis için).
  - `private bool TryHyper()` `DashState` içinde. `FixedUpdateState`'in **ilk satırında** `if (TryHyper()) return;`, bitiş kontrolünden önce. Sıra:
    1. `HyperEnabled`, `_context.IsGrounded`, `_context.JumpBufferTimer > 0f`, `IsHyperDirection(_dashDirection, _context.GravitySign, _stats.HyperMinAxis)`; biri yoksa false.
    2. `_context.ConsumeJumpBuffer()`.
    3. `_dashTimer + 1e-4f >= _stats.HyperRefillDelay` ise `_context.RefillOnLand()`.
    4. `_context.PlayJumpFeedback()`.
    5. `_context.TransitionToState(new NormalState(_context, HyperVelocity(_dashDirection.x, _stats.HyperSpeedX, _stats.JumpVelocity, _stats.HyperJumpYMultiplier, _context.GravitySign), AirEntry.Hyper()))`, true.
  - `NormalState`: `private bool _isHyperFlight;` `BeginAir`'de `= entry.IsHyper`. `public bool IsHyperFlight => !IsOnGround && _isHyperFlight;`.
- Test yardımcıları (bu task'ta eklenir):
  - `float ExpectedHyperUp()` → `v = JumpVelocity * HyperJumpYMultiplier`; `CelesteVariableJump` açıksa `PlayerStatsSO.HoldJumpSpeed(v, Mathf.Abs(Gravity), VarJumpTime)`, değilse `v`.
  - `IEnumerator StepWhileDashing(System.Action<float> lastElapsed)`: `DashState` sürdükçe `WaitForFixedUpdate` (Timeout'lu), son görülen `Elapsed`'i bildirir.
  - `bool IsHyper => Player.CurrentState is NormalState { IsHyperFlight: true };`

- [ ] **Step 1: Testleri yaz** (hepsi zeminde `StandOnFloor` ile başlar, aksi belirtilmedikçe):
  - `HY1_GroundDiagonalDashJump_GivesHyperVelocity_AtAnyAngle`: 20°, 45°, 70° için (`(cos a, -sin a)`). Her açıda `ResetPlayerAt(Origin)` + `WaitForGround` + `WaitForHitStopEnd`, `DashNow`, `FillJumpBuffer()`, `StepWhileDashing`. Sonra `Assert.IsTrue(IsHyper)`, `Assert.AreEqual(HyperSpeedX, Player.Velocity.x, 1e-3f)`, `Assert.AreEqual(ExpectedHyperUp(), Player.Velocity.y, 1e-3f)`.
  - `HY2_JumpPressedDuringHitStop_MakesHyper`: `HitStopDuration = 0.5f`. `DashNow((1,-1).normalized)`, `Assert.IsTrue(Player.IsPaused)`. Gerçek girdi: `Input.IsJumpPressed = true; yield return null; Input.IsJumpPressed = false;`, ardından `StepWhileDashing` → `Assert.IsTrue(IsHyper)`.
  - `HY3_EarlyJump_NoRefill_LateJump_Refills`:
    - Erken: `DashNow`, `FillJumpBuffer()`, `StepWhileDashing` → `IsHyper`, `Assert.IsFalse(Player.HasDashCharge)`. **Review Focus 2:** `yield return WaitFixedSteps(3)` → `AssertInAir()`, `Assert.IsFalse(Player.HasDashCharge, "hyper'dan sonraki adımda yeniden inildi")`.
    - Geç: `ResetPlayerAt` + zemin. `DashNow` (buffer yok), `while (Player.CurrentState is DashState d && d.Elapsed + 1e-4f < HyperRefillDelay) yield return new WaitForFixedUpdate();` → `Assert.IsInstanceOf<DashState>`, `FillJumpBuffer()`, bir `WaitForFixedUpdate` → `IsHyper`, `Assert.IsTrue(Player.HasDashCharge)`.
  - `HY3b_JumpOnLastDashStep_StillHyperWithRefill` (**Review Focus 1**): `DashNow`, `d.Elapsed + 1e-4f < DashDuration` sürdükçe adımla → hâlâ `DashState` (bitiş bir sonraki adım), `FillJumpBuffer()`, bir adım → `IsHyper`, `HasDashCharge` true.
  - `HY4_Wavedash_AirDashTouchingGround_IsHyper_AndLateRefillsAll`: zemin yok. `SpawnFloor(Origin.y - 4.5f)` (4 birim boşluk, 45°'de yaklaşık 7. adımda değer). `Player.UseSlingshot(); Player.ConsumeWallStamina(1f);`, havada `DashNow((1,-1).normalized)`. `DashState && !Player.IsGrounded` sürdükçe adımla → `Assert.IsInstanceOf<DashState>(..., "dash bitmeden yere değmedi")`, `Assert.GreaterOrEqual(d.Elapsed + 1e-4f, HyperRefillDelay, "kurulum: geç değmeli")`. `FillJumpBuffer()`, bir adım → `IsHyper`, `Velocity.x ≈ HyperSpeedX`, `HasDashCharge`, `CanSlingshot`, `CurrentWallStamina == MaxWallStamina`.
  - `HY5a_InAir_NoHyper`: zemin yok, `DashNow((1,-1).normalized)`, `FillJumpBuffer()`, `StepWhileDashing` → `Assert.IsFalse(IsHyper)`, son `Elapsed + 1e-4f >= DashDuration` (dash tam sürdü).
  - `HY5b_HorizontalDash_NoHyper` (`Vector2.right`) ve `HY5c_StraightDownDash_NoHyper` (`Vector2.down`): zeminde, aynı iki assert.
  - `HY6_FlippedGravity_Mirrored`: `SpawnCeiling(Origin.y + 0.53f)`, `Player.SetGravitySign(-1)`, `WaitForGround`, `WaitForHitStopEnd`, `DashNow(new Vector2(0.7071f, 0.7071f))`, `FillJumpBuffer()`, `StepWhileDashing` → `IsHyper`, `Velocity.x ≈ HyperSpeedX`, `Velocity.y ≈ -ExpectedHyperUp()`.
  - `HY8_HyperDisabled_NoHyper`: `HyperEnabled = false`, zeminde çapraz aşağı, `FillJumpBuffer()`, `StepWhileDashing` → `Assert.IsFalse(IsHyper)`, dash tam sürdü.
- [ ] **Step 2:** `--filter RockTheGame.Tests.PlayMode.HyperRulesTests` → derleme hatası (`Elapsed`, `IsHyperFlight` yok), sonra iskelet eklenince HY1–HY4, HY6 FAIL. HY5/HY8 bugün de geçer (doğru: hyper yokken kural zaten tutuyor).
- [ ] **Step 3:** `Elapsed`, `TryHyper`, `IsHyperFlight`'ı yukarıdaki sırayla yaz.
- [ ] **Step 4:** Derle (temiz). `HyperRulesTests` → tümü PASS. Ayrıca `DashRulesTests`, `AirEntryRulesTests` (H4 dash sonu), `SwapBlockRulesTests`, `FairyJarRulesTests` → PASS (dash'i okuyan sistemler).
- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/New-Scripts/Player/States/DashState.cs Assets/Scripts/New-Scripts/Player/States/NormalState.cs Assets/Tests/PlayMode/HyperRulesTests.cs
git commit -m "feat(hyper): yerde çapraz aşağı dash + zıplama hyper verir, geç zıplama iniş sayılır (HY1-HY6, HY8)"
```

### Task 5: Hyper inişi yatay hızı koşu hızına çeker

**Files:**
- Modify: `Assets/Scripts/New-Scripts/Player/States/NormalState.cs` (`FixedUpdateAir` iniş dalı)
- Modify: `Assets/Tests/PlayMode/HyperRulesTests.cs`

**Interfaces:**
- Consumes: Task 4 (`_isHyperFlight`, test yardımcıları).
- Produces: `FixedUpdateAir`'de `OnLand()`'den hemen önce: `if (_isHyperFlight) _context.Velocity = new Vector2(_context.Input.LeftStick.x * _stats.MoveSpeed, _context.Velocity.y);`. Diğer profillerin inişi değişmez.

- [ ] **Step 1: Testleri yaz**
  - `HY7_AfterHyperLanding_HorizontalSpeedIsRunSpeed`: zeminde hyper (sağa çapraz aşağı + `FillJumpBuffer()`). Sonra `Input.LeftStick = new Vector2(0.5f, 0f)`. `!Player.IsInNormalGround` sürdükçe adımla, her adımda bir önceki `Velocity.x`'i sakla. → `Assert.Greater(prevX, 0.5f * MoveSpeed + 1f, "kurulum: iniş öncesi hız koşudan büyük olmalı")`, `Assert.AreEqual(0.5f * MoveSpeed, Player.Velocity.x, 1e-3f)`.
  - `HY7b_HyperDistance_DoesNotDependOnFrameRate` (**Review Focus 5**, `DashRulesTests.D4` kalıbı: `targetFrameRate` 30/60/144, `vSyncCount` 0, `finally`'de geri yükle). Her oranda: `ResetPlayerAt(Origin)`, `WaitForGround`, `WaitForHitStopEnd`, `DashNow((1,-1).normalized)`, `FillJumpBuffer()`, `StepWhileDashing`, `startX` kaydet, `Input.LeftStick = Vector2.right`, `!IsInNormalGround` sürdükçe `WaitForFixedUpdate`, mesafe = `x - startX`, `Input.LeftStick = Vector2.zero`. → üç mesafe `1e-3f` içinde eşit.
- [ ] **Step 2:** `--filter RockTheGame.Tests.PlayMode.HyperRulesTests` → HY7 FAIL (iniş adımında x hâlâ hava hızı). HY7b geçebilir. Asıl kare hızı riski inişte basılan zıplamadadır; HY7 onu kapatır.
- [ ] **Step 3:** İniş satırını ekle.
- [ ] **Step 4:** Derle (temiz). `HyperRulesTests` → tümü PASS. `AirEntryRulesTests` → PASS.
- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/New-Scripts/Player/States/NormalState.cs Assets/Tests/PlayMode/HyperRulesTests.cs
git commit -m "feat(hyper): hyper inişinde yatay hız koşu hızına çekilir, iniş zıplaması kare hızından bağımsız (HY7)"
```

### Task 6: Belgeler, tam PlayMode paketi, playtest listesi

**Files:**
- Modify: `docs/systems/movement-core.md`
- Modify: `docs/bozulmamali-davranislar.md`

- [ ] **Step 1: `movement-core.md`**
  - Başlık altı tarih: "Son kod doğrulaması: 2026-12-01 (hyper/wavedash denemesi, hit-stop buffer; ...)" (mevcut parantezin başına).
  - Havaya giriş tablosuna satır: `| Hyper / wavedash (1 Aralık 2026, deneme) | Hyper | Yerden zıplamayla aynı tam kural; inişte yatay hız stick × MoveSpeed | H1, HY |`.
  - Yeni bölüm `**Hyper / wavedash (deneme, 1 Aralık 2026).**`, "Dash hakkı"ndan sonra: koşul (dört madde), sonuç (`HyperSpeedX`, `JumpVelocity × HyperJumpYMultiplier × GravitySign`), `HyperRefillDelay` ile geç yenileme (`RefillOnLand`), iniş kuralı, zamanlama pencereleri (yaklaşık 0.21 sn; geç yenileme 0.10–0.16, 4 kontrol adımı), `HyperEnabled` ile kapatma, spec'e bağlantı.
  - "Coyote time ve jump buffer" paragrafına: hit-stop'ta basılan zıplama buffer'a yazılır ve donma boyunca azalmaz; pause menüsünde ve respawn'da yazılmaz; respawn buffer'ı temizler.
  - Hit-stop paragrafındaki "`PlayerController` hem `Update` hem `FixedUpdate`'i atlar" → "durum güncellemesini ve `FixedUpdate`'i atlar; yalnızca zıplama buffer'ı yazılır".
  - "Dash hakkı" listesine: "hyper, dash `HyperRefillDelay`'i geçtiyse".
  - Tunable tablosu: `DashDistance / DashDuration` → `7 / 0.16`, `DashSpeed` 43.75; `HitStopDuration` → `0.05`; yeni satırlar `HyperEnabled`, `HyperSpeedX`, `HyperJumpYMultiplier`, `HyperRefillDelay`, `HyperMinAxis` (spec değerleri ve notları). Tablodaki diğer bayat değerlere (`TerminalVelocity`, `AirAcceleration`/`AirDrag`, `DashEndMomentumMultiplier`) bu planda dokunma, raporda belirt.
  - Kod listesine `PlayerController.RefillOnLand` / `PlayJumpFeedback`. Testler bölümüne `HyperRulesTests`, `HyperDashMathTests`.
- [ ] **Step 2: `bozulmamali-davranislar.md`**
  - D2, L2, W2 sonuna: "Hyper, dash `HyperRefillDelay`'i geçtikten sonra yapıldıysa yere iniş sayılır *(1 Aralık 2026, deneme, geliştirici onayı bekliyor)*." (D2'deki "dört durumda" sayısı korunur, hyper iniş sayıldığı için.)
  - Yeni bölüm `## Hyper` ("Kavanoz"dan önce), giriş satırı: deneme, `HyperEnabled`, spec bağlantısı, *(1 Aralık 2026, geliştirici onayı bekliyor)*. Tablo:

| ID | Kural |
|---|---|
| HY1 | Yerde çapraz aşağı dash sırasında zıplamak yatayda `HyperSpeedX`, dikeyde zıplama hızının `HyperJumpYMultiplier` katını verir; stick açısı fark etmez. |
| HY2 | Dash'in hit-stop'u sırasında basılan zıplama da hyper yapar. Hit-stop'ta basılan zıplama hiçbir durumda kaybolmaz; pause menüsünde ve respawn'da yazılmaz. |
| HY3 | Dash `HyperRefillDelay`'den önce zıplanırsa hiçbir hak yenilenmez; sonra (son dash adımı dahil) zıplanırsa yere iniş gibi yenilenir. |
| HY4 | Havadan gelen çapraz aşağı dash yere değince zıplamak da hyper'dır (wavedash); gecikme dolduysa dash, slingshot ve stamina yenilenir. |
| HY5 | Yerde değilken, yatay ve düz aşağı dash'te hyper olmaz. |
| HY6 | Ters yerçekiminde hyper aynalanır (stick çapraz yukarı). |
| HY7 | Hyper uçuşu yerde bitince yatay hız o adımda stick × koşu hızıdır; hyper mesafesi kare hızından bağımsızdır. |
| HY8 | `HyperEnabled` kapalıyken hyper olmaz. |

  - "Testler" listesine `HyperRulesTests`.
- [ ] **Step 3: Tam PlayMode paketi** (CLAUDE.md: oyuncu kodu commit/merge öncesi). `unity command run_tests --mode playmode --async_tests true`, `unity command test_status` bitene kadar, `TestResults.xml`'den toplam/geçen/kalan. Hepsi PASS olmalı. Kalan varsa testi değiştirme: hangi test, hangi assert, Task 3'ün buffer/respawn değişikliğiyle ilgisi var mı, raporla ve dur. Ayrıca `unity command run_tests --mode EditMode` → PASS.
- [ ] **Step 4:** `git diff --stat Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset` → boş (testler asset'i değiştirmedi). Değilse `HyperEnabled`/`HitStopDuration` geri yüklemesini düzelt, asset'i `git checkout -- <yol>` ile değil, değerleri asset'teki commit'li hâline `eval` ile yazarak geri al ve raporla.
- [ ] **Step 5: Commit**

```bash
git add docs/systems/movement-core.md docs/bozulmamali-davranislar.md
git commit -m "docs(hyper): hyper/wavedash bölümü, HY kuralları, güncel dash ve hit-stop değerleri"
```

- [ ] **Step 6: Geliştiriciye playtest listesi** (gamepad; his geliştiricinin kararı, CLAUDE.md kural 4). Raporda aynen ver:
  1. **Hyper penceresi ~0.21 sn:** dash'e bastıktan sonra zıplama 0.05 sn hit-stop + 0.16 sn dash içinde gelmeli. Dash bittikten sonra basılan zıplama normal zıplamadır. Dar mı? Rastgele tutmuyor mu (spec: başarısızlık ölçütü)?
  2. **Geç yenileme penceresi:** son ~0.06 sn (zamanlayıcı 0.10–0.16, 4 kontrol adımı). Havada yeniden dash hakkı ancak burada gelir. Dar gelirse ilk ayar `HyperRefillDelay`'i düşürmek.
  3. `HyperEnabled` aç/kapa karşılaştırması: kapalıyken his aynı mı? Bilinen fark: slingshot ve diğer hit-stop'larda basılan zıplama artık kaybolmuyor, ölmeden hemen önce basılan zıplama respawn'a taşınmıyor.
  4. Yerde dash ile zıplamaya aynı karede basmak normal zıplama + hava dash'i verir, hyper değil. Rahatsız ediyor mu?
  5. **Seviye riski** (elle hesap, ölçülmedi: koşu zıplaması ~10, zıplama + hava dash'i ~19, hyper ~16, hyper + hava dash'i ~22 birim): 10–18 birimlik boşluklar, ~2.2 birim yüksekliğinde koridorlar, oyuncunun dash'siz kalmasına güvenen odalar, yerden ulaşılan spiral/swing node'ları. Ayrıca takas bloğu zemininde hyper (doğrulanmadı) ve yan oda geçişinde hyper hızıyla girişteki tuzaklar.
  6. Başlangıç değerleri: `HyperSpeedX` 30, `HyperJumpYMultiplier` 0.5, `HyperRefillDelay` 0.1, `HyperMinAxis` 0.3. Değişiklik yalnızca `PlayerStats.asset` üzerinden.
