# Peri ve cam kavanoz (slingshot yenileyici) — tasarım

*2026-11-29. Durum: taslak, geliştirici onayı bekliyor.*

## Niyet ve neden

Slingshot hakkını yenileyen toplanabilir bugün yer tutucu bir çilek (`Collectable-Slingshot`, Pixel Adventure `Strawberry.png`). Geliştirici onu Zelda perilerine benzeyen, yaşayan bir şeye çevirmek istiyor: bir node'un etrafında dönen ya da süzülen bir **peri**. Bazı yerlerde peri zincirle asılı bir **cam kavanozda** durur. Kavanoz yalnızca dash ile kırılır. Böylece slingshot yenilemesi bir dash hedefine bağlanır ve iki hak arasında bağlantı kurulur. Yerçekimi node'u olan odalarda yerçekimini çevirmek kavanozu düşürüp kırar. Bu da yerçekimini bulmacanın parçası yapar: periyi serbest bırakmanın ikinci bir yolu olur.

İlk kullanım: slingshot'ın tanıtıldığı oda 6'da, çileğin bugün durduğu yerde, tavandan asılı bir kavanoz.

## Hedefler

- Serbest peri: dokununca `PlayerController.ResetSlingshot()`. Bir hedef `Transform`'un (node) etrafında döner ya da hedefin yanında süzülür. Hedef yoksa olduğu yerde süzülür.
- Cam kavanoz: zincirle asılı, geçirgen (oyuncu içinden geçer), yalnızca dash ile kırılır. Kırılınca içindeki peri serbest kalır ve kendi hedefine uçar.
- Yerçekimi: kavanozun bulunduğu odanın `GravityZone`'u yön değiştirirse zincir kopar, kavanoz yeni yönde düşer ve çarptığı yüzeyde kırılır.
- Ölüm ve multiplayer cezası: kavanoz, peri ve zincir başlangıç hâline döner.
- Çilek her yerde periyle değişir.

## Hedef dışı

- Zincir fiziği (eklemler, ip simülasyonu). Zincir yalnızca görsel.
- Perinin ya da kavanozun kalıcı kaydı (save). Toplanabilirlerde zaten yok.
- Perinin ve camın son görseli. Bunlar ayrı `#art` işleri, bu tasarım yer tutucu görselle çalışır.
- Multiplayer'da hayalet rakibin kavanoz kırması. Kavanoz yalnızca yerel oyuncuya tepki verir.

## Anti-hedefler (çalışsa da başarısızlık sayılır)

- Dash hızında kavanozun içinden geçip kırmamak (tünelleme).
- Kavanozun dash'i kesmesi ya da karakteri yavaşlatması. Dash kavanozu kırarken akmaya devam etmeli.
- Kavanozun oyuncuyu itmesi, sıkıştırması ya da öldürmesi.
- Uyuyan odada yerçekimi sıfırlanınca kavanozun yarım hâlde kalması.

## Davranış (geliştiricinin kararları)

| Durum | Ne olur |
|---|---|
| Dash'le kavanoza girmek | Kavanoz kırılır, slingshot hakkı **hemen** yenilenir (periyi toplamak sayılır). Dash kesilmeden devam eder, kısa bir hit-stop olur. ~~Peri kullanılmış hâlde hedefine uçar, `respawnDelay` sonra canlanır.~~ **2026-11-30 değişti:** peri hedefe gitmez, yukarı uçup kaybolur; kavanoz sıfırlanana kadar dönmez. Node etrafında dönen peri yalnızca yerçekimiyle kırılınca. |
| Dash'siz kavanoza çarpmak | *(2026-11-30 değişti, eskiden katıydı)* Kavanoz **geçirgen**: karakter ölüm kafaları gibi içinden geçer, kavanoz kırılmaz. Kavanozun üstünde durulmaz. Sallanma: [`../../peri-kavanoz-etkilesim-ses-plani.md`](../../peri-kavanoz-etkilesim-ses-plani.md). |
| Yerçekimi kavanozun odasında yön değiştirir | Zincir **her yön değişiminde** kopar (yön ne olursa olsun). Kavanoz yeni yerçekimi yönünde düşer ve çarptığı yüzeyde kırılır. Hak **yenilenmez**. Peri canlı (toplanabilir) hâlde hedefine uçar. |
| Serbest periye dokunmak | Hak yenilenir, peri kaybolur, `respawnDelay` sonra aynı hedefte yeniden belirir (bugünkü çileğin davranışı). |
| Kırılan kavanoz | Ölene ya da multiplayer cezasıyla oda sıfırlanana kadar geri gelmez. |
| Ölüm | Kavanoz yeniden asılı, peri içinde. Yerçekimi bölgesi de zaten sıfırlanıyor. |

