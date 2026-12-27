# Hayalet ekranı

*Plan: [`../hayalet-ekran-plani.md`](../hayalet-ekran-plani.md) (HE1–HE8), [`../tutorial-ekranlari-plani.md`](../tutorial-ekranlari-plani.md) (TE1–TE6).
Son kod doğrulaması: 2026-12-26 (TE1–TE5: oda 2, 4, 6, 8 ekranları; gerçek kayıtlar `OyunSirasi` Play Mode'da sanal
gamepad ile; elde gamepad ve gözle onaylanmadı, TE6). Önceki: 2026-12-19 (HE7: oda 10 ekranı ve ilk
gerçek kayıt; Play Mode'da `NewScene`, sanal gamepad; oda denetimi oda 10 için uyarısız, EditMode 1896/1896, PlayMode
378/378; ekran artık tutorial zaman durdururken de oynuyor: Play Mode ölçümü ve çekimi, EditMode 1896/1896,
`SlingshotTutorialTests` 4/4). Elde gamepad ile ve gözle onaylanmadı (HE8).*

## Tasarım niyeti

Öğretici odada arka planda duran ekran CRT filtresinden **geçmez**; önünden geçen oyuncu, iris ve pause geçer.
Oda 2, 4, 6, 8 ve 10'da ekran var (bkz. "Odadaki ekranlar"); öğretici odalarda eski yazılı ipuçlarının yerini aldı.

## Odadaki ekranlar

Prefab `Assets/Prefab/New/GhostScreen/GhostScreen.prefab` (shader, rampa ve tuş ikonları dolu; `demo`, `rects`, `nodes`,
`promptRows`, `refills`, `activeArea` oda örneğinde verilir).

**Oda 10, sapan** (`RoomNew-10-New Variant.prefab`, `DynamicContent/GhostScreen-Slingshot`, demo
`Tutorial/SO/GhostDemo-Slingshot.asset`):

| Alan | Değer (oda yereli; oda kökü (699, 54)) |
|---|---|
| Sol pano | x −16 … 5,2; y −6 … 5,45 (dünyada 683 … 704,2 × 48 … 59,45) |
| Sağ pano | x 5,2 … 26; y −6 … 13,25 (dünyada 704,2 … 725 × 48 … 67,25) |
| `nodes` | N1 `Circle (1)` |
| `promptRows` | (6,8; 12,1) |
| Kırpma | `trimStart` 5,3, `trimEnd` 0,62 (2,08 sn kalır) |
| `slowWindow` | 0,95 … 1,13 (iki tutunma arası; 0,25 hızda 0,72 sn sürer) |
| Tekrar süresi | 4,82 sn |
| `activeArea` | x −35 … 29; y −24 … 46 (dünyada x 664 … 728) |

- **Kayıt script ile yapıldı** (sanal gamepad, gerçek girdi yolu): başlangıç checkpoint'inde bekle, sağa koş, x ≈ 687,3'te
  zıpla, menzile girince sağ stick + RT, 0,16 sn sonra sol stick + LT, sapandan sonra sol stick sağda. Kayıt sırasında
  yalnız çalışan örnekte `SlingshotTutorial` kapatıldı ve nişan modu `Classic` yapıldı.
- İki tutunma arası kısadır çünkü beklenirse oyuncu node'un altından sağa geçmeden sarkaç onu sola döndürür ve sapan
  sütuna gitmez; okunurluğu `slowWindow` sağlar.
- Hayalet x ≈ 723'te, pano kenarına varmadan kesilir; sütuna inişi ekranda görünmez.
- **Tutorial zamanı durdurunca ekran oynamaya devam eder** (kullanıcı kararı, 2026-12-19); pause'da durur.
- Çekimler: [`../ui-research/hayalet-ekran/he7/`](../ui-research/hayalet-ekran/he7/).

**Oda 10, sapan + kelebek** (`DynamicContent/GhostScreen-SlingshotRefill`, demo `Tutorial/SO/GhostDemo-SlingshotRefill.asset`):
N2'den sapan → hak biter (kollar söner) → kelebeğe dash → N3'ten sapan.

