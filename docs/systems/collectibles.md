# Toplanabilirler, anahtarlar ve kapılar

*GDD §5.3, §6.2 "Toplanabilirler" ve "Diğer", §12 madde 4. Son kod doğrulaması: 2026-12-12 (yıldız parçası v2: silüet + dolu parça; önceki: 2026-12-11, yıldız toplanabilir; önceki: 2026-12-01, telli kapı; önceki: 2026-11-30, peri ve cam kavanoz; kavanoz geçirgen).*

## Tasarım niyeti

Toplanabilirler hareket setini ödüllendirir ve ek bir meydan okuma katmanı ekler: bazı yıldızlar yere basmadan tek nefeste toplanmalı, anahtar parçaları kapıları açar ya da kapatır, slingshot yenileyici havada ikinci bir slingshot imkânı verir. Checkpoint'ten sonra toplananlar ölünce kaybolur, checkpoint'e ulaşınca kalıcı olur. Yıldızın oyun içinde bir amacı yok ve olması da gerekmiyor: Celeste'in çilekleri gibi yalnızca ek meydan okuma (karar 2026-12-11, GDD §12 madde 4).

## Ortak çekirdek: `Collectible` + efekt bileşenleri

Her toplanabilir aynı `Collectible` bileşenini taşır. Ne yaptığı, yanındaki `CollectibleEffect` alt sınıflarından gelir (kompozisyon: bir objede birden fazla efekt olabilir).

- Oyuncu (`PlayerController`) trigger'a girince: görsel gizlenir (`hideVisualOnCollect`), collider kapanır, ses kanalına olay gider, bütün efektler `Apply` edilir, `OnCollected` olayı yayınlanır.
- **Ölüm ve checkpoint davranışı** (`resetOnDeath`, varsayılan açık):
  - Checkpoint kanalı (`TransformEventChannelSO`) yayınlandığında, toplanmış olanlar **kalıcı** (`IsCommitted`) olur.
  - Oyuncu öldüğünde (`PlayerHealth.OnDeath`), toplanmış ama kalıcı olmayanlar geri gelir.
  - Kapı geçişleri de checkpoint'i yayınladığı için pratikte "oda değiştirince kalıcı" demek ([`death-respawn.md`](death-respawn.md)).
- **Süreli yeniden doğma** (`respawnsAfterDelay`, `respawnDelay`): toplandıktan sonra kendiliğinden geri gelir. Ölünce de hemen geri gelir.

| Tür | Prefab | Efekt | Ayarlar |
|---|---|---|---|
| **Yıldız** | `Collectable-Star` | `CoinEffect`: `CollectibleInventorySO.AddCoin()` + `StarCollectEffect` | ölünce sıfırlanır |
| **Anahtar parçası** | `Collectable-Keyshard` | `KeyShardEffect`: yalnızca log; asıl iş `RoomKeyManager`'da | ölünce sıfırlanır |
| **Slingshot yenileyici (peri)** | `Fairy` (eski `Collectable-Slingshot` çileği) | `SlingshotRefillEffect`: `PlayerController.ResetSlingshot()` | süre ve ölümü `Fairy` yönetir, **3 sn'de yeniden doğar**; aşağıda "Peri ve cam kavanoz" |
| **Göz şekli (kozmetik)** | — | `EyeShapeCollectibleEffect`: `PlayerEyesController.SetEyeInsideShape` | **Hiçbir prefab ya da sahnede yok** |

Prefab'lar: `Assets/Prefab/New/Collectable/`.

## Envanter: `CollectibleInventorySO`

