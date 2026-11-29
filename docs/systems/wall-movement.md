# Duvar: tırmanma, kenardan çıkma, kayma, duvar zıplaması

*GDD §5.1, §5.2 "Duvar". Son kod doğrulaması: 2026-11-25 (ters yerçekimi; 2026-11-20: stamina göstergesi halka yerine karakter yanıp sönmesi; 2026-11-16: duvara yapışma, temas kaybı kilitlemez; duvar zıplaması buffer'lı; ledge climb fizik adımında; tutunmaya giriş toleranslı; havadan duvar zıplaması; duvardan ayrılınca coyote yok; yer/hava tek durum `NormalState`).*

## Tasarım niyeti

Celeste kökenli "oyuncu dostu" katman. Duvar bir kurtarma alanı: yakalanırsın, biraz tırmanırsın, kayarsın, oradan zıplar, dash atar ya da kanca fırlatırsın. Sınırlı dayanıklılık (~6 sn) ve sınırlı kayma (~2 sn), duvarın kalıcı bir sığınak olmasını engeller.

**Ters yerçekimi:** kayma yerçekimi yönüne (ekranda yukarı), zıplamaların dikeyi aynalı, kenar duvarın alt ucunda ve çıkış için stick ekranda aşağı tutulur; tırmanma stick'i ekran-yönlüdür. Ayrıntı: [`gravity.md`](gravity.md).

## İki ayrı durum

| | Tırmanma (`WallClimbingState`) | Kayma (`WallSlidingState`) |
|---|---|---|
| Nasıl girilir | Duvara değerken **o taraftaki bumper**'ı basılı tut (yerden ya da havadan) | Havada **düşerken**, duvara değerken sol stick'i **duvara doğru** it |
| Ne kadar | `MaxWallStamina` (6 sn), yere inene kadar toplam | `MaxWallSlideTime` (2 sn), her yenilemeye kadar toplam (aşağıya bak) |
| Hareket | Sol stick Y ile yukarı/aşağı, `ClimbSpeed` | Aşağı doğru, hız `WallSlideMaxSpeed`'e `WallSlideFriction` ile yaklaşır |
| Zıplama | **Dikey**: `(0, ClimbVerticalJumpVelocity)` | **Dışarı**: `(−duvarYönü × WallSlideJumpForce.x, WallSlideJumpForce.y)` |
| Dash | Var | Var |
| Kanca | **Yok** | Var (iki tetik de, kendi stick'iyle) |
| Bırakınca | Bumper bırakılırsa hız sıfırlanıp düşer, 0.2 sn tekrar tutunamaz. Bumper basılıyken temas kopması (duvar toleransın dışına çıktı) kilitlemez: düşer ama duvar geri gelirse hemen tutunur | Stick duvardan çekilirse düşer, 0.2 sn tutunma kilidi; hemen zıplarsa havadan duvar zıplaması (W9) |
| Titreşim | `WallClimbLeft/Right` (sürekli) | `WallSlideLeft/Right` (sürekli) |

Kayarken bumper'a basılırsa tırmanmaya geçilir (`CanWallClimb` ise).

## Tırmanma ayrıntıları

- **Tutunmaya giriş (16 Kasım 2026, PF-8):** yerden ve havadan tırmanmaya (bumper basılı) ve havada kaymaya (düşerken stick duvara doğru) girmek için fiilî temas şart değil; `PlayerController.CanGrabWall`, sensör temasını **ya da** duvarın `WallClimbContactTolerance` (0.15) içinde olmasını kabul eder. Eskiden yalnızca ~0.045 temas sayılıyordu.
- **Girişte duvara yapışma:** `WallSnapRaycastDistance` mesafesine kadar duvara doğru ışın atılır ve karakter `WallSnapSafetyOffset` boşlukla duvara oturtulur. Dikey hız sıfırlanır. Giriş artık yalnızca duvar temas/tolerans içindeyken olduğundan bu mesafenin pratik rolü, tolerans içindeki boşluğu tek seferde kapatmaktır; 2 birimlik değere ulaşan bir durum yok. Değer bilerek değiştirilmedi.
- **Duvara yapışma:** her fizik adımında collider merkezinden duvara `WallClimbContactTolerance` (0.15) payı kadar ışın atılır. Duvar toleransın içindeyse ve `WallSnapSafetyOffset`'ten uzaksa X hızı boşluğu o adımda kapatacak değere ayarlanır (`WallClingMath.ClosingSpeed`); çarpışmayı yine `KinematicPhysicsHandler` çözer, `Rigidbody2D.position` yazılmaz. Hareketli duvarın tek adımlık taşıma kaçağı (0.08) ya da hizasız collider (0.045–0.075) böylece temas kaybı sayılmaz. Tırmanma kopması yalnızca sensör **ve** ışın duvarı bulamazsa olur. Kayma (`WallSlidingState`) aynı toleransı kullanır (stick duvara itiyorsa).
- **Dayanıklılık** hareket edip etmemekten bağımsız, her saniye 1 azalır (`ConsumeWallStamina(Time.deltaTime)`). Göstergesi ekranda bir arayüz değil, **karakterin yanıp sönmesi**dir (aşağıya bak).

### Stamina yanıp sönmesi (`StaminaWarningFlash`)

- Karakterin etrafında hiçbir öğe yok (20 Kasım 2026'da kırılan halka kaldırıldı: tırmanma animasyonunu kapatıyordu). Kalan süre `StaminaWarningThreshold` (1,5 sn) altına inince **gövde** normal renk ile kırmızı (`UiThemeSO.Red`, %70) arasında yanıp söner; hız eşikte 7 Hz'den sıfırda 12 Hz'e hızlanır. İlk 4,5 sn'de gösterge yok (bilinçli, Celeste gibi).
- Mantık `StaminaFlashState` (saf, EditMode testli), her kareyi `StaminaWarningFlash` (`Time.unscaledDeltaTime`) sürer, `PlayerColorController.SetFlash` shader'ın `_FlashAmount`/`_FlashColor` özelliğine yazar. Dash'in `_Blend`'i (taç grileşmesi) ayrı özellik; ikisi birlikte çalışır. Kollar yanıp sönmez (renkleri dash/sling bilgisini taşıyor).
- **Durur:** duvardan ayrılınca (`WallClimbingState.ExitState` → `StopStaminaWarning`), yere inince / launch pad / respawn `RefillWallStamina`. Eşikteyken duvara tekrar tutunursan hemen yeniden başlar. Flash değeri materyale değil gövde renderer'ının property block'una yazılır: çok oyunculu hayalet ve dash artç görüntüleri `sharedMaterial`'ı kopyaladığı için flash onlara sızmaz, ölüm silüeti (`DeathBurst`) de beyaz kalır (`_FlashColor` varsayılanı beyaz).
- Uyarı **görsel**; titreşim/ses yok. Değerler `PlayerStatsSO` `StaminaFlashHzAtThreshold` (7), `StaminaFlashHzAtZero` (12), `StaminaFlashAmount` (0,7): başlangıç önerisi, gamepad ile ayarlanır. Eski World Space `StaminaCanvas` `PlayerUIController.Awake`'te kapatılır (sahnede duruyor, görünmez).
- **Dayanıklılık yalnızca şunlarla dolar:** yere inmek, launch pad, respawn. Duvar zıplaması doldurmaz; 6 saniye bir yere değişten diğerine kadar toplam bütçe.
- **Bitince:** `CanWallClimb = false`, karakter hızı sıfırlanıp düşer ve 0.5 sn tutunamaz. Yere inene kadar tekrar tırmanılamaz, ama kayılabilir.
- Tırmanmaya girmek kayma süresini yeniler (`ResetWallSlideTime`).
- **Hareketli duvar:** tutunulan duvar `IMovingSurface` ise karakter onunla taşınır (`KinematicPhysicsHandler.ClingingWallDirection`). Duvardan **her ayrılışta** (zıplama, bumper/stick bırakma, dayanıklılık ya da kayma süresi bitişi) duvarın o anki hızı karaktere ×1 aktarılır; karakter duvarla birlikte gitmeye devam eder ve duvar kaçmaz. `JumpBoostMultiplier > 0` olan yüzeylerde zıplamada bunun yerine eski formül (`SurfaceVelocity × JumpBoostMultiplier`) geçerli: çarpan toplam hızı belirler, tabanın üstüne eklenmez. Statik duvarda aktarılan hız 0'dır, yani tırmanırken zıplamak hâlâ düz yukarıdır. Bkz. [`platforms.md`](platforms.md).

## Kenardan çıkma (`LedgeClimbState`)

- Tırmanırken her karede `PlayerController.CheckLedge` çalışır. Bel hizasındaki ışın duvara çarpıp baş hizasındaki ışın boşa gidiyorsa köşe adayı var demektir. Sonra hedef noktaya yukarıdan aşağı ışın atılır, üstte zemin olup olmadığı ve karakterin oraya sığıp sığmadığı kontrol edilir.
- **Tehlikeye tırmanılmaz:** köşenin üstü ölüm katmanındaysa ya da hedef kutuda ölüm katmanı varsa köşe yok sayılır.
- Köşe bulunduğunda yukarı tırmanma kilitlenir. Sol stick **yukarı (`y > 0.5`)** `LedgeClimbHoldTime` (0.1 sn) basılı tutulursa çıkış başlar. Zaten yukarı tırmanan oyuncu için bu otomatik gibi hissedilir.
- Çıkış `LedgeClimbDuration` (0.2 sn) sürer: önce %40 dikey, sonra %60 yatay, ikisi de ease-in-out. Süre ve konum kinematik olarak `FixedUpdateState`'te (fizik adımında) yazılır. Sonunda karakter yere iner (`NormalState`, `OnLand`), yani bütün kaynaklar dolar.
- Gizmo hata ayıklaması: Play Mode'da Scene view'de ışınlar ve hedef kutu çizilir (`PlayerController.OnDrawGizmos`).

## Kayma ayrıntıları

- Giriş koşulu `NormalState.ProcessWallInteraction`'da (havada): `vy < 0`, kayma süresi kalmış, stick duvara doğru `> 0.1`.
- **Kayma süresi yalnızca şunlarla yenilenir:** yere inmek, tırmanmaya girmek, **kayarken zıplamak** ve launch pad. Kayarken zıplamak süreyi yenilediği için iki duvar arasında sınırsız duvar zıplaması zinciri mümkün.
- Süre bitince karakter mevcut hızıyla düşer (`isJumping: false`). Stick'i duvardan çekip ayrılınca coyote açılmaz (16 Kasım 2026'dan beri): duvar hâlâ `WallJumpCheckDistance` içindeyken basılan zıplama havadan duvar zıplamasıdır (W9). Eskiden `CoyoteTimeDuration` açılıyordu ve öncelikli olduğu için duvarın dibinde dikey zıplama çıkıyordu ("tırmanmıyorken tırmanma zıplaması").
- **Duvar zıplaması zıplama buffer'ını kullanır** (`JumpBufferTimer`, `JumpBufferDuration` 0.1 sn; hem kayarken hem tırmanırken): duvara değmeden en fazla 0.1 sn önce basılan zıplama, duvara girince çalışır. Yön kuralları (W5) aynı.
- **Havadan duvar zıplaması (16 Kasım 2026, PF-5, Celeste `WallJumpCheck`):** Havadayken (`NormalState`) zıplama buffer'ı doluysa ve duvar `WallJumpCheckDistance` (0.375, Celeste 3 px) içindeyse kayarkenki dışarı zıplama yapılır (`WallSlidingState.PerformWallJump`, kayma süresini de yeniler). Temas, stick yönü ve düşüş şart değil: yükselirken de çalışır. Duvar tüm oyuncu kutusuyla taranır (`PlayerController.IsWallWithin`), merkez ışınıyla değil. **Öncelik:** coyote açıksa önce normal zıplama (Celeste'teki sıra). Coyote yalnızca yerden yürüyerek düşünce açılır; duvardan ayrılınca açılmaz, Celeste'teki gibi. İki yanda da duvar varsa önce sağdaki. Tırmanırken zıplama `WallClimbingState`'te kalır, hâlâ dikey (W5). Mesafe yalnızca duvarın var olduğunu bilmek için; hareketli duvardan hız aktarımı temas varsa olur.
- **Duvar zıplaması:** `isJumping: true` (değişken yükseklik geçerli) ve `WallJumpInputLockoutTime` (0.1 sn) boyunca yatay girdi yok sayılır. Böylece oyuncu stick'i hâlâ duvara doğru tutuyorsa hemen geri yapışmaz.

## Tunable'lar (`PlayerStats.asset`)

| Alan | Değer | Not |
|---|---|---|
| `MaxWallStamina` | 6 | `PlayerStatsSanityTests` 5–7 bandı |
| `StaminaWarningThreshold` | 1.5 | karakterin yanıp sönmeye başladığı kalan süre |
| `StaminaFlashHzAtThreshold` / `StaminaFlashHzAtZero` | 7 / 12 | yanıp sönme hızı (Hz), eşikten sıfıra doğru hızlanır. Başlangıç değeri, gamepad ile ayarlanır |
| `StaminaFlashAmount` | 0.7 | flash'ın gövdeyi kırmızıya çekme oranı. Başlangıç değeri, gamepad ile ayarlanır |
| `ClimbSpeed` | 8 | |
| `ClimbVerticalJumpVelocity` | 14 | tırmanırken zıplama |
| `WallJumpForce` | (11, 14) | **hiçbir yerde okunmuyor** |
| `WallSnapRaycastDistance` / `WallSnapSafetyOffset` | 2 / 0.02 | |
| `WallClimbContactTolerance` | 0.15 | tırmanırken/kayarken duvara yapışma payı; adım başına 0.08'lik taşıma kaçağını karşılar. Başlangıç değeri, gamepad ile ayarlanır |
| `LedgeClimbHoldTime` / `Duration` / `SafetyOffset` | 0.1 / 0.2 / 0.05 | |
| `MaxWallSlideTime` | 2 | `PlayerStatsSanityTests` 1.5–2.5 bandı |
| `WallSlideMaxSpeed` / `WallSlideFriction` | 3 / 10 | |
| `WallSlideJumpForce` | (11, 11) | kayarken duvar zıplaması |
| `WallJumpInputLockoutTime` | 0.1 | |
| `WallJumpCheckDistance` | 0.375 | havadan duvar zıplaması mesafesi, Celeste 3 px; 0 kapatır. Gamepad ile denenmedi |

Sabit kodlu değerler: tutunma kilitleri 0.2 sn (bırakma) ve 0.5 sn (dayanıklılık bitti), köşe tespitinin ışın ofsetleri (`CheckLedge` içinde 0.3, 0.5, 0.8, 0.05).

## Kod

- `Player/States/WallClimbingState.cs`, `WallSlidingState.cs`, `LedgeClimbState.cs`
- `Player/PlayerController.cs`: `CheckLedge`, dayanıklılık ve kayma süresi kaynakları
- `Player/KinematicPhysicsHandler.cs`: `IsTouchingLeftWall/RightWall`, `ClingingWallDirection`
- `Player/UI/PlayerUIController.cs`: yanıp sönmeye köprü; `Player/Visual/StaminaWarningFlash.cs` (kare sürücüsü), `Player/Visual/StaminaFlashState.cs` (saf mantık), `Player/Visual/PlayerColorController.cs` (`SetFlash`), `Assets/Shader/PaletteSwap.shader` (`_FlashAmount`, `_FlashColor`)
- `Player/PlayerVibrationSettingsSO.cs`: sürekli duvar titreşimleri

## Bilinen kenar durumlar ve GDD ile farklar

1. **Dayanıklılık uyarısı yalnızca görsel.** GDD §5.2 "azalırken uyarı verir": son 1,5 sn karakter kırmızıya yanıp söner. Titreşim uyarısı yok. `WallClimbingState`'teki `warningTriggered` bayrağı ve `PlayerController.TriggerStaminaWarning` / `OnStaminaWarning` hâlâ kullanılmıyor (yanıp sönme eşiği kendisi okuyor); ölü kod. Titreşim ve ses uyarısı için uygun kanca.
2. **Tırmanırken duvar zıplaması dikey (bilinçli).** Dışarı zıplama yalnızca **kayarken** var; tırmanırken zıplamak dümdüz yukarı atar (`WallJumpForce` hiç kullanılmıyor).
3. **Kenardan çıkma tam otomatik değil (bilinçli).** 0.1 sn yukarı basılı tutmak gerekiyor.
4. **Tırmanırken kanca atılamıyor**, kayarken atılabiliyor.
5. **Kayma yalnızca düşerken başlar.** Yukarı doğru giderken duvara değmek kaymaya geçirmez; tırmanma için bumper gerekir.
6. **Sınırsız duvar zıplaması zinciri (bilinçli).** Kayarken ya da havadan duvar zıplaması kayma süresini yenilediği için iki duvar arasında sonsuza kadar yükselmek mümkün olabilir. Serbest kalıyor; seviye tasarımı bunu hesaba katmalı. Oynayarak doğrulanmadı.
