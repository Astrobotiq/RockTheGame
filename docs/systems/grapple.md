# Kanca ailesi: swing, çift kanca, slingshot, dönen node, spiral node

*GDD §2 (sütun 2), §5.1, §5.2 "Kanca ailesi". Son kod doğrulaması: 2026-12-27 (KM9: kamera tek yol, `SlingCameraTarget` satırı; yalnız o satır). Önceki: KM1 (sapanda kamera hedefe atlamıyor). Önceki: 2026-12-25 (node efektleri: su halkası, spiralde yürüyen şişkinlik, tam tur vuruşu; `../dunya-efekt-plani.md`; EditMode, PlayMode ve gamepad yok); önceki: 2026-12-24 (UE1–UE4: uçan eller, boştaki kol kalktı; yalnız görünüm, `../ucan-eller-plani.md`; tam PlayMode, gamepad yok); önceki: 2026-12-19 (SS1–SS4: "swing stick" ayarı, geliştirici gamepad ile denedi ve onayladı; ME5: mod ekranı atıfları); 2026-12-17 (sapan hızı 70/45: `SlingDashSpeed`, `SlingEndSpeed`, L6/L7 mesafe toleransı %5; gamepad yok); 2026-12-13 (S12: yerden ayrılınca ip boyu kilitli, salınım o boyla başlar; kenardan yürüyerek düşüp node boşluk tarafındaysa ip 1 birim kısalır; iki nişan modunda ortak; tam PlayMode, gamepad yok); 2026-12-12 (ON1–ON9: assisted mod, hedef işareti, kol ipucu; gamepad yok), 2026-12-11 (KV8: dönen node olayları kolda; KV5–KV6: tutunan kolda halftone yük ve süpürme izi; çift kanca geri geldi, zincir kalktı; SV1–SV2: sallanma vitesi), 2026-12-10 (KY15: belge baştan sona kanca yeniden yazımına göre güncellendi, çift kanca bölümü yerini zincire verdi, ölü alanlar silindi, tam PlayMode; KY10: zincir, `CastArm`, `DualSwingingState` silindi; KY7: sapan = büyük dash, 8 yön nişan, sabit mesafe; KY5: yerden kanca gevşek ip, sıçrama yok; KY4: kanca uçuşu kalktı, zıplayarak bırakış denenip kaldırıldı; KY3: tek kanca dünya yerçekiminde, `SwingMath`; saat dalgası güvenli yarıçap ve dipte 2 tikte bir; 2026-12-08: inen saat ve asite batış; halkada `clipToRoom`; 2026-12-07: kol poz girdisi, tutunan kolda sarkma, sürüklenme yayı, gevşek kol, kamçı dalgası ve yumru; spiral çizgi rengi; 2026-12-06: eldiven sprite'ları ve avuç içi/dışı; 2026-12-05: saat node'u: kadran halkası ve menzil dalgası; 2026-11-29: halka birleşmesi; halka oda kırpması; çiçekte dash rüzgârı; 2026-11-25: ters yerçekimi; 2026-11-22: çiçek hareketi, tepkisi ve poleni; kollar 2026-11-20).*

## Tasarım niyeti

Oyunun kalbi. İki bağımsız kol var, her biri bir node'a tutunabiliyor, iki kol farklı node'ları birlikte tutabilir (yaylı çift kanca). Tek kol dünya yerçekimiyle sarkaç; sallanırken öbür kolla başka bir node'u yakalamak **çift kanca** açar; aynı node'a ikinci kol geri gerilip yönlü bir büyük dash'e (sapan) fırlatır. Yerde kanca gevşek bir iptir. Kancadan yalnızca tetiği bırakarak çıkılır; kanca kendi ritmini değil çekirdek hareketin (Celeste tarzı, [`movement-core.md`](movement-core.md)) yerçekimini ve havaya giriş kuralını kullanır. Yeni bir mekanik ya da oda fikri kancayla konuşmuyorsa gözden geçirilir (GDD §2).

**Ters yerçekimi:** sarkaç ve gevşek ip `GravitySign` ile aynalanır, sarkaç node'un üstünde salınır. Spiral ve slingshot ters yerçekiminde ayrıca test edilmedi. Ayrıntı: [`gravity.md`](gravity.md).

## Kontroller

| Girdi | Ne yapar |
|---|---|
| Sol tetik (basılı tut) | Sol kol, **sol stick** yönündeki node'a tutunur. Bırakınca kopar. |
| Sağ tetik (basılı tut) | Sağ kol, **sağ stick** yönündeki node'a tutunur. Bırakınca kopar. |
| Tutunan kolun stick'i, X ekseni | Sarkacı pompalar (sol kolla sallanırken sol stick, sağ kolla sallanırken sağ stick; `left stick` ayarında hep sol) |
| Sallanırken öbür kolun tetiği + stick'i | Başka bir node'u yakalarsa çift kanca; aynı node'u yakalarsa ve hak varsa sapan; hak yoksa çift kanca (L4) |
| Zıplama tuşu | Sallanırken ve sapan fırlatışında hiçbir şey yapmaz (S9, L5) |

Kanca bir tetikleyici değil, **basılı tutulan** bir eylem: tetik eşiği `InputHandler.triggerThreshold` = 0.1. Normal modda stick boştayken tetiğe basmak hiçbir şey yapmaz (`NodeDetector` yön ister). GDD §5.1'deki kontrol tablosunda sağ stick'in bu rolü yazmıyor.

Yukarıdaki tablo **normal** moddur. **Assisted** modda stick gerekmez: aşağıya bak. Tablodaki salınım stick'leri **swing stick: each arm** (varsayılan) içindir.

## Swing stick ayarı (sol stick'le sallanma)

*Plan: [`../sallanma-stick-secenegi-plani.md`](../sallanma-stick-secenegi-plani.md). Nişan modundan bağımsız.*

- **Ayar:** `GameplaySettingsSO.SwingStickMode` `EachArm` / `LeftStick`, `PlayerPrefs` `Gameplay_SwingStickMode`; tanınmayan kayıt `EachArm`. Ekranda `each arm` / `left stick`. Şimdilik yalnızca mod seçim ekranındaki `swing` sorusundan değişir (options ekranı yok, ON8). Her adımda okunur; herkes kendi ayarını kullanır, yarış kaydına yazılmaz.

| Durum | `each arm` | `left stick` |
|---|---|---|
| Tek kanca, sol kol | Sol stick | Sol stick |
| Tek kanca, sağ kol | Sağ stick | Sol stick |
| Spiral node | Tutunan kolun stick'i | Sol stick |
| Çift kanca | İki stick X'inin ortalaması | Yalnız sol stick X, tam güç |

- **Boştaki kolun nişanı** (`left stick`, tek kancayla sallanırken, normal nişan): sağ stick ölü bölge (`DashDirection.DeadZone`) dışındaysa boştaki kol onunla nişan alır; içindeyse kol kendi stick'ini kullanır. Sağ stick node'da + RT, ardından LT → aynı node'a sapan; sağ stick başka node'da → çift kanca. Assisted nişan ve sallanma dışı (yer, hava) değişmez.
- **Kod:** saf `Player/SwingInput.cs` (`PumpStick`, `DualX`, `FreeArmAim`); nişan için tek karar noktası `PlayerController.AimStick(arm)` (atış, boştaki kolun duruşu, `TargetVisualizer`).
- **Testler:** EditMode `SwingInputTests`, `GameplaySettingsTests`; PlayMode `SwingStickRulesTests`, `ModeSelectScreenTests`. Geliştirici 2026-12-19'da gamepad ile denedi ve onayladı (SS6). Mod ekranı: [`ui-motion.md`](ui-motion.md), [`../mod-ekrani-kumanda-plani.md`](../mod-ekrani-kumanda-plani.md); ekranı hiç onaylamamış oyuncuda `assisted` + `left stick` seçili gelir, ayarın varsayılanı yine `Classic` + `EachArm`.

## Assisted mod (stick'siz nişan)

*Plan: [`../otomatik-nisan-plani.md`](../otomatik-nisan-plani.md). Varsayılan normal moddur; normal modda atış yolu değişmedi.*

| Durum | LT | RT |
|---|---|---|
| Havada, iki kol boş | Sol kol hedef node'a | Sağ kol hedef node'a |
| Yerde | Bir şey yapmaz | Gevşek ip hedef node'a (S12) |
| Bir kolla sallanırken öbür tetik | Başka node menzildeyse ona (çift kanca), yoksa tutulan node'a (sapan; hak yoksa çift kanca, L4) | aynı |

