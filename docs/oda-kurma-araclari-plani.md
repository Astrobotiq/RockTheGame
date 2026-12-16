# Oda kurma araçları: bir odayı 3–4 saatten 1–2 saate

*2026-12-13, plan. Beyin fırtınası (üç agent: akış denetimi, dış araştırma, oyuna özel fikirler) ve sonuç sayfası: https://claude.ai/artifact/XgFXuYEyDKqeEqaQAD1FgN. Task'lar `TASKS.md`'de OA1–OA22.*

> **Ajanlar için:** Her `#code` task'ı ayrı bir oturumda, `superpowers:executing-plans` ya da `subagent-driven-development` ile uygulanır. Proje kuralları (`CLAUDE.md`) geçerli: derleme temiz, ilgili EditMode testi `--filter` ile, oyuncu koduna dokunan task'ta commit öncesi PlayMode paketi. Editör kullanıcının canlı oturumu: Play'e girmeden ya da sahne/prefab kaydetmeden önce sor.

## Neden

Geliştirici (level designer) bir odayı 3–4 saatte kuruyor. Görüşmeden çıkanlar:

- Duvar bandını rule tile + fırçayla boyamaya **devam edecek**; oda biçimi/boyu için araç **istemiyor** (sütun ekle/sil, dikdörtgen kabuk önerileri reddedildi, 2026-12-13).
- Odanın boyu içeriğe göre değişiyor, sabit bir kural yok.
- Zaman test ederken odayı tekrar tekrar düzenlemeye gidiyor.

Bu yüzden araçlar **test döngüsünü**, **yerleştirme/ayarı** ve **bitirme kontrolünü** hızlandırır; zemin boyamaya dokunmaz.

**Hedef dışı:** karo boyama, oda boyutlandırma, LDtk/Tiled'a geçiş, oyun içi seviye editörü.
**Başarısızlık sayılır:** araç sahneye habersiz yazarsa ya da kaydederse; editör dışı derlemeye (build) sızarsa; oda geçişini (`RoomTracker`) ya da oyuncu kurallarını (`docs/bozulmamali-davranislar.md`) bozarsa.

## Ortak kurallar

- Hepsi editör aracı: kod `New-Scripts/Editor/` (asmdef `RockTheGame.Editor`) ya da runtime tarafında `#if UNITY_EDITOR` içinde. Oyunun build'ine hiçbir şey girmez.
- Menü kökü: `Rock The Game/Oda araçları/…`.
- Sahneyi değiştiren her işlem `Undo` kaydı alır; hiçbir araç sahneyi ya da prefab'ı **kaydetmez** (dirty bırakır, kaydetmek kullanıcının).
- Saf mantık (sıralama, seçim, tampon, kontrol listesi) ayrı statik sınıfta, `Assets/Tests/EditMode/LevelTools/` altında EditMode testli.
- Belge: OA1 `docs/systems/level-tools.md`'yi açar (README'ye bir satır); her sonraki task kendi bölümünü ekler, "Son kod doğrulaması" tarihini günceller.
- Oda bulma: bir noktayı içeren oda için var olan `Room.Shape` / `RoomShape` kullanılır (ek alanlı odalar dahil). Yeni bir "nokta hangi odada" yazılmaz; `RoomGraph`'ta yoksa oraya tek bir saf fonksiyon eklenir: `RoomGraph.FindContaining(IReadOnlyList<RoomShape> rooms, Vector2 p) -> int?` (oda kimliği).
- Görünüm: sahne çizimleri proje kobaltı `#2343c8` ve okunabilir kalınlık; arka plan shader'ı üstünde okunur olmalı.

## Sıra

İlk dalga (en çok zaman kazandıran, en küçük işler): **OA1, OA3, OA5**. Geliştirici bunlarla bir oda kurup kazancı görür, sonraki sıra ona göre seçilir. Bağımlılık: OA7 → OA5 (palet). OA19 ClockDropPreview'un saatini paylaşır. Diğerleri bağımsız.

