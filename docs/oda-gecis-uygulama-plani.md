# Oda geçişi: otomatik komşuluk uygulama planı

> **Uygulayan ajan için:** superpowers:executing-plans (ya da subagent-driven-development) ile task task ilerle. Adımlar `- [ ]` kutularıyla izlenir.

**Hedef:** Yeni oda = odayı koy, sınırını çiz. Komşuluk, geçiş hedefi, yön ve checkpoint oda sınırlarından hesaplanır. Kapı tetikleyicileri kalkar.

**Yaklaşım:** Saf `RoomGraph` (dikdörtgen geometrisi, EditMode testli) + `RoomManager` güncel odanın sahibi olur + `RoomTracker` oyuncunun noktasını her `FixedUpdate`'te sorar ve mevcut `RoomTransitionCoordinator.ExecuteTransition`'ı çağırır. İstisnalar `RoomExitMarker` ile çözülür. Çevirme aracı bugünkü 23 odayı taşır, sonra `RoomTransitionTrigger` silinir.

**Tasarım:** [`oda-gecis-plani.md`](oda-gecis-plani.md). Bu planla birlikte oku; kural ve gerekçeler orada.

## Genel kurallar

- Bitişik sayılan boşluk: `RoomGraph.AdjacencyTolerance = 0.5f` birim.
- Oda sınırı yalnız eksene hizalı `BoxCollider2D`'lerden oluşur: tek kutu ya da `CompositeCollider2D` altındaki kutular. Döndürülmüş kutu desteklenmez, denetim (OG6) uyarır. Bu yüzden "içinde mi" sorusu dikdörtgenlerle cevaplanır; tasarımdaki `OverlapPoint` ile aynı sonucu verir.
- `roomId` elle kalır. `RoomManager.TransitionToRoom(Room)` ve `Room.NeighborRooms` imzaları değişmez (multiplayer ve PlayMode testleri kullanıyor).
- Sahne ya da prefab kaydetmeden ve Play Mode'a girmeden önce kullanıcıya sor (editör kullanıcının canlı oturumu). `.unity` dosyalarını elle düzenleme; sahne işi `unity command eval` ile.
- Her task'ta derleme temiz olmalı (`unity command recompile` + `recompile_status`; hatalar `Editor.log`'da). Testler `--filter` ile. Tam PlayMode paketi OG9'da. Commit küçük, push yok.
- Yorumlar Türkçe (LevelChange klasörünün dili).

## Review Focus

1. **Dikişte ileri geri:** İki odanın ~2 birimlik çakışmasında oyuncu sallanırsa geçiş titrememeli. Nokta güncel odanın içindeyken hiçbir aday aranmaz (OG1 testi `PickTarget_InsideCurrent_ReturnsNone`).
2. **Işınlama:** Respawn ya da ceza oyuncuyu başka odaya taşırsa kamera kaymadan anında oturmalı, `CurrentRoom` yeni odayı göstermeli (OG3 PlayMode testi `Respawn_InOtherRoom_SnapsWithoutPan`).
3. **Üstü açık oda:** Odasız gökyüzüne çıkan oyuncu için geçiş ve ölüm olmamalı. Üstte oda varsa yukarı geçiş olur ve tam zıplama verilir (OG1 `PickTarget_NoRoomAtPoint_ReturnsNone`, OG9 PlayMode `OpenTop_LeavingBounds_KeepsRoom`).
4. **Geçiş sırasında ölüm / donukken:** İzleyici `isTransitioning` ya da oyuncu donukken karar vermemeli; ikinci geçiş başlamamalı (OG3 `Tracker_WhileTransitioning_DoesNothing`).
5. **Checkpoint'siz oda:** Respawn noktası değişmemeli (OG1 `NearestIndex_Empty_ReturnsMinusOne` + OG3'te `null` checkpoint dalı).

---

### Task OG1: `RoomGraph` saf mantığı

**Dosyalar:**
- Oluştur: `Assets/Scripts/New-Scripts/LevelChange/RoomGraph.cs`
- Oluştur: `Assets/Tests/EditMode/LevelChange/RoomGraphTests.cs`