Q2 yorumu, geliştiriciye teyit için sunuldu: "Dash'le kırınca periye sonradan dokunmak hakkı bir kez daha vermez." Bu, perinin kullanılmış hâlde uçması ve süre dolunca canlanmasıyla sağlanır.

## Yaklaşımlar

- **A — Ayrı `Fairy` ve `FairyJar` bileşenleri, düşüşü kendi kodumuz hesaplar (seçilen).** Peri mevcut `Collectible` + `SlingshotRefillEffect` üstüne kurulur, kavanozsuz da kullanılır. Kavanozun düşüşü kinematiktir: kendi hızını integre eder, çarpışmayı `Physics2D.BoxCast` / `Cast` ile bulur. Bu, oyuncunun kinematik fiziğiyle tutarlı, hit-stop'ta durdurulabilir, ve düşüş matematiği saf olduğu için EditMode testi yazılabilir.
- **B — Kavanoz dinamik `Rigidbody2D` ile düşer.** Daha az kod. Ama oyuncuyu itebilir, hit-stop ve oda uykusuyla tahmin edilemez davranır, ve projede bunu yapan başka obje yok. Elendi.
- **C — Tek bileşen.** Serbest peri ayrıca gerektiği için elendi.

## Yapı

### `Fairy` (`New-Scripts/Collectible/Fairy.cs`)

- Aynı objede `Collectible` (+ `SlingshotRefillEffect`) ile çalışır. `Collectible`'ın toplama, ses, ölüm ve süreli yeniden doğma akışı aynen kullanılır.
- Hareket modları: `Orbit` (hedef etrafında yarıçap + açısal hız), `Hover` (hedefin yanında küçük bir süzülme), `FlyTo` (bırakıldığında hedefe kavis çizerek uçar, sonra hedefin modu başlar). Hedef `Transform` olduğu için hareketli node'ları da takip eder.
- `Release(Transform target, bool spent)`: kavanoz bunu çağırır. `spent` true ise peri soluk görünür, collider kapalı uçar, `respawnDelay` sonra canlanır.
- Kavanozdayken peri hareketsizdir (ya da kavanozun içinde küçük bir süzülme yapar), collider'ı kapalıdır.

### `FairyJar` (`New-Scripts/Collectible/FairyJar.cs`)