- `totalCoins` (kalıcı) + `sessionCoins` (son checkpoint'ten beri). Gösterilen sayı ikisinin toplamı.
- `CollectibleInventoryManager` checkpoint kanalında `Commit()`, ölümde `Revert()` çağırır. Sahne açılışında envanteri sıfırlar; **kalıcı kayıt (save) yok**, oyun her açılışta 0'dan başlar.
- **HUD sayacı (2026-11-09): `HudCounterPanel`** (`UI/Hud/`, NewScene `Managers/HudCounter`). İç içe iki şekil, ikisi bağımsız görünür (2026-11-14): sol-üst köşede mavi çeyrek daire (yarıçap 52 sanat pikseli, yalnızca yıldız ikonu (`hud_star`; alanın kod adı `pineappleIcon` kaldı) + sayı, `OnCoinsChanged`) ve onu saran koyu mavi dış halka (yarıçap 52–78, bulunulan odanın anahtarları). Overlay canvas'ta (CRT dışında, keskin) ve `UiPixelScale` ile tam sayı sanat pikseline sabit (1080p'de 4, 1440p'de 5, 720p'de 2).
  - **Karar: yıldız sayacı yalnızca yıldız toplanınca görünür** (ilk sürümde kalıcıydı; köşeyi sürekli kapattığı için değişti). Çeyrek daire köşeden büyüyerek gelir, `showSeconds` (2,5 sn, unscaled) sonra çekilir. **Anahtar şekli bağımsızdır ve o da olay güdümlüdür (kalıcı açık kalması köşeyi ve altındaki sayacı kapattığı için değişti):** `Room.OnRoomEntered`'da odada toplanmamış anahtar varsa (`RoomKeyManager`, oda 8, 11, 20) yay ile açılır, `keysIntroSeconds` (3 sn, unscaled) sonra çekilir; bu, oyuncuya "bu odada anahtar toplanacak" der. Anahtar toplanınca `showSeconds` (2,5 sn) yeniden açılır, toplananı boyar ve çekilir (kapanış zamanı hiç öne çekilmez: giriş bildirimi toplamayla kesilmez). Anahtarsız odada ve hepsi toplanmış odada girişte açılmaz. Anahtar toplamak yıldız sayacını açmaz. Ölünce toplananlar olay vermeden geri döndüğü için `PlayerHealth.OnDeath`'ten bir kare sonra yenilenir (görünmeden).
  - **Takip eden parçalar ve anahtar:** karakterin etrafında dönen parçalar yalnızca `AirborneCoinShardManager`'ın yıldız parçaları (oda 14, 15, 17, 26); onlar zaten ekranda görünür. Anahtarlar toplanınca görselleri kaybolur (`hideVisual`), takip etmezler; "kaç anahtar kaldı" bilgisi bu yüzden HUD'da. Anahtarlar da karakteri takip edecekse anahtar satırı kaldırılabilir (açık karar).
  - **Anahtar:** silüet ikon; toplanan boyalı (`hud_key`), eksik çıplak beton (`hud_key_used`). Odadaki tüm `RoomKeyManager`'ların anahtarları toplanır (oda 11'de iki yönetici var); en çok 3 gösterilir, fazlası uyarı verir. Yalnız anahtar varken köşede ortası boş halka görünür; halka sayacın arkasında çizilir. Anahtarlar halkanın ortasında, köşegen (45°) etrafında simetrik dizilir (`HudCounterPanel.KeyCenter(index, count)`).
  - **Hareket:** yıldız çeyrek dairesi köşeden, anahtar halkası yine köşeden, kendi başına büyüyüp küçülür (yay, unscaled); sayı değişince ikon ve yazı sıçrar, toplanan anahtar çakılır; odaya girince halka açılır ve anahtarlar sırayla gelir, süre sonunda halka köşeye çekilir. Boşta hareket bilerek yok (hızlı oyunda okunurluk).
  - **Karakter altındayken soluklaşır (2026-11-14):** karakterin ekran noktası çeyrek dairenin (52) ya da halkanın (78) yarıçapı + 14 sanat pikseli payın içine girince o şekil %30 saydamlığa iner (`HudCounterPanel.IsBehind`, ~0,12 sn), çıkınca geri döner. Neden: oda 10'dan 11'e düşerken karakter ekranın sol üstünde, halkanın bandında beliriyor. Değerler (`FadedAlpha`, `FadeMargin`) başlangıç önerisi, gamepad ile ayarlanır. Not: `CanvasGroup` alfası gölge/çerçeve/dolguyu ayrı ayrı soluklaştırdığı için soluk şekil biraz bulanık görünür; sorun olursa tek malzemeli (shader) şekle geçilir.
  - Eski `CollectibleUIController` ve `Coin UI` nesnesi (eski `Canvas`, Camera, CRT içinde) kapatıldı, silinmedi; script durur ama kullanılmıyor. `Canvas` içindeki `IrisTransition` ve `DialogueBubbleUI` olduğu gibi çalışıyor.

## "Tek nefeste" yıldız: `AirborneCoinShardManager`