| Alan | Değer (oda yereli) |
|---|---|
| Alt basamak | x 32 … 58; y −5,1 … 9 (dünyada 731 … 757 × 48,9 … 63) |
| Üst basamak | x 54 … 88; y 2 … 23 (dünyada 753 … 787 × 56 … 77) |
| `nodes` / `refills` | N2 `Circle`, N3 `Circle (2)` / `Fairy` |
| `promptRows` | (33,6; 7,85) ve (56; 21,85) |
| Kırpma | `trimStart` 4,65, `trimEnd` 0,93 (2,42 sn) |
| `slowWindow` | 1,75 … 1,98 (sapan sonundan kelebeğe) |
| Tekrar süresi | 5,31 sn |
| `activeArea` | x 29 … 114 (dünyada x ≥ 728) |

- Kayıt script ile: sütunda bekle, sağa koş, x ≈ 738,5'te zıpla, **zıplamanın tepesinde** sağ kanca, 0,06 sn sonra sol
  kanca; kelebeğe 5,6 birim kala dash (`DashAssistPoint` kelebeğe script ile, tutorial kayıtta kapalı); dash biter bitmez
  N3'e iki kanca (0,035 sn arayla).
- N2 atışı yükselirken yapılırsa tutorial zamanı kelebeğe 7,6 birim kala durdurur ve dash (5 birim) ıskalar; tepeden
  atılınca 5,6'da durur ve akış sonuna kadar gider. Gösterim bu yüzden tepeden.
- N2 ve N3'teki iki tutunma 0,03–0,07 sn arayla: tuşlar neredeyse aynı anda yanar, sırayı yalnız soldan sağa dizilim verir.
- Son sapanın yalnız başı gösterilir (dik yükselir, kadrajdan çıkar).
- Çekimler: [`../ui-research/hayalet-ekran/he11/`](../ui-research/hayalet-ekran/he11/).

**Oda 2, 4, 6, 8** (`RoomNew-N-New Variant.prefab`, `DynamicContent/GhostScreen-<ad>`, demo
`Tutorial/SO/GhostDemo-<ad>.asset`). Dikdörtgenler, `promptRows`, `nodes` ve `activeArea` plandaki tablolarla aynı.

| Ekran | Oda | Gösterilen | `trimStart` / `trimEnd` | Süre (sn) | `slowWindow` |
|---|---|---|---|---|---|
| Jump-1 | 2 | zıpla, zıpla | 3,30 / 0 | 1,75 | yok |
| Jump-2 | 2 | zıpla, zıpla | 6,55 / 0 | 1,45 | yok |
| Climb-1 | 4 | zıpla, tırman | 3,30 / 0 | 2,52 | yok |
| Climb-2 | 4 | zıpla, tırman (yalnız LB), duvar zıplaması | 5,50 / 0 | 2,50 | yok |
| Dash-1 | 6 | zıpla, dash sağa | 3,62 / 0 | 1,47 | 0,65 … 0,85 |
| Dash-2 | 6 | zıpla, dash çapraz | 6,90 / 0 | 1,10 | 0,75 … 0,95 |
| Dash-3 | 6 | dash sağa (yeşil tehlikenin üstünden; zıplama kırpılır) | 7,35 / 0,07 | 0,58 | 0,09 … 0,29 |
| Swing-1 | 8 | zıpla, sağ kanca | 3,30 / 0 | 1,43 | 0,65 … 0,86 |
| Swing-2 | 8 | zıpla, sol kanca | 7,02 / 0 | 0,98 | 0,43 … 0,64 |
| Swing-3 | 8 | havadan sağ kanca | 7,05 / 0,07 | 0,88 | 0,07 … 0,28 |

- `showHolds` Climb ve Swing demolarında açık; `climbButton` Climb-2'de `Left` (satır sığsın), ötekilerde `Both`.
- **Sallanmada bırakma geçtir.** x ≈ 522,5'te bırakınca üçüncü node menzile girmez, oyuncu aside düşer. Kayıtta
  ikinci node'dan x ≈ 525,6'da bırakılır, x ≈ 532,6'da sağ kanca atılır, x ≈ 543'te bırakılır. Oyuncuya kalan pay
  gamepad ile bakılmadı (TE6).
