---
name: seviye-tasarimi
description: Rock The Game odası ya da oda dizisi tasarlanırken, planlanırken, zorlaştırılıp kolaylaştırılırken veya var olan bir oda değerlendirilirken kullan. "oda planı", "level design", "seviye fikri", "bu oda neden sıkıcı/zor/haksız", "bu mekaniği nasıl öğretelim", "zorluk sırası", "node'ları nereye koyayım", "yıldızı nereye koyayım" gibi isteklerde geçerli.
---

# Seviye tasarımı

Bir oda, oyuncunun bedeniyle yaşadığı küçük bir olaydır: "duvara tırman, dikenler seni duvardan koparsın, son anda node'u yakala." Önce olay yazılır, sonra yerleşim. Mekanik listesi olay değildir.

Bu skill plan üretir. Odayı kurmak, `TASKS.md`'ye yazmak ve hissin iyi olup olmadığına karar vermek kullanıcının işidir ya da onun onayını ister.

## Ne zaman hangi dosya

| Dosya | Ne zaman oku |
|---|---|
| `references/ornek-odalar.md` | Her tasarımdan ve değerlendirmeden önce. Kullanıcının odaları nasıl zorlaşıyor, Claude'un odaları neden tutmadı |
| `references/plan-sablonu.md` | Her oda planında. Plan bu şablonun doldurulmuş halidir. |
| `references/olculer.md` | Koordinat, boşluk, node aralığı ya da zorluk yazmadan önce |
| `references/kaliplar.md` | Fikir ararken, bir mekaniği öğretirken, odaları sıralarken |
| `docs/seviye-tasarimi-arastirmasi/` | Bir kuralın kaynağı sorulunca (dört rapor, İngilizce) |

## Kim yapar

Oda planı tek elden ve toplu üretilmez. Kullanıcının kararı (2026-12-25; toplu üretilen 30 oda beğenilmedi ve silindi):

1. **Önce fikir, seçim kullanıcının.** Kullanıcıya üç kısa fikir gösterilir: olay, soru, iskelet, onu ne öldürür. Kullanıcı seçmeden koordinat, ölçüm ve çözücü yok. Kullanıcı fikri zaten verdiyse ya da var olan bir odayı değiştirtiyorsa bu adım geçilir.
2. **Her oda ayrı bir agent'a** verilir: `references/tasarimci-gorevi.md`. Tek oda, uzun düşünme. Agent önce yalnız fikirleri getirir, seçimden sonra aynı agent yerleştirir.
3. **Ana oturum** odayı kendisi yargılar, ayrı eleştirmen agent açılmaz (kullanıcı kararı): `references/elestirmen-gorevi.md`. Oda fazla mı boş, fazla mı sıkı?
4. **BAŞTAN** çıkarsa yeni üç fikirle 1. adıma dönülür, **DÜZELT** çıkarsa zayıf vuruşu yeniden tasarlar; sonra yeniden yargılanır. **DENENMEYE HAZIR** almayan oda kullanıcıya hazır diye gösterilmez.
5. Prefab, kullanıcı planı gördükten ve onayladıktan sonra kurulur.
6. Yeni bir seride önce **bir** oda kurulur ve kullanıcı oynar. Zorluğu tutmadan sonraki odalar tasarlanmaz. (45–95 hiç oynanmadan üretildi; 45–88 kolay, 89–95 geçilmeze yakın çıktı.)

**Şu anki ihtiyaç:** öğreten oda değil; mekanikleri bilen oyuncuyu sınayan, öldüren odalar. Öldüren oda, geçilmez oda değildir: örnek zorluk kullanıcının 13, 15, 16, 20 ve 31. odalarıdır.

## Adımlar

1. **Bağlamı oku.** `docs/GDD.md`, kullanılacak mekaniğin `docs/systems/` belgesi, `TASKS.md`'deki seviye fikirleri. Önceki odalara bak: oyuncu bu mekaniği daha önce nerede öğrendi? (`scripts/mekanik_odalari.py`)
2. **Olayı yaz.** Tek cümle, fiillerle. Oyuncu ne hissediyor: gergin ve yavaş mı, tek nefeste akış mı?
3. **Biçimi seç.** Yerleşimden önce odanın biçimini, amacını ve yönünü yaz (`references/kaliplar.md` → "Oda biçimleri"). Önceki planlara bak (`docs/oda-planlari*.html`): art arda iki oda aynı biçimi kullanmaz.
4. **Soruyu yaz, iskeleti seç.** Odanın sorduğu tek şey nedir? Hangi iskeletle soruyor (`references/kaliplar.md` → "İskeletler")? Büyüyen tekrar seçildiyse her gelişte neyin değiştiğini, tek an seçildiyse hazırlığın ne olduğunu yaz.

   **Burada dur:** üç fikri kullanıcıya göster, seçmesini bekle.
