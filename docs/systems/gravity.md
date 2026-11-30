# Yerçekimi alanları: bölge, node, ters hareket

*GDD §6.2 "Yerçekimi". Son kod doğrulaması: 2026-11-26 (GF1–GF8 ve sallanırken stick kilidi: derleme, EditMode ve PlayMode testleri; test odasında Play Mode turu 25 Kasım; gamepad denemesi yapılmadı).*

## Tasarım niyeti

Bazı yerlerde yerçekimi ters döner ve karakter tavanda yürür. Yalnızca yukarı ve aşağı; kamera dönmez, sol stick hep ekran-yönlüdür. Kancayla bağı: ters yerçekiminde sarkaç node'un üstünde salınır, node ile yerçekimi sallanırken çevrilir. Tasarım: [`../superpowers/specs/2026-11-24-gravity-field-design.md`](../superpowers/specs/2026-11-24-gravity-field-design.md), plan: [`../yercekimi-alani-plani.md`](../yercekimi-alani-plani.md).

## Nasıl çalışır

### Yön işareti

`PlayerController.GravitySign` (+1 aşağı, −1 yukarı) tek doğruluk kaynağıdır. `SetGravitySign` hıza dokunmaz, ±1 dışını reddeder ve değişince `GravityChanged` yayınlar. Oyuncu kodunda dikey yön içeren hesaplar bu işaretle çarpılır; `PlayerStatsSO` değerleri yerçekimine göre yorumlanır.

| Alan | Ters yerçekiminde |
|---|---|
| Sensörler (`KinematicPhysicsHandler`) | `IsGrounded` yerçekimi tarafı (tavan), `IsTouchingCeiling` karşı taraf |
| Tek yönlü platform | yalnızca yerçekimi yönünde ilerlerken engel |
| Zıplama, apex, terminal hız, tavan kesmesi (`NormalState`) | aynalı |
| Yerdeyken yön dönmesi | kenardan düşmüş gibi: coyote başlar, tamponlu zıplama korunur, hiçbir hak yenilenmez |
| Duvar | kayma yerçekimi yönüne; zıplamaların dikeyi aynalı; duvardayken yön dönerse duvarda kalınır |
| Kenardan çıkma | kenar duvarın alt ucunda; stick yerçekimine karşı (ekranda aşağı) tutulur |
| Tek/çift kanca | yerçekimi ve tek kanca hop'u aynalı; eğim kontrolü (S1/S2) `Vector2.up * sign` |
| Sallanırken stick | tek kancada itme teğete uygulandığı için `GravitySign` ile çarpılır: node'un üstünde asılıyken sağ sağdır (normal yerçekimiyle node'un üstüne çıkınca eskisi gibi ters). İşaret stick basıldığı anda alınır ve bırakılana (`SwingStickReleaseThreshold`) ya da öbür tarafa basılana kadar kilitlidir (`SwingStickLatch`): yerçekimi sınırındaki node'da basılı tutmak aynı yöne döndürmeye devam eder. Çift kanca zaten yatay hıza ekler |
| Dash, slingshot nişanı, launch pad | dünya yönünde, değişmez; sonrasındaki uçuş yerçekimini kullanır |

### Bölge ve takipçi

- `GravityZone` (trigger `BoxCollider2D` + yön). Oyuncunun yönü her an **içinde olduğu en son girilen bölgenin o anki yönü, yoksa aşağı**dır.
- `GravityZoneTracker` oyuncuya `PlayerController.Awake`'te eklenir. Her fizik adımında `OverlapBox` ile bölgeleri sorgular; trigger callback'i kullanmaz (bir adım gecikmeli yön sınırda hızı büyütebilirdi). Yalnızca bölgelerden türeyen yön **değişince** yazar. Kapalı (uyuyan odadaki) bölge sayılmaz.
- `Recompute()` giriş sırasını unutur ve yönü konumdan yazar; `OnEndRespawn` (respawn, multiplayer cezası) çağırır.
- Öncelik mantığı saf `GravityZoneSelection` (`GravityZoneSelectionTests`).

### Node

`Node-GravityFlip` = `Node-FullRotation` varyantı + `GravityFlipRotationEffect`. Etrafında bir tur dönülünce atanmış bölge `Flip()` edilir; aynı tutunuşta yalnızca bir kez (`OncePerConnection`). Node'lu oda, odayı kaplayan **tek** bir bölgedir. Bölge odadan çıkınca son yönünü korur, ölümde yazıldığı yöne döner (`PlayerHealth.OnDeath`, `Start`/`OnDestroy` aboneliği: uyuyan oda da sıfırlanır). Yön değişimi `GravityDirectionEventChannelSO` ile de yayınlanır (şu an dinleyen yok). Ayrıca `GravityZone.Flipped` olayı yalnızca node çevirince yayınlanır, ölüm sıfırlamasında yayınlanmaz (cam kavanoz buna tepki verir).

### Görsel

