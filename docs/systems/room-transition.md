# Oda ve geçiş sistemi

*Son kod doğrulaması: 2026-12-27 (KM9: kamera tek yol; yalnız kamera satırları). Önceki: KM1 (geçiş süresi, respawn snap'i). Önceki: 2026-12-12*

## Tasarım niyeti

Yeni oda = odayı sahneye koy, sınır kutusunu çiz. Komşuluk, geçiş hedefi, yön ve checkpoint oda sınırlarından hesaplanır; kapı tetikleyicisi yoktur. Gerekçeler: [`../oda-gecis-plani.md`](../oda-gecis-plani.md).

## Yeni oda yapma

**Tek tık:** komşu odayı seç, `Rock The Game/Yeni oda` penceresinde yanı (sağ, sol, üst, alt) ve boyutu ver.
`RoomCreator`, `RoomNew.prefab`'dan bir `Room` koyar: komşuyla 1 birim dikişli sınır kutusu (yan odalar alttan hizalı, üst/alt odalar ortalı; L odada o yöne en çok uzanan alan esas), boş Tilemap'ler, tek checkpoint, komşunun kimliğinden sonraki ilk boş `roomId`. Şablonun örnek node'ları ve ikinci checkpoint'i kaldırılır. "Prefab olarak kaydet" açıksa (varsayılan) `Assets/Prefab/New/Room/` altına variant kaydedilir. Başka bir odayla 3 birimden derin çakışacaksa hiçbir şey yapmaz. Sonra: zemini boya, komşunun duvarında geçit aç.

**Elle:**

1. Odayı sahneye koy (`Room` bileşeni, `roomId` elle).
2. Sınır kutusunu çiz (`roomBounds`; sığmıyorsa inspector'daki **Ek alan ekle**).
3. `Rock The Game/Oda bağlantılarını denetle` menüsünü çalıştır.

## `roomId`

Yarış sıralaması ve ceza "ana yol = kimlik − 1" kuralına dayanır; numara kendiliğinden değiştirilmez (kayıtlı yarışlar bozulur). Room inspector'ındaki **Sıradaki boş kimlik** düğmesi en büyük komşu kimliğinden sonraki ilk boş numarayı yazar (komşu yoksa en küçük boş). Denetim ayrıca şunları bulur: kimlik ≤ 0 (uyarı); `id − 1` komşu değil ve `previousRoomId` boş (bilgi satırı; yan odada normal, ilk oda muaf). Oda içeriği kontrolleri (anahtar, olay, `DynamicContent`, checkpoint, node) için bkz. [`level-tools.md`](level-tools.md) → Oda denetimi.

## Nasıl çalışır

- `RoomGraph` (saf, EditMode testli): komşuluk (≤ 0,5 birim boşluk ya da çakışma; yalnız köşe değen komşu değil), ortak kenar, açıklık, aday seçimi, çıkış yönü, en yakın checkpoint.
- `RoomManager`: odaları `Awake`'te kendisi bulur, komşuları grafikten yazar, `CurrentRoom` sahibi. `RoomTracker`'ı yoksa ekler.
- `RoomTracker`: her `FixedUpdate`'te oyuncunun collider merkezini (`transform` üzerinden) sorar. Güncel odanın içindeyse hiçbir şey olmaz; dışında ve başka odanın içindeyse `RoomTransitionCoordinator.ExecuteTransition`. Geçiş sürerken, oyuncu donukken ya da respawn'da karar vermez. Aday yoksa (üstü açık oda, slingshot) ne geçiş ne ölüm.
- Checkpoint: hedef odada giriş noktasına en yakın olan; checkpoint yoksa respawn noktası değişmez.
- Geçişte kamera pan'i 0,6 sn sürer (`CameraManager.prefab`, `transitionDuration`). Geçiş titreşimi kendi süresini kullanır (`TransitionVibrationSettings`, 1 sn).
- Respawn'da kamera kaymadan snap olur (`RespawnManager`); başka odaya taşıyorsa oda da değişir.
- Pan bitince ve snap'te `CameraRig` kameranın bulunduğu yere oturur; takip oradan başlar ([`camera.md`](camera.md)).

## Çıkış işareti (`RoomExitMarker`)

Odanın altında `BoxCollider2D`. **Wall**: görünmez duvar (`RoomWall` katmanı; tırmanılmaz, duvar sensörleri görmez). **NoTransition**: bu kutudan geçiş yok. **ToRoom**: hedef elle seçilir. Her modda isteğe bağlı checkpoint. Inspector'da mod değişince kutu (trigger/katı) ve katman hemen güncellenir (`OnValidate`); Wall'dan çıkınca katman Default olur.

## Yarış bayrağı ve ceza

Ortak kenarın `Ground` karosuyla kapalı olmayan en uzun parçasının ortası (`RaceFlagPlacer.TryGetDoor`).

## Kod

`Assets/Scripts/New-Scripts/LevelChange/` (`Room`, `RoomManager`, `RoomGraph`, `RoomTracker`, `RoomExitMarker`, `RoomTransitionCoordinator`), `Editor/RoomEditor.cs`, `RoomCreator.cs`, `RoomGraphValidator.cs`, `RoomGraphGizmos.cs`.

## Bilinen kenar durumlar

- Kutular eksene hizalı olmalı (döndürülmüş kutu denetimde uyarılır).
- Duvar paylaşan yan odada "önceki oda" yanlış çıkabilir: `Room.previousRoomId` ile elle verilir (oda 22 = 11).
- Ek alanlı oda: `RoomClippedRenderer` halo'yu alanların birleşimine kırpar (alan listesi + dikiş köprüsü, `RoomGraph.ClipRects`, `RoomClip.cginc` en çok 8 dikdörtgen). `CameraOverrideZone` gizmo'su her alanı çizer, kamera görüşü birleşimden taşıyorsa turuncu (`RoomGraph.Covers`).
- Sonraki adımlar: [`../oda-gecis-sonraki-plan.md`](../oda-gecis-sonraki-plan.md).
- 15↔16 ve 17↔18 çakışmaları 3 birim eşiğini az aşıyor (uyarı).
- L biçimli oda: test odası 108 + 109 (`TestRooms`). Duran konumlarda kamera sınır içinde kaldı (2026-12-12); hareket hâlindeki kayma gamepad ile denenmedi.
