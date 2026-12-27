# Kalıplar

Etiketler: **[C]** Celeste'te görüldü ya da yapımcısı anlattı, **[K]** başka kaynak, **[Ç]** bizim oyun için çıkarım, henüz oynanmadı.

## Oda kalıpları

| Kalıp | Nasıl kurulur | Ne zaman |
|---|---|---|
| Dersin yanına yem [C] | Güvenli taraftaki isteğe bağlı ödül, çıkışın isteyeceği hareketi ister | İlk ya da ikinci karşılaşma |
| Çıplak tanıtım [C] | Tek nesne, yolu görünür, başka hiçbir şey yok | Yeni mekanik |
| Boşluğun kendisi söyler [C] | Yalnız öğretilen hareketin geçebileceği, açıkça büyük boşluk | Mekaniği bilinçli kullandırma |
| Bir fiil, üç kullanım [C] | Aynı mekanik yana, yukarı, engelin içinden | Geliştirme odası |
| Nesne + yolundaki engel [C] | Hareketin üstüne tek tehlike | İlk birleştirme |
| İki durumlu oda [C] | Ortada güvenli değiştirme yeri, iki yarı zıt durum ister | Yerçekimi, takas |
| Yük anahtara döner [C] | Oyuncuyu yavaşlatan şey sonunda kapıyı açar | Kavanoz, taşınan nesne |
| Paralel yollar [C] | Aynı çıkışa farklı araçlar | Tekrar oynanış |
| Hub ve dallar [C] | Merkezden üç kısa dal, her biri bir engeli kaldırır | Pena toplama |
| Tehdit yardıma döner [C] | Kaçılan şey sonra araç olur | Dizinin üçüncü adımı |
| Zor başla, kolay bitir [C] | En zor an girişte, sonu akış | Uzun final odası |
| Kaçıran aşağı düşer [C, zayıf kaynak] | Hata öldürmez, alt yola indirir | Yeni ve zor teknik |

## İskeletler [kullanıcının odaları]

Soruyu sorma biçimi. Sınıflama oda raporlarından Claude'un yorumudur, kullanıcı onaylamadı; bir oda iki satıra da girebilir.

