# Yerçekimi v4: eleştiri turu 2 (2026-12-02)

Değerlendirilen: `a-madde-r2.html`, `b-sinir-r2.html`, `c-isik-r2.html`, `d-rock-r2.html` (her tasarımcıdan tek revizyon). Ölçütler `CRITIQUE-1.md` ile aynı (9 madde + sayısal hedef tablosu).

## Nasıl bakıldı

- Dört sayfa uygulamanın tarayıcısında açıldı, her canvas ekranı dolduracak kadar büyütüldü (iç çözünürlüğün ~2.8 katı netlikte ekran görüntüsü), CRT katmanı açıktı. Dört kaynak da okundu, ölçüler koddan.
- **Teknik not:** Tarayıcı paneli bu turda başka sekmelerle paylaşılıyordu ve sayfam arka planda kaldığı için sayfanın kendi animasyon döngüsü duruyordu. Bunu aşmak için sayfanın kodunu değiştirmeden saatini elle ilerlettim (aynı simülasyon, kare kare). Yavaş çekim + dondur yerine çevrilmeden 0.11–0.12 sn sonrasını kare kare yakaladım; sonuç aynı. İş bitince sekmeleri yeniden yükleyip normale döndürdüm. HTML dosyalarına dokunulmadı.
- Sınırlar ilk turdakiyle aynı: gerçek gamepad yok, renk körlüğü simülasyonu yok, CRT sayfaların kendi taklidi.

## Kısa sonuç

| Revizyon | 1. tur | 2. tur | Tek cümle |
|---|---|---|---|
| **A-r2 Safra** | 6 | **7** | Alan, sınır, node ve çevrilme artık tek dil; tek ciddi soru node'un uzaktan "böcek/bomba" okunup okunmadığı. |
| B-r2 Tarak + eksantrik | 4 | **5** | Yüzey dişleri ucuz ve doğru bir fikir, ama sınır tarağı artık yönü söylemiyor ve dişler dinlenmede çok soluk. |
| C-r2 Düşen gölge | 5 | **5** | Oda temizlendi ama sınır ince bir duvar, temas gölgesi şeridin içinde kayboluyor ve çevrilmede şerit katı basamak, node gölgesi ikinci bir node oluyor. |
| D-r2 B yüzü | 5 | **4.5** | Yön kodlaması ve çevrilme iyileşti, ama node tam bir çizgi film bombası ve sınır kancaları ✓ işareti gibi. |

**Öneri:** A-r2'yi ana yön olarak ilerletin. Yedek node olarak C'nin teal elmasını (gölgesiz, kâğıt göbekli) yanında tutun; A'nın node'u oyunda "bomba/böcek" okunursa onu takın. Ayrıntı en altta.

---

## A-r2 · Safra — 7/10 (önce 6)

**Ne iyileşti (doğrulandı):** Taşlar artık opak üç ton, yarıçap 3–7 px; gri film gitti. Aşağı ve yukarı hal birebir ayna: aşağıda taşlar zemine yapışmıyor, 0.5 birim + yarıçap kadar yukarıda bitiyor, "zemin kiri" okuması kalktı. Sınır kubbeleri 5 px, tam lacivert. Node'un yarım hızla dönen dolgusu gitti; kütle sabit ve halkanın dışına taşıyor, ilerleme 8 küçük kubbe. Çevrilme dalgası node'dan dışarı 60 birim/sn yayılıyor; çevrilmeden 0.11 sn sonra node çevresi ~7 birim yarıçapta takla atmış, uzak taşlar hâlâ eski yönde. Sebep→sonuç çok net.

