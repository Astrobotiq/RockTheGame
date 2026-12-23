# Duvar: tırmanma, kayma, duvar zıplaması, climb hop

*GDD §5.1, §5.2. Son kod doğrulaması: 2026-12-23 (BA3: duvar gövde animasyonları). Önceki: 2026-12-22 (`WallJumpCheckDistance` 0.43), 2026-12-14 (girişte duvara oturma toleransla sınırlandı). Önceki: 2026-12-10 (CM20: Celeste hareket yeniden yazımından sonra baştan yazıldı; geçmiş için git geçmişi ve [`../hareket-yeniden-yazim-plani.md`](../hareket-yeniden-yazim-plani.md)).*

## Tasarım niyeti

Celeste'in duvar katmanı. Duvar bir kurtarma alanı: yakalanırsın, biraz tırmanırsın, kayarsın, oradan zıplar, dash atar ya da (kayarken) kanca fırlatırsın. Dayanıklılık yapılana göre harcanır (sabit tutunma ~11 sn, yukarı tırmanma ~2.4 sn), duvar kalıcı bir sığınak değildir. Hiçbir şey oyuncuyu zorla duvardan atmaz ve kilitlemez: kayma yavaş başlar ve normal düşüşe açılır, dayanıklılık bitince oyuncu kayar.

Kurallar: [`../bozulmamali-davranislar.md`](../bozulmamali-davranislar.md) (W). Genel hareket: [`movement-core.md`](movement-core.md).

**Ters yerçekimi:** kayma yerçekimi yönüne, zıplamaların dikeyi aynalı, kenar duvarın alt ucunda ve hop için stick ekranda aşağı tutulur; tırmanma stick'i ekran-yönlüdür. Ayrıntı: [`gravity.md`](gravity.md).

## Kontroller