**Üretir:**
```csharp
public readonly struct RoomShape { public readonly int Id; public readonly IReadOnlyList<Rect> Areas; public RoomShape(int id, IReadOnlyList<Rect> areas); }
public enum ExitMarkerMode { Wall, NoTransition, ToRoom }
public static class RoomGraph {
    public const float AdjacencyTolerance = 0.5f;
    public static bool Contains(RoomShape room, Vector2 p);
    public static float Depth(RoomShape room, Vector2 p);                 // içerdiği alanların kenarına en büyük uzaklık; dışındaysa 0
    public static Dictionary<int, List<int>> BuildNeighbors(IReadOnlyList<RoomShape> rooms);
    public static bool TryGetSharedEdge(RoomShape a, RoomShape b, out Vector2 from, out Vector2 to, out TransitionDirection dirFromA);
    public static int PickTarget(int currentId, Vector2 p, IReadOnlyList<RoomShape> rooms, ExitMarkerMode? marker = null, int markerTargetId = -1); // -1 = geçiş yok
    public static TransitionDirection ExitDirection(RoomShape current, Vector2 p, Vector2 velocity);
    public static int NearestIndex(Vector2 entry, IReadOnlyList<Vector2> points);   // boşsa -1
}
```

- [ ] Testleri yaz (`RoomGraphTests`, dikdörtgenler `new Rect(x, y, w, h)`):
  - `BuildNeighbors_Touching_AreNeighbors`: A(0,0,10,10), B(10,0,10,10) → A↔B.
  - `BuildNeighbors_GapWithinTolerance_AreNeighbors`: B x=10.4 → komşu; `BuildNeighbors_GapBeyondTolerance_NotNeighbors`: B x=10.6 → değil.
  - `BuildNeighbors_Overlap_AreNeighbors`: B x=8 → komşu. `BuildNeighbors_IsSymmetric`.
  - `BuildNeighbors_ExtraArea_CountsForRoom`: A alanları (0,0,10,10)+(10,0,5,3), C(15,0,10,10) → A↔C.
  - `TryGetSharedEdge_Vertical`: A(0,0,10,10), B(10,2,10,20) → from (10,2), to (10,10), `dirFromA == Right`. `TryGetSharedEdge_Stacked`: B(0,10,10,10) → `Up`.
  - `PickTarget_InsideCurrent_ReturnsNone`: p A ile B'nin çakışmasında, current=A → -1.
  - `PickTarget_NoRoomAtPoint_ReturnsNone`: p A'nın üstünde, orada oda yok → -1.
  - `PickTarget_OneCandidate`: → B'nin Id'si. `PickTarget_TwoCandidates_PicksDeepest`: p B'nin ortasına yakın, C'nin kenarında → B.
  - `PickTarget_MarkerNoTransition_ReturnsNone`, `PickTarget_MarkerWall_ReturnsNone`, `PickTarget_MarkerToRoom_ReturnsForced` (aday olmasa da hedef Id döner).
  - `ExitDirection_LeftEdge_Left`, `ExitDirection_Top_Up`, `ExitDirection_Corner_UsesVelocity` (p sağ üst köşeden eşit uzakta, hız (0, 5) → Up).
  - `NearestIndex_PicksClosest`, `NearestIndex_Empty_ReturnsMinusOne`.
- [ ] `unity command run_tests --mode EditMode --filter RoomGraphTests` → derleme hatasıyla başarısız.
- [ ] `RoomGraph.cs`'yi uygula. Komşuluk: alan çiftlerinin `AdjacencyTolerance` kadar büyütülmüş dikdörtgenleri kesişiyorsa komşu. `ExitDirection`: p'nin güncel odadaki en yakın alanının dışına taşma miktarı eksen başına; büyük eksen kazanır, fark < 0.01 ise hızın büyük ekseni.
- [ ] Test komutu → hepsi geçer.
- [ ] Commit: `feat(level): oda grafiği saf mantığı (OG1)`

### Task OG2: `RoomManager` odaları kendisi bulur, komşuluk grafikten

**Dosyalar:**
- Değiştir: `Assets/Scripts/New-Scripts/LevelChange/RoomManager.cs`, `Room.cs`