1. **Göz ucu:** Yukarı ve aşağı halde de oyuncunun ~4 birim çevresinde her zaman birkaç taş var; boyut gradyanı ~0.2 sn'de yönü veriyor. Tek tek kubbe yönü CRT ölçeğinde hâlâ zor, ama gradyan yetiyor. Geçiyor.
2. **Sınır:** Kubbe sütunu sınırın yerini ve öbür taraftaki yönü girmeden söylüyor; kesikli, duvar sanılmıyor. Perçin dizisi okuması 4 sn'lik çöküşle azalmış ama tamamen gitmedi.
3. **Sessizlik:** Taşlar bütün odada var, yavaş (≤0.45 birim/sn). Yorucu değil, ama "küçük gri şapkalar" gibi bir doku olarak hep orada. Oyuncunun ve dikenlerin önüne geçmiyor.
4. **Çevrilme:** Node pop (0 sn) → dalga → koyulaşma 0.3 sn. Süre doğru, tepe %75 karışım. Takla atan yarım daireler bir an "kırık parçacık/konfeti" gibi dağılıyor; kısa olduğu için sorun değil.
5. **Node:** Yuvarlak değil, yumurta/hacıyatmaz silüeti; gökkuşağı node'undan uzaktan ayrılıyor, kalın siyah halka "tutunulur" diyor. İlerleme (8 küçük kubbe, yarıçap 4.2 px) sallanırken görülüyor. **Tasarımcının riskleri:** saat kadranı/dişli: kubbeler hep yerçekimine baktığı ve halkanın etrafında düzensiz yönde durduğu için kadran gibi değil; **ama böcek bacakları gibi** duruyor (lacivert gövde + kenarda küçük çıkıntılar = uğur böceği/hamamböceği). Bomba: düşük-orta risk; kütle elips ve halkanın içinde, fitil yok. Yukarı halde (üstü koyu, altı krem, siyah kontur) ilk turdaki Pokéball'a hafif benzerlik var, göbek düğmesi olmadığı için kabul edilebilir.
6. **Çakışma:** Yasak listeyle çakışma yok. Diğer revizyonlarla: "koyu kütle yerçekimi tarafında, yuvarlak node" B ve D'de de var (aşağıda).
7. **Arka plan / CRT:** Opak lacivert taşlar pastel konturlardan dolgularıyla ayrılıyor. En küçük taş 3 px; sınırda.
8. **Shader:** Tek quad, hücre başına yarım daire, gecikme `distance(hücre, nodePos)/60`. Ucuz, iddia doğru.
9. **Oyun mu web mi:** Alan dünyanın dokusu, node bir nesne. UI hissi kalmadı.

**Uygulanmayan notların gerekçeleri:**
- *Tepe koyulaşma %55 yerine %75:* **Haklı.** %55 benim kendi tablomdaki ≥4.5:1 hedefini tutmuyordu; çelişki bendeydi.
- *Sınır çöküşü 0.3 Hz yerine 0.25 Hz + kaydırılmış fazlar:* **Haklı.** "Periyodik nabız ≥4 sn" kuralıyla uyumlu, toplu nabız yok.

**Sonraki küçük düzeltmeler (oyuna geçmeden önce şart değil):** ilerleme kubbelerini halkaya **yapışık** çiz (bugün 6 px dışarıda, "bacak" okumasını bu yaratıyor) ve yarıçapı 4.2 → 5 px yap; dinlenmedeki en açık tonu (%20) %25'e çıkar ki en küçük taşlar CRT'de nokta olmasın.

## B-r2 · Tarak + eksantrik — 5/10 (önce 4)

**Ne iyileşti:** Barkod ve katı kama gitti (12 px aralık, 4 px yuvarlak uçlu çubuklar). Yön artık ekran kenarında değil, yerçekimi tarafındaki yüzeyin önünde dişler olarak. ≡ node gitti, eksantrik halka geldi. Çevrilmede eski dişler sönüp yenileri node'dan dışarı doğru çıkıyor; çevrilmeden 0.12 sn sonra yeni tavan dişleri node'un iki yanında ~5 birim çıkmış, uçlarda henüz yok. Olay okunuyor.

1. **Göz ucu:** Dinlenmede dişler %22 karışım (~1.5:1). Oyuncu yüzeyin yanındaysa okunuyor; odanın ortasında (en yakın yüzey ~7 birim) göz ucunda kayboluyor. Tasarımcı da söylemiş.
2. **Sınır:** **Tasarımcının riski doğrulandı:** 6→12 px uzunluk farkı uzaktan görünmüyor; sınır artık "kesikli bir dikey çizgi" ve yönü söylemiyor. Yönü yalnızca tavandaki soluk dişler veriyor. İlk turda B-V1'in tek güçlü yanı tam olarak buydu; bu revizyonda kayboldu.
3. **Sessizlik:** Dinlenmede hiçbir şey kıpırdamıyor; setin en sessizi. Dişler zeminin önünde bir sıra gri çubuk: "çit/dikiş/ray" gibi duruyor.
4. **Çevrilme:** Dişler 0.3 sn tam indigo, sonra 0.4 sn'de sönüyor. Olay yalnızca tavan ve zemin boyunca; odanın ortası boş kalıyor, node pop'u ve yüzeyler arasında görsel bağ zayıf. Tam koyu dişler zeminin hemen üstünde bir an **küçük çıkıntı/diken sırası** gibi; uçlar yuvarlak olduğu için diken okuması sınırlı.
5. **Node:** Koyu mor disk, kaydırılmış kâğıt deliği. Uzaktan çok net, "can simidi / göz" gibi; tutunulur okunuyor. İlerleme yarım hızda yaylı dönüş + çeyrek turda 1 px sarsıntı; sallanırken ince, hissedilmesi zor.
6. **Çakışma:** Yasak listeyle yok. C ile aynı işi aynı yerde yapıyor (aşağıda).
7. **Arka plan / CRT:** Dişler 4 px kalın, CRT'de kalır. Soluk tonda arka planın pastel noktalarıyla aynı değer bandında.
8. **Shader:** Çok ucuz, iddia doğru.
9. **Oyun mu web mi:** Dişler dünyaya ait bir işaret; tarak bir cetvel gibi.

