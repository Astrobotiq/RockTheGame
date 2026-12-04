# Temel hareket: koşma, zıplama, dash

*GDD §5.1, §5.2 "Temel hareket" ve "His". Son kod doğrulaması: 2026-12-01 (hyper/wavedash denemesi, hit-stop sırasında zıplama buffer'ı; ters yerçekimi; 2026-11-20: spiral çıkışı `SpiralRelease`, SP8; `AirOverspeedReduce` 20; dash süresi fizik adımında; hit-stop platformları durdurur; havada duvar çarpması; köşe düzeltmesi; havaya giriş `AirEntry` profilleri; yer/hava tek durum `NormalState`).*

## Tasarım niyeti

Celeste'ten alınan "oyuncu dostu" katman. Kanca oyunun kalbi, bu dosyadaki hareketler onu taşıyan zemin: hızlı tepki veren koşma, basılı tutma süresine göre yükselen zıplama, kenardan düşünce kısa bir tolerans ve tek hakkı olan bir dash.

**Ters yerçekimi:** koşma değişmez; zıplama, apex, terminal hız, coyote ve tavan kesmesi `GravitySign` ile aynalanır, dash dünya yönünde kalır. Ayrıntı: [`gravity.md`](gravity.md).

## Kontroller

| Girdi | Ne yapar | Kod |
|---|---|---|
| Sol stick X | Koşma ve hava kontrolü (analog) | `NormalState.FixedUpdateGround`, `NormalState.ApplyAirMovement` |
| Sol stick (2D) | Dash yönü (8 yön değil, serbest analog yön). Stick boşsa karakterin baktığı yön. | `DashState` ctor |
| Güney tuşu | Zıplama. Basılı tutmak yüksekliği artırır. | `PlayerController.Update` (buffer), `NormalState` |
| Batı tuşu | Dash | `NormalState.CheckDashTransition` |

Sağ stick de okunuyor (`IInputReader.RightStick`), ama temel hareket için değil, sağ kolun nişanı için. Bkz. [`grapple.md`](grapple.md).

## Nasıl çalışıyor

Karakter kinematik bir `Rigidbody2D`. Her `FixedUpdate`'te aktif state istenen hızı `PlayerController.Velocity`'ye yazar. `KinematicPhysicsHandler.Move` bu hızı çarpışmalara karşı çözer ve ulaşılabilen gerçek hızı geri döndürür. Yerçekimi Unity fiziğinden gelmez; her state kendisi uygular.

**Koşma.** Yerdeyken yatay hız doğrudan `LeftStick.x × MoveSpeed`. İvmelenme ya da sürtünme yok: stick bırakılınca karakter anında durur.

**Zıplama.** Zıplama tasarım değerlerinden türetilir:
`Gravity = −2·JumpHeight / TimeToApex²`, `JumpVelocity = |Gravity|·TimeToApex`. Havada yerçekimi çarpanı duruma göre değişir:

| Durum | Çarpan |
|---|---|
| Düşüyor (`vy < 0`) | `FallGravityMultiplier` |
| Yükseliyor, tuş bırakılmış | `JumpEndEarlyGravityMultiplier` (değişken yükseklik budur) |
| Tepe noktası yakını (`\|vy\| < ApexThreshold`) | `ApexHangGravityMultiplier` (tepede asılı kalma) |
| Diğer | 1 |

**Deneme: `CelesteVariableJump` (varsayılan kapalı, 16 Kasım 2026).** Açıkken oyuncunun kendi zıplamalarında (`VariableJump` profilleri: `Jump(false)`, coyote, `WallJump`, `ClimbJump`; boost'lu yüzeyde değil) "tuş bırakılmış" satırı kalkar: tuş basılıyken `VarJumpTime` boyunca yukarı hız sabit tutulur, bırakınca süre biter ve yükseliş 1× sürer; tepede asılı kalma yalnızca tuş basılıyken. Tam yükseklik aynı kalsın diye başlangıç hızı `PlayerStatsSO.HoldJumpSpeed` ile düşürülür. Açıkken `AirEntryRulesTests.H1` (iki test) ve `WallRulesTests.W7_JumpNearWallWhileRising` eski mekanizmayı ölçtüğü için kırılır; kalıcı olursa bu testler geliştirici onayıyla güncellenir.

Bu çarpanlar yalnızca `IsJumping` profilleriyle girilen havada uygulanır. Havaya her geçiş (`new NormalState(context, hız, AirEntry.X())` ya da yerden ayrılınca `NormalState.LeaveGround`) adı olan bir profil seçer (`Player/States/AirEntry.cs`, 16 Kasım 2026); tablo bu profillerin listesidir. Yeni bir havaya geçiş ya mevcut bir profili seçer ya da `AirEntry`'ye yeni bir profil ekler ve buraya bir satır yazar. Yer ve hava tek durumdur (`NormalState`, Celeste `StNormal`, 16 Kasım 2026): yerde olmak `IsOnGround` alanıdır, yere iniş `OnLand()` (hızın y'si sıfır, kancalar bırakılır, dash/slingshot/stamina/kayma süresi yenilenir, renk, ses, toz, titreşim; bu sırayla), yerden ayrılış `LeaveGround` ile olur. Dış kod yer/havayı durum tipine değil `PlayerController.IsInNormalGround` / `IsInNormalAir`'e sorar.

| Havaya giriş | Profil | Yerçekimi kuralı | Kural |
|---|---|---|---|
| Yerden zıplama | `Jump(false)` | Tablodaki tam kural (tuşa bağlı) | H1 |
| Kenardan yürüyerek düşme ve coyote zıplaması | `WalkOff` | Tam kural, coyote açık | H1 |
| Duvar zıplaması (kayarken, havadan) / tırmanırken dikey zıplama | `WallJump` / `ClimbJump` | Tam kural; boost'lu duvarda alttaki satır | W5 |
| Swing bırakma, slingshot çıkışı (16 Kasım 2026'dan beri), launch pad | `SwingRelease`, `SlingshotLaunch`, `LaunchPad` | Yükselirken hep 3×, düşerken 1.5×, apex hang yok; tuştan bağımsız | H2, L5 |
| Spiral node'dan gönüllü bırakış (20 Kasım 2026) | `SpiralRelease` | `SwingRelease` ile aynı; ayrıca `SpiralExitHoldTime` boyunca havada fren yok | SP5, SP8 |
| `JumpBoostMultiplier > 0` olan hareketli zeminden/duvardan zıplama | `Jump(true)`, `WallJump`/`ClimbJump` (`boostedSurface`) | Aynısı ama yükselirken 1.5× (`EndEarlyGravityMultiplier` 0.5). Coyote ile yapılırsa yalnızca apex hang kapanır. | H3 |
| Hyper / wavedash (1 Aralık 2026, deneme) | `Hyper` | Yerden zıplamayla aynı tam kural; inişte yatay hız `stick × MoveSpeed` | H1, HY |
| Dash sonu, dual swing bırakma, kanca kopması, oda geçişi, respawn | `Fall` | Sabit 1× (düşüş bile hızlanmaz) | H4 |
| Duvardan bırakma, kayma süresi bitmesi, dayanıklılık bitmesi | `WallDrop` | Sabit 1×; taşıyan duvarın hızı, duvar kilidi; coyote yok (hemen zıplamayı havadan duvar zıplaması karşılar, W9) | — |

Kural testleri: `AirEntryRulesTests` (H1–H4); fabrikaların parametreleri `AirEntryTests`'te.

Örneğin dash sonrasındaki düşüş, zıplama sonrasındaki düşüşten daha yavaştır.

Düşüş hızı `TerminalVelocity` ile sınırlı. Tavana çarpınca dikey hız sıfırlanır.

**Hava kontrolü.** Yatay hız `MoveTowards` ile hedefe yaklaşır. Stick basılıysa `AirAcceleration`, boştaysa `AirDrag` kullanılır. Hız `MoveSpeed × AirControlMultiplier`'ın (10) üstündeyken stick aynı yöndeyse `AirOverspeedReduce` (20) kullanılır (16 Kasım 2026, Celeste `RunReduce`): ileri basmak momentumu bırakmaktan (`AirDrag` 24) daha yavaş söndürür, eskiden 40 ile iki kat hızlı söndürüyordu. Yere inişte hız hâlâ tek adımda `stick × 10`'a kesilir (anlık koşu, bilinçli). Böylece kancadan ya da launch pad'den gelen momentum hemen kaybolmaz, ama yönlendirilebilir.

**Coyote time ve jump buffer.** Zıplamaya basmak `JumpBufferTimer`'ı doldurur. Yere değen ilk karede buffer doluysa zıplama hemen gerçekleşir. Kenardan yürüyerek düşünce `NormalState.OnLeaveGround` coyote'u `CoyoteTimeDuration` süresiyle açar, bu sürede zıplama hâlâ çalışır. Coyote ve havadaki kilit sayaçları (yatay girdi, kanca, duvar tırmanma) fizik adımında düşer (16 Kasım 2026, PF-6), süreleri kare hızından bağımsız. `JumpBufferTimer` hâlâ `PlayerController.Update`'te `Time.deltaTime` ile düşer. Hit-stop sırasında basılan zıplama da buffer'a yazılır ve donma boyunca azalmaz; pause menüsünde ve respawn'da yazılmaz, respawn buffer'ı temizler.

**Hareketli zeminden zıplama.** Üstünde durulan yüzey `IMovingSurface` ise ve `JumpBoostMultiplier > 0` ise, yüzeyin hızı zıplamaya eklenir ve değişken zıplama yerçekimi devre dışı kalır. Coyote zıplamasında da son yüzey (`LastMovingSurface`) kullanılır. Ayrıntı: [`platforms.md`](platforms.md).

**Dash.** `DashSpeed = DashDistance / DashDuration` hızla, yerçekimsiz, sabit yönde gider. Bitince havaya (`NormalState`, `AirEntry.Fall`) geçer ve hızın yalnızca `DashEndMomentumMultiplier` kadarını taşır. Yerde bitse bile önce havaya geçer, sonraki fizik adımında iner (`OnLand`); `NormalState` birleştirmesinde bilerek korundu.

**Dash hakkı.** `HasDashCharge` tek bir bool. Şunlar yeniler: yere inmek (`NormalState.OnLand`), tek ya da çift kancaya tutunmak (`SwingingState`, `DualSwingingState`), launch pad ([`platforms.md`](platforms.md)) ve respawn. Hyper da, dash `HyperRefillDelay`'i geçtiyse yeniler.

**Hyper / wavedash (deneme, 1 Aralık 2026).** `DashState.TryHyper`, her dash adımında bitiş kontrolünden önce. Koşul: `HyperEnabled`; dash yönü yerçekimine göre çapraz aşağı (aşağı ve yatay bileşen ≥ `HyperMinAxis`); oyuncu yerde; zıplama buffer'ı dolu. Sonuç: yatayda `HyperSpeedX` (yalnızca yön işareti), dikeyde `JumpVelocity × HyperJumpYMultiplier × GravitySign`, hava profili `AirEntry.Hyper()`. Dash `HyperRefillDelay`'i geçtiyse yere iniş gibi her şey yenilenir (`PlayerController.RefillOnLand`). Hyper uçuşu yerde bitince yatay hız o adımda `stick × MoveSpeed`. Havadan gelen çapraz aşağı dash yere değince aynı koşul wavedash'i verir. Zamanlama: zıplama dash'e basıldıktan sonra yaklaşık 0.19 sn içinde (hit-stop 0.05 + dash 0.14); geç yenileme dash zamanlayıcısı 0.08–0.14 iken (4 kontrol adımı). Zıplama tuşu basılı değilse normal zıplamadaki gibi yükseliş 3× yerçekimiyle kesilir, yani uçuş belirgin biçimde kısalır. Yerde dash ve zıplamaya aynı karede basmak hyper değil, normal zıplama + hava dash'i verir. Tasarım: [`../superpowers/specs/2026-12-01-hyper-dash-design.md`](../superpowers/specs/2026-12-01-hyper-dash-design.md).

## Game feel bağlantıları

| Olay | Ne olur | Kod |
|---|---|---|
| Dash başlangıcı | Hit-stop (`HitStopDuration`) + kamera sarsıntısı + `HighImpact` titreşimi + `Dash` titreşimi + ses | `DashState.EnterState` → `PlayerController.NotifyImpact` |
| Dash süresince | Gölge izi (ghost afterimage) | `PlayerVFXManager.HandleGhostEffect` |
| Zıplama / iniş | Toz, ses, `Jump` / `Land` titreşimi | `NormalState` (`CheckLeaveGround`, `OnLand`) |
| Koşma | Koşu tozu | `PlayerVFXManager.HandleRunDust` |
| Dash harcandı | Taç rengi griye döner | `PlayerColorController.SetDashExhausted` |

**Hit-stop oyuncuyu ve hareketli platformları/tehlikeleri durdurur (16 Kasım 2026, PF-7).** `HitStopManager` `Time.timeScale`'e dokunmaz (pause ve swing tutorial onu yazıyor); `HitStopEvents` yayınlar ve `HitStopEvents.IsActive` bayrağını tutar. `PlayerController` durum güncellemesini ve `FixedUpdate`'i atlar; yalnızca zıplama buffer'ı yazılır. `PlatformController`, `TriggeredPlatformController` ve `WrappingPlatformManager` bayrak true iken `FixedUpdate`'te yerinde bekler (`DeltaPosition` 0, strateji zamanı ilerlemez), hit-stop bitince kaldıkları yerden devam eder. Tehlikeler aynı sürücüleri kullandığı için onlar da durur. **Durmayanlar:** `LaunchPad` cooldown'u, kırılan platform sayaçları (`BreakablePlatform`, `SegmentedBreakablePlatform`), animasyonlar ve parçacıklar. Dash zamanlayıcısı `FixedUpdateState`'te (fizik adımında) ilerler ve hit-stop sırasında `FixedUpdate` atlandığı için hit-stop dash süresinden yemez: her dash önce `HitStopDuration` kadar donar, sonra `DashDuration` kadar gider.

**Havada duvar çarpması (16 Kasım 2026, PF-4, seçenek c).** Havadaki `NormalState` her fizik adımında önceki adımın sensörüne bakar (`IsTouchingLeft/RightWall`). Hız duvara doğruysa oyuncunun yatay hızı sıfırlanır, çarpma hızı saklanır. Duvar `WallSpeedRetentionTime` (0.06 sn, 3 fizik adımı) içinde biterse (köşe, duvar ucu) saklanan hız geri verilir; oyuncu ters yöne basarsa ya da pencere dolarsa verilmez. Stick duvara itiyorsa ilk çarpma hızı korunur. Mantık `WallSpeedRetention` (saf C#, `WallSpeedRetentionTests`). Eskiden saklı hız duvar boyunca kaydıktan sonra `AirDrag` ile ~1 sn sönerek duvar bitince fırlatıyordu. Tavan için ayrı kural var (`HandleVerticalObstructions`, önce köşe düzeltmesi denenir). `WallSpeedRetentionTime = 0` geri vermeyi kapatır (yalnızca sıfırlar). Taşıyan yüzeyin hızı (`_carriedVelocityX`) bu hesaba girmez.

**Köşe düzeltmesi (16 Kasım 2026, Celeste `UpwardCornerCorrection` / `DashCornerCorrection`).** `KinematicPhysicsHandler.Move` içinde, çarpışma çözüldükten hemen sonra çalışır.
- **Tavan:** yalnızca havadaki `NormalState`'te (`PlayerController.IsInNormalAir`) ve `DashState`'te. Yukarı hareket tavana takılırsa oyuncu en fazla `CeilingCornerCorrection` (0.25) kadar yana kaydırılır. Kaydırılan yerden daha yukarı çıkılabiliyorsa oyuncu oraya taşınır ve dikey hız korunur. Yatay hız sağa doğruysa yalnızca sağa, sola doğruysa yalnızca sola, sıfırsa iki yöne birden denenir.
- **Dash:** yalnızca `DashState`'te. Yatay hareket bir köşeye takılırsa oyuncu en fazla `DashCornerCorrection` (0.25) kadar dikey kaydırılır. Önce dikey hızın yönü denenir, dikey hız yoksa Celeste'teki gibi önce aşağı.

Adaylar en yakından uzağa dört adımda denenir (`CornerCorrectionMath`, `CornerCorrectionMathTests`). Kaydırma hıza sayılmaz. Değer 0 olursa ilgili düzeltme kapanır.

**Celeste'ten farklar:**
- Celeste yatay dash düzeltmesini yalnızca tam yatay dash'te (dikey hız 0) yapar. Burada analog dash olduğu için her dash'te yapılıyor.
- Celeste'in aşağı dash'te yere değince yaptığı yan kaydırma burada yok.
- Celeste tavan düzeltmesini tırmanmada da yapar. Burada duvar ve ip durumlarında kapalı.

## Tunable'lar (`PlayerStats.asset`)

Asset'teki gerçek değerler. Koddaki varsayılanlar farklı, asset esas.

| Alan | Değer | Not |
|---|---|---|
| `MoveSpeed` | 10 | yer ve hava hedef hızı |
| `JumpHeight` / `TimeToApex` | 4 / 0.5 | → `Gravity` −32, `JumpVelocity` 16 |
| `FallGravityMultiplier` | 1.5 | |
| `JumpEndEarlyGravityMultiplier` | 3 | |
| `ApexThreshold` / `ApexHangGravityMultiplier` | 3.5 / 0.5 | |
| `TerminalVelocity` | −40 | |
| `AirControlMultiplier` | 1 | havada da tam hız |
| `AirAcceleration` / `AirDrag` | 40 / 20 | |
| `AirOverspeedReduce` | 20 | sınır üstü + stick aynı yönde; `AirDrag`'den (24) küçük kalmalı. 16 → 12 → 20 (17 Kasım): 12 yana slingshot'ı fazla uzattı, 20 gamepad'le denendi |
| `CoyoteTimeDuration` / `JumpBufferDuration` | 0.1 / 0.1 | `PlayerStatsSanityTests` 0.01–0.25 bandını korur |
| `DashDistance` / `DashDuration` | 5 / 0.14 | → `DashSpeed` 35.7 (1 Aralık 2026, `feel-notlari.md`) |
| `DashEndMomentumMultiplier` | 0.34 | dash sonu ~12.1 birim/sn kalır |
| `DashImpactMultiplier` | 0.5 | yalnızca kamera sarsıntısının büyüklüğü |
| `HitStopDuration` | 0.05 | dash ve slingshot fırlatışı ortak |
| `HyperEnabled` | açık | hyper/wavedash denemesi |
| `HyperSpeedX` | 36 | koşu 10, dash 35.7 |
| `HyperJumpYMultiplier` | 0.5 | dikey hız 8 |
| `HyperRefillDelay` | 0.08 | sn; `DashDuration`'dan küçük olmalı |
| `HyperMinAxis` | 0.3 | yataydan yaklaşık 17°–72° aşağı |
| `WallSpeedRetentionTime` | 0.06 | Celeste değeri |
| `CeilingCornerCorrection` / `DashCornerCorrection` | 0.25 / 0.25 | Celeste 4 px = 0.5, gamepad'de fazla kaygan geldi (16 Kasım 2026) |
| `MomentumDecay` | 5 | hiçbir yerde okunmuyor |

## Kod

- `Player/PlayerController.cs`: FSM bağlamı, jump buffer, dash hakkı, `NotifyImpact`
- `Player/KinematicPhysicsHandler.cs`: çarpışma çözümü, `IsGrounded`, duvar ve tavan sensörleri, tek yönlü platform, hareketli yüzey taşıma
- `Player/States/NormalState.cs`, `AirEntry.cs`, `DashState.cs` (hyper), `PlayerController.RefillOnLand` / `PlayJumpFeedback`, `Player/WallSpeedRetention.cs`
- `Player/InputHandler.cs` (`IInputReader`): tetik eşiği 0.1
- `Player/IFramePauseable/HitStopManager.cs`, `Player/PlayerVFXManager.cs`, `Player/Visual/PlayerColorController.cs`

## Bilinen kenar durumlar ve GDD ile farklar

1. **Dar bir durumda taç rengi yanlış kalıyor.** `ResetDash()` yalnızca bool'u açar, rengi ayrıca sıfırlamak gerekir. Yer, tek kanca ve launch pad bunu yapıyor, `DualSwingingState` yapmıyor. Normalde dual swing'e tek kancadan geçildiği için sorun çıkmaz. Ama duvarda kayarken iki tetiğe aynı karede basılırsa doğrudan dual swing'e girilir: dash hakkı geri gelir, taç gri kalır.
2. **Sahne açılışında dash hakkı dolu.** `HasDashCharge` `true` başlar; respawn'la aynı davranış (5 Kasım 2026'da düzeltildi).
3. **GDD §5.2 "sert bir çarpmada hit-stop" diyor.** Kodda çarpma algılanmıyor: hit-stop yalnızca dash başlangıcında ve slingshot fırlatışında tetikleniyor. Ya GDD cümlesi düzeltilmeli ya da gerçekten çarpma tabanlı bir tetik eklenmeli.
4. **GDD §5.1 kontrol tablosunda sağ stick yok.** Sağ kol sağ stick'le, sol kol sol stick'le nişan alıyor (bkz. [`grapple.md`](grapple.md)).
5. **Tek yönlü platformdan aşağı inilemiyor.** Aşağı + zıpla gibi bir "drop through" yok. Bilinçli olabilir; GDD §6.2 yalnızca "aşağıdan geçilir, üstünde durulur" diyor.
6. **`MomentumDecay` ölü alan.** Asset'te 5, kodda okunmuyor.
7. **Fizik adımı 50 Hz.** Bütün değerler `0.02` sabit adıma göre ayarlı. 60 Hz denemesi `TASKS.md`'de (16 Ekim).

## Testler

`PlayerStatsSanityTests`: coyote/buffer bantları ve `DashSpeed` tutarlılığı. Hyper: `HyperRulesTests` ve `HyperDashMathTests`. Dash kuralları: `DashRulesTests` ve `PlayerStartStateTests`, liste [`../bozulmamali-davranislar.md`](../bozulmamali-davranislar.md).