- Koşunun pano dışında kalan başı kırpıldığı için bazı ekranlarda hazırlık payı kısadır (en kısa Dash-3 ve Swing-3).
- Bilinen görüntü sınırları: Jump-1'de hayalet panonun basamağında bir an kesilir; Climb-2 tuş satırı başlangıç
  noktasından bakınca kameranın sağından taşar; Swing-3 orta platformdan bakınca büyük oranda kadraj dışındadır;
  Swing-1 tuş satırı alttaki yaklaşma platformundan görünmez.
- Kare süresi (Editör Play Mode, ana iş parçacığı, üç ekran kapalı → açık): oda 6 ≈ 10,3 → 11,5 ms, oda 8 ≈ 10,4 →
  12,0 ms. Build'de ölçülmedi.
- Çekimler: [`../ui-research/tutorial-ekranlari/oyun/`](../ui-research/tutorial-ekranlari/oyun/).

## CRT: ekran filtrenin dışında nasıl kalıyor

Ekran sahnede normal bir nesnedir. Aynı nesneler bir de ayrı bir dokuya çizilir ve CRT'den önce sahneyle
karşılaştırılır: aynı olan piksel "ekranın önü boş" demektir. Ekranın üstüne çizilen her şey kendiliğinden "ön"
olur, öndeki nesneleri etiketlemek gerekmez.

`GhostScreenFeature` (`New Universal Render Pipeline Asset_Renderer`), `BeforeRenderingPostProcessing`'de iki geçiş:

1. **Temiz doku:** kamera boyutunda `R8G8B8A8_UNorm`, saydam siyaha temizlenir; `GhostScreen` rendering layer'ındaki
   renderer'lar kendi shader'larıyla çizilir.
2. **Maske** (`Hidden/GhostScreenMask`): CRT çözünürlüğünde (`CrtFilterVolume.pixelResolution`, kameranın Volume
   yığınından) `R8_UNorm`. `temiz.a > 0.5` ve sahne ile temiz dokunun en büyük kanal farkı `< 0.02` ise 1.

Dokular global değil `GhostScreenFrameData` ile `CrtRenderPass`'e taşınır. CRT materyali paylaşıldığı için
`_GhostScreenOn` her karede yazılır. `CRTFilter.shader` renk ayarlarından sonra, maske 1 olan CRT pikselinde
**temiz dokuyu** basar (sahne değil: öndeki nesnenin filtresiz kenarı sızardı).

Sahnede açık ekran yoksa (`GhostScreenCasters.Any` false) iki geçiş de eklenmez. Yalnız `CameraType.Game`.

## Ekrana nesne eklerken

- Renderer'ın Rendering Layer Mask'ine `GhostScreen` (bit 8) ekle ve ekranı `GhostScreenCasters.Register` ile yaz
  (`OnEnable` / `OnDisable`).