---

## OA1 — İmleçten / seçili checkpoint'ten oyna

**Bugün:** Seviye Başlatıcı (`Editor/LevelLauncherWindow.cs`) oda kimliğini `SessionState`'e yazar (`LevelBootstrapper.EditorStartRoomKey`); `LevelBootstrapper.SetupLevel` odayı değiştirir ama oyuncu hep `InitialCheckpoint`'te doğar.

**Davranış:**
- Scene view sağ tık menüsü ve kısayol **Shift+P**: "Buradan oyna". Konum = farenin sahnedeki dünya noktası.
- Seçimde bir `Checkpoint` varsa "Buradan oyna" onun konumunu kullanır (menüde "Seçili checkpoint'ten oyna" adıyla).
- Nokta hiçbir odanın içinde değilse Play'e **girilmez**, konsola uyarı.
- Play'de oyuncu o noktada, o oda güncel olarak başlar; kamera `SnapToRoomBounds` ile o noktaya oturur.
- Ölünce **aynı noktaya** dönülür (testi tekrarlamak için). Oyuncu yeni bir checkpoint'e dokununca normal kural devam eder.

**Dosyalar:**
- Değiştir: `LevelChange/LevelBootstrapper.cs`: `EditorStartPosKey` sabiti (`"RockTheGame.LevelLauncher.StartPos"`, `SessionState.SetVector3`). Varsa oda kimliği yerine noktayı içeren oda seçilir, `spawnPos` o nokta olur; respawn için gizli bir `GameObject("EditorSpawnPoint")` yaratılıp `respawnManager.OverrideInitialSpawnPoint` ile verilir. Anahtar okunduktan sonra silinir (bugünkü oda anahtarı gibi).
- Oluştur: `Editor/PlayFromHere.cs`: `[InitializeOnLoad]`, `SceneView.duringSceneGui` sağ tık + `[Shortcut("Rock The Game/Buradan oyna", KeyCode.P, ShortcutModifiers.Shift)]`.
- Değiştir (gerekirse): `LevelChange/RoomGraph.cs`: `FindContaining` (yukarıda).
- Test: `Tests/EditMode/LevelTools/RoomGraphFindContainingTests.cs`.

**Testler:** `FindContaining`: (a) tek odanın içindeki nokta → o oda; (b) ek alanlı L odanın ikinci alanındaki nokta → o oda; (c) dışarıdaki nokta → null; (d) 1 birimlik dikişte iki oda → oyuncunun doğacağı tek bir oda, kural belgeye yazılır (küçük kimlik).
**Doğrulama:** derleme temiz; filtreli EditMode; **Play'e girmeden önce kullanıcıya sor**, sonra bir test odasında imleçten başlatılıp oyuncu konumu `unity command eval` ile okunur; ölüm sonrası aynı noktaya dönüldüğü gösterilir.

## OA3 — Kanca menzili dairesi

**Bugün:** `NodeDetector.detectionRadius` (kodda 15, sahnede farklı olabilir) yalnız oyunda anlaşılıyor. İp boyu tutunma anında belirlendiği (`PlayerController._leftRopeLength`) için sabit bir "ip dairesi" yok; daire **menzildir**: oyuncunun node'u yakalayabilmesi için içinde olması gereken alan.

**Davranış:**
- Seçili node'ların etrafında menzil dairesi (kesik çizgi) ve içi çok soluk dolgu.
- Scene view Overlay'inde "Tüm node menzilleri" düğmesi: o anki odadaki bütün node'lar. Menzilleri kesişen node çiftleri ince bir çizgiyle bağlanır (zincir okuması).
- Yarıçap sahnedeki oyuncunun `NodeDetector.DetectionRadius`'undan; oyuncu yoksa Player prefab'ından. Overlay'de yarıçap yazılır.
- Node = `NodeDetector`'ın filtresindeki katmanda collider taşıyan obje (detektörle aynı tanım; yeni bir işaret bileşeni yok).

