# Diken yolu: zemine oturma planı

*2026-12-17 · Durum: plan, onay bekliyor · İlgili: [`superpowers/specs/2026-11-29-spike-path-design.md`](superpowers/specs/2026-11-29-spike-path-design.md), [`systems/hazards.md`](systems/hazards.md)*

## 1. Sorun

Kullanıcı (2026-12-17): diken yolu zeminle iyi birleşmiyor; kenarlar oturmuyor ve kötü görünüyor; uçlarda ve köşelerde oyuncunun durabileceği küçük alanlar kalıyor. Bunları istemiyor. Sistem istendiği gibi değiştirilebilir.

Örnek oda: **oda 24** (25 aynı kurulumun kopyası). Çekimler önizleme sahnesinde, oyun kamerası olmadan alındı; kırmızı çizgi gerçek `EdgeCollider2D` öldürme alanı, noktalı ızgara 1 birimlik karo:

| Çekim | Görülen |
|---|---|
| `ui-research/spike-surface/shots/oda24-genel.png` | Odanın tamamı: altı diken yolunun dördü karo duvarlara `RoundedBox` ile sarılmış |
| `…/oda24-sol-sutun-basamak.png` | Sütunun sol yüzü bir karo dışa basamak yapıyor; diken düz kutu olduğu için basamağı izleyemiyor, uçta havada sallanan bir kuyruk ve öldürmeyen bir çıkıntı (pembe karo) kalıyor |
| `…/oda24-alt-sutun-kanca.png` | Kare sütun tepesine yuvarlak kubbe oturuyor; sağ uç kanca gibi kıvrılıp havaya çıkıyor; altında ~1 birim çıplak duvar |
| `…/oda24-cikinti.png` | `spacing` 2 ile tek bir şişkin damla; duvarla birleştiği iç köşede boşluk |

**Ölçüm (fizik taraması, oda 24).** Oyuncunun 1×1 kutusu, öldürme alanına değmeden zemine basabildiği ya da duvara tutunabildiği her konumda, diken yolunun 0.6 birim yakınında tarandı. Altı diken yolunun **altısında da** böyle yerler var: `SpikePath` (−9, −4) ucunda üst yüzde 4 noktalık basılabilir şerit, `SpikePath (1)` ve `(2)` uçlarında duvar boyunca 1–2 birimlik tutunulabilir şeritler, `SpikePath (3)` iki ucunda basılabilir köşeler. Tarama betiği bu planın SZ7 denetimine temel olur.

## 2. Kök nedenler

