# Otomatik nişan: stick'siz node bulma (kolaylık seçeneği)

*2026-12-12, plan taslağı. Durum: **onay bekliyor**; mod seçiminin yeri, çok oyunculu kuralı ve K1, K2, K4 geliştirici kararıyla netleşti (aynı gün). Task'lar `TASKS.md`'de ON1–ON12. ON4 mockup'ı: [`ui-research/assisted-nisan/index.html`](ui-research/assisted-nisan/index.html) (yayında: https://claude.ai/artifact/8hgdZro6Azb1ThV4zvj4se); **seçim (2026-12-12): hedef işareti C "Damga", mod seçim ekranı M1 "iki levha"**. GDD §12 madde 1 ("Assist / yardım modu olacak mı?") için ilk somut adım.*

*Uygulama (2026-12-12, `feature/assisted-on`): ON1–ON3, ON5–ON7, ON9, ON10, ON13 kodda; gamepad ile denenmedi. ON8 Options ekranını bekliyor. ON13 klipleri betikle verilen girdiyle Unity Recorder'dan kaydedildi (`Editor/ModeClipRecorder.cs`). Güncel davranış: [`systems/grapple.md`](systems/grapple.md) "Assisted mod".*

## Amaç

İsteyen oyuncu için node'a tutunmayı kolaylaştırmak. İki mod:

| Mod (ekranda) | Ne yapar |
|---|---|
| **Normal** (kodda `Classic`) | Bugünkü sistem, hiçbir şey değişmez: sol tetik sol stick yönündeki, sağ tetik sağ stick yönündeki node'a (±60° koni, en iyi hizalanan, `NodeDetector`). |
| **Assisted** (kodda `Auto`) | Oyuncu bir node'un alanına girince node kendiliğinden seçilir ve işaretlenir. Stick gerekmez: LT sol kolla, RT sağ kolla o node'a tutunur. |

Belgede "Klasik" = Normal, "Otomatik" = Assisted. Otomatik, klasiğin **yerine geçmez, yanına eklenir**: kanca fiziği, sapan, çift kanca, spiral, hareketli node kuralları aynı kalır. Değişen tek şey "tetiğe basınca hangi node" sorusunun cevabı.

## Bugün kod nasıl (ilgili kısım)

- `NodeDetector.TryFindBestNode(aimDirection, origin, …)`: `detectionRadius` (sahnede 10) içinde, stick yönüne en iyi hizalanan, arada engel olmayan node. Stick boşsa `false`.
- Bütün atışlar `PlayerController.TryCastGrapple(direction, …)` üstünden geçer. Çağıranlar:
  - `NormalState.ProcessGrappleInput` (havada LT/RT, `CastArm`),
  - `NormalState.CheckGroundGrappleInput` (yerde yalnız RT, gevşek ip, S12),
  - `SwingingState.CheckOppositeGrappleCast` (sallanırken öbür kol: çift kanca / sapan),
  - `PlayerController.CastArm` (Single / Dual / Sling kararı),
  - `TargetVisualizer` (iki stick için nişangâh),
  - `SwingTutorial` (öğretici, "stick'le nişan aldın mı").
- Sol stick hem hareket hem sol kolun nişanı. Klasikte bu yüzden havada sol kolla nişan almak koşu yönünü de değiştirir; otomatiğin asıl kolaylığı burada.
- Ayar ekranı yok: ana menüde ve pause'da `options` soluk ve seçilemez. Kalıcı ayar örneği yalnız `AudioManager` (`PlayerPrefs`). Options ekranı ayrıca planlı ([`ui-research/options-menu.md`](ui-research/options-menu.md): ses, titreşim, görüntü sekmeleri; `TASKS.md` Waiting On, tasarım seçimini bekliyor).

## Tasarım

### 1. Alan ve hedef seçimi

