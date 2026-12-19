# Hayalet ekranı: öğretici odalarda tel kafes gösterim (HE1–HE8)

> **Uygulayan ajan için:** görev görev ilerle (`superpowers:executing-plans`), adımları `- [ ]` ile işaretle.
> Tasarım kaynağı: [`ui-research/hayalet-ekran/index.html`](ui-research/hayalet-ekran/index.html) (görünüm D · Tel kafes, node halkası "Ekranda tele döner").
> Çizim ölçüleri orada `wire()`, `ball()`, `wireNode()`, `wireHalo()`, `panel()` içinde; 45 px = 1 birim.

**Amaç:** Odanın arka planında duran bir ekran, kayıtlı bir hayaletle sapan gibi bir hareketin nasıl yapıldığını ve
hangi tuşlara basıldığını gösterir. Ekran CRT filtresinden geçmez, önünden geçen oyuncu geçer.

**Yaklaşım:** Ekran sahnede normal bir nesnedir (Background katmanı). Aynı nesneler bir de ayrı bir dokuya çizilir.
CRT'den önce sahne ile bu doku karşılaştırılır: aynı olan piksel "ekranın önü boş" demektir ve CRT orada temiz dokuyu basar.
Hayalet, mevcut kayıt sistemi (`GhostRecording`) ve `GhostView` ile oynatılır, yalnız materyali değişir.

## Kararlar

| Konu | Karar | Kimden |
|---|---|---|
| Ekran CRT dışında, öndeki oyuncu CRT'li | Evet | Kullanıcı |
| Görünüm | Tel kafes; karakterin silueti net kalır | Kullanıcı (2026-12-19) |
| Gerçek node | Oyundakiyle birebir, dokunulmaz | Kullanıcı |
| Node halkası | Ekranın içinde tele döner, dışında dolu kalır | Kullanıcı (2026-12-19) |
| Zemin / ufuk çizgisi | Yok | Kullanıcı |
| İlk hareket | Sapan. Wavedash ve sallanma aynı araçla sonra kaydedilir | Kullanıcı "slingshot falan" dedi; sıra öneri |
| Zaman | Ölçekli zaman: pause'da ve tutorial zamanı durdurduğunda ekran da durur | Öneri |
| Ses, titreşim | Yok | Öneri |
| Hangi oda | **Açık**, HE7'de kullanıcı seçer | – |

**Başarısızlık sayılır:** oyuncu ekranın önünde filtresiz görünürse; iris, pause ya da ölüm efekti ekranın arkasında
kalırsa; hayalet ikinci bir oyuncu sanılırsa; ekran yokken CRT görüntüsü bugünkünden farklıysa.

## Neden karşılaştırma, neden etiketleme değil

Öndeki her nesneyi (oyuncu, toz, platform, iris, pause) tek tek maskeye etiketlemek kırılgan: unutulan nesne filtresiz
görünür. Karşılaştırmada sahnede ekranın üstüne çizilen her şey kendiliğinden "ön" olur. Yanlış eşleşme de zararsızdır,
çünkü yalnız renkler zaten aynıysa olur. Kamera renk dokusunda alfa yok, alfayla işaretleme bu yüzden elendi.

## Genel kısıtlar

- Yeni rendering layer: `GhostScreen`, indeks 3, bit değeri **8** (`Default` 1, `PlayerOutline` 2, `GhostOutline` 4).
- Sıralama: pano `Background` 100, hayalet parçaları `Background` 200 + kendi sırası, tuşlar `Background` 900.
  Bugün Background'da en yüksek sıra 5, dolu halka −2; gerçek node `Default` 0, yani panonun önünde kalır.