**Uygulanmayan not:** *Yay aşmasını ~%20'de tutmak:* **Haklı.** Fazla aşma ara durumlarda kalın tarafı geri savuruyor, ilerleme geri gidiyormuş gibi görünüyor; sezgisi doğru.

## C-r2 · Düşen gölge — 5/10 (önce 5)

**Ne iyileşti:** Oda tonu, hüzmeler, statik gölgeler (hayalet platform, çift diken) ve Pokéball gitti. Gökkuşağı node'u artık solmuyor. Node tek renk teal elmas, kâğıt göbekli: setteki tek gerçekten farklı node silüeti. Pasta yelpazesi yok. Sınırdan geçerken kamanın oyuncunun hizasında açılması çok iyi bir "geçilir" tepkisi. Çıkış önizlemesi doğru bir ekleme.

1. **Göz ucu:** Fikrin kalbi olan temas gölgesi **yüzey şeridinin üstüne düşüyor**: şerit %25, gölge %20–45 aynı lacivert. Tavanda ikisi birbirine karışıyor; yükselen oyuncunun gölgesini ancak aradığımda bulabildim. Önizleme gölgesi (%15) şeridin üstünde görünmüyor.
2. **Sınır:** **Tasarımcının riski doğrulandı ve beklenenden ağır:** tek parça dikey koyu çubuk + 3 px açık çizgi, tavan şeridiyle birleşip bir **L** yapıyor. Bu ince bir duvar ya da kapı kasası okuması. Kalınlık farkı (0.4→0.2 birim) uzaktan seçilmiyor. Açılma tepkisi ancak oyuncu değince görünüyor; o noktada oyuncu zaten kararını vermiş oluyor.
3. **Sessizlik:** Dinlenmede hiçbir şey kıpırdamıyor, oda temiz. İyi.
4. **Çevrilme:** **Tasarımcının riski doğrulandı:** 0.25 sn boyunca zemin şeridi tam `#30346D`, 0.6 birim yüksek: zemine yapışık **katı bir basamak/platform** gibi. Yeni sorun: node gölgesi de aynı anda tam koyu olunca, node'un hemen yanında **ikinci bir elmas** duruyor; hangisine tutunulacağı bir an karışıyor. Node'dan dışarı süpürme doğru.
5. **Node:** Elmas iyi: köşeli, tek renk, kontur + göbek "tutunulur" diyor. Gölgenin oyuncuyla 1:1 dönmesi ve çeyrekte uzaması fikri iyi, ama dinlenmede soluk gri bir gölge "kirli" duruyor, çevrilmede ise ikiz node oluyor.
6. **Çakışma:** Yasak listeyle yok. B ile yüzey şeridi/dişleri fikri aynı.
7. **Arka plan / CRT:** "Aşağı" halde zemin şeridi sıradan bir zemin gölgesi; tasarımcı da söylemiş, doğru.
8. **Shader:** Temas gölgesi tek ray + sprite, ucuz. Node uzun gölgesi ikinci sprite. Uygulanabilir.
9. **Oyun mu web mi:** Dünyaya ait (ışık/gölge), ama sınır mimari bir parça gibi.

