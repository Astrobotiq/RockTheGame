# Yerçekimi node'u + yerçekimi alanı: v4 tasarım brifi (2026-12-02)

## Kullanıcının isteği

Gravity node'u ve gravity alanının görünüşü beğenilmiyor. Daha önceki araştırmalar (`docs/ui-research/gravity-alani/` v1, v2, v3) **kesinlikle beğenilmedi: onları açma, onlardan yola çıkma.** Oyuna uygun, ama oyundaki diğer öğelerin ayağına basmayan (onların tasarımını ya da öğelerini çalmayan) yeni bir tasarım isteniyor.

**Web sayfası değil, oyun yapıyoruz.** Hedef: oyuncuyu bilgilendirmek, ama oynanışın önüne geçmeden. Görsel bir "arayüz" ya da "tabela" değil, dünyanın bir parçası gibi davranmalı; göz ucuyla okunmalı, oyuncunun dikkatini çalmamalı.

## Ne tasarlanıyor (ikisi birlikte, aynı dilin iki parçası)

Ayrıntı: `docs/systems/gravity.md` (oku).

**1. Yerçekimi alanı (GravityZone).** Odada dikdörtgen bölge. İçindeyken oyuncunun yerçekimi bölgenin yönündedir (aşağı ya da yukarı; yalnızca bu ikisi). Yukarıysa oyuncu tavanda yürür. Kamera dönmez. İki kullanım:
- **Kısmi bölge:** odanın bir parçası, çoğu zaman bir kenarı açık; oyuncu sınırdan girip çıkar. Burada **sınır** çok önemli: oyuncu nerede yönün döneceğini önceden görmeli.
- **Oda kaplayan bölge:** bütün oda; yönü bir node ile çevrilir. Burada sınır önemsiz, **o anki yön** ve **çevrilme anı** önemli.

