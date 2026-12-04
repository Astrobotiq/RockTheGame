# Yerçekimi v4: eleştiri turu 1 (2026-12-02)

Değerlendirilen: `a-madde.html`, `b-sinir.html`, `c-isik.html`, `d-rock.html` (4 tasarımcı × 2 varyant = 8). Ölçüt: `BRIEF.md`, `docs/systems/gravity.md`, oyun içi çekim `docs/ui-research/kapi/oyun-ici-oda8.png`.

## Nasıl bakıldı

- Dört sayfa uygulamanın içindeki tarayıcıda `file:///` ile açıldı. Her canvas tek başına ekranı dolduracak şekilde büyütüldü (yaklaşık 615×346 px, yani iç çözünürlüğün ~1.3 katı). CRT katmanı açıkken, normal hızda, yavaş çekimde (0.25×) bakıldı; "Çevir"e basıldıktan 0.1–0.13 sn (oyun zamanı) sonra dondurularak çevrilme anı yakalandı.
- Dört sayfanın kaynak kodu da okundu (boyut, alfa, süre ve shader iddiaları koddan doğrulandı).
- **Sınırlar:** Tarayıcı paneli küçük (685×346), ince detaylar ekran görüntüsünde kaba görünüyor; ölçüleri koddan aldım. Gerçek gamepad yok. Renk körlüğü simülasyonu yapılmadı, şekil/değer ayrımı üzerinden akıl yürütüldü. CRT, oyunun shader'ı değil, sayfaların kendi taklidi. B'nin tarama çizgisi sıklığı diğerlerinden yoğun (iç 2 px'te bir), karşılaştırma onun aleyhine biraz kayık.

## Önce genel bulgular (8 varyantın ortak sorunları)

1. **Göz ucu testini dinlenme halinde neredeyse hiçbiri geçmiyor.** İçerideki işaretler %5–30 alfa ile çizilmiş. Kırık beyaz (`#F4EEDC`) üstünde bunlar arka plandaki soluk konturlarla aynı değer bandına düşüyor. Göz ucunda okunan şey yalnızca opak öğeler: sınır sütunları, node ve çevrilme flaşı.
2. **Yarı saydam koyu = gri = kirli.** A-V1 yığını, C-V1 pusu, C-V2 oda tonu, D-V1 olukları gri bir film gibi duruyor. Brif de söylüyor: sinyal rengini opak kullanın. Koyu tonu alfa ile değil, paletten karıştırılmış **opak** renkle verin.
3. **Aynı node dört kez çizilmiş: "yarısı koyu disk".** A-V2 (lacivert yarım dolgu), C-V1 (üstü koyu küre, Pokéball), C-V2 (altı koyu elmas), D-V1 (yarısı sarı etiket). B-V2'nin eksantrik halkası da aynı ailenin kuzeni. Bu yön tek bir tasarımcıya kalmalı (aşağıda A'ya bıraktım), diğerleri başka bir ayrım dili bulmalı.
4. **Pasta/yay ilerlemesi = zamanlayıcı/yükleniyor halkası.** C-V1 ve C-V2'de node'un etrafında uzayan mürekkep yay, C-V2 ve D-V1'de dolan pasta dilimi, A-V1'de kum saati. Hepsi "arayüz". İlerleme, nesnenin kendisinde fiziksel bir değişim olmalı (ağırlık kayar, çentik açılır, parça yerine oturur).
5. **Noktalı dikey sütun sınırı dört kez var:** A-V1 (noktalar), A-V2 (yarım kubbeler), D-V1 (boncuklar), D-V2 (yarıklar). B-V1 tarağı da aynı yerde duruyor. Fikir doğru (kesikli = geçilir), ama sütunun **kendisi** yönü taşımazsa yalnızca "burada bir çizgi var" der. A-V2 ve B-V1 yönü taşıyor, diğerleri taşımıyor.
6. **Oda kaplayan bölgede "aşağı" hali, sıradan oda gibi görünüyor.** Çoğu varyantta aşağı yönde işaret zemine yapışık ve zaten zemin orada; yukarı hali çok daha dikkat çekici. İki hal **simetrik ayna** olmalı, yoksa oyuncu "aşağı"yı "alan yok" sanar.
7. **Odak noktasında zaten bir işaret var.** Karakter ters yerçekiminde 180° takla atıp baş aşağı duruyor (`PlayerGravityVisual`). Yani bölgenin **içindeyken** o anki yön karakterin kendisinden okunuyor. Alan görselinin asıl işi: (a) girmeden **önce** sınırı ve öbür taraftaki yönü göstermek, (b) node'lu odada çevrilmeden önce/sonra durumu ve çevrilme anını göstermek. Sessizlik bütçesini bu iki işe harcayın, odanın ortasını doldurmaya değil.

**Sayısal hedefler (tüm tasarımcılar için):**