- Renkler: zemin `#04100c`, tel `#62ff9a`, taç `#ffc83d`, hakkı bitmiş taç `#6f8f80`, çerçeve `#2f9a5c`, mürekkep `#1d1a24`.
- Zamanlar: poz aralığı 0,10 sn, poz sönmesi 0,60 sn, iki tekrar arası 1,60 sn. Hepsi SO'da, his ayarı kullanıcının.
- Ekran yokken maliyet sıfır: iki ek geçiş de hiç eklenmez.
- `.unity` dosyası elle yazılmaz, oda işi prefab üzerinde `unity command eval` ile. Play Mode'dan önce kullanıcıya sor.
- Çalışma ağacındaki ilgisiz değişikliklere dokunma, push yok. Başka ajan editörü kullanıyorsa başlama.
- Her görevin sonunda: derleme temiz, ilgili testler `--filter` ile geçer, tek commit.

## Dosyalar

| Dosya | İş |
|---|---|
| `New-Scripts/Player/Visual/GhostScreenCasters.cs` | Açık ekran var mı (`GhostOutlineCasters` kalıbı). Runtime'da, CRT tarafı görebilsin |
| `Assets/Scripts/CRTEffect/GhostScreen/GhostScreenPass.cs`, `GhostScreenFeature.cs`, `GhostScreenFrameData.cs` | Temiz doku ve maske |
| `Assets/Shader/GhostScreenMask.shader`, `CRTFilter.shader`, `CRTEffect/CrtRenderPass.cs` | Karşılaştırma ve CRT'de birleştirme |
| `New-Scripts/GhostScreen/` + `RockTheGame.GhostScreen.asmdef` | Aşağıdakilerin hepsi. Referans: Runtime, Multiplayer, SelfRace |
| `…/GhostDemoSO.cs`, `RollingGhostRecorder.cs`, `GhostCueExtractor.cs`, `GhostDemoClock.cs` | Kayıt verisi ve saf mantık |
| `…/GhostScreen.cs`, `GhostScreenPanel.cs`, `GhostScreenTrail.cs`, `GhostScreenPrompts.cs` | Sahne bileşenleri |
| `Assets/Shader/GhostScreenPanel.shader`, `GhostWire.shader` | Pano ve tel çizimi |
| `New-Scripts/SelfRace/PlayerFrameReader.cs` | `SelfRaceRoom.ReadFrame`'den çıkarılır, ikisi de kullanır |
| `New-Scripts/Editor/GhostScreenEditor.cs` | "Son hareketi kaydet" ve denetim |
| `Assets/Tests/EditMode/GhostScreen/` | Testler. Test ve Editor asmdef'lerine yeni assembly eklenir |

## Gözden kaçabilecekler

Her biri parantezdeki görevde testle ya da çekimle sabitlenir.

1. Node kayıttan sonra oynatılmış: hayalet boşluğa tutunur. Editör uyarısı beklenir (HE6).
2. Assisted modda sağ/sol nişan tuşu gösterilmez; ayar oyun içinde değişince ekran hemen güncellenir (HE5).
3. Oyuncu ekranın önündeyken iris ya da pause açılır: onlar üstte ve CRT'li kalır (HE1).
4. Kayıt boş, bozuk ya da atanmamış: pano boş durur, hata yağmaz (HE4).
5. Oda uyur ve yeniden uyanır: hayalet sahne kökünde durduğu için gizlenmeli, dönüşte baştan başlamalı (HE4).

---

## HE1: Ekranı CRT dışında basan geçişler #code

**Verir:** `static class GhostScreenCasters { Register(GameObject); Unregister(GameObject); bool Any }` (`Any` yalnız hiyerarşide açık olanları sayar);
`GhostScreenFrameData : ContextItem { TextureHandle Color; TextureHandle Mask; }`.

