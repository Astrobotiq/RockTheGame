# Kamera

*Son kod doğrulaması: 2026-12-27 (KM9: eski takip yolu ve ölü alanlar silindi; derleme, EditMode 2228/2228, PlayMode kamera ile ilgili 8 sınıf 128/128, Play Mode ölçümü temizlik öncesiyle aynı. Önceki: KM5: sarsıntı ve sakin kamera ayarı; derleme, `GameplaySettingsTests`, `CameraRigTests`, PlayMode `DashRulesTests` ve `ModeSelectScreenTests`; gamepad yok. KM3–KM4: yeni kamera `CameraRig` bağlandı, eski yol anahtarla duruyor; derleme, EditMode, ilgili PlayMode testleri, Play Mode ölçümü; gamepad yok. Önceki: KM1: sapanda takip hedefi ışınlanmıyor, aynı odada respawn snap'i, spiral kilit payı, geçiş 0,6 sn; derleme ve `SpiralCameraMathTests`, PlayMode ve gamepad yok; önceki: 2026-12-26, confiner sınırı, Cinemachine kodu Unity dışında çalıştırılarak; önceki: 2026-12-07 spiral kamerası: derleme, EditMode testleri; önceki: 2026-12-01 sarsıntı, Play Mode ölçümü). Gamepad: yeni kamera denendi ve onaylandı (KM10, 2026-12-27).*

## Tasarım niyeti

Kamera oyuncuyu hızına göre öne bakarak takip eder; oda sınırında durur. Bazı yerlerde oyuncular hazırlıksız yakalandığı için (ör. oda 4'ün dikenli dikey boşluğu, hareketli kare) kamera **elle konmuş bir çerçeveye** geçer ve tehlikenin bütün yolunu gösterir. Çerçeve yalnızca oyuncuların gerçekten takıldığı yerlere elle konur, toplu uygulanmaz. Plan ve gerekçe: [`../kamera-cerceve-plani.md`](../kamera-cerceve-plani.md).

## Nasıl çalışır

Plan ve değerlerin gerekçesi: [`../kamera-yenileme-plani.md`](../kamera-yenileme-plani.md). Tek kamera yolu var (eski takip KM9'da silindi).

`CameraController` (`Player/`), `cameraFollowTarget` Transform'unu sürer; konumu yalnız `CameraRig` (saf C#, `Player/`) hesaplar, ayarlar `Player/SO/CameraFeel.asset`. `cameraFeel` atanmamışsa hata loglanır ve `CameraFeelSO` kod varsayılanlarıyla çalışılır.

- **Cinemachine'in rolü:** `Awake` composer'da `Damping` 0 yapar, lookahead, dead zone ve hard limit'i kapatır; confiner'da `Damping` ve `SlowingDistance` 0'dır (çalışma anında; prefab değerleri değişmez). Kutu odada (`BoxCollider2D`) confiner kapalıdır, sınırı rig uygular ve dar eksen tek başına ortalanır; diğer şekillerde confiner açıktır. Sarsıntı, `FrameArea` ve tutorial kameraları rig'den bağımsızdır.
- **Takip:** öne bakış (tavanlı), geniş serbest pencere, hızlı düşüşte aşağı bakış, node'da ipe göre kadraj, sapan varışı. Bileşenler ve değerler planda.
- **Odaklar:** spiral, `StaticPosition`, `TargetTransform` sabit odaktır (serbest pencere ve öne bakış yok). `PlayerAndTransform` çekim olarak girer (node tutarken bastırılır).
- **Zoom:** `minOrthoSize` (prefab'da 12; kod varsayılanı 8) ya da oda/bölge `cameraSize`, `zoomLerpSpeed` ile lerp; rig'den önce uygulanır.
- **Sapan:** `PlayerController.SlingCameraTarget` / `SlingCameraDirection` gerilmede her adım yazılır (zemine kadar kısaltılmış varış), fırlatışta sabitlenir, durumdan çıkışta ve respawn'da silinir.
- **Serbest pencere:** oyuncu pencerenin içinde yer değiştirdiğinde kamera yerinde kalır; aynı noktada duran oyuncunun kadrajı geldiği yöne göre yatayda 1,6, dikeyde 2,4 birime kadar farklı olabilir.
- **Sakin kamera** (`GameplaySettingsSO.CalmCamera`, varsayılan kapalı): rig'in `Calm` girdisi; öne bakış yerine oyuncunun etrafında pencere (`CalmWindow`). Oyun sırasında açılıp kapanınca kamera bulunduğu yerden devam eder. Sabit odakları etkilemez. Menü satırı henüz yok; editörden Play Mode'da `Rock The Game > Kamera: sakin kamera aç - kapat`.
- **Oda geçişi:** `PrepareForTransition` → `PanAndZoomCameraAsync` → `FinalizeTransition`; ışınlamada `SnapToRoomBounds`. İkisi de rig'i kamera konumuna oturtur ve hızı sıfırlar. Pan süresi 0,6 sn (`CameraManager.prefab`, `RoomTransitionCoordinator.transitionDuration`). Ayrıntı: oda/geçiş sistemi.
- **Override sağlayıcıları:** `ICameraOverrideProvider` (`Priority`, `IsActive`, `Settings`, `FrameSpace`). Aktifler arasından en yüksek öncelik seçilir. İki tür var: `Room` (oda geneli, öncelik 0, `RegisterOverride` ile) ve `CameraOverrideZone` (bölge, `IPositionCameraOverride`).
- **Ölçüm** (OyunSirasi, 60 kare/sn, sarsıntı kapalı, yapay girdi; KM9 öncesindeki eski takip → bugünkü kamera): sapanda en büyük kare kayması 1,04 → 0,86 birim; 5 sn sallanmada kameranın yolu 34,5 → 19,6 birim (en büyük kare 0,28 → 0,38); oda geçişi sonrası kayma ≤0,06 → 0.

## Bölgeler (`CameraOverrideZone`)

- Trigger olayı değil **konum**: `CameraController.LateUpdate` her karede kayıtlı bölgelere oyuncunun `transform.position`'ını sorar (`Collider2D.OverlapPoint`). Bölge `OnEnable`'da kaydolur (sahne açılışında kamera hazır değilse `Start`'ta tekrar dener), `OnDisable`'da çıkar; uyuyan odanın bölgesi pasiftir.
- **Çıkış payı:** `exitMargin` (1 birim). İçerideyken oyuncu collider'dan bu kadardan fazla uzaklaşana kadar aktif kalır; sınırda zıplamak kamerayı ileri geri çekmez. Karar `CameraZoneMath.IsActive` (saf, EditMode testli).
- Oda geçişi ve ışınlama yalnızca `Room` override'larını temizler; bölgeler kayıtlı kalır, oyuncu bölgenin içinde başlarsa override çalışır.
- Collider yalnızca alan tanımıdır (trigger, çarpışma yok).

## `FrameArea` odak tipi

`CameraOverrideSettings`: `frame` (bölge transform'una göre yerel `Rect`), `framePadding` (1), `blendTime` (0.35 sn, blend'in tamamı). Kamera merkezi çerçevenin merkezi, ortho boyu `max(h/2, w/2/aspect) + padding` (`CameraFraming.Fit`, EditMode testli). `overrideZoom` açıksa elle girilen `cameraSize` kazanır. Sabit kamera olduğu için takip yok. Dönen bölgede çerçeve eksen hizalı sınır kutusuna indirgenir.

**Ayrı çerçeve kamerası:** Çerçeve, oyuncu kamerasından ayrı, sabit bir `CinemachineCamera`'dır (composer ve confiner yok; `CameraController` çalışma anında iki tane yaratır, `FrameCamera_0/1`). Bölge aktifken önceliği 10'a çıkar; geçişi (konum + ortho boyu) **Cinemachine Brain** `EaseInOut` blend'iyle yapar, süre `blendTime` (Brain'in `DefaultBlend`'i her geçişten hemen önce ayarlanır; çıkışta bırakılan bölgenin süresi). Böylece:

- Kamera takibe takılmadan **tam çerçevenin** merkezine ve boyuna oturur.
- Confiner'a hiç dokunulmaz. (Önceki sürüm confiner'ı açıp kapıyordu: confiner uzantısı composer'dan *sonra* kamerayı çeker, composer bunu görmez; kapatınca kamera tek karede 1–4 birim sıçrıyordu. 2026-11-15 ölçümü.)
- Oyuncu kamerası altta normal takibe devam eder (çerçeveyi atlayarak bir sonraki override'ı kullanır); çıkış blend'i güncel bir kameraya yapılır.
- İki çerçeve bölgesi arası geçiş de blend'lenir (iki kamera dönüşümlü kullanılır).
- Çerçeve odadan büyük olabilir: oda sınırı yalnızca oyuncu kamerasına uygulanır. Oda sınırı dışında kalan alanda komşu oda uyuyorsa orası boş görünür; çerçeve yazılırken kontrol edilir.
- Hit sarsıntısı (`CinemachineImpulseListener`) çerçeve kameralarına da kopyalanır.

**Oda geçişi / ışınlama:** `PrepareForTransition` çerçeve kamerasını kesip bırakır (pan, şu an ekranda görünen boyla başlar). `SnapToRoomBounds` kesip bırakır ve bir bayrak koyar; bir sonraki `LateUpdate`'te oyuncu çerçeve bölgesindeyse çerçeve kamerası blend'siz (kesme) devreye girer (oda o anda henüz uyuyor olabileceği için hemen değil).

## Spiral kamerası

Spiral node'da oyuncu çapanın etrafında sürekli döndüğü için oyuncuyu kovalayan kamera da daire çiziyordu. Spiral motoru çalışırken (`SwingingState.DriveSpiral`, hop evresinde değil) kamera **dönüş dairesini çerçeveler**. Plan ve gerekçe: [`../spiral-kamera-plani.md`](../spiral-kamera-plani.md).

- **Sinyal:** `PlayerController.SpiralCameraAnchor` (`Vector2?`) ve `SpiralCameraRadius` (ip uzunluğu). `DriveSpiral` her adımda yazar (hareketli node'da güncel), `StopSpiralFeedback` (durumdan çıkış, çift kancaya geçiş) ve `OnStartRespawn` temizler.
- **Odak:** çapa. Daire görüşün kısa yarı kenarına sığmıyorsa oyuncu kenar payı içinde kalacak kadar oyuncuya kayar (`SpiralCameraMath.Focus`).
- **Takip:** spiral sabit odaktır; rig'de öne bakış ve serbest pencere uygulanmaz.
- **Zoom:** `max(taban, min(max(taban × spiralMinZoomFactor, sığdırma), odaMax))`; taban `NormalOrthoSize` (oda zoom override'ı dahil). Sığdırma: daire (yarıçap + `spiralFrameMargin`) ekranın kısa kenarının en fazla `spiralScreenFill` kadarı. `odaMax`: confiner şeklinin eksen hizalı kutusu, `min(h/2, w/2/aspect) − 0.5` (kilit payı, aşağıda "Bilinen kenar durumlar"; sonuç yine tabanın altına inmez); kutu olmayan collider'da ayrıca görüş köşeleri `OverlapPoint` ile denenip küçültülür (bugün bütün odalar `BoxCollider2D`). Geçiş mevcut `zoomLerpSpeed` ile.
- **Öncelik:** yalnızca aktif override yoksa ya da odak tipi `Player` ise. Oda/bölge odakları ve `FrameArea` çerçeve kamerası kazanır.
- **Değerler** (`CameraController`, başlangıç, gamepad'le denenmedi): `spiralScreenFill` 0.7, `spiralMinZoomFactor` 1.1, `spiralFrameMargin` 1.5. Saf hesap `SpiralCameraMath` (EditMode testli).

## Sarsıntı

Ölüm, dash ve slingshot sarsıntıları `CameraController`'daki tek `CinemachineImpulseSource`'tan çıkar. Tipi **`Uniform`** (`Prefab/New/Managers/CameraManager.prefab`): her odada aynı güçte hissedilir. `Propagating`/`Dissipating` yapılmamalı: sarsıntı sabit duran `CameraManager` objesinden yayılır ve ondan uzak odalarda zayıflayıp kaybolur (2026-12-01 ölçümü).

En büyük kayma verilen `velocity` büyüklüğüne yaklaşık eşittir (1 ≈ 1 birim): ölüm 0,3 (`DeathBurstSettings.shakeForce`), dash 0,5 (`PlayerStats.DashImpactMultiplier`), slingshot 1 (`SlingshotState`, normalize yön). Değerler gamepad ile denenmeli.

Oyuncunun ayarı `GameplaySettingsSO.CameraShake` (0–1, **varsayılan 0,5**: yukarıdaki güçler varsayılanda yarıya iner) yalnız `TriggerShake`'te çarpılır; 0'da impulse hiç üretilmez. Menü satırı henüz yok (`TASKS.md` ON8); editörden `Rock The Game > Kamera: sarsıntı 0 - 50 - 100`.

## Editörde

- Gizmo: çerçeve (sarı), kameranın göstereceği 16:9 alan (cyan), oda sınırı (gri). Kamera görüşü oda sınırını aşıyorsa turuncu: hata değil, bilgi; taşan yerde uyuyan oda/boşluk olmasın.
- Sahne tutamacı: `CameraOverrideZoneEditor` (`Editor/`), sarı kutuyu sürükle (`BoxBoundsHandle`).
- "Çerçeveyi tehlikeye sığdır": seçilen `PlatformController`'ın hareket yolu (`MovementStrategy.TryGetPathBounds`) + platform boyutu + tetik alanı çerçeveye yazılır.

## Kullanılan yerler

- **Oda 4, `CameraFrame_SpikeShaft`** (`RoomNew-4 Variant.prefab`, oda kökünün çocuğu, öncelik 10): dikey boşluğun girişi (kırılan platformlar, y≈30) ile üst çıkış (y≈48) arası, x 149.5–163.5; çerçeve = tetik alanı. `Square`'in yolu (x 161.43, y 36.4–45.4), duvardaki diken (x≈159, y 41–43) ve boşluk çerçevenin içinde. Ortho boy 10.25, merkez (156.5, 38.75). Görüş oda sınırını yatayda ve üstte aşıyor (oda 23 birim genişlikte; normal 8 boyda bile görüş 28 geniş); görüşe giren tek başka oda `RoomNew-5` ve o komşu (aktif).
- **Oda 8, oda geneli zoom** (`NewScene.unity` içindeki oda örneği, `Room` override, `cameraSize` 14.08; önceki 12): 16:9'da görüş oda genişliğine eşit, girişte üç pena ve sağdaki kapı birlikte görünür; oyuncu penayı alınca kapıya ne olduğunu görür. Daha dar en-boy oranında (ör. 16:10) girişte kapı kadraj dışında kalır. 2026-12-05 Play Mode görüntüsüyle doğrulandı.

- **Claude'un odaları (45–99), oda geneli zoom** (2026-12-26, plan ve ölçüm `docs/kamera-plani.html`): prefab'larda `Room` override. 50, 64, 75, 99 = 11.5; 61 = 13; 46, 52, 54, 65, 66, 83, 84 = 13.5; 70, 73 = 14; 59, 63 = 14.5; 57, 58, 67, 86, 87 = 15.5; 81 = 16.5; 85 = 17; 53, 56 = 18; 97 = 8.5. 83, 84 ve 87'nin OyunSirasi'daki kopyaları aynalanmıştır, prefab'dan almaz; değerleri sahnede. Hesaplandı, oynanarak denenmedi.
- **Oda 60, `KameraCercevesi-SolBaca`** (`DynamicContent` altında): sol bacadaki düşüş; çerçeve oda enini (46) kaplar, boy 12.94.

## Bilinen kenar durumlar

- **Boy oda sınırından küçük olmalı.** Boy ≥ `min(yükseklik/2, genişlik/2/en-boy)` olursa (eşitlik dahil) Cinemachine confiner'ın çözümü boş kalır ve kamera **iki eksende de** oda ortasına kilitlenir; geniş odada oyuncu ekrandan çıkar. 24 birim yüksek odada boy 12 bu yüzden bozuktu. Yarım birim pay bırak. 16:9'dan geniş ekranda 44–46 birim enindeki odalar da bu sınıra girer.

- **Respawn:** iris kapalıyken kamera her zaman `SnapToRoomBounds` ile respawn noktasına ve oda zoom'una oturur (aynı odada da; oda override'ı geri kaydedilir). Checkpoint çerçeve bölgesindeyse çerçeve kamerası blend'siz devreye girer.
- Brain'in `DefaultBlend`'i çalışma anında değiştirilir (sahnede `Cut` kalır); `PlayerCamera` dışında başka sanal kamera eklenirse bu hesaba katılmalı.
- `blendTime`, `exitMargin`, `framePadding` hissiyat değerleridir: başlangıç 0.35 / 1 / 1, gamepad ile denenmeli.
