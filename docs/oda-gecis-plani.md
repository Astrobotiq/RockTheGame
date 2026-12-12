# Oda geçişi: elle bağlamadan otomatik komşuluk

*Tasarım belgesi · 2026-12-11 · Durum: kullanıcı onayı bekliyor*

## Neden

Bugün her yeni oda için elle yapılanlar: `Room.neighborRooms` listesini iki yönlü doldurmak, her çıkışa bir `RoomTransitionTrigger` koyup hedef odayı, coordinator'ı, yönü ve checkpoint'i atamak, odayı `RoomManager.rooms` listesine eklemek. 23 odada bile aksıyor (2→1 ve 3→2 kapılarında checkpoint yok, her geçişte uyarı basıyor; 8 ile 10'un oda kutuları birebir aynı, kopyalanmış). Hedef ~60 oda (GDD §1).

**Hedef:** Yeni oda = odayı sahneye koy, sınır kutusunu çiz. Başka hiçbir bağlantı yok. Seviye gerektirdiğinde elle kural koymak mümkün, ama varsayılan iş sıfır.

## Hedefler, hedef olmayanlar, istenmeyenler

**Hedefler**
- Komşuluk, geçiş hedefi, geçiş yönü ve girişte etkinleşen checkpoint oda sınırlarından otomatik hesaplanır.
- Sistem esnek: kullanıcı ileride ne tür oda yaparsa (çakışan, üst üste, gizli, düzensiz biçimli, tek yönlü) kaldırabilir. Kullanıcının sözü: "Seviyeler öyle gerektiriyorsa öyle yapabilirim."
- Komşuluğu okuyan sistemler (yarış sıralaması, ceza, dash tuzağı, hayalet yayını) değişmeden çalışır.
- Editörde hataları gösteren bir görünüm: çakışan kutular, bağsız odalar, aynı kimlik, kutudan taşan karolar.

**Hedef olmayanlar**
- Geçiş animasyonunun (kamera kayması, titreşim, ses, donma süresi) görünüşünü değiştirmek. Yalnızca neyin tetiklediği değişir.
- Oda kimliklerini (`roomId`) otomatikleştirmek. Elle kalırlar: yarış sıralaması "ana yol = kimlik−1" kuralına dayanır (`RaceRules.ProgressRank`), Seviye Başlatıcı ve pause diski de kimliği gösterir.
- Sahne yükleme/akış (scene streaming). Hepsi tek sahnede kalır.

**İstenmeyenler** (çalışsa bile başarısızlık sayılır)
- Oyuncunun yalnızca bir sınırın dışına çıktığı için ölmesi ya da ışınlanması (ör. üstü açık odada slingshot ile yukarı uçmak).
- Yeni odada hâlâ bir şeyin elle bağlanması gerekmesi.
- Görünmez duvarın kullanıcı istemediği bir yerde belirmesi.

## Onaylanan kural değişikliği

Kullanıcı 2026-12-11'de onayladı:

1. **Duvarla kapanmamış her kenar iki yönlü çıkış olur.** Bugün tek yönlü kurulu geçişler, oyuncu fiziksel olarak oraya ulaşabiliyorsa geri yönde de açılır. Tek yön isteyen yere kullanıcı **kapalı** işareti koyar.
2. **Kapalı işareti görünmez duvar gibi davranır.** Oyuncu odanın dışına taşıp kameranın görmediği yere düşmez.
3. Geçiş, kapı kutusuna değince değil, oyuncu başka bir odanın sınırına girince olur.

Bugün tek yönlü olup yeni sistemde fiziksel olarak açılabilecek yönler (NewScene, tetikleyici dökümünden): 5→4, 7→6, 9→8, 10→9, 11→10, 12→11, 14→13, 17→16, 18→17, 21→20. Çoğu (aşağı inilen geçişlerin tersi) zaten fiziksel olarak çıkılamaz. Çevirme aracı bu listeyi raporlar; hangisine kapalı işareti konacağına kullanıcı karar verir.

## Yaklaşımlar

| | Yaklaşım | Artı | Eksi |
|---|---|---|---|
| **A (seçilen)** | Sınır kutusu tek kaynak (Celeste usulü). Tetikleyiciler kalkar; oyuncu başka bir odanın sınırına girince geçiş olur. Komşuluk, yön ve checkpoint hesaplanır. İstisnalar için isteğe bağlı çıkış işareti. | Yeni odada iş sıfır. Gizli oda, düzensiz biçim, çakışma tek mekanizmayla çözülür. | Kutuların doğru çizilmesi gerekir (editör denetimi bunu karşılar). Geçiş hissi biraz değişir. |
| B | Kapı kutuları kalır, hedef, yön, checkpoint ve komşuluk kapının konumundan hesaplanır. | Oyun hissi hiç değişmez. | Her çıkışa kutu koyma işi sürer. Asıl şikâyeti yarım çözer. |
| C | A ile aynı hesap, ama editörde kayıtta "pişirilir". | Çalışma anında hesap maliyeti yok. | Bağla adımı unutulursa veri bayatlar. 60 oda için çalışma anı hesabı zaten önemsiz. |

Kullanıcı esnekliği öne çıkardı; A'yı istisna işaretleriyle seçtim ve kullanıcı tasarımı kural değişikliğiyle birlikte onayladı.

## Tasarım

### 1. Oda sınırı: tek kaynak

- `Room.roomBounds` (bugün odanın kendi üzerinde bir `BoxCollider2D`, Default katmanı, trigger değil) odanın **tek** sınır tanımıdır: geçiş, komşuluk ve kamera bunu okur.
- **Ek alanlar:** Bir oda tek bir dikdörtgene sığmıyorsa (oda 32'deki taşan yer, L biçimli oda, odaya ait gizli köşe) kullanıcı ek kutular ekleyebilir. Oyuncu bunlardan herhangi birinin içindeyse o odada sayılır, kamera da içine kayar.
  - Önerim: Ek kutular odanın altında `BoxCollider2D`'ler olur ve bunlar bir `CompositeCollider2D`'de birleşir (geometri: polygons, `Rigidbody2D` static). `roomBounds` bu composite olur. Tek kutulu odalarda bugünkü `BoxCollider2D` olduğu gibi kalır.
  - Kamera tarafı hazır: `CinemachineConfiner2D` poligon kabul ediyor, `CameraController` da kutu olmayan sınır için ayrı bir yol içeriyor (`CameraController.cs:475`). Ama `CalculateConfinedPosition` (`:593`) ve `MaxOrthoInBounds` sınırın AABB'sini kullanıyor. Düzensiz biçimde geçiş hedef konumunun doğru kısıtlandığı oynanarak kontrol edilmeli.
  - "İçinde mi" sorusu her yerde `Collider2D.OverlapPoint` ile sorulur (biçimden bağımsız). Hiçbir kod `bounds` AABB'sini "içinde mi" için kullanmaz.
- Editörde "Ek alan ekle" düğmesi (Room inspector'ı): ilk eklemede tek kutuyu composite yapısına çevirir.

### 2. Oda grafiği (`RoomGraph`): saf mantık

Monobehaviour'dan bağımsız, EditMode'da test edilen bir sınıf. Girdi: her oda için kimlik ve sınır şekli (dikdörtgen listesi), çıkış işaretleri. Çıktı:

- **Komşular:** Sınırları birbirine değen ya da çakışan odalar. Tolerans olarak bitişik kabul edilen boşluk 0.5 birim (bugün dikişlerde ~2 birim çakışma var, ör. 1/2). Kapalı işaretleri komşuluğu kaldırmaz; "şu odaya" işareti hedefi komşu yapar.
- **Ortak kenar:** İki komşu odanın ortak kenar parçası ve yönü. Yarış bayrağı ve ceza bunu kullanır (bkz. §7).
- Oyun açılırken (`RoomManager.Awake`) bir kez hesaplanır. Oda kutusu çalışma anında değişmez.

`Room.NeighborRooms` aynı imzayla kalır ama artık grafikten doldurulur. `neighborRooms` serialize alanı silinir. Okuyucular (`MultiplayerSession`, `PenaltyHandler`, `LocalPlayerBroadcaster`) değişmez.

### 3. Odayı izleyen bileşen (`RoomTracker`)

- Oyuncunun bulunduğu noktayı (collider merkezi) her `FixedUpdate`'te sorar.
- **Güncel odanın sahibi `RoomManager`** olur (`CurrentRoom`). Izleyici onu okur. `TransitionToRoom`'u doğrudan çağıran yollar (ceza ışınlaması, `RoomPlacement`, PlayMode testleri, bootstrap) izleyiciyle kendiliğinden uyumlu kalır.
- **Kural:** Nokta güncel odanın içindeyse hiçbir şey yapılmaz. Dışındaysa, noktayı içeren başka bir oda aranır (önce komşular, bulunamazsa hepsi):
  - **Aday yok:** Hiçbir şey olmaz. Geçiş de ölüm de yok, güncel oda aynı kalır, kamera bugünkü gibi sınırda durur. Üstü açık oda ve slingshot böyle çözülür. Öldüren yalnız `DeathZone`/asit.
  - **Bir aday:** Geçiş başlar.
  - **Birden çok aday** (çakışan kutular): Önce çıkış işareti sorulur (§5). Yoksa nokta hangi adayın kenarlarından en uzaktaysa (en derin) o seçilir. Sonuç deterministik olur ve editör denetimi bu çakışmayı uyarı olarak gösterir.
- Geçiş sırasında (`RoomTransitionCoordinator.isTransitioning`) ve oyuncu donukken izleyici bekler.
- **Işınlama:** Respawn oyuncuyu başka bir odaya taşırsa (ör. checkpoint'siz gizli odada ölüm), izleyici bunu kamera kaymasıyla değil anında geçişle (snap) uygulamalı. Önerim: `RespawnManager` respawn anında `RoomManager`'a hedef odayı bildirir. Kurucu ayrıntıyı seçer.

### 4. Geçişin parametreleri

`RoomTransitionCoordinator.ExecuteTransition` imzası korunur. Değerler artık tetikleyiciden değil, izleyiciden gelir:

| Değer | Bugün | Yeni |
|---|---|---|
| Hedef oda | `trigger.targetRoom` | §3'ün seçtiği oda |
| Kamera hedef noktası | tetikleyicinin konumu | oyuncunun geçiş anındaki konumu (hedef sınırlara kısıtlı) |
| Yön | `trigger.direction` | oyuncunun güncel odanın hangi kenarından çıktığı: nokta ile güncel sınır arasındaki fark, en büyük eksen. Eşitlikte oyuncu hızı. Ek alanlı odada, noktaya en yakın kenar. |
| Checkpoint | `trigger.associatedCheckpoint` | hedef odanın altındaki `Checkpoint`'lerden giriş noktasına en yakını. İşaret geçersiz kılabilir. Odada checkpoint yoksa respawn noktası değişmez. |

`TransitionDirection.Up`'ın verdiği tam zıplama (`PlayerController.UnfreezeFromTransition`) aynen kalır.

Doğrulandı: NewScene'de her odanın checkpoint'leri odanın altında ve sınırın içinde (1 ya da 2 tane).

### 5. Çıkış işareti (`RoomExitMarker`): istisnalar

İsteğe bağlı, odanın (çıkılan odanın) altında bir `BoxCollider2D` kutu. Oyuncunun geçiş anındaki noktası kutunun içindeyse uygulanır.

| Mod | Davranış |
|---|---|
| **Kapalı (duvar)** | Buradan geçiş yok, kutu oyuncuyu fiziksel olarak durdurur (görünmez duvar). Tek yönlü geçiş için hedefin dönüş tarafına konur. |
| **Geçiş yok** | Duvar olmaz, ama bu kutudan başka odaya geçilmez. Oyuncu uçar ve geri düşer, oda değişmez. Üstü açık odanın üstünde başka oda varsa kullanılır. |
| **Şu odaya** | Hedef oda elle seçilir. Çakışan ya da aynı yere bakan odalar içindir. |

Kutu, işaretin etkili olacağı bölgenin tamamını kaplamalı. Örneğin "geçiş yok" kutusu, oyuncunun slingshot ile ulaşabileceği yüksekliğe kadar uzanmalı; kutunun dışına çıkan nokta yine normal kurala döner.

Her modda isteğe bağlı **checkpoint** alanı: geçiş bu kutudan olursa en yakın yerine bu etkinleşir.

Açık sorun (kurucu inceler, gerekirse kullanıcıya sorar): Görünmez duvar `Ground` katmanında olursa oyuncu ona tırmanabilir ya da zıplayabilir. Duvar hareketi durdurmalı ama tırmanılabilir yüzey sayılmamalı. `KinematicPhysicsHandler` ve duvar algılamanın hangi katmanları okuduğuna bakılmalı.

### 6. Editör

- **Sahne görünümü (gizmo):** Oda kutuları, komşuluk çizgileri, kapalı ve geçiş-yok işaretleri renkli. Sorunlar kırmızı.
- **Denetim menüsü** ("Rock The Game/Oda bağlantılarını denetle") şu durumları uyarı olarak listeler:
  - Toleranstan fazla çakışan kutular (bugünkü 8/10).
  - Hiçbir komşusu olmayan oda (bilerek tek olan ilk oda hariç).
  - Aynı `roomId`.
  - Sınırın dışında kalan `Ground` karoları (oda 32 türü taşma).
  - Checkpoint'i olmayan oda (bilgi; gizli oda için normal).
- **`RoomManager`** odaları kendisi bulur (`GetComponentsInChildren<Room>(true)` ya da sahne taraması). `rooms` serialize listesi kalkar.

### 7. Etkilenen kod

- **Silinir:** `RoomTransitionTrigger` (12 asset: NewScene ve oda prefab'ları), `Room.triggers`, `Room.neighborRooms`, `RoomManager.rooms`. `Room.SetAsCurrent/SetAsNeighbor/Sleep` içindeki tetikleyici aç/kapa kalkar.
- **`RaceFlagPlacer.TryFindExitToNext`** ve **`PlaceFinishIfMissing`:** Tetikleyici yerine `RoomGraph`'ın ortak kenarı kullanılır. Bayrak, kenarın **açık** kısmına (karo duvarıyla kapanmamış parça) konmalı, kenarın ortası duvarın içine düşebilir. Açık kısım kenar boyunca `Ground` katmanı örneklenerek bulunur. `RaceFlagPlacementTests` buna göre güncellenir.
- **`PenaltyHandler.TryFindDoor`:** Aynı ortak kenarın açık kısmının ortası.
- **`LevelBootstrapper`:** Değişmez (`TransitionToRoom` ile başlatır).
- **Belgeler:**
  - Yeni `docs/systems/room-transition.md`; `docs/systems/README.md`'ye satır eklenir.
  - `CLAUDE.md` "Rooms and level transitions" bölümü güncellenir.
  - GDD §5'teki "kapıdan/çıkıştan geçer" cümlesi kuralla uyumlu hâle getirilir.

### 8. Bugünkü odaları çevirme (tek seferlik araç)

Editör menüsünden çalışır. Önce **kuru çalıştırma raporu** verir, kullanıcı onaylamadan hiçbir şeyi değiştirmez. Sahneyi ve prefab'ları kaydetmeden önce kullanıcıya sorulur: editör kullanıcının canlı oturumu (Room 24 kaybı, 2026-12-06).

Rapor ve işlemler:
1. Her tetikleyici için, yeni sistemin seçeceği hedef, yön ve checkpoint ile bugünkü değerler karşılaştırılır. Farklı olanlar listelenir. Checkpoint farkı varsa, o noktaya checkpoint'li bir işaret önerilir. Böylece bugünkü respawn davranışı korunur.
2. Yeni açılacak yönlerin listesi (yukarıdaki 10'lu liste). Kullanıcı hangilerine kapalı işareti konacağını seçer.
3. **8/10 sınır düzeltmesi:** Karolara göre 8 üstte (y 129.7–145.7), 10 altta (y 121.7–134.7). İkisi y 129.7–134.7 arasındaki ortak duvarı paylaşıyor. Öneri: sınırı ortak duvarın ortasından (y ≈ 132.2) bölmek, 8'i 132.2–150.2, 10'u 121.2–132.2 yapmak. Değerler kullanıcıya gösterilir.
4. Tetikleyiciler prefab'lardan ve sahneden silinir, komşu listeleri temizlenir.
5. Denetim menüsü çalıştırılır, kalan uyarılar kullanıcıya gösterilir.

Oda 32 NewScene'de değil (`Assets/Prefab/New/Room/RoomNew-32 Variant.prefab`). Sahneye girdiğinde ek alan ile çözülür, denetim taşmayı gösterir. TestRooms ve test odası prefab'larındaki odalar da aynı araçtan geçer.

### 9. Doğrulama

- **EditMode (saf mantık):**
  - `RoomGraph`: komşuluk (bitişik, toleranslı boşluk, çakışma, uzak), ortak kenar, ek alanlı oda.
  - Aday seçimi: aday yok, bir aday, çok aday + en derin, işaret modları.
  - Çıkış yönü.
  - En yakın checkpoint.
- **PlayMode:** Mevcut `DashTrapFlowTests`, `DoorKeyDelayTests`, `PenaltyFlowTests`, `SwapBlockRulesTests` geçmeli (`TransitionToRoom` API'si korunuyor). Yeni test: oyuncu bir odadan komşuya yürüyünce `CurrentRoom` değişir; üstü açık odadan yukarı çıkınca değişmez.
- **Kullanıcı (gamepad):** NewScene baştan sona oynanır. Geçiş hissi, yukarı geçişler, slingshot ile sınırdan çıkma ve geri düşme, kapalı işaretli yerler kontrol edilir.

## Kurucuya kalanlar

- `RoomTracker`'ın nerede yaşadığı (RoomManager üstünde ya da ayrı bileşen), oyuncuya nasıl eriştiği.
- Respawn ışınlamasının snap ile nasıl uygulanacağı (§3, önerim var).
- Ek alanın composite ile mi yoksa başka bir yolla mı yapılacağı (§1, önerim var). Kamera kısıtlamasının düzensiz biçimde doğru çalışması şart.
- Görünmez duvarın katmanı ve tırmanılmaması (§5).
- Ortak kenarın açık kısmını bulma yöntemi (§7).
- Gizmo renkleri ve denetim penceresinin biçimi.