**Uygulanmayan/değiştirilen notlar:**
- *Ton basamağı yerine konik gölge kaması:* **Gerekçe doğru, sonuç yanlış.** Oda tonu kalkınca basamak kalmıyordu, haklı. Ama tek parça kama duvar okuması getirdi; kesikli olmalıydı.
- *Node gölgesi oyuncuya doğru dönsün:* **Haklı**, tutunduğu an sıçrama yok.
- *Sarı yerine kâğıt göbek:* **Haklı.** Sarı göbek normal node'un dili.
- *Çıkıntıların önünde şerit yok:* **Haklı.**
- *Çıkışta da önizleme:* **Haklı**, iyi ekleme (ama görünmüyor, bkz. 1).

## D-r2 · B yüzü — 4.5/10 (önce 5)

**Ne iyileşti:** Eğrilik eşlemesi sarkmaya çevrildi (∪ aşağı, ∩ yukarı) ve kalınlık ipucu eklendi; yön artık tek bir anlama dayanmıyor. Aralık 2.5 birim, opak açık ton, node çevresinde 3 birim boşluk. Çevrilme dalgası çok iyi: 0.12 sn'de node çevresindeki çizgiler düzleşip koyulaşmış, uzaktakiler hâlâ eski eğride. Oluklar, sarı etiket, pasta gitti. İlerleme diskin kendi deliklerinde.

1. **Göz ucu:** Aşağı halde ∪ sarkma + kalın alt çizgiler okunuyor. Yukarı halde ∩ yaylar "kemer/köprü" gibi, sarkma okuması zayıf; kalınlık yedeği iş görüyor. Test edilmeden kesin değil (tasarımcı da söylüyor).
2. **Sınır:** Kancalar mürekkep, 3 px, sınırın yerini net gösteriyor. Ama **tasarımcının "J/şemsiye sapı" riskinden daha kötü bir okuma var:** kısa kıvrık siyah uçlar dikey bir sıra halinde **✓ onay işareti** ya da gülen ağız gibi duruyor. UI çağrışımı güçlü.
3. **Sessizlik:** Yaylar hâlâ odanın tamamını kaplıyor ve oyuncunun arkasından geçiyor; ilk tura göre çok daha az ama setin en kalabalık alanı.
4. **Çevrilme:** Node'un tık yarım turu + dalga + %60 tepe 0.25 sn. Setin en iyi iki çevrilmesinden biri (A ile birlikte).
5. **Node:** **Ciddi sorun:** yukarı halde düz siyah disk + üstte küçük dikdörtgen kulakçık = **çizgi film bombası** (siyah top + fitil kapağı). Tutunulacak bir nesne değil, kaçılacak bir tehlike okunuyor. Aşağı halde ters bomba / anahtar deliği / balon. **Tasarımcının telefon kadranı riski doğrulandı:** 7–8 delik açıkken disk çevirmeli telefon kadranı ya da bowling topu. İlerleme okunuyor, ama nesne yanlış.
6. **Çakışma:** Yasak listeyle doğrudan yok. Bomba okuması tehlike öğeleriyle (diken, asit) aynı anlam ailesine düşüyor; bu bir tutunma noktası için en kötü yer.
7. **Arka plan / CRT:** Odadaki en koyu nesne; uzaktan çok net. Yaylar pastel konturlardan açık eğri olmalarıyla ayrılıyor.
8. **Shader:** Ucuz, iddia doğru.
9. **Oyun mu web mi:** Alan dünyaya ait bir doku; kancalar ve node ikon.

**Uygulanmayan notlar:**
- *Kenar çentikleri yerine iç delikler:* **Haklı.** Benim önerim siyah diski dişliye çeviriyordu (testere/güneş zamanlayıcısı); bunu fark edip değiştirmesi doğru karar.
- *5 kişilik test:* **Haklı**, bunu ancak kullanıcı yapabilir.

---

## Yakınsama: tasarımlar birbirine fazla benzedi mi?

**1. Node'dan dışarı yayılan çevrilme dalgası (dördünde de).** Bu bir **sorun değil**. Benim notlarımdaki ortak ilke (sebep→sonuç) ve shader'da tek bir parametre (`nodePos`, hız). Görünüşü taşıyan şey her tasarımda farklı. **En iyi taşıyan: A.** Dalga oyuncunun etrafındaki nesnelerde (taşlarda) görünüyor, yani gözün olduğu yerde. D de çok iyi (çizgiler düzleşiyor). B ve C'de dalga yalnızca tavan/zemin boyunca akıyor, odanın ortasında olay yok.