**2. Yerçekimi node'u (Node-GravityFlip).** Kancayla tutunulan bir node. Etrafında tam bir tur (360°) dönülünce oda kaplayan bölge çevrilir (aşağı↔yukarı), aynı tutunuşta bir kez. Bugün diğer "tam tur" node'uyla aynı görünüyor + bir ilerleme halkası. Node'un işi:
- Uzaktan "bu node yerçekimini çevirir" demesi (diğer node'lardan ayrılması), ama yine de "kancayla tutunulur" okunması.
- Tur ilerlemesini göstermesi (oyuncu sallanırken ne kadar kaldığını hissetmeli).
- Turu tamamlayınca çevrilmeyi tetiklemesi: node ile alan **aynı anda, aynı dilde** cevap vermeli (sebep → sonuç okunmalı).

Görselin okutması gereken bilgiler, önem sırasıyla:
1. Şu an yerçekimi ne yönde? (şekil/hareketle; yalnızca renk değil, renk körlüğü)
2. Alanın sınırı nerede? (kısmi bölgede)
3. Çevrilme anı (node ile oluyorsa)
4. Node'da tur ilerlemesi ve "bu node çevirir" kimliği

## Oyunun bugünkü görünüşü

Güncel oyun içi çekim: `docs/ui-research/kapi/oyun-ici-oda8.png` (mutlaka bak).
- Arka plan: kırık beyaz zemin (~`#F4EEDC`), üstünde soluk, ince çizgili titrek geometrik şekiller (kare, üçgen, daire kontur), küçük pastel kare serpintileri, dama kümeleri. Shader, kameranın çocuğu. Not: arka plan oyun bilgisi taşımaz.
- Zemin/duvar: turuncu doku (`#E9A06B` civarı), yürünen yüzeyde dalgalı pembe krema şeridi (`#F04FB0`), koyu ince kontur.
- Oyuncu: pembe `#FF51DE`, gözlü yuvarlak gövde, iki uzayan kol. **Pembe = oyuncu.**
- Normal node: gökkuşağı eşmerkezli halkalar (teal, zeytin, sarı, kırmızı, krem), ortada sarı disk. Büyük olanı odaya hakim.
- CRT filtresi: oyun ~480×360'ta render edilir, tarama çizgisi ve vinyet var. Oyun kamerası ortho ≥12: **1 dünya birimi ≈ 15 CRT pikseli.** Oyuncu ~1 birim. 1 px çizgi ve küçük yazı CRT'de kaybolur.
- Palet kaynağı: `docs/ui-research/palette.md`. Mürekkep `#140C1C`, kâğıt `#F1E6C7`, halka sarısı `#FCAE04`, halka kırmızısı `#FC1E00`, teal `#289AA4`, derin teal `#04586C`, mavi `#597DCE`, koyu mavi `#30346D`.
- Renk anlamları: **yeşil = asit (tehlike)**, **pembe = oyuncu**. Yarı saydam sarı, mavi üstünde yeşile döner: sinyal renklerini opak kullan.
- Kullanıcının zevki: Bauhaus + brutalist; dikdörtgenin dışına çıkan şekiller; her şey canlı/hareketli ama sakin. Pixel art **değil**, pürüzsüz vektör/baskı hissi.

## Kesinlikle kullanma (başka öğelerin dili ya da reddedilmiş fikir)

| Yasak | Neden |
|---|---|
| Kayan oklar, mavi=aşağı/kırmızı=yukarı | bugünkü yer tutucu, beğenilmiyor |
| Uyarı şeridi (sarı-siyah çapraz), tabela, etiket, yazı, ikon kutusu, HUD | "web sayfası/arayüz" hissi; v1–v3 dili |
| Bilimkurgu, neon, glitch, teknik etiket, barkod (v2), kâğıt/mürekkep/afiş/zanaat aileleri (v3) | daha önce reddedildi |
| Eşmerkezli gökkuşağı halkaları | normal node'un dili |
| Merkez nokta + tek Arşimet spirali, turuncu `#FF5104` | spiral node |
| Op Art kanatlar, Vasarely çizgileri | ters dönen spiral |
| Halftone / Ben-Day noktaları, CMYK kayması | platformlar |
| Psikedelik sıvı ışık, dönen konik gökkuşağı çerçeve, kaleydoskop patlaması | bounce pad |
| Gerilmiş teller, gitar penası, tel kopması | kapı ve anahtar |
| Sarkan fistolu tente, şeker dükkanı | tek yönlü platform |
| Peri, cam kavanoz, zincir | toplanabilir |
| Akan yeşil sıvı, damla | asit |
| Kontur kare/üçgen/daire serpintisi, dama | arka plan |

İlkeyi ödünç almak serbest, görünüşü taşımak değil. Kendi tasarımın bunlardan birine benzemeye başlarsa açıklamada farkını söyle ya da değiştir.

## Oyun tasarımı kısıtları (değerlendirme bunlara göre yapılacak)

- **Göz ucu testi:** oyuncu karaktere bakarken çevresel görüşte yön ~0.2 sn'de okunmalı.
- **Sessizlik bütçesi:** oda kaplayan bölgede görsel, odanın tamamına yayılır; oyuncunun, node'ların, dikenlerin, asidin önüne geçmemeli. Sürekli hareket varsa yavaş ve düşük kontrastlı olmalı. Yüksek kontrast yalnızca çevrilme anında ve sınırda.
- **Hareket dili sebep-sonuç:** node turu → çevrilme → alan cevabı tek bir "olay" gibi okunmalı. Çevrilme anı kısa (~0.15–0.4 sn) ve net; sonrasında sakin hale dönüş.
- **Sınır, bir duvar değil:** oyuncu oradan geçebildiğini anlamalı (katı zemin/duvarla karışmamalı).
- **Arka planla karışmamalı:** soluk geometrik şekillerin arasında kaybolmamalı, onlardan biri sanılmamalı.
- **Uygulanabilirlik:** Unity'de bölge boyutunda tek quad + shader (parametreler: yön, son çevrilme zamanı, sınır kenarları açık/kapalı, renkler) ve node için sprite/shader. Çok sayıda bağımsız fizik objesi gerektiren fikirlerden kaçın; gerekiyorsa shader'da sahte (procedural) olarak nasıl yapılacağını tek cümleyle yaz.
- Gamepad oyunu: klavye/fare ipucu yok.

## Teslim

Sana verilen yolda **tek dosya, bağımsız HTML** (internetsiz; harici font/CDN yok; Windows fontları `Bahnschrift`, `Segoe UI`, `Consolas` kullanılabilir).

- Senin açından **2 farklı varyant** (V1, V2). Her varyant node ve alanı birlikte tasarlar.
- Her varyant için iki sahne paneli (canvas, 960×540 gösterim; içeride **1 birim = 15 px**, 480×270 iç çözünürlükte çizip 2× büyüt, `imageSmoothingEnabled` serbest):
  - **Sahne A, kısmi bölge:** solu normal, sağda yukarı yerçekimli bölge (sol kenarı açık, bölge tavana dayalı). Oyuncu sağa yürür, sınırda yukarı düşer, tavanda yürür, geri döner, aşağı düşer. Döngü.
  - **Sahne B, oda kaplayan bölge + node:** oyuncu node'a kancayla tutunur (iki çizgi kol yeterli), etrafında döner, ilerleme dolar, tur tamamlanınca alan çevrilir ve oyuncu bırakıp karşı yüzeye düşer. Döngü, her seferinde yön değişir.
  - İki sahnede de güncel oyun görünüşü: kırık beyaz zemin + soluk geometrik şekiller, turuncu zemin/tavan + pembe krema, biraz diken, normal (gökkuşağı) bir node da dursun ki ayrım görülsün.
- Kontroller: "Çevir" (Space ve gamepad A, `navigator.getGamepads`), dondur, CRT çizgi katmanı aç/kapa, yavaş çekim (0.25×).
- Her panelin altında Türkçe kısa açıklama (sade cümleler): fikir tek cümle; nasıl okunur (yön, sınır, çevrilme, node ilerlemesi); neden oyuncunun önüne geçmez; risk; shader uygulanabilirliği.
- Sayfa sade olsun; asıl iş canvas'lar.

Rapor (cevabında, kısa): iki varyantı birer cümleyle özetle, en güçlü bulduğunu söyle, tarayıcıda neyi doğrulayıp neyi doğrulayamadığını belirt.

Başka dosyaya dokunma. Commit yapma. Unity'ye dokunma.
