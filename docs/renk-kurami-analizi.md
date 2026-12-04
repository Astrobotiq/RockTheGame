# Renk kuramı analizi: Rock The Game

*Tarih: 2026-12-02. Yalnızca okuma ve ölçüm yapıldı; hiçbir oyun dosyası, materyal, sahne ya da prefab değiştirilmedi.*
*Yöntem: Play Mode'da oyun kamerasından (`ortho = 12`, CRT filtresi dahil, `--source screen`) 14 çekim alındı. Pikseller kodla örneklendi (9×9 medyan, tarama çizgilerini bastırmak için), OKLCH/OKLab'a çevrildi. Asset renkleri doğrudan materyallerden, `UiTheme.asset`'ten ve sprite'lardan okundu. Renk körlüğü Machado 2009 (şiddet 1.0, doğrusal RGB) ile, gri tonlama OKLab L ile simüle edildi.*

Her bulgu **[ölçüldü]** (sayıyla) ya da **[çıkarım]** (ölçümden yorumlanan ya da gözle görülen, doğrulanmamış) diye işaretli. Sayılar CRT'den *sonra* ekranda olan değerlerdir, aksi yazılmadıkça.

Kısaltmalar: **L** = OKLCH açıklık (0-100%), **C** = kroma, **h** = ton açısı, **ΔE** = OKLab Öklid farkı (≈0.02 fark edilmez, ≈0.05 yan yana zor, >0.10 net ayrılır), **ΔL** = açıklık farkı.

---

## Kısa özet: en önemli 5 bulgu

1. **Oyuncu, zeminle aynı renkte.** [ölçüldü] Oyuncunun turuncu gövdesi `#ff6d31` (L71 C.19 h41) toprak/duvar turuncusu `#dd8f50` ile ΔE 0.083, **ΔL 0.01**. Gri tonlamada ve deutan simülasyonunda oyuncu duvarlarla aynı griye/zeytine düşüyor (`cvd_11_oyuncu.png`). Oyuncu yalnız açık zeminde (ΔL 0.25) okunuyor; dikey duvar ve kolonların önünde kayboluyor.
2. **Oyuncunun renkleri sahnedeki her şeyle paylaşılıyor.** [ölçüldü] Gövde ↔ ananas ΔE **0.012** (fark edilmez), ↔ spiral node turuncusu 0.036, ↔ gökkuşağı node'un kırmızı halkası 0.054. Pembe baş ↔ bounce pad magentası 0.092 (ΔL 0.01), ↔ zemin kreması 0.107. Taç sarısı ↔ node merkez sarısı **0.019**. Oyuncuya ayrılmış bir renk yok.
3. **Dikenler arka planla aynı açıklıkta.** [ölçüldü] Dikenlerin dolgusu ekranda L 99-100 (neredeyse beyaz), arka plan L 94-100. Dikeni yalnız 1 piksellik mürekkep kontur (L 11-13) ayırıyor; arka plan da konturlu üçgenlerle dolu. [çıkarım] Tehlike, süs desenle aynı görsel dili konuşuyor.
4. **Asit, deutan gözde toprakla aynı.** [ölçüldü] Asit yüzeyi `#20d123` (L75 C.24 h143) ↔ turuncu toprak: normalde ΔE 0.264, **deutanopide 0.035**, protanopide 0.138. ΔL yalnız 0.03, yani asidi yalnız ton taşıyor. Ayrıca asit ↔ spiral turuncusu deutanda 0.056.
5. **Sıcak bölge aşırı kalabalık, tehlike rengi yok.** [ölçüldü] h 20-110 arasında oyuncu, zemin, kreması, spiral, gökkuşağı node, ananas, penalar (kırmızı/sarı), kapı telleri, kırılan bloklar, tente, peri kavanozu ve arka plan şekilleri birlikte duruyor. Tehlike ise üç ayrı dil kullanıyor: asit = yeşil, diken = mürekkep kontur + beyaz, launch pad (tehlike değil) = mor→kırmızı döngü. [çıkarım] "Kırmızı = tehlike" ya da "X = tehlike" diye bir kural yok; bu kendi başına sorun değil (renk anlamı hikâyeye özgüdür), ama şu anda tehlikeyi hiçbir *tek* renk/değer işaretlemiyor.

---

## Mevcut palet

### Ekranda örneklenen renkler (CRT sonrası)

