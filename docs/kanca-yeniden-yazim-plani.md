# Kancanın yeniden yazımı: çekirdekle aynı dili konuşan swing ve sapan

*2026-12-10. Celeste hareket yeniden yazımından sonra (CM1–CM20, [`hareket-yeniden-yazim-plani.md`](hareket-yeniden-yazim-plani.md)). Görevler: `TASKS.md` → KY0–KY16. Geliştirici sorusu: "Şu anki sınırlamaları ve zorunlu kuralları umursamasan swing ve slingshot'u nasıl yapardın?"*

İlişkili: [`kanca-ayar-plani.md`](kanca-ayar-plani.md) (KA, aynı gün). KA, eski kanca fiziğini yeni havaya **ayarla uydurur** (kanca uçuşu, hız artışı); bu plan kancayı **çekirdeğin kurallarıyla yeniden kurar**. İkisi birlikte yürümez: KY1'deki karar hangisinin devam edeceğini seçer. KY yolu seçilirse KA3–KA8 iptal olur, KA2'nin kanca uçuşu (G-K1) KY4'te kaldırılır.

## Neden

Çekirdek artık Celeste: tek yerçekimi (128.6), sabit yükseklikli zıplama (tepeye 0.33 sn), dijital koşu, zıplamayla kesilen dash teknikleri, ölçülebilir mesafeler. Kanca ise eski oyunun fiziğinde kaldı:

| | Çekirdek | Kanca bugün |
|---|---|---|
| Yerçekimi | 128.6 | tek kanca 32, çift kanca 25 |
| Ritim | tepeye 0.33 sn | 5 birimlik ipte bir salınım ~2.5 sn |
| Beceri | zamanlama (buffer, iptal, teknik) | stick'le pompalayarak hız biriktirmek |
| Çıkış tuşu | zıplama (yer, duvar, dash teknikleri) | tetiği bırakmak; zıplama kancada bir şey yapmaz |
| Mesafe | sabit, ölçülebilir (dash 5, zıplama 3.8) | sapanın yönü girişteki konuma bağlı, mesafesi tahmin edilemez |
| Yumuşaklık | yok | çift kancada yaylı, gevşek ip |

KA'nın kanca uçuşu bu farkı kapatmak için konmuş bir istisna. Fark kalkarsa istisnaya gerek kalmaz.

## Tasarım

### 1. Swing: dünyanın yerçekimi

