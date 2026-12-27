# Kamera yenilemesi: hareketi çerçeveleyen kamera (KM)

*Kararlar: 2026-12-27 (kullanıcı, mockup üzerinden). Uygulama: Sonnet oturumu, aşağıdaki KM görevleri. Canlı karşılaştırma: `docs/ui-research/kamera/index.html` (`.claude/launch.json` → `ui-research`, `http://localhost:8765/kamera/`).*

> **Uygulayan için:** Görevler birbirinden ayrı biter. Editor kullanıcının canlı oturumu: Play Mode'a girip çıkmadan ve prefab/sahne kaydetmeden önce sor. `.unity` elle yazılmaz. Commit yok, kullanıcı isteyene kadar.

## Sorun

| # | Bulgu | Yer | Kanıt |
|---|---|---|---|
| 1 | Sapan fırlatılırken takip hedefi oyuncuya ışınlanıyor; composer lookahead'i (smoothing 0) bunu dev hız sanıp kamerayı tek karede ters yöne atıyor | `CameraController.SnapToTarget`, `SlingshotState.StartLaunch` | Kod okundu; sıçrama modelde 3,6–6,4 birim |
| 2 | Sallanırken kamera oyuncuyu kovalıyor, node'a yalnız 0,3 ağırlıkla bakıyor | `CameraController.UpdateFollowTarget` | Kod okundu |
| 3 | Kodun öne bakışı ve hızla artan takibi ölü: `targetRigidbody.linearVelocity` kinematik + `MovePosition` gövdede hep 0 | `CameraController.cs:341` | Kod + editörde ölçüm |
| 4 | Dört yumuşatma üst üste (lerp, composer damping, dead zone, confiner) | `CameraController`, `PlayerCamera` | Kod okundu |
| 5 | Confiner `SlowingDistance` kare başına ilerliyor (`t³+0.05`, deltaTime yok): hız monitöre bağlı | `CinemachineConfiner2D` | Paket kaynağı okundu |
| 6 | Aynı odada yeniden doğunca kamera oturtulmuyor (`SnapToRespawnRoom` erken dönüyor) | `RespawnManager.cs` | Kod okundu |
| 7 | Spiral zoom tam confiner kilit sınırına kadar gidiyor | `SpiralCameraMath` | Kod okundu |
| 8 | Sarsıntının ayarı yok | – | Kod okundu |
| 9 | ~~Oda 3, 13, 33, 65'in kamera bölgesi devreye girmiyor~~ Yanlış çıktı, bkz. KM7 | OyunSirasi | Play Mode (3 ve 65) |

## Kararlar (kullanıcı)

- Sallanırken **node ve yay çerçevelenir** (tek node, zincir, çift kanca).
- **Sapanın varışı** önden gösterilir.
- **Sıradaki hedefe çekim** bölgesi eklenir.
- **Sarsıntı ayarı** %0–100, varsayılan **%50**.
- **Sakin kamera** ayarı, varsayılan kapalı.
- Oda geçişi **0,6 sn** (bugün 1).
- Yakınlık farkı: **yalnız en sert 6 geçiş** düzeltilir.
- **Zemin kilidi ve yön kilidi YOK.** Gösterimleri görüp istemedi; "iyileştirme" diye geri ekleme.

## Hedef dışı

Hıza göre zoom, genel parallax/arka plan değişikliği, sağ stick'le bakma, spiral kamerasının hissini değiştirmek (kullanıcı onaylı: 1.1 / 0.7 / 1.5), 43 dar odada yatay kilit, komşular arasındaki geri kalan zoom farkları.

## Yaklaşımlar

- **A. Cinemachine ayarlarını oynamak** (damping, lookahead kapatmak): en az kod; ama node/sapan hedefi arasında hız sürekliliği yine yok, confiner'ın kare bağımlılığı kalır.
- **B. Tek yay, saf hesap (seçilen):** bütün takip tek test edilebilir yapıda; Cinemachine yalnız konumu uygular, blend ve sarsıntı onda kalır.
- **C. Cinemachine'i bırakmak:** çerçeve kameraları, tutorial kameraları ve sarsıntı yeniden yazılır; kazancı yok.