Prefab: `StarPieceManager` (+ `Collectable-Star-Piece Variant` parçaları; parçalar `CoinEffect`'i kaldırır, sayılmazlar). Odalardaki örnek adları eski (`...Pineaplle...`) kalabilir.

**Parça sayısı değişken:** yıldız, `shards` listesinin uzunluğuna göre 10 yarım kola bölünerek kesilir (`StarSliceLayout`, EditMode testli). 5 parçaya kadar kesikler yalnızca vadilerden geçer (2 → 3+2 kol, 3 → 2+2+1); 6–10'da ilk `n−5` kol sırtından ikiye bölünür. İlk kesik yukarı-sol vadi, parçalar saat yönünde; hangi parçanın nerede durduğunu `shards` sırası seçer.

**Parçanın görünümü (v2, 2026-12-12):** her parça bütün yıldız boyunda çizilir, merkezi yıldızın merkezidir. Kendi dilimi dolu çıkartmadır (ince kâğıt kenar, folyo, sarı baskı, holo); dilim dışı %55 kâğıt rengi silüet ve kenar boyunca kesik mürekkep çizgisi. Collider merkezde ve boyu değişmedi. Bugün: oda 15 → 2, oda 14 ve 17 → 3, oda 26 → 4.

1. Hedef yıldız başta gizlidir. Parçalar havada toplanır ve toplanan her parça oyuncunun etrafında yörüngeye girer (`orbitRadius`, `orbitSpeed`) ve kendi etrafında döner (`orbitSpin`).
2. **Bütün parçalar toplanmadan yere basılırsa** parçalar kavis çizerek yerlerine uçar (`flybackDuration`), açıları da başa döner ve yeniden toplanabilir olur.
3. Bütün parçalar toplandıktan sonra ilk yere basışta her parça **hedef yıldızın merkezine** uçup açısı 0'a döner (`mergeFlyDuration`); uçuşun son %25'inde silüet solar (`ghostFadePortion`, `StarMergeMath`), dolu dilimler üst üste binip yıldızı tamamlar, "şap" diye yapışır (`snapDuration`), aynı karede parçalar kapanıp **hedef yıldız belirir** ve üstünden holo dalgası geçer. Sayaca giren yalnızca bu hedef yıldızdır, ve onu da ayrıca toplamak gerekir.
4. Ölünce, hedef yıldız kalıcı değilse bütün bulmaca başa döner.
5. Hedef yıldız zaten toplanmış ya da kalıcıysa yönetici `Start`'ta kendini kapatır.

"Yere basmak" = `PlayerController.IsGrounded`, yani FSM state'i değil, fiziksel zemin sensörü (`KinematicPhysicsHandler`). Kancada sallanırken ya da yere çok yakın tırmanırken sensör zemini görürse bu da yere basmak sayılır. Tek yönlü platformlar da zemindir.

## Yıldızın görünümü ve geri bildirimi

Plan ve seçim: [`../yildiz-toplanabilir-plani.md`](../yildiz-toplanabilir-plani.md) (mockup Y4 holografik sticker).

- **Görsel:** `Visual` (`StickerShine`) → `Face` (tek quad, `RockTheGame/StarSticker`, `Material/Collectible/M_StarSticker`): mürekkep halka, kâğıt kenar, gümüşi folyo, basılı sarı yıldız, holo parıltı. Parça silüeti aynı shader'da (`_SlicePaperWidth`, `_GhostAlpha`, `_GhostLine`, `_GhostDash`, `_GhostGap`; `_GhostFade`'i `StickerShine` yazar). Parıltı tipi malzemede (`_ShineType`: bant, glitter, tarama).
- **Parıltı ekran hızına bağlı** (dünya hızı − kamera hızı, `HoloShineMath`); dururken hafif süzülür. Hit-stop'ta donar.
- **Toplama (`StarCollectEffect`):** parıltılar (`FairyFx`), titreşim; bütün yıldızda ayrıca büyüyüp kaybolan kopya ve sayaca uçan damlalar. Hit-stop yok.
- **Ayarlar:** `Collectible/SO/StarStickerSettings.asset`; titreşim `Assets/Vibration/StarVibrationSettings.asset`. Hepsi başlangıç önerisi, gamepad testiyle doğrulanmadı.
- **Boy ve toplama alanı:** görsel ≈ 1,6–1,7 birim; yıldızın toplama alanı ananastaki gibi ≈ 1 × 1, parçalarınki 1,6 × 1,6.
- **Ses** (`Assets/Audio/SO/Star/`, klipler ve kaynaklar `Assets/Audio/SFX/Star/SOURCE.txt`, hepsi 2D, CC0): toplama ve birleşme Gem Sparkle (ayrı cue), parça notası Glass Ping (toplanma sırasıyla majör pentatonik tırmanır, `StarNoteMath`), "şap" Bubble Pop, geri uçuş harp glissando. Yıldız ve parça prefab'larında `Collectible.collectSoundCue` bilerek boş (o yol 3D çalıp kısıyor). Kulakla ayarlanmadı.

## Peri ve cam kavanoz

Tasarım: [`../superpowers/specs/2026-11-29-fairy-jar-design.md`](../superpowers/specs/2026-11-29-fairy-jar-design.md). Kurallar J1–J5: [`../bozulmamali-davranislar.md`](../bozulmamali-davranislar.md). Ayarlar `Collectible/SO/FairySettings.asset` (`FairySettingsSO`); değerler gamepad testine kadar doğrulanmadı.