- Trigger `BoxCollider2D`, `Default` katmanında (2026-11-30; proje `queriesHitTriggers` açık olduğu için `Ground` katmanındaki trigger da oyuncuyu durdurur), içinde bir `Fairy` referansı, hedef `Transform`, zincir görseli.
- **Dash algılama:** `SwapBlockPair` kalıbı. Her `FixedUpdate`'te `player.CurrentState is DashState && !player.IsPaused` ise oyuncunun bu adımdaki taranmış kutusu (`SwapBlockSweep.ForPlayer`) kavanozun kutusuyla kesişiyor mu diye bakılır. Kesişiyorsa collider **çarpışmadan önce** kapatılır, böylece kinematik çözücü dash'i kesmez. Sıra sorunu varsa (oyuncu fiziği kavanozdan önce çalışırsa), çözüm builder'a bırakıldı ama kural sabit: dash kavanozla durdurulamaz.
- **Kırılma:** collider kapanır, kavanoz görseli kırık parçalara geçer (basit parçacık), ses kanalına olay gider, `HitStopEvents.RequestHitStop(süre)` (yalnızca dash ile kırılınca), titreşim için `*VibrationSettingsSO` kalıbına uyan bir profil, sonra `fairy.Release(target, spent: dashIleKirildi)`. Dash ile kırılınca `player.ResetSlingshot()` çağrılır.
- **Yerçekimi:** kavanoz `Start`'ta kendi konumunu içeren `GravityZone`'u bulur (ya da inspector'dan atanır) ve onun `DirectionChanged` olayına abone olur. Bölge yoksa yerçekimi tepkisi yoktur. Yön değişince: zincir kopma görseli, durum `Falling` olur.
- **Düşüş:** hız `fallGravity` ile yeni yöne doğru artar (`maxFallSpeed` ile sınırlı). Her adımda kavanozun kutusu hareket yönünde cast edilir. Oyuncu katmanı hariç, zemin/duvar katmanına çarpınca kırılır. Hit-stop sırasında (`HitStopEvents.IsActive`) düşüş durur. Bölge düşüş sırasında yeniden dönerse düşüş yönü yeni yöne çevrilir (kopmuş zincir geri gelmez).
- **Düşüş sırasında oyuncu kavanoza dash atarsa** normal dash kırılması olur (hak yenilenir, peri kullanılmış).
- **Düşerken oyuncuya çarpmak:** kavanoz oyuncuyu itmez. Collider düşüş sırasında trigger'a çevrilir ya da oyuncu katmanıyla çarpışmaz. Kavanoz oyuncunun içinden geçer.
- **Sıfırlama:** `PlayerHealth.OnDeath` (`Start`/`OnDestroy` aboneliği, `GravityZone` ve `Collectible` kalıbı, uyuyan oda dahil) ve multiplayer için `RoomStateReset.ResetRoom` içinde odanın `FairyJar`'larını sıfırlayan bir satır. Sıfırlama: başlangıç konumu, zincir, collider, peri içinde ve canlı, `Fairy`'nin bekleyen yeniden doğma görevi iptal.

### Ayarlar

`FairySettingsSO` (tek asset, ScriptableObject kalıbı): yörünge yarıçapı ve hızı, süzülme genliği, uçuş süresi, `respawnDelay` (bugünkü 3 sn), kavanoz `fallGravity`, `maxFallSpeed`, kırılma hit-stop süresi, soluk alfa. Değerler başlangıç önerisi, gamepad testiyle ayarlanır (kural 4).

### Prefab ve sahne

- `Prefab/New/Collectable/Fairy.prefab` (serbest peri) ve `FairyJar.prefab` (içinde peri).
- Mevcut çilek örnekleri periyle değişir. Sahnede `Collectable-Slingshot` prefab'ına doğrudan referans bulunmadı, örnekler muhtemelen koparılmış. Editor ile `SlingshotRefillEffect` taşıyan objeler listelenip tek tek değiştirilecek.
- Oda 6: çileğin yerine tavana zincirle asılı bir `FairyJar`. Hedef node, odanın son node'u. Tutorial: aşağıda "Oda 6: kavanoz tutorial'ı".
- Yerçekimi test odası (`RoomNew-GravityTest`, bölüm C) içine bir kavanoz, node ile çevirme senaryosu için.

## Testler

- **EditMode:** düşüş matematiği (saf bir `FairyJarFallMath`: hız integrasyonu, yön değişimi, sınır), yörünge konumu (saf fonksiyon).
- **PlayMode (kural testleri, geliştirici onaylar):** dash ile kırınca hak yenilenir ve dash hızı düşmez; dash'siz çarpma kırmaz; bölge dönünce kavanoz düşer ve kırılır, hak yenilenmez; ölünce sıfırlanır; kullanılmış peri süre dolmadan toplanamaz. `docs/bozulmamali-davranislar.md`'ye yeni kurallar.

## Doküman güncellemeleri

- `docs/GDD.md` §6.2 "Slingshot yenileyici": peri + kavanoz.
- `docs/systems/collectibles.md`: yeni satır ve bölüm. Madde 4 ("her zaman yeniden doğuyor") güncellenir.
- `docs/systems/gravity.md`: "Yalnızca oyuncu etkilenir" maddesine kavanoz istisnası.

## Reviewer sonrası netleşenler (tasarımcının kararları, *[karar]* = geliştirici onayı bekler)

- **Kavanoz sabittir.** Hareketli platforma, takas bloğuna bağlanmaz; zincirin hafif sallanması yalnızca görseldir. *[karar]*
- **`GravityZone.DirectionChanged` bugün var** ve hem `Flip()` hem ölümde `ResetToAuthored()` için tetikleniyor (oda uykusu tetiklemiyor). Ölüm sıfırlamasında kavanoz düşmemeli. Abonelik sırası belirsiz olduğu için olaya bir sebep eklenir (`Flip` / `Reset`); kavanoz yalnızca `Flip`'e tepki verir. Bu, `GravityZone`'da küçük bir değişiklik ve tek dinleyici olan `GravityArrowsVisual` / kanal etkilenmez. *[karar]*
- **Düşüş maskesi** oyuncunun katı zemin maskesiyle aynı (`KinematicPhysicsHandler`). Tek yönlü platform yalnızca düşüş yönü onun engellediği yöndeyse sayılır. Kavanoz değdiği ilk yüzeyde kırılır, yüzeyin sonra hareket etmesi ya da kırılması önemsizdir. Yön boyunca hiçbir şey yoksa `maxFallDistance` (ayar) sonra havada kırılır. *[karar]*
- **Düşen kavanoz zararsızdır**: hasar vermez, oyuncunun hangi durumda olduğuna bakmadan içinden geçer. Yalnızca dash kırar.
- **Kullanılmış perinin süresi kırılma anından sayılır**, ama peri hedefe varmadan canlanmaz (`max(respawnDelay, uçuş süresi)`). Bunun için `Fairy` kendi durumunu tutar (`InJar` → `Flying` → `Spent`/`Live`). `Collectible`'ın kendi süreli doğma bayrağı peri için kapalı kalır, süreyi `Fairy` yönetir ve `Collectible.ForceReset()` ile canlandırır. *[karar]*
- **Multiplayer cezası:** `RoomStateReset.ResetRoom` zaten pasif objeleri de buluyor, kavanozlar oraya eklenir. Hayaletin dash'i sayılmaz.
- **Hedef boşsa** peri kavanozun durduğu yerde süzülür.
- **Çilek değişimi:** Editor açılınca `SlingshotRefillEffect` taşıyan objeler listelenir. Bağlı olay ya da tutorial tetikleyicisi olan varsa değişimden önce geliştiriciye gösterilir.

## Oda 6: kavanoz tutorial'ı

### Niyet

Oda 6 slingshot'ın tanıtıldığı oda: oyuncu node'dan node'a slingshot atarak yukarı tırmanıyor. Son node'a vardığında hakkı bitmiş oluyor. Bugün tepede bir çilek alıp hakkı yenileyerek odadan çıkıyor. Yeni hâlinde çileğin yerinde bir kavanoz var. Oyun iki kez duruyor ve oyuncuya önce "kavanoza dash at", sonra "hakkın yenilendi, slingshot at" diyor. Böylece kavanoz ve "dash ile yenile" bağlantısı ilk karşılaşmada öğretilmiş oluyor.

### Akış (geliştiricinin kararları)

| Adım | Ne olur | Biter |
|---|---|---|
| `Waiting` | İpuçları gizli. | Oyuncu havada (`IsInNormalAir`), anchor yok, `!CanSlingshot`, `HasDashCharge`, kavanoz sağlam ve dash menzilinde (`DashDistance` + kavanoz yarı boyu, arada engel yok). |
| `Slowing` | `timeScale` → `SlowScale`, rampa. | Rampa bitti ve dikey hız ≤ 0 (tepe; yerçekimine göre). |
| `Aim` | `timeScale` 0. İpucu: "Aim at Jar" + LS. | LS yönü kavanoza doğru (açı toleransı, ayar) ve `AimConfirmTime` sürdü. |
| `Dash` | İpucu: "Dash" + Batı tuşu. Zaman hâlâ 0. | Oyuncu `DashState`'e girdi → zaman 1'e döner (rampa yok, dash kesilmesin). Nişan `AimLostGrace` kadar kaybolursa `Aim`'e döner. |
| `Dashing` | İpucu yok, zaman 1. | Dash bitti. Kavanoz kırıldıysa `Refilled`, kırılmadıysa (ıska) `Waiting` (ceza yok). |
| `Refilled` | `timeScale` hızla 0. İpucu: "Slingshot Ready" + LT+RT. Kollar zaten "dolu" renginde. | Oyuncu `SlingshotState`'e girdi (ya da başka bir anchor/state) → `Done`. |
| `Done` | Zaman 1'e rampa, ipuçları çıkar. Oturumda bir daha çalışmaz. | — |

- **Güvenceler (oda 5'ten aynen):** zaman durduran adımlarda oyuncu yere iner, ölür, oda uyur ya da beklenmedik bir state'e geçerse akış `Waiting`'e döner ve zaman hemen 1 olur. Zamanı yalnızca kendisi değiştirdiyse geri yükler (pause'u ezmez). Çok oyunculu oturumda (`PauseManager.IsPauseBlocked`) çalışmaz. Sayaçlar unscaled.
- **`Refilled` adımında son node kanca menzilinde olmalı.** Yerleşim bunu garanti eder. Değilse ipucu yine görünür, oyuncu zaman 0'da hiçbir şey yapamaz. Bu yüzden `Refilled`'da da "node menzilde değilse zamanı bırak" güvencesi var.
- **Dash hakkı:** tırmanış boyunca yere basılmadığı için oyuncu daha önce dash attıysa hak yoktur ve tutorial başlamaz. Kavanoz yalnızca slingshot'ı yeniler. Yerleşim, son node'a dash'siz varılabilecek şekilde kalmalı. *[karar]*
- **Peri:** dash ile kırıldığı için yukarı uçup kaybolur (2026-11-30 kararı; önceki tasarımda son node'a uçup dönüyordu).
- **Yazılar İngilizce**, oda 5 ile aynı ipucu grubu prefab'ları (`Tutorial-Animation-TextEffect` ailesi). İkonlar: LS, Batı tuşu, LT+RT. *[karar]*

### Kod

- `Tutorial/DashJarTutorialFlow.cs`: saf C#, `SwingTutorialFlow` kalıbında. Girdilerden adımı ve hedef zaman ölçeğini üretir. EditMode testleri (`DashJarTutorialFlowTests`) yazılır.
- `Tutorial/DashJarTutorial.cs`: oyuncu ve kavanozdan girdileri toplar, `timeScale` + `fixedDeltaTime` yazar (`SwingTutorial` ile aynı yazım ve geri yükleme kuralı). Kavanozun "dash ile kırıldı" bilgisini `FairyJar`'ın bir olayından alır.
- **Ayarlar:** `SwingTutorialSettingsSO` alanları yetiyorsa yeni bir asset örneği, nişan açı toleransı gerekiyorsa küçük bir `DashJarTutorialSettingsSO`.
- **İpuçları:** `SwingTutorialHints`'in yay ile aç/kapa mantığı `SwingTutorialStep`'e bağlı. Builder ya bunu adım tipinden bağımsız hâle getirir (ortak bir ipucu grubu animatörü) ya da aynı `UiSpring` kalıbıyla kardeş bir `DashJarTutorialHints` yazar. Hangisi daha küçük diff ise o (kural 2).
- Sahne: `RoomNew-6/DynamicContent/DashJarTutorial` (oda uyuyunca kapanır, zaman geri gelir).
- Doküman: `docs/systems/` altında oda 5'in dosyasının kardeşi ya da `swing-tutorial.md`'ye bir bölüm.

### Yerleşim (`#level`)

Kavanoz, son slingshot'ın bittiği yer ile son node arasında, çileğin bugünkü yerine yakın. Ölçüt: son slingshot'tan sonra tepede kavanoz dash menzilinde, dash bittiğinde son node kanca menzilinde (`detectionRadius` 10). Editor açılınca Play Mode'da ölçülüp `eval` ile yerleştirilir. His kararı geliştiricinin.

## Builder'a bırakılanlar

- Dash kesişimi ile kinematik çözücünün aynı fizik adımındaki sırası (`DefaultExecutionOrder` ya da kavanozun oyuncu adımından önce taraması).
- Kırık parçaların, zincirin ve perinin yer tutucu görseli.
- Uçuş kavisinin şekli.

## Açık

- Perinin ve camın sanat yönü (`#art`, halftone/Bauhaus çizgisi, level arka planında okunurluk).