**Tüketir:** OG1. **Üretir:**
- `Room.Shape : RoomShape`: `roomBounds` tek `BoxCollider2D` ise onun dünya dikdörtgeni; `CompositeCollider2D` ise aynı objedeki ve çocuklarındaki `usedByComposite` kutuların dünya dikdörtgenleri.
- `RoomManager.Rooms : IReadOnlyList<Room>`, `RoomManager.CurrentRoom : Room`, `event Action<Room> CurrentRoomChanged`.
- `Room.NeighborRooms` grafikten doldurulur (`internal void SetNeighbors(List<Room>)`).

- [ ] `RoomManager.Awake`: `rooms` listesi doluysa onu kullan; boşsa sahnedeki tüm `Room`'ları bul (`FindObjectsByType<Room>(FindObjectsInactive.Include, None)`). Grafiği kur, her odaya komşularını ver. (Serialize `rooms` alanı OG8'de silinir.)
- [ ] `TransitionToRoom` `CurrentRoom`'u yazar, değiştiyse `CurrentRoomChanged`'i çağırır.
- [ ] `Room.neighborRooms` alanı bu task'ta okunmaz (OG8'de silinir).
- [ ] Derle. `unity command run_tests --mode EditMode --filter RoomGraphTests` ve multiplayer EditMode testleri (`--filter DashTrapRulesTests`, `RaceFlagPlacementTests`) geçer.
- [ ] Eval ile NewScene'de karşılaştırma: her oda için eski `neighborRooms` ve yeni komşular. Farkları rapora yaz (beklenen: 7'nin listesinden 10 düşer; 8/10 kutusu düzelene kadar 8↔10 ve 9↔8 çıkar). Commit mesajına özetini ekle.
- [ ] Commit: `feat(level): RoomManager odaları buluyor, komşuluk grafikten (OG2)`

### Task OG3: `RoomTracker`: sınır geçişi tetikleyicinin yerini alır

**Dosyalar:**
- Oluştur: `Assets/Scripts/New-Scripts/LevelChange/RoomTracker.cs` (`RoomManager` ile aynı objede)
- Değiştir: `Room.cs` (`SetAsCurrent` tetikleyicileri artık açmaz), `RoomTransitionCoordinator.cs` (`public bool IsTransitioning`), `Assets/Scripts/New-Scripts/Death/RespawnManager.cs`
- Oluştur: `Assets/Tests/PlayMode/RoomTrackerTests.cs`

**Tüketir:** OG1, OG2. **Üretir:** `RoomTracker.Evaluate()` (testlerin elle çağırabileceği tek karar adımı), `Room.FindNearestCheckpoint(Vector2) : Checkpoint` (yoksa null).