- **`Fairy`** aynı objedeki `Collectible` + `SlingshotRefillEffect` üstüne kurulur. Collectible'ın `respawnsAfterDelay` ve `resetOnDeath` alanları kapalıdır: süreyi ve ölümü `Fairy` yönetir, canlandırmak için `ForceReset()` çağırır. Durumlar: `InJar` → `Flying` → `Live` (yerçekimiyle kırıldı) ya da `Gone` (dash ile kırıldı). Yalnızca `Live` toplanabilir (collider her karede bu kurala göre düzeltilir).
  - Hareket: `Orbit` (hedef etrafında yarıçap + açısal hız) ya da `Hover` (hedefin yanında süzülme). Hedef bir `Transform`, hareketli node'u da izler. Hedef yoksa peri olduğu yerde süzülür. Matematik saf: `FairyMotionMath` (EditMode testli).
  - Serbest peri toplanınca `RespawnDelay` sonra canlanır, ölünce hemen canlanır.
  - `Release(target, spent)`: kavanoz kırılınca çağrılır. `spent` (dash ile kırıldı, hak zaten verildi) ise peri hedefe **gitmez**: toplanamaz hâlde `FlyAwayDistance` (6) yukarı uçar, `FlightDuration` boyunca solar ve `Gone` olur; kendiliğinden dönmez, yalnızca kavanoz sıfırlanınca (ölüm, ceza) içine döner (2026-11-30, geliştirici kararı). Yerçekimiyle kırılınca hedefine uçar ve vardığında canlıdır (toplanabilir, toplanınca `RespawnDelay` sonra orada yeniden belirir).
