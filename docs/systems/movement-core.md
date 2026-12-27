# Temel hareket: koşma, zıplama, dash

*GDD §5.1, §5.2. Son kod doğrulaması: 2026-12-26 (dash'li pad: karakter ezilmesi ve izi, DP3). Önceki: 2026-12-26 (dash'li pad: dash kaydı ve havaya giriş bayrağı, DP1). Önceki: 2026-12-25 (yönlü dash pozları; EditMode ve ilgili PlayMode testleri, gamepad denemesi bekliyor). Önceki: 2026-12-25 (HZ3: hayaletin iz ve tozu satırları; EditMode). Önceki: 2026-12-24 (oyuncunun tek vuruşluk efektleri ve kâğıt izleri (dash, sallanma, hızlı düşüş, launch pad), sapan kurdelesi ve hyper fırçası bağlandı; yalnız görünüm, gamepad denemesi bekliyor). Önceki: 2026-12-24 (UE1–UE4: uçan eller, pozlar küçük ellere uyarlandı; yalnız görünüm). Önceki: 2026-12-23 (KL1–KL7: kol pozları). Önceki: 2026-12-23 (BA11: seri zıplama). Önceki: 2026-12-23 (BA8: yerinde zıplama). Önceki: 2026-12-23 (BA2–BA7: gövde animasyon durumları ve bekleme hareketleri). Önceki: 2026-12-14 (KH1 gövde esnemesi, KH3/KH4 dash geri bildirimi, KH6 çömelme; TB2: hareket cast kısaltması ayrıldı, dash köşe düzeltmesi eşiği `skinWidth` oldu). Önceki: 2026-12-10 (KY15: havaya giriş tablosu kanca v3'e göre: kancadan yalnız tetikle çıkış, sapan çıkışı, çift kanca satırı kalktı; CM20: Celeste hareket yeniden yazımından sonra baştan yazıldı; geçmiş için git geçmişi ve [`../hareket-yeniden-yazim-plani.md`](../hareket-yeniden-yazim-plani.md)).*

## Tasarım niyeti

Hareket Celeste'in hissini taşır: dijital, hızlı tepki veren koşu, sabit yükseklikli zıplama, sekiz yönlü tek dash ve onun ileri teknikleri (hyper, super, wallbounce). Uzunluklar Celeste'ten değil oyunun ölçeğinden gelir: değerler Celeste piksel değerleri × `CelesteScale`. Hissi belirleyen süreler ve oranlar (tepeye kaç sn, durmak kaç sn) Celeste'le aynıdır. Kanca oyunun kalbidir, bu dosyadaki hareketler onu taşıyan zemindir.

Kurallar: [`../bozulmamali-davranislar.md`](../bozulmamali-davranislar.md) (K, H, D, HY). His notları: [`../feel-notlari.md`](../feel-notlari.md).

**Ters yerçekimi:** koşma değişmez; zıplama, tepe, düşüş sınırı, hızlı düşüş, coyote ve tavan `GravitySign` ile aynalanır, dash dünya yönünde kalır. Ayrıntı: [`gravity.md`](gravity.md).

## Kontroller

| Girdi | Ne yapar | Kod |
|---|---|---|
| Sol stick X | Koşma ve hava kontrolü, **dijital** (`MoveXThreshold` 0.3) | `NormalState`, `RunMath` |
| Sol stick aşağı (yerçekimi yönü) | Havada hızlı düşüş (K6) | `JumpMath` |
| Sol stick (2D) | Dash yönü, 8 yön | `DashDirection.Snap8` |
| Güney tuşu | Zıplama (buffer'lı) | `PlayerController.Update`, `NormalState` |
| Batı tuşu | Dash (buffer'lı) | `NormalState.CheckDashTransition` |

Sağ stick sağ kolun nişanı içindir, bkz. [`grapple.md`](grapple.md). Duvar kontrolleri (bumper'lar): [`wall-movement.md`](wall-movement.md).

## Nasıl çalışıyor

Karakter kinematik bir `Rigidbody2D`. Fizik adımı **60 Hz**. Her `FixedUpdate`'te aktif durum istenen hızı `PlayerController.Velocity`'ye yazar, `KinematicPhysicsHandler.Move` çarpışmalara karşı çözer ve gerçek hızı geri verir. Yerçekimi Unity fiziğinden gelmez.

Yer ve hava tek durumdur: `NormalState` (Celeste `StNormal`). Yerde olmak `IsOnGround` alanıdır; duvar kayması da bu durumun içinde bir bayraktır (`IsWallSliding`). Yere iniş `OnLand()`: dikey hız sıfırlanır, kancalar bırakılır, dash/slingshot/dayanıklılık/kayma süresi yenilenir (`RefillOnLand`), sonra renk, ses, toz, titreşim. Yerden ayrılış `LeaveGround`. Dış kod yer/havayı durum tipine değil `PlayerController.IsInNormalGround` / `IsInNormalAir` / `IsWallSliding`'e sorar.

### Koşma (K1–K4)

- Girdi dijital: `|LeftStick.x| ≥ MoveXThreshold` ise `MoveX` ±1, değilse 0. Stick'in eğikliği hızı değiştirmez.
- Yatay hız hedefe (`MoveX × MaxRun`) `RunAccel` ile yaklaşır: 0.09 sn'de tam hız, durmak da aynı ivmeyle.
- Hız `MaxRun`'ın üstündeyken ve stick aynı yöndeyse `RunReduce` kullanılır: ileri basmak fazla hızı bırakmaktan yavaş söndürür.
- Havada ivmeler `AirMult` (0.65) katı. Kancadan gelen momentum da bu kuralla söner (S11); kancaya özel hava kuralı yok.
- Yere inişte yatay hız kesilmez, normal kuralla söner (hyper ve kanca momentumu korunur).
- Yer ve hava aynı saf fonksiyon: `RunMath.Step` (`RunMathTests`).

### Zıplama (H1)

- Her oyuncu zıplaması dikey hızı `JumpSpeed` (15) yapar ve `JumpHoldTime` (0.2 sn) boyunca bunun altına düşürmez (tutma).
- **Kısa zıplama** (`ShortHopEnabled`, asset'te açık, Celeste): tutma ve tepedeki yarım yerçekimi yalnızca tuş basılıyken işler. 0.2 sn dolmadan bırakmak alçak zıplama verir; sonrasında tuş önemsiz. Kapalıyken tuşa dokunmak da tam zıplamadır. PlayMode kural testleri kapatır (`PlayerRuleTestBase`), açık hali `AirEntryRulesTests.H1_ShortHopEnabled_ReleasedIsLower` ölçer.
- Tam zıplama 60 Hz'de **3.82 birim, tepeye 0.33 sn** (sürekli formül 4.0; hız konumdan önce güncellendiği için ayrık değer alçak, Celeste'te de böyle).
- Zıplama stick yönüne `JumpHBoost` (5.7) ek yatay hız verir (K5).
- Tavana çarpınca dikey hız ve tutma sıfırlanır.

### Yerçekimi: tek kural (H2)

Bütün havaya girişlerde aynı kural (`NormalState.ApplyCustomGravity` → saf `JumpMath`, `JumpMathTests`):
- Dikey hız düşüş sınırına `CoreGravity` (128.6 b/sn²) ile yaklaşır.
- |vy| < `HalfGravThreshold` (5.7) iken yarım yerçekimi (tepe süzülmesi; kısa zıplama açıkken yalnızca tuş basılıyken).
- Düşüş sınırı `MaxFall` (22.9). Stick yerçekimi yönündeyken ve düşüş sınıra varmışken `FastMaxFall`'a (34.3) `FastMaxAccel` (42.9) ile açılır, bırakınca geri döner (K6).
- Duvar kayarken sınır `WallSlideMath.MaxFall` olur (bkz. [`wall-movement.md`](wall-movement.md)).

### Havaya giriş profilleri (`AirEntry`)

Havaya her geçiş (`new NormalState(context, hız, AirEntry.X())` ya da yerden ayrılınca `LeaveGround`) adı olan bir profil seçer (`Player/States/AirEntry.cs`). Profiller yalnızca zıplama tutmasında, coyote'ta, kilitlerde, taşınan hızda ve birkaç tekniğe özgü pencerede ayrılır; yerçekimi hepsinde aynı.

| Havaya giriş | Profil | Tutma | Ayrıca | Kural |
|---|---|---|---|---|
| Yerden zıplama, coyote zıplaması | `Jump` | var | | H1 |
| Kenardan yürüyerek düşme | `WalkOff` | yok | coyote açılır | H1 |
| Yukarı oda geçişi | `RoomTransitionUp` | var, **tuştan bağımsız** (Celeste `AutoJump`, yere inene kadar) | `JumpSpeed`; kısa zıplama açıkken de tam yükseklik, yoksa oyuncu yeni odanın kenarından geri düşer | H1 |
| Duvar zıplaması | `WallJump` | var | `WallJumpForceTime` yatay kilit (stick boşsa yok) | W5, W13 |
| Tırmanma zıplaması | `ClimbJump` | var | stick boşsa iade penceresi (`WallBoostDirection/Time`) | W5, W14 |
| Climb hop | `ClimbHop` | yok | hop bekleme, `NeutralInputTime` | W15 |
| Hyper / wavedash, super | `Hyper` | var | iz efekti | HY |
| Wallbounce | `Wallbounce` | var, `SuperWallJumpVarTime` (0.25) | | HY10 |
| Swing'i tetikle bırakma (kancadan tek çıkış; zıplama tuşu bir şey yapmaz) | `SwingRelease` | yok | taşınan hız (sönümlü) | S9–S11 |
| Slingshot çıkışı (büyük dash bitince, `SlingEndSpeed`) | `SlingshotLaunch` | yok | taşınan hız (sönümlü), slingshot kanca kilidi | L5, L7 |
| Launch pad | `LaunchPad` | var (AutoJump) | çapraz atışta yatay kilit; dash'li girişte `IsDashLaunch`, hız × `LaunchPadDashMultiplier` ([`platforms.md`](platforms.md)) | H2, L5, PD |
| Spiral node'dan tetikle bırakış | `SpiralRelease` | yok | `SpiralExitHoldTime` boyunca havada fren yok | SP5, SP8 |
| Dash sonu, kanca kopması (duvara çarpma, hareketli node), çiçeğin bırakması, respawn | `Fall` (çiçek: `SwingRelease`) | yok | | H2 |
| Duvardan bırakma, dayanıklılık bitmesi | `WallDrop` | yok | duvarın hızı taşınır, coyote yok, kilit yok | W9, W12 |

Fabrikaların parametreleri `AirEntryTests`'te, kural testleri `AirEntryRulesTests`'te.

### Coyote ve buffer

- **Zıplama buffer'ı:** basış `PlayerController.Update`'te `JumpBufferTimer`'ı doldurur (`JumpBufferDuration` 0.1 sn), `FixedUpdate` başında fizik adımıyla düşer. Yere değen ilk adımda buffer doluysa zıplanır. Hit-stop'ta basılan zıplama da yazılır ve donma boyunca azalmaz; pause'da ve respawn'da yazılmaz, respawn temizler. Duvar zıplamaları da aynı buffer'ı kullanır.
- **Coyote:** kenardan yürüyerek düşünce `CoyoteTimeDuration` (0.1 sn) açılır. Duvardan ayrılınca açılmaz (W9). Coyote ve havadaki kilit sayaçları fizik adımında düşer.

### Hareketli zeminden zıplama

Üstünde durulan `IMovingSurface`'in `JumpBoostMultiplier`'ı > 0 ise yüzeyin hızı × çarpan zıplamaya eklenir ve tutma toplam yukarı hızla yapılır. Coyote zıplamasında son yüzey (`LastMovingSurface`) kullanılır. Ayrıntı: [`platforms.md`](platforms.md).

### Dash (D1–D7)

- **Hak:** `HasDashCharge`, tek bool. Yenileyenler: yere inmek, kancaya tutunmak (tek ya da çift; `SwingingState` ve `DualSwingingState` girişi), launch pad, respawn, hyper/super (koşullu, aşağıda). Sahne açılışında dolu. **Yenileme beklemesi** (D2): dash başladıktan sonra `DashRefillCooldown` (0.1 sn) içinde yere değmek yenilemez; yerde durulursa bekleme bitince yenilenir.
- **Yön, 8 yön** (D5): stick bir eksene `DashAxisSnapAngle` (30°) yakınsa tam o eksen, değilse çapraz. Eğiklik önemsiz; |stick| < 0.1 ise baktığı yön. Saf `DashDirection.Snap8` (`DashDirectionTests`).
- **Hit-stop ve yön okuma** (D6): her dash `HitStopDuration` (0.05 sn) donarak başlar. Yön hit-stop bittikten sonraki ilk fizik adımında stick'ten yeniden okunur; stick o an boşsa basış anındaki yön kalır.
- **Hareket:** `DashSpeed = DashDistance / DashDuration` (5 / 0.15 = 33.3), yerçekimsiz, sabit yön. Süre fizik adımının tam katı olmalı (9 adım, `PlayerStatsSanityTests`). Dash zamanlayıcısı fizik adımında ilerler; hit-stop dash süresinden yemez.
- **Bitiş** (saf `DashState.EndVelocity`, `DashEndVelocityTests`): yatay ve yukarı dash'ler `EndDashSpeed` (22.9) ile biter, yukarı bileşen `EndDashUpMult` (0.75) katı; aşağı ve çapraz aşağı dash'ler hızını korur. Malzeme içinde biten dash yavaş çıkar (× `DashMaterialSpeedMultiplier`, SB7). Bitince `AirEntry.Fall`; yerde bitse bile sonraki adımda iner.
- **Buffer** (D7): hak ya da durum uygun değilken basılan dash `DashBufferTime` (0.08 sn) saklanır ve uygun olunca atılır. Fizik adımında azalır, hit-stop'ta azalmaz.

Geri bildirim: yön kesinleşince (donmadan sonraki ilk adım) dash yönünde bir ekran sarsıntısı, güç `DashImpactMultiplier` (asset 0.5; KH3). Hak geri gelince gövde 0.12 sn beyaza parlar (`PlayerColorController.FlashRefill`, miktar 0.8; KH4); hak zaten varken ve respawn'da parlamaz, ses ve titreşim yok.

### Dash teknikleri (HY)

Her dash adımında bitiş kontrolünden önce sırayla `TryHyper` → `TrySuper` → `TryWallbounce` denenir. Hepsi zıplama buffer'ının dolu olmasını ister. Saf yön kuralları `DashState`'te (`HyperDashMathTests`).

| Teknik | Koşul | Sonuç | Hak |
|---|---|---|---|
| **Hyper / wavedash** | `HyperEnabled`; dash çapraz aşağı (yatay ve aşağı bileşen ≥ `HyperMinAxis`); yerde (havadan gelen çapraz aşağı dash yere değince wavedash) | yatay `HyperSpeedX` (46.4), dikey `JumpSpeed × HyperJumpYMultiplier` (7.5), tutmalı | dash `HyperRefillDelay`'i geçtiyse iniş gibi her şey yenilenir |
| **Super** (HY9) | dash yatay, yerde | yatay `SuperJumpH` (37.1), dikey `JumpSpeed`, tutmalı | hyper'la aynı |
| **Wallbounce** (HY10) | dash dümdüz yukarı (yerçekimine karşı), duvar `WallJumpCheckDistance` içinde (önce sağ); yerde olmak gerekmez | duvardan dışarı `SuperWallJumpH` (24.3), yukarı `SuperWallJumpSpeed` (22.9), tutma 0.25 sn | yenilemez |

Zamanlama: zıplama dash'e basıldıktan sonra yaklaşık 0.2 sn içinde (hit-stop + dash). Yerde dash ve zıplamaya aynı karede basmak teknik değil, normal zıplama + hava dash'i verir. Hyper uçuşu yerde bitince yatay hız korunur ve normal kuralla söner (HY7, K4). Tasarım: [`../superpowers/specs/2026-12-01-hyper-dash-design.md`](../superpowers/specs/2026-12-01-hyper-dash-design.md).

### Havada duvar çarpması (Celeste `wallSpeedRetained`)

Havada hız duvara doğruyken duvara çarpılırsa yatay hız sıfırlanır, çarpma hızı saklanır. Duvar `WallSpeedRetentionTime` (0.06 sn) içinde biterse (köşe, duvar ucu) hız geri verilir; ters yöne basılırsa ya da pencere dolarsa verilmez. Saf `WallSpeedRetention` (`WallSpeedRetentionTests`). Taşıyan yüzeyin hızı bu hesaba girmez. 0 geri vermeyi kapatır.

### Köşe düzeltmesi (Celeste `UpwardCornerCorrection` / `DashCornerCorrection`)

`KinematicPhysicsHandler.Move` içinde, çarpışma çözüldükten sonra. Adaylar en yakından uzağa dört adımda denenir (`CornerCorrectionMath`, `CornerCorrectionMathTests`); kaydırma hıza sayılmaz; değer 0 kapatır.
- **Tavan:** havadaki `NormalState`'te ve `DashState`'te. Yukarı hareket tavana takılırsa en fazla `CeilingCornerCorrection` (0.25) yana kaydırılır; yatay hız yönünde, sıfırsa iki yöne.
- **Dash:** yalnızca `DashState`'te. Yatay hareket köşeye takılırsa en fazla `DashCornerCorrection` (0.25) dikey kaydırılır; önce dikey hızın yönü, yoksa aşağı. Aday ancak `skinWidth`'ten (0.02) fazla ileri kazandırıyorsa kabul edilir; yoksa köşeye hâlâ sürten aday oyuncuyu iki yükseklik arasında götürüp getirir (`ToleranceRulesTests` T2).

Celeste'ten farklar: Celeste 4 px (0.5 birim) kullanır, burada gamepad'de fazla kaygan geldiği için 0.25. Celeste'in aşağı dash'te yere değince yaptığı yan kaydırma yok. Tırmanmada tavan düzeltmesi yok.

**Cast kısaltması kuralı:** hareket cast'lerinin kısaltması (`castShrinkOffset`, 0.01) `2 × skinWidth`'ten (0.04) küçük olmalı. Büyük olursa tam boydaki 1 karelik boşluk "açık" görünür, köşe düzeltmesi oyuncuyu içine hizalar ve `Outlines` zeminde gömülü kalır. Sensörler ayrı değer kullanır (`boxShrinkOffset`, 0.05). Test: `NotchRulesTests`.

## Gövde esnemesi (KH1)

Yalnızca görsel: `Player/Visual/Squash` objesi (pivotu ayak hizasında) ölçeklenir, altında `Animation` (gövde sprite'ı ve kontur) ile `Eyes` durur. Kollar, ipler, eller, toz ve çarpışma kutusu esnemez. Ölçek bir kerede ayarlanır, her karede iki eksen ayrı ayrı 1'e döner (`SquashMath.Step`, 1.75/sn); hit-stop'ta donar, respawn sıfırlar. Değerler `Player/SO/PlayerSquashSettings.asset`'te (en, boy):

| An | Ölçek | Tetik |
|---|---|---|
| Zıplama, coyote, duvar/tırmanma zıplaması, super/hyper, wallbounce | 0.6, 1.4 | `AirEntry.Kind`; coyote `HandleCoyoteJump` |
| Seri zıplama (yukarıdakinin yerine) | `SeriesJump` 0.85, 1.15 | `PlayerAnimationController.OnJumped`; iniş ezmesinin üstüne yazar |
| Launch pad dikey / yana | 0.5, 1.5 / 1.5, 0.5 | hızın baskın ekseni |
| Dash'li launch pad | temas ve donmada `DashLaunchContact` 1.4, 0.6; donma bitince üstteki pad ölçeği | `AirEntry.IsDashLaunch`, `PlayerSquash.Squash(temas, bırakış)` |
| Kanca bırakışı (salınım, spiral, sapan) yukarı / yana | 0.6, 1.4 / 1.4, 0.6 | hız ≥ MaxRun; aşağı ağırlıklıysa yok (Celeste'te yok) |
| Yere iniş | `Lerp(1, (1.6, 0.4), düşüş / FastMaxFall)` | `NormalState.OnLand` |
| Hızlı düşüş | (MaxFall+FastMaxFall)/2'den FastMaxFall'a `1 → (0.5, 1.5)` | `NormalState.ApplyCustomGravity` |

Dash'te esneme yok (Celeste'te de yok). Climb hop, kenardan düşme, yukarı oda geçişi esnemez.

## Gövde animasyonları (BA2–BA11)

`Candy.controller` elle düzenlenmez: `Rock The Game/Barda Controller'ını Kur` (`Editor/BardaControllerBuilder.cs`) baştan kurar; eski hali `Candy-Eski.controller`. Klipler `Barda Kliplerini Üret` ile (`BardaClipBuilder`; `SubClips` şerit parçalarından alt klip kurar). Bütün geçişler 0 sn (göz eğrisi basamaklı). Yalnız görünüm: girdi ve hareket hiçbir klibi beklemez.

| Durum | Klip | Ne zaman |
|---|---|---|
| Idle / Run | `durma` / `kosu-2` (`RunClip` sabiti) | yatay hız 0,5 b/sn altı / üstü |
| Jump | `ziplama` | `JumpTrigger`: her zıplamada baştan (havada da); bitince son karede bekler. Yerinde zıplama hariç |
| Chain / ChainOther | `seri-ziplama` / `seri-ziplama-obur-ayak` | seri zıplama (aşağıda), ayak `JumpChain` (1 / 2); yükselirken klip bitince `Rise`, düşmeye başlayınca hemen `Fall` |
| Hop | `yerinde-hava` (`yerinde-ziplama` kare 2–7) | yerinde zıplama (aşağıda); kare `HopPhase`'den, yani dikey hızdan |
| Rise | `yukselis` (zıplamanın son karesi) | zıplamadan havalanıp yerçekimine karşı hız > 0,5 (launch pad, kanca bırakışı) |
| Fall | `dusme` | havada, yerçekimine karşı hız < 0,1 |
| Land | `inis` | yere değince ve yatay hız < 0,5; koşu varsa doğrudan Run |
| Dash / DashExit | `dash-surus` (kare 1–2) / `dash-cikis` (kare 3) | `DashState` boyunca / bitince bir kare; ileri yön |
| DashUpForward, DashUp, DashDownForward, DashDown (ve `…Exit`) | `dash-yukari-capraz`, `dash-yukari`, `dash-asagi-capraz`, `dash-asagi` (`-surus` / `-cikis`) | aynı düzen, `DashPose` seçer (aşağıda) |
| Swing | `sallanma-dongu` (öne 0–6 + geri 1–5) | süre `SwingPhase`'den: `SwingAnimMath` (açı + teğet hız, bakış yönüne göre; 0..0,5 öne, 0,5..1 geri) |
| Climb | `tirmanma` | tırmanırken; kare `ClimbPhase`'den (duvarda gidilen yol), ayrıntı [`wall-movement.md`](wall-movement.md) |
| WallTired | `duvarda-yorulma` | tutunurken duruyor ve dayanıklılık uyarısı açık |
| WallSlide | `duvardan-kayma` | `IsWallSliding` |
| SlingGather / SlingFlight | `sapan-gerilme` (kare 0–2) / `sapan-ucus` (3–6) | `SlingshotState` gerilme / fırlatış; kareyi durumun sayacı sürer (`SlingPhase` ← `PhaseProgress`, `SlingAnimMath`), süre değişince uyar, hit-stop'ta durur |
| SlingRelease | `sapan-cikis` (7–8) | fırlatış süresini doldurunca (`SlingshotState.Completed`); zıplama, dash, kanca, duvar ve iniş keser |
| Duck | `comelik` (`comelme` kare 1–4) | `IsDucking` sürdükçe (çömelik zıplamada havada da; bu sırada `ziplama` oynamaz). Kare `DuckPhase`'den (`DuckAnimMath`): iniş kareleri 45'er ms, sonra iki bekleme karesi 0,5'er sn (nefes) |
| DuckUp | `comelme-kalkis` (kare 5–6, hız 1,5×) | yerde dururken kalkınca (~0,12 sn); koşu, zıplama, dash, kanca, düşme anında keser |
| Skid | `donus-kaymasi` | yerde, çömelik değilken, stick yatay hıza ters ve eski yöndeki hız ≥ 0,5 × `MaxRun` (`SkidDetector`). Yüz yeni yöne bakar. Yeni yönde koşu hızına varınca (~0,18 sn) ya da klip bitince (0,25 sn) koşuya döner; stick geri dönerse, zıplama, dash, kanca, düşme ve çömelme keser; en erken 0,25 sn sonra yeniden. Hız zemine göre (platform taşıması `Velocity`'de yok) |
| Ledge | `ucurum-kenari` | yerde hareketsiz (stick boşta, zemine göre yatay hız < 0,1), çömelik değil, bakılan tarafta merkezden 0,15 ileride 1,5 birim içinde zemin yok, 0,45 geride zemin var (`LedgeAnimMath`). İniş klibi bitince de buraya geçer |
| Push | `duvari-itme` | yerde, çömelik değil, stick duvara doğru ve o yandaki duvar sensörü dolu; çarpınca hemen, bırakınca anında biter. Tırmanma ve dönüş kayması önceliklidir |
| IdleLook / IdleCrown / IdleYawn | `bekleme-bakinma` / `bekleme-tac` / `bekleme-esneme` | uzun süre girdi yokken biri bir kez oynar (aşağıda) |
| GravityFlip | `yercekimi-donusu` | takla sürdükçe; hız `GravityFlipVisualDuration`'a göre (kurucu hesaplar, değer değişirse yeniden kur) |

**Dash yönü:** 8 yön 5 çizimle oynar, sola gidenler sprite aynasıdır. `DashAnimMath.Pose` (saf; oyuncu ve hayalet) çarpışma çözülmüş hızdan `DashPose`'u verir: -2 aşağı … 0 ileri … 2 yukarı, yukarı = yerçekimine karşı (ters yerçekiminde ekranda aşağı dash `dash-yukari` oynar). Yön sürerken değişirse poz da değişir: hit-stop'ta çevrilen stick, duvara çarpınca yukarı kayma. Yerdeyken aşağı poz yok, gövde ileri pozda kayar. Engele dayanınca ve çıkış karesinde son poz kalır. Mesaja ve kayda alan eklenmedi, hız zaten var.

**Yerinde zıplama (BA8):** seçim `JumpClipMath.Pick` (saf; yeni zıplama klibi buraya eklenir): yerden ya da coyote zıplaması, çömelik değil, stick yatayda boş (`MoveXThreshold`), zemine göre yatay hız < 0,5 b/sn. Koşarken ve duvara basarken normal zıplama. Platformun zıplama boost'u sayılmaz: platforma göre yerinde zıplanmıştır (boost stick boşken havada sönerek sürer, poz değişmez). Kare yerçekimine karşı hız / `JumpSpeed` sınırlarından (0,8 · 0,45 · 0,15 · −0,15 · −0,5): hazırlık karesi (1) atlanır, iniş kareleri (8–9) kullanılmaz, iniş var olan `Land`. Havada stick'le yatay hız ≥ 0,5 olunca `ziplama` son karesi / `dusme`'ye geçer ve geri dönmez. Dash, kanca, duvar, sapan, launch pad ve yerçekimi dönüşü anında keser. Bilinen: fırlama karesi zıplama esnemesiyle (0.6, 1.4) üst üste binince gövde çok incelir (normal zıplamadaki kadar).

**Seri zıplama (BA11):** karar `JumpChain` (saf; oyuncu ve hayalet). Yerden / coyote zıplaması: önceki zıplamadan sonra yerde en çok 0,1 sn (`MaxContactSeconds`, zıplama tamponu kadar) kalındıysa. Duvar zıplaması: önceki de duvar zıplaması ve arada yere basılmadıysa. İlk zıplama her zaman normal (ya da yerinde); yüksekten düşüp zıplamak seri değil. Ayaklar sırayla değişir. Seriyi ve ayak sırasını bitirenler: yerde ya da duvara tutunarak (`ClimbState`) 0,1 sn'den uzun kalmak, tırmanma / hyper / super / wallbounce zıplaması, çömelik zıplama, dash, kanca, sapan, launch pad, yerçekimi dönüşü, oda geçişi, respawn. Duvarda kayma (tutunmadan) bitirmez. Yatay hız aranmaz: yerinde art arda zıplamada seri klibi `Hop`'tan önce gelir.

**Sapan eğilmesi:** uçuşta `Squash` (gövde, gözler) uçuş yönüne döner: yataydan açı, en çok `SlingLeanMaxDegrees` (35), sağ/sol aynalı, tam dikte yön bakıştan. Serbest kalınca `SlingLeanReturnSeconds` (0,1 sn) içinde dikleşir; yer, duvar, zıplama, dash, kanca, respawn ve oda geçişinde hemen sıfır. Dönme merkezi `SlingLeanPivot` (gövde topu). Hepsi `PlayerSquashSettings`'te. `Squash`'ın konumunu tek yer yazar (`PlayerAnimationController.PlaceSquash`: duvar kaydırması + eğim). Kolların yalnız çizilen omzu gövdeyle döner ve `SlingLeanShoulderPull` (0.5) kadar eksene çekilir (`ShoulderLean`; `ArmController` ve kanca yerinde kalır). Toz ve çarpışma kutusu dönmez. Sapan boyunca gövde fırlatış yönüne bakar; oynanışın yönü stick'i izler (`GameplayFlipX`).

**Uçurum kenarı ve duvarı itme (BA6):** yalnız görünüm; hareket, çarpışma ve sensörler değişmez. Kenar sorgusu `KinematicPhysicsHandler.HasFooting` (en çok iki raycast, bellek ayırmaz, yalnız hareketsizken): zemin ve tek yönlü platform sayılır, trigger (diken, asit) sayılmaz. 1,5 birim derinlik: tek karelik basamak ve çukur tetiklemez. Sallanırken ön nokta 0,1 daha ileri alınır (titreme payı). Sırtı uçuruma dönükken oynamaz. İtmede gövde duvar kaydırmasıyla (`WallAnimMath.SquashOffsetX`) duvar yüzeyine oturur; tek yönlü platformun yanı itilmez (duvar sensörü yalnız zemin katmanı). Bilinen: oyuncu uca çok taşarsa (merkez kenarın ~0,2 ötesinde) sprite'ın iki ayağı da boşta görünür; sağa bakarken itmede öndeki göz ~0,07 birim duvara taşar.

**Bekleme hareketleri (BA7):** yerde, `NormalState`, hareketsiz, çömelik ve uçurum kenarında değil, itmiyor, girdi yokken `IdleFidgetTimer` (saf, rastgelelik dışarıdan) sayar: ilki 6 sn sonra, sonrakiler bir öncekinin bitiminden 5–9 sn sonra. Aynısı art arda gelmez; esneme ilk sırada gelmez ve ağırlığı 0,4 (ötekiler 1). Süre klipten okunur. Herhangi bir girdi (stick'ler 0,15 üstü, zıplama, dash, tetikler, bumper'lar) aynı karede keser; pause, hit-stop, respawn/dondurma (yarış sayacı dahil), oda geçişi ve ölüm de sayacı sıfırlar; `timeScale` 0'da ilerlemez. Hareketli platformda taşınırken oynar. Kollar için: `PlayerAnimationController.CurrentFidget`, `FidgetProgress`.

**Klibin gözleri:** her klip `EyePose` noktasına (Animator altında boş çocuk) stüdyonun `look` / `gaze` (x, y; piksel/24, gaze ters çevrilir) ve `lid` (z) verisini basamaklı eğri olarak yazar. `PlayerEyesController` sıfırdan farklıysa ya da bekleme hareketi oynuyorsa bunu uygular: göz bebeği `maxPupilOffset` içinde kalır, kapak kırpma şeridinin en yakın karesidir (açık, ince, yarım, kapalı), rastgele kırpma ve hıza göre bakış susar. Bitince gözler aynı karede normale döner. Sola bakış ve ters yerçekimi ek hesap istemez (göz kökü aynalanır). Bekleme dışında `duvari-itme` (1 px ileri, kapak 0,35–0,5) ve yönlü dash'lerde (gidilen yöne bakış) veri var.

**Hayalette bekleme yok:** mesaj ve kayıt stick ya da tetik taşımıyor; yerinde durup nişan alan rakip esniyor görünürdü, rastgele seçim de eşitlenemez. Hayaletin `IdleFidget` parametresi hep 0, `EyePose`'u yok (itmede göz kısılmaz).

**Zıplama sinyali:** `PlayerController.Jumped(JumpKind)` — Ground, Coyote, Wall, Climb, Hyper (super dahil), Wallbounce. Havaya girişten `JumpSignal.FromEntry` ile, coyote `HandleCoyoteJump`'tan. Kenardan düşme, climb hop, launch pad, kanca bırakışı ve oda geçişi zıplama değildir.

**Hayalet:** mesajda zıplama alanı yok; `JumpPoseDetector` pozdan bulur (yerçekimine karşı hız zıplama hızına sıçrar; yükselirken duvardan duvara zıplamada yatay yön döner). Mesajda sapan alanı da yok; `SlingPoseDetector` bulur (gerilme: iki anchor aynı node'da ve sapan hakkı harcanmış ya da yerde (yerde hak hemen dolar); uçuş: anchor yok, hız `SlingDashSpeed` ±%5; çıkış: uçuş süresinin %60'ı dolmuş. Gerilmeden uçuşa geçişteki 0,12 sn'ye kadarki boşlukta gerilme pozu sürer). Yaklaşık: hit-stop'u ayrı bilmez, uçuş kareleri hit-stop süresi kadar ileri gider.

**Hayalette yerinde zıplama:** stick bilinmiyor; zıplama yerden kalkmışsa (arada düşüş, duvar, dash yok), çömelik değilse ve pozdaki yatay hız < 0,5 ise `Hop`. Farkları: duvara basarak zıplayan rakip de yerinde zıplar görünür; boost'lu yatay platformda pozdaki hız boost'u içerdiği için normal zıplama görünür. Ağ mesajı ve kayıt biçimi değişmedi.

**Hayalette seri zıplama:** aynı `JumpChain`. Tür pozdan (`JumpClipMath.PoseKind`): zemin bayrağı açıksa ya da yerden ayrılalı 0,1 sn olmadıysa yerden, değilse yatay hızlı olan duvar, dik olan tırmanma zıplaması. Ayak sırası rakiple birebir tutmayabilir. Tek karelik yer teması poza düşmemişse zemin sorgusu karar verir; sorgusu olmayan hayalet ekranında düşerken yapılan dik zıplama yerden sayılır.

**Hayalette çömelme ve kayma:** mesajda ve kayıtta çömelme alanı yok. Gönderen (`LocalPlayerBroadcaster`, `PlayerFrameReader`) çömelikken gövde ölçeği yerine `GhostBodyScale.DuckMarker` (1.15, 0.6) yazar; `GhostView` bunu çömelme pozuna çevirip ölçeği 1, 1 yapar. Eski kayıtlardaki sabit çömelik ölçek aynı değer olduğu için onlar da iki kez ezilmez (eski giriş/kalkış esnemesinin ~0,2 sn'lik kareleri kayıtta olduğu gibi kalır). Hayalette çömelik zıplamanın esnemesi yoktur. Kayma konum farkı ve bakış yönünden bulunur (yaklaşık: bakış gönderenin stick'ini 0,3 eşiği olmadan izler); seyrek örnekler yüksek hızı atlamasın diye son koşu hızı kısa süre hatırlanır, anchor varken ve sapanda kayma yoktur.

**Hayalette beliriş (BA9):** ilk poz, ışınlanma ve yeniden belirişte klip doğrudan `Idle` ya da `Fall` başlar (boş parametrelerle iniş oynamaz). Ayağın altında zemin varken görülen zıplama, arada yere basış örneklenmemiş olsa da seri sayılır. Işınlanma eşiği 3 birim + hız × 0,1 sn: hızlı uçuşta takılan bir kare sapan takibini sıfırlamaz.

**Omuz ve takla (BA9):** çizilen omuz gövdenin yatay ölçeğini izler (oyuncu ve hayalet; `ArmController` yerinde). Yerçekimi dönünce sprite, görsel takla başlayana dek (`GravityFlipSettleTime`) eski yönünde kalır; oynanışın yönü aynı karede döner (`PlayerController.FlipPending`, hayalete ve kayda giden bakış bununla düzeltilir).

**Hayalette kenar ve itme:** kenar, yerel oyuncunun zemin sorgusuyla hayaletin konumunda yapılır (ekran hayaletinde yok; uyuyan odada zemin bulunmadığı için oynamaz). İtme hayalette yoktur: mesaj ve kayıt stick taşımıyor, duvar dibinde boşta durmakla itmek aynı poz.

**Kol pozları (KL1–KL7):** eller ve kollar kodla çizilir (`ArmVisual`; boşta yalnız süzülen el, [`grapple.md`](grapple.md)); gövde karesi poz tanımlıyorsa tutunmayan el oraya gider ve ince kol görünür. Veri `ArmClipPosesSO` (`Player/SO/ArmClipPoses.asset`, `ArmVisualSettings` üstünden): kare anahtarı sprite, her el için **elin ortasının** şerit pikseli (sol alttan, sağa bakarken), `Behind` (el gövdenin arkasında; `duvari-itme`de arka el) ve biçim (`Free`, `WallFlat`, `WallGrip`, `Ground`, `Fist`, `None`); ön el bakılan taraftaki koldur. El biçimi: `Free` ve `Ground` gövde merkezinden 0,5 birimden yüksekte avuç içi, altta düz el (`Ground` yatay); `WallFlat` düz avuç; `WallGrip` tutunan el; `Fist` yumruk. Öncelik: kanca > nişan > klip pozu > süzülen el (duvardaki pozu nişan bozmaz; yerde sol kolun nişanı, yani hareket stick'i de bozmaz). Girişte el `ClipBlendSeconds` (0,08 sn) içinde gider, sonra kareye kilitlenir; çıkışta yay hızsız devam eder. Klipler: `duvari-itme`, `bekleme-tac`, `bekleme-esneme`, `ucurum-kenari` (çark), `duvarda-yorulma` (eller duvarda, kare 5–6'da arka el kopar), `bekleme-bakinma` (ön el alnın üstünde siper), `donus-kaymasi` (eller geriye savrulur, son karede pozsuz), `comelme` (kare 2–5'te eller zeminde). Hayalet aynı pozu kendi gövde sprite'ından okur (mesaj ve kayıt değişmez); itme, bekleme ve yorulma klipleri hayalette oynamadığı için kolları da oynamaz. Önizleme: `Rock The Game/Kol Pozu Önizleme` ya da `ArmPosePreview.Render(şerit, png, sola, tersYerçekimi)`, açık sahneye dokunmaz. Testler: `ArmClipPoseTests`.

Testler: `BardaAnimationLogicTests` (EditMode), `BardaAnimationRulesTests` (PlayMode).

## Çömelme (KH6)

Yerde stick aşağıda (`MoveXThreshold`, 0.3) → `PlayerController.Duck()`: `BoxCollider2D` boyu `DuckHeightRatio` katı, offset ayak sabit kalacak şekilde kayar (yerçekimi işaretine göre). Gövde konumu, kanca ve nişan noktası yerinde kalır. Kalkma `TryUnduck()`: ayakta kutu `KinematicPhysicsHandler.OverlapsSolid` ile sınanır (tek yönlü platform sayılmaz).

- Yerde: koşu yerine `DuckFriction` ile söner; durmuş ve sıkışmışsa `DuckCorrectCheck` içinde açık tarafa `DuckCorrectSlide` ile kayar.
- Yerden zıplama aşağı basılıysa çömelik kalır (küçük kutuyla yükselir), düşerken kalkar. Zıplama hızı değişmez; çömelik super ayrı bir teknik değildir (hyper dash yönünden belirlenir, `DashState`).
- Diğer havaya girişlerde ve `NormalState` dışındaki durumlarda (dash, kanca, tırmanma, geçiş) yer varsa kalkılır; yer yoksa küçük kutu korunur.
- Çömelikken duvara tutunulmaz. Çapraz aşağı dash karakteri çömeltmez; demo dash yok (KH9, Someday).
- Görsel: poz sprite'ta çizili (yukarıdaki `Duck` / `DuckUp`), kod ayrıca ezmez: `DuckPose`, `DuckEnter`, `DuckExit` 1, 1 (`PlayerSquashSettings`).
- Sprite çarpışma kutusundan büyüktür: ayakta çizim kutunun ~1,1 birim üstüne taşar (kutu 1, çizim ~2,1); çömelik bekleme karesi de küçük kutunun (0,55) ~1,1 birim üstüne taşar (baş ~0,7, gerisi taç). Alçak tavanda taç ve başın üstü tavana girer.

| Alan | Değer | Celeste |
|---|---|---|
| `DuckHeightRatio` | 0.55 | 6/11 |
| `DuckFriction` | 71.4 | 500 px/sn² |
| `DuckCorrectCheck` / `DuckCorrectSlide` | 0.57 / 7.14 | 4 / 50 px |

## Game feel bağlantıları

| Olay | Ne olur | Kod |
|---|---|---|
| Dash başlangıcı | Hit-stop + kamera sarsıntısı (`DashImpactMultiplier`) + `HighImpact` ve `Dash` titreşimi + ses | `DashState.EnterState` → `PlayerController.NotifyImpact` |
| Dash süresince | Kâğıt kesik iz: dişli, üç renkli şerit, dünyada sabit; hit-stop'ta donar. Ayarı `PlayerEffectSettings.asset` → `DashTrail`. `TrailMaterial` boşsa eski çizgi ve gövde kopyaları geri gelir. | `PlayerVFXManager.HandlePaperTrails`, `PaperTrail` |
| Sallanma (tek, çift, spiral çıkış freni), hızlı düşüş (MaxFall üstü), launch pad yükselişi | Aynı kâğıt iz, kendi renk ve ölçüsüyle: `SwingTrail`, `FastFallTrail`, `LaunchPadTrail`; dash'li pad yükselişinde (`NormalState.IsDashLaunchFlight`) `LaunchPadDashTrail`: aynı renkler, 0.24 sn, yarı genişlik 0.6, 4 gövde kopyası (kopyalar izin arkasında çizilir, büyük ölçüde örtülür; rakip hayalet normal pad izini çizer). Sallanma ve pad'de düz renkli gövde kopyaları da çıkar (`CopyInterval`, `CopyLimit`; `TrailCopyMaterial` boşsa çıkmaz) | `PlayerVFXManager.CurrentTrailStyle`, `PaperCopy`, `PaperSilhouette.shader` |
| Sapan fırlatışı ve uçuşu (hız `SlingshotSwapMinSpeed` altına inene kadar); hyper (yatay hız `MaxRun` üstündeyken, yere inene kadar) | Sapanda üç telli kurdele (`SlingshotTrail`), hyper'da kuruyan fırça izi ve iki gövde kopyası (`HyperTrail`). Çizimi `PaperTrailStyle.Shape` seçer. Wallbounce'un izi yok, kendi patlaması var | `PlayerVFXManager.CurrentTrailStyle`, `PaperTrail` |
| Zıplama / iniş | Ses, `Jump` / `Land` titreşimi, toz (aşağıdaki satır) | `NormalState`, `PlayerController.PlayJumpFeedback` |
| Tek vuruşluk efektler | Koşu, ani dönüş, zıplama, yumuşak/sert iniş, duvar zıplaması, wallbounce, dash, kanca bırakma, sapan çıkışı ve çarpması, yeniden doğma. Prefab'lar ve zamanlama `PlayerEffectSettings.asset`'te; `HardLandSpeed` (28) `MaxFall` ile `FastMaxFall` arasında, yani sert iniş yalnız hızlı düşüşte çıkar. Efekt dünyada çıktığı yerde kalır | `PlayerVFXManager` (`PlayAirEntry`, `PlayLand`, `HandleGroundDust` …) |
| Hayaletin izi ve tozu | Rakip ve kayıt hayaleti aynı efektleri tek renk, küçük ve silik çizer ([`multiplayer.md`](multiplayer.md)) | `GhostEffects`, `GhostEffectDetector` |
| Dash harcandı | Taç rengi griye döner | `PlayerColorController.SetDashExhausted` |

**Hit-stop** (dash, sapan ve dash'li pad fırlatışı) oyuncuyu ve hareketli platformları/tehlikeleri durdurur. `HitStopManager` `Time.timeScale`'e dokunmaz; `HitStopEvents.IsActive` bayrağı true iken `PlayerController` durum güncellemesini ve `FixedUpdate`'i atlar (yalnızca zıplama buffer'ı yazılır), `PlatformController`, `TriggeredPlatformController` ve `WrappingPlatformManager` yerinde bekler. Durmayanlar: `LaunchPad` cooldown'u, kırılan platform sayaçları, animasyonlar ve parçacıklar.

## Tunable'lar (`PlayerStats.asset`)

Asset'teki gerçek değerler; koddaki varsayılanlar farklı olabilir, asset esas. Celeste değerleri `CelesteReference`'ta; `PlayerStatsSO` sağ tık → *Celeste değerlerini uygula* hepsini × `CelesteScale` yazar. His bütçesi `PlayerStatsSanityTests`'te (tepeye süre 0.28–0.42 sn, havada kalma 0.55–0.8 sn, zıplama 3–4.5 birim, durma 0.05–0.15 sn, dash 4–6 birim).

| Alan | Değer | Celeste |
|---|---|---|
| `MaxRun` / `RunAccel` / `RunReduce` | 12.86 / 142.9 / 57.1 | 90 / 1000 / 400 px |
| `AirMult` / `MoveXThreshold` | 0.65 / 0.3 | |
| `JumpSpeed` / `JumpHoldTime` / `JumpHBoost` | 15 / 0.2 / 5.7 | 105 px / 0.2 sn / 40 px |
| `CoreGravity` / `HalfGravThreshold` | 128.6 / 5.7 | 900 / 40 px |
| `MaxFall` / `FastMaxFall` / `FastMaxAccel` | 22.9 / 34.3 / 42.9 | 160 / 240 / 300 px |
| `ShortHopEnabled` | açık | |
| `CoyoteTimeDuration` / `JumpBufferDuration` | 0.1 / 0.1 | `PlayerStatsSanityTests` 0.01–0.25 bandı |
| `DashDistance` / `DashDuration` | 5 / 0.15 | → `DashSpeed` 33.3 |
| `EndDashSpeed` / `EndDashUpMult` | 22.9 / 0.75 | 160 px / 0.75 |
| `DashBufferTime` / `DashRefillCooldown` | 0.08 / 0.1 | |
| `DashAxisSnapAngle` | 30 | |
| `HitStopDuration` / `DashImpactMultiplier` | 0.05 / 0.5 | dash ve slingshot ortak |
| `HyperEnabled` / `HyperSpeedX` / `HyperJumpYMultiplier` | açık / 46.4 / 0.5 | `SuperJumpH × DuckSuperJumpXMult` / `DuckSuperJumpYMult` |
| `HyperRefillDelay` / `HyperMinAxis` | 0.08 / 0.3 | |
| `LaunchPadSpeed` / `LaunchPadDashMultiplier` | 36 / 1.25 | |
| `LaunchPadDashGrace` / `LaunchPadDashFreeze` | 0.1 / 0.05 | |
| `SuperJumpH` | 37.1 | 260 px |
| `SuperWallJumpH` / `SuperWallJumpSpeed` / `SuperWallJumpVarTime` | 24.3 / 22.9 / 0.25 | 170 / 160 px / 0.25 sn |
| `WallSpeedRetentionTime` | 0.06 | |
| `CeilingCornerCorrection` / `DashCornerCorrection` | 0.25 / 0.25 | 0.5 |

## Kod

- `Player/PlayerController.cs`: FSM bağlamı, zıplama ve dash buffer'ları, dash hakkı, `RefillOnLand`, `NotifyImpact`
- `Player/KinematicPhysicsHandler.cs`: çarpışma çözümü, `IsGrounded`, duvar ve tavan sensörleri, köşe düzeltmesi, tek yönlü platform, hareketli yüzey taşıma
- `Player/States/NormalState.cs` (yer, hava, kayma), `AirEntry.cs`, `DashState.cs` (hyper, super, wallbounce)
- Saf kurallar: `Player/RunMath.cs`, `JumpMath.cs`, `DashDirection.cs`, `WallSpeedRetention.cs`, `CornerCorrectionMath.cs`, `CelesteReference.cs`
- `Player/InputHandler.cs` (`IInputReader`), `Player/IFramePauseable/HitStopManager.cs`, `Player/PlayerVFXManager.cs`, `Player/Visual/PlayerColorController.cs`

## Bilinen kenar durumlar ve GDD ile farklar

1. ~~Dar bir durumda taç rengi yanlış kalıyordu~~ (`DualSwingingState` sıfırlamıyordu). Çift kanca KY10'da (2026-12-10) kalktı; zincirdeki her tutunuş `SwingingState` girişinde `ResetDash` çağırır.
2. **Hit-stop yalnızca dash başlangıcında, slingshot fırlatışında ve dash'li pad fırlatışında var**; çarpma tabanlı hit-stop yok (GDD 2026-12-10'da buna göre düzeltildi).
3. **Tek yönlü platformdan aşağı inilemiyor.** "Drop through" yok.
4. **Basma girdileri `Update`'te tüketiliyor** (zıplama ve dash buffer'ları sayesinde kaybolmuyor). Yeni bir basma girdisi fizik adımında okunacaksa ayrı mandal gerekir.
5. **Ulaşım yolları eski fizikle ölçülmüştü** (`ReachPaths.asset`, 2026-12-06). 32 oda yeni fizikle otomatik ölçülmedi; geliştirici oynayarak kontrol ediyor (CM17).

## Testler

- EditMode: `RunMathTests`, `JumpMathTests`, `DashDirectionTests`, `DashEndVelocityTests`, `HyperDashMathTests`, `AirEntryTests`, `WallSpeedRetentionTests`, `CornerCorrectionMathTests`, `PlayerStatsSanityTests` (his bütçesi dahil).
- Gövde animasyonları: `BardaAnimationLogicTests` (EditMode), `BardaAnimationRulesTests` (PlayMode).
- PlayMode kural testleri: `RunRulesTests` (K1–K6), `AirEntryRulesTests` (H1–H2), `DashRulesTests` (D1–D7), `HyperRulesTests` (HY), `NotchRulesTests` (1 karelik boşluk), `PlayerStartStateTests`.
- Hareket test odası: `RoomNew-MovementTest` (id 107, `TestRooms` x −2000): koşu+zıplama, dash, tırmanma, iki duvar arası, alçak tavan (hyper/super).