- **Ayar:** `GameplaySettingsSO` (`Resources/Settings/GameplaySettings`), `NodeAimMode` `Classic` / `Auto`, `PlayerPrefs` `Gameplay_NodeAimMode`. Şimdilik yalnızca oyuna girerken mod seçim ekranından değişir (options ekranı yok, ON8).
- **Hedef:** menzil ve görüş kuralı normal modla aynı (`NodeDetector.TryFindAutoNode`), koni yok. Seçim saf `AutoNodeTargeting`: en yakın node; gidiş yönündeki node'un uzaklığı `AutoAimVelocityBias` (0.25) oranında kısa sayılır; seçili hedef ancak yeni adayın puanı onunkinin `AutoAimSwitchRatio` (0.8) katının altındaysa değişir. Bir kol bağlıyken onun node'u atlanır, başka aday yoksa ona düşülür.
- **Tek karar noktası:** `PlayerController.AutoTarget` / `AutoTargetNode` fizik adımında ve anchor değişince hesaplanır; işaret, kol ipucu ve atış aynı değeri okur. Atışlar `TryCastGrapple(arm, stick)` üstünden geçer.
- **Sağ stick geçersiz kılma:** sağ stick ölü bölge (`DashDirection.DeadZone`) dışındaysa **sağ kol** normal moddaki gibi stick yönüne nişan alır; o yönde node yoksa tutunmaz. Sol kol hep otomatik.
- **Hedef işareti** (`Player/Visual/AssistedAimMarker`, Player prefab'ında; ayar `Player/SO/AimMarkerSettings`): dönen kobalt kesikli halka (`Shader/AimMarkerRing.shader`) ve LT / RT etiketleri, VFX katmanı. Boşta büyük halka; bir kol bağlanınca o sıkışıp kaybolur, öbür kolun hedefinde küçüğü açılır. Atamayacak tetik soluk (bağlı kol, yerde LT, eğik sağ stickte RT); sapan adayında ikisi de sarı. Hedef değişince halka yayla kayar, boşta nefes alır. `TargetVisualizer` assisted modda sol nişangâhı gizler, sağınkini yalnızca eğik sağ stickte gösterir.
- **Kol ipucu:** boştaki el hedefe `ArmVisualSettingsSO.AutoAimHintAmount` (0.3) oranında çekilir (yerde sol kol, duvarda iki kol da hariç). Yalnızca çizim; hayalette yok.
- **Titreşim:** hedef yeni bir node'a geçince `PlayerVibrationSettingsSO.AutoAimLock` (0.04 sn, düşük motor 0.25).
- **Testler:** EditMode `AutoNodeTargetingTests`, `GameplaySettingsTests`, `AimMarkerRulesTests`; PlayMode `AssistedAimRulesTests`. His, okunurluk ve titreşim gamepad ile denenmedi (ON11).

## Hedef seçimi (`NodeDetector`)

- Oyuncunun etrafında `detectionRadius` yarıçapında node katmanındaki collider'lar taranır. Sahnedeki değer **10**, koddaki varsayılan 15.
- Stick yönüyle node yönü arasındaki nokta çarpımı `minimumDotProduct` (0.5) ve üstündeyse aday olur. Bu, stick'in iki yanında ±60°'lik bir koni demek.
- Adaylardan **en yakını değil, stick'le en iyi hizalanan** seçilir. Oyuncu ile node arasında engel (`obstacleLayerMask`) varsa aday elenir.
- **Normal node prefab'ı:** `Assets/Prefab/New/Node/Node-Normal.prefab` (Grapple katmanı, `SpriteRenderer` + `CircleCollider2D`, çocuk `Circle-BG` halka prefab'ı). `RoomNew.prefab`'ın iki node'u ve varyantların kendi eklediği `Circle (n)` node'ları bu prefab'ın örnekleri (2026-12-09); prefab'daki değişiklik hepsine yansır. Saat node'ları ve `Room/Test/` odalarındaki node'lar ayrı.
- Tutunma anlıktır: mermi ya da uçuş süresi yok. Kol ve el çizimi (`ArmVisual`, omuzlar gövdede ±0,3) yalnızca görsel; ip çizimi yok. `TargetVisualizer` her iki stick için o an seçilecek node'u nişangâhla gösterir.
- **Uçan eller** (`../ucan-eller-plani.md`, sayılar başlangıç değeri, `ArmVisualSettingsSO`): boşta kol yoktur, eller gövdenin iki yanında süzülür ve gövdenin arkasında çizilir. Durmada düz el, parmak aşağı, hafif salınım (`IdleHandPos` 0,88 / −0,08); koşuda yumruk, gidilen yola bağlı dairesel hareket (`RunCycleDistance` 8,6 birimde bir tur, |yatay hız| > 0,5); yükselmede düz el aşağı (0,88 / −0,29); düşmede açık avuç yukarı (0,92 / 0,38). Dikey değerler ters yerçekiminde aynalanır. El yaydan (260 / 20) önce gövdenin yer değişiminin %86'sı kadar taşınır (`FollowShare`; nişanda ve duvarda tamamı).
- **Kolun görünmesi:** ince kol (omuz 0,11, el 0,13) nişanda (işaret eli nişan yönünde), duvarda ve animasyon pozunda görünür, el gövdenin önüne geçer. Tırmanmada eller duvarda sırayla tutunur (`WallHandX` 0,56, −0,21 ile 1,21 arası), kaymada düz el `WallSlideHandY` 0,5'te. Kancada bugünkü kalın turuncu kol (0,20 / 0,34, koyu dış çizgili) ve büyük yumruk: el node'a 0,1 sn'de uzanır, genişlik 0,08 sn'de açılır, bırakınca 0,16 sn'de kapanır (`GripInSeconds`, `GripOutSeconds`); 0,04'ün altındaki çizgi kapalıdır. Uzaktan bırakınca ya da ışınlanınca el omuza oturur, büyük yumruk ve kol hemen kalkar.
- **El sprite'ları:** `Assets/Sprites/Arm/El_*.png` (küçük eller 17 px boyunda, 48 PPU, pivot orta; `El_Yumruk_Buyuk` pivot bilekte), kaynak ve üreten betik `../ui-research/kollar/el-sprite/`. Başparmak gövdeye bakar (`flipY`: kola ve elin yukarı ya da aşağı bakmasına bağlı, yatay civarında ±0,2 önceki hâl kalır, `ArmShapeMath.ShowPalm`); koşuda ve yerde yatan elde başparmak yukarıda, duvarda aynalama duvar yönünden gelir. Eski `Glove_*` sprite'ları yalnız mod seçim ekranında.
- **Hayalet** aynı kolu çizer (`GhostArms`, mesaj ve kayıt biçimi aynı): rakibin nişan yönü gelmediği için hayalette ince nişan kolu yoktur.
- **Tutunan kolun şekli** (yalnızca çizim, fizik aynı; `../kol-gorseli-plani.md`, sayılar başlangıç tahmini, `ArmVisualSettingsSO`). `ArmVisual` hesabını oyuncudan değil `ArmPose`'dan okur (`ReadPose` tek okuma yeri; hayalet de aynı yapıyı dolduracak, HG3). Serbest kol Bezier'dir; tutunan kol düz çizgi + dik kayma (`sin(πs)`, iki uçta sıfır), uzanma sırasında birinden ötekine geçer. El hep anchor'dadır; el kolun son parçasına bakar.
  - **Gerilim sarkması** (tek kanca): yük `v⊥²/L + g·cos` (g = `CoreGravity`, KY3'ten beri), `g × TensionReference` (2.5) ile 1 olur. Gevşekken kol yerçekimine doğru sarkar (`SagPerLength` 0.13 × boy, tavan `SagMax` 0.95), az sönümlü yayla (180 / 9) gerilip seker. Dik ipte sarkma yok; ters yerçekiminde aynalı.
  - **Sürüklenme yayı:** kolun ortası hızın gerisinde kalır (`BowPerSpeed` 0.05, tavan `BowMax` 0.6, 4 birimden uzun kolda küçülür; yay 120 / 9).
  - Çift kancada gevşek kol ip boyundaki boşluk kadar sarkar, gerilince bir dalga geçer (`ArmHold.Dual`).
  - Sapan ve diğer durumlarda sarkma yok.
  - **Kamçı dalgası:** tutunmada (0.38) omuzdan ele, bırakmada (0.3) elden omuza, bu iki dalga; kol başına en fazla 3 dalga, ömür 0.35 sn. **Yutkunma şişkinliği:** tutunmada ve bırakmada kolun içinden geçen yumru (+0.24 genişlik), dış çizgi de aynı eğriyi alır.
  - **Dönen node olayları** (yalnız oyuncu kolu): `ArmVisual` tutulan node'un olaylarına abone olur, bırakınca ayrılır. Ters dönen spiral çevrilince (`SpiralNode.Reversed`) omuzdan ele kamçı (`ReverseWhipAmplitude` 0.8, yumru yok); tam tur node tetiklenince (`FullRotationNode.Triggered`) elden omuza yumru (`RotationRewardBulge` 0.5, kamçı yok).
  - **Halftone yük** (yalnız oyuncu kolu, `Shader/ArmHalftone.shader`, `M_ArmHalftone`): ana çizgiye dünya uzayına kilitli, 45° döndürülmüş nokta ızgarası (`DotSpacing` 0.28, `DotMaxRadius` 0.11 birim, renk `DotColor` #C8401A). Yarıçap `clamp01(yük × 1.5 − omza uzaklık × 1.1 + 0.15)`: yük arttıkça noktalar elin dibinden omza tırmanır. Yük yukarıdaki gerilim (tek ve çift kanca), sapan ve diğer tutunmalarda 1, boştaki kolda 0 (nokta yok); uzanırken 0'dan yükselir. Dış çizgi değişmez. Nokta fonksiyonu platform izleriyle ortak (`RisoCircle.cginc`).
  - **Süpürme izi** (yalnız oyuncu kolu, `Player/Visual/ArmSmear.cs`): anchor'dan omzun son `SmearDuration` (0.16 sn) konumlarına soluk turuncu üçgen yelpaze; yaşla solar. Anchor çevresindeki açısal hız `SmearMinAngularSpeed` (0.9 rad/sn) üstünde açılır, `SmearFullAngularSpeed`'de (2.1) tepe alfaya (`SmearAlpha` 0.32) ulaşır. İki kol çizgisinin altında çizilir, kontur biti taşımaz. Bırakınca, yeni tutunmada, oyuncu kapanınca (ölüm) ve oda geçişinde temizlenir.
- Anchor, node'un `transform.position`'ıdır. Kol node'un `Transform`'unu da tutar (`PlayerController.AttachAnchor`) ve anchor her fizik adımında node'un konumunu izler. Bkz. "Hareketli node".

## Durumlar

### Yerden kanca: gevşek ip (S12, KY5)

Yerdeyken **yalnızca sağ tetik** çalışır (`NormalState.CheckGroundGrappleInput`), sol tetik dalı yok. **Sıçrama yok (2026-12-10, KY5):** tutununca kol node'a bağlanır ama oyuncu `NormalState`'te, yerde kalır ve serbestçe koşar; ip gevşektir, boyu her fizik adımında o anki mesafedir (`NormalState.UpdateTether`). Oyuncu yerden ayrılınca (zıplama, kenardan düşme) ip boyu yerdeki son mesafede kilitlenir (sensör yerden kesildiği andan sonra artmaz); mesafe boya ulaşıp oyuncu node'dan uzaklaşırken ip gerilir ve `SwingingState` **kilitli boyla** başlar, gerildiği adımdaki aşım ilk yay adımında geri alınır (2026-12-13; node'a doğru zıplayan oyuncu gevşek ipte yükselir). Kural iki nişan modunda aynıdır; assisted yalnızca hedefi seçer. **Kenardan yürüyerek düşme (2026-12-13):** node yürüme yönündeyse (boşluk tarafında) salınım başlarken ip `TetherReelTime` (0.25 sn) içinde `TetherReelLength` (1 birim) kısalır (`SwingingState.ReelRope`; boy 1 birimin altına inmez). Kilitli boyda yay kenarın köşesinden geçtiği için geri sallanış oyuncuyu indiği kenara çarptırıp kancayı koparıyordu. Zıplayarak (coyote zıplaması dahil) ayrılınca ve node arkadayken kısalmaz. Tetik bırakılınca ip kopar; zıplayıp yere geri inmek ipi koparmaz; dash, tırmanma gibi başka bir duruma geçmek koparır. Düz zeminde node'un altından atılan ipin salınımı zemine değer ve oyuncu iner (S1); asıl kullanım kenardan ya da koşarak salınıma girmek. Eski `SwingHop*` değerleri kalktı.

Bu asimetri bilinçli bir tercih (GDD §5.1).

### Tek kanca (`SwingingState`)

- İp boyu tutunma anında sabitlenir. **Dünya yerçekimiyle (`CoreGravity`, 128.6) sallanır** (S5; KY3, 2026-12-10, `SingleSwingGravity` alanı kalktı). Sarkaç saf `SwingMath`'tir: açı doğrudan yay üzerinde döner, adım büyükse alt adımlara bölünür, enerji korunur (S6; eski teğete-ilerle-ve-izdüşür yöntemi kısa ipte adım başına ~%9 hız kaybettiriyordu). Kancaya girerken hızın teğet bileşeni korunur (S7). Yerçekimi ayrı bir kanca değeri değildir: sallanırken ve havada aynıdır (H2).
- Her fizik adımında hız ipe teğet olacak şekilde izdüşürülür, oyuncu tekrar ip boyuna oturtulur.
- Pompalama `SwingForceMultiplier` ile teğet hıza eklenir; `MaxSwingSpeed × ActiveSpeedMultiplier`'a kadar (sınıra kadar götürür), yerçekimiyle kazanılan hız kesilmez, ters pompa her zaman yavaşlatır (`SwingMath.Pump`, S8).
- Girişte dash hakkı ve taç rengi yenilenir.
- **Çarpışma:** Oyuncunun kendi kutusuyla (1x1) BoxCast. Çarpılan yüzey yataydan en fazla `MaxWallAngle` (45°) eğikse karakter yere iner (`NormalState`, yerde). Daha dikse kanca kopar ve karakter havaya geçer.
- Swing sırasında dash ve duvara tutunma yok.
- **Bırakma (S9–S11, KY4, 2026-12-10):** kancadan yalnızca **tetiği bırakarak** çıkılır (`AirEntry.SwingRelease`, S10); sallanırken zıplama tuşu bir şey yapmaz (S9; zıplayarak bırakış aynı gün denendi, beğenilmedi, kaldırıldı). Sonrasında normal hava kuralı (K2–K3, H2); KA2'nin kanca uçuşu (`GrappleFlightReduce`) kalktı.

### Çift kanca (`DualSwingingState`) ve `CastArm`

*KY10'da (2026-12-10) zincirle değiştirildi, 2026-12-11'de geliştirici kararıyla eski haliyle geri geldi.*

- **`PlayerController.CastArm`** yerde dışındaki tüm kol atışlarının tek karar noktası: `Miss`, `Single`, `Dual`, `Sling`.
- **Giriş:** sallanırken ya da havada ikinci kol başka bir node'u yakalarsa (hak yoksa aynı node'da da, L4). İp boyları o anki mesafeler; havadaki gevşek ipten de girilir.
- **Fizik:** kendi yerçekimi `SwingGravity` (25; tek kanca `CoreGravity` 128.6 ile sallanır, sallanma vitesi çift kancayı etkilemez), iki ip yalnızca gerilince çeken yay (`DualSpringStiffness` 40, `DualSpringDamping` 5.5), pompa iki stick X'inin ortalaması (`left stick` ayarında yalnız sol) × `DualSwingForceMultiplier` (20). Çarpışma `DualSwingCollisionRadius` (0.4) daire; eğimde test edilmedi.
- **Çıkış:** tek tetik bırakılınca öbür kolla `SwingingState`; ikisi birden bırakılınca `AirEntry.SwingRelease` (tek kancayla aynı hava kuralı, ortalama node hızı taşınır).
- **Haklar:** girişte dash yenilenir; slingshot yenilenmez (L3).

