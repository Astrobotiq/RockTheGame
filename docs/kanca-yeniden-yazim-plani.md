# Kancanın yeniden yazımı: çekirdekle aynı dili konuşan swing ve sapan

*2026-12-10. Celeste hareket yeniden yazımından sonra (CM1–CM20, [`hareket-yeniden-yazim-plani.md`](hareket-yeniden-yazim-plani.md)). Görevler: `TASKS.md` → KY0–KY16. Geliştirici sorusu: "Şu anki sınırlamaları ve zorunlu kuralları umursamasan swing ve slingshot'u nasıl yapardın?"*

İlişkili: [`kanca-ayar-plani.md`](kanca-ayar-plani.md) (KA, aynı gün). KA, eski kanca fiziğini yeni havaya **ayarla uydurur** (kanca uçuşu, hız artışı); bu plan kancayı **çekirdeğin kurallarıyla yeniden kurar**. İkisi birlikte yürümez: KY1'deki karar hangisinin devam edeceğini seçer. KY yolu seçilirse KA3–KA8 iptal olur, KA2'nin kanca uçuşu (G-K1) KY4'te kaldırılır.

## Neden

Çekirdek artık Celeste: tek yerçekimi (128.6), sabit yükseklikli zıplama (tepeye 0.33 sn), dijital koşu, zıplamayla kesilen dash teknikleri, ölçülebilir mesafeler. Kanca ise eski oyunun fiziğinde kaldı:

| | Çekirdek | Kanca bugün |
|---|---|---|
| Yerçekimi | 128.6 | tek kanca 32, çift kanca 25 |
| Ritim | tepeye 0.33 sn | 5 birimlik ipte bir salınım ~2.5 sn |
| Beceri | zamanlama (buffer, iptal, teknik) | stick'le pompalayarak hız biriktirmek |
| Çıkış tuşu | zıplama (yer, duvar, dash teknikleri) | tetiği bırakmak; zıplama kancada bir şey yapmaz |
| Mesafe | sabit, ölçülebilir (dash 5, zıplama 3.8) | sapanın yönü girişteki konuma bağlı, mesafesi tahmin edilemez |
| Yumuşaklık | yok | çift kancada yaylı, gevşek ip |

KA'nın kanca uçuşu bu farkı kapatmak için konmuş bir istisna. Fark kalkarsa istisnaya gerek kalmaz.

## Tasarım

### 1. Swing: dünyanın yerçekimi