B'nin riski iki kamera yolunun bir süre yan yana durması. Bilerek: kullanıcı aynı odada karşılaştıracak; eski yol ancak onaydan sonra silinir (KM9).

## Tasarım

`CameraController` dışa açık arayüzünü korur (`ICameraTransitionHandler`, `Instance`, `RegisterOverride`/`UnregisterOverride`, `ShakeImpulse`). Çerçeve kameraları (`FrameArea`) ve tutorial kameraları değişmez.

**`Player/CameraRig.cs`** (saf C#, `UnityEngine` matematik tipleri dışında bağımlılık yok): durum (konum, hız, süzülmüş hız, node ağırlığı, güvenli alan) + `Step(in CameraRigInput, dt)` + `Snap(pos)`. Girdi: oyuncunun **interpolasyonlu** `transform.position`'ı, `PlayerController.Velocity`, node odağı, sapan varışı, çekim noktası ve ağırlığı, ortho, en-boy, oda sınırı, sakin mod.

Her adımda, sırayla (referans: `docs/ui-research/kamera/kamera.js`, `NewCam.update`, `free: true` yolu):

1. **Serbest takip.** Hız dash ve gerilmede `MaxRun`'a kırpılır, `fT` ile süzülür. Hedef = oyuncu + süzülmüş hız × `fk`, eksen başına en çok `fcap`. Aşağı doğru `fallV`'den hızlıyken ek pay `fallK`, sınır `fallCap`. Hedef ±`dx`, ±`dy` serbest penceresiyle izlenir.
2. **Node çerçevesi.** Odak x = lerp(node.x, oyuncu.x, `px`); y = lerp(node.y − ipBoyu × 0,55, oyuncu.y, `py`). Çift kancada iki node'un ortası. Ters yerçekiminde ip payı `GravitySign` ile aynalanır. Ağırlık tutununca `wIn`, bırakınca `wOut` ile değişir; bırakışta son odak saklanır, böylece zincirde kamera geri dönmez.
3. **Sapan.** Gerilmede ve fırlatışta hedef = varış + yön × (4, 2); yay süresi `aimT`.
4. **Çekim.** Bölgedeyken hedef noktaya `focusWeight` kadar kayar, giriş/çıkış 0,45 sn üstel.
5. **Sakin mod.** Öne bakış yok; oyuncu ±6 × ±3,5 birimlik pencerede gezerken kamera durur. Node ve sapan aynı.
6. **Oda sınırı** hedefe eksen eksen uygulanır; oda görüşten darsa yalnız **o eksen** ortalanır (21:9 kilidi böyle çözülür).
7. **Kritik sönümlü yay** (`Tx`, `Ty`; hızlı düşüşte `fallT`), üstel tam çözüm: kare hızından bağımsız.
8. **Güvenli alan.** Oyuncu yarı görüşün `lim` kadarını aşamaz (sapanda `limAim`); sonra oda sınırı son kez.

**Oyuncu dışında bir nokta (dürbün hazırlığı, 2026-12-27).** Kullanıcı sonradan dürbün ekleyecek: kamera karakterden bağımsız kayacak. Bu yüzden rig'in takip noktası girdiden gelir, oyuncunun konumu rig'in içine gömülmez; güvenli alan (adım 8) da takip noktasına göre çalışır ve kapatılabilir. Takip noktası değişince yay kesilmez, konum ve hız sürekli kalır. Dürbünün kendisi (giriş, durum, arayüz) bu planda **yok**.

`dt = 0` iken konum değişmez. Hit-stop'ta (`HitStopEvents.IsActive`, `timeScale` değişmez) yay sürer: sapanda kamera bu sırada varışa yaklaşır.

**Başlangıç değerleri** (yeni `CameraFeelSO`, `Player/SO/`; model üzerinde bulundu, **gamepad'le denenmedi**):

| Alan | Değer | Alan | Değer |
|---|---|---|---|
| `Tx` / `Ty` | 0,4 / 0,28 sn | `lim` / `limAim` | 0,68 / 0,85 |
| `fT`, `fk`, `fcap` | 0,5 sn, 0,24, 2 | `wIn` / `wOut` | 0,12 / 0,45 sn |
| `dx` / `dy` | 1,6 / 2,4 | `px` / `py` | 0,2 / 0,25 |
| `fallV`, `fallK`, `fallCap`, `fallT` | 6, 0,6, 9, 0,24 sn | `aimT` | 0,34 sn |

**Modelde bugünkü → yeni** (144 Hz, yaklaşık oyuncu fiziği, oyunda ölçülmedi):

| Hareket | Ort. kamera ivmesi | Kameranın yolu | Önünde görünen süre, en az |
|---|---|---|---|
| Tek node | 21,5 → 8,8 | 33 → 17 | 0,49 → 0,60 |
| Zincir | 47 → 28 | 53 → 45 | 0,67 → **0,51** |
| Çift kanca | 26 → 11 | 12 → 12 | 1,31 → 1,29 |
| Sapan | 1048 → 65 | 52 → 28 | 0,07 → 0,19 (varış 0,08 → 0,37 sn önce görünür) |
| Koş ve zıpla | 44 → 13 | 47 → 45 | 0,46 → 0,45 |
| Sağa sola | 35 → 16 | 11 → 11 | 0,47 → 0,49 |
| Yüksekten düşüş | 35 → **37** | 39 → **43** | 0,37 → **0,32** |

Düşüş ve zincir bilinen zayıf noktalar; KM10'da özellikle bakılır. Düşüş kötü hissedilirse önce `fallT` 0,24 → 0,2 (önü daha iyi görünür, kamera daha sert olur).

---

## KM1: Kameradaki bağımsız hatalar

**Dosyalar:** `Player/CameraController.cs`, `Death/RespawnManager.cs`, `Player/SpiralCameraMath.cs`, `Tests/EditMode/SpiralCameraMathTests.cs`, `Prefab/New/Managers/CameraManager.prefab`

- [ ] `OnSlingshotLaunch += SnapToTarget` aboneliğini ve `SnapToTarget`'ı kaldır. Olayın kendisi kalır (başka dinleyicisi var mı bak).
- [ ] Aynı odada respawn: `SnapToRespawnRoom` odayı değiştirmese de, iris kapalıyken `SnapToRoomBounds(oda.RoomBounds, nokta, …)` çağrılsın. `SnapToRoomBounds` oda override'larını siler; aynı odada `TransitionToRoom` çalışmadığı için oda override'ı **yeniden kaydedilmeli**, yoksa oda zoom'u kaybolur.
- [ ] `MaxOrthoInBounds` kilit sınırına 0,5 birim pay bıraksın; tabanın altına inmesin.
- [ ] `RoomTransitionCoordinator.transitionDuration` 1 → 0,6 (prefab). Oda geçiş titreşimi süresini buradan alabiliyor (`duration <= 0`); bak.

**Bitti:** derleme temiz, `SpiralCameraMathTests` ve `RoomTrackerTests` yeşil. Kontrol: oda zoom'u olan bir odada uzakta ölünce ekran açıldığında kamera yerinde ve zoom doğru.

## KM2: `CameraRig` hesabı ve testleri

**Dosyalar:** yeni `Player/CameraRig.cs`, `Player/CameraFeelSO.cs`, `Tests/EditMode/CameraRigTests.cs`

- [ ] Yukarıdaki 8 adım. Mevcut `SpiralCameraMath` / `CameraFraming` yardımcılarını yeniden kullan.
- [ ] Testler: 60 ve 240 Hz'de duran hedefe aynı yol (fark < 0,05 birim); duran oyuncuda kamera durur; oyuncu güvenli alandan çıkmaz (70 b/sn dahil); dar odada yalnız dar eksen ortalanır; tutunma ve bırakmada konum ve hız süreklidir; `dt = 0`'da değişmez; sakin modda pencere içinde kamera kıpırdamaz; ters yerçekiminde node çerçevesi aynalı; takip noktası oyuncudan başka bir yere alınıp geri verilince konum ve hız sürekli.

**Bitti:** derleme temiz, testler yeşil. Oyunda henüz bir şey değişmez.

## KM3: Yeni kamerayı bağla, eskisi anahtarla dursun

**Dosyalar:** `Player/CameraController.cs`

- [ ] `[SerializeField] bool useRig = true` + Editör'de çalışırken eski/yeni geçişi (menü ya da Inspector). Geçişte kamera sıçramaz: `Snap(şu anki konum)`.
- [ ] Rig açıkken çalışma anında: composer `Damping` 0, `Lookahead` kapalı, dead zone ve hard limit kapalı; kutu odada confiner kapalı (sınırı rig uygular). `RoomBounds` `BoxCollider2D` değilse (OyunSirasi'nda oda 3) confiner açık, `Damping` ve `SlowingDistance` 0. Eskiye dönünce sahnedeki değerler geri yüklenir; prefab değerleri değişmez.
- [ ] Girdi hızı `PlayerController.Velocity`. Sallanırken bu değer node'a göre; hareketli node'da `AnchorVelocity` eklenir.
- [ ] Oda/bölge odakları (`StaticPosition`, `TargetTransform`), `overrideZoom`, spiral odağı ve zoom'u bugünkü öncelikle rig'e hedef olarak girer. `overrideLookAhead` / `overrideFollowSpeed`'i açmış oda var mı ölç; yoksa rig yolunda yok say ve belgede belirt.
- [ ] `FinalizeTransition` ve `SnapToRoomBounds` rig'i o anki kamera konumuna oturtur, hızı sıfırlar: geçişten sonra ikinci kayma olmaz.

**Bitti:** derleme temiz; `DashRulesTests`, `SwingRulesTests`, `RoomTrackerTests`, `PenaltyFlowTests` yeşil. Birleştirmeden önce tam PlayMode paketi.

## KM4: Sapanın varışını kameraya bildir

**Dosyalar:** `Player/PlayerController.cs`, `Player/States/SlingshotState.cs`, `Player/SlingMath.cs`, `Tests/EditMode/SlingMathTests.cs`, `Tests/PlayMode/SlingshotRulesTests.cs`

- [ ] `PlayerController.SlingCameraTarget` ve birim yön `SlingCameraDirection` (`Vector2?`; `SpiralCameraAnchor` kalıbı). Gerilmede her adım yazılır (hareketli node), fırlatışta sabitlenir, `ExitState`'te ve `SpiralCameraAnchor`'ın temizlendiği respawn yolunda silinir.
- [ ] Varış = fırlatış konumu + yön × `SlingDashSpeed` × `SlingDashDuration`. Yolda zemin varsa ilk çarpma noktasına kısalt (`GroundLayerMask`, oyuncu genişliğinde cast).
- [ ] Sapanın hareketi, süresi ve hızı **değişmez**.

**Bitti:** hesap testi + "sapandan sonra ve gerilmede vazgeçince hedef boş" kuralı yeşil.

## KM5: Sarsıntı ve sakin kamera ayarı

**Dosyalar:** `Player/GameplaySettingsSO.cs`, `Player/CameraController.cs`, `Tests/EditMode/GameplaySettingsTests.cs`

- [ ] `CameraShake` (0–1, varsayılan 0,5) ve `CalmCamera` (varsayılan kapalı): PlayerPrefs + `Changed`, mevcut ayarların kalıbı; `ResetCache`'e ekle.
- [ ] Şiddet tek yerde, `TriggerShake`'te çarpılır; 0'da impulse hiç üretilmez. Dash, sapan, ölüm ve kavanoz buradan geçiyor.
- [ ] **Arayüz bu görevde yok:** Options ekranı henüz yok. İki satır ON8'e (gameplay sekmesi) eklenir; o zamana kadar değerler Editör'den denenir.

**Bitti:** ayar testleri yeşil, varsayılanlar doğru.

## KM6: Sıradaki hedefe çekim bölgeleri

Özellik kodda hazır: `CameraOverrideZone` + `PlayerAndTransform` + `focusWeight`. Yalnız node tutmazken etkili. Ölçüm (`docs/ui-research/kamera/odalar/olcumler.md`) sonrası öneri: **şimdilik hiçbir odaya konmaz.** 48 ve 34'te hedef ~25 birim dışarıda, çekim yetmiyor; 65'te gerek yok; 41'de fark en çok 1,2 birim; 79'da fark 4,2'ye kadar, 13 boyu azaltıyor; 9'un rotası belirsiz. KM10'da eksikliği hissedilen yere eklenir.

## KM7: Kamera bölgeleri

- Oda 3, 13, 33, 65: **dokunma.** İlk bulgu ("devreye girmiyor") yanlıştı: bölgeler oda dışındaki yıldızı çerçeveliyor. 3 ve 65 Play Mode'da doğrulandı; 13 ve 33 aynı düzende, denenmedi.
- [ ] Oda 48 (`RoomNew-20`): bölgenin çerçevesi boy 9 → 10,5, merkez (dünya) (2488,63, 613,65). Kadraj dışı hücre 49 → 0. **Geri alındı (2026-12-27):** odanın dışını gösteriyordu, boy yine 9.
- [ ] Oda 79 (`RoomNew-27`): `useRoomCameraOverride` açılır, prefab'daki 13 geçerli olur.

## KM8: En sert 6 yakınlık farkı

Dar odalar (87, 37, 32, 48) daha fazla açılamıyor; fark büyük komşuyu yakınlaştırarak azalır. Önce/sonra: `docs/ui-research/kamera/odalar.html`. **Kullanıcı 2026-12-27'de onayladı; yalnız prefab'lar kaydedilir, sahne kaydedilmez.**

| Oda | Bugün → öneri | Değer nerede | Fark |
|---|---|---|---|
| 44 (`RoomNew-16`) | 22 → 18 | sahne override | 87 ile 3,2 → 2,6; 37 ile 2,9 → 2,3 |
| 43 (`RoomNew-15`) | 10 → 12 | sahne override | 44 ile 2,2 → 1,5 |
| 33 (`RoomNew-28`) | 14 → 12,5 | prefab | 32 ile 2,2 → 2,0 |
| 47 (`RoomNew-19`) | 16 → 14 | prefab | 48 ile 2,1 → 1,9 |
| 38 (`RoomNew-10`) | 14,08 → 12 | sahne override | 87 ile 2,1 → 1,8 |

44'te 18 boyunda girişten `(27,12)` ve `(56,40)` node'ları görünmez; ikisi için en az 20,2 gerekir. 44, 43 ve 38'in OyunSirasi'ndaki override'larını kullanıcı 2026-12-27'de geri aldı; beş değer de sahnede geçerli. `NewScene` eski değerleri taşıyor.

## KM9: Eski yolu sil, belgeleri güncelle

KM10 onayından **sonra**: `useRig`, eski takip kodu, ölü alanlar (`lookAheadMultiplier`, `lookAheadLerpSpeed`, `speedNormalizationReference`, `swingFocusWeight`, `followLerpSpeed`), `HandleStaticZoom`, `SnapToRoomBounds` içindeki tekrar. `docs/systems/camera.md`, `room-transition.md`, `death-respawn.md`, `grapple.md` (sapanda "kamera hedefe atlar" ifadesi) ve `feel-notlari.md`. `spiral-kamera-plani.md`'nin 1. ve 2. kök nedeninin çalışmayan koda dayandığını not et.

## KM10: Kamera gamepad testi

Aynı odada eski/yeni arasında geçerek: tek node'da uzun sallanma; node zinciri (**önünü yeterince görüyor musun?**); çift kanca; dik ve çapraz sapan, sapanla duvara çarpma; koşu ve seri zıplama; yüksekten düşüş (**alttaki tehlike zamanında görünüyor mu?**); hareketli node; ters yerçekimi; spiral (eskisiyle aynı mı); 0,6 sn'lik oda geçişi; uzakta ölüp doğma; çerçeve bölgesine giriş çıkış; tutorial odaları.

## KM11: Ayar ve oda testi

Sarsıntı %0 / %50 / %100, sakin kamera açık/kapalı, çekim bölgeleri, değişen yakınlıklar.

## KM12: Karar noktası denetimi (Editör aracı)

Amaç: oyuncunun bir node'dan ya da platformdan göreceği alanı odayı oynamadan görmek.

- [ ] Seçili node, platform ya da noktada Scene görünümüne o odanın kamera boyuyla görülen alan çizilir (oda sınırına kırpılmış, 16:9). Etkin `CameraOverrideZone` varsa onun kadrajı kullanılır.
- [ ] Menzildeki node'lardan (`NodeDetector` yarıçapı 10) kadraj dışında kalanlar uyarı rengiyle işaretlenir; altta, düşüş yolunda kadraj dışındaki ilk zemin ya da diken de.
- [ ] Kadraj hesabı saf fonksiyonda ve EditMode testli; mevcut `CameraFraming`, `CameraController`'ın sınır hesabı ve oda denetimi yeniden kullanılır. Oyun kodunun davranışı değişmez.
- [ ] Uyarı bilgidir, hata değil: araç hangi node'un rotanın devamı olduğunu bilemez.

**Bitti:** derleme temiz, hesap testi yeşil; oda 48 ve 61'de çizilen alan oyun kamerası çekimiyle aynı.

## KM13: Kör düşüşler

Odalar (OyunSirasi `RoomId`): 61, 59, 77, 52, 85, 66, 24. **KM10'dan sonra**: bazıları yeni kamerayla düzelebilir.

- [ ] Her odaya KM12 ile yeniden bak; düzelmişse dokunma.
- [ ] Kalanlar için tek çözüm öner: kamera bölgesi, düşüşü yönlendiren yıldız ya da dikenin yeri. Önce/sonra çekimiyle **oda oda onay** al, prefab'da uygula.

## KM14: Oda tasarım kurallarına kamera ölçüleri

Dosya: `.claude/skills/seviye-tasarimi/references/olculer.md` (gerekiyorsa `plan-sablonu.md`'deki Kamera satırı). Bu dosyalarda commit edilmemiş başka değişiklikler var; yalnız ekle.

- [ ] Başlangıç önerileri, **KM10 sonrası kullanıcı onaylar**: komşu odaların kamera boyu farkı en çok 1,5 kat; sıradaki node ya da iniş yeri karar anında ekranda; düşüşte inilecek yer çarpmadan en az 0,4 sn önce görünür.
- [ ] Dürbün bu kuralların yerine geçmez: rota dürbünsüz okunmalı.

## KM15: Karar noktası denetimi testi

Üç odada node ve platform seç: çizilen alan oyundakiyle uyuşuyor mu, uyarılar işe yarıyor mu, yoksa fazla mı.

**Sıra:** KM1 → KM2 → KM3 → KM4 → KM10 → KM9. KM5 KM3'ten, KM6 KM3'ten sonra. KM7 ve KM8 bağımsız. KM11 en son. KM12 bağımsız (testi KM15); KM13 KM10 ve KM12'den, KM14 KM10'dan sonra.

## KM13 kararı (2026-12-27)

Kör düşüş odalarında değişiklik yapılmıyor. Yeni kamera çoğunu düzeltti; `RoomNew-88-Zar`, `RoomNew-80-Direk` ve `RoomNew-69-Yukari-Bedava` olduğu gibi kalıyor. Kullanıcı: birkaç seviyede böyle zorluklar olsun.

Kesin kural: kamera odanın dışını göstermez. Görüş açmak için oda sınırını aşan uzaklaştırma önerilmez.
