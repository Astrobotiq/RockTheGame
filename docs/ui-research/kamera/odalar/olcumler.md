# KM6 / KM7 / KM8 ölçümleri (2026-12-27)

Hiçbir oda, sahne ya da prefab değişmedi. Sahne: OyunSirasi.

## Nasıl ölçüldü

- Kamera yeri `DecisionPointMath.Frame` ile (oyundaki `CameraRig`, oturmuş hâl). Hızın öne bakışı ve sapan varışı **yok**.
- Görüntüler Edit Mode'da, `Main Camera`'nın geçici `HideAndDontSave` kopyasıyla (arka plan ve CRT dahil). Kenarlar CRT eğriliği yüzünden biraz kırpık. Play'de çalışan efektler (spiral çizgisi vb.) görünmez. Beyaz kare oyuncu, çizgi ip (8 birim).
- Koordinatlar `(x, y)`: odanın sol alt köşesinden, birim. Node adları (`n0`…) `harita-odaNN.png` dosyalarında.
- "Karar noktası" seçimi **tahmindir** (oynanış verisi yok): giriş checkpoint'i ve rotanın ortasındaki bir node / platform.

## KM8: yakınlık farkları

Dosyalar `km8-odaNN-A|B-….png`: solda bugün, sağda öneri.

| Oda | Bugün → öneri | Görüş (öneri) | Oda boyu | Sığıyor mu | Değer nerede |
|---|---|---|---|---|---|
| 44 (`RoomNew-16`) | 22 → 16 | 56,9 × 32 | 93,2 × 52,6 | evet | **sahne override** |
| 43 (`RoomNew-15`) | 10 → 12 | 42,7 × 24 | 105,1 × 32,8 | evet | **sahne override** |
| 33 (`RoomNew-28`) | 14 → 11 | 39,1 × 22 | 91,1 × 29,9 | evet | prefab |
| 47 (`RoomNew-19`) | 16 → 13 | 46,2 × 26 | 108 × 40,7 | evet | prefab |
| 38 (`RoomNew-10`) | 14,08 → 12 | 42,7 × 24 | 48,8 × **11** | **hayır, boyda aşıyor** (bugün en ve boyda) | **sahne override** |

43'teki öneri yakınlaştırma değil **uzaklaştırma** (10 → 12).

### Önerilen boyda ekrandan çıkanlar (yalnız kendi odasının içi)

| Oda, nokta | Node | Checkpoint | İniş yeri (yüzey ortası, kaybolan genişlik) | Diken |
|---|---|---|---|---|
| 44 A: giriş `(82, 9)` | `(27,12)`, `(56,40)` | yok | `(31,32)` 18 br, `(73,32)` 3, `(82,32)` 14; `(42,23)` 18 br kırpılıyor | `(31,21)`, `(22,21)` tamamen; `(38,4)`, `(52,30)` kısmen |
| 44 B: node `(52,12)` | `(82,19)`, `(56,40)` | `(82,9)` | `(9,6)` 3, `(31,32)` 18, `(73,32)` 3, `(82,32)` 14; kırpılan `(84,7)` 11, `(42,23)` 6 | `(85,30)`, `(91,30)`; kısmen `(38,4)`, `(52,30)`, `(22,21)` |
| 43 A ve B | yok | yok | yok | yok (görüş büyüyor) |
| 33 A: giriş `(8,2)` | yok | yok | yok | asit `(51,2)` kısmen |
| 33 B: node `(50,21)` | `(71,21)` | yok | yok | asit `(51,2)` kısmen |
| 47 A: giriş `(6,6)` | `(46,24)` (tek node) | yok | yok | `(58,13)` kısmen |
| 47 B: node `(46,24)` | yok | yok | yok | `(58,13)` kısmen |
| 38 A ve B | yok | yok | sol uçtaki küçük parçalar `(1–5, 3)` | yok |