- `Player/Visual` kökü (`PlayerGravityVisual`): gövde, gözler ve toz efektleri onun altında. `GravityChanged`'de hareket yönüne doğru ~`GravityFlipVisualDuration` içinde 0↔180° takla; yarıda yön dönerse geldiği yoldan geri döner. Rigidbody'li obje dönmez.
- 180° X'i de aynaladığı için `flipX` ters yerçekiminde terslenir; `PlayerController.FacingDirection` bunu hesaba katar.
- Gözler, serbest kollar (sarkma, zeminde sürünme, duvar) ve animatörün `VerticalVelocity` parametresi aynalanır.
- `GravityArrowsVisual` + `Shader/GravityArrows`: bölge boyutunda quad, yerçekimi yönünde kayan oklar (mavi aşağı, kırmızı yukarı). **Yer tutucu.**

## Bölge ve node nasıl kurulur

- Bölge: `Prefab/New/Gravity/GravityZone.prefab`'ı sürükle, `BoxCollider2D` boyutunu ve `direction`'ı ayarla (scale'i değiştirme gereği yok).
- Node: `Prefab/New/Node/Node-GravityFlip.prefab`, `zone` alanına odayı kaplayan bölgeyi bağla.
- Ters yerçekimiyle üst odaya geçiş isteniyorsa üst odanın girişine de Up bölgesi koy; yoksa oyuncu geri düşer.

## Test odası

`RoomNew-GravityTest` (id 102, `TestRooms` sahnesinde x −960) ve `RoomNew-GravityTestUpper` (id 103, onun sağ üstünde). Oynamak için `LevelBootstrapper.startingRoom`'u geçici olarak `RoomNew-GravityTest` yap, sonra oda 1'e geri al.

| Bölüm | İçerik |
|---|---|
| A | kenarı açık Up bölgesi (sınırda inip çıkma) |
| B | tavan + taban koridoru, tavandan sarkan duvar (ters duvar ve kenar) |
| E | tek yönlü platform, hareketli platform, tavanda launch pad (hepsi ters bölgede) |
| C | odayı kaplayan Down bölgesi + alt ve üst `Node-GravityFlip` |
| D | Up sütunu → yukarı geçiş → üst odada Up girişi, tavandan sağa yürüyüp boşluktan dönüş |
| F | yatay sınırda normal node (üstü ters, altı normal) |
| G | dikey sınırda normal node (solu ters, sağı normal) |

F ve G ölçümü (25 Kasım, stick girdisi yok, tek kanca): ikisinde de oyuncu durmadan tam tur atar ve hızlanır (F ~28, G ~37 birim/sn; `MaxSwingSpeed` yalnızca stick katkısını sınırlar). G'de beklenen: sınır motor gibi iter. F'deki hız artışının nedeni incelenmedi. Yön, oyuncu kutusu bölgeye değince döndüğü için bölge kenarları node hizasından yarım birim kaydırıldı.

## Tunable'lar

| Alan | Değer | Anlamı |
|---|---|---|
| `GravityFlipVisualDuration` | 0.15 sn | yarım takla süresi (yalnızca görsel) |
| `SwingStickReleaseThreshold` | 0.2 | sallanırken stick X bunun altında bırakılmış sayılır, yön yeniden okunur |

## Kod

- `Gravity/`: `GravityDirection`, `GravityZone`, `GravityZoneSelection`, `GravityZoneTracker`, `GravityDirectionEventChannelSO`, `GravityArrowsVisual`
- `Player/Nodes/Rotation/GravityFlipRotationEffect.cs`
- `Player/Visual/PlayerGravityVisual.cs`, `GravityFlipVisualMath.cs`
- `PlayerController` (`GravitySign`, `CheckLedge`, `FacingDirection`), `KinematicPhysicsHandler`, `States/`

## Testler

`GravityRulesTests` (PlayMode, G1–G15; kurallar [`../bozulmamali-davranislar.md`](../bozulmamali-davranislar.md) "Yerçekimi"), `GravityZoneSelectionTests`, `GravityFlipVisualMathTests` ve `SwingStickLatchTests` (EditMode).

## Bilinen kenar durumlar ve sınırlar

- **Yukarı oda geçişi dünya yönünde zıplatır.** `PlayerController.UnfreezeFromTransition(Up)` yerçekiminden bağımsız `+JumpVelocity` verir. Ters yerçekiminde bu, o anki "düşme" hızının yerine geçer (yavaşlatır, sonra yeniden hızlanır). Ters yerçekiminde **aşağı** geçişte (yerçekimine karşı) destek yoktur.
- **Kamera:** öne bakış hıza göre simetrik; yerçekimine bağlı dikey ofset yok (kod okuması; gamepad ile bakılmalı).
- **Aynalanmayanlar:** dayanıklılık barı hep dünyada yukarıda; ölüm efektinin kafası yukarı bir konumdan çıkıp aşağı düşer; hareketli yüzeyden zıplama katkısı dünya eksenindedir.
- **Yalnızca oyuncu etkilenir:** asit, tehlikeler, toplanabilirler, ölüm parçaları, polen normal kalır. **İstisna: cam kavanoz** (`FairyJar`): bulunduğu bölge node ile çevrilince (`GravityZone.Flipped`) zinciri kopar, yeni yönde düşer ve değdiği ilk yüzeyde kırılır ([`collectibles.md`](collectibles.md)).
- **Multiplayer kapsam dışı:** hayalet rakip dönmez ve ters yerçekiminde yanlış yöne bakar.
- **Spiral ve slingshot** ters yerçekiminde ayrıca test edilmedi.
- **Oklar** parlak arka planda soluk kalıyor; son görünüş ayrı `#art` işi.