- **Shader ışıksız olmalı** (2D ışık okuyan `Sprite-Lit` temiz dokuda sahnedekiyle aynı çıkmayabilir; o piksel
  CRT'li kalır).
- Alfa doğru yazılmalı: temiz dokuda alfa 0.5'i geçmeyen piksel CRT'li kalır.
- Temiz dokuya post-processing uygulanmaz.
- Yarı saydam ekran parçalarının arkasında sahne görünüyorsa renkler eşleşmez, o piksel CRT'li kalır.

## Pano ve tel node (`GhostScreenPanel`)

`Configure(room, localRects, nodes)`: dikdörtgenler odanın yerelinde, node'lar her karede `Transform`'dan okunur.
En fazla 8 dikdörtgen ve 8 node; fazlası uyarı verir, ilk 8'i kullanılır. Pano taşınırsa ya da dikdörtgenler değişirse
`Configure` yeniden çağrılır. `SetGrabbed(i, on)` node'u beyazlatır ve küreyi %8 titretir. `ApplyClip(material)`
panonun dünya dikdörtgenlerini `RoomClip.cginc` kullanan bir materyale yazar (yumuşaklık 0).

- Tek mesh, `Background` 100, rendering layer `GhostScreen`. Açıkken kendini `GhostScreenCasters`'a yazar.
- `GhostScreenPanel.shader` her şeyi dünya koordinatında çizer ve panonun içinde alfa hep 1'dir: zemin `#04100c`,
  dışta 0,10 birim mürekkep, içinde 0,11 birim çerçeve `#2f9a5c`. Kenar testi dikdörtgenlerin birleşimine bakar,
  iç birleşime çizgi gelmez.
- Her node için gerçek dolu halkanın tel karşılığı: yarıçapı 1…10 birim 10 ince halka, renk `RampTex_10Rings`'ten
  (`#04586c` → `#1f8ba3`, `#362d70` → `#6a5fc4`), 0,4'ten sonra söner; 24 dönen ışın; 0,98 yarıçaplı tel küre ve
  dört köşe ayracı. Gerçek node'a dokunulmaz (`Default` 0, panonun önünde); dolu halka (`Background` -2) panonun
  altında kalır, dışarıda görünmeye devam eder.
- **Shader SRP Batcher'a girmemeli:** `_GhostNodeCount` `Properties`'te, `UnityPerMaterial` dışında durur. Girerse iki pano
  aynı anda çizilirken dikdörtgen ve node dizileri karışıyor (ikinci pano düz mürekkep rengi çıkıyor).
- `shader` ve `ramp` alanları bileşen eklenirken (`Reset`) kendiliğinden dolar.
- Zemin ya da ufuk çizgisi yoktur.
- **Kırpma değerleri her karede yazılır** (pano `LateUpdate`, hayalet materyalleri `GhostScreen`'de): editörde bir
  asset içe aktarılınca materyalin `Properties`'te olmayan değerleri silinir (`_RoomClipRectCount` 0'a döner, pano
  düz mürekkep rengi olur). Aynı tür bir değer eklersen bir kez yazıp bırakma.
- Yalnız `Node-Normal` içindir. Dışarıda `NodeHaloLink` ile birleşen halkalar (merkezleri yaklaşık 20 birimden
  yakın node'lar) içeride birleşmez, ayrı halka çizilir. Oda 10'un node'ları bundan uzak.

## Tel kafes hayalet (`GhostRole.Screen`)

Kayıt hayaletiyle aynı `GhostView`; `CreateFrom(..., role: GhostRole.Screen)` yalnız materyalleri, katmanı ve
eklentileri değiştirir. Hayalet ikinci bir oyuncu sanılmasın: dolu renk yok, tel.

- Yalnız gövde, gözler ve iki kol. Dash kopyası, iz, toz, işaret ve kâğıt kenar (`GhostOutlineCasters`) yok.
- Bütün parçalar `GhostScreen` rendering layer'ında, sorting layer `Background`; kendi sıralarıyla 200'den başlar
  (pano 100, tuşlar 900). Hayaleti `GhostScreenCasters`'a ayrıca yazmak gerekmez, pano yazıyor.
- `GhostWire.shader` (ışıksız, `LightMode` etiketsiz), dört mod: gövde, kol, el, düz.
  - Gövde: 2 ekran pikseli tam parlak siluet, `#04100c` dolgu, alfa 0,55 ince teller (enlem 0,17 birimde bir;
    boylam 0,55 yarıçaplı silindirin 22,5°'de biri, hayaletin dünya x'ine göre döner).
  - Kol: iki kenar ve 0,33 birimde bir enine tel. Bunun için kol çizgileri `LineTextureMode.Tile` (uv.x = dünya boyu).
  - Kol bir `LineRenderer`: kol modunda `unity_SpriteProps` ve `unity_SpriteColor` kullanılmaz (çizgide dolu değil;
    konum ya da alfa sıfırlanıp kol kayboluyordu). Testle yakalanmaz, çekimle bakılır.
  - El: yalnız siluet. Göz beyazı düz `#62ff9a`, göz bebeği ve kırpma `#04100c`.
  - Taç: 2 ekran piksellik `#ffc83d` çerçeve, içi `#04100c` (dolu değil); hak bitince çerçeve `#6f8f80`.
- Alfa vertex renginden; harmanlamada hedef alfa ayrı (`One OneMinusSrcAlpha`), panonun üstünde 1 kalır, yarı
  saydam pozda CRT'li sahne sızmaz.
- `GhostView.Materials`: pano kırpması için `panel.ApplyClip(material)`; yazılmazsa kırpma yoktur. Panonun dış
  kenarında kesilir (mürekkep ve çerçeve çizgisinin üstünden geçebilir).
- `SetFlash(true)`: göz bebeği dışında bütün teller beyaz.
- İç teller için gövde materyaline her karede `_WireOrigin` (gövdenin dünya konumu) yazılır. Aynı materyalle çizilen
  bir kopya (HE4'ün poz izi) kendi konumunu ve `_Flash`'ını `MaterialPropertyBlock` ile vermeli.
- Renkler ve `wireInnerAlpha`: `GhostVisualSettingsSO`.
- Edit Mode'da `GhostEyeSourceFactory.From` gözlerin varsayılan konumunu sıfır verir (`Awake` çalışmaz), gözler
  ayakta durur. Edit Mode önizlemesi (HE6) `GhostEyeSource`'un `Default...` alanlarını `null` yapmalı.

## Kayıt verisi ve oynatma

**`GhostDemoSO`** (`Rock The Game/Ghost Screen/Ghost Demo`): `GhostRecordingCodec` baytları, `trimStart`/`trimEnd`,
`slowWindow` + `slowScale` (0,25), `poseInterval` 0,10, `poseFade` 0,60, `waitSeconds` 1,60, `cues`, `showHolds`
(varsayılan kapalı), `climbButton` (`Both` / `Left` / `Right`).
`Recording` çözülür ve önbellekte tutulur; veri yoksa ya da bozuksa `null`, `Length` 0 (ekran yalnız panoyu çizer).

- **Zaman tabanları:** `slowWindow`, `GhostDemoClock.SampleTime` ve izin yaşı **kırpılmış** kayıt zamanında;
  `cues` **kırpılmamış** kayıt zamanında (kırpma sonradan değişince bozulmasın; tüketen `trimStart` çıkarır).
- `GhostDemoClock.Period` = `Length` + yavaşlamanın eklediği süre + `poseFade` + `waitSeconds`.
- `GhostCueExtractor.Extract`: yerden yukarı hızla (> 1 b/sn, dash değilken) ayrılma `Jump`; kancanın boştan doluya
  geçmesi `GrabRight`/`GrabLeft`; dash sayacının değişmesi `Dash`. Ölüm karesiyle komşu kareler sayılmaz.
  Tutunmada `GhostCue.AimDegrees` o karedeki oyuncu konumundan kanca ucuna yöndür (derece).
  Tırmanmaya giriş `Climb` (yön 90); tırmanma biterken yukarı hız > 1 ve 0,2 sn içinde duvardan uzaklaşma `WallJump`
  (yön duvarın tersi, 0 ya da 180). Duvardayken `Jump` yazılmaz. `Climb` ve tutunma cue'ları bırakılan anı
  `GhostCue.EndTime`'da taşır (0 = bitmedi).

**`GhostScreen`** (`GhostScreenPanel` ve `GhostScreenPrompts` ile aynı nesnede, odanın altında; alanlar `demo`, `rects`
oda yerelinde, `nodes`, `promptRows`, `refills`, `activeArea`):

- **Oynama alanı** (`activeArea`, oda yerelinde): oyuncu dışındayken hayalet, iz ve tuş sırası gizlenir, pano ve tel
  node'lar açık kalır; girince gösterim baştan başlar. Boyutu sıfırsa hep oynar. Seçili ekranda gizmo olarak görünür.
- `Room` üstte aranır; yoksa dikdörtgenler ebeveynin, o da yoksa nesnenin yerelindedir.
- Hayalet (`[Screen Ghost]`) ve iz (`[Screen Ghost Trail]`) sahne kökünde durur; ilk oynatma karesinde oyuncudan kurulur,
  ekranla birlikte yok edilir. Oyuncu ya da kayıt yoksa yalnız pano çizilir.
- Ekran kapanınca (nesne ya da bileşen) hayalet ve iz gizlenir, pano `SetShown(false)` ile çizimden ve
  `GhostScreenCasters`'tan çıkar; açılınca baştan başlar. Oda uyusun diye HE7'de ekran `DynamicContent` altına konmalı.
- **Saat ölçeksizdir** (`Time.unscaledDeltaTime`, `maximumDeltaTime` ile sınırlı); `PauseManager.BlocksGameplay` iken 0.
  Tutorial zamanı durdurur ya da yavaşlatırken ve hit-stop'ta ekran normal hızda akar. Hayaletin `GhostView`'ı kapalı
  tutulur ve `GhostScreen.TickGhost` aynı saatle sürer (kendi `LateUpdate`'i ölçekli); animatörü `UnscaledTime`,
  pause'da `speed` 0. Panonun ışın ve küre hareketi `_GhostTime` ile (shader `_Time`'ı ölçekli olduğu için).
  Kayıt aracı ise ölçekli zamanla kaydeder.
- Beyaz parlama: `IsDashing` ya da hız ≥ 60 b/sn. Node tutuldu: bir kanca ucu node'a 0,6 birimden yakın.
- Kayıt bitince canlı hayalet gizlenir, iz söner, bekleme sonunda baştan başlar.
- `DefaultExecutionOrder(200)`: iz, `GhostView` kolları `LateUpdate`'te çizdikten sonra kopyalanır.
- Edit Mode'da kendiliğinden oynamaz; `Tick(dt)` bir kare ilerletir (test ve çekim).

**`GhostScreenTrail`:** `poseInterval`'da bir, hayaletin açık renderer'ları aynı materyallerle kopyalanır. Havuz
`ceil(poseFade / poseInterval) + 1` poz, baştan kurulur. Her poz bir `SortingGroup` (`Background` 101–199, yeni üstte),
alfa `0.75 * (1 - yaş / poseFade)`. `_Flash`, `_Blend` ve `_WireOrigin` poz anındaki değerle
`MaterialPropertyBlock`'tan. `LineRenderer.widthCurve` okuması poz başına küçük bir yönetilen ayırma yapar.

**`PlayerFrameReader`** (`SelfRace/`): oyuncunun pozunu dünya koordinatında `RecordedFrame` yapar ve dash sayacını tutar.
`SelfRaceRoom` ve kayıt aracı bunu kullanır.

## Tuş sırası (`GhostScreenPrompts`)

Ekranda hangi tuşlara basıldığı: ikonlar sönük durur, hayalet o tuşa basınca yanar.

- **Sıra** (`GhostPromptRules.Build`, saf): `Jump` → A, `Dash` → X (`Classic`'te önünde sol stick ve dash yönü oku), `GrabRight`/`GrabLeft` → RT/LT. `Classic` modda
  her tetikten önce o kolun stick'i (sağ/sol) gelir, ikisi aynı anda yanar; stick'in yanında atış yönünü gösteren ok
  durur (`AimDegrees`). `Auto` (assisted) modda nişan alınmadığı için stick ve yön oku yoktur. Adımlar arasında `>`.
  `Climb` → `LB` `/` `RB` (ya da `climbButton`'daki tek tuş), ardından yukarı oklu sol stick. `WallJump` → oklu sol
  stick + A. İkisinde stick her iki nişan modunda da gösterilir (karakteri hareket ettirir, nişan değildir).
- **Basılı tut** (`showHolds`): tırmanma ve tetik ikonlarının altında bir çizgi durur (sönük, yanınca sarı); ikon,
  stick ve çizgi `EndTime`'da söner, iz sönene kadar beklemez. Kapalıyken davranış eskisi gibidir (oda 10).
- **Zaman:** cue'lar kırpılmamış zamandan `trimStart` çıkarılarak çevrilir; kırpılan kısımda kalanlar sıraya girmez.
  İkon, saat cue'ya gelince yanar, iz sönene kadar (`Length + poseFade`) yanık kalır, beklemede söner. Her tekrar ve
  her kapat-aç baştan başlar.
- **İki satır:** `promptRows` iki noktaysa sıra ilk `Dash`'te bölünür (`SplitRows`), satır sonunda `>` kalmaz.
- **Görünüş:** `promptRows` (oda yerelinde) her satırın ilk ikonunun merkezi, satır sağa uzar. İkon 1,24 birim; sönük alfa 0,32,
  yanık 1. Sprite'lar `FullGamepadInputs_Tileset`'in dolu kareleri (`Reset` ile dolar; HE7 prefab'ında dolu olmalı).
  `>` tel yeşili alfa 0,45; yön oku sönükken aynı, yanınca sarı `#ffdf3a`. Ölçüler mockup'tan (45 px = 1 birim).
- **Yay** (`UiSpring`, his ayarı, gamepad ile bakılmadı): sertlik 320, sönüm 20, yanarken itiş 12 (yaklaşık %30
  büyüyüp oturur; Play Mode ölçümü: tepe %34, ~0,06 sn'de, ~0,34 sn'de oturur). Ekranın saatiyle: pause'da durur.
- `Background` 900, rendering layer `GhostScreen`, yerleşik `Sprites/Default` (ışıksız, panonun üstünde hedef alfa 1).
  **İkonlarla okların materyali ayrı olmalı:** ortak materyalde toplu çizim dokuları karıştırıyor, ikonlar beyaz kare
  ya da görünmez çıkıyor. Testle yalnız ayrılık sabitlenir, görüntü çekimle bakılır.
- Ok sprite'ı kodda bir kez üretilir (`Sprite.OverrideGeometry` editörde geometriyi uygulamadı).
- Satır (`[Screen Prompts]`) sahne kökünde durur, ilk oynatma karesinde kurulur, ekran kapanınca yok edilir; oyuncu
  ya da kayıt yoksa hiç kurulmaz. Oynatma sırasında yeni nesne yaratılmaz. `GameplaySettingsSO.Changed`'e abonedir
  (nişan modu değişince hemen yeniden kurar), kapanınca bırakır.

## Gösterim kaydetmek

Hazırlık (Play Mode **dışında**): `Create > Rock The Game > Ghost Screen > Ghost Demo` ile bir asset aç, ekranın
`Demo` alanına ata, odayı kaydet. Play Mode'da atanan alan çıkışta kaybolur; demo atanmamışsa düğme kapalıdır.

1. **Hareketi yap.** Play Mode'da, ekranın olduğu odada, gamepad ile.
2. **Duraklat ve düğmeye bas.** Oyunun pause'u ya da editörün Pause'u; ekranı seç, **"Son hareketi kaydet"**.
   Son 8 saniye demoya yazılır, tuş sırası çıkarılır, asset hemen diske kaydedilir. `Ctrl+Z` eski kaydı getirir.
3. **Kırp.** Demo asset'inde `trimStart` / `trimEnd`. Play Mode'dan çıkınca ekranın inspector'ındaki **Zaman** kaydırıcısı
   kaydın o anını gösterir. İstersen `slowWindow`'u (kırpılmış zaman) iki tutunmanın arasına koy.

Yeni kayıt `trimStart`, `trimEnd` ve `slowWindow`'u sıfırlar (eski kayda aittiler); öteki ayarlar kalır.

## Dash, biten sapan hakkı ve yenileyici

- **Dash yönü:** `GhostCueExtractor` dash'te yönü, konumun en az 0,1 birim kımıldadığı ilk kareden alır (başta hit-stop).
- **Biten hak:** pozun `SlingshotExhausted`'ı `Screen` rolünde kol ve ele `_Exhausted` olarak yazılır (renk `#6f8f80`, taç
  `_Blend`'iyle aynı hız; parlama önceliklidir). İz pozu kendi anının değerini tutar.
- **Yenileyici** (`GhostScreen.refills`, en çok 4): panoda her biri için 1,7 birimlik `#1f6b45` disk ve dört köşe ayracı
  (disk `GhostScreenPanel.refillDisc` ile kapatılır; disksiz kelebeğin siyah çizgileri zeminde kayboluyor:
  [`he10/`](../ui-research/hayalet-ekran/he10/)). Kayıttaki yenilenme anında (`GhostDemoSO.refillTimes`: hak havada geri
  gelir; yere inince sayılmaz) ayraçlar beyaz parlayıp söner ve 0,35 sn'de 3,2 birime açılan bir halka çıkar. Yeni
  tekrarda geri gelir.

## Kayıt aracı (`GhostScreenEditor`, yalnız Editör)

- Kayıt `GhostScreen` içinde `#if UNITY_EDITOR` altında: `LateUpdate`'te `PlayerFrameReader` + `RoomSpace.ToLocal`,
  `RollingGhostRecorder(8 sn, 60 Hz)`. Build'de yoktur (30 Hz'de sapan bir karede 2,3 birim gider).
- Yalnız oda güncelken (`Room.IsCurrent`; oda yoksa hep) kaydeder; ekran kapanınca ya da oda değişince tampon atılır.
  Ölçekli zaman: pause ve hit-stop kaydı da durdurur.
- Kaydırıcı ekranın kendisini `Preview(zaman)` ile sürer: baştan alıp o ana kadar adımlar. Oyuncuyu **açık sahneden**
  alır (Prefab Mode'da da); sahnede oyuncu yoksa Console'a uyarı düşer. Göz varsayılanları Edit Mode'da boşaltılır.
- Önizleme nesneleri `HideAndDontSave`, sahne ve prefab kirlenmez; seçim değişince, inspector kapanınca, script
  reload'da ve Play'e girerken yok edilir. Edit Mode'da `GhostView.OnDestroy` çalışmadığı için hayaletin materyalleri
  `DestroyGhost`'ta ayrıca atılır.
- `GhostDemoSO` çözülen kaydı önbellekte tutar; `Undo` bayt dizisini yerinde yazdığı için önbellek `OnValidate`'te atılır.

## Denetim (`GhostScreenAudit`)

Ekranın inspector'ında ve **Rock The Game > Oda bağlantılarını denetle** çıktısında (`HayaletEkranı`):

- Kayıttaki bir kanca ucu hiçbir node'a 0,6 birimden yakın değil → node oynatılmış, yeniden kaydet.
- Ekranın listesindeki node `Node-Normal` prefab örneği değil → tel halka gerçek node'a uymaz. Yalnız Edit Mode'da: Play Mode'da prefab bağlantısı okunamaz.
- Hayaletin konumu pano dikdörtgenlerinin dışında → pano büyütülmeli ya da kayıt kırpılmalı.

Kanca ve yol yalnız kırpılan aralıkta denetlenir. Yolda yalnız karakterin merkez noktasına bakılır.

## Kod yolları

- `Assets/Scripts/New-Scripts/Player/Visual/GhostScreenCasters.cs`
- `Assets/Scripts/CRTEffect/GhostScreen/` (`GhostScreenFeature`, `GhostScreenPass`, `GhostScreenFrameData`),
  `Assets/Scripts/CRTEffect/CrtRenderPass.cs`
- `Assets/Scripts/New-Scripts/GhostScreen/` (`GhostScreen`, `GhostScreenPanel`, `GhostScreenTrail`,
  `GhostScreenPrompts`, `GhostPromptRules`, `GhostDemoSO`, `GhostDemoClock`, `GhostCueExtractor`, `RollingGhostRecorder`; assembly `RockTheGame.GhostScreen`, namespace `New_Scripts.GhostScreens`)
- `Assets/Scripts/New-Scripts/SelfRace/PlayerFrameReader.cs`
- `Assets/Scripts/New-Scripts/Editor/GhostScreenEditor.cs`, `GhostScreenAudit.cs`
- `Assets/Scripts/New-Scripts/Multiplayer/Ghost/` (`GhostView`, `GhostInkMaterials`, `GhostArms`, `GhostVisualSettingsSO`)
- `Assets/Shader/GhostScreenPanel.shader`, `GhostWire.shader`, `GhostScreenMask.shader`, `CRTFilter.shader`
- Test: `Assets/Tests/EditMode/GhostScreen/` (`GhostScreenCastersTests`, `GhostScreenPanelTests`,
  `GhostScreenRoleTests`, `GhostDemoSOTests`, `GhostDemoClockTests`, `GhostCueExtractorTests`, `GhostScreenTests`,
  `GhostPromptRulesTests`, `GhostScreenPromptsTests`, `RollingGhostRecorderTests`, `GhostScreenAuditTests`,
  `GhostScreenEditorTests`)