| Girdi | Ne yapar |
|---|---|
| Sol ya da sağ bumper (basılı) | Duvara tutun (tırmanma). İkisi de iki yöne çalışır: önce baktığı yöndeki duvar, yoksa diğeri (W10) |
| Sol stick duvara doğru (havada, düşerken) | Kayma |
| Sol stick Y (tutunurken, dijital) | Yukarı / aşağı tırmanma; kenarda yukarı = climb hop |
| Güney tuşu | Duvar zıplaması ya da tırmanma zıplaması (stick'e göre) |

## İki hal

| | Tırmanma (`ClimbState`) | Kayma (`NormalState`, `IsWallSliding`) |
|---|---|---|
| Giriş | Duvar tutulabilirken bumper basılı (yerden ya da havada yükselmiyorken) | Havada yükselmiyorken stick duvara doğru, hızlı düşüş basılı değil, kayma süresi > 0 |
| Süre | `ClimbMaxStamina` (110), yapılana göre harcanır (W1); yere inene kadar toplam | Sınırsız; `WallSlideTime` (1.2 sn) yalnızca yavaşlığın süresi |
| Hareket | Yukarı `ClimbUpSpeed` (6.43), aşağı `ClimbDownSpeed` (11.43) | Düşüş sınırı `WallSlideStartMax`'tan (2.86) `MaxFall`'a açılır (W11) |
| Zıplama | Stick duvardan uzaksa duvar zıplaması, değilse tırmanma zıplaması | Duvar zıplaması |
| Dash | Var | Var |
| Kanca | Yok | Var |
| Bırakınca | Bumper'lar bırakılınca hız sıfırlanıp düşer (`WallDrop`), kilit yok | Stick çekilince o adımda biter, kilit yok |
| Titreşim | `WallClimbLeft/Right` (sürekli) | `WallSlideLeft/Right` (sürekli) |

Kayarken bumper'a basılırsa tırmanmaya geçilir (`CanWallClimb` ise). Tırmanmaya girmek kayma süresini yeniler.

## Tutunma ve yapışma

- **Duvar tutulabilir mi** (`PlayerController.CanGrabWall`): sensör teması **ya da** duvarın `WallClimbContactTolerance` (0.15) içinde olması. Hem tırmanma hem kayma bunu kullanır.
- **Havada yalnızca yükselmiyorken** tutunulur (Celeste): tırmanma zıplamasından ya da hop'tan sonra bumper basılı kalsa da tepe noktasına kadar duvara geri yapışılmaz.
- **Girişte duvara oturma:** duvar `WallClimbContactTolerance` içindeyse karakter `WallSnapSafetyOffset` boşlukla duvara oturtulur, dikey hız sıfırlanır. Konum çarpışma kontrolü olmadan yazıldığı için daha uzağa bakılmaz: eskiden 2 birimlik ışın, kenarda 1 karelik girintinin arka duvarını bulup oyuncuyu içine ışınlıyordu (`NotchRulesTests`).
- **Tutunurken yapışma:** her fizik adımında duvara `WallClimbContactTolerance` payıyla ışın atılır; duvar toleransın içindeyse X hızı boşluğu o adımda kapatacak değere ayarlanır (`WallClingMath.ClosingSpeed`), çarpışmayı `KinematicPhysicsHandler` çözer. Hareketli duvarın tek adımlık kaçağı temas kaybı sayılmaz. Tırmanma yalnızca sensör **ve** ışın duvarı bulamazsa kopar; bumper basılıysa duvar geri gelince hemen yeniden tutunulur.
- **Hareketli duvar:** tutunulan ya da kayılan duvar `IMovingSurface` ise karakter onunla taşınır (`KinematicPhysicsHandler.ClingingWallDirection`). Duvardan her ayrılışta duvarın o anki hızı karaktere ×1 aktarılır. `JumpBoostMultiplier > 0` olan yüzeylerde zıplamada bunun yerine `SurfaceVelocity × JumpBoostMultiplier` geçerli. Bkz. [`platforms.md`](platforms.md).

## Dayanıklılık (W1, W12)

- Fizik adımında `ClimbMath.CostPerSecond`: yukarı tırmanırken `ClimbUpCost` (45.5/sn), sabit dururken `ClimbStillCost` (10/sn), aşağı inerken bedava. Havadaki tırmanma zıplaması `ClimbJumpCost` (27.5) harcar.
- **Dolduranlar:** yere inmek, launch pad, respawn. Duvar zıplaması doldurmaz. W14 iadesi tırmanma zıplamasının bedelini geri verir.
- **Bitince:** karakter düşer (`AirEntry.WallDrop`, kilit yok). `CanWallClimb` yere inene kadar kapalı, yeniden tutunamaz; stick duvara doğruysa kayar. Dayanıklılık bir yolla dolarsa (ör. launch pad) hemen yeniden tutunabilir.

### Yanıp sönme (`StaminaWarningFlash`)

- Kalan dayanıklılık `ClimbTiredThreshold` (20) altına inince **gövde** normal renk ile kırmızı (`UiThemeSO.Red`) arasında yanıp söner; hız eşikte `StaminaFlashHzAtThreshold` (7 Hz), sıfırda `StaminaFlashHzAtZero` (12 Hz); oran `StaminaFlashAmount` (0.7). Karakterin etrafında arayüz öğesi yok.
- Mantık `StaminaFlashState` (saf, EditMode testli), her kareyi `StaminaWarningFlash` (`Time.unscaledDeltaTime`) sürer, `PlayerColorController.SetFlash` gövde renderer'ının property block'una `_FlashAmount`/`_FlashColor` yazar (hayalet, artçı görüntü ve ölüm silüetine sızmaz). Dash'in taç grileşmesi ayrı özellik; kollar yanıp sönmez.
- Duvardan ayrılınca (`ClimbState.ExitState` → `StopStaminaWarning`) ve dayanıklılık dolunca durur. Uyarı yalnızca görsel.

## Gövde animasyonları (BA3)

Yalnız görünüm; `Player/Visual/PlayerAnimationController.cs`, saf hesaplar `WallAnimMath.cs`.

- **Tırmanma** (`tirmanma`, 8 kare): kareyi zaman değil duvarda gidilen yol sürer. Bir döngü `ClimbCycleDistance` = 3 birim (his değeri, gamepad ile denenmedi; stüdyodaki ayak yolu 0.875 birim kare atlatıyordu, bu yüzden ayaklar biraz kayar). Yukarı ileri, aşağı geri, durunca aynı kare. Hız duvara göredir (hareketli duvar taşıması `Velocity`'de yok). Bugünkü hızlarla yukarı ~17 kare/sn, aşağı ~30 kare/sn (`ClimbCycleStaysReadableAtStatsSpeeds` üst sınırı 32).
- **Yorulma** (`duvarda-yorulma`): koşulu yanıp sönmeyle ortak (`StaminaFlashState.IsWarning`, `PlayerUIController.IsStaminaWarning`). Yalnız dururken oynar; yorgunken tırmanırsa tırmanma okunur, yanıp sönme sürer.
- **Kayma** (`duvardan-kayma`): `IsWallSliding`. Bumper bırakılıp stick duvara basılıyken kayma bir sonraki fizik adımında başlar; o arada duvar pozu kalır (düşüş pozu bir kare görünmez).
- **Yön:** tırmanırken ve kayarken sprite duvara bakar. Oynanışın bakış yönü (dash yönü, duvar seçimi) stick'i izlemeye devam eder: `PlayerController.GameplayFlipX`.
- **Temas:** şeritte duvar x = 46 px'de. Duvar pozunda `Squash` objesi yana kaydırılır (`WallAnimMath.SquashOffsetX`: sağ duvarda −0.033, sol duvarda +0.093 birim), ayaklar duvar yüzeyine değer.
- **Hayalet:** tırmanma ve kayma aynı; yorulma yok (ağ mesajı ve kayıt dayanıklılık taşımıyor).

Testler: `BardaAnimationRulesTests`, `BardaAnimationLogicTests`.

## Zıplamalar

### Duvar zıplaması (W5, W13, Celeste `WallJump`)

- `NormalState.PerformWallJump`: yatay duvardan dışarı `WallJumpHSpeed` (18.6), dikey `JumpSpeed` (tutma ve kısa zıplama normal zıplamadaki gibi).
- Stick duvara doğru ya da duvardan uzaksa `WallJumpForceTime` (0.16 sn) boyunca yatay girdi dışarı kilitli. **Stick boşken kilit yok** (neutral jump, `ClimbMath.WallJumpForceTime`): oyuncu aynı duvara dönebilir. Kısa zıplama açıkken neutral jump ancak tuş basılı tutulup stick hemen duvara çevrilirse yükseltir; yoksa biraz alçalır (Celeste'te de böyle, geliştirici kararı 2026-12-10).
- **Nerelerden:** kayarken, tırmanırken stick duvardan uzaksa (`ClimbMath.IsWallJump`) ve havadan: zıplama buffer'ı doluyken duvar `WallJumpCheckDistance` (0.43) içindeyse temas, stick ve düşüş şart değil, yükselirken de çalışır (Celeste `WallJumpCheck`; duvar tüm oyuncu kutusuyla taranır, `IsWallWithin`). Coyote açıksa önce normal zıplama. İki yanda duvar varsa önce sağdaki.
- Zıplama buffer'ını kullanır: duvara değmeden 0.1 sn önce basılan zıplama da çalışır.
- Duvardan ayrılınca coyote açılmaz (W9).
- Kayma süresine bağlı değildir (W4): iki duvar arasında zincir serbest.

### Tırmanma zıplaması ve iade (W5, W14, Celeste `ClimbJump` / `wallBoost`)

- Tutunurken stick boş, yukarı ya da duvara doğruysa `(0, JumpSpeed)`, tutmalı; havadaysa `ClimbJumpCost` harcar (yerde bedava).
- **İade:** stick **boşken** yapıldıysa `ClimbJumpBoostTime` (0.2 sn) boyunca pencere açık (`AirEntry.WallBoostDirection/Time`). Bu sürede duvardan uzağa basmak yatay hızı `WallJumpHSpeed` yapar, dikeye dokunmaz ve bedeli geri verir (`PlayerController.RefundWallStamina`, `NormalState.ApplyWallBoost`). Stick bir yöne basılıyken yapılan tırmanma zıplamasında pencere yok.

### Climb hop (W15, Celeste `ClimbHop`)

- Tırmanırken her fizik adımında `PlayerController.CheckLedge`: bel hizasındaki ışın duvara çarpıp baş hizasındaki boşa gidiyorsa köşe adayı var; sonra hedef noktaya yukarıdan ışın atılır, üstte zemin ve karakterin sığacağı yer aranır. Köşenin üstü ya da hedef kutu ölüm katmanındaysa köşe yok sayılır.
- Köşe varken stick yukarı (yerçekimine karşı, dijital) ise otomatik sıçrama (`ClimbMath.ShouldHop`): dikey `ClimbHopY` (17.1), `NormalState`'e geçilir. Bekleme ya da kilitli animasyon yok; dayanıklılık harcamaz.
- **Hop bekleme (`hopWaitX`):** gövde hâlâ duvarın yanındayken yatay hız verilmez. `NormalState.ApplyHopWait` her adımda duvarın önü açıldı mı bakar (`IsWallWithin`); açılınca duvara doğru `ClimbHopX` (14.3) verilir, oyuncu düşmeye başlarsa iptal (`ClimbMath.HopWaitStep`).
- `ClimbHopForceTime` (0.2 sn) boyunca yatay stick boş sayılır (`AirEntry.NeutralInputTime`, Celeste `forceMoveX = 0`): hava sürtünmesi yatay hızı frenler, oyuncu duvarın hemen üstüne oturur.
- Gizmo: Play Mode'da Scene view'de köşe ışınları ve hedef kutu (`PlayerController.OnDrawGizmos`).

## Kayma ayrıntıları (W11)

- `NormalState.UpdateWallSlide` yerçekiminden önce her hava adımında `WallSlideMath.ShouldSlide` ile karar verir. Kayarken o adımın düşüş sınırı `WallSlideMath.MaxFall`: süre doluyken `WallSlideStartMax`, süre azaldıkça doğrusal olarak `MaxFall`'a. Süre bitince bayrak kalkar ama düşüş zaten normaldir.
- Süre yalnızca kayarken azalır; yere inmek, tırmanmaya girmek, launch pad ve respawn doldurur.
- **Kayarken yerçekimi dönerse (G6):** dikey hız sıfırlanır, kayma yeni yönde baştan başlar.
- Bayrak değişince `ClingingWallDirection` ve sürekli titreşim açılıp kapanır. Animasyon, hayalet ve kendine karşı yarış `IsWallSliding`'i okur.

## Tunable'lar (`PlayerStats.asset`)

| Alan | Değer | Celeste / not |
|---|---|---|
| `ClimbMaxStamina` / `ClimbUpCost` / `ClimbStillCost` / `ClimbJumpCost` | 110 / 45.5 / 10 / 27.5 | `PlayerStatsSanityTests` ~11 sn / ~2.4 sn / 1/4 bantları |
| `ClimbTiredThreshold` | 20 | |
| `ClimbUpSpeed` / `ClimbDownSpeed` | 6.43 / 11.43 | 45 / 80 px |
| `ClimbJumpBoostTime` | 0.2 | |
| `ClimbHopX` / `ClimbHopY` / `ClimbHopForceTime` | 14.3 / 17.1 / 0.2 | 100 / 120 px / 0.2 sn |
| `WallSlideStartMax` / `WallSlideTime` | 2.86 / 1.2 | 20 px / 1.2 sn |
| `WallJumpHSpeed` / `WallJumpForceTime` | 18.6 / 0.16 | 130 px / 0.16 sn |
| `WallJumpCheckDistance` | 0.43 | 3 px; 0 havadan duvar zıplamasını kapatır |
| `WallClimbContactTolerance` | 0.15 | |
| `WallSnapRaycastDistance` / `WallSnapSafetyOffset` | 2 / 0.02 | `WallSnapRaycastDistance` artık kullanılmıyor |
| `StaminaFlashHzAtThreshold` / `StaminaFlashHzAtZero` / `StaminaFlashAmount` | 7 / 12 / 0.7 | başlangıç değerleri |

Sabit kodlu: `CheckLedge`'in ışın ofsetleri (0.3, 0.5, 0.8, 0.05).

Gamepad ile denenenler (geliştirici, 2026-12-10): kayma (CM9), tırmanma ve bumper'lar (CM10). Denenmeyenler: tırmanma zıplaması ve iade (CM11), climb hop (CM12), wallbounce (CM16). Ayrıntı: [`../feel-notlari.md`](../feel-notlari.md).

## Kod

- `Player/States/ClimbState.cs` (tırmanma, zıplama seçimi, climb hop); kurallar `Player/ClimbMath.cs`
- `Player/States/NormalState.cs`: `UpdateWallSlide`, `PerformWallJump`, `ApplyWallBoost`, `ApplyHopWait`; kural `Player/WallSlideMath.cs`
- `Player/PlayerController.cs`: `CanGrabWall`, `IsWallWithin`, `CheckLedge`, dayanıklılık (`RefillWallStamina`, `RefundWallStamina`) ve kayma süresi
- `Player/KinematicPhysicsHandler.cs`: `IsTouchingLeftWall/RightWall`, `ClingingWallDirection`
- `Player/UI/PlayerUIController.cs`, `Player/Visual/StaminaWarningFlash.cs`, `StaminaFlashState.cs`, `PlayerColorController.cs` (`SetFlash`), `Assets/Shader/PaletteSwap.shader`
- `Player/PlayerVibrationSettingsSO.cs`: sürekli duvar titreşimleri

## Bilinen kenar durumlar ve GDD ile farklar

1. **Dayanıklılık uyarısı yalnızca görsel.** GDD §5.2 "azalırken uyarı verir"; titreşim ve ses yok. `PlayerController.TriggerStaminaWarning` / `OnStaminaWarning` kullanılmıyor (ölü kod, titreşim/ses için uygun kanca).
2. **Tırmanırken kanca atılamıyor**, kayarken atılabiliyor.
3. **Kayma yalnızca yükselmiyorken başlar.** Yükselirken duvara değmek kaydırmaz; tutunmak için de tepe noktası beklenir.
4. **Sınırsız duvar zıplaması zinciri (bilinçli, W4).** İki duvar arasında sonsuza kadar yükselmek mümkün; seviye tasarımı bunu hesaba katmalı.
5. **Kenardan çıkış otomatik.** Kenarda stick yukarıysa hemen sıçranır; köşede durup beklemek için stick'i yukarı tutmamak gerekir.

## Testler

- EditMode: `ClimbMathTests`, `WallSlideMathTests`, `WallClingMathTests`, `StaminaFlashStateTests`, `PlayerStatsSanityTests`.
- PlayMode: `WallRulesTests` (W1–W15), `GravityRulesTests` (G6 duvar halleri).
- Test odası: `RoomNew-MovementTest` bölüm 3 (tırmanma, wallbounce) ve 4 (iki duvar arası, neutral jump).