- [ ] Test `GhostScreenCastersTests`: boşken `Any` false; kayıttan sonra true; nesne kapatılınca false; yok edilince false. Önce başarısız olduğunu gör.
- [ ] `GhostScreenCasters`'ı yaz, testi geçir.
- [ ] `GhostScreen` rendering layer'ını ekle (TagManager, `unity command eval`). Renderer asset'ine `GhostScreenFeature`'ı `PlayerOutlineFeature`'ın yanına ekle. Feature yalnız `CameraType.Game` ve `GhostScreenCasters.Any` iken geçiş ekler.
- [ ] `GhostScreenPass`, `renderPassEvent = BeforeRenderingPostProcessing`, iki raster geçişi:
  1. **Temiz doku:** kamera boyutunda `R8G8B8A8_UNorm`, saydam siyaha temizlenir. `RendererListDesc` `PlayerOutlinePass`'teki gibi, farkları: `renderingLayerMask = 8`, `sortingCriteria = CommonTransparent`, `overrideShader` yok.
  2. **Maske:** CRT çözünürlüğünde `R8_UNorm` (480×360, boyut seçimi `PlayerOutlinePass` ile aynı; Volume kameranın kendi yığınından, `CrtRenderPass` gibi). `temiz.a > 0.5` ve sahne ile temiz dokunun en büyük kanal farkı `< 0.02` ise 1. İki doku da piksel merkezinde aynı sampler ile okunur.
  Tutamaçlar global doku değil `frameData` ile taşınır: global olanlar erken geri veriliyor (`PlayerOutlinePass`'teki not).
- [ ] `CrtRenderPass`: `frameData.Contains<GhostScreenFrameData>()` ise iki dokuyu `UseTexture` ile bağla ve `_GhostScreenOn` = 1, değilse 0. Materyal paylaşıldığı için 0 her karede yazılmalı.
- [ ] `CRTFilter.shader`, 16. adımdan sonra, 17'den önce (`uv` bükülmüş, `snappedUV` CRT ızgarasındaki koordinat):

```hlsl
if (_GhostScreenOn > 0.5)
{
    half  open   = SAMPLE_TEXTURE2D(_GhostScreenMask, sampler_PointClamp, snappedUV).r;
    half4 screen = SAMPLE_TEXTURE2D(_GhostScreenColor, sampler_LinearClamp, uv);
    color = lerp(color, screen.rgb, step(0.5, open) * screen.a * bounds);
}
```
  Sahne değil temiz doku örneklenir; yoksa oyuncunun filtresiz kenarı CRT pikselinin çevresinden sızar.
- [ ] Çekimle doğrula (Edit Mode, geçici düz renkli sprite, katman biti 8, önünde oyuncu kopyası): sprite'ta tarama çizgisi yok, oyuncuda var; UI katmanına konan yarım saydam bir sprite ekranı CRT'li örter. Geçici nesneleri sil.
- [ ] Ekran nesnesi yokken bu görevden önceki ve sonraki aynı kare çekimini piksel piksel karşılaştır: fark 0.
- [ ] `docs/systems/player-outline.md` kalıbında kısa `docs/systems/ghost-screen.md` aç (CRT bölümü). Commit.

## HE2: Pano ve tel node #code

**Verir:** `GhostScreenPanel.Configure(Transform room, IReadOnlyList<Rect> localRects, IReadOnlyList<Transform> nodes)`,
`SetGrabbed(int nodeIndex, bool grabbed)`, `ApplyClip(Material)`.

- [ ] Test `GhostScreenPanelTests`: iki dikdörtgenli L biçim iki quad'lık mesh verir; `ApplyClip` sonrası materyalde `_RoomClipRectCount` 2 ve dikdörtgenler dünya koordinatında; 8'den fazla dikdörtgen ya da node uyarı verir ve ilk 8'i kullanır.
- [ ] `GhostScreenPanel`: tek mesh, `Background` 100, katman biti 8. Kırpma için `RoomClip.cginc` yeniden kullanılır (`_RoomClipRects`, yumuşaklık 0).
- [ ] `GhostScreenPanel.shader` (LightMode etiketsiz), dünya koordinatıyla:
  - Zemin opak `#04100c`; panonun içinde alfa hep 1. Dışta 0,10 birim mürekkep, onun içinde 0,11 birim çerçeve. Kenar = nokta içeride ama 8 yönde kaydırılmış noktalardan biri dışarıda; L'nin iç birleşimine çizgi gelmez.
  - Her node için yarıçapı 1…10 birim olan 10 ince halka (kalınlık 0,045). Renk `RampTex_10Rings`'ten; `#04586c` yerine `#1f8ba3`, `#362d70` yerine `#6a5fc4` (koyu zeminde kayboluyorlar). Alfa `0.18 + 0.5 * f`; `f`, 0,4'e kadar 1, sonra `pow(1-(q-0.4)/0.6, 0.96)`.
  - 24 ışın, 1,33 birimden 10 birime, alfa 0,10, saniyede 0,05 radyan döner.
  - Tel küre yarıçapı 0,98 birim, yarıçapı 1,38 birimlik dört köşe ayracı. Tutulunca beyaz ve %8 titreşir. Küre çizgileri `ball()`'daki gibi.
- [ ] Node'lar her karede `Transform`'dan okunur. Yalnız `Node-Normal` desteklenir; diğerlerinin halkası farklı, HE6 denetimi uyarır.
- [ ] Oda 10'da geçici panoyla çek: dolu halka panonun kenarında aynı yarıçapta tele dönüyor, gerçek node değişmemiş. Geçiciyi sil. Commit.

## HE3: Tel kafes hayalet #code

**Verir:** `GhostRole.Screen`; `GhostView` bu rolle kurulunca tel materyallerle gelir.

- [ ] Test `GhostScreenRoleTests` (gerçek `Player.prefab`): bütün renderer'larda bit 8 var, bit 4 yok; katman `Background`, sıra ≥ 200; `GhostOutlineCasters.Any` değişmez; `Recording` ve `Rival` rollerinin materyal, katman ve sırası bugünküyle aynı.
- [ ] `GhostVisualSettingsSO`: `wireShader` ve yukarıdaki tel renkleri; `outlineRenderingLayer` role göre seçilir. `GhostInkMaterials`'a `Arm` materyali eklenir (`Screen` dışında `Ink` ile aynı nesne); `GhostArms` `Ink` yerine onu alır. `Screen`'de: `Body` ve `Arm` tel, `Paper` `#62ff9a`, `Ink` (göz bebeği) `#04100c`.
- [ ] `GhostView.CreateFrom`: `Screen` rolünde dash efekti, toz ve işaret kurulmaz, `GhostOutlineCasters`'a kaydolmaz, sıra ve katman sonda toplu yazılır.
- [ ] `GhostWire.shader`, sprite ve `LineRenderer` için tek pass:
  - Siluet: opak pikselin `fwidth(uv)` ile 2 ekran pikseli ötesindeki 8 komşudan biri saydamsa ya da 0–1 dışındaysa tam parlak tel. Kol için ayrı kod gerekmez.
  - İç: `#04100c` dolgu. Üstüne alfa 0,55 ince teller: enlem her 0,17 birimde, boylam `asin(clamp(x/0.55,-1,1))` açısının her 22,5 derecesinde; açıya dünya x × 0,45 eklenir, koşarken döner. Kolda yalnız enine teller, 0,33 birimde bir.
  - Taç pikselleri (`GhostInk`'teki renk eşleşmesi) `#ffc83d`, `_Blend` ile `#6f8f80`. `_Flash` 1 iken bütün teller beyaz. Alfa vertex renginden.
  - `RoomClipMask` ile kırpılır: kol panonun dışına taşmaz.
- [ ] Yan yana çekim: mockup ve oyun, ortho 12 ve 20. Siluet okunmuyorsa iç tel alfasını düşür, dış çizgiyi değil. Commit.

## HE4: Kayıt verisi ve oynatma #code

**Verir:**

```csharp
public enum GhostInputStep { Jump, GrabRight, GrabLeft, Dash }
[Serializable] public struct GhostCue { public float Time; public GhostInputStep Step; }
public sealed class GhostDemoSO : ScriptableObject {
    public float trimStart, trimEnd;          // saniye, kaydın başından ve sonundan
    public Vector2 slowWindow;                // kırpılmış kayıt zamanı; x == y ise yavaşlama yok
    public float slowScale = 0.25f;
    public float poseInterval = 0.10f, poseFade = 0.60f, waitSeconds = 1.60f;
    public List<GhostCue> cues;
    public GhostRecording Recording { get; }  // GhostRecordingCodec ile çözülür, önbellekli; bozuksa null
    public float Length { get; }
    public void SetRecording(GhostRecording recording);
}
public static class GhostDemoClock {          // duvar saati -> kayıt zamanı
    public static float Period(GhostDemoSO demo);
    public static float SampleTime(GhostDemoSO demo, float elapsed);   // Length'i aşarsa oynatma bitti
}
public static class GhostCueExtractor { public static List<GhostCue> Extract(GhostRecording r); }
```

- [ ] Testler `GhostDemoClockTests`: yavaşlama yokken `SampleTime(t) == t`; pencere içinde hız `slowScale`, sonrasında kesintisiz; `Period = Length + yavaşlama farkı + poseFade + waitSeconds`.
- [ ] Testler `GhostCueExtractorTests`: yerden yukarı hızla ayrılma → `Jump`; kanca ucunun boştan doluya geçmesi → `GrabRight`/`GrabLeft`; `DashCount` artışı → `Dash`; sapanda sıra Jump, GrabRight, GrabLeft.
- [ ] Testler `GhostDemoSOTests`: yaz-oku aynı kareleri verir; bozuk veri `Recording == null`, `Length == 0`; `trimStart + trimEnd` kayıttan uzunsa `Length == 0`.
- [ ] `PlayerFrameReader`'ı `SelfRaceRoom.ReadFrame` ve dash sayacından çıkar. `SelfRace` testleri değişmeden geçer.
- [ ] `GhostScreen` bileşeni (odanın altında): alanlar `demo`, `rects`, `nodes`. `OnEnable` baştan başlatır ve `GhostScreenCasters`'a kaydolur; `OnDisable` hayaleti ve izleri gizler, kaydı siler; `OnDestroy` hayaleti yok eder. Poz `RoomSpace.ToWorld` ile çevrilir, `SelfRaceRoom` ile aynı kaynaklardan kurulan `GhostView`'a verilir. Oyuncu yoksa ya da kayıt `null` ise yalnız pano çizilir.
- [ ] Beyaz parlama: `IsDashing` ya da hız büyüklüğü ≥ 60 (sapan 70 b/sn; `SlingshotState` kayıtta ayrı bayrak değil). Node "tutuldu": kanca ucu node'a 0,6 birimden yakın.
- [ ] `GhostScreenTrail`: `poseInterval`'da bir hayaletin açık renderer'larının kopyası (sprite + dönüşüm ya da çizgi noktaları). Alfa `0.75 * (1 - yaş/poseFade)`, parlama poz anındaki değerle `MaterialPropertyBlock`'tan. Havuz `ceil(poseFade / poseInterval) + 1` poz; oynatma sırasında yeni nesne yaratılmaz. Yaş kayıt zamanıyla işler.
- [ ] Test `GhostScreenTests`: demo `null` iken istisna yok; kapat-aç sonrası süre 0 ve iz yok; kapalıyken hayalet görünmez. Commit.

## HE5: Tuş sırası #code

**Verir:** `GhostPromptRules.Build(IReadOnlyList<GhostCue> cues, NodeAimMode aim) -> List<GhostPrompt>`;
`struct GhostPrompt { UIAnimations Icon; float LitTime; bool ArrowAfter; float? AimDegrees; }`.

- [ ] Testler `GhostPromptRulesTests`, sapan için: `Classic` → A, sağ stick, RT, sol stick, LT; `Auto` → A, RT, LT. `Dash` → dash tuşu. Stick ve tetiği aynı anda yanar. Boş liste → boş sıra.
- [ ] `GhostScreenPrompts`: ikonlar `Tutorial-Animation.prefab`'ın kullandığı atlastan durağan sprite (yeni sprite çizme), 1,24 birim boy, `Background` 900, katman biti 8. Başlangıç noktası `GhostScreen.promptOrigin`. Sönükken alfa 0,32; sırası gelince 1 ve `UiSpring` ile büyüyüp oturur. Stick'ten sonra kancanın yönünü gösteren ok.
- [ ] `GameplaySettingsSO.Changed`'e abone ol ve sırayı yeniden kur; `OnDisable`'da bırak. Aboneliği ayar değiştiren bir testle doğrula. Commit.

## HE6: Kayıt aracı ve denetim #code

**Verir:** `RollingGhostRecorder(float seconds, float frameRate)`; `Tick(float deltaTime, RecordedFrame frame)`, `GhostRecording Snapshot()`.

- [ ] Testler `RollingGhostRecorderTests`: 8 sn'lik tampon 20 sn sonra yalnız son 8 sn'yi verir; sıra korunur; boşken `Snapshot()` null.
- [ ] Play Mode'da, yalnız Editör: oda açıkken son 8 sn 60 Hz kaydedilir (30 Hz'de sapan bir karede 2,3 birim gider). `GhostScreen` inspector'ında **"Son hareketi kaydet"**: tamponu `demo`'ya yazar, `cues`'u çıkarır, `Undo` kaydeder. Hareketi yap, düğmeye bas, `trimStart`/`trimEnd` ile kırp.
- [ ] Inspector'da zaman kaydırıcısı: Edit Mode'da kaydın bir anını gösterir. Oluşan geçici nesneler `HideAndDontSave`.
- [ ] Denetim, test `GhostScreenAuditTests`: kayıttaki bir kanca ucu hiçbir node'a 0,6 birimden yakın değilse "node oynatılmış, yeniden kaydet"; node `Node-Normal` değilse; hayalet yolu panonun dışına çıkıyorsa uyarı. Commit.

## HE7: Sapan ekranını odaya koy #level

Önce kullanıcıya sor: **hangi oda** (aday: oda 10; kamerası ortho 20, 30 × 15 birimlik pano sığar, ama orada zaten zaman
durduran sapan tutorial'ı var). Oda 10 prefab'ında kaydedilmemiş değişiklik varken başlama.

- [ ] `GhostScreen` prefab'ını oda prefab'ına koy. Mockup'taki L biçim: solda 11 × 10, sağda 19 × 15 birim.
- [ ] Sapanı kullanıcı gamepad ile yapar ve kaydeder (hareketin hissi onun). Kırp, `slowWindow`'u iki tutunma arasına koy.
- [ ] Çekim al: oda ölçeğinde, oyuncu önündeyken, assisted modda. `docs/ui-research/hayalet-ekran/` altına koy.
- [ ] `ghost-screen.md`'yi tamamla, `docs/systems/README.md`'ye ve ilgili tutorial belgesine bağla. Tam PlayMode paketini çalıştır. Commit.

## HE8: Hayalet ekranı gözle ve gamepad testi #test

- Hareket ekrandan anlaşılıyor mu, yazı olmadan sapan yapılabiliyor mu?
- Poz aralığı, sönme, bekleme ve yavaşlama rahat mı? Siluet koşarken ve sapanda okunuyor mu?
- Ekranın önünden geçerken oyuncu CRT'li mi; ölüm, oda geçişi ve pause sırasında ekran doğru örtülüyor mu?
- Ekran dikkat dağıtıyor mu, gerçek node'u bulmayı zorlaştırıyor mu?

Sıra: HE1 → HE2 → HE3 → HE4 → HE5 ve HE6 (birbirinden bağımsız) → HE7 → HE8.
En riskli parça HE1: çekimleri tutmazsa dur ve bildir, sonraki görevlere geçme.

---

# İkinci ekran: oda 10'un ikinci kısmı (HE9–HE12)

*2026-12-19. Durum: plan, kod yok. Ön koşul: HE7 bitmiş ve kullanıcı birinci ekranın yerleşimini görmüş olmalı.*

**Amaç:** Sütundan sonraki ekran üç şeyi sırayla gösterir: N2'den sapan → sapan hakkı biter → kelebeğe dash hakkı
yeniler → N3'ten bir sapan daha. Öğretilen yeni şey ortadaki adım; sapanın kendisini birinci ekran anlattı.

## Kararlar (hepsi öneri, kullanıcı onaylar)

| Konu | Öneri | Neden |
|---|---|---|
| Kaç pano | Tek, sağa doğru yükselen iki basamaklı pano | Adımlar birbirine bağlı; iki ayrı ekranda "dash hakkı yeniledi" bağı kopar |
| Zaman durunca | Ekran **oynamaya devam eder**, yalnız pause'da durur | HE7 çekimi `4-zaman-durdu.png`: oyuncu N1'de donduğunda hayalet de başlangıçta donuk, tuşlar sönük. İpucu tam gereken anda yok. İki ekranı da kapsar, önceki "ekran da durur" önerisinin yerini alır |
| Tuş sırası | İki satır: N2'nin üstünde A + sapan, N3'ün üstünde dash + sapan | Normal modda tek satır yaklaşık 25 birim tutuyor |
| Hak bitti | Hayaletin kolları sönük `#6f8f80`, kelebekten sonra yine parlak | Bugün ekranda sapan hakkı görünmüyor, yalnız dash hakkı (taç) görünüyor |
| Kelebek | Gerçeği yerinde kalır. Panoda arkasına koyu yeşil disk ve dört köşe ayracı | Siyah çizgileri `#04100c` üstünde kayboluyor |
| İki ekran birden | Yalnız oyuncunun bulunduğu kısmın ekranı oynar, öbürünün panosu boş durur | Kadraj 71 birim; sütunda iki hayalet aynı anda görünebilir |
| Eski tuş ikonları | `Hint-DashAim`, `Hint-DashPress`, `Hint-SlingshotAgain` ikonları da kapanır | (760, 72.6) ve (776, 81) civarındalar, panonun üstüne düşerler |

## Yerleşim (dünya koordinatı, HE11'de ölçülür)

Bilinen noktalar: sütun x 731–739, üst y 49 · N2 (749.18, 56.75) · sapan sonu yaklaşık (761–764, 64) ·
kelebek (768.5, 64.2) · dash sonu yaklaşık (770, 65) · N3 (776, 70) · çıkış x 801, y 72.

- **Alt basamak:** x 735–757, y 49–63. Hayaletin sütundaki kalkışı, N2 ve ilk sapan. Tuş satırı 1 üst kenarında.
- **Üst basamak:** x 757–787, y 56–80. Kelebek, N3 ve son sapanın başı. Tuş satırı 2 üst kenarında, yaklaşık 12,5 birim.
- Kayıt, hayalet sağ kenara varmadan kırpılır; çıkış bloğuna iniş gösterilmez.
- Pano kadrajın yaklaşık üçte birini kaplar. Fazla gelirse önce sağ kenar N3'e doğru çekilir.

## HE9: Ekran, tutorial zamanı durdurunca da oynasın #code

Saat kısmı `94885ec` ile yapıldı: `GhostScreen` ölçeksiz akar, `PauseManager.BlocksGameplay` iken durur; hayalet, animator,
tuşlar ve pano (`_GhostTime`) aynı saati kullanır. **Kalan:**

**Verir:** `GhostScreen.activeArea` (`Rect`, oda yerelinde; boyutu sıfırsa hep oynar).

- [ ] Test: `Time.timeScale` 0 iken ekranın süresi ilerler, pause'da ilerlemez (`timeScale` her çıkışta geri verilir).
- [ ] Test: oyuncu `activeArea` dışındayken hayalet, iz ve tuşlar gizli, pano ve node'lar açık; girince gösterim baştan başlar; boyut sıfırken eski davranış aynen.
- [ ] Seçilen ekranın dikdörtgeni editörde gizmo olarak görünür. `ghost-screen.md` güncellenir. Commit.

## HE10: Dash, hak bitmesi ve kelebek #code

**Verir:** `GhostScreen.refills` (`Transform[]`, en çok 4); `GhostScreen.promptRows` (`Vector2[]`, `promptOrigin`'in yerini alır,
eski değer `FormerlySerializedAs` ile taşınamaz, birinci ekran elle geçirilir);
`GhostPromptRules.SplitRows(prompts, int rowCount) -> List<List<GhostPrompt>>`; `GhostDemoSO.refillTimes` (`List<float>`, kırpılmamış zaman).

- [ ] Testler `GhostCueExtractorTests`: `Dash`'in `AimDegrees`'i, dash başladıktan sonra konumun en az 0,1 birim değiştiği ilk karedeki yön (başta hit-stop var). Havadayken `SlingshotExhausted` true → false ise `refillTimes`'a yazılır; yere inince yazılmaz.
- [ ] Testler `GhostPromptRulesTests`: `Classic`'te dash, sol stick + ok + X; `Auto`'da yalnız X (tutorial orada nişan adımını atlıyor). İki satırda ikinci satır ilk `Dash`'te başlar; tek satırda hiçbir şey bölünmez; satır sonunda `>` kalmaz.
- [ ] Kayıt düğmesi `refillTimes`'ı da yazar; `Undo` geri alır.
- [ ] `GhostWire`: kol ve el için `_Exhausted` (0–1), renk `#6f8f80`. `GhostView` yalnız `Screen` rolünde pozun `SlingshotExhausted`'ından yazar, taç `_Blend`'iyle aynı hızda. Parlama önceliklidir. İz pozu değeri kendi anından alır (`MaterialPropertyBlock`).
- [ ] Pano: her `refills` için yarıçapı 1,7 birim `#1f6b45` disk ve dört köşe ayracı, konum her karede `Transform`'dan. Hayalet alınca ayraçlar beyaz parlar, 0,35 sn'de 3,2 birime açılan halka çıkar ve ayraçlar söner; tekrar başında geri gelir.
- [ ] Çekim: kelebek diskli ve disksiz, ortho 20. Siyah çizgiler okunmuyorsa disk açılır. **Görünüşü kullanıcı seçer**, sonra commit.

## HE11: İkinci ekranı oda 10'a koy ve kaydet #level

- [ ] Eski tutorial bileşeni yalnız çalışan Play Mode kopyasında kapatılıp hareket script ile oynatılır: sütundan zıpla, N2'ye sağ + sol kanca, sapan, kelebeğe dash, N3'e sağ + sol kanca, sapan. `DashAssistPoint` kelebeğe script ile kurulur; yoksa dash 8 yöne yuvarlanır ve 1–2 birim ıskalar. Adımlar `SlingshotTutorialTests`'te var.
- [ ] Hareket kayıt tamponuna (8 sn) sığmalı. Kırp; `slowWindow` sapan sonundan kelebeğin alınmasına kadar.
- [ ] Ekran `DynamicContent` altında; node'lar N2 ve N3, `refills` kelebek. İki ekranın `activeArea`'sı sütunda ayrılır (x ≈ 728) ve çakışmaz.
- [ ] Üç eski ipucu grubunun ikonları kapanır. Tutorial'ın zaman durmaları, kamerası ve dash yardımı aynen çalışır.
- [ ] Çekimler: sütundan bakış, kelebekte zaman durmuşken, N3'te zaman durmuşken, assisted mod. Tuşlar oyuncunun, kelebeğin ve node'ların arkasında kalmamalı. Node, kelebek ve zemin oynatılmaz.
- [ ] `ghost-screen.md` ve `slingshot-tutorial.md` güncellenir, tam PlayMode paketi koşar. Oda prefab'ı, kullanıcı yerleşimi görene kadar commit edilmez.

## HE12: İkinci ekran gözle ve gamepad testi #test

- Yazı olmadan "hakkım bitti, kelebek yeniliyor" anlaşılıyor mu?
- Zaman durunca oynayan ekran yardım mı ediyor, dikkat mi dağıtıyor?
- İki satırlı tuş sırası doğru sırayla okunuyor mu? Kelebek panonun önünde rahat seçiliyor mu?
- Sütunda dururken hangi ekrana bakılacağı belli mi?

Sıra: HE7 onayı → HE9 → HE10 → HE11 → HE12. HE9 birinci ekranı da düzeltir, ikinci ekrandan vazgeçilse bile yapılmalı.