- 44'te en sert kayıp: girişten bakınca iki node ekrandan çıkıyor.
- 33 B: sıradaki node `(71,21)` 11 boyunda görünmüyor.
- 47 A: girişten odanın tek node'u görünmüyor.
- 38: oda 11 birim yüksek; her iki boyda da komşu odalar görünüyor, 12'de daha az.

## KM7: bölgeler

`km7-odaNN-bolge.png`: siyah oda, sarı tetik, cam göbeği kadraj, noktalar tetikteki bağlantılı boşluk (kırmızı: kadraj dışı), pembe yıldız.

| Oda | Tetik (dünya x; y) | Oda (x; y) | Kadraj, boy | Bölgenin yeri | Üst öğe | İçinde |
|---|---|---|---|---|---|---|
| 3 | 134–166; 16–34 | 113–185,3; −16,8–15,8 | FrameArea, 9 | odanın **üstünde**, kesişim yok | oda kökü | yıldız (150, 18) |
| 13 | 931,4–964,6; 169,6–188,4 | 899,9–981,1; 140,2–169,8 | FrameArea, 9 | odanın üstünde (0,2 birim kesişim) | oda kökü | yıldız (948, 174), sütun tepesi |
| 33 | 2009,8–2054,8; 407,4–432,4 | 2051–2142,1; 390–419,9 | FrameArea, 12,25 (pay 1) | odanın **sol üstünde dışarıda** (%4 kesişim) | `DynamicContent` | yıldız (2030, 424), node (2023, 418) |
| 65 | 2688,4–2701,6; 813,7–849,4 | 2590,5–2780,5; 766,2–813,8 | FrameArea, 18 | odanın **üstünde** | `DynamicContent` | yıldız (2695, 846), node (2695, 824) |
| 48 | 2474–2503,8; 603,4–623,9 | 2477,2–2505,2; 557,2–625 | FrameArea, 9 | odanın içinde, üst bölüm (%89) | `DynamicContent` | node n2 |

### Planın varsayımı büyük olasılıkla yanlış (oda 3, 13, 33, 65)

Plan "bölge oda içinde boş alana değmiyor, devreye girmiyor" diyor. Kodda:

- Oyuncu odanın dışına çıkıp **başka bir odaya girmiyorsa** güncel oda değişmez (`RoomGraph.PickTarget` −1 döner).
- Bölge yalnız oyuncunun konumuna bakar (`CameraOverrideZone.UpdateActive`), oda sınırına bakmaz.
- Dört bölgenin her birinde **oda dışında bir yıldız** var; yıldız odayla bağlantılı boşlukta ve kadrajın içinde.

Yani bunlar oda dışındaki yıldız alanlarını çerçeveleyen bölgeler gibi duruyor: **silinmesi ya da içeri taşınması bu çerçeveyi bozar.** Play Mode'da doğrulanmadı; boşluk bağlantısı zıplama fiziğine bakmaz. Öneriden önce birine (ör. oda 65) Play'de bakılmalı.

Ayrıca hepsinde `cameraSize` 13 yazılı ama `overrideZoom` kapalı: boy çerçeveden hesaplanıyor (9 / 12,25 / 18).

### Oda 48

Tetiğin bağlantılı boş hücresi 516, kadraj dışında kalan **49** (plan: 517 / 52). Kalanlar kadrajın üstündeki ~2 birimlik şerit (kadraj üstü y 621,7; oda tavanı 625) ve altındaki ince şerit (603,4–603,7).

### Oda 79