- **Alan = bugünkü kanca menzili** (`NodeDetector.DetectionRadius`, 10) ve aynı görüş kuralı (engel varsa aday değil). Gerekçe: iki modda erişim aynı kalır; otomatik oyuncu bir odayı klasikten daha kısa ya da uzun menzille oynamaz, level tasarımı tek kurala göre yapılır. **(K1 kararı, 2026-12-12.)**
- **Seçim puanı** (saf fonksiyon, `AutoNodeTargeting.Pick`): adaylardan uzaklığı en küçük olan; ama oyuncunun gidiş yönündeki node'a küçük bir avantaj (`uzaklık × (1 − AutoAimVelocityBias × max(0, cos(hız, node yönü)))`). Böylece iki node eşit yakınken öndeki seçilir, geride kalana takılmaz.
- **Histerezis:** seçili node yalnızca yeni aday `AutoAimSwitchRatio` (ör. 0,8) kat daha iyi puan alırsa değişir. İki node arasındaki sınırda işaret titremez.
- **Hareketli node:** her kare yeniden okunur, `Transform` tutulur (bugünkü `AttachAnchor` ile aynı).
- **Kapalı çiçek / tutulamaz node:** collider kapalı olduğu için zaten aday olmaz (bugünkü kural).

### 2. Tetikler

| Durum | LT | RT |
|---|---|---|
| Havada, iki kol boş | Sol kol seçili node'a (tek kanca) | Sağ kol seçili node'a |
| Yerde | Bir şey yapmaz (klasikle aynı, GDD §5.1) | Gevşek ip seçili node'a (S12) |
| Bir kolla sallanırken öbür tetik | **Başka bir node** alandaysa ona (çift kanca); yoksa aynı node (hak varsa sapan, yoksa çift kanca, L4) | aynı |

- Sallanırken ikinci kol için hedef, tutulan node **hariç** tutularak yeniden seçilir. Sapan için tek node'lu yerde aynı node'a düşer; başka node'un yakın olduğu yerde sapan otomatikte zorlaşır; bunun kaçış yolu sağ stick (aşağıda).
- **Sağ stick geçersiz kılma (K2 kararı, 2026-12-12):** assisted modda sağ stick ölü bölgenin (`DashDirection.DeadZone` ile aynı eşik) dışındaysa **sağ kol** normal moddaki gibi sağ stick yönüyle nişan alır (`TryFindBestNode`). Sol stick hareket olduğu için sol kol hep otomatik kalır. Böylece iki node yakınken uzaktakini seçmek ve sapanı zorlamak mümkün.
- Tetiğe basma, bırakma, tutma kuralları (basılı tut, bırakınca kop, S9, S10) değişmez.

### 3. Mimari (en küçük değişiklik)

- **`NodeAimMode`** enum: `Classic`, `Auto`.
- **`GameplaySettingsSO`** (`Resources/Settings/GameplaySettings.asset`): çalışma anı değeri `NodeAimMode`, `Changed` olayı, `PlayerPrefs` ile yükle/kaydet (`"Gameplay_NodeAimMode"`, `AudioManager` kalıbı). Proje kuralı gereği ayar SO'da, MonoBehaviour alanında değil.
- **`PlayerStatsSO`'ya yeni ayarlar:** `AutoAimVelocityBias` (0,25), `AutoAimSwitchRatio` (0,8). Başlangıç tahmini; his kararı geliştiricinin.
- **`NodeDetector.TryFindAutoNode(origin, velocity, exclude, current, out pos, out node)`**: aynı `OverlapCircle` + görüş testi; puanlama `AutoNodeTargeting`'te (saf, EditMode testli).
- **Tek karar noktası:** `PlayerController` her `FixedUpdate` başında otomatik hedefi bir kez hesaplar ve `AutoTarget` olarak saklar. Görsel ve atış **aynı değeri** okur; işaretlenen node'la tutunulan node hiçbir zaman farklı olmaz.
- **`TryCastGrapple(ActiveArm arm, Vector2 stick, …)`**: yeni aşırı yükleme. `Classic` → bugünkü yol. `Auto` → sağ kol ve sağ stick eğikse bugünkü yol, değilse `AutoTarget` (öbür kol bağlıysa onu hariç tutan hedef). Yukarıdaki dört çağıran buna geçer; eski `TryCastGrapple(direction)` öğretici ve araçlar için kalır.
- Durumlar (`NormalState`, `SwingingState`) mod bilmez; yalnızca hangi kolu attıklarını söyler.

### Mod nerede seçilir (geliştirici kararı, 2026-12-12)

