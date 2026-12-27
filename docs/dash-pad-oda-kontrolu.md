# Dash'li pad: oda kestirme kontrolü (DP5)

*2026-12-26 · Plan: [`dash-pad-plani.md`](dash-pad-plani.md) · Hiçbir oda, prefab, sahne, script ya da ayar değiştirilmedi.*

## Sonuç

20 oda: **16 temiz, 3 kestirme var (7, 14, 23), 1 emin değilim (75).**

"Temiz" şu demek: yapılan benzetimde dash'li fırlatma, odadaki pad'lerin normal fırlatmasıyla (ardından dash, duvar tırmanma, duvar zıplaması dahil) ulaşılamayan bir zemin, yıldız, anahtar, checkpoint ya da node açmadı. Oynanarak denenmedi.

**Kullanıcı kararı (2026-12-26):** bulunanların hiçbiri sorun değil; bu kontrol yüzünden oda değişikliği yapılmayacak. Oda 14 ayrıca yeniden tasarlanacağı için oradaki kestirme de kalmayacak (yeni tasarımda dash'li pad yolu yeniden bakılmalı).

## Nasıl ölçüldü

- Geometri prefablardan `LoadPrefabContents` ile okundu (Ground karoları, katı collider'lar, tek yönlü platformlar, sabit ölüm alanları, pad algılama şekli ve yönü).
- Hareket oyunun kurallarıyla ayrı bir benzetimde yeniden yazıldı (değerler `PlayerStats.asset`; üç dash'li pad değeri asset'e henüz yazılmadığı için koddaki varsayılan 1,25). Düz pad tepesi: **normal 12,0, dash'li 16,6 birim** (60 Hz fizik adımı; plandaki 12,3 / 16,9 50 Hz mockup değeri).
- Her pad'den normal ve dash'li fırlatma; sonrasında stick (sol, boş, sağ, aşağı), 8 yönlü tek dash, duvara tutunma ve tırmanma, duvar zıplaması, wallbounce. Arama inişte durur.
- Karşılaştırma: dash'li ulaşım eksi odadaki **bütün** pad'lerin normal ulaşımı. Zincirli odalarda ayrıca pad'den pad'e ulaşım.
- Pad'e dash atacak yer: her pad'de en az bir uygun yönde (aşağı, çapraz, yan pad'de yatay) 1,5 birim ya da fazla boş yol var. Dash hakkını pad yeniliyor.

**Modellenmeyenler:** kanca ile salınım ve çift kanca, sapan, peri, hareketli tehlikeler (yok sayıldı), hareketli platformlar (başlangıç yerinde; oda 12'nin pad'leri birkaç konumdan örneklendi), kırılan bloklar (kırılmaz sayıldı), takas blokları, yerçekimi alanları, super/hyper (yer ister), tam köşe düzeltme. Arama durumları kaba gruplandığı için **"ulaşılamadı" kesin kanıt değildir**; dar pencereli bir yol kaçmış olabilir. Node'lu odalarda (12, 13, 16, 20, 21, 23) dash'li zıplama yeni bir node açmadı; salınım hız tavanı 34 olduğu ve normal fırlatma (36) bunu zaten geçtiği için salınımın belirgin değişmesi beklenmez, ama ölçülmedi.

## Hangi sürümler

`NewScene` ve `OyunSirasi` sahnelerindeki prefab örneklerine göre pad'li sürümler: **7-New, 11, 12, 23 Variant**. Pad'siz ötekiler: 7 ve 11/12'nin `-New` sürümleri (sahnede, pad yok), `RoomNew-23 Variant 1` (iki sahnede de yok). `RoomNew-84` iki sahnede de yok. `RoomNew-GravityTest` `Assets/Prefab/New/Room/Test/` altında, yalnız `TestRooms` sahnesinde. 21 yalnız `NewScene`'de. 71–76 yalnız `OyunSirasi`'nda. 96–99 dahil yeni odalarda pad yok; listeye eklenen olmadı.

## Oda tablosu

"En yüksek" = fırlatmadan sonra (tırmanma dahil) oyuncu merkezinin ulaştığı y, oda merkezine göre, normal / dash'li.

| Oda | Pad | En yüksek n / d | Karar | Gerekçe |
|---|---|---|---|---|
| 7-New | 6 üçgen | 43,1 / 45,7 | **kestirme var** | 5. pad'den doğrudan 2. checkpoint (6. pad atlanıyor); aşağıda |
| 11 | 3 düz + 1 eğik (303°) | 29,8 / 29,8 | temiz | Yeni yüzey ya da hedef yok |
| 12 | 1 gidip gelen + 4 akan | 29,2 / 29,2 | temiz | Yeni yüzey ya da hedef yok; pad'ler birkaç konumdan örneklendi |
| 13 | 1 düz | 19,0 / 19,0 | temiz | Üst çıkış (14) normalde de var |
| 14 | 2 düz + 2 eğik (±45°) | 2,5 / 2,5 | **kestirme var** (küçük) | 45° pad'den 4. yıldız parçası; aşağıda |
| 15 | 3 düz | 16,5 / 16,5 | temiz | Tavan sınırlıyor |
| 16 | 2 düz (1,3×) | 9,5 / 9,5 | temiz | Tavan/geometri sınırlıyor |
| 20 | 1 düz (0,5×) | 56,5 / 56,5 | temiz | Pad oda sınırının 1 birim solunda, sol duvar çıkıntısında; anahtarlar ve node'lar aynı |
| 21 | 1 düz + deneme üçgen ve daire | 28,5 / 28,5 | temiz | Deneme bölümündeki iki pad x 175–184'teki bir çıkıntıya artık ulaşıyor; orada hedef yok |
| 22 | 2 düz | 10,5 / 10,5 | temiz | Tavan dikenli; güçlü zıplama da aynı yere varıyor |
| 23 | 1 daire + 1 üçgen | 19,9 / 19,5 | **kestirme var** (küçük) | Daire pad'den doğrudan yıldız parçası; aşağıda |
| 54 | 2 düz | 16,7 / 17,2 | temiz (kolaylaşıyor) | 2. pad'den sağ bloğun üstüne normalde dash gerekiyor (0,48 sn), dash'lide yalnız stick yetiyor. Yol aynı, ama dash pres için elde kalıyor. Presler modellenmedi |
| 71 | 1 üçgen | 4,0 / 4,0 | temiz | Daha sağa uçuyor, indiği yüzeyler aynı |
| 72 | 1 düz | −0,4 / −0,4 | temiz | Tavan 7,8'de kesiyor |
| 73 | 1 düz + 2 üçgen | 15,0 / 15,0 | temiz | Anahtar, yıldız, checkpoint kümeleri aynı |
| 74 | 4 üçgen | 18,5 / 18,5 | temiz | Bütün pad'ler birbirine normalde de ulaşıyor |
| 75 | 4 üçgen | 9,5 / 9,5 | **emin değilim** | 1. pad'den 3. pad'e (2. pad atlanarak) yalnız dash'lide yol bulundu; aşağıda |
| 76 | 1 düz | −6,5 / −6,5 | temiz | Tavan 1,6 birimde kesiyor |
| 84 | 7 daire | 26,5 / 26,5 | temiz | Anahtar, yıldız, yüzey kümeleri aynı. Sahnelerde yok |
| GravityTest | 1 ters (180°) | ölçüm yok | temiz | Pad tavanda, altında yaklaşık 7,7 birim; 12 birimlik normal zıplama da zemine varıyor. Geometriden, benzetim koşulmadı |

## Kestirmeler

Pad numaraları aşağıdan yukarı; koordinatlar odanın prefab koordinatı. Tuş dizileri benzetimin bulduğu **bir** yol; kusursuz zamanlama varsayar.

### Oda 7-New: 5. pad'den 2. checkpoint

- **Atlanan:** 6. pad (−7,9; 28,1). İstenen yol 5. pad (−22,9; 22,1) → 6. pad → checkpoint (14; 29,5). Normal fırlatmayla 5. pad'den checkpoint'e yol bulunamadı.
- **Yol (2,3 sn):** 5. pad'e dash → sağa uç → x ≈ −6'daki küçük mavi bloğun sağ yüzüne (y 27–28) tutun → tırmanma zıplaması → x ≈ 4,6'da sağ yukarı dash → checkpoint zemini.
- **Kolaylık:** orta-zor. 1 birimlik yüze tutunmak gerekiyor.
- **En küçük değişiklik (denenmedi):** o yüze (x = −6, y 27–28) görünür diken.
- **Ayrıca, daha şüpheli:** 3. pad'den (7,9; 9,1) doğrudan 5. pad'e (4. pad atlanıyor): sola uç, 4. pad'in (−9,1; 14,1) eğik yüzünün dibinden pad'e değmeden duvar zıplaması, sol yukarı dash. Pay yaklaşık 0,4 birim; benzetimin raster hassasiyeti (0,1) bu kadar dar bir temas için yeterli değil. Oyunda denenmeli.

### Oda 14: 45° pad'den 4. parça

*Eski yerleşim. Oda 2026-12-26'da değişti (üçgen pad'ler, dikenli duvar, yeni parça yerleri: [`oda-verisi/14-ucgen-sekmesi.json`](oda-verisi/14-ucgen-sekmesi.json)); bu bulgu artık geçerli değil.*

- **Atlanan:** 4. parça (−9; −1,2) normalde karşıdaki 315° pad'den (3,3; −12,4) alınıyor; dash'lide 45° pad'den (16,4; −12,6) da alınıyor. 3. ve 4. parça için iki pad kullanmaya gerek azalıyor.
- **Yol (1 sn):** fırlat → stick sol → x ≈ −4'te sol yukarı dash.
- **Kolaylık:** kolay. Zararsız ya da hoş bir ödül olabilir.
- **En küçük değişiklik (denenmedi):** 4. parçayı 1 birim sola/yukarı almak.

### Oda 23: daire pad'den yıldız parçası

- **Atlanan:** parça (18,8; −5,7) normalde üçgen pad'den (−1; 5) alınıyor; dash'lide daire pad'den (7; −9) doğrudan.
- **Yol (1,4 sn):** daire pad'e dash → yükselirken (y ≈ 8) sağ yukarı dash → dikenlerin üstünden aşıp parçaya in.
- **Kolaylık:** kolay-orta.
- **En küçük değişiklik (denenmedi):** parçayı 1–2 birim aşağı almak, ya da böyle bırakmak.

## Emin olunmayan: oda 75

1. pad'den (48; −7) 3. pad'e (−11; −7) dash'lide 6,4 sn'lik bir yol bulundu: orta adaların yüzlerinde art arda tutunma ve tırmanma zıplaması, sonunda sola dash. 2. pad (16; −7) atlanıyor. Normal fırlatmayla bulunamadı.

Emin olmama nedeni: oda kırılan bloklara dayanıyor ve benzetim onları kırılmaz saydı; yol çok uzun ve kesin zamanlama istiyor. Oyunda büyük olasılıkla pratik değil, ama **denenmeden temiz denemez**. Denenecek şey: 1. pad'e dash'le girip hiç 2. pad'e değmeden 3. pad'e varılıyor mu.

## Yeni tehlike

Güçlü zıplama hiçbir pad'de oyuncuyu kaçınılmaz ölüme götürmüyor: stick sabit tutulunca ölen fırlatma noktaları tam tuşla (dash, tırmanma) bir yere inebiliyor. Dash atmak da oyuncunun seçimi. Ama stick'i sabit tutup dash'li fırlayınca, normalde güvenli inen şu durumlar artık ölüyor:

| Oda | Pad | Ne oluyor |
|---|---|---|
| 7-New | 4. (−9,1; 14,1), stick sağ | En alttaki asite düşüyor |
| 7-New | 6. (−7,9; 28,1), stick sol | (−4,6; 13) civarındaki dikene |
| 11 | ortadaki düz (1; −15) stick sağ; eğik (−12; −13) | Dikene |
| 23 | üçgen (−1; 5) | (25,8; 4) ve (10; 14,5) civarındaki dikenlere |
| 75 | 1. (48; −7), stick sol | (19; −10) civarında asite |
| 84 | birkaç daire pad | Alttaki asite |

12, 74 ve 76'da tek tük aynı türden nokta var. 7-New'un 3. pad'i, 13, 54 ve 73'ün üçgen pad'leri ise dash'lide **daha güvenli**.