- **`FairyJar`** trigger bir `BoxCollider2D`'dir ve `Default` katmanında durur; peri çocuğudur. Oyuncunun zemin, duvar ve kanca engeli sorguları yalnızca `Ground`/`OneWay`'e bakar. Proje `queriesHitTriggers` açık olduğu için kavanoz `Ground`'a konursa trigger olsa da oyuncuyu durdurur.
  - **Dash ile kırılma:** tarama `PlayerController.BeforeMove`'da, oyuncunun bu adımda süpüreceği kutuyla (`SwapBlockSweep.ForPlayer`) yapılır; değiyorsa collider hareket çözülmeden kapanır, dash kesilmez. Hak hemen yenilenir, hit-stop bir sonraki fizik adımında istenir (aynı adımda istenirse `OnPauseStarted` hızı Move'dan önce sıfırlıyor ve dash bir adım kaybediyordu). Kavanoza değerken ondan uzağa atılan dash kırmaz.
  - **Dash'siz temas:** oyuncu kavanozun içinden geçer (ölüm kafaları gibi); kavanoz kırılmaz, hak vermez. Kavanoz kanca görüş hattını da artık kesmez.
  - **Sallanma (`FairyJarSwing` + `FairyJarRope`, 2026-11-30):** zincir Verlet ipi. İçinden geçen oyuncu kavanozu iter (ölüm kafası kalıbı, `DeathBurstMath.HeadPush`, `JarPushInterval` aralıkla), değdiği zincir noktalarını kendi hızına doğru sürükler; dash'te itme yok. Kavanozun hareketini yalnızca tavan uçlarına olan ip boyu sınırlar: tek zincirde sarkaç, V'de bir ip gevşeyip kavanoz kalkar ve geri iner. İpin ara noktaları kavanozu çekmez, onu izler. Asılı kavanozun konumu (collider dahil) ipin ucunu izler, `Intact` görseli sapmaya göre eğilir (`JarTiltPerUnit`, `MaxJarTilt`). Sapma `MaxSwingOffset` ile sınırlı. Bölge çevrilince zincir kopmaz (FJB1): `FairyJar.RopeDriven` açıkken kavanoz ipte bölgenin yeni yerçekimiyle düşer (sapma sınırı kalkar), `FairyJar.MoveFalling` yol üstünde yüzey bulursa orada kırar; ip ancak kırılınca (dash ya da yüzey) ayrılır, tavandan sarkar ve durulur. İp yüzeye ulaştırmıyorsa kavanoz ipte asılı kalır. Düşen kavanoz ve sarkan ip her adımda bölgenin güncel yönünü okur (`FairyJar.GravityDirectionNow`, FJB2): kırıldıktan sonraki çevirmeler de ipi döndürür. İp noktaları kavanozun `surfaceMask` yüzeylerinden geçmez (`FairyJarRope.ResolveCollisions`, `RopeSurfaceRadius`, `RopeSurfaceFriction`; FJB3). Zincirsiz kavanoz eski kinematik düşüşle düşer. Ölüm / ceza sıfırlamasında (`FairyJar.WasReset`) dinlenme pozuna döner, hit-stop'ta donar. V'de ikinci ip çizgisi ilk `LineRenderer`'ın oyunda oluşturulan kopyasıdır. Ayarlar `FairySettingsSO` "Zincir ve sallanma" ve "Oyuncu itmesi". Testler: `FairyJarRopeTests` (EditMode).
  - **Ses (FJS1, 2026-11-30):** `FairyJarAudioSettingsSO` (`Assets/Audio/SO/FairyJar/`), ortak çalma yolu `FairyJarAudio.Play` (klipsiz cue sessiz; 2D/uzam kodda, cue'ların kendi `is3D`'si kapalı, uzamlı çalınca blend 0.5, min 10, max 30). Dash ile kırılma: `FairyJar-Break` 2D, bir fizik adımı sonra `FairyJar-SlingshotRefill` imzası 2D (hit-stop isteğiyle aynı satır). Düşüp yüzeyde kırılma: kırılma uzamlı + `FairyJar-Thump`, imza yok; havada kırılma kırılma × `midAirBreakVolume`. Zincir kopması `FairyJar-ChainSnap`, içinden geçme `FairyJar-Touch` (`FairyJarSwing` itmesinde, `touchMinSpeed` altında sessiz, `touchCooldown`, ses hızla `FairyJarAudio.TouchVolume`). Peri: canlı çıkış `Fairy-Freed`, varış `Fairy-Arrive`, dash sonrası uçup gitme `Fairy-FlyAway` (2D, × 0.4), toplama imza + `Fairy-CollectPop` (2D; Fairy prefab'ındaki `Collectible.collectSoundCue` bu yüzden boş), yeniden doğma `Fairy-Respawn`. Sıfırlamada ses yok. Klipler `Assets/Audio/SFX/FairyJar/` (CC0: OpenGameArt cam kırılması, Kenney Impact / Interface / RPG, VCSL vibrafon ve harp; kaynaklar `SOURCE.txt`, üretici `tools/audio/generate_fairyjar_sfx.py`, dinleme sayfası `docs/ui-research/fairy-jar/sesler.html`). Tonal cue'lar `Notes` mixer grubunda, pitch 1–1. **Boncuk tıkı (FJS4):** `FairyJarSwing` asılı kavanozun, kavanozsuz ipte her ipin serbest ucunun yatay dönüşlerini izler (`SwingTurnTracker`); dönüşten önceki tepe hız `beadMinSpeed` üstündeyse `FairyJar-Bead` (C7) çalar, ses `FairyJarAudio.BeadVolume`, perde renk sırasıyla `beadSemitones` (A6, C7, E7), sarkan ipte +`looseBeadSemitones`. Kavanoz başına `NoteGate` (80 ms, 2 ses), zincir ekranda değilse sessiz. **Parıltı (FJS4):** canlı, toplanmamış ve ekranda görünen peri `twinkleInterval` aralıkla `Fairy-Twinkle` (D7) çalar, perde `NoteSequencer` yürüyüşüyle `twinkleSemitones` (A6–G7); bütün periler için ortak `NoteGate` (2 ses); ölçekli zaman, tutorial donmasında susar.
  - **Titreşim (FJH1, 2026-11-30):** `FairyVibrationSettingsSO` (`Assets/Vibration/FairyVibrationSettings.asset`; eski `PlatformVibrationSettingsSO.FairyJarBreakProfile` buraya taşındı). Dash ile kırılma `jarDashBreak` (0.15 sn, sol 0.75→0.6→0, sağ 1→0.7→0; dash titreşiminden güçlü). `HapticManager` 2026-11-30'dan beri üst üste binen titreşimleri motor başına en büyüğü alarak birleştirir (`RumbleMixer`) ve ölçeksiz zamanla ilerler: zaman durması (oda 6 tutorial'ı) titreşimi dondurmaz. Canlı peri toplama `fairyCollect` (0.12 sn, sağda çift tık). Düşüp yüzeyde kırılma `jarFallImpact` (0.14 sn, sol 0.35), oyuncuya mesafeyle `impactNear` 3 → `impactFar` 10 birimde sıfıra iner; havada kırılma titreşmez. İçinden geçme `jarTouch` varsayılan kapalı (süre 0, açılırsa `touchCooldown`). Zincir, parçalar, perinin uçuşu ve ölüm/ceza sıfırlaması titreşmez. Testler: `FairyVibrationTests`. Testler: `FairyJarAudioTests`.
  - **Yerçekimi:** kavanoz `zone` alanındaki ya da `Start`'ta konumunu içeren `GravityZone`'un `Flipped` olayını dinler (ölüm sıfırlaması yayınlamaz). Zincirsiz kavanozda zincir kopar (oyuncuyu itmez; zincirli kavanoz için yukarıdaki "Sallanma"), kavanoz `JarFallGravity` / `JarMaxFallSpeed` ile kinematik düşer, `surfaceMask` (+ üstüne düşülen `oneWayMask`) yüzeyine değince kırılır; `maxFallDistance` sonra havada kırılır. Hit-stop sırasında durur. Hak yenilenmez, peri canlı uçar.
  - **Sıfırlama:** `PlayerHealth.OnDeath` (uyuyan oda dahil) ve multiplayer cezası (`RoomStateReset.ResetRoom`) kavanozu asılı hâline, periyi içine döndürür.
  - `Broken(jar, byDash)` olayı oda 6 tutorial'ına gider.