| Öğe | Ekranda (hex / OKLCH) | Rol | Kaynak |
|---|---|---|---|
| Arka plan kağıdı | `#fff1d3` 96% .042 86; tarama bantları `#fffffb` 100% / `#ffe5c7` 94% | %60 zemin rengi | 01, 03 |
| Oda geniş kare, kağıt payı | L ≥ 94 pikseller ≈ %66 | | 06 |
| Toprak / duvar | `#dd8f50` 72% .123 58; açık bant `#ffb36e` 83% | %30 ikincil (geniş karede ≈ %10-15) | 01, 06 |
| Zemin kreması | `#ff78bf` 75% .181 350 | yürünen yüzey üst şeridi | 01 |
| Boru (dekor) | `#493d3e` 37% .017 12 | süs | 01 |
| **Oyuncu gövde/kollar** | `#ff6d31` 71% .192 41 (01'de `#ff521a` 67% .218 36) | figür | 01, 11 |
| **Oyuncu başı** | `#ff37c7` 69% .265 342 | figür | 11 |
| **Oyuncu tacı** | `#fff337` 94% .189 106 | figür, dash durumu (gri olur) | 11 |
| Spiral node | turuncu `#ff5807` 68% .215 39 / `#ff3d00` 65% .235 34; kağıt `#ffffcf` 99%; merkez `#ffe110` 91% .186 99 | etkileşim | 02 |
| Gökkuşağı node halkaları (içten dışa) | sarı `#ffeb18` 93% .192 103 → beyaz 98% → kırmızı `#ff4c00` 67% .224 37 → turuncu `#ffb300` 82% .171 78 → zeytin `#958d00` 63% .134 106 → teal `#38aba3` 68% .102 188 → krem 99% → koyu teal `#65958f` 63% .053 186 → somon hale `#ff9174` 77% .140 36 | etkileşim (en baskın öğe) | 08 |
| Launch / bounce pad (liquid light) | anlık: mor `#8900a3` 46% .222 319, magenta `#ff01ff` 70% **.322** 328, kırmızı `#fd284a` 64% .240 20, `#cd0c02` 54% .216 30 | etkileşim, ton döngüsü | 01, 07, 11 |
| Asit | `#05b10c` 66% / `#20d123` 75% / `#2ddf2e` 79%, h 143, C .22-.25 | **tehlike** | 07 |
| Cüce kusmuğu (asit) | `#d7ff6c` 94% .178 123 | tehlike | 12 |
| Diken | dolgu L 99-100 (≈ arka plan), kontur `#070512` 13% | **tehlike** | 08, 11 |
| Pena (anahtar) | sarı `#ffa700` 80% .171 72; kırmızı `#ff0400` 63% .257 29; mavi `#5e7fcb` 61% .122 265 | toplanabilir / anahtar | 05, 06, 08 |
| Kapı telleri | kırmızı `#ff1206`, sarı `#ffa501`, gövde mürekkep | kapı | 05, 06 |
| Kırılan blok | kırmızı `#f52010` 62%, sarı `#ffcf04` 87%, iç mavi/yeşil | platform | 05 |
| Tek yönlü tente | mor `#380772` 30% .157 295, turuncu `#ff7f00` 73% .186 53 | platform | 08 |
| Ananas | `#ff722b` 71% .189 44 | toplanabilir | 07 |
| Peri kavanozu | `#ffd57c` 89% .118 85 (gövde çoğunlukla L 87-97) | toplanabilir | 09 |
| Arka plan şekilleri | pembe `#ffbfaf` 86% .078, teal `#a9dbbb` 85% .068, gri `#bfab93` 75% .041 | süs | 05, 07 |

### Asset değerleri (CRT öncesi, materyallerden okundu)

| Asset | Renk | OKLCH |
|---|---|---|
| `M_BackgroundShapes` `_BaseColor` | `#F2EFE8` | 95% .010 87 |
| `M_BackgroundShapes` `_Red/_Pink/_Teal/_Yellow/_Purple/_Black` (`_Strength` 0.35) | `#E55D40` / `#F57A8E` / `#1FB7B2` / `#FDD98A` / `#AD6A9C` / `#0A0A0A` | 65% .175 34 / 73% .151 11 / 71% .116 191 / 90% .106 86 / 61% .108 337 / 14% |
| `Mat_SpiralNode` çizgi / kağıt | `#FF5104` / `#EEEAC7` | 67% .220 38 / 93% .046 102 |
| `Mat_SpiralNodeReversing` çizgi | `#04586C` | 43% .077 221 |
| `M_HazardAcid_*`, `Mat_FlowingPixelAsit` | ana `#59E047`, gölge `#1FBA29`, köpük `#C7FF70`, derin `#0F7A22`, kontur `#0E2414` | 80% .225 141 / 69% .217 143 / 93% .181 127 / 51% .153 145 / 24% |
| `UiTheme.asset` (Bauhaus) | Ink `#140C1C`, Paper `#F1E6C7`, Red `#FC1E00`, Yellow `#FCAE04`, Blue `#597DCE`, BlueDark `#30346D`, Sky `#71BAEA`, Purple `#97338A`, Muted `#4E4A4E` | 17% / 93% / 63% .248 31 / 81% .168 76 / 60% .130 265 / 35% / 76% / 50% .168 333 / 41% |
| `M_RisoSlab` mürekkepler | teal `#289AA4`, sarı `#FCAE04`, pembe `#FF51DE` | 63% .098 204 / 81% .168 76 / 72% .253 336 |
| `M_OneWayAwning` | gold `#FFD23F`, violet `#4B1F8F`, amber `#F28C00` | 88% / 37% .170 295 / 73% .169 62 |
| `M_FairyBody` / jar | core `#FFFBE0`, rim `#FCAE04`, cam teal `#289AA4`, kırmızı `#FC1E00` | |
| `M_Clockwork(Sun)` | ink `#2A170A`, fill `#E3C283`, inner `#FFD54A` | 23% / 83% .089 83 / 89% .157 92 |
| `M_CRTFilter` | Contrast 1.1, Brightness 1, Scanlines 0.1, Vignette 1.6 | |
| `SpikeTuft_*.png` (git'te izlenmeyen, yapım aşamasında) | `#606060` ağırlıklı, `#A0A0A0`, az `#F0F0F0` | ≈ L 50 / 70 / 95, C 0 |

[ölçüldü] `UiTheme`, `RisoSlab`, peri kavanozu ve tente aynı küçük çekirdeği paylaşıyor: Ink `#140C1C`, Paper `#F1E6C7`, sarı `#FCAE04`, kırmızı `#FC1E00`, teal `#289AA4`. Bu, sonradan tasarlanan öğelerde **tutarlı bir palet var** demek. Eski öğeler (toprak, krema, oyuncu, gökkuşağı node, diken tilemap'i, asit, launch pad) bu çekirdeğin dışında.

---

## Öğe öğe değerlendirme

### Oyuncu
- **Değer hiyerarşisi [ölçüldü]:** gövde L 71, baş L 69, taç L 94. Arka plana karşı ΔL 0.25-0.27, WCAG 2.5-2.8: açık zeminde yeterli. Toprağa karşı ΔL **0.01**, kremaya karşı 0.04-0.06. Oyuncu odaların büyük kısmında duvar ve kolonların önünden geçiyor (oda 11, 15): orada figür/zemin ayrımı yalnız tona kalıyor.
- **Gri tonlama [ölçüldü + görsel]:** `cvd_11_oyuncu.png` ikinci karede oyuncu duvarla aynı orta gri. Beyaz eldivenler ve gözler oyuncunun tek değer çapası.
- **Ton çakışmaları [ölçüldü]:** yukarıdaki 2. bulgu. En ağırı ananas (ΔE 0.012): toplanabilir nesne oyuncunun gövde rengiyle bire bir aynı.
- **Hikâye [çıkarım]:** GDD karakteri bayram şekeri olarak tanımlıyor; pembe/turuncu/sarı şeker tonları bu hikâyeye uygun. Sorun ton seçimi değil, dünyanın da aynı şekerci paletiyle boyanması: karakter, kendi dünyasının içinde kamufle.
- **Durum sinyali [ölçüldü, asset]:** `PlayerColorController` dash/slingshot bitince tacı sarıdan griye (`#808080`-`#4D4D4D`) çeviriyor: L 94 → ≈ 55-60, yani değer de değişiyor. Bu sinyal renk körlüğüne dayanıklı. Kollar `defaultArmColor` / `slingshotExhaustedColor` listeleriyle değişiyor (değerleri sahnede, ölçülmedi).

### Kanca node'ları
- **Gökkuşağı node [ölçüldü]:** 9 halka, L 63-99 arasında gidip geliyor, C .05-.22. Ekrandaki en yüksek kontrastlı ve en büyük öğe. GDD §8.1'deki "node'lar odanın en baskın öğesi" hedefini sağlıyor. Ama kırmızı (h37), turuncu (h78) ve sarı (h103) halkaları oyuncu, pena ve spiral ile aynı ton ve açıklıkta.
- **Spiral node [ölçüldü]:** B2 "Nokta ve Çizgi" `#FF5104` ekranda `#ff5807`-`#ff3d00` (CRT kromayı biraz artırıyor). Kağıt bant L 99 arka planla aynı: spiralin dış kenarı arka planda eriyor. Bu tasarım gereği (kağıt üzerine çizgi), ama spiral ile normal kanca node'unu ayıran şey tonu değil biçimi. Spiral ↔ arka plan `_Red` ΔE 0.053: arka plandaki kırmızı şekiller spiral ile aynı ton ailesinde, ancak `_Strength 0.35` ile pastel (ekranda L 86, C .08) kaldıkları için pratikte ayrışıyorlar.
- **Ters spiral [asset]:** `#04586C` (L43 h221) normal spiraldan ton (h38 ↔ h221) *ve* değerle (L67 ↔ L43) ayrılıyor. Renk körlüğüne dayanıklı, iyi bir karar. Bu oturumda ters spiral ekrana alınamadı.

### Tehlikeler
- **Asit [ölçüldü]:** ekrandaki en yüksek kromalı yeşil (C .22-.25), sahnede başka yeşil yüzey neredeyse yok. Normal görüşte çok net okunuyor; GDD §8.1 de bunu söylüyor. Ama değeri (L 66-79) toprak (72) ve krema (75) ile aynı. Deutan simülasyonunda (`cvd_07_asit.png`) asit havuzu zeytin/hardal rengi, duvarlarla aynı. Protanda da zayıf (0.138). Hareket ve köpük kabarcıkları (`#C7FF70`, L 93) ayrıca ipucu veriyor; köpük ↔ toprak deutanda ΔE 0.210, yani asidi bugün renk körü oyuncuya köpük çizgisi taşıyor.
- **Diken [ölçüldü]:** dolgu beyaz, kontur mürekkep. Arka plan kağıdına karşı neredeyse sıfır dolgu kontrastı; ayırım 1 CRT pikseli kalınlığındaki kontura bağlı (≈ 15 CRT px/birim). [çıkarım] Oda 9'da (08) basamaklı dikenler arka plandaki konturlu üçgen süslerle aynı biçim dilinde; arka plan dokümanı da "dolu şekiller oyun nesnesi sanılabilir" uyarısını yapıyor, burada tersi oluyor: oyun nesnesi süs sanılabilir. Gri tonlamada dikenler hâlâ görülüyor (kontur sayesinde), CVD'den etkilenmiyorlar (renk taşımıyorlar).
- **SpikeTuft (yapım aşamasında) [asset]:** `#606060`/`#A0A0A0`, akromatik. Arka plana karşı ΔL ≈ 0.45 ile mevcut dikenlerden çok daha iyi okunur. Ancak `#A0A0A0` (L≈70) toprakla (72) aynı açıklıkta; toprak üzerinde koyu `#606060` kısmı taşımalı.
- **Ölüm/tehlike kodu [çıkarım]:** asit = yeşil + hareket, diken = kontur + üçgen biçim. Tutarlı bir "tehlike rengi" yok. Yeşil, oyunda yalnız tehlikeye ayrılmış (kırılan bloğun iç yeşili ve gökkuşağı node'un zeytin halkası h106-121 hariç); bu iyi bir *ilişkilendirme*, onu dikenlere de genişletmek mümkün (öneriler).

### Launch / bounce pad
- [ölçüldü] Liquid light paleti mor (h319) → magenta (h328, C **.322**, sRGB sınırında, CRT kontrastıyla kırpılıyor) → kırmızı (h20-30). Ekrandaki en doygun öğe. N3 yönüyle uyumlu. [çıkarım] "Her sekmede farklı renk" fikri, padin tonunu oyuncunun başı (magenta, ΔE 0.092) ve penaların kırmızısı (h29) ile çakıştırıyor. Oda 11'deki eğik "kırmızı çubuk" bir launch pad (`LaunchPad (3)`, `Mat_LiquidLightPad_Rect`); o anda tamamen kırmızı fazdaydı. Kırmızı fazdaki pad, kırmızı pena ve kırmızı kapı teliyle aynı renk.
- Pad gövdesi mürekkep `#140C1C` çerçeveli; bu çerçeve (L 17) padi her fazda değer olarak arka plandan ayırıyor. Çerçeve doğru karar.

### Platformlar
- **Kırılan blok [ölçüldü]:** Bauhaus kırmızı/sarı/mavi + yeşil. Kırmızı ↔ kırmızı pena ΔE **0.019**: kırılan blok ile anahtar aynı kırmızı.
- **Tek yönlü tente [ölçüldü]:** mor L 26-39 + turuncu L 73 + siyah. Arka plana karşı güçlü değer kontrastı; mor, oyunda pek kullanılmayan bir ton (yalnız pad ile paylaşıyor, ΔE 0.189). İyi okunuyor.
- **Serpme (sprinkle) platform [ölçüldü]:** zemin `#ffedb3` L 95, arka planla aynı açıklık; serpmeler küçük. [çıkarım] Platform kenarı yalnız konturla ayrılıyor.

### Kapı, pena, toplanabilirler
- **Pena [ölçüldü]:** sarı/kırmızı/mavi birbirinden normalde ve tüm CVD tiplerinde ayrılıyor (en kötü: kırmızı ↔ sarı deutan 0.161). Pena biçimi zaten kimliği taşıyor. Sorun dış çakışma: kırmızı pena = kırılan blok kırmızısı = kapı teli kırmızısı = pad kırmızı fazı. Kırmızı pena ↔ toprak deutanda 0.080.
- **Kapı [ölçüldü + bellek notu]:** mürekkep gövde (L 4) arka plana karşı en güçlü değer. Anahtarsız kapıların kağıt telleri (`#F1E6C7`, L 93) arka planda (L 94-100) kayboluyor; bellek notundaki "soluk görünüyor" gözlemi ölçümle doğrulanıyor: kağıt ↔ arka plan ΔE ≈ 0.05.
- **Peri kavanozu [ölçüldü]:** gövde L 87-97, arka plana karşı ΔE 0.104, ΔL 0.07. Boncuk zinciri (kırmızı/sarı/mavi) ve teal cam konturu okunur. Kavanoz gökkuşağı node'un önünde asıldığında (oda 6) halkalarla birleşiyor. [çıkarım] Bellek notu "küçük görünüyor" diyordu; ölçek kadar düşük değer kontrastı da payı olabilir.
- **Ananas [ölçüldü]:** oyuncu gövdesiyle bire bir aynı (0.012).
- **Güneş saati [asset, ekranda görülmedi]:** `#E3C283` (L83 C.089) + `#FFD54A` + ink `#2A170A`. Kağıt arka planla düşük kontrastlı bir krem; ink kontur taşımalı. Bu sahnede yerleştirilmiş güneş yok (bellek notuyla uyumlu), bu yüzden ekranda doğrulanmadı.

### Arka plan
- [ölçüldü] Tam kare: L ≥ 94 pikseller %92. CRT tarama çizgileri L 94 ↔ 100 bantları üretiyor (ΔL 0.06). Bu bant genliği bazı arka plan şekillerinin kendi kontrastından büyük (sarı şekil `_Yellow` ekranda L ≈ 90-91). Arka plan "yalnız süs, öne çıkmaz" niyetini sağlıyor.
- [ölçüldü] Kağıt beyazı L 94-100 olduğu için **tüm beyaz/kağıt dolgulu oyun nesneleri** (diken dolgusu, eldiven, kağıt teller, spiral kağıt bandı, serpme platform, peri kavanozu) arka planla aynı açıklıkta. Önceki mavi Hatch arka planında (`#5270A6`, L 55) bu öğeler güçlü okunurdu; Shapes'e geçiş bu ilişkiyi tersine çevirmiş [çıkarım].

### HUD ve menü
- **Pause [ölçüldü]:** Overlay canvas CRT dışında, renkler `UiTheme` ile bire bir (`#FC1E00`, `#FCAE04`, `#597DCE`, `#97338A`, gri `#3A343D`). Bauhaus + brutalist yönle uyumlu: üç ana renk, mürekkep kontur, dama (dither) perdesi. Kontrast: ink ↔ sarı 10.2, kağıt ↔ gri segment 9.7. "options" etiketi `#757073` ↔ `#3A343D` **2.49** (pasif olduğu için bilerek soluk olabilir; değilse okunmaz).
- [çıkarım] Pause'daki saf UI kırmızısı (L63 C.248) oyundaki kırmızı pena ile aynı; UI'da bunun bir anlamı yok, sadece aynı palet.
- Oda başlık kartı, HUD sayaçları ve ana menü bu oturumda yakalanamadı (`RoomTitleCard.Show` çağrısından sonra kart çekimde görünmedi): **doğrulanmadı**.

---

## Sahne geneli

- **60-30-10 [ölçüldü, oda 11 geniş kare]:** kağıt ≈ %66, toprak/duvar ≈ %10-15, krema ≈ %3-5, kalan küçük vurgular. Baskın renk açık ve az kromalı: sağlam bir zemin. Ama "%10 vurgu" payı tek bir renge değil, aynı sıcak bölgedeki sekiz-dokuz öğeye bölünüyor. Lewis Bond'un deyişiyle "uymayan tek doygun renk" odak yaratır; burada oyuncunun kendisi o tek renk değil.
- **Kroma bütçesi [ölçüldü]:** en yüksek kroma sırası: pad magenta .322 > oyuncu başı .265 > kırmızı pena .257 > asit .24 > spiral .23 > node kırmızı .22 > oyuncu gövde .19-.22. Oyuncu ilk üçe yalnız başıyla giriyor; pad oyuncudan daha doygun.
- **Ton/sıcaklık yapısı [ölçüldü]:** öğelerin çoğu h 20-110 (sıcak). Soğuk taraf: teal (node halkaları, riso, arka plan şekilleri), mavi (pena, UI, çiçek), mor (tente, pad). Yeşil = asit. Sıcak taraf kalabalık, soğuk taraf boş: oyuncuyu ayırmak için kullanılmamış bir ton alanı var.
- **Palet sürüklenmesi [ölçüldü]:** iki kuşak var. Yeni çekirdek (Ink/Paper/`FCAE04`/`FC1E00`/`289AA4`): UI, riso, kavanoz, tente, kapı. Eski pixel-art kuşağı: toprak `#dd8f50`, krema `#ff78bf`, oyuncu, gökkuşağı node, boru, diken tilemap'i. Eski kuşakta Ink konturu yok ya da ince; yeni kuşakta kalın mürekkep kontur var.
- **Sanat yönüne uyum [çıkarım]:** Bauhaus/brutalist: UI ve kapı/tente/kırılan blok uyumlu. Pürüzsüz halftone baskı (piksel değil): riso slab ve kağıt/mürekkep paleti uyumlu. Oyundaki öğelerin çoğu pixel art; bu bir sorun değil (2026-12-02 kullanıcı düzeltmesi: halftone/pürüzsüz baskı yönü yalnız yeni platform görselleri için). Öneriler stil değiştirmiyor, yalnız açıklık ve ton çakışmalarını hedefliyor. Önce/sonra önizlemesi: https://claude.ai/artifact/SJsE6Viri3T4fhyr6daFPh

## CRT filtresi ve post-process

- [ölçüldü] CRT kromayı ve sıcaklığı artırıyor: arka plan `#F2EFE8` (C .010) ekranda `#fff1d3` (C .042, h 86); kağıt `#F1E6C7` (C .043) ekranda `#ffedab`/`#ffffcf` (C .06-.09). Spiral `#FF5104` → `#ff3d00` (C .220 → .235). Kontrast 1.1, açık tonları beyaza, doygun tonları sRGB sınırına itiyor: pad magentası C .322 ile kırpılıyor.
- [ölçüldü] Tarama çizgisi bantları açık yüzeylerde ΔL 0.06 dalgalanma veriyor. Açık-üstüne-açık ilişkiler (diken dolgusu, kağıt teller, serpme platform) bu dalgalanmanın içinde kalıyor; koyu-üstüne-açık ilişkiler (mürekkep kontur) etkilenmiyor.
- [çıkarım] Vinyet köşeleri koyulaştırıyor; köşede kalan öğeler (oda kenarı dikenleri) daha koyu bir zemine düşüyor, bu dikenler için aslında yardımcı.

## Renk körlüğü

Görseller: `docs/renk-kurami/cvd_*.png`. Her birinde üst sıra: orijinal, gri tonlama (OKLab L), protan; alt sıra: deutan, tritan.

| Anlam çifti | normal | protan | deutan | tritan | Sonuç |
|---|---|---|---|---|---|
| Asit ↔ toprak | 0.264 | 0.138 | **0.035** | 0.274 | deutanda kayboluyor |
| Asit ↔ krema | 0.412 | 0.254 | 0.153 | 0.308 | ayrılıyor |
| Asit ↔ spiral turuncu | 0.367 | 0.224 | **0.056** | 0.395 | deutanda zor |
| Kırmızı pena ↔ toprak | 0.183 | 0.187 | **0.080** | 0.153 | deutanda zayıf |
| Pena kırmızı ↔ sarı ↔ mavi | ≥ 0.24 | ≥ 0.26 | ≥ 0.16 | ≥ 0.19 | ayrılıyor |
| Oyuncu gövde ↔ toprak | 0.083 | 0.057 | **0.027** | 0.091 | her tipte zayıf, deutanda yok |
| Oyuncu baş ↔ krema | 0.107 | 0.114 | 0.073 | 0.090 | zayıf |
| Oyuncu ↔ arka plan | 0.303 | 0.344 | 0.260 | 0.344 | ayrılıyor |
| Pad magenta ↔ krema | 0.174 | 0.164 | 0.146 | **0.075** | tritanda zayıf |

[ölçüldü] **Yalnız tonla taşınan anlamlar:** asit (toprak ve turuncuya karşı), oyuncu (duvara karşı), kırmızı pena/kapı teli (toprağa karşı). Bunların hepsi ΔL < 0.10. Dikenler, kapı gövdesi, tente ve pad çerçevesi değer taşıdığı için CVD'den etkilenmiyor.

---

## Öneriler (öncelik sırasıyla)

Hepsi öneri; sanat ve his kararı kullanıcının (CLAUDE.md kural 4). Önerilen değerler CRT *öncesi* asset değerleri; CRT ekranda L'yi ≈ +1-5, C'yi ≈ +0.01-0.04 artırır. Her değişiklik oyun kamerasından (ortho 12) ve gamepad ile denenmeli.

1. **Oyuncuya değer çapası ver (en yüksek etki).** İki yol:
   - **A, rengi koru:** oyuncu sprite'ına 1-2 CRT pikseli (≈ 0.07-0.13 birim) mürekkep `#140C1C` dış kontur. Kontur ↔ toprak ΔE 0.56, ↔ krema 0.58, CVD'de de ≥ 0.51. Bu, yeni paletin kontur diliyle de uyumlu. Dosya: oyuncu gövde/kol sprite'ları ya da `Assets/Shader/PaletteSwap.shader`'a kontur geçişi (`Mat_Player`).
   - **B, gövde rengini koyulaştır:** gövde/kolları L ≈ 45-53'e çek. Adaylar (ölçüldü, toprağa karşı): kırmızı-pembe `#C2185B` (53% .202 6; ΔE 0.245, deutan 0.198), koyu kırmızı `#B0102A` (48%; 0.260 / 0.230), mor `#7A1FA2` (45% .198 313; 0.372 / 0.381). Mor, sıcak kalabalığın dışında kalan boş ton alanına düşüyor ve tüm CVD tiplerinde en iyi sonucu veriyor; ama bayram şekeri hikâyesini değiştirir. Dosya: `PlayerColorController.defaultArmColor` ve gövde sprite'ı.
2. **Asidin değerini topraktan ayır.** Asit gövdesini koyulaştır, köpüğü açık bırak: `_AcidColor`/`_AcidShade` `#1FBA29` → `#0B5E1C` (42% .124 146). Toprağa karşı ΔE 0.342, **deutanda 0.308** (bugün 0.035). Köpük `#C7FF70` (L 93) açık kenar olarak kalsın: koyu gövde + açık köpük, CVD'ye dayanıklı bir değer deseni olur. Dosyalar: `Mat_FlowingPixelAsit.mat`, `M_HazardAcid_Circle/Square.mat`, `M_AcidBridge.mat`, `Mat_PixelArtAcid.mat`. GDD'deki "pis yeşil asit" tanımına da daha yakın düşer [çıkarım].
3. **Tehlikeye ortak bir işaret ver.** Dikenlerin dolgusunu beyazdan çıkar. Seçenekler: (a) dolgu mürekkep `#140C1C`, uç `#C7FF70` asit köpüğü: dikeni asitle aynı "tehlike = mürekkep + asit yeşili" diline bağlar; (b) SpikeTuft'taki gibi orta gri `#606060`, ama `#A0A0A0` kısmını `#404040`'a koyulaştır (bugün toprakla aynı L 70). Her iki yolda diken ↔ arka plan ΔL ≥ 0.45 olur. Dosyalar: diken tilemap sprite'ları (`RoomNew.prefab` → `Spike` Tilemap), `Assets/Sprites/Hazard/SpikeTuft/`. Yeşili bundan sonra tehlike dışı öğelerde (kırılan bloğun iç yeşili) kullanmamak bu ilişkilendirmeyi güçlendirir.
4. **Ananası oyuncudan ayır.** Ananas `#ff722b` ↔ oyuncu ΔE 0.012. Dikkat: çekirdek sarısı `#FCAE04` oyuncudan ayırır (ΔE 0.150) ama sarı penayla çakışır (0.017), bu yüzden o değil. Ölçülen adaylar (oyuncu / sarı pena / taç / arka plan): altın `#FFD23F` 88% h91 (0.230 / 0.100 / 0.084 / 0.146) ya da koyu kehribar `#8A5A00` 51% h73 (0.231 / 0.295 / 0.451 / 0.459). Koyu kehribar her şeyden ayrılıyor ve değer taşıyor; altın daha "meyve" ama taça yakın. Dosya: ananas sprite'ları (`Collectable-Pineaplle*`).
5. **Arka plan zeminini bir kademe koyulaştır (beyaz nesneler için).** `M_BackgroundShapes` `_BaseColor` `#F2EFE8` → `#E6DFCF` (90% .023 87): beyaza karşı ΔE 0.048 → 0.098, mürekkep kontrastı 16.6 → 14.4 (hâlâ çok yüksek), toprakla ΔL 0.24 → 0.19 (kabul edilebilir). Daha cesur: `#DCD3BF` (87%; beyaza 0.134, toprakla ΔL 0.15). Kağıt teller, diken dolgusu, eldiven, spiral kağıt bandı ve peri kavanozu buna doğrudan fayda görür. Bedeli: arka plan biraz daha "kağıt", daha az "beyaz".
6. **Kırmızıyı tek anlama ayır.** Bugün kırmızı = pena + kapı teli + kırılan blok + pad fazı + node halkası. Pena/kapı teli kırmızısı (`#FC1E00`) anahtar anlamını taşıyorsa, kırılan bloğun kırmızısını (`#f52010`) başka bir çekirdek renge (ör. mor `#97338A` ya da teal `#289AA4`) çevirmek çakışmayı (ΔE 0.019) kaldırır. Dosya: kırılan blok sprite'ları / `SegmentedBreakablePlatform` görselleri. Pad'in kırmızı fazı tasarım gereği (N3 döngüsü); dokunma.
7. **Anahtarsız kapı telleri:** kağıt `#F1E6C7` yerine Muted `#4E4A4E` (41%) ya da BlueDark `#30346D`: arka plana karşı ΔL ≥ 0.5. "Renkli tel = penası var, kağıt tel = penası yok" kuralı değer farkıyla korunur. Dosya: `Assets/Material/Door/DoorVisualSettings.asset`.
8. **Pause "options" etiketi:** pasif değilse `#757073` → Paper `#F1E6C7` (9.7). Pasifse olduğu gibi kalabilir, ama pasiflik de bir şekil/ikonla gösterilmeli. Dosya: `PauseMenuPanel.cs` / `UiTheme.Muted`.

## Açık sorular

1. Oyuncunun sıcak pembe/turuncu rengi bayram şekeri kimliğinin vazgeçilmez parçası mı? Değilse öneri 1B; öyleyse yalnız 1A (kontur).
2. Tehlikenin ortak dili ne olsun: asit yeşili mi, mürekkep mi, yoksa biçim + hareket mi (renk yok)?
3. Pixel-art kuşağı (toprak dokusu, krema tilemap'i, borular, gökkuşağı node) yeni kağıt/mürekkep paletine taşınacak mı, yoksa GDD'deki "uyumsuz tonlar bilinçli" ilkesiyle kalacak mı?
4. Shapes arka planı kalıcı mı? Kalıcıysa beyaz dolgulu nesneler (öneri 5) bir kez toplu ele alınmalı.
5. Doğrulanmayanlar: dash/swing anındaki oyuncu renkleri (gölgeler, iz), HUD sayaçları, oda başlık kartı, ana menü, güneş saati, ters spiral. Bunlar ayrı bir Play Mode çekimi ister.

## Dosyalar

- Çekimler (Play Mode, ortho 12, CRT dahil, 1920×1080): `docs/renk-kurami/01_oda1_baslangic.png` … `13_oyuncu_oda9.png`, `15_pause.png`. `03_oda21_oyuncu_takip.png` yalnız arka planı gösteriyor (kamera boş bir alana düştü); arka plan ölçümü için tutuldu. `04` serbest kamera ile ortho 22'dir (geniş görüş, oyun zoom'u değil).
- Renk körlüğü ve gri tonlama tabloları: `docs/renk-kurami/cvd_01_oda1.png`, `cvd_06_oda11_genis.png`, `cvd_07_asit.png`, `cvd_08_node_diken.png`, `cvd_11_oyuncu.png`.