### Slingshot (`SlingshotState`)

- **Koşul:** iki anchor arası mesafe `< NodeCoincidenceThreshold` (0.5) **ve** `CanSlingshot` (`CastArm` → `Sling`). Hak yoksa aynı node'a ikinci kol hiçbir şey yapmaz, ilk kol sallanmaya devam eder (L4).
- Pratikte: aynı node'a önce bir tetikle, sonra diğer tetikle ve **diğer stick'le** nişan almak gerekir.
- **Girişte hak harcanır** (`UseSlingshot`, kollar "tükendi" rengine döner). Gerilme sırasında tetikler bırakılsa bile hak gider.
- **Gerilme (anticipation):** `SlingshotAnticipationDuration` boyunca node'un tersine `SlingshotAnticipationSpeed` hızla geri çekilir. **Fırlatış yönü oyuncudan node'un merkezine** (L6, 2026-12-11): `SlingMath.Direction(midpoint − konum)`, gerilme bittiği adımda; geri çekilme aynı çizgide olduğu için girişteki çizgiyle aynı, hareketli node'da node'un o anki merkezine. Stick yönü değiştirmez: önce 8 yön, sonra serbest stick denendi; sol stick sol kolun nişanı da olduğu için sapan yamuk gidiyordu. Gerilmede iki tetiği bırakmak vazgeçmektir.
- **Fırlatma = büyük dash (L7, KY7):** kollar node'u bırakır (node'un o anki hızı saklanır), kameraya varış ve yön bildirimi (`SlingCameraTarget` / `SlingCameraDirection`, gerilmeden beri dolu; kamera oraya atlamaz, kayar; [`camera.md`](camera.md)), ses, `NotifyImpact` → hit-stop + sarsıntı + titreşim. Sonra yerçekimsiz, sabit hız `SlingDashSpeed` (70) ve sabit süre `SlingDashDuration` (0.3 sn, 18 fizik adımı): her fırlatış aynı yolu alır (21 birim; 55 iken 16.5). Süre hit-stop'tan sonra sayılır. Tetikler ve zıplama tuşu fırlatışı etkilemez (L5). Gerçekleşen hız fırlatış yönünde komutun yarısının altına inerse (yüzeye çarpma) fırlatış o an biter (`SlingMath.IsBlocked`). Node'a varınca durmaz, içinden geçer.
- **Çıkış:** fırlatış bitince `SlingMath.EndVelocity`: yön × `SlingEndSpeed` (45), yerçekimine karşı bileşen × `EndDashUpMult` (0.75), `AirEntry.SlingshotLaunch(SlingshotGrappleLockout, node hızı)`, sapan uçuşu (`IsSlingshotFlight`, takas bloğu). Havada normal hava kuralı (K2–K3, H2). 55/35 başlangıç değerleriyle simülasyon (70/45 için yeniden simüle edilmedi): dik atışta tepe ~19, 45°'de menzil stick boş ~15 / ileri ~25 (eski sapan ~21.5 / ~39). Gamepad ile denenmedi (KY9).
- **Görünüm (BA4):** gövde gerilme / uçuş / serbest kalma kliplerini oynatır ve uçuşta yönüne en çok ±35° eğilir; kurallar etkilenmez. Ayrıntı: [`movement-core.md`](movement-core.md) "Gövde animasyonları".
- **Yenilenme:** yere inmek, slingshot yenileyici toplanabilir ([`collectibles.md`](collectibles.md)), launch pad ([`platforms.md`](platforms.md)) ve respawn. Kancaya tutunmak yenilemez.

### Hareketli node

*Tasarım: [`../hareketli-node-tasarimi.md`](../hareketli-node-tasarimi.md). Kurallar M1–M5: [`../bozulmamali-davranislar.md`](../bozulmamali-davranislar.md).*

