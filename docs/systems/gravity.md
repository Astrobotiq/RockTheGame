# Yerçekimi alanları: bölge, node, ters hareket

*GDD §6.2 "Yerçekimi". Son kod doğrulaması: 2026-12-25 (sınır geçişi üçgen dalgası: derleme, EditMode 2125/2125, kare görüntüsü; PlayMode ve gamepad denenmedi). Önceki: 2026-12-15 (yakınsak sınır GT1/GT3/GT5: derleme temiz, EditMode 1566/1566; PlayMode çalıştırılmadı, gamepad denemesi yapılmadı). Önceki: 2026-12-05 (takla sprite'ı GRS1: derleme, `GravityFlipVisualMathTests` 6/6, `GravityRulesTests` 46/46, Play Mode çekimi; gamepad denemesi yapılmadı). Önceki: 2026-12-04 (G görseli GG1–GG4: derleme, EditMode ve PlayMode testleri, Play Mode ekran görüntüleri; gamepad denemesi yapılmadı. Yerçekimi kuralları için son tam tur 2026-11-26).*

## Tasarım niyeti

Bazı yerlerde yerçekimi ters döner ve karakter tavanda yürür. Yalnızca yukarı ve aşağı; kamera dönmez, sol stick hep ekran-yönlüdür. Kancayla bağı: ters yerçekiminde sarkaç node'un üstünde salınır, node ile yerçekimi sallanırken çevrilir. Tasarım: [`../superpowers/specs/2026-11-24-gravity-field-design.md`](../superpowers/specs/2026-11-24-gravity-field-design.md), plan: [`../yercekimi-alani-plani.md`](../yercekimi-alani-plani.md).

## Nasıl çalışır

### Yön işareti

`PlayerController.GravitySign` (+1 aşağı, −1 yukarı) tek doğruluk kaynağıdır. `SetGravitySign` hıza dokunmaz, ±1 dışını reddeder ve değişince `GravityChanged` yayınlar. Oyuncu kodunda dikey yön içeren hesaplar bu işaretle çarpılır; `PlayerStatsSO` değerleri yerçekimine göre yorumlanır.

| Alan | Ters yerçekiminde |
|---|---|
| Sensörler (`KinematicPhysicsHandler`) | `IsGrounded` yerçekimi tarafı (tavan), `IsTouchingCeiling` karşı taraf |
| Tek yönlü platform | yalnızca yerçekimi yönünde ilerlerken engel. İstisna `WorldFixedOneWay` işaretli olan: yön her zaman dünyada aşağı (Up yerçekiminde alt yüzü zemin sayılmaz, içinden geçilir) |
| Zıplama, apex, terminal hız, tavan kesmesi (`NormalState`) | aynalı |
| Yerdeyken yön dönmesi | kenardan düşmüş gibi: coyote başlar, tamponlu zıplama korunur, hiçbir hak yenilenmez |
| Duvar | kayma yerçekimi yönüne; zıplamaların dikeyi aynalı; duvardayken yön dönerse duvarda kalınır |
| Kenardan çıkma (climb hop) | kenar duvarın alt ucunda; stick yerçekimine karşı (ekranda aşağı) basılınca sıçranır, sıçrama aynalı |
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

- `Player/Visual` kökü (`PlayerGravityVisual`): gövde, gözler ve toz efektleri onun altında. `GravityChanged`'de hareket yönüne doğru ~`GravityFlipVisualDuration` içinde 0↔180° takla; yarıda yön dönerse geldiği yoldan geri döner. Yeni yön `GravityFlipSettleTime` (0.06 sn) sabit kalmadan takla başlamaz; süre dolmadan eski yöne dönülürse hiçbir şey olmaz (sınırdaki titremede takla fırtınası olmasın). Rigidbody'li obje dönmez.
- 180° X'i de aynaladığı için `flipX` ters yerçekiminde terslenir; `PlayerController.FacingDirection` bunu hesaba katar.
- Gözler, serbest kollar (sarkma, zeminde sürünme, duvar) ve animatörün `VerticalVelocity` parametresi aynalanır.
- Takla süresince (`PlayerGravityVisual.IsFlipping`) animatör `GravityFlip` state'inde arkadan görünen tek kare sprite'ı (`Sprites/Candy/GravityFlip.png`) gösterir, gözler gizlenir (`forceRenderingOff`; kırpma etkilenmez). Dash/swing Any State geçişleri bu sürede kapalıdır; bitince dash sürüyorsa dash pozuna, değilse yer/hava/salınım animasyonuna dönülür. Multiplayer hayaleti bu sprite'ı göstermez.
- Bölge ve node görseli G (aşağıda "Görsel"): bölge renk alanı + üçgenler, node diski; çevrilme node'dan yayılan dalgayla olur.

## Yakınsak sınır

Altta Up, üstte Down ya da bölgesiz alan olan sınırda iki taraf da oyuncuyu sınıra iter; sönüm olmadığı için oyuncu sürekli gidip gelir (G10b bunu bilerek korur). Üç katman ([`../yercekimi-sinir-titreme-plani.md`](../yercekimi-sinir-titreme-plani.md)): takla sönümleme (yukarıdaki `GravityFlipSettleTime`), **`WorldFixedOneWay`** (sınıra konan dünya-sabit tek yönlü platform: Up bölgesinden yukarı gelen içinden geçer, yukarıdan düşen üstüne iner; `Platform/WorldFixedOneWay.cs`, tek yönlü collider'a eklenir) ve oda denetimi uyarısı (`YakınsakYerçekimi`, `GravityBoundaryAudit`: Up bölgesinin üst kenarı Down/bölgesiz alana açılıp kenar boyunca zemin ya da `WorldFixedOneWay` yoksa uyarır; node ile çevrilebilen bölgede iki yön de denetlenir). Denetim yaklaşıktır: desteğin üst yüzü kenarın ±0.5 birimi içinde olmalı, 0.5'ten kısa boşluk sayılmaz, çevrilebilen komşu bölge iki durumda da Up değilse üstü örtmüş sayılmaz.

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

## Görsel

Onaylı tasarım G (F + D): [`docs/ui-research/yercekimi-v4/g-f-arti-d.html`](../ui-research/yercekimi-v4/g-f-arti-d.html) (üçgen çıkıntı, daire delik, disk bölgenin çerçeve renginde; mavi aşağı, kırmızı yukarı). Plan: [`../superpowers/plans/2026-12-04-gravity-visual-g.md`](../superpowers/plans/2026-12-04-gravity-visual-g.md). A/B/C/D/F prototipleri ve yer tutucu oklar silindi (tasarım kaydı HTML'lerde).

- **Bölge:** `GravityZoneVisual` + `Shader/Gravity/GravityZone.shader` + `Material/Gravity/Mat_GravityZone.mat`, `GravityZone.prefab` üzerinde. Dolgu, 4×4 hücreli kayan üçgenler (yerçekimi yönünde 0.4 birim/sn), çerçeve bandı. Node çevirince (`GravityZone.Flipped`) çevrilme dalgası 60 birim/sn yayılır: dalga gelene kadar eski, sonra yeni dolgu rengi (keskin cephe, 0.8 sn'de sönen çerçeve renginde ince halka); her üçgen kendi zamanında düzleşip ters yönde aşarak açılır (0.3 sn, `easeOutBack`) ve kısa bir koyu mürekkep nabzı atar. Ölüm sıfırlaması animasyonsuzdur.
- **Bölge alanları:** `waveOrigin` (dalganın çıktığı node; bölgeyi son çeviren node `GravityZone.LastFlipSource` her zaman önce gelir, `waveOrigin` yalnızca kaynak yokken kullanılır; atanmışsa nokta dalgası, boşsa ilk işaretli `boundaryEdges` kenarından çizgi dalgası, hiçbiri yoksa bölge merkezi), `boundaryEdges` (sol, sağ, alt, üst; 1 = sınır bandı), `clearAround` (en fazla 4 obje, çevresinde üçgenler silinir; `waveOrigin` otomatik ilk daire) ve `clearRadius` (2.4). Birden çok node aynı bölgeyi çeviriyorsa dalga yalnızca `waveOrigin`'dekinden çıkar.
- **Node:** `GravityNodeVisual` (görsel çocukta `ShaderVisual`) + `Shader/Gravity/GravityNode.shader` + `Mat_GravityNode.mat`, `Node-GravityFlip.prefab` üzerinde. Disk bölgenin çerçeve rengindedir, yerçekimi tarafında üçgen çıkıntı taşır. Oyuncu döndükçe kenara yakın 8 daire delik açılır (delik rengi bölgenin dolgu rengi); tur bitip bölge çevrilince disk tur yönünde yarım tur "tık" atar, delikler 0.22 sn açık kalıp kapanır. Başlangıç açısı ve yön `FullRotationNode.StartAngle` / `IsClockwise`'tan gelir. Prefabdaki gizli `ProgressDriver` çocuğu `progressRingRenderer`'a bağlıdır; yoksa `FullRotationNode.Progress` hep 0 kalır. Node'un `zone` alanı (görsel çocukta ve `GravityFlipRotationEffect`'te) odada atanır.
- Materyalde `_DiscUseInk` (node diskini siyaha alır) ve renk paleti (`_DownEdge`, `_UpEdge`, ...) ayarlanabilir; renk kararları kullanıcınındır.
- Bilinen: gerçek kancalı turla ve gamepad ile denenmedi (Play Mode'da `FullRotationNode` API'si sürülerek bakıldı); seviye arka plan shader'ı üzerinde okunurluk ve bordo disk / diken karışması GG5'te bakılacak.

**Sınır geçişi (yalnız görsel).** Oyuncu 2 birim/sn'den hızlıyken işaretli bir sınır kenarının 2 birim yakınından bölgeye girer ya da çıkarsa, geçiş noktasından bir dalga üçgenleri çekim yönünde koşturur (`GravityZoneVisual.Cross` → `_CrossPoint`, `_CrossTime`; sayılar `GravityZone.shader` içinde: 2,2 birim, %25 büyüme). Çevrilmeden sonraki 0,6 sn'de başlamaz, çevrilme gelirse silinir.

## Tunable'lar

| Alan | Değer | Anlamı |
|---|---|---|
| `GravityFlipVisualDuration` | 0.15 sn | yarım takla süresi (yalnızca görsel) |
| `GravityFlipSettleTime` | 0.06 sn | yeni yön bu kadar sabit kalmadan takla başlamaz (yalnızca görsel; fizik anında döner) |
| `SwingStickReleaseThreshold` | 0.2 | sallanırken stick X bunun altında bırakılmış sayılır, yön yeniden okunur |

## Kod

- `Gravity/`: `GravityDirection`, `GravityZone`, `GravityZoneSelection`, `GravityZoneTracker`, `GravityDirectionEventChannelSO`, `GravityFlipState`, `GravityZoneVisual`, `GravityNodeVisual`
- `Player/Nodes/Rotation/GravityFlipRotationEffect.cs`
- `Player/Visual/PlayerGravityVisual.cs`, `GravityFlipVisualMath.cs`
- `PlayerController` (`GravitySign`, `CheckLedge`, `FacingDirection`), `KinematicPhysicsHandler`, `States/`

## Testler

`GravityRulesTests` (PlayMode, G1–G15; kurallar [`../bozulmamali-davranislar.md`](../bozulmamali-davranislar.md) "Yerçekimi"), `GravityZoneSelectionTests`, `GravityFlipVisualMathTests`, `GravityBoundaryAuditTests` ve `SwingStickLatchTests` (EditMode).

## Bilinen kenar durumlar ve sınırlar

- **Yukarı oda geçişi dünya yönünde zıplatır.** `PlayerController.UnfreezeFromTransition(Up)` yerçekiminden bağımsız `+JumpSpeed` verir (CM5'ten beri `AirEntry.Jump()` ile, yani zıplama tutmalı; tutma yalnızca yukarı hız yerçekimine karşıysa başlar). Ters yerçekiminde bu, o anki "düşme" hızının yerine geçer (yavaşlatır, sonra yeniden hızlanır). Ters yerçekiminde **aşağı** geçişte (yerçekimine karşı) destek yoktur.
- **Kamera:** öne bakış hıza göre simetrik; yerçekimine bağlı dikey ofset yok (kod okuması; gamepad ile bakılmalı).
- **Aynalanmayanlar:** dayanıklılık barı hep dünyada yukarıda; ölüm efektinin kafası yukarı bir konumdan çıkıp aşağı düşer; hareketli yüzeyden zıplama katkısı dünya eksenindedir.
- **Yalnızca oyuncu etkilenir:** asit, tehlikeler, toplanabilirler, ölüm parçaları, polen normal kalır. **İstisna: cam kavanoz** (`FairyJar`): bulunduğu bölge node ile çevrilince (`GravityZone.Flipped`) zinciri kopar, yeni yönde düşer ve değdiği ilk yüzeyde kırılır ([`collectibles.md`](collectibles.md)).
- **Multiplayer kapsam dışı:** hayalet rakip dönmez ve ters yerçekiminde yanlış yöne bakar.
- **Spiral ve slingshot** ters yerçekiminde ayrıca test edilmedi.
- **Oklar** parlak arka planda soluk kalıyor; son görünüş ayrı `#art` işi.