- [ ] PlayMode testlerini yaz (NewScene'i yükleyen mevcut testlerin düzeni, ör. `PenaltyFlowTests`):
  - `WalkAcrossSeam_ChangesCurrentRoom`: oda 1'den oda 2'nin içine ışınla, `Evaluate()` → geçiş biter, `CurrentRoom.RoomId == 2`, oda 2'nin en yakın checkpoint'i aktif.
  - `Tracker_WhileTransitioning_DoesNothing`: geçiş sürerken oyuncuyu oda 3'e taşı, `Evaluate()` → hedef değişmez.
  - `Respawn_InOtherRoom_SnapsWithoutPan`: güncel oda 2, respawn noktası oda 1'de → ölüm sonrası `CurrentRoom.RoomId == 1`, kamera kayma süresi beklemeden oturmuş (`RoomTransitionCoordinator.IsTransitioning == false` aynı karede).
- [ ] Çalıştır (`unity command run_tests --mode playmode --async_tests true --filter RoomTrackerTests`) → başarısız. Play Mode testinden önce kullanıcıya sor.
- [ ] Uygula: `FixedUpdate` → `Evaluate()`. Oyuncu noktası = oyuncu collider'ının `bounds.center`. Donukken (`PlayerTransitionState`) ya da `IsTransitioning` iken çık. Hedef bulunursa `ExecuteTransition(player, target, target.RoomBounds, p, RoomGraph.ExitDirection(...), target.OverrideCameraSize, target.OverrideDynamicZoom)`, sonra `target.FindNearestCheckpoint(p)?.ActivateCheckpoint()`. Marker yok (OG4 ekler).
- [ ] Respawn: `RespawnManager` oyuncuyu taşıdıktan sonra respawn noktasını içeren odayı bulur; güncel odadan farklıysa `CameraController.SnapToRoomBounds(...)` + `RoomManager.TransitionToRoom(...)` (`LevelBootstrapper.SetupLevel`'daki sıra).
- [ ] Testler geçer; `DoorKeyDelayTests`, `PenaltyFlowTests`, `DashTrapFlowTests` da geçer.
- [ ] Commit: `feat(level): oda izleyici, sınır geçişi tetikleyicinin yerini aldı (OG3)`

### Task OG4: `RoomExitMarker` ve tırmanılmayan görünmez duvar

**Dosyalar:**
- Oluştur: `Assets/Scripts/New-Scripts/LevelChange/RoomExitMarker.cs`
- Değiştir: `RoomTracker.cs`, `KinematicPhysicsHandler.cs` (duvar sensörleri), `PlayerController.cs` (çıkıntı algılama), `ProjectSettings/TagManager.asset` (yeni katman `RoomWall`)
- Test: `RoomTrackerTests.cs`'e ekle

**Üretir:** `RoomExitMarker { ExitMarkerMode Mode; Room TargetRoom; Checkpoint CheckpointOverride; bool Contains(Vector2) }`. Odanın altında `BoxCollider2D`; `Wall` modunda collider katı ve `RoomWall` katmanında, diğer modlarda trigger.

- [ ] Testler: `MarkerNoTransition_BlocksTransition`, `MarkerToRoom_ForcesTarget`, `MarkerCheckpoint_OverridesNearest`, `MarkerWall_PlayerCannotPass` (oyuncu duvara doğru koşar, x duvarı geçmez), `MarkerWall_NotClimbable` (duvara yapışma ve tırmanma durumuna girilmez).
- [ ] Çalıştır → başarısız.
- [ ] `RoomWall` katmanını ekle. `KinematicPhysicsHandler.groundLayerMask`'e (çarpışma) dahil olsun; duvar ve tavan sensörleri (`IsTouchingLeftWall/RightWall`) ile çıkıntı algılaması `groundLayerMask & ~RoomWall` kullansın. Oyuncu prefab'ındaki mask değişikliği prefab kaydı ister: önce sor.
- [ ] `RoomTracker.Evaluate`: p güncel odanın bir işaretinin içindeyse `PickTarget`'a `marker.Mode` ve hedef Id'yi ver; checkpoint override varsa onu etkinleştir.
- [ ] Testler geçer. Commit: `feat(level): çıkış işareti ve tırmanılmayan oda duvarı (OG4)`

### Task OG5: Ek alanlar

**Dosyalar:**
- Oluştur: `Assets/Scripts/New-Scripts/Editor/RoomEditor.cs` (Room inspector'ı)
- Değiştir: `Room.cs` (gerekirse), `CameraController.cs` yalnız sorun çıkarsa

**Tüketir:** OG2'deki `Room.Shape` composite dalı.

- [ ] Inspector'a "Ek alan ekle" düğmesi: ilk tıklamada odadaki `BoxCollider2D`'yi `usedByComposite` yapar, `Rigidbody2D` (Static) + `CompositeCollider2D` (geometry Polygons, `isTrigger` mevcut kutuyla aynı) ekler, `roomBounds`'u composite'e çevirir; her tıklama bir çocuk `BoxCollider2D` ("EkAlan") ekler. Undo destekli.
- [ ] Test sahnesinde (TestRooms ya da yeni geçici oda, kaydetmeden) L biçimli oda kur: eval ile `Room.Shape.Areas.Count == 2` ve `RoomGraph.Contains` ek alanda true.
- [ ] Play Mode'da (kullanıcıya sorarak) L odasının ek alanına gir: kamera ek alana kayıyor mu, `CalculateConfinedPosition` hedefi doğru mu. Çekim al. Sorun varsa `CameraController`'da kutu olmayan sınır dalını geçiş hedefi için de kullan.
- [ ] Commit: `feat(level): odaya ek alan (OG5)`

### Task OG6: Editör görünümü ve denetim

**Dosyalar:**
- Oluştur: `Assets/Scripts/New-Scripts/Editor/RoomGraphValidator.cs`, `Assets/Scripts/New-Scripts/Editor/RoomGraphGizmos.cs`
- Oluştur: `Assets/Tests/EditMode/LevelChange/RoomGraphValidatorTests.cs`

**Üretir:** `RoomGraphValidator.Validate(IReadOnlyList<RoomShape>, ...) : List<RoomIssue>` (`RoomIssue { int RoomId; string Kind; string Message; }`), menü `Rock The Game/Oda bağlantılarını denetle`.

- [ ] Testler: `Validate_OverlapBeyondTolerance_Warns` (çakışma derinliği > 3 birim), `Validate_NoNeighbors_Warns`, `Validate_DuplicateId_Warns`, `Validate_RotatedBox_Warns`.
- [ ] Uygula. Sahneye bağlı kontroller (validator'ın saf olmayan kısmı): `Ground` karoları sınır dışında (tilemap hücrelerini `HasTile` ile dolaş, tasarımdaki ölçüm yöntemi), checkpoint'siz oda (bilgi).
- [ ] Gizmo: seçili olmasa da oda kutuları ince, komşuluk çizgisi merkezden merkeze, işaret modları renkli, denetim sorunlu odalar kırmızı.
- [ ] Testler geçer. NewScene'de menüyü çalıştır, çıktıyı kaydet (beklenen: 8/10 çakışması). Commit: `feat(editor): oda bağlantı denetimi ve gizmo (OG6)`

### Task OG7: Yarış bayrağı ve ceza ortak kenardan

**Dosyalar:**
- Değiştir: `Assets/Scripts/New-Scripts/Multiplayer/Flags/RaceFlagPlacer.cs` (`TryFindExitToNext`, `PlaceFinishIfMissing`), `Multiplayer/Penalty/PenaltyHandler.cs` (`TryFindDoor`)
- Oluştur: `RoomGraph`'a `static bool TryGetOpening(Vector2 from, Vector2 to, Func<Vector2, bool> isBlocked, out Vector2 mid)` (kenar boyunca 0.25 birimde bir örnekler, en uzun açık parçanın ortası)
- Değiştir: `Assets/Tests/EditMode/Multiplayer/RaceFlagPlacementTests.cs`; ekle `RoomGraphTests.TryGetOpening_SkipsWall`

- [ ] Test: `TryGetOpening_SkipsWall` (kenar (10,0)–(10,10), `isBlocked = p.y < 6` → mid.y ≈ 8).
- [ ] `RaceFlagPlacementTests`'i tetikleyici yerine iki komşu oda ile kur; beklenen bayrak konumu açıklığın önü.
- [ ] Uygula. `isBlocked` = `Physics2D.OverlapPoint(p, Ground mask) != null`. `PlaceFinishIfMissing`: "önceki kimlikten girilen" = komşular içinde `RoomId − 1` var.
- [ ] `--filter RaceFlagPlacementTests`, `RoomGraphTests`; PlayMode `PenaltyFlowTests` geçer.
- [ ] Commit: `refactor(multiplayer): bayrak ve ceza kapısı oda grafiğinden (OG7)`

### Task OG8: Bugünkü odaları çevirme ve tetikleyiciyi silme

**Dosyalar:**
- Oluştur: `Assets/Scripts/New-Scripts/Editor/RoomTriggerMigration.cs` (menü `Rock The Game/Oda geçişi/Tetikleyicileri çevir`)
- Sil (son adımda): `RoomTransitionTrigger.cs`, `Room.triggers`, `Room.neighborRooms`, `RoomManager.rooms`
- Sahne ve prefab'lar: NewScene, tetikleyici içeren 11 oda prefab'ı, TestRooms ve test oda prefab'ları

- [ ] Kuru çalıştırma raporu (hiçbir şey değiştirmez), `docs/oda-gecis-cevirme-raporu.md`'ye yazılır:
  1. Her tetikleyici: bugünkü hedef/yön/checkpoint ↔ yeni sistemin seçimi; farklı checkpoint'ler için önerilen işaret konumu.
  2. Yeni açılacak yönler (tasarımdaki liste: 5→4, 7→6, 9→8, 10→9, 11→10, 12→11, 14→13, 17→16, 18→17, 21→20) ve her biri için fiziksel ulaşılabilirlik tahmini.
  3. 8/10 sınır önerisi: 8 → y 132.2–150.2, 10 → y 121.2–132.2.
  4. 19↔20 dikişi: oda 19 x ≤ 640.97, oda 20 x ≥ 642 (boşluk 1.03 > tolerans 0.5, 2026-12-12 ölçümü). Öneri: oda 20'nin sol kenarını ~1.1 birim sola uzat (x ≥ ~640.9). Tolerans 0.5 kalır; kural sıkı, sorun veride çözülür.
  5. Yeni komşu fazlalıkları (NewScene, OG2 ölçümü): 8↔11, 8↔22, 9↔16, 9↔22, 10↔7, 10↔22, 13↔15, 13↔16, 16↔22 grafikte çıkıyor, eski listelerde yoktu. Her biri için fiziksel olarak geçilebilir mi bak; gerekirse kutu düzelt ya da kapalı/geçiş yok işareti öner.
- [ ] **Dur, raporu kullanıcıya göster.** Hangi yönlere kapalı işareti, hangi checkpoint işaretleri, 8/10 değerleri onaylanır.
- [ ] Onaylananları uygula (eval + `PrefabUtility`): işaretler, 8/10 kutuları, tetikleyicileri sil. **Kaydetmeden önce sor.**
- [ ] Alanları ve `RoomTransitionTrigger.cs`'yi sil; derleme temiz, kalan referans yok (`grep RoomTransitionTrigger` yalnız belge geçmişi).
- [ ] OG6 denetimini çalıştır: uyarı kalmamalı (bilgi satırları hariç).
- [ ] Commit (tek mantıksal değişiklik ama büyük; asset'ler ayrı commit olabilir): `refactor(level): kapı tetikleyicileri kaldırıldı, odalar otomatik bağlanıyor (OG8)`

### Task OG9: Belgeler ve tam doğrulama

**Dosyalar:**
- Oluştur: `docs/systems/room-transition.md` (tasarımın kısa, güncel hâli; "Son kod doğrulaması: <tarih>")
- Değiştir: `docs/systems/README.md`, `CLAUDE.md` ("Rooms and level transitions": `RoomTransitionTrigger` yerine `RoomTracker`/`RoomGraph`/`RoomExitMarker`), `docs/GDD.md` §5 ilk paragraf
- Test: `RoomTrackerTests.OpenTop_LeavingBounds_KeepsRoom` (üstü açık bir odada oyuncuyu sınırın 5 birim üstüne taşı, `Evaluate()` → oda aynı, oyuncu ölmedi)

- [ ] Testi ekle, geçir.
- [ ] Belgeleri yaz. Yeni oda yapma tarifi üç satır: odayı koy, kutuyu çiz, denetimi çalıştır.
- [ ] Tam PlayMode paketi (`unity command run_tests --mode playmode --async_tests true`, sonuç `TestResults.xml`) ve EditMode → hepsi geçer; sayıları commit mesajına yaz.
- [ ] Commit: `docs(level): oda geçişi sistemi belgesi (OG9)`

### Task OG10: Gamepad testi (#test, kullanıcı)

- [ ] NewScene baştan sona: geçiş hissi kapı sistemine göre farklı mı, yukarı geçişler, slingshot ile üstten çıkıp geri düşme, kapalı işaretli yerler (duvara yapışmıyor mu), 8/9/10 bölgesi, respawn'da kamera.
- [ ] Bir yeni boş oda ekleyip hiçbir şey bağlamadan geçilebildiğini dene.
- [ ] Notlar `feel-notlari.md`'ye.