- **İzleme:** `PlayerController.FixedUpdate`, durumdan önce `RefreshMovingAnchors()` ile anchor'ı node'un konumuna çeker (node bir `Rigidbody2D` altındaysa konum gövdenin fizik pozundan okunur: interpolation açık Transform adımlar arasında düzgün değişmez, atalet bu gürültüyü titremeye çevirir); o adımdaki kayma `AnchorDelta(kol)`, hız `AnchorVelocity(kol)`. Node `PlatformController` (`Rigidbody2D.MovePosition`) ile hareket ettiği için anchor node'u **bir fizik adımı geriden** izler. Node pasifleşir ya da yok olursa anchor son konumda kalır, kanca kopmaz.
- **Ham atama sabittir:** `LeftAnchor`/`RightAnchor`'a doğrudan nokta atamak node bağlantısını siler (testler ve anchor'ı silen yerler bunu kullanır).
- **Atalet (17 Kasım 2026, playtest: "node hareketi swing'e hiç etki etmiyor"):** node'un hızlanması, durması ve dönmesi salınıma geçer. Her adımda node hızı `MovingNodeMaxPivotAccel` (60 b/sn²) sınırıyla yumuşatılır; bu yumuşatılmış hızdaki değişim × `MovingNodeInertia` (0.6; 0 = yalnızca taşıma, 1 = tam fizik) node'a göre hızdan çıkarılır. Radyal kısmı ip kısıtı atar. Slingshot'ta atalet yok. Sınır, `LinearPingPong`'un tek adımlık dönüşünü ~0.17 sn'ye yayar; `SinePingPongStrategy`'de ivme zaten süreklidir ve sınıra takılmaz.
- **Yakalama ve durum geçişleri:** kanca durumları birbirine **dünyaya göre** hız devreder; durum içinde node'a göre hız = dünya − node. `AttachAnchor` node hızını `IMovingSurface.DeltaPosition`'dan anında aldığı için hareket eden node'u yakalayan oyuncu node'un hızını almaz, ip onu çeker.
- **Taşıma:** durumların hızı node'a göre kalır; node kayması ayrıca eklenir. Tek kancada sarkaç kısıtından önce konuma eklenir (çarpışma taraması dahil), slingshot'ta iki anchor'ın (aynı node) ortalaması hız olarak `Move`'a verilir. Yerden kancada (gevşek ip) taşıma yok, yalnızca anchor güncellenir.
- **Fırlatma:** tek kanca bırakışı ve slingshot çıkışında (ortalama) node hızı × `MovingNodeLaunchMultiplier` `AirEntry.CarriedVelocity` ile aktarılır: Y normal hıza eklenir, X taşınır ve hava sürtünmesinden etkilenmez (duvardan ayrılma kuralı, [`platforms.md`](platforms.md)); duvar kuralından farkı, taşınan X `MovingNodeCarryDecayTime` (0.6 sn) içinde doğrusal olarak sıfıra iner (`AirEntry.CarriedDecayTime`). Çarpışmayla kopma aktarmaz; zincirde node hızı aktarılmaz, dünya hızı korunur (M10).
- **Prefab:** `Assets/Prefab/New/Node/Node-Moving.prefab`: kök `PlatformController` + kinematik `Rigidbody2D` + `SinePingPongStrategy` (uçlarda yavaşlayan gidip gelme, period 4), child `Node` (node katmanı, oda node'larının kopyası). `startPoint`/`endPoint` **dünya koordinatı**: her yerleştirmede ayarlanmalı, yoksa node (0,0)–(6,0) arasına ışınlanır. Başka strateji (dairesel vb.) aynı şekilde takılabilir.

### Zamanlı çiçek node'u (`FlowerCycle`)

*Görsel ve zamanlama: `Assets/Scripts/New-Scripts/Flower/` (`FlowerBloom`, `FlowerCycle`, `FlowerCycleMath`), shader'lar `Assets/Shader/Flower*.shader`, prefab `Assets/Prefab/New/Node/Node-Flower.prefab`.*

- **Döngü:** kapalı 1.8 → açılış 0.5 → açık 2.2 → uyarı 0.7 → snap 0.15 sn (`FlowerCycleTimings.Default`, başlangıç değerleri; hissi gamepad ile ayarlanır). Çiçekleri senkronsuzlaştırmak için `phaseOffset`.
- **Tutulabilirlik:** açılışın `grabAt` (0.3) sn sonrasından snap başladıktan `coyote` (0.1) sn sonrasına kadar. Uyarı fazında hâlâ tutulur. Prefab'ın `Node` çocuğu (Grapple katmanı, `CircleCollider2D`) yalnızca tutulabilirken açıktır: `NodeDetector` kapalı çiçeği görmez, hedef işareti de çıkmaz.
- **Kapanırken tutuluyorsa:** `PlayerController.ReleaseUngrabbableNodes` (her fizik adımı, `RefreshMovingAnchors`'tan sonra) tutulan node'un `IGrabbableNode.IsGrabbable`'ına bakar. Tutulamaz olduysa durumun `INodeReleaseHandler.ReleaseByNode`'unu çağırır:
  - `SwingingState`: tetik bırakılmış gibi tek kanca bırakışı (`AirEntry.SwingRelease`, node hızı taşınır), üstüne çiçekten dışa `ReleaseImpulse` (6 b/sn) hız. Spiral çıkış boost'u yok.
  - `SlingshotState` ve diğer durumlar bu kuralı **uygulamaz**: gerilme çok kısa (`SlingshotAnticipationDuration` 0.08 sn), anchor'lar sabitlenmiştir.
- **Test:** `FlowerNodeRulesTests` (PlayMode): kapalı tutulmaz, açık tutulur, kapanınca kanca kopar, oyuncu dışa itilir. Bu davranış `bozulmamali-davranislar.md`'ye henüz kural olarak eklenmedi.
- **Test odası:** `RoomNew-FlowerTest` (roomId 100, `TestRooms` sahnesinde x −640, spiral test odasının yanında; `RoomManager.rooms`'a kayıtlı, komşusuz). Spiral odasının zemin/duvar/tavan geometrisi (sütun ve havadaki platformlar silindi), hepsi zeminden 8 birim yukarıda, yerden tutunulur. Sırayla: `Cicek-Tekli` (açılıp kapanma ve kapanırken bırakılma), `Cicek-Cift-A`/`B` (ters fazda; çift kanca, biri kapanınca tek kancaya düşüş), `Node-Normal` (karşılaştırma), `Cicek-Zincir-1..4` (10 birim arayla, fazlar 1.3 sn kayık: sırayla açılan yol), `Cicek-Slingshot` (aynı çiçeğe iki kol: kapanırken slingshot kuralı dışında kalır). Oraya başlamak için `LevelBootstrapper.startingRoom` = `RoomNew-FlowerTest`.
- **Boyut:** `Node-Flower` prefab kökünün ölçeği 4 (çiçek çapı ~9 birim; oyuncu 1×1, diğer node görselleri 20 birim). Çiçeği büyütüp küçültmek için yalnızca kök ölçeği değiştirilir (geometri, halo, titreme ve collider birlikte ölçeklenir); `Node` collider'ının yarıçapı 0.5 / ölçek olarak tutulur ki dünyada 0.5 kalsın. Zincir ve çift düzeninde komşu çiçekler 10 birim arayla durur: ölçek 4'ün üstüne çıkarsa çakışırlar.
- **Derinlik:** yapraklar derinlik yazar (ZWrite), kameraya doğru çıkan yaprak z = 0'daki oyuncu sprite'larının derinlik testini geçerdi ve oyuncu çiçeğin arkasında kalırdı. `FlowerBloom.depthBehind` (1.25 × petal boyu) çiçeğin tamamını kameradan uzağa iter; en öne çıkan yaprak (kapalı hal, ~1 × petal boyu) bile oyuncunun arkasında kalır. Anchor node'un Vector2 konumunu kullandığı için z etkilemez. Oyuncu `Player` sorting layer'ında, çiçek `Default`'ta.
- **Ayar:** `FlowerCycle.releaseImpulse` (6) çiçeğin kendi alanı; PlayerStats'ta değil. Çiçek görseli ve yayları (açılış 180/14.8, snap 900/48) `FlowerBloom`'da.
- **Görünüm (K4 Kâğıt Pasiflora, 2026-11-22):** el işi kâğıt kesmesi dili; karar gerekçesi `docs/ui-research/flower-node/oneri.md`, uygulama `docs/flower-k4-plani.md`. Palet P3 Porselen Kâğıt. Oyun kuralları (döngü, tutulabilirlik, itme) aynı kaldı, yalnızca görünüm değişti.
  - **Yapraklar:** 5 yaprak, tek katman; boy/en/uç yatıklığı her yaprağın `Seed`'inden hafifçe farklı (`FlowerCutMath`, `FlowerBloom.handCut`). `Flower/Petal`: düz iki ton, orta çizgiden katlanmış iki yüz, kapalıda koyu `#4B4C58` (gökte 4.0:1). Bükme/rulo `FlowerBend.cginc`'de, yaprak, iplik tacı ve gölgede ortak; boya bükmeden bağımsız.
  - **Kesim gölgesi:** `Flower/PetalShadow` ve `Flower/CoronaShadow` parçanın **ikinci materyali** (aynı mesh'e ikinci kez çizilir, kuyruk AlphaTest+1). Ofset çiçek boyuyla orantılı (`_CutShadowRel` 0.042, alt sınır 2 px), uyarıda ×1.6; eğimli parçada kendi üstüne düşmesin diye derinlik eğime göre geri itilir (`FlowerShadow.cginc`).
  - **İplik tacı:** halka başına tek mesh (`FlowerCoronaMesh`, 10 şerit; dış halka soluk taban + koyu uç, iç halka kobalt), `Flower/Corona`; açılış/uyarı duruşu saf `FlowerCoronaMath` (yapraklardan sonra açılır, uyarıda büzülür). Halka mesh'leri prefab'a gömülmez, `OnEnable`'da ortak önbellekten atanır (mesh'siz görünürse `Rebuild` değil `OnEnable` bakılır).
  - **Merkez kule:** `Flower/Center`: koyu disk, 3 beyaz stigma, diskin dışında 5 krem organ ucu; kapalıda düz tomurcuk diski. Kule iplik şeritlerinin üstünde durur (`towerHeight`), tepesi hep yukarı bakar (`orientationDeg` iptali).
  - **Uyarı renge güvenmez:** titreme + iplik tacı büzülmesi + kesim gölgesi büyümesi (kesikli halka denendi, geliştirici kararıyla kaldırıldı). Yapraklarda sıcak tint ve parlaklık titreşimi yok (turuncu zeminde kayboluyor, renk körlüğünde asit yeşiline yaklaşıyor). Uyarının yeterince okunup okunmadığı gamepad testinde bakılacak; yetmezse alternatif araştırması `docs/ui-research/flower-node/research/E-animasyon.md`'de.
- **Hareket hissi (2026-11-22, `docs/flower-hareket-plani.md` T2-T8):** tüm sayılar başlangıç tahmini (`FlowerBloom` alanları). Anticipation dibi −0.2, 0.12 sn; ipucu yaprağı açmaz, kapalı tomurcuk çekirdeği nabız atar (`FlowerBloomMath.HintPulse`); yapraklar zaman alanında art arda açılır (açılışta 0–0.12, kapanışta 0–0.03 sn, `FlowerOpenDelayLine` + `PetalDelay`); yaprak ucu eğriliği/yuvarlanması ikinci, yavaş yayla gelir (follow-through, 150/9); uyarıda başlangıç ürpermesi, yapraklar sırayla katlanır (kalan süre yaprak sayısı, `FlowerWarnMath`), `warnCurlTarget` 0.6; snap'te model ezilip geri seker (thud 0.1) ve uyarının son 0.12 sn'sinde çiçek hafifçe gerilir (nefes çek, `windUpOpen` 0 kapatır); tutulan çiçek kapanırken hit-stop `FlowerCycle.snapHitStop` ile (varsayılan **kapalı**). Ses ve titreşim `FlowerFeedback` + `FlowerAudioSettingsSO` / `FlowerVibrationSettingsSO` (uyarıda 4 yükselen tık, tutunma, snap; titreşim yalnızca tutulurken; `HapticManager.Vibrate` çalanı kestiği için dash ile çakışırsa onu böler). **Ses cue'ları klipsiz (sessiz), klip bekliyor.**
- **Karaktere tepki (T9-T12):** `FlowerReactor` (prefab kökünde) yerel oyuncuyu bulur, gövdeden ve tutan kolun omzundan hedef üretir (`FlowerReactMath`), yaprak başına yaylarla `FlowerReactionState`'e yazar; `FlowerBloom.Apply` bunu çizer. Kol süpürmesi: tutan kol çiçek merkezinden omuza bir doğru gibi yaprakları yana (yaw, tabanda menteşe) ve aşağı (dip) iter, komşu yapraklar zıt yöne; gövde yakınlığı: oyuncu yaprağın ucuna yaklaşınca yaprak yol verir (hıza göre); **dash rüzgârı (2026-11-29):** oyuncu dash'le çiçek merkezine `dashWindRadiusRel` × yaprak boyu (1.2) kadar yaklaşınca dash başına bir kez yaprak yaylarına hız darbesi verilir, rüzgâra dik yaprak `dashWindDeg` (14°) tepeye savrulup sallanarak döner (temas süresi hedef izleyen yay için çok kısaydı, ölçülen ~1°; `FlowerDashWindTests`); aynı anda polen de dökülür (`FlowerReactor.DashWindStarted` → `FlowerPollen`, `dashCount` 10 parçacık, `dashBias` 0.8 ile dash yönüne); tutunma yumruğu: iplik tacı şeritleri ele sarılır (`FlowerCoronaMath` `grip01`, tek kol 0.75, iki kol 1; `grip01 = 0` iken eski çıktıyla bit düzeyinde aynı); yakalama darbesi: kule kabarır, çiçek bir an çekinir (`FlowerBloom.Poke`). **İşaret kuralı:** pozitif yaw yaprağı dünyada saat yönünün tersine döndürür; dünya yönü çiçek-yerel azimuta yalnızca `FlowerReactMath.WorldToLocalAzimuth` ile çevrilir (gerçek yaprak pivotlarıyla EditMode'da doğrulandı). **Kapı:** çiçek yalnızca tutulabilirken ve açıkken tepki verir (kapalı tomurcuk sessiz, uyarıda genlik yarıya iner); oyuncu uzak ve yaylar durgunken hiçbir şey hesaplanmaz. Tutunma/bırakma bildirimi: `IGrabReactive` (`PlayerController.AttachAnchor` bildirir, bırakmayı `LateUpdate` yoklar), `FlowerCycle` `Grabbed`/`Released`/`IsHeldBy`/`GripPoint` sunar. Ayarlar `FlowerReactionSettingsSO` (`Flower/SO/`).
- **Polen (T14-T17):** `FlowerPollen` (prefab kökünde), tutunmadan 0.05 sn sonra (yaprak sarsıntısından sonra) oyuncuya dönük 3 organdan "delgeç konfetisi" patlaması: 10-18 parçacık (güce göre; nokta %50, elips %33, iki tonlu kâğıt parçası %17), krem/beyaz/lavanta/indigo/kobalt (amber ve pembe yok), `ortho/60` alt boyut; açılırken ve açıkken çıkar, uyarı/snap/kapalıda çıkmaz ve bekleyen iptal olur. `FX_FlowerPollen` (`Prefab/New/VFX/`): `Chips` ve `Pieces` iki sistem (`Emit(EmitParams)` parçacık başına sprite karesi seçemediği için), emisyon kapalı, **Player katmanı order −1**, tavan çiçek başına 48, lazy çocuk (ilk patlamada kurulur), `IResettable` (iris kapalıyken temizlenir), hit-stop'ta duraklar. Ayarlar `FlowerPollenSettingsSO`, hesap `FlowerPollenMath`. Ortho 22'de polen küçük ama görünür; krem noktalar krem yaprak üstünde kaybolur (gamepad turuna kalan okunurluk). Kâğıt kıymığı ve snap püfü yapılmadı.
  - **Ölçüler:** mockup R = 4.5 birim = 1 nesne birimi; `FlowerBloom` varsayılanları mockup'a göre (yaprak boyu 0.95, eni 0.48, iplik halkaları, kule). Kök ölçek 4'te kaldı.
  - **Bilinen sınırlar:** zincirde (10 birim arayla) iki çiçek aynı anda uyarıdaysa halkalar ölçek 4'te hafif çakışır (`phaseOffset` seyrekleştirir); gölge shader'ı opak (mockup'ta yarı saydam); kapalı tomurcuk koyu bir damla kümesi gibi okunuyor, "çiçek gibi mi" gamepad/göz testine kaldı.

### Dönen node (`FullRotationNode`)

- Yalnızca **tek kanca** sırasında sayılır. Tutunulan noktada `FullRotationNode` varsa bir `FullRotationTracker` oluşur. Tracker ardışık yönler arasındaki işaretli açıyı biriktirir, iki yön de sayılır.
- `targetDegrees` (varsayılan 360) dolunca node'un efekti tetiklenir. Kısıt modları: `OncePerConnection` (her tutunuşta bir kez) ve `OncePerNode` (node başına bir kez; ölünce sıfırlanmıyor, `IResettable` değil).
- Bağlantı kopunca ilerleme halkası `lerpBackSpeed` ile geri sıfırlanır.
- Efektler (`IFullRotationEffect`):
  - `SpeedBoostRotationEffect`: hızı bir kez ×1.2 yapar ve `boostDuration` (1.2 sn) boyunca `ActiveSpeedMultiplier`'ı 1.8 yapar. Bu çarpan yalnızca tek kancadaki `MaxSwingSpeed` sınırını yükseltir. Prefab'ı `Node-FullRotation` hiçbir odada kullanılmıyor.
  - `RotationEventTrigger`: UnityEvent. `Node-EventTrigger` prefab'ı oda 17'de bir kapının `Open`'ını çağırıyor.
- **Tam tur vuruşu (yalnız görünüm):** tetiklenince halkanın başlangıç açısından yelpaze gibi 5 çizgi çıkar (`CircularRotationRing` `_Burst`; ayar `_BurstSize` 1, `_BurstTime` 0.6). Yerçekimi node'unun halkası başka materyal olduğu için onda yok.

### Spiral node (`SpiralNode`)

Tasarım: [`../spiral-node-tasarimi.md`](../spiral-node-tasarimi.md). Kurallar SP1–SP8. Çıkış hızı: [`../spiral-cikis-hizi.md`](../spiral-cikis-hizi.md).

- **Kontroller:** normal tek kanca gibi tutunulur. Stick spinin teğeti yönünde iterse hızlanır, tersine iterse yavaşlar (±`SpiralInputInfluence`, 0.4), ama dönüşü asla durdurmaz ya da çevirmez.
- **Bırakış (SP5, SP8):** tetik bırakılınca, motor çalışmışsa, node etkinse ve oyuncu spin yönünde en az `SpiralExitMinSpeedRatio` (0.5) × hedef hızla gidiyorsa: teğete `SpiralExitBoost` (6) eklenir ve `AirEntry.SpiralRelease` ile havaya geçilir; `SpiralExitHoldTime` (0.45 sn) boyunca havadaki fren (`RunMath.IsBraking`) uygulanmaz (stick'le hızlanma ve ters basma çalışır), yerçekimi H2 ile aynı. Aynı anda iz açık kalır (`NormalState.IsInAirBrakeHold`), spiral `_Glow` darbesi, `SpiralRelease` titreşimi (0.12 sn) ve `spiralReleaseCue` (boş). Kapılar tutmazsa (spinin tersi, yavaş) normal `SwingRelease`. Kopma, çarpışma, zincir, sapan ve respawn bu yoldan geçmez.
- **Motor:** yalnızca tek kolla; çift kancada çalışmaz (SP6). Her adımda yerçekimi aynen eklenir, sonra `SwingingState` pompalama ve `MaxSwingSpeed` sınırı yerine node'a göre teğet hızı hedefe (`targetSpeed`, 32, × stick × `ActiveSpeedMultiplier`) yaklaştırır: spin yönünde altındaysa `SpiralDriveAccel` (180), tersine gidiyorsa `SpiralOpposeAccel` (150), üstündeyse fazla hız korunur (`SpiralOverspeedDecay` 0). İki ivme de `CoreGravity`'nin (128.6) üstünde olduğu için spiral her ip boyunda tam tur attırır (`PlayerStatsSanityTests` korur). İp boyu tutunma anındaki mesafedir.
- **Tersine tutunma:** oyuncu yavaşlar, durur ve spiral yönüne döner (−25 b/sn'den ~0.6 sn). Anlık değildir.
- **Takılma:** tutunma çarpışması yalnızca radyal düzeltmeyi tarar; spiral oyuncuyu bir duvara bastırınca teğet hareket sessizce durur. Bu yüzden spiralde her adım gerçekleşen teğet hız komutla karşılaştırılır; art arda `SpiralBlockedSteps` (3) adım `SpiralBlockedRatio` (0.25) altında kalırsa kanca kopar (SP4).
- **Sapan / çift kanca (SP6):** aynı spirale iki kol normal sapandır, motor çalışmaz; kol spiralde kalırsa (çift kanca) görsel soluklaşır.
- **Dönen node ile birlikte kullanılmaz:** spiral varken `FullRotationTracker` bağlanmaz; `SpiralNode.OnValidate` aynı node'da `FullRotationNode` görünce uyarır.
- **Ters dönen spiral** (`reverseEveryDegrees` > 0, prefab'da 360): tutunurken spin yönünde biriken net açı (`SpiralReverseCounter`, geriye dönüş sayılmaz) eşiğe ulaşınca yön değişir, sayaç sıfırlanır ve tutundukça tekrarlar. Bırakınca, respawn'da ya da zincir/sapanla spiralden çıkınca ilk yönüne döner. `Reversed` olayı ses, titreşim ve görseli tetikler; tutan kolda da bir kamçı dalgası geçer.
- **Sprite yönü:** motor çalışırken spinden gelir (CCW sağ, CW sol); stick ve hız dalı atlanır (`PlayerController.SpiralFacingSign`).
- **Ses / titreşim:** tutununca döngü sesi (`spiralLoopCue`, sabit perde) ve `SpiralOrbit` sürekli titreşim; tersine tutunmada ve çevrilmede tek seferlik. Cue'lar şimdilik boş. Döngü sesinin durması için sahnedeki `PlayerAudioController.sfxStopChannel` atanmalı.
- **Görsel:** `UI/SpiralNode` shader'ı (merkez nokta + tek Arşimet çizgisi, 3 tur; çizgi ve nokta kobalt `#2343c8`, zemin `#eeeac7`. 2026-12-07'ye kadar çizgi turuncuydu, oyuncunun kollarıyla karışıyordu). Ters dönen spiral (`Node-SpiralReversing`) ayrı görsel kullanır: `UI/SpiralNodeReversing` / `Mat_SpiralNodeReversing`, A2 "Vasarely Kanatları" (5 burulmuş kanat, #04586c / #f1e6c7). Orada `_Curl` = 1 − `ReverseProgress`: tutundukça kanatlar düzleşir, çevrilmede düz kanatlardır, sonra `rewindDuration` (0.4 sn) içinde ters yöne sarılır; bırakınca da aynı hızla sarılır. Açı script'ten sürülür, hit-stop ve pause'da durur. Bağlı değilken `targetSpeed / idleReferenceRadius` (3) rad/sn döner.
- **Tutunma / bırakma şişkinliği (yalnız görünüm):** tutununca çizgideki bir kalınlaşma merkezden dışa, node'u tutan kol kalmayınca dıştan içe yürür; merkez nokta bir kez büyür (`SpiralNode` `IGrabReactive`, saf `SpiralPulseMath`; `UI/SpiralNode` `_PulseSize` 0.75, `_PulseTime` 0.6). Ters dönen spiralde yok.
- **Test odası:** `RoomNew-SpiralTest` (roomId 97, `TestRooms` sahnesinde x −480, slingshot test odasının yanında): kaldırıcı, duvar kopması, fırlatıcı, zıt yönlü zincir, tersine tutunma, ters dönen spiral; karşılaştırma için fırlatıcı ile zincir arasında bir normal node (x −2). Hepsi yerden tutunulur (zeminden 8 birim). Oraya başlamak için `LevelBootstrapper.startingRoom`.
- **Level tasarımı:** dönüş diski ip boyu kadar yarıçaplıdır; tutunulabilecek en uzak mesafe `NodeDetector.detectionRadius` (NewScene'de 10, varsayılan 15) olduğundan yaklaşık 10.5 birimlik (varsayılanla 15.5) bir daire boş kalmalı, ya da duvarın kancayı koparması bilinçli olmalı.

### Oda kırpması (yalnızca görsel)

Node halkaları (yarıçap 10) duvarların arkasında çizildiği için duvarın ötesindeki boşluğa, yani komşu odaya taşabiliyordu. `RoomClippedRenderer` (`Player/Nodes/`), halkanın renderer'ına odasının `RoomBounds` dünya dikdörtgenini `_RoomClipRect` olarak yazar (MPB Get→Set; `SpiralNode`'un değerleri korunur). `CircularRings`, `CircularRotationRing`, `SpiralNode` ve `SpiralNodeReversing` shader'ları `RoomClip.cginc` ile dikdörtgen dışını siler; kenardan içeri `_RoomClipSoftness` (0.25 birim) boyunca söner. Bileşen yoksa varsayılan dev dikdörtgen hiçbir şeyi kırpmaz. Yeni bir halka renderer'ı eklenirse bileşen de eklenmeli: `Circle-BG`, `Node-Moving`, spiral prefab'ları ve halkayı kendi içinde tanımlayan oda prefab'ları taşıyor. Oda sınırı bulunamazsa bir kez uyarır ve kırpmaz. Bileşendeki `clipToRoom` kapatılırsa o halka kırpılmaz ve komşu odaya taşar (bilinçli taşma, node başına seçilir).

### Halka birleşmesi (yalnızca görsel)

Aynı odadaki iki halka birbirine yaklaşınca su damlası gibi tek şekle birleşir; tutunma noktaları, collider'lar ve oyun kuralları değişmez.

- **Su dalgası (tutunma / bırakma):** normal ve hareketli node'da halkalar tutununca dışa, bırakınca içe dalgalanır; en dış halka (menzil) oynamaz. `NodeHaloLink.Start`, node collider'ında başka bir `IGrabReactive` yoksa (saat, çiçek hariç) `NodeRingWave` ekler; hesap `NodeRingWaveMath` (EditMode testli), çizim `CircularRings` `_WaveRadii`. Komşuyla dikişte dalga söner. Ayar `UI_CircularRings`: `_WaveSize` 1, `_WaveHard` 0.3, `_WaveSpread` 1, `_WaveOutTime` 0.6, `_WaveInTime` 0.5.
- **Bileşen:** `NodeHaloLink` (halka renderer'ında). Her `LateUpdate`'te aynı odada, kenar boşluğu `_K`'dan küçük olan en yakın 4 halkayı bulur (`NodeHaloLinkMath.SelectNeighbours`, EditMode testli) ve değişince MPB'ye yazar. Aynı merkezli iki halka birbirine komşu sayılmaz. Komşu yoksa `_Self.z` = 0 yazılır ve görüntü eskisiyle piksel piksel aynıdır.
- **Shader:** `HaloLink.cginc` (`CircularRings`, `CircularRotationRing`). Dünya biriminde işaretli mesafe, polinom smooth-min, Voronoi sahipliği (örtüşen bölgeyi yalnızca yakın olan çizer), halka genişliği ve renk aynı payla karışır. Bağlıyken quad `_Pad` kadar büyür.
- **Ayarlar (halka materyali):** `_K` 0.6 (yapışkanlık, dünya birimi), `_Pad` 1.3, `_TintMix` 0.5. `UI_CircularRings` ve `Mat_CircularRotationRing`'de **aynı `_K`** olmalı, yoksa ikisi arasındaki dikişte atlama olur. Karışan renk node başına `NodeHaloLink.tint` (varsayılan ramp'in dış rengi, #EE7284).
- **Taşıyanlar:** `Circle-BG` (dönüş varyantı miras alır), `Node-Moving` ve halkayı kendi içinde tanımlayan oda prefab'ları. Spiral node'lar katılmaz.
- **Test düzeni:** `RoomNew-SlingshotTest`, zeminden 8 birim: spiral + normal node (x −379 / −365), iki eş node (−343 / −329), farklı boy (−306 / −294), sabit + hareketli node (−272 / −256…−240).
- **Oyun odalarında halkası örtüşen çiftler** (merkez arası uzaklık, yarıçap 10): oda 20 (591, 227)–(591, 242) 15.0; oda 16 (393, 113)–(375, 118) 18.2; oda 5 (202, 69)–(223, 69) 20.2; oda 13 (469, 91)–(450, 85) 20.2 ve (469, 91)–(490, 88) 20.5. `RoomNew-MovingNodeTest`'te de hareketli çiftler karşılaşır.
- **Bilinen sınırlar:**
  - Bütün halkalar aynı ramp'i kullandığı için `_TintMix` > 0 dikiş boyunca dış renge çalan ince bir şerit çizer; 0'da dikiş görünmez.
  - Farklı boydaki iki halkada genişlik karışımı dar bir bantta (`_K`) olduğu için küçük halkanın çizgileri dikişe yakın hafifçe kırılır; oyun odalarındaki bütün halkalar aynı boyda.
  - Dış halkalar zaten saydama söndüğünden, az örtüşen çiftlerde (20 birim civarı) birleşme çok hafiftir.
  - Dönen node'un ilerleme halkası yanındaki daha büyük bir halkaya bağlanırsa, büyüğün sahiplendiği bölgede ilerleme görünmez (bugün hiçbir odada komşusu yok).
  - Üç ve daha fazla halkanın kesiştiği noktada küçük bir süreksizlik olabilir (smooth-min sıraya bağlı).

### Saat node'u (yalnızca görsel ve ses)

`Assets/Prefab/New/Clock/` altındaki 8 saatin kanca node'u saatin kadranındadır. Collider (yarıçap 0.5), `Grapple` katmanı ve `NodeDetector` kuralları öteki node'larla aynıdır. Plan: [`../saat-node-dalga-plani.md`](../saat-node-dalga-plani.md).

- **Kadran halkası:** `Node/Circle-BG` ölçeği 3.66 (kadran yarıçapı 1.5 birim); renk dizisi kadranı doldurur, Roma rakamları üstünde durur. Kalıcı menzil halkası yoktur.
- **Tik:** `ClockPendulum.Ticked` sarkaç her uca vardığında (+1 sağ, -1 sol) gelir; uç sayımı `ClockPendulumMath.CountTicks`. Mantel ve Alarm'ın görünen sarkacı yok: boş `Ticker` objesinde `amplitude` 0, `period` 2 (1 sn'de bir tik).
- **Menzil dalgası:** `ClockRangePulse` (saat kökünde) her tikte `RangePulse/Wave0–2` havuzundan bir quad'ı node merkezinden yayar; çalışma anında obje üretilmez, hepsi doluysa en yaşlısı yeniden başlar. Menzil `NodeDetector.DetectionRadius`'tan okunur. `ClockRangePulse.shader` (stil A): mürekkep konturlu pirinç halka, ease-out cubic, menzilde ×1.4 kalınlık ve `#FFE08A`, sonra söner. Ayarlar `Clock/ClockPulseSettings.asset` (0.85 sn yayılma + 0.25 sn sönme, 0.3 birim).
- **Güvenli yarıçap (GA1, 9 Aralık 2026; plan [`../saat-guvenli-alan-plani.md`](../saat-guvenli-alan-plani.md)):** dalga her zaman menzile değil, "asılı kalırsan ölmezsin" yarıçapına yayılır: `ClockAcidMath.SafeGrabRadius = clamp(node.y − asidinÖlümÜstü − oyuncuYarıBoyu, 0, menzil)`. İp boyu tutunma anındaki uzaklığa sabitlendiği için (`SwingingState.InitializePendulum`) node'dan `d` uzakta tutunanın en alçak noktası `node.y − d`; alan yöne bağlı değil, bir daire. `asidinÖlümÜstü` = saatin asidindeki `DeathZone` collider'ının `bounds.max.y` (`ClockAcidSink.TryGetDeathTop`; görünen yüzey değil, oda 27'de ≈ −3,1). Oyuncu yarı boyu `Start`'ta `PlayerHealth` collider'ından okunur (bugün 0,5), bulunamazsa `playerHalfHeightFallback`. Yarıçap her karede yeniden okunur (`_Radius`), yani dalga yayılırken saat inerse hedef de küçülür; shader değişmedi, quad menzile göre ölçeklenir. Saatin altında asit yoksa yarıçap = menzil (eski davranış). Yarıçap `minSafeRadius`'un altındaysa yeni dalga atılmaz (tutunma dalgası J4 de). **Gösterge, kural değil:** tutunma kuralı ve menzil aynı; ölümcül ama tutunulabilir halka (güvenli yarıçap ile menzil arası) artık gösterilmez. Tutunduktan sonra da saat iner, dairenin içinden tutunan `(güvenliYarıçap − d) / iniş hızı` sn sonra asite girer.
- **Bilinen sınırlar (güvenli yarıçap):** zincir ayrıca test edilmedi (zincirde ip boyu o anki mesafe olur, hesap tutunma anına göre); ters yerçekimi kapsanmıyor (asılma noktası node'un üstünde, formül normal yerçekimini varsayar); editördeki `ClockDropPreview` güvenli yarıçapı çizmiyor.
- **Sıralama:** `RangePulse` kendi `SortingGroup`'u ile (`sortAtRoot`, Background -30) saatin grubundan (Background -40) ayrıdır: dalga saat gövdelerinin üstünde, platformların ve oyuncunun altındadır. Quad'lar `RoomClippedRenderer` ile odanın dışına taşmaz.
- Hit-stop'ta dalga donar; oda uyuyunca dalgalar silinir.
- **Tik sesi:** `ClockTickAudio` her tikte saatin cue'sunu (`Assets/Audio/SO/Clocks/Clock-Tick-*`, SFX grubu, düzey 0.35) SFX kanalından 2B çalar; "tak" perdesi ×0.92. Düzey oyuncunun node'a uzaklığıyla: menzil (10) içinde tam, 30 birimde ve ötesinde hiç çalmaz (`ClockPulseMath.TickVolume`). Titreşim yok. Klipler uzun kayıtlardan kesilmiş tek tiklerdir (`Tick_*_One.wav`, bkz. [`../ses-kunyesi-saatler.md`](../ses-kunyesi-saatler.md)).
- **His katmanı (`ClockJuice`, saat kökünde; değerler `ClockPulseSettings.asset`'te):**

  | | Ne | Ne zaman | Değer |
  |---|---|---|---|
  | J1 | Kadran halkası nabzı | her tik | ölçek ×1.08, 0.18 sn (`ClockPulseMath.Bump`, `FairyJuiceMath.PopScale` eğrisi) |
  | J2 | `Visual` geri tepmesi | her tik | 0.03 birim aşağı, yay sertlik 400 / sönüm 22 |
  | J3 | Dalga menzile varınca parlama | yayılma bitince | 0.06 sn, halka rengi beyaza %40 (`_Flash`) |
  | J4 | Tutunma vurgusu | kanca node'a tutununca (`IGrabReactive`) | sarkaç genliği ×1.6 (0.12 sn'de çıkar, 1.2 sn'de söner; `ClockPendulum.Swell`), bir tik ×1.41 ses ve ×1.12 perde, tik beklemeden bir dalga |
  | J5 | Bırakınca nabız | kol node'u bırakınca | J1 ile aynı |

  Güvenli alan değerleri (`ClockPulseSettings.asset`, `ClockPulseSettingsSO` "Güvenli alan"):

  | Alan | Değer | Anlam |
  |---|---|---|
  | `minSafeRadius` | 0,3 | bunun altında yeni dalga yok |
  | `playerHalfHeightFallback` | 0,5 | oyuncu yarı boyu okunamazsa |
  | `bottomTickEvery` | 2 | dipte her kaçıncı tikte dalga (0 = hiç) |

  Kamera sarsıntısı, hitstop ve titreşim yok. Mantel/Alarm'da görünen sarkaç olmadığı için J4'ün genlik kısmı görünmez.
- **İnen saat (`ClockDrop`, saat kökünde, `PlatformController` ile):** oda geçerliyken ve oyuncu kontrol sahibiyken saat `dropDistance` birimi `duration` saniyede doğrusal iner (`ClockPulseMath.DropOffset`), dipte durur (`ClockRangePulse.Silenced = true`). Dipte tikler artık tamamen susmaz: her `bottomTickEvery`. (2) tikte bir dalga atılır (`ClockPulseMath.BottomTickEmits`), yalnız güvenli yarıçap `minSafeRadius` üstündeyse; asitte duran saatin yarıçapı ≈ 0 olduğu için dalgasız kalır. Oda 27'de asidin üstünde duran GrandfatherA, GothicWood, Alarm dipte ≈ 3,3 / 3,8 / 4,3 yarıçaplı dalga atar. Tik sayacı `Silenced` değişince (respawn dahil) sıfırlanır; tutununca atılan dalga her zaman sürer. Kanca node'una her tutunuşta çalar (`ClockJuice.OnGrabbed` → `ClockDrop.Ring`: çalma cue'su, sarkaç ×2 savrulma 1.5 sn, dalga). Kanca node'u saatle iner. Hit-stop'ta durur; ölümde baştan başlar. Editörde `ClockDropPreview`: yol, bitiş diski ve süresi, asite giriş çentiği ("asit X sn"), sahne overlay'inde zaman kaydırıcısı ve hayalet saatler.
- **Asite batış:** `ClockAcidSink`, ayrıntı [`hazards.md`](hazards.md) "Batan saat".
- **Test düzeni:** `RoomNew-ClockTest` (oda 106, `TestRooms.unity`), 8 saat, 5–27 sn.

## Tunable'lar (`PlayerStats.asset`)

| Alan | Değer | Okuyan |
|---|---|---|
| `CoreGravity` | 128.57 | sarkacın da, havanın da tek yerçekimi (S5, H2); `SwingMath` buradan okur |
| `SwingForceMultiplier` | 112 | stick pompalaması (teğet ivme); 2026-12-10 KY0'da 28'den, yerçekimiyle orantılı |
| `MaxSwingSpeed` | 34 | pompalamanın götürebileceği sınır (S8); spiralde kullanılmaz; yerçekimiyle kazanılan hız kesilmez |
| `SwingStickReleaseThreshold` | 0.2 | stick X bunun altına inince bırakılmış sayılır, dönüş yönü yeniden okunur |
| `MaxWallAngle` | 45 | sallanırken çarpılan yüzey bundan dikse kanca kopar (S1/S2) |
| `NodeCoincidenceThreshold` | 0.5 | slingshot koşulu |
| `MovingNodeLaunchMultiplier` | 1 | hareketli node bırakışında aktarılan hız oranı |
| `MovingNodeCarryDecayTime` | 0.6 | bırakışta taşınan yatay hızın sıfıra indiği süre (sn); 0 = sönmez |
| `MovingNodeInertia` | 0.6 | node ivmesinin salınıma geçen oranı (tek kanca) |
| `MovingNodeMaxPivotAccel` | 60 | ataletin hesaplandığı node hızının değişim sınırı (b/sn²) |
| `SlingDashSpeed` / `SlingDashDuration` / `SlingEndSpeed` | 70 / 0.3 / 45 | sapan = büyük dash (KY7, 2026-12-10; eski `MaxSlingshotSpeed` 73 ve `SlingshotLaunchDuration` 0.01 kalktı). Süre fizik adımının tam katı (`PlayerStatsSanityTests`) |
| `SlingshotGrappleLockout` | 0.25 | çıkıştan sonra tekrar kanca atılamayan süre |
| `SlingshotAnticipationDuration` / `Speed` | 0.08 / 12 | gerilme süresi ve geri çekilme hızı |
| `EndDashUpMult` | 0.75 | sapan ve dash çıkışında yerçekimine karşı bileşenin çarpanı (L7) |
| `SlingshotSwapMinSpeed` | 20 | sapan uçuşu bu hızın altına inene kadar takas bloğu malzemesini taşır |
| `HitStopDuration` | 0.05 | fırlatma anı (dash ile ortak) |
| `SpiralDriveAccel` / `SpiralOpposeAccel` | 180 / 150 | spiral motoru; ikisi de `CoreGravity`'den büyük olmalı |
| `SpiralInputInfluence` | 0.4 | stick'in hedef hızı değiştirme oranı (< 1) |
| `SpiralOverspeedDecay` | 0 | hedefin üstündeyken yavaşlama; 0 = fazla hız korunur |
| `SpiralExitBoost` / `SpiralExitHoldTime` / `SpiralExitMinSpeedRatio` | 6 / 0.45 / 0.5 | spiral çıkışı (SP8; 2026-11-20 gamepad: 4 / 0.3 yavaş kaldı): teğet itme, frensiz süre, eşik |
| `SpiralBlockedRatio` / `SpiralBlockedSteps` | 0.25 / 3 | takılınca kopma |

`SpiralNode` alanları: `direction`, `targetSpeed` (32), `reverseEveryDegrees` (0; ters dönen prefab'da 360), `idleReferenceRadius` (3), `visual`.

Sahnedeki `NodeDetector`: `detectionRadius` 10, `minimumDotProduct` 0.5.

## Kod

- `Player/NodeDetector.cs`, `Player/TargetVisualizer.cs`, `Player/ArmController.cs` (omuz + `AimDirection`), `Player/Visual/ArmVisual.cs`, `Player/Visual/ArmShapeMath.cs`, `Player/Visual/ArmSmear.cs`, `Player/Visual/ArmVisualSettingsSO.cs` (ayarlar: `Player/SO/ArmVisualSettings.asset`)
- `Player/States/SwingingState.cs`, `SlingshotState.cs`; saf mantık `Player/SwingMath.cs` (sarkaç adımı, giriş hızı, pompa; `SwingMathTests`) ve `Player/SlingMath.cs` (yön, çıkış hızı, takılma; `SlingMathTests`). `PlayerController.CastArm` + `ArmCastResult` kol atmanın tek karar noktası. `Player/States/DualSwingingState.cs` (çift kanca). **Silinenler:** `GrappleFlight*` ve `SwingHop*` (KY4/KY5), `SingleSwingGravity`/`SwingInitialBoost`/`SwingCollisionRadius` alanları (KY3, KY15), kol görselindeki `WaveKind.Snap`/`SnapWhipAmplitude` (KY15).
- Kanca girişleri: `NormalState.CheckGroundGrappleInput` (yerde), `NormalState.ProcessGrappleInput` (havada), `SwingingState.CheckOppositeGrappleCast` (çift kanca/sapan). Duvarda kayarken de havadaki `NormalState` yolu geçerli (kayma artık ayrı durum değil). Hepsi kolu `PlayerController.CastArm` → `AttachAnchor` ile bağlar.
- `Player/Nodes/Spiral/`: `SpiralNode`, `SpiralDriveMath` ve `SpiralReverseCounter` (saf C#, testli); motor `SwingingState.DriveSpiral`, takılma `IsSpiralBlocked`. Shader `Assets/Shader/SpiralNode.shader`, prefab'lar `Node-Spiral`, `Node-SpiralReversing`.
- `Player/Nodes/Rotation/`: `FullRotationNode`, `FullRotationTracker` (saf C#, testli), `SpeedBoostRotationEffect`, `RotationEventTrigger`
- `Player/Nodes/IGrabbableNode.cs`, `Player/States/INodeReleaseHandler.cs` (zamanlı node bırakışı), `PlayerController.ReleaseUngrabbableNodes`; çiçek: `Flower/`
- Prefab'lar: `Assets/Prefab/New/Node/` (hareketli: `Node-Moving.prefab`)
- Oda 5'teki yavaş zaman tutorial'ı (`SwingTutorial`, ilk node): [`swing-tutorial.md`](swing-tutorial.md). `NodeDetector` kurallarını `PlayerController.TryCastGrapple` ile kullanır.

## Sallanma vitesi (SV, test aracı)

Arkadaş testinde sallanmanın farklı hızlarını denetmek için (plan: [`../sallanma-vitesi-plani.md`](../sallanma-vitesi-plani.md)). Vites 1–4, `k` = `PlayerStatsSO.SwingGearScales` (0.25 / 0.5 / 0.75 / 1), varsayılan `SwingGearDefault` = 3 (2026-12-26'ya kadar 4). Statik `SwingGear` (`Player/SwingGear.cs`) oturum boyu geçerli; `PlayerController.Awake` her açılışta varsayılana döndürür.
- **Yalnızca sallanmanın ritmi değişir:** `SwingingState` sarkaç yerçekimini `CoreGravity × k`, `MaxSwingSpeed`'i `× √k`, pompayı (`SwingForceMultiplier`) `× k` alır (`SwingMath.GearGravity/GearMaxSpeed/GearPump`); yayın şekli aynı kalır. Spiral aynı yerçekimini kullanır, motor hedef hızı değişmez. `ArmVisual` gerilmeyi vitesli yerçekiminden hesaplar.
- Bırakış uçuşu, koşu, zıplama, dash, sapan her viteste aynı (H2: tek yerçekimi kuralı). Vites 1–3'te bırakış, yayın vaat ettiğinden alçak kalır (bilinçli).
- **Vites kolu** (`LevelDesign/SwingGearLever`, prefab `Prefab/New/LevelDesign/SwingGearLever`): katı tutamağa üstten aşağı dash −1, alttan yukarı dash +1 (karar `SwingGearDashRule`); dash'siz temas ve yatay dash değiştirmez, sınırda durur. Vites 4 değilken köşede "Vites n" (`SwingGearCornerLabel`, kendi overlay canvas'ını kurar). Titreşim: `PlayerVibrationSettingsSO.SwingGearShift`. Görünüş bir metronom (SV5): sarkaç süresi `SwingMath.GearPeriod`; her uçta uzaklığa göre kısılan tik-tak (`SwingGear-Tick`).
- Testler: EditMode `SwingGearTests`, `SwingGearDashRuleTests`; PlayMode `SwingGearRulesTests` (vites 1'de çeyrek salınım 2×, aynı yükseklik, bırakış dünya yerçekiminde), `SwingGearLeverTests`. `PlayerRuleTestBase` testleri, oyunun varsayılanından bağımsız, vites 4'te koşturur.

## Bilinen kenar durumlar ve GDD ile farklar

1. **Yerden yalnızca sağ tetik:** bilinçli tercih (GDD §5.1).
2. **Kancadan çıkışlar tek yerçekimi kuralını kullanır (H2).** Eskiden tek kanca 3×, slingshot 3×, dual 1× idi (16 Kasım 2026 kararı); 10 Aralık 2026'da çekirdek yeniden yazımıyla (CM) ve kanca v3 (KY3) ile kalktı. Girişler yalnızca başlangıç hızıyla ayrılır. Tam tablo: [`movement-core.md`](movement-core.md).
3. ~~Slingshot fırlatma eğrisi fiilen yok.~~ KY7'de (2026-12-10) sapan sabit hızlı büyük dash oldu; eğri ve alanı kalktı.
4. **Slingshot hakkı gerilme başında harcanıyor.** Gerilme sırasında vazgeçmek hakkı geri vermez.
5. **GDD "dönen node hız patlaması verir" diyor.** Kodda bu, 1.2 sn boyunca yalnızca tek kanca sarkaç hız sınırının yükselmesi + tek seferlik ×1.2 hız. Hız patlaması prefab'ı hiçbir odada yok; sahnede kullanılan tek dönen node kapı açıyor.
6. **`OncePerNode` ölünce sıfırlanmıyor.** Ölmeden önce bir kez tamamlanan node, respawn'dan sonra tekrar tetiklenmez. Kapı açan node için bu sorun olmayabilir; bkz. [`death-respawn.md`](death-respawn.md).
7. **Ölü kod:** `Player/Grappler.cs` hiçbir sahne ya da prefab'da kullanılmıyor (CLAUDE.md onu aktif sistemin parçası sayıyor). 
8. **Hareketli node bir adım geriden izlenir** ve hareketli dönen node test edilmedi (17 Kasım 2026, kapsam dışı bırakıldı). Kolun (`ArmVisual`) elinin node'un gerisinde kalıp kalmadığı gamepad turunda bakılacak.
9. **Çift kanca ile tek kanca farklı yerçekiminde** (25 ve 128.6): geçişte his farkı olabilir, gamepad testi söyler.
10. **Sallanırken dash yok (S3), zıplama yok (S9).** Kancadan çıkış yalnızca tetik. Zıplayarak bırakış 10 Aralık 2026'da denendi ve kaldırıldı.
11. **Yerde gevşek ip yalnızca sağ kolla** (`CheckGroundGrappleInput`); havada iki kol da atabilir.
12. **Gamepad ile denenmedi:** KY0–KY11 (hızlı sarkaç, S12 gevşek ip, sapan 55 × 0.3, zincir). Sayılar başlangıç tahmini; `feel-notlari.md`.

## Testler

EditMode: `SwingMathTests` (S5–S8), `SlingMathTests` (L6, L7), `SpiralDriveMathTests`, `SpiralReverseCounterTests`, `FullRotationTrackerTests`, `ArmShapeMathTests`, `ClockPendulumMathTests`, `ClockPulseMathTests`, `ClockAcidMathTests`, `PlayerStatsSanityTests` (sapan süresi fizik adımının katı, spiral motoru `CoreGravity`'den büyük, `Sling*` bantları), `SwingTutorialFlowTests`.

PlayMode: `SwingRulesTests` (S1–S5, S9, S10, S12, Z1, Z3), `SlingshotRulesTests` (L1–L7), `MovingNodeRulesTests` (M1–M10), `SpiralNodeRulesTests` (SP1–SP8), `FlowerNodeRulesTests`, `SwingTutorialTests`, ayrıca `DashRulesTests` (D2, Z2) ve `AirEntryRulesTests` (H1, H2). Hangi kural hangi testte: [`../kanca-yeniden-yazim-plani.md`](../kanca-yeniden-yazim-plani.md) sonundaki tablo. Kurallar: [`../bozulmamali-davranislar.md`](../bozulmamali-davranislar.md).