**Dosyalar:** Oluştur: `Editor/NodeRangeGizmos.cs` (`[InitializeOnLoad]`, `duringSceneGui` + `[Overlay]`). Değiştir: `Player/NodeDetector.cs` (yalnız gerekirse `public LayerMask NodeLayers` okuyucu).
**Testler:** Saf `NodeRangeMath.LinkedPairs(IReadOnlyList<Vector2> nodes, float radius) -> List<(int,int)>`: mesafe ≤ 2·yarıçap olan çiftler, sıra kararlı. Test: üç node (0,0), (20,0), (55,0), yarıçap 15 → yalnız (0,1).
**Doğrulama:** derleme; filtreli EditMode; Edit Mode'da `capture_game_view` yerine Scene görüntüsü alınamıyorsa kullanıcıya bakması söylenir (OA4).

## OA5 — Mekanik paleti

**Bugün:** prefab'lar `Prefab/New/` altında klasörlere dağılmış; her yerleştirmede aranıp sürüklenip doğru odanın altına taşınıyor.

**Davranış:**
- Pencere `Rock The Game/Oda araçları/Mekanik paleti`: gruplar = `Prefab/New/` altındaki şu klasörler: `Node`, `Platforms` (alt klasörler dahil), `Death`, `Collectable`, `Clock`, `Clockwork`, `Door`, `Gravity`. Her prefab `AssetPreview` küçük resmiyle bir düğme; üstte arama kutusu.
- Düğmeye tık: prefab, Scene view'un ortasına (pivot), yarım birime yuvarlanmış konumda, **noktayı içeren odanın** `DynamicContent`'i altına konur; `DynamicContent` yoksa odanın köküne. Nokta odada değilse yerleştirmez, uyarır. Yeni obje seçilir, `Undo` kaydı alınır.
- Prefab bağlantısı korunur (`PrefabUtility.InstantiatePrefab`).
- Son kullanılan 8 prefab en üstte (`EditorPrefs`).

**Dosyalar:** Oluştur: `Editor/MechanicPalette.cs` (pencere), `Editor/MechanicPaletteCatalog.cs` (klasör tarama, saf sıralama).
**Testler:** `MechanicPaletteCatalog.Group(IEnumerable<string> assetPaths) -> IReadOnlyList<(string group, IReadOnlyList<string> paths)>`: grup adı `Prefab/New/` sonrası ilk klasör, listedeki sıra; listede olmayan klasör dahil edilmez; `.meta` ve `Prefab/New/Room/` dahil edilmez. `SnapToHalf(Vector2) -> Vector2` testi ((1.26, -0.74) → (1.5, -0.5)).
**Doğrulama:** derleme; filtreli EditMode; `unity command eval` ile palet fonksiyonu bir test odasına bir node koyar, ebeveyn ve konum okunur, ardından `Undo.PerformUndo` ile geri alınır (sahne kaydedilmez).

## OA7 — Mekanik damgaları (OA5'e bağlı)

**Davranış:**
- Hiyerarşide seçili objeler → "Damga olarak kaydet": ad sorulur, `Prefab/New/LevelDesign/Stamps/<ad>.prefab` olarak, seçimin merkezine göre konumlarıyla kaydedilir. İç prefab bağlantıları (node, platform) korunur.
- Palette "Damgalar" grubu. Basınca damga OA5 kuralıyla konur, sonra **dış kabuğu açılır** (`UnpackPrefabInstance(..., PrefabUnpackMode.OutermostRoot)`), çocuklar oda ebeveynine taşınır, boş kök silinir. Sonuç: odada sıradan prefab örnekleri; damgayı değiştirmek eski odaları etkilemez.
- Karo (tilemap) içeriği damgalanmaz (belgeye yazılır).
- Seçimde `Room` ya da `Checkpoint` dışı oda referansı olan bileşen varsa (ör. `RoomKeyManager.door`) uyarı: referans kopyada boş kalabilir.