| İskelet | Nasıl çalışır | Örnek odalar | Ne zaman bozulur |
|---|---|---|---|
| Büyüyen tekrar | Aynı soru, her gelişinde tek değişiklik | 13, 31, 15, 16, 5-New bacası | Değişiklik biter, tekrar sürer (12 ve 13'ün ikinci yarısı) |
| Tek an | Geniş hazırlık, bir dar an, hemen ardından nefes | 3 (kuyuda yatay dash), 2 (pencere), 11-New (yarık), 17 (tam tur), 18 (fırlatma) | An zayıf; ya da birden çok "tek an" dinlenmeden dizilir |
| Okuma bulmacası | Hareket kolay, doğru yüzü ya da sırayı görmek zor | 4-New (temiz yüz arkada), 11 (kapı bir yeri açarken öbürünü kapatır), 14 (geri gitmek için ileri atıl) | Cevap yazıyla anlatılmak zorunda kalır |
| Fiil dizisi | Bilinen hareketler birer kez, birbirini hazırlayarak | 12-New (dash → duvar → kanca → duvar), 10-New (sapan → kelebek → sapan), 6, 32 | Hareketlerden biri yeni ya da hepsi dar |
| Aynı yer, ikinci anlam | Oyuncu geçtiği nesneye başka türlü döner | 9 (aynı node, önce kısa sonra uzun ip) | İkinci anlam ekranda görünmez |
| Alışkanlığı tersine çevir | Hep yardım eden şey burada öldürür | 22 (pad tavana atar), 20 (düz yukarı sapan dikene çarpar) | Oyuncu önceden bilemez |
| Topla ve çık | Parçalar rotayı zikzağa zorlar | 20 (üç anahtar) | Dolaşmak zorluğun yerini tutar |
| Kolay yol, sert yan yol | Ana yol ısınma, zorluk isteyene | 3-New, 30 | Yan yol ana yol sanılır |
| Nefes | Tehlike yok ya da çok az, kısa | 8, 10 | Uzun ya da art arda |

## Büyütme yolları [kullanıcının odaları]

Yalnız "büyüyen tekrar" iskeletinde kullanılır. Soru aynı kalır, her gelişinde **bir** satır oynar. Örneklerin ayrıntısı `ornek-odalar.md`'de.

| Ne değişir | Örnek |
|---|---|
| Tehlike sayısı | 13: node'un çevresinde 1, 1, 2, 3 top |
| Tehlikenin yönü | 13 ve 31: moladan ya da kattan sonra top ters döner |
| Boş hali, sonra tehlikeli hali | 31: boş blok → küp → top; 5-New: dikensiz baca → dikenli baca |
| Hedefin yeri | 15: aynı duvar, delik her seferinde başka yükseklikte |
| Aynı tehlike, başka hareket | 16: preslerin arasından önce node'la, sonra koşarak |
| Sayı ve tempo | 16: tek pres → sırayla kapanan beş çift |

Son parçadan sonra yeni bir ders açma. Büyüyecek bir şey kalmadıysa oda biter; ayna görüntüsüyle uzatma.

## Kanca kalıpları [Ç]

- **Sallanma:** yükselen basamak (her node daha geç bırakış ister); sütun yüzünden önce kısa, sonra uzun ip; alçakta güvenli, yüksekte hızlı zincir; bir node'u eksik zincir, boşluğu dash ya da pad kapatır.
- **Sapan:** bulmaca yaklaşma açısıdır. Node'a hizalı dar diken koridoru; tek node, üç raf, üç çıkış; tek hakla iki sapanlık boşluk, araya iniş ya da peri bulunur.
- **Çift kanca:** iki tehlike arasında dinlenme; hareketli node'larla asansör; hangi kolu bırakacağını seçmek çıkışı seçer; zamanlı node kapanınca asılma sallanmaya döner.
- **Yerçekimi:** önce kapalı ve tehlikesiz çevirme; aynı koridor zeminde ve tavanda **farklı** tehlikelerle; sınırdan hız taşıma; node'un üstünde sallanma tek başına öğretilir.
- **Süre:** oyuncunun yavaş geçtiği yolu hızlı geri dönme; yükselen asit, çıkış hep görünür; güvenli yol süreye rahat, yıldız yolu ucu ucuna sığar.

## Öğretme dizileri

**Celeste'ten sıra örnekleri:** 1. bölüm yay → hareketli blok → kırılan zemin → bloktan fırlama → kristal → blok + diken → zorunlu fırlama [C]. 6. bölüm tehlikesiz tüy odası → tüy labirenti → bloklar → ayrılan yollar → karışım → boss → tehlikesiz odalar [C].

**Kanca için önerilen sıra [Ç]:** güvenli zemin üstünde node → düşünce geri çıkılan çukur → zemin üstünde iki node → aynısı diken üstünde → hız toplama → salla, bırak, dash, tutun → tek başına sapan → tek başına çift kanca → bilinen iki fiil birlikte.

**Takılan oyuncuya yan dal [C]:** iki kısa oda; ikincisi yalnız istenen hareketle geçilir. İyi oyuncu dalı fark etmez.

## Celeste'in yapımcısından (GDC 2017 konuşması)

- Oda, bölüm ve oyun iç içe hikâyelerdir. Odanın hikâyesi çalışmıyorsa oda değişir ya da atılır.
- Asıl mesele olmayan kısımda oyuncuya cömert davranılır.
- Sıkıcı hareket, erken davranmayı cezalandıran küçük bir tehlikeyle canlanır.
- Oyuncu tek "doğru" çözümü çoğu zaman bulmaz; birkaç çözüm iyidir. Her testten sonra köşe törpülemek ise odayı şekilsizleştirir. Sınırı hikâye çizer.
- Gizli kısayol bilerek konur, öğretilmemiş teknik ister ve ana yol gibi görünmez.
- Bölüm biçimi: kolay keşif → coşkulu yeni hareket → zaman baskılı kovalamaca → soğuma → sessiz kapanış.
- Oda atmak normaldir; havaya uymayan 20 oda çıkarılmış.

"Tek oda, tek fikir" ve "tanıt, geliştir, çevir, bitir" kalıplarını Celeste ekibine mal etme: buna kaynak bulunamadı. Dört adımlı yapı Nintendo'dan Koichi Hayashida'nındır.

## A → B → C zorlaştırma [C]

Nesne aynı kalır. Güvenli yüzey azalır (bloğun üstüne diken), zemin yerini hak yenileyen nesneye bırakır, nesneler zincirlenir, oda uzar, gerekirse yeni teknik eklenir. Yalnız uzatmak zorlaştırma sayılmaz; aynı soruyu değiştirerek tekrarlamak ise zorlaştırmanın yollarından biridir ("Büyütme yolları").

## Sık hatalar

Zayıf bir fikri bir kez sorup bırakmak · her odayı aynı iskeletle kurmak · her parçadan sonra güvenli ada · dar tuşları dinlenmeden dizmek · her yüzü dikenlemek · checkpoint'siz uzun oda · yalnız parça parça denenmiş oda · işareti olmayan ana yol · mümkün görünen sahte yol · kameranın hedefi saklaması · uzun süren ölüm düşüşü · hatırlatmasız istenen teknik · nefes aldırmayan tuş yoğunluğu · arka plandan ayrılmayan nesne · yalnız yapanın becerisine göre ayar · ana yol sanılan zor yan yol.

## Oda biçimleri

Listede olmayan bir biçim bulmak serbesttir. Her biçimin sorusu, oyuncunun o odada verdiği karardır.

| Biçim | Oyuncunun sorusu | Örnek olay |
|---|---|---|
| Hat | Bunu geçebilir miyim? | A'dan B'ye engeller. En sık kullanılan, en çabuk bıktıran biçim |
| Halka | Aynı yer şimdi ne anlama geliyor? | Çıkış girişin yanında; oda ters çevrilince aynı yoldan geri dönülür |
| Arena | Şimdi nereye? | Yol yok, sıra yok; oyuncu sürekli hareket halinde parçaları toplar |
| Merkez ve kollar | Hangisi önce, ne zaman? | Ortadaki çark seni kenardaki ceplerden birine fırlatır |
| Bulmaca | Ne yaparsam ne olur? | Bir düğüm bazı kapıları açar, bazılarını kapatır |
| Kur ve kullan | Yolumu nasıl hazırlarım? | Kazdığın tünel karşıda merdivenin olur |
| Taşıyan oda | Ona nasıl ayak uydururum? | Tren gider, oyuncu engellerde havalanıp yeniden biner |
| İniş | Nerede fren yaparım? | Düşmek ilerlemektir; kanca yalnız yavaşlatır |