**2. Yerçekimi yüzeyinin önünde şerit/dişler (B ve C).** **Evet, fazla benzedi.** İkisi aynı yerde aynı işi yapıyor ve ikisinde de aynı iki zaaf var: oda ortasındaki oyuncuya uzak, ve "aşağı" halde sıradan zemin dekoru gibi. Biri seçilecekse **B'nin kesikli dişleri, C'nin tek parça şeridinden iyi**: tek parça koyu bant tepe anında katı platform oluyor, kesikli yuvarlak dişler olmuyor. Ama A seçilirse ikisine de gerek yok, çünkü A'nın taşları zaten odanın her yerinde.

**3. Node'lar birbirine yaklaştı.** A (yumurta, koyu yarı), B (koyu disk, kaydırılmış delik), D (koyu disk, kulakçık): üçü de "yerçekimi tarafında koyu kütle olan yuvarlak node". Yalnızca C'nin elması farklı bir aile. Bu yüzden C'nin elması yedek node olarak değerli.

**4. Sınırlar ayrıştı (iyi).** A kubbe sütunu, B kısa çubuk tarağı, C tek parça kama, D kanca sırası. Yönü taşıyan yalnızca A (kubbe yönü) ve D (kanca yönü); B'nin ve C'nin farkı uzaktan seçilmiyor.

## Sıralama

1. **A-r2 (7):** Tek tutarlı dil; göz ucu, sınır, çevrilme üçü de hedefe yakın. Tek açık soru node'un okunuşu.
2. **B-r2 (5):** En sessiz ve en ucuz; ama dinlenmede yön çok soluk ve sınır yönünü kaybetti.
3. **C-r2 (5):** Temiz oda ve en iyi node silüeti; ama sınır duvar gibi, çekirdek ipucu (temas gölgesi) görünmüyor, tepe anında katı basamak + ikiz node.
4. **D-r2 (4.5):** Alan ve çevrilme iyileşti, ama node bombaya, kancalar onay işaretine dönüştü; ikisi de kolay düzelmez çünkü siyah disk + çıkıntı ailesi zaten oraya çekiyor.

---

## Kullanıcıya öneri (sade)

**İleri gidecek yön: A (Safra).** Yerçekimi yönü, yerçekimine doğru "batan" küçük yarım dairelerle gösteriliyor; büyüdükleri ve koyulaştıkları taraf yerçekiminin tarafı. Sınır, aynı şekilden kalın bir kesikli sütun. Node, aynı yarım dairenin büyüğünü taşıyan bir halka; tur dönerken halkaya küçük ağırlıklar ekleniyor, tur bitince her şey node'dan dışarı doğru takla atıyor.

**Yedek parça: C'nin teal elması** (gölgesiz, kâğıt göbekli). A'nın node'u oyunda "böcek" ya da "bomba" gibi görünürse, A'nın alanını ve sınırını koruyup node olarak bunu kullanın; ilerlemeyi elmasın kenarına eklenen küçük kubbelerle gösterin.

**Gerek olmayanlar:** B ve C'nin yüzey şeritleri (A'nın alanı aynı bilgiyi zaten veriyor), D'nin siyah diski (bomba).

**Oyunda (Unity, gerçek CRT, gamepad) bakmanız gereken 5 şey:**

1. **Odanın ortasında, gözünüz karakterdeyken:** aşağı ve yukarı halde yönü aramadan anlıyor musunuz? Özellikle "aşağı" hali normal bir odadan ayrılıyor mu?
2. **Kısmi bölgeye yürürken, girmeden önce:** sınırdaki kubbe sütunundan öbür tarafta ne olacağını anlıyor musunuz? Sütun bir duvar ya da perçin sırası gibi mi duruyor?
3. **Node'a odanın öbür ucundan bakınca:** "buna kancayla tutunurum" mu diyorsunuz, yoksa "bu bir böcek/bomba, kaçmalıyım" mı? Gökkuşağı node'unun yanında farklı görünüyor mu?
4. **Sallanırken:** node'a doğrudan bakmadan turun ne kadarının kaldığını hissediyor musunuz (halkadaki küçük ağırlıklar)?
5. **Çevrilme anı ve uzun oturum:** node'dan yayılan takla "bunu ben yaptım" diye okunuyor mu? Hızlı oynarken 0.3 sn'lik koyulaşma dikenlerin ya da karakterin önüne geçiyor mu? 5 dakika sonra odadaki küçük taşlar yorucu ya da kirli geliyor mu?