- **Oyuna başlarken sorulur:** ana menüde `single player`'a basınca, oyun sahnesi yüklenmeden önce **mod seçim ekranı** açılır: *normal* / *assisted*. Seçim yapılınca kaydedilir ve oyun yüklenir. Her basışta sorulur; imleç son seçilen modda başlar (A'ya basmak yeterli).
- **Oyun içinde değiştirilebilir:** pause → options → gameplay sekmesi → aim satırı. Değişiklik anında geçerli.
- **Çok oyunculuda da aynı:** `multiplayer`'a basınca, lobiye geçmeden aynı mod seçim ekranı açılır. Yarış sırasında pause → options'tan değiştirilebilir. **İki oyuncu birbirinden bağımsız seçer; hiçbir mod cezalandırılmaz:** ceza, bayrak, sonuç ve kayıt kuralları moddan habersizdir, rakibin modu ağdan gönderilmez.

### 4. UI

Üç parça var: oyun içi hedef işareti, mod seçim ekranı ve ayar ekranı. Hepsi `ui-motion.md` listesinden geçer; değerler başlangıç önerisi, gamepad ile ayarlanır (kural 4).

#### 4a. Oyun içi: hedef işareti (yalnız Otomatik modda)

- **Kilit halkası:** seçili node'un çevresinde açık halka (dünya uzayında, VFX sıralama katmanı; kamera orto ≥ 12, oda arka plan shader'ı üstünde okunur olmalı). Klasikteki iki nişangâh otomatikte gizlenir; sağ stick eğikken (K2) sağ kolun klasik nişangâhı geri gelir ve kilit halkasının R çentiği söner, böylece sağ tetiğin nereye gideceği hep görünür.
- **Hareket:**
  - Alana ilk girişte halka 1,4 → 1 ölçekten yayla "kilitlenir" (UiSpring benzeri, ~0,15 sn), gölge/kontur çakılır.
  - Hedef değişince halka yeni node'a **kayar** (yay), anında zıplamaz (ui-motion 1).
  - Boşta hafif nefes (ölçek ±%3, ~1,2 sn) (ui-motion 6).
  - Alandan çıkınca kısa sönme (~0,12 sn).
  - Tutununca halka sıkışıp kaybolur; sallanırken öbür kolun hedefi varsa (çift kanca / sapan adayı) ikinci, daha küçük halka orada görünür.