5. **Vuruşlara böl.** Bir vuruş 1–3 harekettir. Her vuruş için öncekinden farkını, küçük hatada nerede toparlanıldığını ve büyük hatada ne olduğunu yaz.
6. **Koordinat ver ve ölç.** Zorunlu her geçişi `python .claude/skills/seviye-tasarimi/scripts/olcu.py` ile ölç (`--help`). Payı plana yüzde ya da milisaniye olarak yaz. Pay odanın zorluğuna uymuyorsa yerleşimi değiştir. Betiğin ölçmediği geçişi elle hesaplayıp "hesaplandı" yaz; hesaplanamıyorsa "ölçülmedi" yaz. Tek tek pencereler yetmez: iki toparlanma noktası arasındaki zincirin toplamını da hesapla (`olculer.md` → "Zincir").
7. **Yanlış yolları ara.** Oyuncu ilk bakışta nereye gitmeye çalışır? Her yanlış yol ya gerçekten çalışır ya da ilk bakışta imkânsız görünür. Odanın sorusunu tamamen silen kolay yolu kapat. Super, hyper, wallbounce gibi usta kestirmelerini plana yaz ve bırak.
8. **Kamerayı seç, ekranı kontrol et.** Varsayılan kamera yaklaşık 43 × 24 birim gösterir (boy 12). Boyu odaya göre seç: geniş salınım odası uzak, baca yakın. Oyuncu karar verirken ineceği yeri ya da sıradaki node'u görüyor mu?
9. **Şablonu doldur, haritayı çiz.** Tasarım anlatımı için ölçekli SVG harita kullan. Yerleşimi olan her odayı, tasarımcı agent kullanılmasa da `docs/oda-verisi/<kimlik>-<ad>.json` olarak yaz: kullanıcının tabletindeki çizim tahtası oradan okur, oda kendiliğinden düşer. `durum` önce `taslak`, yargıdan DENENMEYE HAZIR çıkınca `hazir`.
10. **Gözden geçir.** Aşağıdaki beş maddeyi ve hatırlatmaları çalıştır, takılanı düzelt, sonra sun.

## Kurallar

**Biçim.** Oda, mekaniği değiştirince geriye kalan şeyle ayırt edilir: oyuncu nereye gidiyor, neyi değiştiriyor, neye karar veriyor. "Soldan gir, kolay halini geç, asitli halini geç, sağdan çık" bir biçimdir ve bir dizide en çok dört odada bir kullanılır. Tek mekanikli oda geçerlidir ve çoğu zaman daha iyidir. Birden çok mekanik varsa biri öbürünün sonucunu değiştirir: yolunu açar, kapatır ya da bozar. Yan yana duran iki mekanik birleşme sayılmaz. Mekanik sayısını artırmak zorluk değildir.

**İskelet.** Odanın soruyu sorma biçimidir; tek doğrusu yoktur. En sık görüleni **büyüyen tekrar**dır: aynı soru 3–6 kez gelir, her seferinde tek şey değişir (tehlike sayısı, yön, yükseklik, tempo, basılacak yer). Kullanıcının 36 odasının yaklaşık 15'i böyledir, geri kalanı değildir: tek an, okuma bulmacası, fiil dizisi, yan yol, toplama, nefes. Art arda iki oda aynı iskeleti kullanmaz. İskelet ne olursa olsun: soru bir kez geliyorsa o an odayı taşıyacak kadar güçlü olur, her harekette yeni ve bilinmeyen bir kural gelmez, değişmeyen tekrar yalnız uzatmadır.

**Baskı ve toparlanma.** İkisi birlikte bulunur. Parçalar arasında bol zemin yoktur, ama küçük hatadan sonra tutunacak bir duvar, node ya da raf vardır. Hedef nokta değil alandır: birkaç birimlik duvar, 4 birimlik raf. Bir hata sonraki hareketi imkânsızlaştırmaz.

**Dar yer seyrektir.** Çoğu tuş geniştir. İki toparlanma noktası arasında ikiden çok dar tuş (≤ 150 ms) ya da 50 ms'nin altında bir pencere **uyarıdır, yasak değildir**: kullanıcının 10-New, 11-New ve 16. odalarında 33 ms, bir zincirinde 4 dar tuş var. Uyarı çıkan yere plana gerekçe yaz (`olculer.md` → "Uyarı"). Zincir çarpar: her biri %90 başarılan beş hareket, arka arkaya yaklaşık %59 eder. Sertleştirirken bir ya da iki eksen oynat. Bilgi saklamak zorluk ekseni değildir.