- **Zincir, level tasarımı için (`FairyJarChain`, 2026-11-30):** kavanozun kökünde. Zincirin tavan uçları odaya göre saklanır, kavanoz ucu kavanozun kapağıdır (`attachOffset`).
  - Kavanozu Scene'de taşıyınca zincir onu canlı izler.
  - **Otomatik** (`autoAttach`, varsayılan açık): her taşımada tavan yeniden bulunur. `Single` düz yukarı, `V` iki yana `vAngleDeg` (30°) açıyla, kavanoz ortada. Tavan bulunamazsa eski uçlar kalır.
  - **Elle:** Scene'de turuncu uç noktalarını sürüklemek otomatiği kapatır; uçlar sabit kalır, zincir kavanozu izler. Inspector'daki **"Tavana bağla: tek zincir / V"** butonları tavanı bulup otomatiği yeniden açar.
  - Tavanı bulmak sahnede güvenilir. Oda prefab'ı ekran dışında açılınca tilemap tavanı aynı oluşmayabiliyor (yerçekimi test odasında böyle oldu); butonu sahnede kullan.
  - Çizgi bir `LineRenderer`, kavanoza göre yerel saklanır (prefab ile sahne örneği arasında override üretmez). Boncuklu görsel aynı çizginin üstünde shader'la çizilir (aşağıda).
  - Titreşim: `PlatformVibrationSettingsSO.FairyJarBreakProfile` (yalnızca dash ile kırılınca).