1. **Şekil karodan habersiz.** Diken yolu serbest bir geometri (yay, yuvarlak kutu, çizgi); duvar ise 1 birimlik ızgara. Yuvarlak kutu basamağı, iç köşeyi ya da karo kenarını izleyemez; elle hizalanır ve kayar.
2. **Kare köşe yapılamıyor.** `ClampCornerRadius` köşe yarıçapını en az şeridin iç uzanımı (`gövde/2 + 0.1`) yapar. `cornerRadius = 0` girilse de (oda 24'te iki örnek) köşe 0.55 yarıçapla yuvarlanır; kare sütun tepesine kubbe oturur.
3. **Uçlar açı ile veriliyor.** Görünür aralık kutupsal açı (derece). 34 birim yüksekliğinde dar bir kutuda 10° bütün tepeyi kaplar (`SpikePath (2)`: 86°–96°); 1° birkaç desimetre kaydırır. Ucu tam karo köşesine koymak pratikte imkânsız.
4. **Uç kısaltması boşluk bırakıyor.** Collider her açık uçtan `edgeRadius + endInset` kısaltılır (oda 24'te 0.61 + 0.45 ≈ **1.06 birim**). Bu, "görünmeyen yer öldürmesin" kuralı için konmuştu (spec §5.5), ama uç kısa incelirken görsel de uzun bir kuyruğa dönüşüyor (`taperLength` 3). Sonuç: ucun son ~1 birimi hem görsel olarak zayıf hem fizikte güvenli; oyuncu orada durur.
5. **Diken karonun üstüne biniyor.** Orta çizgi duvar yüzeyinde; gövde dışarıda ama koyu kontur (0.14) karonun üstüne çiziliyor, yuvarlak köşede şerit karonun köşesini kesip içinden geçiyor. Diken duvardan çıkmıyor, duvarın üstüne yapıştırılmış bir bant gibi duruyor.

## 3. Hedef

**Duvara oturan diken:** karo zeminin kenarı boyunca, karonun gerçek dış hattını izleyen diken. Bu şekil, mevcut üç şekle dördüncü olarak eklenir. Yay/oval node çevresi için kalır.

- Yol, seçilen bir başlangıç ve bitiş arasında **karo dış hattını** izler: düz yüzler, dış köşeler (dönen dikenler), iç köşeler ve basamaklar.
- Dikenler duvardan **çıkar**: gövde yüzeyin dışında başlar, karonun üstüne çizim taşmaz.
- Uçlar karo ızgarasına (0.5 birim adım) **yapışır**; köşede bitebilir ya da köşeyi dönebilir.
- **Öldürme alanı uca kadar** gider: kapladığı yüzde 1×1 oyuncu kutusunun dikenlere değmeden durabileceği ya da tutunabileceği hiçbir nokta kalmaz. Uçta kalan çıplak duvar parçası ya **sıfır** ya da en az **bir karo** olur; arası denetimde uyarı verir.

**Başarısızlık sayılır**
- Görünmeyen bir yerin öldürmesi (spec §2'deki kural geçerli). Uca kadar öldürme, görselin de uca kadar tam boy dikenle gitmesiyle sağlanır, collider'ı görselden uzatarak değil.
- Uçta 1 birimden kısa, öldürmeyen ama dikenli görünen ya da çıplak kalan yüz parçası.
- Karo değişince dikenin elle yeniden hizalanması gerekmesi (bir düğmeyle yeniden oturur).
- `DashTrap` (çok oyunculu dash tuzağı, `SpikePath` kullanır) ve mevcut yay/çizgi kurulumlarının bozulması.

**Kapsam dışı:** Celeste'teki yöne bağlı öldürme (yalnız dikene doğru giderken ölmek), hareketli duvar, eğimli karolar (varsa SZ2 uyarır). Oda 24'teki 1028 zemin karosunun collider türü `Sprite`, yani şekli sprite'ın fizik şeklinden geliyor; tam kare oldukları varsayılıyor ama doğrulanmadı, SZ2 ilk iş bunu ölçer.

## 4. Araştırma

- **Celeste:** diken bir karo yüzüne bağlı ayrı bir varlık (yukarı/aşağı/sol/sağ), boyu 8 pikselin katı, yüzün tam genişliğini kaplar; köşede iki yüzün dikenleri ayrı ayrı biter. Hitbox yüz boyunca tam, dikene dik yönde kısa. Köşede "yarım" güvenli alan kalmaz çünkü uç her zaman karo kenarındadır. Bizim için alınacak ders: **uç ızgaraya bağlı**, kısaltma yok.
- **Mevcut kararlar:** SpriteShape ve Tilemap dikeni elendi (spec §4). Bu plan da kendi bileşenimizde kalır; yalnız orta çizgi kaynağı olarak karo dış hattı eklenir (spec karar 2: "yeni şekil = yeni orta çizgi üreticisi").
- **Kalın çizgi birleşimi (stroke join):** dış köşede yuvarlak birleşim (fan), iç köşede kırpılmış birleşim (miter) standart çözüm. Dış köşede yay boyu çok kısa kalacağı için mesh `S` değeri köşede bir referans yarıçapta ölçülür; böylece köşede 1–2 diken yelpaze gibi açılır, köşe çıplak kalmaz.

## 5. Değerlendirilen yaklaşımlar

| Yaklaşım | Artı | Eksi | Sonuç |
|---|---|---|---|
| Yalnız ayar düzeltmesi (`endInset` 0, köşe 0'a izin, odaları elle hizala) | Küçük fark | Açı ile uç koyma sorunu ve basamak izleyememe kalır; her odada elle hizalama; kare köşede orta çizgi kendi üstüne katlanır | Elendi; ama 6.1'deki iki düzeltme genel olarak yapılır |
| Diken Tilemap'i (Rule Tile, yüz başına karo) | Boyama akışı, Celeste gibi | Spec'te elendi; shader görünümü ve dönen köşe kaybolur; iki ayrı diken dili olur | Elendi |
| **Yeni şekil: Duvar (karo dış hattı)** | Karoyu birebir izler, uçlar ızgaraya bağlı, karo değişince yeniden otur | Dış hat çıkarma ve köşe birleşimi yazılmalı | **Önerilen** |

## 6. Tasarım

### 6.1 Bütün şekillere uygulanacak iki düzeltme

- **Uç kuyruğu:** gövdenin uçta incelmesi (`body += (1 - taper) * core`) ve uzun `taperLength` birlikte kanca gibi kıvrılan bir kuyruk çiziyor. Açık uçta gövde, son dikenin dibinde yuvarlak bir kapakla bitsin; incelme yalnız diken boyunu etkilesin.
- **Uç kısaltması kalkar, bütün şekillerde (kullanıcı, 2026-12-17):** öldürme bandı her açık uca kadar gider; uç incelirken bant da daralır (en az 0.12) ama yüzeyi/gövdeyi hep kaplar. Gerekçe: incelen uçta gövde ve küçülen dikenler çiziliyor, yani orada bir şey olduğu belli; görünmeyen yer öldürmüyor. Yay, kutu ve çizgi de buna uyar; `endInset` ve `OffsetAndTrim`'in kısaltması kalkar. `EdgeCollider2D`'nin yarıçapı yol boyunca sabit olduğu için daralan bant onunla yapılamaz: bütün şekiller 6.3'teki `PolygonCollider2D` bandına geçer.

### 6.2 Duvar şekli (`SpikePathShape.Surface`)

**Veri (bileşende):** `surfaceTilemap` (Tilemap, `Ground`), `surfaceStart` ve `surfaceEnd` (yerel uzayda, 0.5 birim ızgarasına yapışık nokta), `surfaceWinding` (dış hattı hangi yönde izleyeceği; inspector'da "Diğer yandan dolaş" düğmesi). Diken yönü her zaman dışa; `direction` alanı bu şekilde gizlenir.

**Dış hat (saf mantık, `SpikeSurfaceMath`):** dolu karo kümesinden (Tilemap `HasTile`) kapalı dış hat döngüleri çıkarılır; başlangıç ve bitiş en yakın döngüye yapıştırılır; aradaki yüz kenarları sırayla alınır. Köşeler işaretlenir: dış (dışbükey) ve iç (içbükey). Kaynak yalnız `Ground` katmanı ve tam kare karolar; başka şekilli karo bulunursa uyarı.

**Orta çizgi:** yüzeyden `gövde/2` dışarıda (gövde karoya taşmaz). Dış köşede yarıçapı `gövde/2` olan çeyrek yay; `S` bu yayda referans yarıçapla (`gövde/2 + dikenBoyu/2`) ölçülür, böylece köşede dikenler yelpaze gibi açılır. İç köşede iki yüzün şeritleri köşegende kırpılır (shader'a köşe bilgisi UV ile verilir ya da iki ayrı alt yol yapılır; uygulayıcı seçer, ölçüt 6.4'teki çekimler).

**Seçilen görünüm (kullanıcı, 2026-12-17): K1 · U3 · G1.**
- **K1 yelpaze:** dış köşede dikenler dönerek açılır; köşe boş kalmaz, öldürme bandı köşeyi çeyrek daireyle kaplar.
- **U3 kısa incelme:** açık uçta dikenler 0.8 birimde incelir, gövde yuvarlak kapakla biter. **Öldürme bandı uca kadar gider** (kullanıcı, 2026-12-17: incelme yalnız görünüş içindir, köşede durulmasına izin vermemeli): incelen kısımda bant da daralır (`gövde + dikenBoyu × killFraction × incelme`, en az 0.12), ama yüzeyi hep kaplar. Böylece yüze basan ya da tutunan 1×1 oyuncu uçta da banda değer; bant görselin (gövde ve küçülen dikenler) içinde kalır. Mockup'ta dış köşede biten uç dahil küçük güvenli alan 0. Uç bir duvara dayanıyorsa incelme yok, yol duvarla köşegende birleşir.
- **G1 ince gövde (0.16):** dikenler duvarın dışındaki ince şeritten çıkar; gövde karoya taşmaz, karo dikenin üstüne çizilir gibi görünür (kontur karonun içine girmez).

### 6.3 Öldürme alanı (Duvar şekli)

- `EdgeCollider2D` yerine (ya da yanında) **`PolygonCollider2D` trigger bant:** iç kenar yüzeyin 0.02 içinde, dış kenar `gövde + dikenBoyu × killFraction`; uçlarda yüzeye dik, düz kesik, kısaltma yok. Kapsül zincirinin uçtaki yuvarlak taşması olmadığı için görselin dışına çıkmadan uca kadar uzanır.
- Dış köşede bant köşeyi tam kaplar (oyuncu köşeye basamaz); iç köşede iki yüzün bantları birleşir.
- `DeathZone` herhangi bir `Collider2D` ile çalışıyor (`RequireComponent(typeof(Collider2D))`); değişmez. Gizmo ve `Hedefe otur` mesafe ölçümü yeni collider'ı da okur.
- Yay, kutu ve çizgi de aynı banda geçer (6.1). Etkilenenler: `DashTrap.cs:41-44` çizgiyi "bant yarıçapı + endInset" kadar uzatıyor, bu hesap yeni banda göre yeniden yazılmalı; `SpikePathMathTests` içindeki `OffsetAndTrim_*` testleri ve `SpikePathComponentTests`'teki `endInset` ayarı güncellenmeli; `SpikePathEditor` gizmo'su `EdgeCollider2D` okuyor, poligonu okumalı; `RoomAuditRules.AddHazardAreas`'in poligon bandı doğru okuduğu kontrol edilmeli.
- **Poligona geçiş kararı (kullanıcı, 2026-12-17) ve bilinen maliyetleri.** Unity'de denendi: kapalı halka iki yolla (dış + iç) kurulur, iç yol delik sayılır (ortası öldürmez); 0.12 kalınlığında 20 birimlik bant ortada ve uçta öldürür. Maliyetler: (a) içbükey poligon dışbükey parçalara bölünür (20 birimlik bant 34, 5°'lik halka 72 şekil; `EdgeCollider2D` 1 zincir), tetikleyici olduğu için önemsiz; (b) iki kenar yüzünden nokta sayısı ikiye katlanır, prefab override'ı büyür; (c) `SpikePath.CleanupDelayed` override temizliği `PolygonCollider2D` için uyarlanmalı; (d) dar yayda bandın iç kenarı katlanırsa Unity parçaları sessizce atabilir: bant `InnerSpikeHeight` sınırına uymalı, EditMode testi küçük yarıçapta bandın kendini kesmediğini ve `shapeCount > 0` olduğunu doğrular.

### 6.4 Editör

- Menü `GameObject > RockTheGame > Diken Yolu (Duvar)`: sahne görünümünde seçili hücrenin en yakın yüzünü alır; Tilemap'i otomatik bulur (odanın `Ground`'u).
- Sahnede iki tutamaç: başlangıç ve bitiş, dış hat üstünde kayar ve 0.5 birime yapışır. Köşeye yaklaşınca köşeye çekilir.
- "Duvara yeniden otur" düğmesi: karo değiştiyse yolu yeniden çıkarır.
- Gizmo: öldürme bandı (bugünkü gibi kırmızı) ve uçta 1 birimden kısa çıplak yüz kalırsa sarı uyarı işareti.

### 6.5 Denetim

`RoomAudit`'e kural (SZ7, 17 Aralık 2026, `DikenCebi`): **diken ucu yanında küçük güvenli alan.** Her etkin diken yolunun öldürme bandı çevresinde (collider sınır kutusu + 1.5) 1×1 oyuncu kutusu 0.1 ızgarada taranır. Konum "güvenli" sayılır: Death katmanındaki hiçbir collider'a değmiyor, hiçbir katıyla (Ground) iç içe değil ve kutu Ground'a (basma için tek yönlü platform da) ya da yan yüzden 0.05 içinde Ground'a değiyor. Güvenli konumlar türe göre (basma / sol / sağ tutunma) 8 komşulu bileşenlere ayrılır. **Uyarı:** bileşenin uzanımı (kutu merkezlerinin yüz boyunca açıklığı) **2 karodan kısa** (planın ilk "1 karo"su TASKS.md ölçütüyle 2'ye çıkarıldı), bir diken bandına kutu kenarından **0.6** içinde ve bileşen tarama bölgesinin kenarına dayanmıyor (dayanan alan bölge dışına sürer: normal zemin). Saf kısım `RoomAuditRules.FindPockets` (EditMode testli, `SpikePocketRulesTests`), fizik sorgusu `SpikePocketScan`. Temas kutuları yüzün uçlarından 0.2 kısadır (çokgen yarıçapı yüzünden köşe/tavan teğetleri yan temas sayılmasın); Outlines bileşik collider'da kutu tamamen içerideyken kenara değmediği için "iç içe" testi merkezin dolu bölgede olup olmadığına da bakar. **Elenen ölçüm artefaktları** (oda 24 çekimleriyle belirlendi, bkz. §9): (1) *teğet*: tek yüzlü ve uzanımı 0.2'den kısa (0.0–0.1: kutunun köşesi bir karonun köşesine değiyor, tek ya da iki ızgara konumu); aynı konumda iki yüze birden değen (1 birimlik oyuğa tam oturan) alan muaftır; (2) *kapalı niş*: kutunun durabildiği konumlar (karo ve Death dışında hiçbir şeyle çakışmayan, 4 komşu) bandın 6 birim çevresindeki tarama bölgesinin kenarına ulaşmıyorsa alan duvar ve dikenle çevrili bir boşluktur, oraya ölmeden girilemez (kırılan blok, kapı ve platform kapatıcı sayılmaz: sonradan açılabilirler). Aynı yüzde (aynı tür, yüz koordinatı 0.15 içinde, aralarında en çok 1 birim) uyarı parçaları raporda tek satırdır (`parça` sütunu). Önizleme taraması: `SpikePocketScan.ScanPrefabs(yollar, hepsi)`.

## 7. Görevler

| # | Etiket | Görev | Bağımlılık |
|---|---|---|---|
| SZ1 | #art | **Duvar dikeni görsel mockup'ı** (bitti, 2026-12-17: kullanıcı **K1 · U3 · G1** seçti, ayrıntı 6.2): dış köşe (yelpaze / iki yüz köşede biter / köşe dikeni), uç (tam boy biter / yarım diken / kısa incelme), gövde (yüzeyde ince gövde / gövdesiz, dikenler duvardan çıkar). Oda 24 karosu ve CRT üstünde, `docs/ui-research/spike-surface/preview.html`. Seçim kullanıcıda | — |
| SZ2 | #code | **Karo dış hattı ve yol:** `SpikeSurfaceMath` (dolu hücreden döngüler, iki nokta arası yol, köşe türleri, yapışma); EditMode testleri (tek karo, L, basamak, delikli blok, iki ayrı ada) | — |
| SZ3 | #code | **Duvar şekli bileşende:** `SpikePathShape.Surface`, alanlar, orta çizgi (gövde dışarıda, dış köşe yayı, referans `S`), mesh | SZ2 |
| SZ4 | #code | **Uca kadar öldürme:** Duvar şeklinde `PolygonCollider2D` bant, düz uç, kısaltma yok; gizmo ve `Hedefe otur` yeni collider'ı okur; EditMode testi: kaplanan yüz boyunca her 1×1 kutu konumu banda değer, bant görselin içinde | SZ3 |
| SZ5 | #code | **Shader ve 6.1 uç düzeltmesi:** SZ1 seçimine göre köşe ve uç; gövde karoya taşmaz; açık uçta kanca kuyruğu yok (bütün şekillerde) | SZ1, SZ3 |
| SZ6 | #code | **Duvar editörü:** menü, iki yapışan tutamaç, "Diğer yandan dolaş", "Duvara yeniden otur", kısa çıplak yüz uyarısı | SZ3 |
| SZ7 | #code | **Denetim kuralı:** diken ucu yanında küçük güvenli alan (6.5) | SZ4 |
| SZ8 | #level | **Odaları taşı:** duvara sarılmış kutu/çizgi dikenleri Duvar şekline çevir: oda 24, 25, 2, 4, 4-New, 7 (çizgiler), 8-New, 23 (çizgiler), 30, 31, 32. Node çevresindeki yaylar kalır. Taşımadan önce ve sonra her odanın SZ7 çıktısı | SZ6, SZ7 |
| SZ9 | #test | **Duvar dikeni gamepad testi:** oda 24/25'te köşe ve uçlarda durulabilen yer kaldı mı, okunurluk CRT'de, dikenin dibine sürtünme adil mi; `feel-notlari.md` | SZ8 |

Belge güncellemesi SZ4 ve SZ6 ile birlikte: `docs/systems/hazards.md` (Diken yolu bölümü, "Son kod doğrulaması") ve spec §5.5'e "Duvar şeklinde uç kısaltması yok" notu.

## 8. Açık sorular (kullanıcıya)

1. ~~Köşe, uç ve gövde görünümü~~: K1 · U3 · G1 seçildi (2026-12-17).
2. ~~Uca kadar öldürme hangi şekillerde~~: bütün şekillerde (kullanıcı, 2026-12-17; 6.1).
3. ~~Stil~~: Duvar dikeninde Yumuşak ve Kuvars ikisi de seçilebilir (kullanıcı onayı, 2026-12-17); Kuvars'ta köşe yelpazesi ve U3 incelmesi uygulamada ayrıca denenir.

## 9. SZ7 denetim çıktısı (SZ8 öncesi)

17 Aralık 2026, `feature/spike-duvar`. Prefab'lar `EditorSceneManager.NewPreviewScene`'e örneklendi, bileşik collider geometrisi üretildi, `SpikePath.Rebuild()` çağrıldı (eski `EdgeCollider2D` yerine poligon bant), sonra `SpikePocketScan` ile tarandı; hiçbir şey kaydedilmedi. Uzunluk uzanımdır (kutu merkezlerinin yüz boyunca açıklığı); "parça" aynı yüzde birleştirilen güvenli alan sayısı.

**Artefakt ayıklama (ilk sürüm gürültülüydü: 11 odada 100'den fazla parça, canlı sahnede 50 satır).** Oda 24'ün ilk 4 uyarısı için çekim alındı (`docs/ui-research/spike-surface/shots/sz7-oda24-{1..4}.png`; karo mavi, bant kırmızı, sarı = alanın bir ucundaki 1×1 oyuncu kutusu, camgöbeği = öbür ucu) ve her biri sınıflandırıldı:

| # | Konum | Çekimde görülen | Sınıf |
|---|---|---|---|
| 1 | `SpikePath` basma (−12.3, 7.5), 0.2 | kutu, bandın hemen yanındaki platform köşesine ~0.3 oturuyor | **gerçek (marjinal)**: durulabilir, ulaşılabilir; Duvar şekli köşeyi kapatınca düşer |
| 2 | `SpikePath (3)` sol tutunma (9.5, 1.6), 0.0 | kutu duvar ucunun köşesine 0.1 değiyor, koridor 2 birim geniş | **artefakt: teğet** (tek ızgara) |
| 3 | `SpikePath (3)` sol tutunma (9.5, 16.4), 0.1 | kutu bir karo köşesine teğet | **artefakt: teğet** |
| 4 | `SpikePath (3)` sağ tutunma (3.5, 14.0), 0.8 | kutu duvar ve blok arasında, bandın 0.5 altında; ama bu oda duvar ve dikenle çevrili | **kapalı niş**: bandın 6 birim çevresinde açık alana ulaşan konum yok; ölmeden girilemez |

Kuraldan çıkarılan: teğet ve kapalı niş (yukarıdaki gerekçe). Kuralda kalan oda 24 uyarıları: #1 ve ayrıca (3.5, 16.5) basma 0.6 (kapalı odanın üstündeki, açık alana bağlı korniş; `sz7-oda24-son-uyarilar.png`). Kapalı niş kararı yargıdır: gamepad testinde (SZ9) o odaya başka yoldan girilebiliyor mu bakılmalı.

| Oda | Yol | Tür | Uzunluk | Konum | Parça |
|---|---|---|---|---|---|
| 24 | SpikePath | basma | 0.2 | (-12.3, 7.5) | 1 |
| 24 | SpikePath (3) | basma | 0.6 | (3.5, 16.5) | 1 |
| 25 | SpikePath | basma | 0.2 | (-12.3, 7.5) | 1 |
| 25 | SpikePath (3) | basma | 0.6 | (3.5, 16.5) | 1 |
| 4 | SpikePath | sol tutunma | 0.3 | (276.0, 40.4) | 1 |
| 4 | SpikePath (1) | basma | 0.3 | (279.3, 37.7) | 1 |
| 4 | SpikePath (1) | sağ tutunma | 0.9 | (279.0, 40.5) | 2 |
| 4 | SpikePath (2) | sağ tutunma | 0.3 | (279.0, 42.6) | 1 |
| 4 | SpikePath (2) | basma | 0.3 | (279.3, 43.7) | 1 |
| 4 | SpikePath (2) | sağ tutunma | 1.0 | (279.0, 46.3) | 2 |
| 4-New | SpikePath | sağ tutunma | 0.3 | (217.3, 12.5) | 1 |
| 4-New | SpikePath (1) | sağ tutunma | 0.3 | (229.3, 5.5) | 1 |
| 7 | SpikePath | basma | 3.4 | (392.2, 136.7) | 4 |
| 7 | SpikePath | basma | 0.8 | (395.5, 137.7) | 1 |
| 7 | SpikePath | basma | 0.9 | (396.6, 138.7) | 1 |
| 7 | SpikePath (1) | sol tutunma | 0.4 | (390.0, 144.9) | 1 |
| 7 | SpikePath (3) | sağ tutunma | 0.2 | (375.0, 139.5) | 1 |
| 7 | SpikePath (4) | sol tutunma | 0.5 | (390.0, 145.0) | 1 |
| 8-New | SpikePath | sol tutunma | 0.2 | (472.5, 65.1) | 1 |
| 23 | SpikePath (1) | sağ tutunma | 1.4 | (-3.5, 8.5) | 1 |
| 23 | SpikePath (3) | sol tutunma | 1.0 | (8.9, -9.0) | 1 |
| 30 | SpikePath | basma | 0.2 | (151.7, 27.5) | 1 |
| 30 | SpikePath (1) | sol tutunma | 0.3 | (90.5, 27.3) | 1 |
| 30 | SpikePath (1) | basma | 0.5 | (86.9, 27.5) | 1 |
| 31 | SpikePath | sol tutunma | 1.6 | (174.5, 15.6) | 1 |
| 31 | SpikePath | sağ tutunma | 0.4 | (197.5, 43.4) | 1 |
| 31 | SpikePath (1) | sağ tutunma | 0.9 | (197.5, 49.1) | 1 |
| 32 | SpikePath | sol tutunma | 0.2 | (91.7, -98.7) | 1 |
| 32 | SpikePath | basma | 0.6 | (83.1, -98.4) | 1 |
| 32 | SpikePath | basma | 0.5 | (91.4, -98.4) | 1 |
| 32 | SpikePath (1) | basma | 0.5 | (91.4, -120.4) | 1 |
| 32 | SpikePath (2) | basma | 0.7 | (96.2, -126.4) | 1 |

Oda başına özet ("belirgin" ≥0.4 uzanımlı, "marjinal" 0.2–0.3; ikisi de teğet olmayan alanlardır). **Tahmini gerçek cep = uyarı satırı sayısı**: diğer 8 odanın 28 satırının hepsi kontrol sayfasında (`sz7-kontrol-sayfasi-diger-odalar.png`, sıra yukarıdaki tablo oda 4'ten 32'ye; 24/25 yukarıda) kutunun bir diken bandının ucuna/yanına dikene değmeden oturduğunu gösteriyor; marjinal olanlarda (köşe/basamak ucu) pay sınırda, "gerçek" ile "teğet" arası ince.

| Oda | Uyarı satırı | belirgin (≥0.4) | marjinal (0.2–0.3) | elenen: teğet | elenen: kapalı niş | Tarama |
|---|---|---|---|---|---|---|
| 24 | 2 | 1 | 1 | 7 | 1 | 0.43 sn |
| 25 | 2 | 1 | 1 | 7 | 1 | 0.41 sn |
| 2 | 0 | 0 | 0 | 1 | 0 | 0.07 sn |
| 4 | 6 | 2 | 4 | 7 | 0 | 0.07 sn |
| 4-New | 2 | 0 | 2 | 1 | 0 | 0.07 sn |
| 7 | 6 | 5 | 1 | 5 | 0 | 0.30 sn |
| 8-New | 1 | 0 | 1 | 2 | 0 | 0.05 sn |
| 23 | 2 | 2 | 0 | 9 | 0 | 0.42 sn |
| 30 | 3 | 1 | 2 | 2 | 0 | 0.06 sn |
| 31 | 3 | 3 | 0 | 1 | 0 | 0.52 sn |
| 32 | 5 | 4 | 1 | 0 | 0 | 0.09 sn |
| **Toplam** | **32** | 19 | 13 | 42 | 2 | |


**Oda 24 ve SZ4.** SZ4 oturumunun "mevcut yollarda 0" sonucu geçici betikle alınmıştı ve ölçütleri yazılı değil. Bu kural artefaktlar ayıklandıktan sonra oda 24'te 2 satır buluyor (biri marjinal basma köşesi, biri açık alana bağlı korniş); SZ4'ün baktığı uç boşlukları (eski 9) kapanmış. Kalan fark SZ4'ün 0.6'yı kutu kenarından değil bant noktasından ölçmesi ve her tür temasa ayrı eşik koymasından kaynaklanıyor olabilir; kesin doğrulanmadı.

**Kasıtlı cep denemesi (önizleme, kaydedilmedi).** Oda 24'te dikey `SpikePath` (Line, x = −33, duvar boyunca aşağı iner, zemin köşesinde biter) transform'u çizgi yönünde kaydırıldı: bant zemin köşesine 1.5 kala bitince uyarı veriyor ("sol tutunma, (−32.5, −9.1), uzunluk 0.6"); 1.0 ve 0.5 kala vermiyor çünkü 1×1 kutu boşluğa sığmıyor (yüz köşesinden 0.5 kala biten bir bantta oyuncu zaten duramaz; kural tam bunu ölçüyor). Oda 23'te çizgi dikenlerinin `lineLength`'i kısaltıldı: `SpikePath (2)` toplam 1.5 kısalmada uyarı veriyor (sağ tutunma, (5.1, −9.4), 0.3) ve kısaldıkça uzuyor (2: 0.6, 3: 1.0). **−1 kısalma artık uyarı vermiyor**: ilk sürümdeki o uyarı 0.1'lik teğet artefaktıydı (tek ızgara). Değerler geri alındı.

**Canlı sahne.** `ValidateScene` etkin yollar için 19 `DikenCebi` satırı veriyor (ilk sürümde 50), 2.3 sn.

**Bilinen eksikler.** Kapalı niş kararı flood fill ile (1×1 kutu, 0.1 adım, 6 birim pay) verilir; bandın 6 birimden uzağında kalan bir kapı sonucu değiştirebilir. "Gerçek cep" tahmini çekimlere bakan göz kararıdır, gamepad testi değildir. Uyuyan odadaki yollar menü taramasında atlanır; prefab taraması her yolu tarar.

## 10. SZ8 sonrası: odalar Duvar şekline taşındı

17 Aralık 2026, `feature/spike-duvar`. Prefab'lar `PrefabUtility.LoadPrefabContents` ile değiştirildi (her yol: `shape = Surface`, `surfaceTilemap = Ground`, `coreThickness = 0.16`, dönüş sıfırlandı, uçlar 0.5 ızgarasına yapışık), `Rebuild`, `SaveAsPrefabAsset`. Yardımcı betik: `docs/ui-research/spike-surface/Sz8Tool.cs.txt` (`Analyze`: eski yolun dış hatta izdüşümü ve uçtan sonraki çıplak yüz; `Convert`: dönüştür; `Shot`: önce/sonra çekimi; Editor klasörüne kopyalanıp derlenir). "Önce" çekimleri ve taraması `git show HEAD:` kopyasından, "sonra" olanlar kayıtlı prefab'dan alındı (`shots/sz8-<oda>[-n]-once.png` / `-sonra.png`; `.gitignore` altında, yerelde). SZ7 sayıları `SpikePocketScan.ScanPrefabs` (uyarı satırı; teğet ve kapalı niş elenmiş).

**Uç kuralı.** Eski ucun yanındaki çıplak yüz 2 birimden kısaysa (SZ7 uyarısı, ya da ucun köşede bitip sonraki yüzün 1 birimlik girinti/basamak olması) uç köşeye ya da cep kapanana dek uzatıldı; aksi halde uç eski yerinde (0.5'e yapışık). `coreThickness` yalnız eski değeri 0.16'dan farklı olan yollarda 0.16'ya indi (G1: oda 24'te 0.91, oda 2'de 0, oda 7'de 0.5 gibi); `spikeHeight`, `spacing`, stil, renk, `DeathZone` ve isimler aynı.

| Oda | Değişen yollar | Değişmeyen | Uç değişikliği | SZ7 önce → sonra |
|---|---|---|---|---|
| 24 | 6: `SpikePath` (sütun), `(1)`, `(2)` (sütun tepesi), `(3)` (ada), `(4)` (kutular), `SpikePath` (sol çizgi) | yok | `SpikePath` sütunun sol basamak üstüne +1; `(1)` başı +1.5 köşeye; `(3)` sonu +1.5 köşeye | 2 → 0 |
| 25 | 24'ün varyantı: miras alır (prefab değişmedi) | yok | 24 ile aynı | 2 → 0 |
| 2 | `SpikePath`, `(1)`: iki yüzen sütun, kapalı döngü | `(2)` (spikeHeight 0, iki platform arası kalın çekirdek) | yok | 0 → 0 |
| 4 | 3 çizgi: üç girintinin arka yüzü | yok | üçü de girinti tavan ve tabanıyla (1 birimlik yüzler) 3 → 5 birim | 6 → 1 |
| 4-New | 3: iki sütun yüzü çizgisi, bir blok tepesi çizgisi | yok | iki sütun çizgisi +0.5 köşeye | 2 → 0 |
| 7 | 4: tavan çizgisi, sütun kutusu `(4)`, zemin çizgisi `(1)`, sol blok çizgisi `(3)` | 4 yay: iki `Circle (1)` altı (bowl halkası, node yayı), `(2)`, `(5)` (basamak yayları) | `(4)` +0.5 köşeye; `(1)` +1; `(3)` 4 → 8 birim (üç 1 birimlik basamak yüzü) | 6 → 4 |
| 8-New | 2 kutu (sütun tepesi ve iki yüz) | yok | yok | 1 → 0 |
| 23 | 1: `SpikePath (4)` (x = −2 duvarı, iki taraflı çizgi) | 4 `Circle` yayı, 5 havada asılı çizgi | +1 iç köşeye | 2 → 2 |
| 30 | 2 kutu (L biçimli) | yok | `(1)` alt ucu duvarda +1 | 3 → 0 |
| 31 | 2 büyük içe bakan kutu | yok | `SpikePath` başı +2 (basamak üstü), sonu +1.5; `(1)` başı +1 | 3 → 0 |
| 32 | 3: sütun tepesi kutusu, iki girinti çizgisi | yok | iki çizgi girinti tavan ve tabanıyla +2 | 5 → 0 |
| **Toplam** | 24 yol (25 odada 6 miras) | | | **32 → 7** |

Oda 24 / 25 önce sayısı plan §9'dan (ben HEAD'i ayrıca taramadım, 25 zaten 24'ün üstüne kurulu); öbür odaların önce sayıları HEAD kopyasının taramasıyla §9 ile aynı çıktı.

**Kalan 7 uyarı ve nedeni.** Oda 7 (4): üç satır bowl halkası yayından (`Circle (1)/SpikePath`, dairesel yerçekimi halkası, yarıçap 8; zemini yüz yüz izlemez), bir satır `Circle (1)/SpikePath (1)` node yayından; hepsi bilerek değişmedi. Oda 23 (2): ikisi de değişmeyen yollardan (`Circle (1)` halkasının duvara yakın ucu, ortadaki havada asılı dikey çizginin yanı). Oda 4 (1): iki girinti arasındaki 3 birimlik duvar parçası, marjinal (0.2), kasıtlı çıplak yüz (2 birimden kısa değil).

**Canlı sahne `RoomAudit`.** `ValidateScene` önce 25 satır (4 `AnaYolKopuk` bilgi, 2 `Çakışma`, 19 `DikenCebi`), sonra 21 (aynı 4 + 2, 15 `DikenCebi`): yalnız `DikenCebi` değişti, başka kural satırı eklenmedi. Açık sahne bütün odaları kapsamaz; tam sayı prefab taraması olan 32 → 7'dir.

**Testler.** Derleme temiz, EditMode 1694/1694, PlayMode 355/356 (kırmızı: `RoomTrackerTests.MarkerNoTransition_BlocksTransition`, branch'te önceden kırmızıydı, diken değişikliğinden değil).

**SZ9'da özellikle bakılacaklar.** (1) Oda 4: girinti tabanları (1 birimlik duran yerler) artık dikenli; girintiler arası tek dinlenme yeri 3 birimlik duvar parçaları, geçiş adil mi. (2) Oda 7: sol blok basamakları (8 birim yol) ve eski yaylarla yeni Duvar yollarının buluştuğu yerler (`(3)` / `(2)` yayı, zemin çizgisi riser'ı). (3) Oda 24: sağ odadaki `(4)` (spacing 2) ve `(1)` ucunun tavana dayandığı yer. (4) Oda 24'te gövde 0.91 → 0.16: eski kalın gövde yüzeyden ~1 birim dışarı öldürüyordu, yeni bant gövde + diken × killFraction (spikeHeight 0.55 ile Yumuşak'ta yüzeyden ~0.4); geçit boşluğu genişledi, sıkı geçitlerde oyun hissi değişir. (5) Oda 31 arenanın dört köşesi ve sağ duvar başı (basamak üstü uzatmaları). (6) Oda 23 `SpikePath (4)` iki taraflı çizgiydi, artık yalnız dışa (oda tarafına) dikenli.