**Dash can simididir.** Ana yolda bırakış hatasını kapatır. Dash'i zorunlu kılan vuruş da olur (31, 7-New); o zaman hedef geniş bir alandır ve dash inişte geri gelir. Dash'i harcatıp sonraki hareketi dash'siz bırakan vuruşlardan zincir kurma.

**Tehlike hareketin sınırıdır.** Diken sallanma yayını ya da uçuş çizgisini izler, ya da kestirmeyi kapatır. Yüzey kaplaması değildir. Ana ceza zemindir; duvarların çoğu tutunulur kalır. Hareketli tehlike duraksayanı cezalandırır, hızlı gideni korur.

**Güven tempoyu belirler.** Bol güvenli yer, zor hareket: yavaş ve gergin. Güvenli yer yok, kolay hareket, kısa yol: akış. Oyuncu tamamen güvendeyse sor: oda neden burada bitmiyor? Uzun odada (~90 birimden sonra) araya checkpoint konur.

**Öğretme sırası.** Yalnız yeni bir mekaniği öğreten oda için geçerlidir; bilinen mekaniklerle kurulan oda bu basamakları kendi içinde yinelemez. Bir mekanik dört odada büyür: ölümsüz yerde tek başına → tek tehlikeyle → başka bir kullanımıyla → bilinen bir mekanikle birlikte. Yeni bir şeyi öğreten oda, başka yeni bir şey istemez. İstenen odalar arasında basamak eksik kalıyorsa (ör. yalnız kolay ve zor istendi) planı yap, eksik odayı bir cümleyle söyle. İlk sallanma ölüm çukurunun üstünde olmaz; altta su, alçak zemin ya da tırmanılabilir duvar olur.

**Yanlış yapınca.** Ölüm hemen gelir, nedeni ekranda görünür, oyuncu denemeye birkaç saniyede döner. İlk denemede ölmek beklenir ama şart değildir; oyuncu odayı gördüğü için ölmelidir, bilemeyeceği bir şey yüzünden değil. Ölünce döngüler aynı noktadan başlar; oyuncu bekletilmez.

**Yıldız.** Oyuncunun kendi seçtiği zorluktur ve seyrektir: çoğu odada yıldız yoktur, planda "Yıldız: yok" yazar. Konan yıldız genelde şu iki türden biridir:

1. **Rotada, ulaşması zor.** Asıl yolun üstünde durur ama aynı hareketi belirgin biçimde daha dar payla ister.
2. **Kendi meydan okuması.** Odanın içinde ayrı bir köşe. Odanın iki mekaniğine üçüncü bir mekanik eklenir ve yıldıza asıl yoldan farklı bir şekilde ulaşılır. Üçüncü mekanik daha önce öğretilmiş olur ve öbür ikisinin sonucunu değiştirir. Ör. node + sapan odasında: bacadan çık, havada kelebeğe dash at, dolan hakla ikinci node'dan yıldızın yarığına fırla.

Kolay yıldız (ör. "zıpla, yukarı dash at, al") arada bir olur, alışkanlık olmaz. Yıldız yanlışlıkla ana yol sanılmaz ve ana yol bittikten sonra eklenir. Payı da asıl yol gibi ölçülür; yıldızı alan oyuncunun dönüş yolu yazılır.

**Dizi.** Zorluk testere gibi gider: yüksel, düş, daha yükseğe çık. Zor odadan sonra nefes odası gelir. Yeni mekanik zorluğu düşürerek başlar.

## Sunmadan önce

**Geçersiz kılan beş madde.** Biri tutmuyorsa oda sunulmaz:

1. [ ] **Okunuyor:** odanın sorusu haritaya bakınca, metin okumadan anlaşılıyor
2. [ ] **Geçiliyor:** son yerleşimde her zorunlu geçiş ölçüldü ya da hesaplandı; ölçülemeyen "ölçülmedi" diye açıkça yazıldı; havadaki oyuncu çaresiz kalmıyor
3. [ ] **Atlanmıyor:** odanın sorusunu silen, kolay bulunan bir yol yok
4. [ ] **Ne boş ne sıkı:** büyük hata öldürüyor ya da belirgin yer kaybettiriyor; küçük hatanın toparlanma yeri ya da kısa bir yeniden denemesi var (nefes odasında tehlike aranmaz)
5. [ ] **Adil:** öldüren şey ölmeden önce ekranda görünüyor, rastgele değil