- **Görsel (2026-11-30, Z2 + J2 + P5; plan [`../peri-kavanoz-gorsel-plani.md`](../peri-kavanoz-gorsel-plani.md)):** hepsi `Assets/Shader/` altında SDF shader, doku yok; materyaller `Assets/Material/FairyJar/`.
  - Kavanoz (`Intact/Glass`, `FairyJarGlass`): tek quad, silüet + Ben-Day teal noktalar + kırmızı/teal kayık kontur + parlama + sarı kapak. Kırılınca `Broken` particle'ı (`FairyJarShard`) 12 cam parçası ve `LidPiece` kapağı saçar; zemin katmanına çarpıp seker, solar.
  - Zincir (`Chain`, `FairyJarBeadChain`): `LineRenderer` `textureMode = Tile` (uv.x = birim uzunluk), genişlik 0.4 = boncuk dış çapı (2× boy ile), `numCornerVertices = 4` (V köşesinde miter boncukları eğiyordu; köşe yelpazesi mürekkep düğüm olarak çizilir). Kırılma ve kopmada zincir artık kapanmaz, tavanda sarkar (boncuk saçma 2026-11-30'da kaldırıldı).
  - Peri (`Fairy.prefab` → `Visual`): `Body` (`FairyBody`, order 10) perinin üstünde; ışık `LightScreen` (screen, order 8) + `LightTint` (ince sarı + pembe kayık çizgi, order 9), ikisi de `FairyComicLight`. Hepsi `SpriteRenderer`, `Fairy.SetAlpha` ışığı da soldurur. Sıra: zincir 6 < cam 7 < ışık 8–9 < peri 10.
- **Boy (2026-11-30):** `FairyJar.prefab` kökü 2× (collider de: kutu dünyada 1.6 × 2.0, dash gördüğün cama değer). Serbest perinin yalnızca görseli 2×; periler toplama yarıçapını korur (0.4; kavanozdaki perinin yerel yarıçapı bu yüzden 0.2). Zincir de aynı oranda. Parça ve efekt boyları `FairySettingsSO.FxSizeScale` (1.45) ile çarpılır; toplama halkası hariç. Boy, oyundaki kamera (en az ortho 12) ölçeğinde onaylandı. Efektler `VFX` sorting katmanında (oyuncunun önünde).
- **Juice (2026-11-30; [`../superpowers/specs/2026-11-30-fairy-jar-juice-design.md`](../superpowers/specs/2026-11-30-fairy-jar-juice-design.md)):** yalnızca görsel, kuralları değiştirmez. `FairyJarJuice` (kavanoz kökü) ve `FairyJuice` (peri kökü, yalnızca `Visual` çocuğunu oynatır); küçük efektler `FairyFx` (havuzlu sprite, `RockTheGame/FairyFx`, hit-stop'ta donar). Ayarlar `FairySettingsSO` "Juice" başlıkları; efekt malzemesi boşsa efekt çizilmez.
  - Kavanozda: peri düzensiz atılır, kavanoz sallanınca geride kalır ve cama çarpar. İçinden geçince cam ezilip yaylanır + 3 parıltı. Kanat iki poz / 12 fps (`_FlapFps`), cam çizgisi 8 fps titrer (`_Boil`).
  - Dash: `CrackHold` boyunca çatlak karesi (`_Crack`), sonra dash yönünde konide 6 büyük + 14 küçük parça + parıltılar, ek kamera itmesi. Parçalar bölgenin yerçekimine göre düşer.
  - Yerçekimiyle: düşerken cam uzar; yüzeyde toz + yüzeyden dışarı yelpaze parçalar.
  - Hak onayı (dash ve peri toplama): damlalar oyuncuya akar, eller büyür (`ArmVisual.Punch`), gövde parlar (`PlayerColorController.FlashOnce`). Hak yine anında verilir.
  - Serbest peri: uçuşta yıldız izi (dash sonrası uzayarak gider), boşta yörünge görseli nefes alır, oyuncu yaklaşınca hoplar; toplanınca hayalet + halka + yıldızlar; doğmadan 0.5 sn önce yıldızlar toplanır, sonra 0 → 1.2 → 1.
  - Ölüm / ceza sıfırlamasında efekt yok, yalnızca temizlik.
- **Test odası:** `RoomNew-FairyTest` (id 105, `TestRooms` sahnesinde x −1400; `LevelBootstrapper.startingRoom` bu oda). A: yerden dash'le kırılan tek zincirli kavanoz; B: V zincir, zıpla + dash; C: yerçekimi bölgesinde asılı kavanoz, çevirme node'unda bir tur → zincir kopar, kavanoz tavana düşer, peri node'a uçar; D: serbest periler (yörünge ve süzülme); E: asit (ölünce kavanozlar geri gelir). Zincir uçları elle verildi (`autoAttach` kapalı).

## Anahtar ve kapılar

### `RoomKeyManager`

- Bir anahtar parçası listesini (`Collectible`) ve bir `RoomDoor`'u bağlar.
- Bütün parçalar toplanınca kapıya bir eylem uygular: `Open`, `Close` ya da `Toggle` (`KeyActionType`). Yani anahtarlar kapı açabildiği gibi kapatabilir de (GDD: "açar ya da kapatır").
- Ölünce: parçaların hepsi kalıcı değilse kapı eylemden önceki hâline döner; parçalar da `Collectible` kuralıyla geri gelir.
- **Eylem gecikmelidir (2026-12-01):** son parça toplanınca eylem, pena kapıya uçarken `DoorVisualSettingsSO.pickFlightSeconds` (başlangıç 0,4 sn, mesafeden bağımsız) bekler (`IsActionPending`). Ölçekli zaman; hit-stop'ta durur. Uçuş sırasında ölünce parçalar kaydedildiyse eylem hemen uygulanır, kaydedilmediyse iptal. Bekleyen yönetici kapanırsa (uyku) eylem hemen uygulanır; ceza sıfırlaması iptal eder. `visualSettings` boşsa gecikme yoktur. Testler: PlayMode `DoorKeyDelayTests`.

### `RoomDoor` + `DoorJuicyVisual`

- `RoomDoor`: `Open()`/`Close()`, collider'ı kapatıp açar (`disableColliderOnOpen`), ses kanalına olay gönderir, `OnOpened`/`OnClosed` olaylarını yayınlar. Başlangıç durumu `startOpen`.
- `DoorJuicyVisual`: kapının hareketi (DOTween). Ölçek tween'i yoktur (collider aynı objede). Kapanma yerine oturunca `OnImpact`; sessiz sıfırlamada (`RoomDoor.IsSilentChange`) yayınlanmaz.
- **Görünüm "Teller ve Pena" (2026-12-01; [`../superpowers/specs/2026-11-30-door-strings-design.md`](../superpowers/specs/2026-11-30-door-strings-design.md)):** `Door` → `Strings` (`DoorStringsVisual`) döşenen koyu gövde, iki köprü ve `LineRenderer` telleri oyun başında kurar, `Square`'i izler; `Square`'in sprite'ı kapalıdır. Aynı görsel Scene görünümünde de çizilir (kaydedilmeyen `_Strings` önizlemesi, bütün teller sağlam); Scene'de üst üste binen kapılarda anahtarlı olan üsttedir, penaların üstüne telinin renginde, kaydedilmeyen ve tıklanamayan bir kopya çizilir (kayıtlı renderer beyaz kalır, rengi oyunda alır). EditMode testi `DoorStringsPreviewTests`. **Renkli telin bir penası vardır, kağıt telin yoktur:** anahtarlı kapıda pena sayısı kadar renkli tel (sıra: açan, toggle, kapatan yöneticiler), toplanan penanın teli kopar; anahtarsız ve açık başlayan kapıda 3 hiç kopmayan kağıt tel (9, 10, 21); anahtarsız ve kapalı başlayanda tek kalın kağıt tel, kapı açılınca kopar (17). Durum `IsCollected` / `IsOpen`'dan okunur; oda uyanınca animasyonsuz. Kopmada ve çarpmada titreşim (`snapRumble`, `slamRumble`). Ayarlar `Assets/Material/Door/DoorVisualSettings.asset`, sprite'lar `Assets/Sprites/Door/`. His gamepad'de denenmedi.
- Kapıyı anahtarlardan başka şeyler de açabilir: oda 17'de bir dönen node, `RotationEventTrigger` üzerinden `Open`'ı çağırıyor ([`grapple.md`](grapple.md)). Bu yolla açılan bir kapı ölünce kapanmaz.

## Kod

- `Collectible/Collectible.cs`, `CollectibleEffect.cs` + dört efekt
- `Collectible/Fairy.cs`, `FairyMotionMath.cs`, `FairyJar.cs`, `FairyJarFallMath.cs`, `FairySettingsSO.cs`
- `Collectible/CollectibleInventorySO.cs`, `CollectibleInventoryManager.cs`, `CollectibleUIController.cs`
- `Collectible/AirborneCoinShardManager.cs`, `RoomKeyManager.cs`
- `Collectible/StarSliceLayout.cs`, `StarMergeMath.cs`, `HoloShineMath.cs`, `StickerShine.cs`, `StarCollectEffect.cs`, `StarStickerSettingsSO.cs`, `StarVibrationSettingsSO.cs`
- `Door/RoomDoor.cs`, `Door/DoorJuicyVisual.cs`, `Door/DoorStringsVisual.cs`, `Door/DoorStringMath.cs`, `Door/DoorVisualSettingsSO.cs`
- `Player/Visual/PlayerEyesController.cs` (göz şekli)

## Bilinen kenar durumlar ve GDD ile farklar

1. **Kozmetik göz şekli oyunda yok.** GDD §6.2 listeliyor; efekt sınıfı yazılmış ama hiçbir prefab ya da sahne kullanmıyor. Kullanılsa bile ölümde ya da oturumlar arasında saklanmıyor.
2. **Yıldızın amacı yok, bilerek** (GDD §12.4, karar 2026-12-11). `TotalCoins`'i yalnızca sayaç arayüzü ve iki log satırı okuyor. Save sistemi olmadığı için oturumdan oturuma da taşınmıyor.
3. **Ölüm sıfırlaması `IResettable` kullanmıyor.** Toplanabilirler, anahtar yöneticisi, parça yöneticisi ve envanter `PlayerHealth.OnDeath`'i kendileri dinliyor. Hepsi `FindFirstObjectByType<PlayerHealth>()` ile bağlanıyor ve ölüm anında (iris kapanmadan) çalışıyor. Ayrıntı: [`death-respawn.md`](death-respawn.md) madde 2.
4. **Serbest peri her zaman yeniden doğuyor.** 3 sn sonra aynı yerde (hedefinin etrafında) tekrar alınabilir; aynı noktada döngü kurulabilir. Kavanozdaki peri ise kavanoz kırılmadan alınamaz ve kırılan kavanoz ölene kadar geri gelmez.
5. **`KeyShardEffect` boş.** Parçanın anahtar olduğunu bildiren şey efekt değil, parçanın bir `RoomKeyManager` listesinde olması.
6. **Kapı ilk durumu collider'ın kendi durumuna güveniyor.** `startOpen: false` iken `Awake`'teki `Close()` erken döner (`IsOpen` zaten false) ve collider'a dokunmaz. Kapalı başlaması gereken bir kapının collider'ı prefab'da kapalı bırakılırsa kapı açık davranır.
7. **Multiplayer cezası odayı "ilk giriş" hâline döndürür.** Ceza ölüm değil (`OnDeath` yok) ve anahtarlar checkpoint ile kalıcı olmuş olabilir. `PenaltyHandler`, `RoomStateReset.ResetRoom` ile hedef odayı ve ayrılınan odayı sıfırlar: `RoomKeyManager.ResetForRoomReentry()` her anahtarda `Collectible.ForceReset()` (kalıcılığı da kaldırır) çağırır ve kapıyı `RoomDoor.ResetToInitial()` ile `startOpen` durumuna, sessiz döndürür. `RoomStateReset` ayrıca **açık başlayıp odaya girince arkandan kapanan** kapıları (`RoomDoor.StartsOpen`: oda 9, 10, 21) yeniden açar: oda 9'un kapısı oda 8'in kapısıyla aynı geçitte durur, 9 → 8 cezasında kapalı kalınca oda 8'in anahtarları kapısını açsa da yol tıkalı kalıyordu (24 Kasım playtest). Yıldız ve kapalı başlayıp anahtarsız açılan kapılar (oda 17) sıfırlanmaz. Tasarım: [`../multiplayer-ceza-kapi-ve-platform-plani.md`](../multiplayer-ceza-kapi-ve-platform-plani.md).