| Öğe | Hedef |
|---|---|
| Dinlenmede alan içi işaret | opak, kâğıda karşı ~1.4–1.6:1 değer kontrastı (arka plan konturları ~1.15–1.2:1) |
| Sınır | ≥3:1, çizgi kalınlığı ≥3 iç px (0.2 birim) |
| Çevrilme tepe anı | ≥4.5:1, en fazla 0.3 sn, sonra 0.3–0.5 sn'de dinlenmeye dönüş |
| En küçük detay | 2 iç px ve altı CRT'de kaybolur; şekil ≥0.4 birim, çizgi ≥0.2 birim |
| Sürekli hareket | ≤0.5 birim/sn, periyodik nabız yok (ya da ≥4 sn) |
| Yön işareti mesafesi | bölgenin her noktasında oyuncunun ~5 birim çevresinde en az bir yön işareti |

---

## Varyant varyant

### A-V1 · Tortu ve kum saati — **3.5 / 10**
*Hüküm: Fikir somut ama dinlenmede görünmüyor, görününce kirli; kum saati düpedüz zamanlayıcı ikonu.*

1. **Göz ucu:** Yukarı: taneler 2 px, kâğıda %24 karışık; görünmüyor. Tavandaki gri yığın biraz okunuyor ama "küf/toz" gibi. Aşağı: yığın zemin şeridine yapışıp kayboluyor. İkisi de geçmiyor.
2. **Sınır:** Koyu noktalı dikey sütun net ve geçilebilir okunuyor, ama yönü söylemiyor. Yığın tavan/zemin çizgisinin önünde 0.2–0.4 birim kabarık: basılabilir çıkıntı ya da yüzey hasarı sanılır.
3. **Sessizlik:** Dinlenmede sessiz (fazla sessiz). Çevrilmede 70 koyu çizgi tane bütün odaya yağıyor; oyuncu, node ve dikenlerin önünde, yağmur/film çiziği gibi.
4. **Çevrilme:** Node pop + yağmur + yığın yer değiştirme aynı anda; sebep-sonuç okunuyor. Ama yağmur 0.5–0.7 sn ve gri, oyuncunun düşüşüyle aynı yöne gidiyor (tasarımcı da söylemiş).
5. **Node:** Halkalı kum saati. Uzaktan gökkuşağı node'undan ayrılıyor, ama okunan şey "süre/zamanlayıcı". Hazne dolulukları ~10 px'lik üçgenlerde; sallanırken ilerleme hissedilmiyor. Tutunulur mu? Kalın siyah halka sayesinde evet.
6. **Çakışma:** Taneler C-V1 zerreleriyle aynı fikir. Kum saati, kavanoz ailesine (cam kap) yakın değil, ama ikon.
7. **Arka plan / CRT:** Taneler pastel serpintilerin arasında kayboluyor. Renk körlüğünden etkilenmez (tek ton) ama zaten görünmüyor.
8. **Shader:** Kolay, tek quad, iddia doğru.
9. **Oyun mu web mi:** Alan dünyanın parçası (toz), node ikon.

### A-V2 · Safra — **6 / 10** (setin en iyisi)
*Hüküm: Sınır ve alan aynı şekilden konuşuyor, çevrilme olay gibi okunuyor; iç taşlar gri kum gibi kalıyor ve node ay evresi/pasta havasında.*

1. **Göz ucu:** Yukarı: sınırdaki opak lacivert kubbeler ve tavana yakın büyüyen taşlar yönü veriyor; odanın ortasında oyuncu varken ~0.2 sn'de "yukarısı ağır" okunuyor, sınırına yakınsa daha hızlı. Aşağı: taşlar zemine yığılıyor, "zemin kiri" gibi; zayıf. Tek tek kubbe yönü (r 1.4–5 px) CRT'de okunmuyor, işi boyut/koyuluk gradyanı yapıyor.
2. **Sınır:** Opak yarım kubbe sütunu (r 3.6 px, ~11 aralık): sekiz varyant içinde en iyi sınır. Kesikli olduğu için duvar sanılmıyor, kubbe yönü içerideki yönü söylüyor. Kesikli vida/perçin dizisi gibi de okunabilir; kubbeyi biraz büyütmek bunu çözer.
3. **Sessizlik:** İç taşlar soluk ve yavaş, yorucu değil. Ama renk alfa karışımı → gri-mavi lekeler; "kirli" sınırında.
4. **Çevrilme:** Bütün kubbeler 180° takla + kısa koyulaşma (0.35 sn) + node pop. Tek olay gibi okunuyor, süre doğru. Kontrast tepe anında yeterli.
5. **Node:** Kalın siyah halka + lacivert yarım dolgu. Uzaktan "farklı node" diyor, tutunulur okunuyor. Ama dolgu oyuncunun **yarı hızıyla** dönüyor; oyuncunun kolundan kopuk hissettiriyor ve bir gösterge (ay evresi/pasta) gibi duruyor. Tur sonunda dolgunun tepeye varması mantıklı, ama ara durumlar "yüzde" okunuyor.
6. **Çakışma:** "Yarısı koyu disk" ailesinin en tutarlı temsilcisi (alandaki taşlarla aynı şekil). Arka plan konturlarından dolgu + hareketle ayrılıyor.
7. **Arka plan / CRT:** İç küçük taşlar CRT'de nokta. Lacivert, mavi tonlu başka öğe gelirse karışabilir. Renk körlüğü: yön şekil ve değerle, sorun yok.
8. **Shader:** Hücre başına yarım daire SDF; tek quad, ucuz. İddia doğru.
9. **Oyun mu web mi:** Alan dünyaya ait (taşlar), node yarı yarıya gösterge.