- Sarkaç `CoreGravity` ile sallanır (`SingleSwingGravity` alanı kalkar). 5 birimlik ipte salınım ~1.24 sn.
- Sallanmada ve havada aynı yerçekimi olduğu için **bırakış tutarlıdır**: tepeye vardığın yükseklik, sallanırken çıkabileceğin yükseklikle aynı (h = v²/2g). Bugün sarkaç hafif, hava ağır olduğu için bırakış her zaman yayın vaat ettiğinden alçak.
- Hız sınırı istenen yüksekliğe göre seçilir: `MaxSwingSpeed` ≈ 34 → bırakış tepesi ~4.5 birim (bugün dik bırakış 3.8). Sınır yalnızca pompalamayı keser; yüksekten düşerek girilen hız korunur (fizik).
- Pompalama küçük bir düzeltme: ivmesi yerçekimiyle orantılı kalır (başlangıç `SwingForceMultiplier` 28 × 4 = 112), ama hız asıl girişten gelir.
- **Enerji korunmalı (KY0 bulgusu):** sarkaç bugün her adımda hızı ipe teğet izdüşürüyor; adım başına dönülen açı büyüdükçe (kısa ip, yüksek hız) hız kaybı artıyor: 1.5 birimlik ipte 40 hızda adım başına ~%9 (eski 32 yerçekimi ve 20 hızda ~%2.4). `SwingMath` açısal hız ya da alt adımlarla enerjiyi korumalı; EditMode testi: sürtünmesiz tam turda hız kaybı < %1.
- **Giriş hızı korunur**: kancaya girerken hızın teğet kısmı salınımın hızıdır (bugün de böyle; dash'le kancaya girmek hızlı salınım verir). Radyal kısım ip tarafından atılır.

### 2. Swing: çıkış zıplamayla

- Sallanırken **zıplamaya basmak** kancayı bırakır: hız = teğet hız, yukarı bileşen `max(yukarı, 0) + JumpSpeed`, zıplama tutması ve kısa zıplama normal zıplamadaki gibi, `JumpHBoost` stick yönüne. Zıplama buffer'ı burada da çalışır.
- **Tetiği bırakmak** düz bırakıştır: teğet hız, tutma yok.
- Havada normal hava kuralı (H2, K2–K3). Momentum ileri basılı tutarak korunur (Celeste gibi); **kanca uçuşu (G-K1) kalkar**.
- Böylece zıplama tuşu yerde, duvarda, dash'te ve kancada aynı işi yapar: "çık ve yüksel".

### 3. Yerden kanca: sıçrama (hop) kalkar

- Öneri: yerdeyken tutunmak ipi bağlar, oyuncu yerde kalır (ip gevşek). Yerden ayrıldığı an (zıplama, kenardan düşme) salınım başlar. Koşarak kenardan çıkan oyuncu koşu hızıyla salınıma girer.
- Yalnızca sağ tetik kuralı (GDD §5.1) aynı kalır.
- **Açık soru (KY5'te karar):** ip yerdeyken gevşek mi, yoksa oyuncu node'dan ip boyundan uzaklaşınca yerden mi çekilir? İkincisi "koşup kancayla fırlamak" verir ama yerde koşuyu kısıtlar.

### 4. Sapan: büyük dash

- İki kol aynı node'a takılınca gerilme başlar (`SlingshotAnticipationDuration`, ~0.1 sn). Fırlatış yönü oyuncudan node'un merkezine (2026-12-11: önce 8 yön, sonra serbest stick denendi; sol stick sol kolun nişanı olduğu için sapan yamuk gidiyordu, ikisi de kalktı). Stick boşsa yön bugünkü gibi girişteki konumdan node'a doğru.
- Fırlatış dash gibidir: yerçekimsiz, sabit hız ve sabit süre, yani **her seferinde aynı mesafe**. Başlangıç: hız 45, süre 0.25 sn (11.25 birim); biterken `SlingEndSpeed` (başlangıç 30, yukarı bileşen dash'teki gibi × `EndDashUpMult`) ile normal havaya geçer. Sayılar KY7'de simülasyonla, geliştiricinin istediği menzile göre seçilir.
- **Sapan tekniği:** fırlatış bitmeden zıplamaya basmak, super/hyper gibi zıplamayla keser: yatay hız korunur, yukarı `JumpSpeed`, tutmalı. Yön kuralları dash tekniklerinden (`DashState.IsSuperDirection` vb.) yeniden kullanılır.
- Hit-stop, kamera, titreşim ve "hak" kuralları (L1–L3) aynı kalır.
- Mesafe sabit olunca ulaşım yolları aracına (`ReachPathCapture`) sapan yolları eklenebilir.

### 5. Çift kanca → zincir

- Yaylı çift kanca (`DualSwingingState`) kalkar.
- Sallanırken **öbür tetik + öbür stick** başka bir node'u yakalar: eski kol bırakılır, dünya hızı korunur, yeni ip boyu o anki mesafedir. Node'dan node'a zincir.
- İki kol **aynı node'a** = sapan (hak varsa; yoksa hiçbir şey olmaz, L4 değişir).
- İki kol oyunun kimliği olarak kalır: kol sırayla atılır, sapan iki kolu ister.

### 6. Etkilenen her şey

| Alan | Etki |
|---|---|
| `SwingingState` | yerçekimi, zıplamayla bırakış, hop kalkar, zincir girişi |
| `SlingshotState` | yeniden yazılır (nişan, dash gibi fırlatış, teknik) |
| `DualSwingingState` | silinir; `AirEntry.DualRelease`, `PlayerController.ArmRopeLength` ve gevşek kol çizimi (`ArmVisual`) gider |
| `AirEntry` / `NormalState` | `GrappleFlight` ve `RunMath.GrappleFlightStep` gider (KA2 geri alınır); yeni `SwingJump` profili |
| Spiral | motor ivmeleri yerçekiminden büyük olmalı (`SpiralDriveMath.GuaranteesLoop`): 60 / 45 → ~180 / 150; `targetSpeed` yeniden; SP kuralları yeniden test |
| Hareketli node, çiçek | atalet ve bırakış aynı mantıkla; çiçeğin çift kanca durumu kalkar (`ReleaseByNode`) |
| Swing tutorial (oda 5) | zaman yavaşlatma ve tepe tespiti yeni ritme |
| Kavanoz tutorial'ı (oda 6) | sapan akışı yeni sapanla |
| Hayalet, kendine karşı yarış, animasyon | çift kanca durum kodu kalkar, sapan durumu değişir; `RaceProtocol.Version` 10 |
| Kurallar | Swing S1–S4, Slingshot L1–L5, Hareketli node, Spiral maddeleri v3 |
| Odalar | kancalı odaların node aralıkları ve sapan geçişleri |

## Kural listesi v3 taslağı (KY2, onay bekliyor)

`bozulmamali-davranislar.md`'ye onaydan sonra işlenir; testler (KY14) bu listeyi korur. **Kalır** = metin aynı, **değişir** = yeni metin, **yeni**, **kalkar**.

### Swing

| ID | Durum | Kural |
|---|---|---|
| S1, S2 | kalır | Hafif eğik yüzeye çarpınca inilir, dik yüzeyde kanca kopar. |
| S3, S4 | kalır | Sallanırken dash atılamaz, duvara tutunulamaz. *(açık soru 2)* |
| S5 | yeni | Sarkaç dünya yerçekimiyle (`CoreGravity`) sallanır. Bırakışın tepesi, salınımın o hızla çıkabileceği yükseklikle aynıdır (v²/2g, ±%5). |
| S6 | yeni | Sarkaç enerji korur: girdisiz, sürtünmesiz tam turda hız kaybı %1'in altındadır (ip boyundan ve hızdan bağımsız). |
| S7 | yeni | Kancaya girerken hızın ipe teğet bileşeni korunur, ip doğrultusundaki bileşen atılır. |
| S8 | yeni | Stick'le pompalamak hızı yalnızca `MaxSwingSpeed`'e kadar artırır; yerçekimiyle kazanılan hız kesilmez. |
| S9 | yeni | Sallanırken zıplamaya basmak (buffer dahil) kancayı bırakır: teğet hız, yukarı bileşen `max(yukarı, 0) + JumpSpeed`, stick yönüne `JumpHBoost`; tutma H1 gibi (kısa zıplama dahil). |
| S10 | yeni | Tetiği bırakmak zıplamasız bırakıştır: teğet hız, tutma yok. |
| S11 | yeni | Kancadan sonra havada normal hava kuralı geçer (K2–K3, H2); kancaya özel yatay ya da yerçekimi kuralı yoktur. (KA2'nin kanca uçuşu kalkar; G-K1 hiç eklenmez.) |
| S12 | yeni | Yerden kancada sıçrama yoktur. *(açık soru 1: a) ip yerde gevşek, oyuncu yerden ayrılınca salınım başlar; b) oyuncu ip boyundan uzaklaşınca ip yerden çeker)* |

### Zincir (çift kancanın yerine)

| ID | Durum | Kural |
|---|---|---|
| Z1 | yeni | Sallanırken öbür tetik + öbür stick başka bir node'u yakalarsa eski kol bırakılır, dünyaya göre hız korunur, yeni ip boyu o anki mesafedir. |
| Z2 | yeni | Zincirdeki her tutunuş dash hakkını yeniler (D2 gibi); slingshot hakkını yenilemez (L3). |
| Z3 | yeni | Çift kanca yoktur: iki kol aynı anda farklı node'larda tutulmaz. |

### Slingshot

| ID | Durum | Kural |
|---|---|---|
| L1, L2, L3 | kalır | Hak gerilme başında harcanır; yalnızca yere inmek, peri, kavanoz, launch pad, respawn (ve koşullu hyper) yeniler; kancaya tutunmak yenilemez. |
| L4 | değişir | Hak yoksa aynı node'a ikinci kol hiçbir şey yapmaz: ilk kol sallanmaya devam eder (eskiden çift kanca olurdu). |
| L5 | değişir | Fırlatışın mesafesi tuştan bağımsızdır; fırlatış sırasında zıplamaya basmak yalnızca L8'i verir. |
| L6 | yeni | Fırlatış yönü oyuncudan node'un merkezine; stick değiştirmez (2026-12-11). |
| L7 | yeni | Fırlatış yerçekimsiz, sabit hız ve sabit sürelidir: aynı yöne her fırlatış aynı mesafeyi alır (±0.1). Bitince `SlingEndSpeed` ile normal havaya geçer (yukarı bileşen × `EndDashUpMult`); bir yüzeye çarparsa fırlatış o an biter. |
| L8 | yeni | Fırlatış bitmeden zıplamak (buffer dahil): yatay hız korunur, yukarı `JumpSpeed`, tutmalı. *(açık soru 3: hak yeniler mi; öneri: yenilemez)* |

### Hareketli node

| ID | Durum | Kural |
|---|---|---|
| M1, M2, M3, M5, M7, M8, M9, M1e | kalır | |
| M4 | kalkar | (çift kanca yok) |
| M6 | değişir | Node'un ivmesi salınıma geçer: duran node kalkınca tek kancadaki oyuncu geride kalıp sallanır. |
| M10 | yeni | Zincirle hareketli node'a geçince dünyaya göre hız korunur (M7 zincirde de geçerli). |

### Spiral node

| ID | Durum | Kural |
|---|---|---|
| SP1–SP4, SP7, SP8 | kalır | (SP1'in tam turu yeni yerçekimiyle de: motor ivmeleri yerçekiminden büyük.) |
| SP5 | değişir | Spiralden bırakınca S9–S11 geçerli; SP8 ayrıca. |
| SP6 | değişir | Aynı spirale iki kol normal slingshot'tır; zincirle spirale geçilince motor çalışır. |
| SP9 | yeni | *(açık soru 4)* Spiralden zıplamayla bırakışta da SP8 itmesi verilir (koşulları sağlanırsa); öneri: evet. |

### Diğer maddelerdeki değişiklikler

- **D2:** "tek ya da çift kancaya tutunmak" → "kancaya tutunmak (zincirdeki her tutunuş dahil)".
- **H1:** zıplama tutmasının geçerli olduğu yerlere "kancadan zıplamayla bırakış (S9) ve sapan tekniği (L8)" eklenir.
- **H2:** değişmez; S11 bunun kanca için açık hali.
- **G8, G12, W3, J1–J5:** kalır.

**Değişiklik (2026-12-10, KY4 denemesinden sonra):** geliştirici zıplayarak bırakışı denedi, beğenmedi; kaldırıldı. S9 artık "sallanırken zıplama tuşu bir şey yapmaz", SP9 kalktı, H1'den çıkarıldı. Tetikle bırakış (S10), normal hava kuralı (S11) ve gevşek ip (S12) kaldı.

**Değişiklik (2026-12-10):** sapan tekniği (L8, fırlatışı zıplamayla kesmek) de çıkarıldı; zıplama tuşu kancada ve sapanda bir şey yapmaz. KY8 yalnızca hak kuralları ve kavanoz tutorial'ı.

### Açık sorular

**Cevaplar (geliştirici, 2026-12-10):** 1 → a (ip yerde gevşek, salınım yerden ayrılınca başlar; S12a); 2 → sallanırken dash yasak kalır (S3, KY6'da yeniden bakılabilir); 3 → sapan tekniği hak yenilemez (L8); 4 → spiralden zıplayarak çıkışta da SP8 itmesi verilir (SP9).


1. Yerden kanca: S12a (ip gevşek, zıplayınca salınım) mı, S12b (ip çeker) mi? Öneri: a, Celeste'teki "zıplayarak gir" diline uyuyor; b yerde koşuyu kısıtlar.
2. Sallanırken dash (S3) yasak kalsın mı? Açmak güçlü bir kombinasyon verir (kancadan dash ile kopma) ama kancanın kendi çıkışını (S9) gölgeleyebilir. Öneri: şimdilik yasak, KY6'da denenip karar.
3. Sapan tekniği (L8) dash/sapan hakkını yeniler mi? Öneri: hayır.
4. Spiralden zıplamayla bırakışta SP8 itmesi (SP9)? Öneri: evet.

## Riskler

- **His:** bugünkü yavaş, süzülen sallanma bilinçli bir tercih olabilir. KY0/KY1 bunu ucuza ölçer: yalnızca yerçekimi ve hız değerleri değişir, kod değişmez. Hızlı sallanma beğenilmezse plan durur, KA yolu devam eder.
- **Kapsam:** CM kadar büyük (yaklaşık 16 task). Odalar ayrıca elden geçer.
- **Kanca oyunun kalbi** (GDD §2): yeniden yazım kancayı zayıflatmamalı, çekirdekle birleştirip derinleştirmeli. Ölçü: KY16'da oyuncunun kurabildiği yeni zincirler (kanca → zıplama → dash tekniği; zincir → sapan; sapan tekniği → duvar).

## Görevler

| Id | İş | Tür | Bağlı |
|---|---|---|---|
| KY0 | Ön deneme değerleri: `SingleSwingGravity` 32 → 128.6, `MaxSwingSpeed` 32 → 34, `SwingForceMultiplier` 28 → 112, spiral ivmeleri 60 / 45 → 180 / 150 (sanity testi); swing ve spiral PlayMode testleri; `feel-notlari.md` | #code | — |
| KY1 | Gamepad: hızlı sallanma beğenildi mi? Karar: KY yolu mu, KA yolu mu; yerden kanca açık sorusu için ilk izlenim | #test | KY0 |
| KY2 | Kural listesi v3 taslağı (S, L, M, SP maddeleri; zıplamayla bırakış, sapan nişanı ve tekniği, zincir), onaya | #code | KY1 |
| KY3 | Swing çekirdeği: `CoreGravity` tek kaynak, saf `SwingMath` (sarkaç adımı, giriş hızı, EditMode testli) | #code | KY2 |
| KY4 | Zıplamayla bırakış (`AirEntry.SwingJump`, buffer), tetikle düz bırakış; `GrappleFlight` / `GrappleFlightStep` / `GrappleFlightReduce` kaldırılır | #code | KY3 |
| KY5 | Yerden kanca: hop kalkar, açık sorunun kararı | #code | KY3 |
| KY6 | KY3–KY5 gamepad testi | #test | KY5 |
| KY7 | Sapan = büyük dash: nişan (`Snap8`), sabit hız/süre, çıkış hızı; saf `SlingMath` (EditMode); menzil simülasyonu | #code | KY2 |
| KY8 | Sapan tekniği (zıplamayla kesme), hak kuralları, kavanoz tutorial'ı testleri | #code | KY7 |
| KY9 | KY7–KY8 gamepad testi | #test | KY8 |
| KY10 | Zincir: `DualSwingingState` silinir, ikinci tetik node değiştirir; çiçek ve hareketli node uyarlaması | #code | KY4 |
| KY11 | Hayalet, kendine karşı yarış, animasyon, kol görseli (gevşek ip kalkar), `RaceProtocol.Version` 10 | #code | KY10 |
| KY12 | Zincir gamepad testi | #test | KY10 |
| KY13 | Spiral motoru ve swing tutorial'ı (oda 5) yeni ritme | #code | KY4 |
| KY14 | Kanca PlayMode testleri v3 (Swing, Slingshot, MovingNode, Flower, Spiral) | #code | KY2, KY13 |
| KY15 | Belgeler (`grapple.md`, `movement-core.md`, GDD §5), ölü alanlar (`SwingCollisionRadius`, `SwingInitialBoost`, `SwingGravity`, çift kanca alanları), tam PlayMode | #code | KY14 |
| KY16 | Kancalı odaları oynayıp node aralığı ve sapan geçişi listesi; yeni zincir sayımı | #test | KY15 |

## Hangi kural hangi testte korunuyor (KY14, 2026-12-10)

PlayMode sınıfları `Assets/Tests/PlayMode/`, EditMode `Assets/Tests/EditMode/`. Kural kalktıysa testi de yok.

| Kural | Test |
|---|---|
| S1, S2 | `SwingRulesTests.S1_HittingGentleSlope_Lands`, `S2_HittingSteepSlope_BreaksTheHook`, `S2_HittingWall_BreaksTheHook` |
| S3, S4 | `SwingRulesTests.S3_Swinging_CannotDash`, `S4_Swinging_CannotGrabWall` |
| S5 | `SwingRulesTests.S5_ReleaseWhileRising_ApexMatchesEnergy` (PlayMode, KY14'te eklendi); `SwingMathTests.S5_RisesToVSquaredOver2g` |
| S6 | `SwingMathTests.S6_FullLoop_LosesLessThanOnePercent` |
| S7 | `SwingMathTests.S7_EntryKeepsTangentialComponent_DropsRadial` |
| S8 | `SwingMathTests.S8_PumpStopsAtMax_GravitySpeedIsNotCut` |
| S9 | `SwingRulesTests.S9_JumpWhileSwinging_DoesNothing` |
| S10 | `SwingRulesTests.S10_TriggerRelease_IsPlainRelease` |
| S11 | `AirEntryRulesTests.H2_SwingRelease_SingleRule`, `SpiralNodeRulesTests.SP5_Release_KeepsH2Gravity` |
| S12 | `SwingRulesTests.S12_GroundGrapple_NoHop_PlayerRunsFreely`, `S12_LeavingGround_StartsSwing`, `S12_JumpUnderNode_RopeStaysSlack`, `S12_ReleasingTriggerOnGround_DropsRope` |
| Z1 | `SwingRulesTests.Z1_SecondTriggerOnAnotherNode_SwitchesArm_KeepsWorldVelocity_RopeIsCurrentDistance`, `Z1_ChainWorksFromGroundTether_NoTwoAnchors` |
| Z2 | `DashRulesTests.D2_Z2_ChainGrab_RefillsDash`, `SlingshotRulesTests.L3_Z2_GrabbingAHook_DoesNotRefillSlingshot` |
| Z3 | `SwingRulesTests.Z3_ChainNeverHoldsTwoDifferentNodes_AndHeldTriggerDoesNotPingPong` |
| L1 | `SlingshotRulesTests.L1_Charge_IsSpentWhenPullStarts_AndNotReturnedOnCancel` |
| L2 | `SlingshotRulesTests.L2_Landing_RefillsSlingshot`, `L2_RefillCollectible_RefillsSlingshot`, `L2_LaunchPad_RefillsSlingshot`, `L2_Respawn_RefillsSlingshot`; kavanoz: `FairyJarRulesTests` |
| L3 | `SlingshotRulesTests.L3_Z2_GrabbingAHook_DoesNotRefillSlingshot` |
| L4 | `SlingshotRulesTests.L4_WithoutCharge_SecondHookOnSameNode_DoesNothing` |
| L5 | `SlingshotRulesTests.L5_LaunchHeight_DoesNotDependOnJumpButton`, `L5_JumpDuringLaunch_DoesNothing` |
| L6 | `SlingshotRulesTests.L6_StickPicksDirection_L7_FixedDistance`, `L6_NeutralStick_GoesTowardNode`; `SlingMathTests.L6_*` |
| L7 | `SlingshotRulesTests.L6_StickPicksDirection_L7_FixedDistance`, `L7_HittingWall_EndsLaunch`; `SlingMathTests.L7_*` |
| L8 | kalktı (test yok) |
| M1, M1b–M1e | `MovingNodeRulesTests.M1_*`, `M1b_*`, `M1c_*`, `M1d_*`, `M1e_*` |
| M2 | `MovingNodeRulesTests.M2_SwingingPlayerIsCarried`, `M2b_CarriedIntoWall_BreaksTheHook` |
| M3 | `MovingNodeRulesTests.M3_ReleaseFromMovingNode_InheritsNodeVelocity` |
| M4 | kalktı |
| M5 | `MovingNodeRulesTests.M5_SlingshotFromMovingNode_InheritsNodeVelocity` |
| M6 | `MovingNodeRulesTests.M6_NodeStartingToMove_PlayerLagsBehind` |
| M7 | `MovingNodeRulesTests.M7_GrabbingMovingNode_KeepsWorldVelocity` |
| M8 | `MovingNodeRulesTests.M8_PlatformNode_AnchorDeltaIsSteady` |
| M9 | `MovingNodeRulesTests.M9_CarriedNodeVelocity_FadesOverDecayTime` |
| M10 | `MovingNodeRulesTests.M10_ChainFromMovingNode_KeepsWorldVelocity`, `M10b_ChainOntoMovingNode_DoesNotTakeNodeVelocityInstantly` |
| SP5 | `SpiralNodeRulesTests.SP5_Release_KeepsH2Gravity`, `SP8a`–`SP8d` |
| SP6 | `SpiralNodeRulesTests.SP6_ChainAwayFromSpiral_MotorOff`, `SP6c_ChainOntoSpiral_MotorRuns`, `SP6b_SameSpiralBothArms_IsNormalSlingshot` |
| SP9 | kalktı |
| D2 | `DashRulesTests.D2_GrabbingWithOneHook_RefillsDash`, `D2_Z2_ChainGrab_RefillsDash` (+ yere iniş, launch pad, respawn) |
| H1 | `AirEntryRulesTests.H1_GroundJump_TapAndHold_SameHeight_AndSingleRule`, `H1_RoomTransitionUp_FullJumpWithoutButton`, `H1_ShortHopEnabled_ReleasedIsLower` |
| H2 | `AirEntryRulesTests.H2_SwingRelease_SingleRule`, `H2_LaunchPad_SingleRule`, `H2_BoostSurfaceJump_SameRule_WithHold`, `H2_DashEnd_SingleRule` |

Kural dışı ama kancaya bağlı: oda 5 tutorial'ı `SwingTutorialTests` (PlayMode) ve `SwingTutorialFlowTests` (EditMode); spiral motor sanity `PlayerStatsSanityTests.SpiralMotor_GuaranteesLoop`, `SpiralDriveMathTests.GuaranteesLoop`.