- Sarkaç `CoreGravity` ile sallanır (`SingleSwingGravity` alanı kalkar). 5 birimlik ipte salınım ~1.24 sn.
- Sallanmada ve havada aynı yerçekimi olduğu için **bırakış tutarlıdır**: tepeye vardığın yükseklik, sallanırken çıkabileceğin yükseklikle aynı (h = v²/2g). Bugün sarkaç hafif, hava ağır olduğu için bırakış her zaman yayın vaat ettiğinden alçak.
- Hız sınırı istenen yüksekliğe göre seçilir: `MaxSwingSpeed` ≈ 34 → bırakış tepesi ~4.5 birim (bugün dik bırakış 3.8). Sınır yalnızca pompalamayı keser; yüksekten düşerek girilen hız korunur (fizik).
- Pompalama küçük bir düzeltme: ivmesi yerçekimiyle orantılı kalır (başlangıç `SwingForceMultiplier` 28 × 4 = 112), ama hız asıl girişten gelir.
- **Enerji korunmalı (KY0 bulgusu):** sarkaç bugün her adımda hızı ipe teğet izdüşürüyor; adım başına dönülen açı büyüdükçe (kısa ip, yüksek hız) hız kaybı artıyor: 1.5 birimlik ipte 40 hızda adım başına ~%9 (eski 32 yerçekimi ve 20 hızda ~%2.4). `SwingMath` açısal hız ya da alt adımlarla enerjiyi korumalı; EditMode testi: sürtünmesiz tam turda hız kaybı < %1.
- **Giriş hızı korunur**: kancaya girerken hızın teğet kısmı salınımın hızıdır (bugün de böyle; dash'le kancaya girmek hızlı salınım verir). Radyal kısım ip tarafından atılır.

### 2. Swing: çıkış zıplamayla

- Sallanırken **zıplamaya basmak** kancayı bırakır: hız = teğet hız, yukarı bileşen `max(yukarı, 0) + JumpSpeed`, zıplama tutması ve kısa zıplama normal zıplamadaki gibi, `JumpHBoost` stick yönüne. Zıplama buffer'ı burada da çalışır.
- **Tetiği bırakmak** düz bırakıştır: teğet hız, tutma yok.
- Havada normal hava kuralı (H2, K2–K3). Momentum ileri basılı tutarak korunur (Celeste gibi); **kanca uçuşu (G-K1) kalkar**.
- Böylece zıplama tuşu yerde, duvarda, dash'te ve kancada aynı işi yapar: "çık ve yüksel".

### 3. Yerden kanca: sıçrama (hop) kalkar

- Öneri: yerdeyken tutunmak ipi bağlar, oyuncu yerde kalır (ip gevşek). Yerden ayrıldığı an (zıplama, kenardan düşme) salınım başlar. Koşarak kenardan çıkan oyuncu koşu hızıyla salınıma girer.
- Yalnızca sağ tetik kuralı (GDD §5.1) aynı kalır.
- **Açık soru (KY5'te karar):** ip yerdeyken gevşek mi, yoksa oyuncu node'dan ip boyundan uzaklaşınca yerden mi çekilir? İkincisi "koşup kancayla fırlamak" verir ama yerde koşuyu kısıtlar.

### 4. Sapan: büyük dash

- İki kol aynı node'a takılınca gerilme başlar (`SlingshotAnticipationDuration`, ~0.1 sn). Bu sürede stick'le **8 yönden biri** seçilir (`DashDirection.Snap8`, D5 ile aynı); yön gerilme bitince okunur (D6 gibi). Stick boşsa yön bugünkü gibi girişteki konumdan node'a doğru.
- Fırlatış dash gibidir: yerçekimsiz, sabit hız ve sabit süre, yani **her seferinde aynı mesafe**. Başlangıç: hız 45, süre 0.25 sn (11.25 birim); biterken `SlingEndSpeed` (başlangıç 30, yukarı bileşen dash'teki gibi × `EndDashUpMult`) ile normal havaya geçer. Sayılar KY7'de simülasyonla, geliştiricinin istediği menzile göre seçilir.
- **Sapan tekniği:** fırlatış bitmeden zıplamaya basmak, super/hyper gibi zıplamayla keser: yatay hız korunur, yukarı `JumpSpeed`, tutmalı. Yön kuralları dash tekniklerinden (`DashState.IsSuperDirection` vb.) yeniden kullanılır.
- Hit-stop, kamera, titreşim ve "hak" kuralları (L1–L3) aynı kalır.
- Mesafe sabit olunca ulaşım yolları aracına (`ReachPathCapture`) sapan yolları eklenebilir.

### 5. Çift kanca → zincir

- Yaylı çift kanca (`DualSwingingState`) kalkar.
- Sallanırken **öbür tetik + öbür stick** başka bir node'u yakalar: eski kol bırakılır, dünya hızı korunur, yeni ip boyu o anki mesafedir. Node'dan node'a zincir.
- İki kol **aynı node'a** = sapan (hak varsa; yoksa hiçbir şey olmaz, L4 değişir).
- İki kol oyunun kimliği olarak kalır: kol sırayla atılır, sapan iki kolu ister.

### 6. Etkilenen her şey

| Alan | Etki |
|---|---|
| `SwingingState` | yerçekimi, zıplamayla bırakış, hop kalkar, zincir girişi |
| `SlingshotState` | yeniden yazılır (nişan, dash gibi fırlatış, teknik) |
| `DualSwingingState` | silinir; `AirEntry.DualRelease`, `PlayerController.ArmRopeLength` ve gevşek kol çizimi (`ArmVisual`) gider |
| `AirEntry` / `NormalState` | `GrappleFlight` ve `RunMath.GrappleFlightStep` gider (KA2 geri alınır); yeni `SwingJump` profili |
| Spiral | motor ivmeleri yerçekiminden büyük olmalı (`SpiralDriveMath.GuaranteesLoop`): 60 / 45 → ~180 / 150; `targetSpeed` yeniden; SP kuralları yeniden test |
| Hareketli node, çiçek | atalet ve bırakış aynı mantıkla; çiçeğin çift kanca durumu kalkar (`ReleaseByNode`) |
| Swing tutorial (oda 5) | zaman yavaşlatma ve tepe tespiti yeni ritme |
| Kavanoz tutorial'ı (oda 6) | sapan akışı yeni sapanla |
| Hayalet, kendine karşı yarış, animasyon | çift kanca durum kodu kalkar, sapan durumu değişir; `RaceProtocol.Version` 10 |
| Kurallar | Swing S1–S4, Slingshot L1–L5, Hareketli node, Spiral maddeleri v3 |
| Odalar | kancalı odaların node aralıkları ve sapan geçişleri |

## Riskler

- **His:** bugünkü yavaş, süzülen sallanma bilinçli bir tercih olabilir. KY0/KY1 bunu ucuza ölçer: yalnızca yerçekimi ve hız değerleri değişir, kod değişmez. Hızlı sallanma beğenilmezse plan durur, KA yolu devam eder.
- **Kapsam:** CM kadar büyük (yaklaşık 16 task). Odalar ayrıca elden geçer.
- **Kanca oyunun kalbi** (GDD §2): yeniden yazım kancayı zayıflatmamalı, çekirdekle birleştirip derinleştirmeli. Ölçü: KY16'da oyuncunun kurabildiği yeni zincirler (kanca → zıplama → dash tekniği; zincir → sapan; sapan tekniği → duvar).

## Görevler

| Id | İş | Tür | Bağlı |
|---|---|---|---|
| KY0 | Ön deneme değerleri: `SingleSwingGravity` 32 → 128.6, `MaxSwingSpeed` 32 → 34, `SwingForceMultiplier` 28 → 112, spiral ivmeleri 60 / 45 → 180 / 150 (sanity testi); swing ve spiral PlayMode testleri; `feel-notlari.md` | #code | — |
| KY1 | Gamepad: hızlı sallanma beğenildi mi? Karar: KY yolu mu, KA yolu mu; yerden kanca açık sorusu için ilk izlenim | #test | KY0 |
| KY2 | Kural listesi v3 taslağı (S, L, M, SP maddeleri; zıplamayla bırakış, sapan nişanı ve tekniği, zincir), onaya | #code | KY1 |
| KY3 | Swing çekirdeği: `CoreGravity` tek kaynak, saf `SwingMath` (sarkaç adımı, giriş hızı, EditMode testli) | #code | KY2 |
| KY4 | Zıplamayla bırakış (`AirEntry.SwingJump`, buffer), tetikle düz bırakış; `GrappleFlight` / `GrappleFlightStep` / `GrappleFlightReduce` kaldırılır | #code | KY3 |
| KY5 | Yerden kanca: hop kalkar, açık sorunun kararı | #code | KY3 |
| KY6 | KY3–KY5 gamepad testi | #test | KY5 |
| KY7 | Sapan = büyük dash: nişan (`Snap8`), sabit hız/süre, çıkış hızı; saf `SlingMath` (EditMode); menzil simülasyonu | #code | KY2 |
| KY8 | Sapan tekniği (zıplamayla kesme), hak kuralları, kavanoz tutorial'ı testleri | #code | KY7 |
| KY9 | KY7–KY8 gamepad testi | #test | KY8 |
| KY10 | Zincir: `DualSwingingState` silinir, ikinci tetik node değiştirir; çiçek ve hareketli node uyarlaması | #code | KY4 |
| KY11 | Hayalet, kendine karşı yarış, animasyon, kol görseli (gevşek ip kalkar), `RaceProtocol.Version` 10 | #code | KY10 |
| KY12 | Zincir gamepad testi | #test | KY10 |
| KY13 | Spiral motoru ve swing tutorial'ı (oda 5) yeni ritme | #code | KY4 |
| KY14 | Kanca PlayMode testleri v3 (Swing, Slingshot, MovingNode, Flower, Spiral) | #code | KY2, KY13 |
| KY15 | Belgeler (`grapple.md`, `movement-core.md`, GDD §5), ölü alanlar (`SwingCollisionRadius`, `SwingInitialBoost`, `SwingGravity`, çift kanca alanları), tam PlayMode | #code | KY14 |
| KY16 | Kancalı odaları oynayıp node aralığı ve sapan geçişi listesi; yeni zincir sayımı | #test | KY15 |