### B-V1 · Kütle tarağı — **4 / 10**
*Hüküm: Sınırda yönü en net söyleyen varyant, ama barkod/ızgara gibi duruyor, oda modunda yön ekran kenarına sürgün ve node bir hamburger menü ikonu.*

1. **Göz ucu:** Kısmi bölgede tarak 22 px'e kadar uzayan koyu çubuklardan bir kama; yön (kalın uç) anında okunuyor. Oda modunda tarak yalnızca sol/sağ duvarda; odanın ortasındaki oyuncudan ~15 birim uzak, göz ucunda yok. Kamera geniş odada kenarları göstermezse yön hiç görünmez.
2. **Sınır:** Çok net. Ama üst kısımda çubuklar sıklaşıp neredeyse dolu bir üçgene dönüyor: tavandan sarkan **katı bir kama** ya da merdiven sanılabilir. Oyuncu geçerken çubukların uzaması güzel bir "geçilir" ipucu.
3. **Sessizlik:** Hareket yok, iyi. Ama tarak tam koyu indigo ve CRT vinyetinde siyaha yakın; dinlenmede bile ekranın en sert öğesi.
4. **Çevrilme:** Yan taraklar tam renge çıkıp profil karşıya akıyor (~0.3 sn) + hafif ton. Olay okunuyor ama ekranın iki kenarında oluyor; oyuncunun gözü node'da.
5. **Node:** Halka içinde dört yatay çubuk: **≡ hamburger menü ikonu**. Sekiz varyant içindeki en güçlü "arayüz" çağrışımı. İlerleme 90° adımlarla, kaba ama okunur.
6. **Çakışma:** Değişken uzunlukta çubuk dizisi = **barkod** (v2'de reddedilmiş dil). Sınır sütunu fikri A/D ile ortak.
7. **Arka plan / CRT:** Arka planla karışmaz. Vinyet köşeleri koyulaştırınca taraklar siyaha kayıyor.
8. **Shader:** Çok kolay, iddia doğru.
9. **Oyun mu web mi:** Tarak brutalist ve dünyaya ait sayılabilir; node açıkça UI.

### B-V2 · Çekül ve eksantrik — **3.5 / 10**
*Hüküm: Node iyi bir silüet, ama sınır gerilmiş tel (kapının dili), hangi tarafın bölge olduğunu söylemiyor ve köşe kütleleri katı zemin gibi.*

1. **Göz ucu:** Kısmi bölge: tek ince omurga + tavanda yarım disk. Yön "tavana doğru" diyor ama **hangi tarafta** olduğu yok (çizgi simetrik). Oda modu: yalnızca iki köşede çeyrek disk; oyuncudan uzak, vinyette, göz ucu testini geçmiyor.
2. **Sınır:** Çizgi net ama tavana gerilmiş, oyuncu geçince eğilen bir **tel**. Bu tam olarak kapı/anahtar dili (yasak listede). Tavandaki 11 px'lik disk, tavanda yürüyen oyuncunun yolunda bir tümsek. Köşe çeyrek diskleri **katı köşe dolgusu** (çarpışma geometrisi) gibi okunuyor.
3. **Sessizlik:** Alanda neredeyse hiçbir şey yok; sessiz ama bilgi de yok.
4. **Çevrilme:** Köşe kütleleri karşıya düşüp eziliyor (0.28 sn), node pop. Hoş ama ekran köşelerinde, görülmüyor.
5. **Node:** Kalın tarafı yerçekimine bakan eksantrik halka, tek renk. Uzaktan çok net, yuvarlak olduğu için tutunulur. Göz gibi de okunuyor (karakter hissi, hoş). Riski: koyu, dolu kütle bomba/engel gibi algılanabilir. İlerleme deliğin yarım hızla kayması; ince ve sezgisel değil.
6. **Çakışma:** Tel (kapı). Node, yarısı koyu disk ailesinin kuzeni.
7. **Arka plan / CRT:** Köşe diskleri vinyetle birleşip siyaha dönüyor; daire konturlarından dolgusuyla ayrılıyor.
8. **Shader:** Kolay.
9. **Oyun mu web mi:** Node dünyaya ait bir nesne gibi, alan ise ya tel ya katı köşe.

### C-V1 · Çöken hava — **2.5 / 10**
*Hüküm: Pus görünmüyor, görününce kirli ekran; node bir Pokéball.*

1. **Göz ucu:** Pus katmanları %5–7 alfa. Dinlenmede yönü göremedim; yalnızca tavana doğru hafif bir grilik. Zerreler A-V1 taneleriyle aynı ve aynı kadar görünmez.
2. **Sınır:** Beyaz + koyu 1–2 px dikiş ve arka plan şekillerinin 3 px kayması. Zarif, "cam/geçilir" okunuyor, ama 1 px çizgiler CRT'de kaybolur, yön de taşımıyor.
3. **Sessizlik:** Sessiz ama gri; tasarımcının kendi riski doğru: "kirli ekran".
4. **Çevrilme:** Oda %12 koyulaşıyor, pus bandı odanın ortasından geçiyor (0.35 sn). Gri bir bulut bandı gibi; olay hissi zayıf.
5. **Node:** Üst yarısı koyu, alt yarısı beyaz, siyah konturlu, ortada düğmeli küre = **Pokéball**. İlk bakışta bu okunuyor; tartışmaya kapalı. Etrafında mürekkep yay = yükleniyor halkası.
6. **Çakışma:** Yarısı koyu disk ailesi; zerreler A-V1 ile aynı.
7. **Arka plan / CRT:** Vinyet köşelerde pusu yutuyor. Ton farkı kâğıt üstünde göz ucu eşiğinin altında.
8. **Shader:** Pus + zerre ucuz. Kırılma için Camera Sorting Layer Texture örneklemek mümkün ama ek bir geçiş; değmez.
9. **Oyun mu web mi:** Alan atmosfer olarak dünyaya ait; node bir marka.

### C-V2 · Devrilen ışık — **5 / 10**
*Hüküm: Gölgenin yerçekimine düşmesi setteki en "dünyadan" fikir ve renkten bağımsız; ama gölgeler çift platform/çift diken yaratıyor, oda griye boğuluyor ve node pasta grafiği.*

1. **Göz ucu:** Oyuncunun ve nesnelerin gölgesi 7 px (0.47 birim) yerçekimi yönüne kayık. Gölge karakterin hemen dibinde olduğu için göz ucu testini **ilke olarak** geçebilecek tek fikir bu. Bugünkü değerlerde (%27 alfa, 0.47 birim) zayıf. Oda tonu yerçekimi tarafında koyulaşıyor; hüzmeler kırık beyaz üstünde görünmüyor.
2. **Sınır:** Keskin ton basamağı + 2 px ışık çizgisi + gölgelerin sınırda kesilmesi: net, duvar sanılmıyor. 1 px koyu çizgi CRT'de kaybolur.
3. **Sessizlik:** Asıl sorun: kısmi bölgenin tamamı, oda modunda **bütün oda** mavi-gri. Gökkuşağı node'unun üstüne de gölge düşüyor, onu soldurur. Platformun 0.47 birim üstündeki gölge **ikinci bir hayalet platform**, dikenlerin gölgesi **çift diken** gibi duruyor. Hassas platformda bu tehlikeli.
4. **Çevrilme:** Node'dan dışarı açılan beyaz flaş + gölgelerin karşıya savrulması (0.3 sn). Sebep→sonuç yönü (node'dan dışarı) en iyi kurgulanmış olay. Ama beyaz-üstüne-krem flaş düşük kontrastlı.
5. **Node:** Eşkenar dörtgen prizma, sarı göbek. Köşeli silüet gökkuşağından iyi ayrılıyor, tutunulur okunuyor. Ama altı koyu üstü açık = harita iğnesi/konum ikonu ve yarısı koyu disk ailesi. İlerleme: beyaz pasta yelpazesi + mürekkep yay = **pasta grafiği** (tasarımcı da söylemiş).
6. **Çakışma:** Yarısı koyu node, pasta ilerleme. Diğer öğelerin diliyle çakışma yok.
7. **Arka plan / CRT:** Renk körlüğünde gölge ofseti şekilden okunur, iyi. Gri ton CRT'de daha da kirlenir.
8. **Shader:** Ton tek quad. Gölgeler: gölge düşüren sprite'ları ayrı bir RenderTexture'a çizip bölge shader'ında ofsetli örneklemek (URP 2D'de ek kamera ya da renderer feature) mümkün, orta maliyet. Tek quad'la "bütün nesnelerin gölgesi" bedava olmaz; ek bir siluet geçişi gerekir.
9. **Oyun mu web mi:** Alan tamamen dünyaya ait (ışık); node'un yelpazesi arayüz.