**Dosyalar:** Oluştur: `Editor/MechanicStamps.cs`. Değiştir: `Editor/MechanicPaletteCatalog.cs` (Stamps grubu).
**Testler:** `MechanicStamps.CenterOf(IReadOnlyList<Vector2>) -> Vector2` (sınır kutusunun merkezi). Damga yerleştirme `unity command eval` ile: test odasında iki node'lu damga konur, iki node prefab örneği olarak odada, kök yok; geri alınır.

## OA9 — Ölüm ve rota izi

**Davranış:**
- Play sırasında oyuncunun konumu kaydedilir; her ölüm bir denemeyi bitirir ve ölüm noktası işaretlenir.
- Play'den çıkınca sahnede son **5** deneme: yol çizgisi (en eskisi en soluk), ölüm noktaları kırmızı çarpı. Overlay'de "İzi göster" ve "Temizle".
- Kayıt editör tarafında: `EditorApplication.playModeStateChanged` + `EditorApplication.update` ile sahnedeki `PlayerController` konumu okunur; `PlayerHealth.OnDeath`'e abone olunur. Runtime koduna dokunulmaz.
- Veri `ScriptableSingleton` içinde (domain reload'dan sağ çıkar, diske yazılmaz).

**Dosyalar:** Oluştur: `Editor/AttemptTrail.cs` (kayıt + çizim), `Editor/AttemptTrailBuffer.cs` (saf tampon).
**Testler:** `AttemptTrailBuffer`: `Add(Vector2 p)` son noktaya 0,25 birimden yakınsa atlar; `EndAttempt(Vector2? deathPoint)` denemeyi kapatır; en fazla 5 deneme tutulur, en eski düşer; boş deneme saklanmaz.
**Doğrulama:** derleme; filtreli EditMode; Play testi OA10'da kullanıcıyla.

## OA11 — Gamepad ile checkpoint ışınlama

**Davranış (yalnız Editör):**
- **Select basılıyken D-pad sağ/sol:** güncel odanın bir sonraki / önceki checkpoint'ine ışınlan (sıra: x, eşitse y). Oyuncu hızı sıfırlanır, o checkpoint güncel respawn noktası olur.
- **Select basılıyken D-pad aşağı:** güncel checkpoint'e anında dön ve odayı sıfırla (`LevelResetManager`), iris geçişi olmadan.
- Yalnız güncel oda içinde; oda değiştirmez, `RoomTracker`'ı tetiklemez.
- Uygulamadan önce kontrol: Select'in oyuncu girdisinde (`.inputactions`) ya da klip tetiğinde (KC2: Select+Y/B) kullanılıp kullanılmadığı. D-pad yönleri çakışıyorsa dur, kullanıcıya sor.
- Kod `#if UNITY_EDITOR` içinde; nesne `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` ile yaratılır, sahneye eklenmez.

**Dosyalar:** Oluştur: `Dev/DevCheckpointWarp.cs` (runtime, editör koşullu), `Dev/CheckpointCycle.cs` (saf). Gerekirse `Death/RespawnManager.cs`'e güncel respawn noktasını ayarlayan küçük bir public metot (var olanı yeniden kullan).
**Testler:** `CheckpointCycle.Next(IReadOnlyList<Vector2> points, int current, int dir) -> int`: x sonra y sırası, iki uçta sarar, tek checkpoint'te kendisi, boş listede -1.
**Doğrulama:** derleme; filtreli EditMode; oyuncu koduna dokunduğu için commit öncesi **tam PlayMode paketi**; sonra kullanıcı testi (OA12).

## OA13 — Oda denetimine yeni kontroller

`RoomGraphValidator.ValidateScene`'e (yeni `Kind` sabitleriyle, var olan `RoomIssue` biçiminde):

| Kind | Kural |
|---|---|
| `AnahtarBağsız` | `RoomKeyManager`'ın `keys` listesi boş ya da içinde null, veya `door` null. |
| `OlayKopuk` | `Room.OnRoomEntered`'da hedefi null ya da metodu bulunamayan kalıcı çağrı. |
| `DinamikDışı` | Odada `MovementStrategy` taşıyan obje `DynamicContent` altında değil (yalnız `DynamicContent` atanmışsa). |
| `CheckpointTehlikede` | Checkpoint konumu bir `DeathZone`/`AcidHazard` collider'ının ya da Spike tilemap collider'ının içinde. |
| `NodeDışarıda` | Node (OA3 tanımı) odanın şeklinin dışında (ek alanlar dahil). |

Saf kısımlar (`OlayKopuk` hariç) sahneden toplanan sade verilerle çalışan fonksiyonlara ayrılır ve `RoomGraphValidatorTests`'e eklenir: her kural için bir "yakalar" ve bir "yanlış alarm vermez" testi. Uygulamadan sonra NewScene'de menü çalıştırılır, çıktı belgeye/OA14'e yazılır (yeni uyarı sayısı).

## OA15 — Oda kurulum listesi

**Davranış:** Pencere `Rock The Game/Oda araçları/Oda kurulumu`, seçili odayı (ya da seçili objenin odasını) gösterir. Satırlar, her biri ✓ / uyarı / bilgi ve "Seç" düğmesiyle:
- `roomId` geçerli ve tekil;
- `roomTitle` dolu;
- `initialCheckpoint` atanmış;
- `RaceFlagPoint` var ve altındaki zemine 0,5 birimden yakın (havada değil);
- kamera ayarı: room override açık mı, odada `CameraOverrideZone` sayısı (bilgi);
- `RoomExitMarker` sayısı ve `previousRoomId` (bilgi);
- OA13 dahil o odaya ait denetim uyarıları.

"Düzelt" yalnız güvenli olanlarda: `roomId` → var olan "Sıradaki boş kimlik"; bayrak → aşağıdaki zemine oturt (raycast).
**Dosyalar:** Oluştur: `Editor/RoomSetupWindow.cs`, `Editor/RoomSetupChecklist.cs` (saf: `Evaluate(RoomSetupFacts) -> IReadOnlyList<ChecklistItem>`).
**Testler:** boş başlık → uyarı; havadaki bayrak (zemine 3 birim) → uyarı; eksiksiz oda → hepsi ✓.

## OA17 — Play'e hızlı giriş

**Bugün:** `ProjectSettings/EditorSettings.asset`'te `EnterPlayModeOptions` açık ama değeri 0 (her şey yeniden yükleniyor). Runtime kodda ~43 statik alan ve 5 statik olay var (ör. `HitStopEvents`); domain reload kapanınca bunlar Play'ler arasında eski değerini korur.

**Adımlar:**
1. `New-Scripts` (Editor hariç) ve kullanılan üçüncü parti kodda statik alan/olay envanteri: her biri için "sıfırlanmalı / sabit, dokunma" kararı, tablo olarak `docs/systems/level-tools.md`'ye.
2. Sıfırlanması gereken her sınıfa `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics()`.
3. Ayar: domain reload **kapalı**, sahne reload **açık** (yalnız `DisableDomainReload`). Menü `Rock The Game/Oda araçları/Hızlı Play (aç/kapa)` ile geri alınabilir.
4. DOTween ve UniTask'in domain reload kapalıyken davranışı kontrol edilir; sorun varsa dur ve kullanıcıya sor.

**Doğrulama:** tam EditMode + **tam PlayMode paketi**; Play'e arka arkaya iki kez girilip (önce kullanıcıya sor) iki girişte de oda geçişi, hit stop, ölüm/respawn konsol hatasız çalışmalı; giriş süresi önce/sonra ölçülüp yazılır. `EditorSettings.asset` çalışma ağacında kullanıcının değişikliğini taşıyor: commit'e yalnız bu ayar satırı girer, kalanı sorulur.

## OA19 — Zaman kaydırıcı

**Bugün:** `ClockDropPreview` saatler için bir zaman kaydırıcı ve hayalet çizim sunuyor (`ClockDropPreview.Time`). Platformlar ve hareketli tehlikeler (`AccelDeath`, `MovingDeath`, `RotatingDeath` dahil) `PlatformController` + `MovementStrategy.GetPositionAtTime(t)` kullanıyor; `t` = oda uyandığından beri geçen süre (`Time.time - _timeOffset`).

**Davranış:**
- Aynı overlay ve **aynı saat** (`ClockDropPreview.Time`): o anki odadaki her `PlatformController` için t anındaki konumda hayalet sprite ve bir tam devrin yol çizgisi.
- Saat oynatılabilir (var olan oynat düğmesi); böylece "bu platform oyuncu oraya vardığında nerede" Play'e girmeden görülür.
- `TriggeredPlatformController` (basınca çalışan) ve `SpikePath`, `FlowerCycle` kapsam dışı (Flower'ın kendi zaman penceresi var), belgeye yazılır.

**Dosyalar:** Değiştir: `Platform/PlatformController.cs`: zaman eşlemesini tek yerde toplayan `public Vector2 EvaluatePosition(float elapsed)` ve `public float? EvaluateRotation(float elapsed)`; runtime ve önizleme ikisi de bunu çağırır. Oluştur: `Editor/PlatformMotionPreview.cs`.
**Testler:** EditMode: her strateji türü için `EvaluatePosition(t)` = `strategy.GetPositionAtTime(t)` (t = 0; 0,37; 2,5). Platform koduna dokunduğu için commit öncesi tam PlayMode paketi.

## OA21 — Play'deki değişikliği sakla

**Davranış:**
- Play sırasında Inspector başlığındaki menü / hiyerarşi sağ tık: "Play değişikliğini tut". O objenin `Transform`'u ve **izin listesindeki** bileşenlerinin serileştirilmiş alanları anlık görüntülenir (`EditorJsonUtility`), `GlobalObjectId` ile eşlenir.
- İzin listesi: `Transform`, `MovementStrategy` alt sınıfları, `PlatformController`, `SpikePath`, `CameraOverrideZone`. Diğerleri reddedilir (çalışma anı durumu taşırlar).
- Play'den çıkınca tutulanlar `Undo` ile edit moddaki objelere uygulanır, sahne **dirty** kalır, **kaydedilmez**; konsola "N obje güncellendi, kaydetmeyi unutma". Oda prefab örneğindeyse değişiklik override olarak kalır (Apply kullanıcının).
- Play'de yaratılmış (edit modda karşılığı olmayan) obje atlanır, uyarı verilir.

**Dosyalar:** Oluştur: `Editor/KeepPlayModeChanges.cs`.
**Testler:** EditMode: izin listesi kararı (`IsAllowed(Type)`), bir test objesinde anlık görüntü → değiştir → uygula ile değerin geri geldiği (edit modda, geçici sahnede).
**Doğrulama:** Play'e girmek için kullanıcıya sor; bir test odasında platform uç noktası Play'de değiştirilip tutulur, çıkınca edit modda değer okunur, sonra `Undo` ile geri alınır.

---

## Gözden geçirmede dikkat

1. **Editör dışına sızma:** OA11'in runtime kodu `#if UNITY_EDITOR` dışında kalırsa oyunculara hile tuşu gider. Build tanımlarıyla derleme kontrolü.
2. **Sahneye habersiz yazma:** OA5, OA7, OA15 "Düzelt" ve OA21 hiçbir zaman kaydetmemeli; her işlem tek `Undo` adımı.
3. **İki odanın dikişi:** OA1, OA5, OA13 için 1 birimlik dikişteki nokta tek ve öngörülebilir bir odaya düşmeli (OA1 testi d).
4. **Hızlı Play'de eski statik durum:** OA17 sonrası ikinci Play girişinde önceki oturumun olay abonelikleri ya da oda durumu kalmamalı.
5. **Önizleme ile oyun farkı:** OA19'un hayaleti oyundaki konumla aynı olmalı; tek zaman eşlemesi (`EvaluatePosition`) bunun için.
