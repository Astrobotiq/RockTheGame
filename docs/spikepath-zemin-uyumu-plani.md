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

`RoomAudit`'e kural (SZ7, 17 Aralık 2026, `DikenCebi`): **diken ucu yanında küçük güvenli alan.** Her etkin diken yolunun öldürme bandı çevresinde (collider sınır kutusu + 1.5) 1×1 oyuncu kutusu 0.1 ızgarada taranır. Konum "güvenli" sayılır: Death katmanındaki hiçbir collider'a değmiyor, hiçbir katıyla (Ground) iç içe değil ve kutu Ground'a (basma için tek yönlü platform da) ya da yan yüzden 0.05 içinde Ground'a değiyor. Güvenli konumlar türe göre (basma / sol / sağ tutunma) 8 komşulu bileşenlere ayrılır. **Uyarı:** bileşenin uzanımı (kutu merkezlerinin yüz boyunca açıklığı) **2 karodan kısa** (planın ilk "1 karo"su TASKS.md ölçütüyle 2'ye çıkarıldı), bir diken bandına kutu kenarından **0.6** içinde ve bileşen tarama bölgesinin kenarına dayanmıyor (dayanan alan bölge dışına sürer: normal zemin). Saf kısım `RoomAuditRules.FindPockets` (EditMode testli, `SpikePocketRulesTests`), fizik sorgusu `SpikePocketScan`. Temas kutuları yüzün uçlarından 0.2 kısadır (çokgen yarıçapı yüzünden köşe/tavan teğetleri yan temas sayılmasın); Outlines bileşik collider'da kutu tamamen içerideyken kenara değmediği için "iç içe" testi merkezin dolu bölgede olup olmadığına da bakar. Uyarı satırı: oda, yol adı, konum, tür, uzunluk. Önizleme taraması: `SpikePocketScan.ScanPrefabs(yollar, hepsi)`.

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

17 Aralık 2026, `feature/spike-duvar`. Prefab'lar `EditorSceneManager.NewPreviewScene`'e örneklendi, bileşik collider geometrisi üretildi, `SpikePath.Rebuild()` çağrıldı (eski `EdgeCollider2D` yerine poligon bant), sonra `SpikePocketScan` ile tarandı; hiçbir şey kaydedilmedi. "Parça" bağlı güvenli alan sayısıdır (aynı duvarda bantla bölünmüş parçalar ayrı sayılır); uzunluk uzanımdır, 0.0 tek ızgara konumu demektir.

| Oda | Yol | Tür | Parça | En uzun (birim) | Konum (x, y) aralığı |
|---|---|---|---|---|---|
| 24 | SpikePath | basma | 1 | 0.2 | (-12.3..-12.3, 7.5..7.5) |
| 24 | SpikePath (3) | sol tutunma | 2 | 0.1 | (9.5..9.5, 1.6..16.4) |
| 24 | SpikePath (3) | sağ tutunma | 1 | 0.8 | (3.5..3.5, 14.0..14.0) |
| 25 | SpikePath | basma | 1 | 0.2 | (-12.3..-12.3, 7.5..7.5) |
| 25 | SpikePath (3) | sol tutunma | 2 | 0.1 | (9.5..9.5, 1.6..16.4) |
| 25 | SpikePath (3) | sağ tutunma | 1 | 0.8 | (3.5..3.5, 14.0..14.0) |
| 2 | SpikePath (1) | basma | 1 | 0.0 | (202.1..202.1, 5.7..5.7) |
| 4 | SpikePath | sol tutunma | 5 | 0.3 | (276.0..276.0, 39.3..43.7) |
| 4 | SpikePath (1) | basma | 1 | 0.3 | (279.3..279.3, 37.7..37.7) |
| 4 | SpikePath (1) | sağ tutunma | 5 | 0.5 | (279.0..279.0, 36.6..40.9) |
| 4 | SpikePath (2) | basma | 1 | 0.3 | (279.3..279.3, 43.7..43.7) |
| 4 | SpikePath (2) | sağ tutunma | 4 | 0.5 | (279.0..279.0, 42.6..47.3) |
| 4-New | SpikePath | sağ tutunma | 1 | 0.3 | (217.3..217.3, 12.5..12.5) |
| 4-New | SpikePath (1) | sağ tutunma | 1 | 0.3 | (229.3..229.3, 5.5..5.5) |
| 4-New | SpikePath (3) | basma | 1 | 0.0 | (248.4..248.4, 4.8..4.8) |
| 7 | SpikePath | basma | 10 | 0.9 | (390.1..396.6, 136.7..138.7) |
| 7 | SpikePath (1) | sol tutunma | 1 | 0.4 | (390.0..390.0, 144.9..144.9) |
| 7 | SpikePath (3) | sağ tutunma | 2 | 0.2 | (375.0..375.0, 139.2..139.5) |
| 7 | SpikePath (4) | sol tutunma | 1 | 0.5 | (390.0..390.0, 145.0..145.0) |
| 8-New | SpikePath | sol tutunma | 3 | 0.3 | (472.5..472.5, 64.7..65.2) |
| 23 | SpikePath (1) | sağ tutunma | 2 | 1.4 | (-3.5..-3.5, 3.7..8.5) |
| 23 | SpikePath (2) | sağ tutunma | 4 | 0.0 | (5.2..5.3, -10.1..-7.9) |
| 23 | SpikePath (3) | sol tutunma | 5 | 1.0 | (8.7..8.9, -10.1..-7.9) |
| 30 | SpikePath | basma | 1 | 0.2 | (151.7..151.7, 27.5..27.5) |
| 30 | SpikePath | sağ tutunma | 1 | 0.0 | (151.5..151.5, 27.3..27.3) |
| 30 | SpikePath (1) | basma | 1 | 0.5 | (86.9..86.9, 27.5..27.5) |
| 30 | SpikePath (1) | sol tutunma | 1 | 0.3 | (90.5..90.5, 27.3..27.3) |
| 30 | SpikePath (1) | sağ tutunma | 1 | 0.0 | (86.5..86.5, 26.0..26.0) |
| 31 | SpikePath | sol tutunma | 1 | 1.6 | (174.5..174.5, 15.6..15.6) |
| 31 | SpikePath | sağ tutunma | 2 | 0.4 | (197.5..197.5, 43.0..43.4) |
| 31 | SpikePath (1) | sağ tutunma | 1 | 0.9 | (197.5..197.5, 49.1..49.1) |
| 32 | SpikePath | basma | 2 | 0.6 | (83.1..91.4, -98.4..-98.4) |
| 32 | SpikePath | sol tutunma | 1 | 0.2 | (91.7..91.7, -98.7..-98.7) |
| 32 | SpikePath (1) | basma | 1 | 0.5 | (91.4..91.4, -120.4..-120.4) |
| 32 | SpikePath (2) | basma | 1 | 0.7 | (96.2..96.2, -126.4..-126.4) |

Oda başına tarama süresi (yol sayısı, uyarı parçası, süre):

| Oda | Yol sayısı | Uyarı (parça) | Tarama süresi |
|---|---|---|---|
| 24 | 6 | 4 | 0.17 sn |
| 25 | 6 | 4 | 0.18 sn |
| 2 | 3 | 1 | 0.03 sn |
| 4 | 3 | 16 | 0.02 sn |
| 4-New | 3 | 3 | 0.02 sn |
| 7 | 8 | 14 | 0.10 sn |
| 8-New | 2 | 3 | 0.03 sn |
| 23 | 10 | 11 | 0.15 sn |
| 30 | 2 | 5 | 0.02 sn |
| 31 | 2 | 4 | 0.34 sn |
| 32 | 3 | 5 | 0.03 sn |

**Oda 24 tutarlılığı.** SZ4 oturumu "mevcut yollarda 0" demişti; bu kural oda 24'te 4 parça (2 yolda) buluyor: `SpikePath` (−12.3, 7.5) basma 0.2; `SpikePath (3)` sol tutunma (9.5, 1.6) ve (9.5, 16.4) 0.0–0.1, sağ tutunma (3.5, 14.0) 0.8. SZ4'ün taraması geçici betikti ve ölçütleri yazılı değil; fark büyük olasılıkla ölçütten: bu kural bandı kutu kenarından 0.6 (her yönde) yakınlıkla arıyor, temas için yüzün 0.05 içini yetiyor sayıyor ve tek ızgara konumlarını da sayıyor. Bulunanlar uç boşluğu değil gerçek niş/korniş konumları (ör. (3.5, 14.0): bandın öbür yüzündeki duvara bitişik 1 birimlik oyuk); SZ4'ün ölçtüğü uç boşlukları (eski 9) kapanmış. Fark kesin doğrulanmadı. Oda 25 aynı sonucu veriyor (aynı yerleşim).

**Kasıtlı cep denemesi.** Oda 23 önizlemesinde çizgi dikenlerinin `lineLength`'i 1 birim kısaltıldı (her uç 0.5 içeri): `SpikePath (2)` 4 → 5 uyarı, yeni satır: "SpikePath (2): diken ucunda küçük güvenli alan (sağ tutunma), konum (5.1, -9.5), uzunluk 0.1". Değer geri alındı.

**Bilinen eksikler.** "Güvenli" konumun erişilebilir olup olmadığına bakılmaz (kapalı nişler de sayılır). Uyuyan (etkin olmayan) odadaki yollar menü taramasında atlanır; prefab taraması her yolu tarar. Hareketli platform ve kırılan blokların sahnedeki konumu kullanılır.