- **Hangi tetik:** halkanın iki yanında küçük L ve R çentikleri; boş olan kolun tarafı dolu, bağlı kolun tarafı soluk. Sapan adayıysa (aynı node, hak var) iki çentik birlikte parlar.
- **Kol ipucu (K4 kararı: ilk sürümde var):** boştaki kol hafifçe hedefe doğru uzanır (bugün havada stick yönüne dönüyor, `ArmController.UpdateArmRotation`). Ek UI'sız, karakter diliyle "bunu tutacağım" der. Yalnız çizim; uzanma miktarı `ArmVisualSettingsSO`'da, başlangıç tahmini.
- **Titreşim (K4 kararı: ilk sürümde var):** yeni hedefe kilitlenince çok kısa, hafif tık (`PlayerVibrationSettingsSO`'ya yeni `RumbleProfile`, ör. 0,04 sn, düşük motor). Hedef değişiminde de çalar, histerezis yüzünden sık olmaz. Options'taki genel titreşim çarpanına (planlı) uyar.
- Görsel yön (renk, şekil) önce HTML mockup ile seçilir (oda arka planı üstünde, 2–3 seçenek), sonra Unity'ye geçer.

#### 4b. Mod seçim ekranı (single player ve multiplayer öncesi)

> **2026-12-19:** "iki levha" düzeninin yerini "Kumanda" düzeni aldı: [`mod-ekrani-kumanda-plani.md`](mod-ekrani-kumanda-plani.md). Aşağısı tarihçe.

- Ana menünün üstüne açılan ara ekran: iki büyük seçenek yan yana, **normal** ve **assisted**; altında seçili olana göre değişen tek cümle ("Aim with the stick." / "Nearby nodes are picked for you, just pull the trigger."; metin ON8'de ux-writing ile netleşir).
- **Her levhada oyundan kaydedilmiş kısa klip (geliştirici kararı, 2026-12-12; mockup'taki çizim yalnızca yer tutucu):** normal levhada oyuncu sağ stickle nişan alıp (bugünkü nişangâh) tutunuyor; assisted levhada menzile giriyor, "Damga" kilitleniyor, tetikle tutunuyor. 3–4 sn, kesintisiz döngü, CRT açık, oyundaki kamera boyu (ortho ≥ 12), node ve oyuncu kadrajda.
  - Kayıt: projede kurulu Unity Recorder (`com.unity.recorder` 5.1.8), Movie kaydı, ayrı bir kayıt kamerası/kadrajı. Kayıt Play Mode ister: önce geliştiriciye sorulur. Girdiyi kim verir (geliştirici gamepad ile oynar ya da sanal gamepad betiği) kayıt task'ında kararlaştırılır.
  - Klipler `Assets/UI/ModeSelect/` altında `VideoClip`; levhada `VideoPlayer` → `RenderTexture` → `RawImage`, döngüde, sessiz.
  - Klipler oyun içi görünüme bağlı: hedef işareti (ON5) ya da kol ipucu (ON6) değişirse yeniden kaydedilir.
- Girdi: sol stick / D-pad sol-sağ seçer, A onaylar ve sahneyi yükler (ya da lobiye geçer), B ana menüye döner.
- **Hareket:** ana menü pozundan bu ekrana geçiş (şekiller kendi sabit pozuna), seçilen kart büyür ve öne kayar, öbürü soluklaşır, imleç kayar, gölge çakılır, giriş ≤ 0,6 sn (onay kilitli), onayda seçilen kart "damgalanır" ve ekran kısa çıkışla kapanır. `UiMenuMotion` ve `UiSpring` yeniden kullanılır.
- Kod: `MainMenuUI` single player ve multiplayer düğmelerini doğrudan yüklemek yerine bu ekrana bağlar; ekran sonra eski yolu (`Load(GameSceneName)` / lobi) çağırır.
- Editor'de NewScene'i doğrudan Play'lemek ekranı atlar, kayıtlı modu kullanır.

#### 4c. Options: gameplay sekmesi

- Options ekranı zaten planlı ([`ui-research/options-menu.md`](ui-research/options-menu.md); ses, titreşim, görüntü sekmeleri, LB/RB ile geçiş; `TASKS.md` Waiting On, tasarım seçimini bekliyor). Ayrı bir tek satırlık panel yazılmaz: o ekrana dördüncü sekme olarak **gameplay** eklenir.
- Sekmede şimdilik tek satır: **aim · normal / assisted**. Sol/sağ (stick ya da D-pad) değeri değiştirir; B geri döner. Satırın altında mod seçim ekranındaki cümlenin aynısı.
- **Hareket:** options ekranının kendi hareketi (`UiMenuMotion`, `UiSpring`); değer değişince yazı yandan kayarak yer değiştirir, ok seçim yönüne teper.
- Değişiklik anında geçerli ve kaydedilir; onay sorusu yok. Pause'dan açılınca unscaled zaman.
- **Çok oyunculu pause:** bugün options dilimi pasif; options ekranı gelince çok oyunculu pause'da da açılır (yarış sırasında mod değiştirilebilir, ceza yok).
- Options ekranı gelene kadar mod yalnızca mod seçim ekranından (oyuna başlarken) değişir.

### 5. Öğretici ve diğer sistemler

- **`SwingTutorial`:** "stick'le nişan aldın" adımı otomatikte `AutoTarget == öğretilen node` olarak sayılır; ekrandaki ipucu stick ikonunu göstermez, yalnızca tetik. (`SwingTutorialFlow` metinleri modla değişir.)
- **Çok oyunculu yarış:** her oyuncu kendi seçimini kullanır, ceza yok, protokol değişmez (hayalet nişan bilgisini zaten almıyor). Çok oyunculu pause'ta options da açılır (bugün pasif).
- **Kendine karşı yarış (kayıt):** mod kayda yazılmaz, süre ayrımı yapılmaz (ceza yok kararı).
- **Değişmeyenler:** bozulmamalı davranışlar listesindeki S, L kuralları; yalnızca "hangi node" kısmı modla değişir. Klasik modda davranış bayt bayt aynı kalmalı.

## Testler

- **EditMode** (`AutoNodeTargetingTests`): en yakın seçilir; eşitlikte hız yönündeki seçilir; histerezis eşiğin altında hedef değişmez, üstünde değişir; `exclude` verilen node seçilmez, başka aday yoksa `false`; aday yoksa `false`.
- **EditMode** (`GameplaySettingsTests`): kaydet/yükle, bilinmeyen değer → Klasik.
- **PlayMode** (yeni): otomatik modda stick nötr, menzilde node, LT → sol kol o node'a bağlı; sallanırken öbür tetik, alanda ikinci node → çift kanca; tek node → sapan. Klasik modda bugünkü PlayMode testleri değişmeden geçer.
- **PlayMode** (K2): assisted modda sağ stick eğik → sağ kol stick yönündeki node'a (otomatik hedef başka olsa da).
- Görsel ve his: gamepad ile geliştirici (ON11, ON12).

## Task'lar (`TASKS.md` Active, 2026-12-12)

| Kod | Başlık | Etiket | Bekler |
|---|---|---|---|
| ON1 | `AutoNodeTargeting` saf seçim mantığı ve EditMode testleri | #code | |
| ON2 | `GameplaySettingsSO` + `NodeAimMode`, PlayerPrefs kaydı, testler | #code | |
| ON3 | `PlayerController.AutoTarget`, kola göre `TryCastGrapple`, sağ stick geçersiz kılma, dört çağıran, PlayMode testleri | #code | ON1, ON2 |
| ON4 | Görsel yön mockup'ı: hedef işareti (oda arka planı üstünde 2–3 seçenek) ve mod seçim ekranı | #art | |
| ON5 | Hedef işareti Unity'de (kilit, kayma, nefes, L/R çentikleri, ikinci hedef, sağ stick nişangâhı) | #code | ON3, ON4 |
| ON6 | Kol ipucu ve kilit titreşimi | #code | ON3 |
| ON7 | Mod seçim ekranı: single player ve multiplayer öncesi (klip yerinde yer tutucu) | #code | ON2, ON4 |
| ON13 | Mod seçim klipleri: oyun içinde kayıt ve levhaya bağlama | #code | ON5, ON6, ON7 |
| ON8 | Options: gameplay sekmesi (aim), çok oyunculu pause'da options | #code | ON2, Options ekranı task'ları |
| ON9 | `SwingTutorial` assisted moda uyum | #code | ON3 |
| ON10 | Belgeler: `grapple.md`, `pause.md`, `ui-research/options-menu.md`, GDD §5.1 ve §12, `bozulmamali-davranislar.md` | #code | ON3–ON9 |
| ON11 | Assisted oynanış gamepad testi | #test | ON3, ON5, ON6 |
| ON12 | Mod seçim ekranı ve options sekmesi gamepad testi, çok oyunculuda iki farklı mod | #test | ON7, ON8, ON13 |

ON1 → ON2 → ON3 oynanabilir çekirdek (mod geçici olarak Inspector'dan seçilir). ON8 options ekranı gelmeden başlamaz; o zamana kadar mod oyuna başlarken seçilir.

## Kararlar (2026-12-12)

- **K1 Alan:** bugünkü kanca menzili (10), aynı görüş kuralı.
- **K2 Sağ stick:** assisted modda sağ stick eğikse sağ kol normal moddaki gibi nişan alır.
- **K3 Yarış ve kayıt:** her oyuncu kendi modunu seçer, kimse cezalandırılmaz, mod gösterilmez.
- **K4 Kol ipucu ve titreşim:** ilk sürümde var.
- **Görsel (ON4):** hedef işareti **C "Damga"**: yavaş dönen kalın kobalt (#2343c8) kesikli halka, ink kontur; iki yanda çizgiyle asılı ink etiketler LT / RT (bağlı kolun etiketi soluk, sapan adayında sarı). Mod seçim ekranı **M1 "iki levha"**: iki eğik beton levha, seçilen sarı + öne/büyür + gölge çakılır, öbürü soluk; her levhada canlı küçük gösterim.