### D-V1 · B yüzü (plak) — **5 / 10**
*Hüküm: Çevrilme anı setin en güçlü olayı, ama yön eğriliğin hangi anlama geldiğine bağlı (belirsiz), oda kesikli yaylarla dolu ve plak node'u gökkuşağı node'unun eşmerkezli halkalarına ve sarı merkezine akraba.*

1. **Göz ucu:** Yön = yayların eğriliği. Tasarımcının eşlemesi: kubbe (∩) aşağı, kâse (∪) yukarı. Birçok oyuncu için tersi sezgisel: ∪ "çukur, şeyler dibe yuvarlanır" = aşağı; sarkan ip de ∪ yapar. Bu eşleme test edilmeden kullanılamaz. Ayrıca yaylar %10–32 alfa, gri.
2. **Sınır:** Yay uçlarındaki boncuk sütunu net, geçilebilir. Boncuklar yönü taşımıyor (yalnızca hafif sıralı nabız).
3. **Sessizlik:** Oda modunda bütün oda kesikli yaylarla dolu, yaylar oyuncunun ve node'un arkasından geçiyor; düşük kontrastlı ama kalabalık. Kesikli eşmerkezli yaylar **Wi-Fi / radar / ses dalgası** gibi.
4. **Çevrilme:** Bütün yaylar düzleşip ters kıvrılıyor ve mürekkebe dönüyor; plak ezilip yüz değiştiriyor. Çok net bir "dünya döndü" anı. Ama mürekkep tepe 0.45 sn ve odanın tamamında; oyuncu ve dikenlerin önüne geçiyor.
5. **Node:** Siyah plak, odanın en koyu nesnesi; uzaktan çok net ayrılıyor. Ama eşmerkezli oluklar ve sarı merkez **gökkuşağı node'unun dili** (eşmerkezli halka + sarı göbek). Yarısı sarı etiket = yarısı koyu disk ailesi. İlerleme gri pasta dilimi = pasta grafiği.
6. **Çakışma:** Eşmerkezli halka (normal node). Müzik aleti/nesnesi teması kapının (tel, pena) bölgesi; plak oraya çok yakın bir "Rock aksesuarı".
7. **Arka plan / CRT:** Açık eğriler kapalı konturlardan ayrılıyor (tasarımcı haklı). 2 px kesikli çizgiler CRT'de grileşiyor.
8. **Shader:** Tek quad, parabol + frac; ucuz, iddia doğru.
9. **Oyun mu web mi:** Alan dünyaya ait bir doku; node bir nesne, ilerlemesi UI.