**Hatırlatma.** Tutmayan madde odayı düşürmez; plana bir cümle neden yazılır:

- Biçim ve iskelet: mekanik adları silinince önceki planlardan ayırt ediliyor; bir önceki odayla iskelet aynı değil; birden çok mekanik varsa biri öbürünün sonucunu değiştiriyor
- Pay: zincir hesabı yazılı, dar tuş ve 50 ms uyarıları gerekçeli; hiçbir boşluk "belki geçilir" bandında (%90–140) yanlış yol açmıyor
- Teknik: super, hyper, wallbounce ve gecikmeli zıplama ana yolda zorunlu değil, usta kestirmeleri yazılı; mekaniğin öğretildiği oda yazılı
- Ekran ve tempo: kamera boyu odaya göre, sıradaki hedef karar anında görünüyor; ölünce yerde beklemeden başlanıyor
- Yıldız: yoksa "yok" yazılı; varsa türü, payı, dönüş yolu ve ölünce ne olduğu yazılı
- Gamepad'de cevaplanacak 2–4 soru yazılı

Kural ile kullanıcının odası çelişirse kuraldan şüphelen, odadan değil.

Raporda ölçülen, hesaplanan ve tahmin edilen ayrı söylenir. Simülasyon oynanmış sayılmaz. Çözücü kusursuz tuşlarla **bir** yolun var olduğunu gösterir; odanın insan için geçilebilir ya da zor olduğunu göstermez. Bulamaması da geçilmez demek değildir (31'i bulamadı).

## Tabletten gelen çizim

Kullanıcı "çizime bak" derse: `node tools/cizim-tahtasi/oku.js` en yeni çizimi yazıya döker (klasör verilirse onu). `resim.png`'yi de aç; el yazısı ve oklar yalnız orada okunur.

- Yeşil (`sevdim`): sevdiği yer, düzeltirken koru. Kırmızı (`begenmedim`): beğenmediği yer. Mor (`ekle`): eklenmesini istediği. Mavi: oyuncu yolu. Siyah: not. Parça adları (`nodes[2]`) `docs/oda-verisi` dizinleridir; "kutusuna giren" listesi yaklaşıktır, resimle doğrula.
- Yeni odada zemin ve asit kareleri kesindir. Serbest çizgiler (diken, platform, ped, hareketli) yaklaşıktır, en yakın mantıklı ölçüye oturt.
- Anladığını aynı klasöre `oda.json` yaz (`docs/oda-verisi/README.md` biçimi, düzeltmede eski veriden başla). Sitede "Onayını bekleyenler" altında çıkar. Neyi nasıl okuduğunu ve emin olmadıklarını kısaca söyle.
- Kullanıcı okumanı onaylamadan bu çizimi `docs/oda-verisi`'ne ve prefab'a işleme. Ölçüm ve değerlendirme kuralları bu çizimler için de geçerlidir, ama kullanıcının tasarımını kendiliğinden değiştirme. Onaylanıp işlenince çizim klasöründeki `oda.json`'u sil; "Onayını bekleyenler"den düşer, çizimin kendisi kalır.

## Var olan odayı değerlendirirken

Önce beş maddeyi, sonra hatırlatmaları oda haritası üstünde çalıştır. Oynanış belirtisi varsa önce onu yorumla:

| Belirti | Olası neden | İlk denenecek |
|---|---|---|
| Ölümler tek noktada | Pay dar ya da tehlike haksız | O geçişi ölç, tehlikeyi yarım birim çek |
| Uzun süre, az ölüm | Yol okunmuyor | Yanlış yolu kapat, hedefi göster |
| Ölüm yok, ilerleme yok | Kural anlaşılmadı | Öğreten odayı ya da yan dalı ekle |
| Aynı ölüm, gelişme yok | Kural öğretilmemiş | Bir önceki odada tek başına sor |
| Zor ama sıkıcı | Soru büyümüyor, oda yalnız uzun | Tekrarlardan birini at ya da her birine bir değişiklik ver |
| Kolay, bir kez geçilip unutuluyor | Tek an zayıf ya da her parçadan sonra ada var | Adaları kaldır; anı güçlendir ya da soruyu değiştirerek tekrarla |
| Neredeyse geçilmiyor | Dar tuşlar dinlenmeden diziliyor, her hareket yeni kural | Araya tutunacak yer koy, dar tuşu azalt; başka tehlike ekleme |

Play'de ölüm ve rota izleri kendiliğinden kaydedilir (`docs/systems/level-tools.md` → OA9). Oynayan birini izlerken yardım etme, sonra sor.