`useRoomCameraOverride` kapalı; `overrideZoom` açık, `cameraSize` 13 (prefab değeri, sahne override'ı yok). Bugün boy 12 (varsayılan). 13 açık olsaydı görüş 42,7 × 24 → 46,2 × 26:

| Nokta | 13'te yeni görünen |
|---|---|
| A: giriş | node n1 `(43,46)` |
| B: node `(90,46)` | yeni node yok |

Dosyalar: `km7-oda79-A-giris-checkpoint.png`, `km7-oda79-B-orta-node.png`.

## KM6: sıradaki hedef ekranda değil

### Önce: çekim bölgesi node tutarken çalışmıyor

`CameraRig` node tutarken `PullWeight`'i 0 sayıyor (`CameraRig.cs:153`). Yani `PlayerAndTransform` + 0,45, oyuncu **asılıyken hiçbir şeyi değiştirmez**; yalnız node tutmadığı anlarda (yerde, havada) kaydırır. Ya plan ya bu kural değişmeli.

Ayrıca kayma güvenli alanla sınırlı (oyuncu yarım ekranın 0,68'inde kalır): 0,45, 0,7 ve 1,0 **aynı sonucu** verdi.

### Ekran dışı hedefler

| Oda (boy) | Rota | Nokta → hedef | Uzaklık | Kadraj dışı | 0,45 ile (node tutmadan) |
|---|---|---|---|---|---|
| 48 (7,5) | kesin (dikey) | n0 → n1 | 23 | dikey 12,8 | ölçülmedi |
| 48 | kesin | **n1 → n2** | 35,1 | **dikey 24,9** | 27,6 → 22,5, yetmiyor |
| 34 (7,58) | kesin (dikey) | n0 → n1 | 31,2 | dikey 20,5 | ölçülmedi |
| 34 | kesin | **n1 → n2** | 36,8 | **dikey 26,5** | 29,2 → 24,1, yetmiyor |
| 79 (12) | kesin | n1 → n2 | 23,1 | yatay 1,7 | |
| 79 | kesin | n2 → n3 | 28 | yatay 2,7 | |
| 79 | kesin | **n3 → n4** | 25,5 | **yatay 4,2** | 4,2 → 0, görünüyor |
| 79 | kesin | n4 → n5 | 26,2 | yatay 3,7 | |
| 79 | kesin | n5 → n6 | 26,2 | 0,2 / 0,3 | |
| 41 (12) | kesin | n2 → n3 | 26,1 | yatay 0,7 | |
| 41 | kesin | **n4 → n5** | 26,6 | **yatay 1,2** | 1,2 → 0, görünüyor |
| 41 | kesin | n6 → n7 | 25,6 | yatay 0,2 | |
| 65 (14) | kesin | bütün adımlar | 20–26 | **hiçbiri** | gerek yok |
| 9 (12) | **belirsiz** | giriş → n0 | 22,2 | dikey 2,1 | |
| 9 | belirsiz | n0 → n1 | 28,7 | 2,2 / 1,8 | |
| 9 | belirsiz | n1 → n3 | 30,1 | yatay 8,7 | |
| 9 | belirsiz | n2 → n4 | 24,8 | yatay 2,2 | |
| 9 | belirsiz | giriş → n2 | 56,4 | yatay 18,8 | 18,8 → 18,8 (bu büyük olasılıkla tek adım değil) |

- Oda 9'da rota testere duvarları yüzünden haritadan okunamıyor; yukarıdaki sıralar varsayım.
- 48 ve 34'te dikey aralar ≥ 20 birim: planın dediği gibi çekim yetmiyor, `FrameArea` ya da daha büyük boy gerekir.
- 65 için bu ölçüme göre bölge gerekmiyor.
- Yatay taşmalar 0,2–4,2 birim; hareket hâlinde öne bakış bunun bir kısmını (ya da hepsini) kapatabilir, ölçülmedi.

Dosyalar `km6-odaNN-<nokta>-<hedef>.png` (48, 34, 79, 9, 41; 65'te ekran dışı hedef olmadığı için çekim yok), üç kare: bugün node tutarken / bugün aynı yerde tutmadan / 0,45 tutmadan.

## Ara boy önerileri (ikinci tur)

Dosyalar `oneri-odaNN.png` (solda bugün, sağda öneri). Ölçüm yöntemi yukarıdakiyle aynı.

| Oda, nokta | Boy | Ekrandan çıkan node | İniş yeri | Diken | Görünür kalması istenen |
|---|---|---|---|---|---|
| 44, giriş | 22 → 18 | `(27,12)`, `(56,40)` | tamamen kaybolan yok; `(42,23)` 11 br, `(31,32)` 7 br kırpılıyor | `(22,21)` tamamen; `(38,4)`, `(31,21)` kısmen | (istenmedi) |
| 33, node `(50,21)` | 14 → 12,5 | yok | yok | asit `(51,2)` kısmen | `(71,21)` **görünüyor** (en küçük yeterli boy 11,6) |
| 47, giriş | 16 → 14 | yok | yok | `(58,13)` kısmen | `(46,24)` **görünüyor** (en küçük yeterli boy 13,1) |

- Oda 44'te girişten `(27,12)` node'u için en az **18,8**, `(56,40)` için en az **20,2** boy gerekir; 18 ikisini de dışarıda bırakıyor.

| Oda 48 çerçevesi | Boy | Merkez (dünya) | Görüş (x; y) | Kadraj dışı hücre |
|---|---|---|---|---|
| bugün | 9 | (2488,63, 612,72) | 2472,6–2504,6; 603,7–621,7 | 49 / 516 |
| öneri | 10,5 | (2488,63, 613,65) | 2470,0–2507,3; 603,1–624,1 | **0 / 516** |

Öneride ekrandan çıkan node, iniş yeri ya da diken yok (yeni görüş eskisini tamamen kapsıyor). Oda 28 birim eninde, görüş 37,3: iki yanda oda dışı biraz daha fazla görünür. Tetiğin kendisi için gereken en küçük boy 10,23.

## Play Mode kontrolü: oda 65 ve 3 bölgeleri

Yeni kamera (`useRig`) açıkken. Oyuncu bölgenin içine, odanın **dışına** ışınlanıp 4 sn orada tutuldu (oraya zıplayıp ulaşılabildiği denenmedi), sonra odaya geri kondu.

| Oda | Oyuncu | `CurrentRoom` | Bölge | Kamera merkezi, boy | Yıldız (ekran oranı x, y) | Geri dönünce |
|---|---|---|---|---|---|---|
| 65 | (2690, 820) | 65, değişmedi | **etkin** | (2694,44, 830,94), 18 | (0,51, 0,92): ekranda, üst kenara yakın | bölge bırakıldı, boy 14 |
| 3 | (142, 21) | 3, değişmedi | **etkin** | (150, 23), 9 | (0,50, 0,22): ekranda | bölge bırakıldı, boy 12 |

**Sonuç:** iki bölge de çalışıyor ve yıldızı çerçeveliyor. Planın "devreye girmiyor" maddesi bu iki oda için yanlış; 13 ve 33 aynı yapıda ama Play'de denenmedi. Görüntüler: `bolge-oda65.png`, `bolge-oda03.png` (oyuncu ışınlandığı yerde).

# KM13: kör düşüşler, yeni kamerayla (2026-12-27)

Hiçbir oda, sahne ya da prefab değişmedi. Sahne: OyunSirasi, adlar sahneden doğrulandı.

## Nasıl ölçüldü

- Play Mode, 60 kare/sn, sakin kamera kapalı, sarsıntı dinleyicisi kapalı, yapay girdi. Oyuncu düşüş başlangıcına kondu; kamera oturduktan sonra kenardan yürüyüp bırakıldı (ya da havada serbest bırakıldı).
- **Uyarı süresi:** çarpılan yüzeyin kadraja (son kez) girdiği andan çarpmaya kadar. Ölçüt ≥ 0,4 sn. Kadraj düz ortho dikdörtgeni sayıldı: CRT eğriliği kenarları biraz kırptığı için gerçek süre 1–2 kare daha kısa olabilir.
- **Gereken boy:** ölçülen kamera yolundan hesap (kayıtlı merkez + oda sınırı kenetlemesi). Denenmedi, yaklaşık.
- Koordinatlar `(x, y)`: odanın sol alt köşesinden.

## Sonuç

| Oda (`roomId`) | Düşüş (rotada mı) | Yol | Çarpılan | Düşüş | Uyarı | Boy (bugün → gereken) | Durum |
|---|---|---|---|---|---|---|---|
| `RoomNew-80-Direk Variant` (59) | kırmızı sütunda **yukarı** (rota; tepede sola çıkılmazsa) | 24,4 | tavan dikeni `(14, 63)` | 1,15 sn | **0,37** | 12 → ~13 | **geçmedi** |
| `RoomNew-69-Yukari-Bedava Variant` (77) | tepeden sol ve sağ bacaya (rota: anahtarlar) | 28,3 | asit `y 2` | 1,32 sn | **0,37** (iki baca aynı) | 12 → ~12,5 | **geçmedi** |
| `RoomNew-88-Zar Variant` (85), üst | girişten kuyuya, stick aşağı (rota) | 31,9 | dikenli raf `y 55` | 1,22 sn | **0,30** | 12 → ~14,6 | **geçmedi** |
| `RoomNew-88-Zar Variant` (85), alt | son katmandan zemine (rota) | 28,5 | zemin `y 6` (ölüm yok) | 1,15 sn | **0,28** | 12 → ~15,5 | **geçmedi** (iniş yeri) |
| `RoomNew-82-Son-Nefes Variant` (61), sütun | ters sütunda yukarı (rota, y 44'te sola çıkılır) | 25,6 | tavan dikeni `y 50` | 1,18 sn | 0,42 | 12 | düzeldi (**payı 1 kare**) |
| `RoomNew-53-Dalis Variant` (24) | girişten aşağı (rota; node `(20, 16)` başta ekranda) | 27,9 | asit | 1,30 sn | 0,55 | 18 | düzeldi |
| `RoomNew-59-Arkana-Bak Variant` (66) | sağ bloktan sola (rota, node `(37, 15)`) | 12,3 | asit | 0,62 sn | 0,62 (baştan ekranda) | 14,5 | düzeldi |
| `RoomNew-74-Yukari-Dusmek Variant` (52) | kapaktan pede, iki kat (rota) | 5 | ped kenarı | 0,32 sn | 0,32 (atlamadan önce ekranda) | 12 | düzeldi |
| `RoomNew-82-Son-Nefes Variant` (61), ilk kuyu | dalış (rota) | — | dipte diken `y 4–5` | — | — | 12 | **ölçülemedi** |

**61 ilk kuyu:** kuyuda yerçekimi ters olduğu için kenardan yürüyünce ya da zıplama yüksekliğinden stick aşağı + dash ile (9 deneme) oyuncu en çok `y 10,6`'ya indi, hiçbir tehlikeye çarpmadı ve geri itildi. Dipteki diken başlangıç kadrajında görünmüyor (kadraj altı `y 8,9`), derine indikçe görünüyor (denemelerde `y 2`'ye kadar). Rotadaki tam dalış (`y 6,6`, duvarın altı) yapay girdiyle tekrarlanamadı: gamepad ile bakılmalı.

## Tasarım sürpriz istiyor mu

Geçmeyen üç odanın planında bilerek sürpriz isteyen bir şey yok.

- **59 Direk:** plan "dışarı çıkmadan önce iki yüzü de okumak" ve "kamera pencerede iki yüzü ve yukarıyı gösterecek kadar yukarı bakmalı" diyor.
- **77 Yukarı Bedava:** "Hangi boşluktan atlıyorsun ve düşerken nerede duracaksın?" Bilinçli karar isteniyor. Anahtarlar atlamadan önce ekranda, asit değil.
- **85 Zar:** "Kamera düşeni aşağıdan önde göstermeli."

## Geçmeyenler

Kareler: `km13-<oda>-1.png` (kenardan ayrılırken), `-2.png` (yüzey ilk göründüğünde), `-harita.png` (kırmızı: düşüş yolu; turuncu: yüzeyin göründüğü yer; mavi: çarpmadan 0,4 sn önceki yer). 77'de kareler sol bacanın, 85'te üst düşüşün.

| Oda | Kamera açmadan işaretlenebilir mi |
|---|---|
| 59 | Sütun `x 8–18, y 37–63` boş; `(13, 50)` civarına bir şey konabilir. Odada zaten bir yıldız var (`(23, 44)`), ikinci yıldız önerilmez. Yıldız yolu gösterir, tavan dikeninin yerini göstermez. |
| 77 | Bacalarda anahtarlar `(9, 22)`, `(34, 22)` zaten yolu gösteriyor; asidi göstermiyor. Küçük fark (0,03 sn) için boy 12,5 en sade çözüm. |
| 85 | Kuyu `x 9–31` geniş ve boş; yıldız `(30, 74)` yolun dışında. Üst düşüşte dikenli rafın üstüne (`y 63` civarı) işaret konabilir; fark 0,1 sn olduğu için boy ya da çerçeve daha kesin. |

Öneri (uygulanmadı): 59 → 13, 77 → 13, 85 → 15,5 (oda `Room` override). Komşuyla 1,5 kat sınırının (KM14) içinde.

# 15→16 geçişi

**Oyunda hata değil, ölçüm testinin ışınlamasından.** `RoomNew-32 Variant` (15, `x ≤ 1115,3`) ile `RoomNew-46-Esik Variant` (16, `x ≥ 1111`) sınırları 4,3 birim üst üste biniyor. Test, oyuncuyu 16'nın `(1114, 197,5)` checkpoint'ine koydu; bu nokta 15'in de içinde olduğu için `RoomGraph.PickTarget` geçiş başlatmıyor (tasarlanmış davranış).

Play Mode'da doğal girişle: 15'ten sağa yürüyünce `x 1115,5`'te 15→16; geri dönüşte zıplayarak 16→15; 16'da ölünce o anki odanın checkpoint'i çalışıyor, `FindRoomAt` iki checkpoint için de 16 veriyor. Yürüyerek geri dönüş `x 1111`'deki basamağa takılıyor, zıplamak gerekiyor.

**KM1'den önce:** `LevelChange/` altında commit edilmemiş değişiklik yok, KM1 yalnız geçiş süresini değiştirdi; karar kuralı aynıydı.

# KM13 devamı: `RoomNew-88-Zar Variant` (85) daha büyük boyda (2026-12-27)

Boy yalnız Play Mode'da, çalışma anında oda `Room` override'ı olarak verildi. Prefab ve sahne değişmedi. Yöntem KM13 ile aynı.

| Boy | Üst düşüş (raf, ölüm) | Alt düşüş (zemin, ölüm yok) |
|---|---|---|
| 12 (bugün) | 0,28–0,30 | 0,28 |
| 14,6 | 0,38 | 0,35 |
| 15 | 0,40 | 0,35 |
| 15,5 | **0,43** | **0,37** (tutmuyor) |
| 16 | 0,45 | 0,38 |
| 16,25 | 0,48 | **0,42** |
| 16,5 | 0,48 | 0,42 |
| 17 | 0,50 | 0,43 |

- Ölçülen en küçük boy: yalnız üst düşüş için **15**, iki düşüş için **16,25**. KM13'teki "~15,5 ikisine yeter" hesabı alt düşüşte yanlıştı.
- Öneri yuvarlak değer **16,5** (uyarı süresi 16,25 ile aynı). Uygulanmadı. 12'ye oranı 1,38.

**Oda dışı (16,5 boyda):** görüş yaklaşık 58,7 × 33, oda eni 44; iki yanda yaklaşık 7,3'er birim dışarısı görünüyor (15,5'te 5,6).

- **Sol:** `y 55–97` arasında komşu oda 84'ün karoları (duvar parçaları), altında yalnız seviye arka planı.
- **Sağ:** `y 0–37` arasında komşu oda 86'nın karoları, üstünde yalnız arka plan.
- Arka plan oda içiyle aynı göründüğü için boş şeritler açık alan gibi okunabiliyor; kalın oda duvarları (8 ve 12 birim) oynanan kuyudan ayırıyor.

Kareler (solda 12, sağda 16,5): `oneri-RoomNew-88-Zar-giris.png` (girişte dururken), `oneri-RoomNew-88-Zar-dusus.png` (üst düşüşte rafın 16,5'te ilk göründüğü an; 12'de aynı anda raf yok).