### D-V2 · Bas vuruşu (amfi düğmesi) — **4 / 10**
*Hüküm: Göz ucu ve ilerleme açısından en okunur ikili, ama her 1.5 sn odayı yatay bir lazer/platform çizgisi taranıyor ve dişli node bir testere/saat gibi.*

1. **Göz ucu:** Hızlanarak düşen bant çevresel görüşte hemen yakalanıyor ve hızlanma "düşme" diye okunuyor; yön testi en iyi bu varyantta geçiyor (bant hareket halindeyken). Bant yokken (her periyodun ~0.4 sn'si) bilgi yok.
2. **Sınır:** Kısa yatay yarık sütunu = cetvel çentikleri; bant geçerken sarı yanıyor. Geçilebilir okunuyor ama ölçü aleti/UI havası var.
3. **Sessizlik:** Bütçeyi aşıyor. Tam bölge genişliğinde koyu bir çizgi + teal iz her 1.5 sn'de oyuncunun, node'un, dikenlerin üstünden geçiyor. Hareketli platform ya da **lazer tarama** sanılabilir; hassas zıplamada göz onu takip eder. Uzun oturumda yorucu. İlke olarak reddedilen kayan oklara yakın (tasarımcı da söylemiş).
4. **Çevrilme:** Düğme tık diye yarım tur + tek sert dalga (0.3 sn). Süre doğru, olay okunuyor.
5. **Node:** Koyu dişli etek + 12 sarı çentikli kadran. İlerleme setteki en okunur ilerleme (12 adım, CRT'de net). Ama: dişli koyu silüet **testere bıçağı** (tehlike) okunabilir; sarı ışınlı kadran + gösterge çizgisi **güneş/saat** gibi ve oyunda zaten tekrar kullanılacak bir "saatli güneş zamanlayıcısı" var; bunlar karışır. Kadran = gösterge = UI.
6. **Çakışma:** Kayan ok ilkesi; saat/güneş zamanlayıcısı; müzik ekipmanı teması (kapı).
7. **Arka plan / CRT:** Teal + koyu çizgi arka planla karışmaz. Renk körlüğü: yön hareketten, sorun yok.
8. **Shader:** Kolay, iddia doğru.
9. **Oyun mu web mi:** Alan bir efekt katmanı gibi (dünyanın üstünde), node bir kontrol paneli parçası.

---

## Puan tablosu

| Varyant | Puan | Tek cümle |
|---|---|---|
| A-V1 Tortu / kum saati | 3.5 | Dinlenmede görünmüyor, çevrilmede kirli yağmur; kum saati zamanlayıcı ikonu. |
| **A-V2 Safra** | **6** | Sınır ve alan aynı şekille konuşuyor, olay net; iç taşlar gri, node ay evresi gibi. |
| B-V1 Kütle tarağı | 4 | Sınırda en net yön, ama barkod/katı kama; oda modunda yön kenarda; node ≡ ikonu. |
| B-V2 Çekül / eksantrik | 3.5 | İyi node silüeti; sınır gerilmiş tel ve taraf söylemiyor, köşeler katı zemin gibi. |
| C-V1 Çöken hava | 2.5 | Pus görünmüyor ya da kirli; node Pokéball. |
| C-V2 Devrilen ışık | 5 | En dünyadan fikir (gölge), ama hayalet platform, gri oda, pasta yelpaze. |
| D-V1 Plak | 5 | En güçlü çevrilme anı; eğrilik anlamı belirsiz, oda kalabalık, node gökkuşağına akraba. |
| D-V2 Bas vuruşu | 4 | Göz ucunda en okunur, ama periyodik lazer bandı yorucu; dişli = testere/saat. |

## Genel sıralama ve neden

1. **A-V2 (6):** Tek varyant ki sınır, alan ve node aynı şekli paylaşıyor ve sınırın kendisi yönü söylüyor. Düzeltilecekler yüzeysel (opaklık, boyut, node ilerlemesi).
2. **C-V2 (5):** Gölge ofseti, odak noktasında (karakterin dibinde) renksiz okunan tek fikir. Uygulaması yanlış yerde güçlü (bütün oda, statik geometri), doğru yerde zayıf (oyuncunun gölgesi).
3. **D-V1 (5):** Çevrilme anı en iyisi; ama yön kodlaması test edilmemiş bir anlama dayanıyor ve node normal node'un diline basıyor.
4. **D-V2 (4):** İlerleme ve göz ucu en iyi, sessizlik en kötü. Kadranın çentik fikri başka bir node'a taşınabilir.
5. **B-V1 (4):** Sınır okunurluğu iyi, geri kalanı (barkod, kenara sürgün yön, ≡ node) zayıf.
6. **A-V1 (3.5)**, **B-V2 (3.5):** Birinin alanı görünmüyor, öbürü yasak dile (tel) ve katı geometri okumasına düşüyor.
8. **C-V1 (2.5):** Pokéball tek başına yeterli sebep; alan da görünmüyor.

Hiçbir varyant hazır değil. En kısa yol: **A-V2'nin alan + sınır dili**, **C-V2'nin oyuncu gölgesi** fikri (yalnızca oyuncu için, temas gölgesi olarak) ve **D-V1'in çevrilme kurgusu** (bütün alan aynı anda ters kıvrılır, 0.25 sn).

---

## Revizyon notları (tasarımcılara, doğrudan)

### Tasarımcı A için

**İlerlet: V2 (Safra).** V1'i bırak.

Sınırdaki opak kubbe sütunu bu turun en iyi sınırı; alanla node'un aynı şekli paylaşması da öyle. Sorunlar opaklık, boyut ve node'un gösterge gibi durması.

1. **İç taşları opak yap, gri olmasın.** Alfa karıştırma yok. Üç sabit ton kullan: kâğıt ile `#30346D` arasında %20, %35, %55 karışım (opak renk olarak). Yerçekimi kenarına yaklaştıkça bir üst tona geç. Yarıçap aralığını 1.4–5 px'ten **3–7 px'e (0.2–0.47 birim)** çıkar; 2 px altı CRT'de nokta olur. Yoğunluk 8 birim²'de bir kalabilir.
2. **"Aşağı" hali ayna olsun.** Aşağıda taşlar zemin çizgisine yapışıp kir gibi duruyor. En büyük taşları yüzeyden **en az 0.5 birim** uzakta tut (yüzeye değmesinler) ki zemin hasarı sanılmasın; iki halde de aynı gradyan aynı uzunlukta olsun.
3. **Sınır kubbelerini büyüt ve sıklaştır:** r 3.6 → **5 px (0.33 birim)**, aralık ~1 birim, renk tam `#30346D`. Perçin dizisi gibi durmaması için kubbeler hafifçe (±0.5 px, 0.3 Hz) yerçekimi yönüne "çöküp" geri gelsin.
4. **Çevrilmede sıra:** node pop'u (0 sn) → alan taklası node'dan dışarı doğru yayılarak (~60 birim/sn, yani 30 birimlik oda ~0.25 sn) → koyulaşma tepe %55, 0.3 sn'de sönsün. Böylece "node yaptı, alan cevap verdi" okunur.
5. **Node'u göstergeden nesneye çevir.** Yarı hızla dönen dolgu kopuk ve ay evresi/pasta gibi. Öneri: lacivert yarım kubbe halkanın **dışına taşsın** (yerçekimi tarafında, 0.4 birim çıkıntı); node yuvarlak olmayan bir silüet kazanır ve "yarısı koyu disk" yapan diğer üç varyanttan ayrılır. İlerleme için dolgu döndürme yerine halkanın üstünde **8 küçük opak kubbe** (her 45°'de bir, oyuncu geçtikçe çıkar); tur bitince hepsi karşı tarafa akar. Pasta dilimi, yay, yüzde yok.

**Kesinlikle bırak:** kum saati (zamanlayıcı ikonu), yüzeyde biriken gri yığın (kir/çıkıntı), çevrilmede bütün odaya yağan çizgi taneler.

### Tasarımcı B için

**İlerlet: V1'in sınır tarağı + V2'nin eksantrik node silüeti** (birleşim). V2'nin omurgasını ve köşe kütlelerini, V1'in ≡ node'unu bırak.

Tarağın gücü: kalın uç yönü hemen söylüyor ve oyuncu geçince çubukların uzaması "geçilir" diyor. Zayıflığı: barkod/ızgara görünümü ve oda modunda yönün ekran kenarına sürülmesi.

1. **Barkoddan çık.** Çubuk sayısını yarıya indir: aralık 6 → **12 px (0.8 birim)**, kalınlık 3 → 4 px, uçlar yuvarlak. En uzun çubuk 22 → **12 px (0.8 birim)**; boşluk her yerde çubuk kalınlığının en az 2 katı olsun ki üst kısım katı kama gibi kapanmasın. Renk tam koyu değil, kâğıt ile `#30346D` arası %70 opak karışım (vinyette siyaha kaymasın).
2. **Oda modunda yönü kenardan içeri al.** Duvarlar kamera dışında kalabilir. Tarağı yan duvarlar yerine **yerçekimi tarafındaki yüzeyin kenarına** koy: yürünen yüzey boyunca, yüzeyden 0.3 birim uzakta, yüzeye dik kısa dişler (en fazla 0.5 birim). Oyuncu nerede olursa olsun bir yüzeye ~5 birimden yakındır. Diş renginde pembe krema şeridiyle çakışmayın (dişler kremanın üstünde değil, aralarında boşlukla).
3. **Node:** ≡ (dört çubuk) kesinlikle gitmeli. V2'deki eksantrik halka iyi bir silüet; onu kullan ama tamamen dolu koyu kütle yerine kalın taraf `#442434`, ince taraf 2 px'ten ince olmasın (≥3 px), delik kâğıt rengi. Bomba gibi durmaması için dış çapı 2.6 birimi geçmesin.
4. **İlerleme:** kalın tarafın yarım hızla kayması kalabilir ama yaylı olsun (oyuncunun arkasından gecikmeli, aşmalı gelsin, `easeOutBack`), ağırlık çekiliyormuş gibi; her 90°'de halkanın kalın tarafında küçük bir "oturma" sarsıntısı (0.08 sn, 1 px).
5. **Çevrilme:** yüzey dişleri eski yüzeyden sönerken yeni yüzeyde 0.25 sn içinde uzayarak çıksın, node'a yakın olanlar önce (node'dan dışarı yayılma).

