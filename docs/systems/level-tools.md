# Oda kurma araçları

*Son kod doğrulaması: 2026-12-27 (KM12: karar noktası denetimi; derleme, `DecisionPointMathTests`, oda 48 ve 61 Play Mode karşılaştırması; çizim ve prefab düzenleme gözle denenmedi. 2026-12-17 SZ7: DikenCebi kuralı; 2026-12-14: palette Bauhaus grupları).*

## Tasarım niyeti

Bir odayı 3–4 saatte değil 1–2 saatte kurmak: test döngüsünü, yerleştirmeyi ve bitirme kontrolünü hızlandıran editör araçları. Zemin boyamaya dokunmaz. Plan: [`../oda-kurma-araclari-plani.md`](../oda-kurma-araclari-plani.md).

Ortak kurallar: build'e hiçbir şey girmez; menü kökü `Rock The Game/Oda araçları/…`; sahneyi değiştiren her işlem tek `Undo` adımıdır; hiçbir araç sahneyi ya da prefab'ı kaydetmez.

## Nokta hangi odada

`RoomGraph.FindContaining(shapes, p) -> int?` (saf, EditMode testli). Ek alanlar dahildir; hiçbir odada değilse `null`. İki odanın dikişindeki nokta, liste sırasından bağımsız olarak **küçük kimlikli** odaya düşer. Editör araçları bunu kullanır.

Oyun içindeki `RoomManager.FindRoomAt` ayrı bir kuraldır (noktanın en derinde olduğu oda); bkz. aşağıdaki kenar durum.

## Buradan oyna (OA1)

| Yol | Başlangıç noktası |
|---|---|
| Scene view sağ tık → `Rock The Game/Oda araçları/Buradan oyna` | Sağ tıklanan nokta |
| Aynı menü → `Seçili checkpoint'ten oyna` | Seçili `Checkpoint`'in konumu |
| **Shift+P** (Scene view odakta) | Seçili checkpoint varsa o, yoksa imleç |

Menüde iki satırdan biri soluktur: checkpoint seçiliyse "Buradan oyna", değilse "Seçili checkpoint'ten oyna". Kısayol `Edit > Shortcuts`'tan değiştirilebilir.

- Nokta hiçbir odada değilse Play'e girilmez, konsola uyarı yazılır. Açık sahnede `LevelBootstrapper` yoksa, prefab düzenleme açıksa ya da derleme hatası varsa da aynı.
- Oyuncu o noktada, o oda güncel olarak başlar; kamera noktaya oturur.
- Ölünce aynı noktaya dönülür. Oyuncu yeni bir checkpoint'e dokununca (ya da başka odaya geçince) normal kural devam eder.
- Sahne değişmez, kaydedilmez.

Nasıl çalışır: `PlayFromHere` noktayı `SessionState`'e yazar (`LevelBootstrapper.EditorStartPosKey`); `LevelBootstrapper.SetupLevel` bir kez okuyup siler, odayı noktadan seçer ve respawn için Play boyunca yaşayan gizli bir `EditorSpawnPoint` objesi verir. Seviye Başlatıcı'nın oda ▶ düğmesi bu anahtarı temizler. Runtime tarafındaki kısım `#if UNITY_EDITOR` içindedir.

Kod: `Editor/PlayFromHere.cs`, `Editor/PlayFromHereLogic.cs`, `LevelChange/LevelBootstrapper.cs`, `LevelChange/RoomGraph.cs`. Testler: `Assets/Tests/EditMode/LevelTools/`.

## Kanca menzili dairesi (OA3)

| Ne | Nasıl görünür |
|---|---|
| Node seç | Node'un etrafında menzil dairesi (kobalt, kesik çizgi) ve soluk dolgu |
| Scene view overlay'i **Kanca menzili** → `Tüm node menzilleri` | Görünümün **ortasındaki** odanın bütün node'ları; daireleri kesişen (uzaklık ≤ 2 × yarıçap) çiftler ince çizgiyle bağlanır |

- Overlay'de yarıçap, kaynağı (sahnedeki oyuncu ya da Player prefab'ı), oda kimliği ve node sayısı yazar. Overlay gizlenmişse Scene view'un Overlay menüsünden açılır.
- Yarıçap tek kaynaktan okunur: `NodeDetector.DetectionRadius` (sahnede 10).
- Node = `NodeDetector`'ın node katmanında, açık ve aktif collider'ı olan obje. Prefab kökü seçiliyse çocuklarındaki node'lar da çizilir; oda (ya da oda taşıyan bir kök) seçiliyse çizilmez.
- Prefab düzenleme modunda ve Play Mode'da da çizer. Sahneye yazmaz.

**Daire ile oyundaki yakalama arasındaki fark:**

- Detektör node'un collider'ı menzile **değdiğinde** yakalar: merkezden ölçülen gerçek mesafe yarıçap + collider yarıçapıdır (bugünkü node'larda 0,5–1 birim fazlası). Daire ve bağlantı çizgisi yalnız `DetectionRadius`'u gösterir.
- Koni (stick yönü) ve görüş engeli hesaba katılmaz; daire "en fazla nereden" sorusunun cevabıdır ([`grapple.md`](grapple.md) → Hedef seçimi).

Kod: `Editor/NodeRangeGizmos.cs`, `Editor/NodeRangeMath.cs`. Testler: `Assets/Tests/EditMode/LevelTools/NodeRangeMathTests.cs`.

## Karar noktası denetimi (KM12)

Oyuncunun bir node'dan ya da platformdan göreceği alanı odayı oynamadan gösterir. Scene view overlay'i **Karar noktası**:

| Düğme | Ne yapar |
|---|---|
| `Göster` | Çizimi açar/kapatır (varsayılan kapalı) |
| `İmleci izle` | Seçim yerine imlecin altı: node'a 1 birimden yakınsa o node, değilse altındaki ilk zeminin üstünde duran oyuncu |
| `İp boyu` | Node'da asılı oyuncunun ip boyu (varsayılan 8) |

- `İmleci izle` kapalıyken seçili node ya da platform kullanılır. Tilemap'te tek platform seçilemediği için zemin üstü noktalar imleçle denetlenir.
- Cam göbeği dikdörtgen kameranın alanıdır (16:9). Kırmızı: menzilde (`DetectionRadius`) olup kadraj dışında kalan node ve düşüş çizgisinde kadraj dışında kalan ilk zemin ya da diken.
- Kadraj `CameraRig` ile hesaplanır (node çerçevesi ya da duran oyuncu), oda sınırına eksen eksen kenetlenir; odanın override'ı ya da noktayı içeren `CameraOverrideZone` varsa o kullanılır.
- Uyarı bilgidir, hata değil: araç hangi node'un rotanın devamı olduğunu bilmez.
- Hiçbir şeye yazmaz.

**Oyunla farkı** (2026-12-27): oda 48'de duran oyuncu ve 3 node'da merkez farkı ≤0,01 birim, ortho aynı. Oda 61'de duran iki noktada oyun kamerası 0,97 birim yukarıdaydı: oyuncu checkpoint'ten 1 birim indi, kamera serbest pencere yüzünden yerinde kaldı ([`camera.md`](camera.md)). Araç oturmuş, ortalanmış kadrajı çizer.

Yaklaşık kaldığı yerler: hızla gelen oyuncunun öne bakışı ve sapan varışı hesaba katılmaz; kutu olmayan ya da birden çok alanlı odada sınır, noktanın alanıdır.

Kod: `Editor/DecisionPointGizmos.cs`, `Editor/DecisionPointMath.cs`. Testler: `Assets/Tests/EditMode/DecisionPointMathTests.cs`.

## Mekanik paleti (OA5)

`Rock The Game/Oda araçları/Mekanik paleti`: `Assets/Prefab/New/` altındaki mekanik prefab'ları küçük resimleriyle, tıklayınca odaya konur. Pencere yuvalanabilir (dock).

- Gruplar, bu sırayla: `Node`, `Platforms`, `Death`, `Collectable`, `Clock`, `Clockwork`, `Door`, `Gravity`, **Bauhaus blokları** (`Bauhaus/Platform`), **Bauhaus arka plan** (`Bauhaus/Background`); alt klasörler dahil. Listede olmayan klasörler (`Room`, `VFX`, `UI`, …) ve `Prefab/New` kökündeki dosyalar görünmez.
- Yalnız iki Bauhaus grubu başlığından açılıp kapanır (`EditorPrefs`); arka plan (84 şekil) kapalı başlar. Arama yazılıyken hepsi açıktır.
- Üstte arama kutusu (prefab adı). En üstte son kullanılan 8 prefab (`EditorPrefs`, makineye özel).
- Tık: prefab, Scene view'un **ortasındaki** noktaya (x, y yarım birime yuvarlanır), o noktayı içeren odanın `DynamicContent`'i altına (yoksa oda kökü) bağlantılı prefab örneği olarak konur ve seçilir. Tek `Undo` adımı; sahne kaydedilmez.
- **Oda prefab'ı düzenlenirken** (prefab modu) açık prefab'ın içine koyar: kökte `Room` varsa hedef onun `DynamicContent`'i (yoksa oda kökü). `RoomManager` aranmaz; nokta o odanın sınırı (`Room.Shape`) dışındaysa koymaz.
- Nokta hiçbir odada değilse, Play sırasında ya da açık prefab'ın kökü `Room` değilse koymaz; pencerede ve konsolda uyarır.
- Araç prefab'ı kaydetmez. Prefab modunda **Auto Save** açıksa Unity prefab'ı kendisi kaydeder.
- Palet sahneye çizim yapmaz.
- Küçük resim `AssetPreview`'dan gelir: görünüşünü çalışırken kuran prefab'larda (bazı node ve platformlar) resim boş ya da çok küçük kalır; adı ve ipucundaki yol yeterli.
- `FairyJar` yerleştirilip geri alınınca sahne "kaydedilmemiş" görünebilir: zincirini çizen `FairyJarChain` kendini değişmiş işaretliyor. Obje kalmaz.

Başka araçlar için: `MechanicPalette.Place(prefab, nokta, out error)` aynı kuralla yerleştirir. Saf kısım `MechanicPaletteCatalog`: `Group`, `Folders`, `SnapToHalf`, `PushRecent`, `Matches`.

Kod: `Editor/MechanicPalette.cs`, `Editor/MechanicPaletteCatalog.cs`. Testler: `Assets/Tests/EditMode/LevelTools/MechanicPaletteCatalogTests.cs`.

## Mekanik damgaları (OA7)

Sık kurulan bir düzeneği (ör. anahtarlar + yönetici + kapı, node zinciri) bir kez seçip kaydet, sonra paletten tek tıkla koy.

**Kaydetme:** Hiyerarşide objeleri seç → sağ tık `Rock The Game/Oda araçları/Damga olarak kaydet` (üst menüde de aynı ad) → ad yaz → `Kaydet`. Damga `Assets/Prefab/New/LevelDesign/Stamps/<ad>.prefab` olur (klasör ilk kayıtta oluşur); aynı ad varsa üzerine yazmadan önce sorar.

- Objeler seçimin sınır kutusunun merkezine göre konumlarıyla yazılır. İç prefab bağlantıları ve seçimdeki objelerin birbirine referansları korunur.
- Sahne ve seçim değişmez.
- **Oda prefab'ı düzenlenirken** de aynı yolla kaydedilir: yalnız damga asset'i yazılır, açık prefab değişmez, kaydedilmez ve kirli görünmez. Kökü `Room` olmayan prefab'da reddedilir.
- **Karo (tilemap) içeriği damgalanmaz:** seçimdeki karo katmanı (`Grid`, ya da prefab örneği olmayan `Tilemap` taşıyan obje) atlanır, pencerede yazar. Mekanik prefab'ının kendi karosu (ör. `SwapBlockPair`) kalır.
- **Uyarılar** (pencerede ve kayıttan sonra konsolda): seçim dışındaki bir sahne objesine referans (ör. `RoomKeyManager.door`, `CircularMovementStrategy.centerTransform`) kopyada boş kalır; seçimde `Room` varsa.

**Koyma:** Palette en alttaki **Damgalar** grubu. Paletin kuralıyla konur (Scene view ortası, yarım birim, odanın `DynamicContent`'i; oda prefab'ı açıkken de), sonra dış kabuk açılır: objeler odada sıradan prefab örnekleri olarak kalır ve seçilir, boş kök silinir. Tek `Undo` adımı. Damgayı sonradan değiştirmek ya da silmek eski odaları etkilemez.

- Yarım birime yuvarlanan damganın merkezidir: merkez yarım birim ızgarasına denk gelmiyorsa objeler çeyrek birim kayık durabilir.
- Damga koymadan önce sahne çizimi (önizleme) yoktur.

Kod: `Editor/MechanicStamps.cs`, `Editor/MechanicPaletteCatalog.cs`. Testler: `Assets/Tests/EditMode/LevelTools/MechanicStampsTests.cs`, `MechanicPaletteCatalogTests.cs`.

## Oda denetimi: içerik kontrolleri (OA13)

Menü yeri değişmedi: `Rock The Game/Oda bağlantılarını denetle`. Bağlantı kurallarına ([`room-transition.md`](room-transition.md)) şu uyarılar eklendi. Denetim sahneyi yalnız okur; "düzelt" eylemi yoktur. Uyarılı odalar Scene view'da kırmızı görünür.

| Kind | Ne zaman uyarır | Uyarmaz |
|---|---|---|
| `AnahtarBağsız` | `RoomKeyManager`'ın anahtar listesi boş ya da satırı boş, veya kapısı atanmamış (yönetici başına bir satır) | |
| `OlayKopuk` | `Room.OnRoomEntered`'da hedefi boş ya da metodu bulunamayan kalıcı çağrı | "Off" yapılmış çağrı; `OnRoomExited` |
| `DinamikDışı` | Odanın altındaki `MovementStrategy` objesi `DynamicContent` altında değil | `DynamicContent` atanmamış oda |
| `CheckpointTehlikede` | Checkpoint'in konumu bir `DeathZone` (asit dahil) collider'ının ya da `Death` katmanındaki tilemap collider'ının içinde | Halka biçimli `SpikePath`'in ortası; kapalı ya da pasif collider |
| `DikenCebi` | Diken yolunun öldürme bandına 0.6 içinde, 2 karodan kısa (basma / sol / sağ tutunma), ulaşılabilir ve öldürmeden durulabilen alan; aynı yüzde tek satır; ayrıntı [`../spikepath-zemin-uyumu-plani.md`](../spikepath-zemin-uyumu-plani.md) §6.5 | Tarama bölgesinin kenarına dayanan (uzun) alan; teğet (uzanım < 0.2, tek yüz) ve kapalı niş; uyuyan odadaki yol |
| `NodeDışarıda` | Odanın altındaki node (OA3 tanımı) odanın hiçbir alanında değil | Ek alandaki node; kapalı collider ya da kapatılmış obje; hiçbir odanın altında olmayan node |

- `CheckpointTehlikede` yalnız checkpoint'in **merkez noktasına** bakar: tehlikeye bitişik ama merkezi dışarıda olan checkpoint geçer. Diken karolarında gerçek diken şekli esas alınır (iki diken arasındaki boşluk tehlike değildir).
- Hareketli tehlikeler sahnede durdukları konumda denetlenir, yollarının tamamı değil.
- Diken tilemap'leri bileşik collider'da yalnız dış çizgi verir; denetim içini kendisi hesaplar (`OverlapPoint` burada işe yaramaz).
- Anahtar yöneticisi ve checkpoint hiçbir odanın altında değilse oda konumdan bulunur (`RoomGraph.FindContaining`), o da yoksa satır `Oda 0` yazar.

**2026-12-14 ilk çalıştırma:** yeni kontroller iki sahnede de 0 uyarı verdi (`Assets/Scenes/NewScene.unity` ve `Assets/_Recovery/otonom-2026-12-12/NewScene.unity`). Toplam 2 uyarı, ikisi de eski `Çakışma` kuralından (oda 15–16: 3,1 birim; oda 17–18: 3,2 birim). Kurtarma kopyasında taranan: 25 oda, 36 checkpoint, 47 node, 44 hareketli, 4 anahtar yöneticisi, 3 kalıcı çağrı.

Kod: `Editor/RoomAuditRules.cs` (kurallar), `Editor/RoomGraphValidator.cs` (sahneden toplama), `Editor/SpikePocketScan.cs` (DikenCebi fizik taraması). Testler: `Assets/Tests/EditMode/LevelTools/RoomAuditRulesTests.cs`, `SpikePocketRulesTests.cs`.

## Oda kurulum listesi (OA15)

`Rock The Game/Oda araçları/Oda kurulumu`: seçili odanın (ya da seçili objenin odasının) bitirme listesi. Obje bir odanın altında değilse konumunu içeren oda alınır; hiçbiri yoksa son gösterilen oda kalır. Üstte uyarı sayısı ve `Yenile`. Liste seçim, hiyerarşi ve özellik değişikliklerinden 0,3 sn sonra kendini yeniler. Play ve prefab düzenleme sırasında çalışmaz.

| Satır | Uyarı | `Düzelt` | `Seç` |
|---|---|---|---|
| Kimlik | `GeçersizKimlik` ya da `AynıKimlik` (denetim kuralı) | `Sıradaki boş kimlik` | oda |
| Başlık | `roomTitle` boş | | oda |
| Checkpoint | `initialCheckpoint` atanmamış | | checkpoint |
| Bayrak | `RaceFlagPoint` yok; zemine 0,5 birimden uzak; zeminin 0,5 birimden derininde | yalnız havadaysa ve 6 birim içinde zemin varsa: bayrağı zemine indirir | bayrak |
| Kamera | hep bilgi: oda override'ı açık/kapalı, `CameraOverrideZone` sayısı | | ilk bölge |
| Çıkış işareti | hep bilgi: `RoomExitMarker` sayısı, `previousRoomId` | | ilk işaret |
| Denetim | odanın kalan denetim satırları (çakışma iki odada da görünür); yoksa ✓ | | oda |

- `Düzelt` tek `Undo` adımıdır; sahne **kaydedilmez**. Listenin kendi durumu yoktur, hiçbir yere yazılmaz.
- Kimlik değişirse kayıtlı yarışlar bozulur ([`room-transition.md`](room-transition.md) → `roomId`); düğmeye yalnız bilerek bas.
- Bayrak zemini `RaceFlagPlacer.TryFindGround` ile aranır (`Ground`/`OneWay`, trigger'lar sayılmaz). Zemin dış çizgi veren bileşik collider olduğu için önce noktanın zemine değip değmediğine denetimin şekil kuralıyla (`RoomAuditRules`) bakılır; yoksa yüzeyin üstündeki bayrak "havada" çıkar.
- Aynı kimliği taşıyan iki odanın denetim satırları listede karışır.

**2026-12-14 ilk çalıştırma** (`_Recovery` sahne kopyası, 25 oda): oda 22 için kimlik, checkpoint ve denetim ✓; başlık boş ve bayrağın altında 6 birim içinde zemin yok. Tüm odalarda: bayrak havada görünenler 4, 6, 13, 16, 21, 22; zeminin içinde 10; bayraksız 33, 34, 35. Dikey çıkışlı odalarda bayrağın havada olması bilerek olabilir.

Kod: `Editor/RoomSetupWindow.cs`, `Editor/RoomSetupChecklist.cs`. Testler: `Assets/Tests/EditMode/LevelTools/RoomSetupChecklistTests.cs`.

## Ölüm ve rota izi (OA9)

Play'de oynadığın yollar ve öldüğün yerler, Play'den çıkınca Scene view'da kalır. Açma adımı yok: kayıt her Play'de kendiliğinden tutulur.

| Ne | Nasıl görünür |
|---|---|
| Deneme yolu | Kobalt çizgi, altında açık renkli ince kenar (koyu arka planda okunsun diye); en yeni tam, eskidikçe soluk |
| Ölüm noktası | Aynı renkte çarpı (boyu ekran ölçekli) |
| Scene view overlay'i **Deneme izi** | `İzi göster` (çizimi açar/kapatır, kayıt sürer), `Temizle` |

- Deneme ölümle ya da Play'den çıkışla biter; yeni deneme oyuncu yeniden doğunca başlar. Son **5** deneme tutulur, Play oturumları arasında da. Hiç kıpırdamadan biten (tek noktalık, ölümsüz) deneme saklanmaz.
- Noktalar arası en az 0,25 birim; duran oyuncu nokta eklemez.
- Veri yalnız editör belleğinde (`ScriptableSingleton`): domain reload'dan sağ çıkar, diske yazılmaz, editör kapanınca gider.
- İz kaydedildiği sahneye aittir: başka sahne açıkken çizilmez, başka sahnede oynanınca silinir.
- Play sırasında ve prefab düzenleme modunda çizilmez. Overlay gizlenmişse Scene view'un Overlay menüsünden açılır.
- Ölüm dışındaki ışınlanmalar (ör. multiplayer cezası) yolda düz bir çizgi bırakır.

Nasıl çalışır: `AttemptTrail` editör tarafında `EditorApplication.update` ile `PlayerController`'ın konumunu okur, `PlayerHealth.OnDeath`'e abone olur, Play'den çıkarken aboneliği bırakır. Runtime koduna dokunulmaz, sahneye yazılmaz. Kayıt hayaletinin `GhostRecorder`'ı kullanılmadı: oda yerel koordinatında, sabit aralıklı ve tek koşuluk.

Kod: `Editor/AttemptTrail.cs`, `Editor/AttemptTrailBuffer.cs`. Testler: `Assets/Tests/EditMode/LevelTools/AttemptTrailBufferTests.cs`.

## Zaman kaydırıcı (OA19)

Hareketli platform ve tehlikelerin belli bir saniyede nerede olacağını Play'e girmeden gösterir. İnen saatlerin **"Saat zamanı"** overlay'i ve **aynı saati** (`ClockDropPreview.Time`) kullanılır; overlay artık sahnede saat ya da hareketli platform varsa görünür.

| Ne | Nasıl görünür |
|---|---|
| Hayalet | Her `PlatformController`'ın o andaki konum ve açısında saydam sprite'ı; merkezinde küçük kobalt halka |
| Devir yolu | Bir tam devrin (`Period`) kobalt çizgisi, altında açık renkli ince kenar |
| Overlay → `O anki konum` | Hayalet ve yolu birlikte açar/kapatır (saat hayaletlerini de) |

- **Hangi oda:** Scene view'un **ortasındaki** oda (`RoomGraph.FindContaining`); platformun odası hiyerarşideki `Room`, yoksa konumu. Prefab düzenlemede prefab'daki bütün platformlar.
- **Kaydırıcının üst sınırı:** en uzun saat inişi ya da o odadaki en uzun platform devri (hangisi büyükse). `Oynat` üst sınırda durur. Devirleri farklı platformların daha ileri saniyelerdeki ortak durumu bu yüzden gösterilemez.
- **Saat neyi sayıyor:** oyunda platform zamanı son sıfırlanmadan (ölüm/respawn) beri, ilk ölümden önce sahne başından beri geçen süredir (hit-stop hariç). Odaya yürüyerek girmek fazı sıfırlamaz: önizleme **respawn'dan hemen sonraki** durumla birebirdir.
- Konum oyunla aynı eşlemeden gelir: `PlatformController.EvaluatePosition(elapsed)` / `EvaluateRotation(elapsed)`. `FixedUpdate` ve `ResetToDefault` da bunları çağırır.
- Edit modda `Awake` çalışmadığı için `TransformPingPongStrategy` uçları doğrudan Transform'lardan okur, `CircularMovementStrategy` merkez ve açıyı önbelleğe yazmaz. Play'de davranış aynı.
- Hayalet, sprite shader'ı olan görsellerde (tehlikeler, `RisoSlab`) objenin kendi materyaliyle çizilir; diğerlerinde düz sprite. Parçacıklar ve çalışırken kurulan görseller hayalette yok.
- Hiçbir obje taşınmaz, sahne kirlenmez; Play Mode'da çizmez.

**Kapsam dışı:** `TriggeredPlatformController` (basınca çalışır, zamanı yok), `SpikePath`, `FlowerCycle` (çiçeğin kendi zaman penceresi var), `WrappingPlatformManager`'ın sürdüğü stratejisiz platformlar.

Kod: `Editor/PlatformMotionPreview.cs`, `Editor/ClockDropPreview.cs` (saat, overlay, hayalet çizimi), `Platform/PlatformController.cs`. Testler: `Assets/Tests/EditMode/LevelTools/PlatformEvaluateTests.cs`.

## Play'deki değişikliği sakla (OA21)

Play'de ayarladığın bir değeri (platform ucu, periyot, diken yolu, kamera bölgesi) Play'den çıkınca kaybetmeden sahneye yazar.

**Kullanım:** Play'de değeri ayarla → objeyi tut → Play'den çık.

| Yol | Ne tutulur |
|---|---|
| Hiyerarşi sağ tık → `Rock The Game/Oda araçları/Play değişikliğini tut` | Sağ tıklanan (çoklu seçimde her) obje |
| Üst menü, aynı ad | Seçili objeler |
| Inspector'da izinli bir bileşenin başlık menüsü (⋮) → `Play değişikliğini tut` | O bileşenin objesi |

- Tutulan: o objenin (**çocukları değil**) `Transform`'u ve izin listesindeki bileşenleri: `MovementStrategy` alt sınıfları, `PlatformController`, `SpikePath`, `CameraOverrideZone`. Diğerleri (`RectTransform` dahil) çalışma anı durumu taşıyabildiği için alınmaz. Platform ucu ayrı bir obje ise ucu tut.
- Değer **tıklandığı andaki** değerdir. Sonra yine değiştirirsen yeniden tut (son tutulan geçerli).
- Play'den çıkınca tek `Undo` adımıyla uygulanır; sahne **dirty** kalır, **kaydedilmez**; konsola `N obje güncellendi, kaydetmeyi unutma`. Değeri aynı kalan obje sayılmaz ve kirletilmez.
- Oda prefab örneğinde değişiklik override olarak kalır; `Apply` senin.
- Play'de yaratılmış obje, prefab asset'i ve edit modda karşılığı bulunamayan obje atlanır, konsola uyarı.
- **Sahne objesine referanslar** (uç, merkez, hedef Transform) Play'den geri yazılmaz, edit moddaki hâlinde kalır (`EditorJsonUtility` bunları yazamıyor). Asset referansları (ör. `SpikePathSettingsSO`) yazılır.
- **Hareket eden objenin `Transform`'u** o andaki konumuyla tutulur. `PlatformController` platformunun kendisini (ör. periyodunu) tutarsan platform yolun ortasındaki konumuyla yazılır; merkez `Transform`'u olmayan `CircularMovementStrategy`'de bu yörüngeyi de kaydırır. Böyle bir durumda `Undo` ile geri al ya da konumu düzelt.

Nasıl çalışır: `KeepPlayModeChanges` her izinli bileşeni `GlobalObjectId` + `EditorJsonUtility` görüntüsü olarak bir `ScriptableSingleton`'da tutar. Play sahnesi prefab bağlantısını taşımadığı için oradaki kimlik edit moddakinden farklı olabilir; `SameObject` iki biçimi eşler.

**2026-12-14 Play turu** (`_Recovery` sahne kopyası): platform ucu ve periyot Play'de tutulup çıkışta uygulandı; prefab override olarak kaldı, sahne nesnesi referansları korundu, sahne kaydedilmedi. Play'de yaratılmış obje tutarken "tutuldu" der, atlandığı uyarısı **çıkışta** gelir. Ölçülen dört turda tek `Undo` iki objeyi birden geri aldı; ilk turda ise bir `Undo` değerleri geri almadı, sebebi bulunamadı ve yeniden üretilemedi (OA22'de `Ctrl+Z` ile bak).

Kod: `Editor/KeepPlayModeChanges.cs`. Testler: `Assets/Tests/EditMode/LevelTools/KeepPlayModeChangesTests.cs`.

## Hızlı Play (OA17)

`Rock The Game/Oda araçları/Hızlı Play (aç/kapa)`: Play'e girerken **domain reload**'u atlar (yalnız `DisableDomainReload`); sahne yine yeniden yüklenir. **Varsayılan kapalı.** Ayar `ProjectSettings/EditorSettings.asset`'te durur, yani açarsan o dosya değişmiş görünür. Script değişikliğinden sonraki derleme domain'i yine yeniler.

**2026-12-14 ölçümü** (`_Recovery` sahne kopyası; `editor_play` komutundan Play'in ilk karesine kadar): kapalıyken **4,0–4,3 sn**, açıkken **3,1–3,2 sn**. Komutun yanıt verir hâle gelmesi dahil duvar saati: kapalıyken 15–16 sn, açıkken 5–10 sn (bu ikincisi Pipeline'ın yeniden bağlanmasını da içerir; insanın hissettiği değil). Açıkken art arda iki girişte hit stop, oda geçişi ve ölüm/respawn konsol hatasız çalıştı; ilk girişte bilerek kirletilen statik değerler ve bırakılan abonelikler ikincide yoktu, olay abone sayıları aynıydı.

**Dikkat:** menü yalnız domain reload'u atlar. Project Settings'te *Reload Scene*'i de kapatırsan `DoorStringsVisual` `MissingReferenceException` verir (o mod desteklenmiyor).

Kod: `Editor/FastPlayMenu.cs`. Test: `Assets/Tests/EditMode/LevelTools/FastPlayMenuTests.cs`.

**Kural:** yeni bir statik alan/olay ya da ScriptableObject'te kaydedilmeyen çalışma anı alanı eklersen, sınıfın `ResetStatics`'ine de ekle (`[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`) ve aşağıdaki tabloya yaz. Unutulursa hata yalnız Hızlı Play açıkken, ikinci Play'de görünür.

### Sıfırlananlar

| Sınıf | Alan / olay | Neden |
|---|---|---|
| `AudioManager`, `LevelResetManager`, `CameraController`, `HapticManager`, `NPCDialogueBubble` | `Instance` | Sahne objesine statik referans |
| `PauseManager` | `Instance`, `PauseChanged`, `Blockers`, `_multiplayerOwner/CanPause/Quit` | Bırakılmayan engel duraklatmayı kilitler |
| `HitStopEvents` | `IsActive`, `RequestHitStop`, `HitStopStarted`, `HitStopEnded` | Statik olaylar; hit-stop ortasında çıkılırsa `IsActive` açık kalır |
| `PlayerController` | `OnHighImpact`, `OnStaminaWarning`, `OnSlingshotLaunch` | Statik olaylar |
| `SwingGear` | `_scales`, `_defaultLevel`, `_level`, `Changed` | Oturum boyu ayar, yeni Play'de vites 4 |
| `RoomSunLight` | `_owner` | Önceki sahnenin ışık sahibi |
| `AcidHeadPool`, `GroundHeadPool`, `SwingGearCornerLabel`, `FairyFx` | tekil referans | Sahne objesine statik referans |
| `DeathBurst` | `_claimed`, `_behind` | Tüketilmeden çıkılan talep sonraki ölüme kalır |
| `Fairy` | `s_twinkleGate` | Zaman damgalı ses kapısı |
| `LiquidLightBurst` | `_limiter`, `_limiterMax` | Zaman damgalı flaş sınırı |
| `MultiplayerSession` | `Current`, `LastExitReason` | Eski çıkış sebebi lobide görünür |
| `MultiplayerLobbyUI` | `_autoStartUsed` | Açılışta bir kez |
| `RaceSaveStore` | `Enabled` | Varsayılan kapalı |
| `InviteServices`, `SteamBootstrap` | `Current`, `_pump`, `_service` | Eski davet servisi Facepunch'ın statik olaylarından ayrılır (`SteamInviteService.Detach`); ayrılmazsa abonelik ikilenir |
| `GameplaySettingsSO` | `_instance`; asset'te `_nodeAimMode`, `Changed` | Asset bellekte kalır |
| `CollectibleInventorySO` (asset) | `sessionCoins`, `OnCoinsChanged` | `OnEnable` yeniden çalışmaz, geçici sayaç taşınır |
| `BounceNotePlayerSO` (asset) | `gate`, `sequencer` | Nota geçmişi taşınır |
| `FlowerPollen` | `s_nextCueTime` | Zaten vardı |

### Dokunulmayanlar

| Alan | Neden |
|---|---|
| Bütün `const`, `static readonly` değerler ve shader/animator kimlikleri (CRT kodu dahil) | Değişmez |
| `UiArc.Positions/Alphas/Triangles`, `NodeHaloLink.Others/Candidates/Selected`, `FlowerBloom._block` | Her kullanımda temizlenen tampon |
| `FlowerBloom._fallbackStyle`, `FlowerBloom.CoronaMeshes`, `FairyFx.s_quad`, `PenaltyBubbleView._circleSprite/_quadSprite` | Kendini onaran önbellek (yok olmuşsa yeniden kurar), oyun durumu taşımaz |
| `AcidAttractor.ActiveList`, `NodeHaloLink.Active` | `OnEnable`/`OnDisable` dengeler |
| `NodeHaloLink._nextId` | Yalnız benzersiz kimlik üretir |
| `GhostOutlineCasters.Casters` | Yok edilenleri okurken ayıklar |
| Ses/olay kanalı SO'larındaki olaylar (`AudioCue*EventChannelSO`, `TransformEventChannelSO`, `GravityDirectionEventChannelSO`) | Bütün abonelikler `OnEnable`/`OnDisable` eşli |
| `CrtRendererFeature`, `PlayerOutlineFeature` alanları | `Create()` yeniden kurar |
| `EasyTextEffects.TimeUtil._editorStartTime`, boş listeler | Yalnız edit modda zaman kaynağı / değişmez |

Editör tarafındaki `[InitializeOnLoad]` araçları bu statik olayların hiçbirine abone değil; sıfırlama onların aboneliğini silmez.

### DOTween ve UniTask

- **DOTween 1.2.825:** kendi `RuntimeOnLoad`'u `isQuitting`'i sıfırlar; `[DOTween]` objesi Play'den çıkarken yok edilip tween'leri temizler.
- **UniTask:** domain reload kapalıysa `PlayerLoopHelper.Init` player loop'u yeniden kurar, Play'den çıkarken bekleyen devamları boşaltır.

## Bilinen kenar durumlar

- Dikişte başlayıp ölünce `RespawnManager` odayı `FindRoomAt` (en derin oda) ile seçer; bu, başlangıçta seçilen küçük kimlikli odadan farklı olabilir. Konum aynıdır.
- Nokta duvarın içinde olup olmadığına bakılmaz; yalnız oda sınırı kontrol edilir.
- Sağ tık menüsü Unity'nin kendi Scene view menüsüdür (`CONTEXT/GameObjectToolContext`): varsayılan araç bağlamı dışında (özel bir `EditorToolContext` açıkken) satırlar görünmez, Shift+P çalışır.
- `2D/Animation/Visibility Panel` de Shift+P kullanır; o yalnız Skinning Editor içinde geçerlidir.