**Kesinlikle bırak:** dikey gergin omurga (kapının gerilmiş tel dili, ayrıca hangi tarafın bölge olduğunu söylemiyor), tavandaki yarım disk tümseği, köşe çeyrek diskleri (katı köşe dolgusu sanılıyor, vinyette kayboluyor), ≡ node.

### Tasarımcı C için

**İlerlet: V2 (Devrilen ışık), ama yalnızca gölge fikrini.** V1'i tamamen bırak.

Gölgenin yerçekimi tarafına düşmesi renksiz okunur ve karakterin dibinde olduğu için göz ucu testine en uygun fikir. Bugün yanlış yerde güçlü: bütün oda griye boyanıyor ve statik geometrinin gölgesi çift platform yaratıyor.

1. **Gölgeyi yalnızca oyuncuya ver, temas gölgesi olarak.** Platformların ve dikenlerin gölgesini kaldır (hayalet platform ve çift diken sorununu çözer). Oyuncu bölgedeyken, **yerçekimi tarafındaki yüzeyde**, oyuncunun hizasında yassı bir elips: 1 birim genişlik, 0.25 birim yükseklik, renk opak `#30346D`'nin kâğıtla %45 karışımı; oyuncu yüzeye yaklaştıkça koyulaşsın ve küçülsün (havada 6 birim uzakta %20'ye insin). Bu hem yönü hem iniş yerini söyler. Uygulama: C# tarafında oyuncu X'inden yerçekimi yönüne tek bir ray, sonuç shader'a/sprite'a; çok ucuz.
2. **Oda tonunu kaldır.** Bütün bölgeyi mavi-gri yapma (gökkuşağı node'unu ve dikenleri soldurur). Ton yalnızca yerçekimi tarafı yüzeyinin önünde **0.6 birimlik** bir şerit olarak kalsın, kâğıttan `#30346D`'ye %25 opak karışım. Hüzmeleri kaldır (kırık beyaz üstünde görünmüyorlar).
3. **Sınır:** ton basamağı + ışık çizgisi iyi; çizgileri **3 px (0.2 birim)** yap (1–2 px CRT'de kaybolur). Kısmi bölgede oyuncu sınıra 2 birim yaklaşınca temas gölgesi sınırın öbür tarafında, karşı yüzeyde soluk (%15) belirsin: "geçersen buraya düşersin".
4. **Node:** elmas silüet iyi (köşeli, gökkuşağından ayrı). Ama altı koyu/üstü açık dolgu (yarısı koyu disk ailesi, konum iğnesi) ve pasta yelpazesi + mürekkep yay gitmeli. Öneri: elmas düz tek renk (`#04586C`), kendi gölgesi yerçekimi tarafına düşsün; tur boyunca gölge oyuncunun açısıyla 1:1 node'un etrafında dönsün ve her çeyrekte biraz uzasın; tur bitince gölge karşıya savrulur. İlerleme böylece ışığın kendisi, UI değil.
5. **Çevrilme:** node'dan açılan flaş kurgusu doğru, kontrastı düşük. Beyaz flaş yerine 0.25 sn boyunca odadaki temas gölgesi ve yüzey şeridi tam `#30346D`'ye çıksın, sonra 0.3 sn'de dinlenme tonuna insin.

**Kesinlikle bırak:** V1'in Pokéball node'u (tartışmasız), %5–7 alfa pus (görünmüyor, görününce kirli ekran), A-V1 ile aynı zerreler, statik geometri gölgeleri, pasta yelpazesi, node etrafında uzayan yay.

### Tasarımcı D için

**İlerlet: V1 (plak), V2'nin çevrilme "tık"ı ile.** V2'nin periyodik bandını ve dişli düğmesini bırak.

V1'in çevrilmesi (bütün alanın aynı anda ters kıvrılması) bu turun en güçlü olayı. Sorunlar: yönün eğriliğin anlamına dayanması, odanın kesikli yaylarla dolması ve node'un normal node'un diline basması.

1. **Eğrilik eşlemesini test et ya da çevir.** Bugün ∩ = aşağı, ∪ = yukarı. Çoğu göz ∪'yu "çukur/sarkma" = aşağı okur. Açıklama yapmadan 5 kişiye göster; %80 doğru okumuyorsa eşlemeyi ters çevir (sarkma: ∪ = aşağı). Plak metaforu bozulursa metafor gitsin, okuma kalsın. Daha güvenlisi: kesikleri yerçekimi tarafında kalın (4 px), karşı tarafta ince (2 px) yap; yön eğriliğe değil kalınlığa da bağlı olsun.
2. **Odayı boşalt.** Yay aralığı 1.45 → **2.5 birim**, alfa yerine opak açık ton (kâğıt ile `#30346D` arası %20–35). Kesik kayma hızı ≤0.5 birim/sn. Node'un etrafında 3 birim yarıçapta yayları kes (node'un önünde çizgi geçmesin).
3. **Çevrilme süresini kısalt:** mürekkep tepe 0.45 → **0.25 sn**, en fazla %60 karışım; sonra 0.3 sn'de dinlenme tonuna. Yayların düzleşip ters kıvrılması (0.3 sn, `easeOutBack`) kalsın, bu doğru. Node'a V2'deki "tık" yarım tur atlamasını ekle (0.22 sn); ikisi aynı karede başlasın.
4. **Node'u gökkuşağı node'undan ayır.** Eşmerkezli oluklar ve sarı merkez normal node'un dili (eşmerkezli halka + sarı göbek). Plak düz siyah disk kalsın, oluk yok; etiket sarı değil kâğıt + mürekkep. Yarısı dolu etiket de gitmeli (dört varyantta aynı "yarısı koyu disk" var). Yönü diskin dış kenarındaki tek bir çentik/kulakçık (0.4 birim, yerçekimi tarafında) göstersin.
5. **İlerlemeyi pastadan çentiğe çevir.** Gri pasta dilimi yerine diskin kenarına **8 çentik** kesilsin (oyuncu geçtikçe biri açılır, silüet değişir); V2'deki 12 sarı çentik fikri iyi okunuyordu ama ayrı bir kadran halesi saat/güneş gibi durdu, çentikleri diskin kendi kenarına al.

**Kesinlikle bırak:** V2'nin her 1.5 sn odayı tarayan yatay bandı (lazer/hareketli platform okuması, yorucu, kayan ok ilkesine yakın), dişli etekli düğme (testere bıçağı ya da oyundaki saatli güneş zamanlayıcısıyla karışır), ayrı kadran halesi, pasta dilimi. Not: plak, amfi, nota gibi müzik nesneleri kapının (tel, pena) tematik alanına çok yakın; nesneyi müzik aksesuarı olarak değil düz bir geometrik disk olarak çizmen daha güvenli.

---

## Varyantlar arası benzerlik özeti

| Benzerlik | Kimlerde | Kime kalsın |
|---|---|---|
| Yarısı koyu disk node | A-V2, C-V1, C-V2, D-V1 (B-V2 kuzen) | A (alanla aynı şekil) |
| Pasta/yay ilerleme | A-V2 (dönen yarım), C-V1, C-V2, D-V1 | kimse |
| Yerçekimine süzülen koyu zerre | A-V1, C-V1 | kimse (ikisi de görünmüyor) |
| Noktalı/kesikli dikey sınır sütunu | A-V1, A-V2, D-V1, D-V2 (B-V1 tarak) | A-V2 (yönü taşıyan tek sütun) |
| Bütün odayı gri tonlama | C-V1, C-V2, (B-V1, D-V1, D-V2 hafif) | kimse |
