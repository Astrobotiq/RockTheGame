# Mod ekranı: "Kumanda" düzeni

*2026-12-19, plan. Yön seçildi: **A · Kumanda**. **Onaylandı** (2026-12-19), uygulandı (`feature/sallanma-stick`; ME1–ME9, geliştirici 2026-12-19'da denedi ve onayladı); task'lar `TASKS.md`'de ME1–ME9. Mockup: [`ui-research/mod-secim-v2/index.html`](ui-research/mod-secim-v2/index.html) (https://claude.ai/artifact/2fWk2uSSPgeGpsd7Sr3df3). Bu plan, [`otomatik-nisan-plani.md`](otomatik-nisan-plani.md) §4b'deki "iki levha" (M1) kararının ve [`sallanma-stick-secenegi-plani.md`](sallanma-stick-secenegi-plani.md) §5'teki satırın yerine geçer. Ayarların kendisi ve oynanış değişmez.*

## Amaç

Oyuna girerken iki soruyu (nişan, sallanma) **eşit ağırlıkta** sormak ve seçilen kombinasyonun ne yaptığını **tek canlı resimde** göstermek.

Şimdiki ekranda nişan dev levhalarla, sallanma sıkışık bir yazı satırıyla soruluyor; sarı hem "seçili" hem "odak" anlamında; stick'lerin işini gösteren bir şey yok.

**Hedef değil:** ayrı bir deneme odası açmak (bkz. "Deneme"), yeni ayar eklemek, options ekranını yapmak (ON8), oynanışa dokunmak.

**Olursa başarısızlık sayılır:** kumandanın oyundakinden farklı bir stick göstermesi; "olduğu gibi kalsın" diyenin A'ya birden fazla basması; hareketin yazıyı okutmaması.

## Ekran

```
 how do you          ║        .-""""-.        [A play · X try · B back]
 want to play?       ║      /  o    o  \
                     ║     |    \ canlı |
 aim                 ║     |     @ sahne|
 [normal][assisted]  ║      \          /
                     ║     LT '-.__.-' RT
 swing               ║     ( (o)  +  :: )
 [each arm][left st.]║     (  swing (o) )
                     ║      \_/  aim \_/
 açıklama cümlesi    ║
```

Yerler mockup'tan, 1920×1080 canvas, **merkez (0, 0), y yukarı**. Hepsi başlangıç değeridir:

| Öğe | Yer | Boy |
|---|---|---|
| Başlık | sol kenar x −864, ilk satır y 330 | 86, satır aralığı 86, 3° eğik, 10 derinlik |
| `aim` / `swing` seçenekleri | y 62 / y −222, merkez x −718 ve −426 | 276×104 levha, yazı 46 |
| Soru adları | seçeneklerin 74 üstünde, sol x −856 | 40, odakta 46 |
| Halka imleç | x −904, odaktaki sorunun hizasında | yarıçap 23 |
| Kiriş | x −208 | 24 kalın, ~1,7° eğik |
| Sahne diski | (390, 88) | yarıçap 400 / 354 / 324 |
| Kumanda | (390, −302) | mockup ölçüsünün 0,94'ü |
| Açıklama | sol x −864, y −436, en çok iki satır | 25 |
| Tuş ipucu | sağ üst, sağ kenar x 935, y 462 | "X try" ile genişler; diske binmemeli (gerekirse disk biraz aşağı iner) |

### Renklerin tek anlamı

| Renk | Anlamı |
|---|---|
| Sarı dolgu | Odaktaki sorunun seçili cevabı (kumandada: basılı tetik) |
| Ink dolgu, kâğıt yazı | Öbür sorunun seçili cevabı |
| Beton dolgu | Seçili değil. **Saydamlık kullanılmaz**, betonda gri lekeye dönüyor |
| Kobalt `#2343c8` | Sallayan stick |
| Kırmızı | Nişan alan stick |
| Gri | O an boşta |

Renk tek ipucu değil: stick altında `swing` / `aim` / `free` etiketi, odakta halka imleç var.

### Metinler

| Yer | Metin |
|---|---|
| Başlık | `how do you want to play?` |
| normal | `aim with the stick. full control.` |
| assisted | `nearby nodes are picked for you. just pull the trigger.` |
| each arm | `each stick swings its own arm.` |
| left stick | `the left stick always swings, whichever arm holds on.` |

`left stick` metni değişiyor: eskisi ("aim with the right one") assisted nişanda doğru değildi. Alt başlık ("you can pick again every time you start") kalkar; mockup'ta yok.

### Girdi

- Yukarı/aşağı soru değiştirir, sol/sağ cevabı. Sol stick ve D-pad; çapraz itmede baskın eksen (bugünkü kural).
- A nereden basılırsa basılsın iki ayarı birden kaydeder ve devam eder. B kaydetmeden döner.
- X denemeyi açar (bkz. "Deneme").
- Odak `aim`'de, cevaplar kayıtlı değerlerde başlar. Ekranı hiç onaylamamış oyuncuda önerilen ikili seçilidir (ME9).

## Canlı sahne

~6,7 saniyelik kesintisiz döngü: sol kolla soldaki node'da bir salınım, kısa uçuş, sağ kolla sağdaki node'da bir salınım, geri uçuş. Karakter ve eldivenler oyunun gerçek sprite'ları.

| Ayar | Sahnede görünen |
|---|---|
| normal | Uçuşta atacak kolun stick'i node'a döner (kırmızı), kesik çizgi ve nişangâh çıkar |
| assisted | Stick nişan almaz; node'da dönen kobalt halka ve LT / RT etiketi çıkar |
| each arm | Sağ kolda sallanırken **sağ** stick mavi oynar |
| left stick | Sağ kolda sallanırken de **sol** stick mavi oynar |

Stick altındaki sabit etiketler:

| | Sol stick | Sağ stick |
|---|---|---|
| normal + each arm | swing, aim | swing, aim |
| normal + left stick | swing, aim | aim |
| assisted + each arm | swing | swing |
| assisted + left stick | swing | free |

`free` "kullanman gerekmiyor" demek. Assisted'da eğik sağ stick sağ kolu hâlâ yönlendirir (K2); ekran bunu anlatmaz, sadelik için.

Ayar değişince döngü baştan başlamaz, aynı andan yeni kurallarla sürer. `swing` sorusuna ilk geçişte ise sahne sağ kolla salınıma atlar: fark yalnız orada görünüyor, oyuncu saniyelerce beklemesin. Bu atlama mockup'ta yok, Unity'de görülüp karar verilir.

## Deneme ("X try", geliştirici kararı 2026-12-19)

Oyuncu hiç sallanmadan "hangi stick'le" sorusunu cevaplayamaz. X'e basınca diskin kontrolü ona geçer; **ayrı oda yok**.

- **Giriş:** iki node'dan biri kayıp çıkar, öbürü ortaya gelir. Karakter **sağ kolla** asılı başlar, çünkü iki ayarın farkı yalnız sağ kolda görünür. Sorular soluklaşmaz, geri çekilir; disk ve kumanda biraz büyür.
- **Sallanma:** seçili swing stick ayarı geçerlidir. Kumanda oyuncunun gerçekten bastığı stick ve tetiği gösterir; o an işe yaramayan stick gri kalır.
- **Kol değiştirme:** LT sol kola, RT sağ kola geçirir, hız korunur. Tetik basılı tutulmaz ve bırakınca düşülmez.
- **Çıkış:** B seçeneklere döner, cevaplar ve odak aynı kalır. A denemeden de kaydedip oyuna girer. X denemede bir şey yapmaz.
- Deneme sırasında sol stick sallar, seçenek değiştirmez. Çıkınca stick ortaya dönmeden gezinme başlamaz; yoksa basılı stick cevabı değiştirir.
- Açıklama satırı: `LT / RT swaps arms. swing with the stick that lights up.`
- Tuş ipucu: `A play · B options`.

**Yok:** yürüme, zıplama, düşme, ölüm, node'dan node'a uçuş, nişan, çift kanca, sapan. Normal / assisted farkını otomatik sahne göstermeye devam eder.

### Denemede nişan (ME8, onaylandı 2026-12-19)

Geliştirici: "swing'i try edebilip aim'i edememek saçma". İki soru eşit sorulduğu için ikisi de denenir. Bu bölüm, yukarıdaki "Giriş" (tek node), "Kol değiştirme", açıklama satırı ve "Yok" listesindeki "nişan" ile "node'dan node'a" maddelerinin yerine geçer.

- **Üç node:** solda, sağda ve üstte. Karakter sağ kolla birinde asılı başlar. İki node yetmez: assisted'ın *seçtiği*, normal'de *senin seçtiğin* ancak birden çok aday varken görülür.
- **Boştaki kolun tetiği atar:** kol hedef node'u yakalar, öbür kol bırakır, hız korunur, karakter yeni node'da sallanır. Kol her atışta değiştiği için swing ayarının farkı da kendiliğinden denenir.
- **normal:** boştaki kolun stick'iyle node'a doğrultulur; nişangâh hedefte çıkar, stick kırmızı yanar (stick aynı anda sallıyorsa ortası kobalt kalır, yalnız yön yayı kırmızı olur). Hedef yokken tetik çekilirse kol boşa uzanıp döner, karakter asılı kalır.
- **assisted:** oyunun seçeceği node'da kobalt halka ve LT / RT etiketi hep durur; tetik yeter.
- Asılı kolun tetiği bir şey yapmaz. **Düşme yine yok**; havada yakalamayı oyundaki swing tutorial'ı öğretir.
- Açıklama: normal `aim and pull the other trigger to grab. swing with the blue stick.`, assisted `the other trigger grabs the marked node. swing with the blue stick.`

**Kurallar oyundan okunur, yeniden yazılmaz:** assisted hedefi `AutoNodeTargeting.Pick` (ve `PlayerStatsSO`'daki ağırlıkları), normal'de boştaki kolun stick'i `SwingInput.FreeArmAim`, yakalama hızı `SwingMath.EntryTangentSpeed`. Normal'in açı kuralı (`minimumDotProduct`) bugün `NodeDetector.TryFindBestNode`'un içinde; fizik gerektirmeyen küçük bir saf seçim fonksiyonu `ModeTrySim`'e yazılır, `NodeDetector`'a dokunulmaz. Assisted'da eğik sağ stick'in sağ kolu yönlendirmesi (K2) denemede de geçerlidir.

**Başlangıç değerleri** (sahne birimi): node'lar (−190, 60), (190, 60), (0, 220); ip 150 (dünyada yine 5 birim). Tam tur atan karakter de diskin içinde kalmalı. Yakalayınca ip kısa sürede sabit boya çekilir.

**Testler:** normal'de stick'in gösterdiği node seçilir, boşa atışta tutan kol değişmez; assisted'da stick'siz atış işaretli node'u yakalar ve tutulan node'u seçmez; `normal + left stick`'te sağ stick boştaki sol kolu yönlendirir; yakalamada konum sıçramaz. Ekran görüntüsü: denemenin normal ve assisted hali, 1920×1080.

**Neden ayrı oda değil:** yeni oyuncu yürümeyi ve tutunmayı bilmeden odaya düşerdi; ya ikinci bir tutorial gerekirdi ya da sallanmayı keşfetme anı boş bir odaya kayardı. Disk yalnız "hangi stick sallıyor"u cevaplar; nişan alıp havada yakalamayı oyundaki swing tutorial'ı öğretmeye devam eder. Gerçek bir deneme odası ileride options'tan açılabilir, bu planda yok.

**Bilinen farklar:** his oyundakine yakındır, birebir değildir (gerçek oyuncu kodu çalışmaz). Tetikler oyunda basılı tutulur; aynı node'a iki kol oyunda sapan demektir, burada yalnız kol değişir.

## Yeni oyuncuya öneri (ME9, onaylandı 2026-12-19)

Yeni oyuncu iki soruyu neye göre cevaplayacağını bilmiyor. Ekran ona `assisted` + `left stick`'i önerir.

- **Etiket:** bu iki levhanın köşesinde hafif eğik, küçük `new here?` etiketi. Kâğıt dolgu, ink kenar ve yazı; sarı kullanılmaz, çünkü sarı "seçili" demek. Levha seçili olsun olmasın görünür ve levhayla birlikte hareket eder. Levha yazısına, soru adına, komşu levhaya ve kirişe binmez.
- "recommended", "easy", "beginner" yazılmaz: `normal` seçen yanlış yapıyormuş gibi hissetmemeli. Etiket metni `ModeSelectSettingsSO`'dadır.
- **İlk açılış:** ekranı hiç onaylamamış oyuncuda `assisted` ve `left stick` seçili gelir, odak yine `aim`'dedir. Daha önce seçim yapan kendi seçimini görür. B ile çıkmak onay sayılmaz ve hiçbir şey kaydetmez.
- **"Onayladı" bilgisi ayrı saklanır** (PlayerPrefs). Ayar anahtarlarına bakmak yetmez: değeri değiştirmeden onaylamak bugün hiçbir şey kaydetmiyor. Daha önce kayıtlı `NodeAimMode` ya da `SwingStickMode` anahtarı olan da onaylamış sayılır.
- `GameplaySettingsSO`'nun varsayılanı **değişmez** (`Classic` + `EachArm`): ekrandan geçmeden açılan odalar ve testler bugünkü gibi çalışır. Öneri yalnız ekranın açılış seçimidir.

**Bilinen sonuç:** güncellemeden önce oynamış ama ayarlarına hiç dokunmamış oyuncu da bir kez yeni oyuncu sayılır.

**Yayından önce:** önerinin yeni biri için gerçekten daha rahat olduğu denenmedi; ON11, SS6 ve arkadaş testi (CM19) bunu göstermeli. Göstermezse etiket ve ilk açılış seçimi birlikte kalkar.

**Testler:** hiç onaylanmamışken ekran iki öneriyle açılır; `normal` + `each arm` değiştirilmeden ya da seçilerek onaylanınca sonraki açılışta o seçim gelir; `Back` onaylanmış saymaz; eski kayıtlı tek anahtar varsa kayıtlı değerler gelir. Testler PlayerPrefs'i eski haline döndürür.

## Hareket ([`systems/ui-motion.md`](systems/ui-motion.md) listesi)

1. **Seçim:** halka imleç sorular arasında yayla kayar ve sürekli döner.
2. **Tepki:** seçilen levha büyür (0,94 → 1), odaktaki soru 12 birim sağa kayar.
3. **Sahne pozu:** kiriş her odak + cevap için sabit bir açı alır; aynı seçim hep aynı poz.
4. **Gölge çakılır:** cevap değişince levhanın gölgesi 330 hızla teper.
5. **Giriş ≤ 0,6 sn, kilitli:** başlık ve sorular soldan, disk sağdan, kumanda alttan. Bugünkü `EntranceLock` 0,5 kalır.
6. **Boşta:** diskin iç halkası nefes alır, sahne döner.
7. **Çıkış:** seçilen iki levha büyüyüp çakılır (`ConfirmHold` 0,3), sonra parçalar girdikleri yönden çıkar ve ekran söner (`ExitTime` 0,28). Üste binen damga kartı denendi, geliştirici beğenmedi, kaldırıldı (2026-12-19).
8. **Okunabilirlik:** yazılar yalnız girişte ve odak kaymasında hareket eder.

Yaylar ekranın mevcut 320/20 ayarı, giriş 220/22. Hareket hissi geliştiricinin kararı.

## Kod yapısı

Hepsi `UI/ModeSelect/` altında.

| Parça | Görevi |
|---|---|
| `ModeDemoSim` (saf) | Zaman + iki ayar → karakterin yeri, tutan kol, hedef, iki stick'in vektörü ve işi, basılı tetik, stick etiketleri |
| `ModeTrySim` (saf) | Deneme: girdi → sarkaç konumu, hızı ve tutan kol; aynı sonuç yapısını döner, sahne ve kumanda farkı bilmez |
| `ModeDemoStage` | Diskin içi: node'lar, karakter, kollar, nişangâh / otomatik hedef halkası |
| `ModeDemoPad` | Kumanda: gövde, oynayan stick'ler, tetikler, etiketler |
| `ModeSelectScreen` | Düzen, odak, girdi, giriş/çıkış. Levha, klip ve satır kodu gider |
| `ModeSelectSettingsSO` | Metinler, yerler, yaylar, sprite referansları, kobalt |

- **Ekran oyunla çelişemez:** sallayan stick'i `ModeDemoSim` kendisi seçmez, oyunun kullandığı `SwingInput.PumpStick`'e sorar. Kural değişirse resim de değişir.
- **Deneme oyunun hesabını kullanır:** `SwingMath.Pump` / `Step` ve `PlayerStatsSO` değerleri (pompa, yerçekimi, `MaxSwingSpeed`), dünya biriminde sabit 5 birimlik iple; disk yalnız ölçekler. Sabit adımla (`fixedDeltaTime`) ilerler, kare hızından etkilenmez. Yeni sarkaç formülü ya da ayrı ayar değeri yazılmaz.
- **Options'a taşınabilir:** `ModeDemoStage` ve `ModeDemoPad` ekranı bilmez, yalnız iki ayar alır. ON8 bunları yeniden kullanır; şimdiden başka bir genelleme yapılmaz.
- **Açık API aynı kalır:** `Open`, `Select`, `FocusRow`, `SelectSwingStick`, `Confirm`, `Back`; `Try` eklenir. Denemede `Back` ekranı kapatmaz, seçeneklere döner. `MainMenuUI` ve mevcut testler değişmez.
- **Çizim:** daireler `UiArc`, levhalar `UiPolygon`, beton `UiConcreteSurface`. Kumanda gövdesi içbükey, `UiPolygon` yalnız dışbükey çizer; gövde ve tetikler tek renk PNG olur (`Assets/UI/ModeSelect/`, projedeki "statik şekiller için PNG" kuralı).
- **Mesh kirlenmez:** her kare yalnız `transform` oynar; kol uzaması ölçekle yapılır. Sürekli hareket eden sahne ve kumanda ayrı alt `Canvas`'ta durur.
- Disk içi `Mask` ile kesilir; tırtıklı maske kenarını üstteki ink çerçeve örter.
- Pixel art sprite'lar Point filtreyle kalır. Zaman `unscaledDeltaTime`.

### Silinecekler

İki klip (`Assets/UI/ModeSelect/clip-*.mp4`), `Editor/ModeClipRecorder.cs`, klip alanları ve `VideoPlayer` kodu yalnız eski levhalar içindi. Yeni ekran onaylandıktan sonra silindi (ME5, 2026-12-19). `com.unity.recorder` paketi kalır.

## Testler

- **EditMode `ModeDemoSimTests`:**
  - Sağ kolda sallanırken `each arm` sağ, `left stick` sol stick'i oynatır; öbürü boşta.
  - Normal uçuşta atacak kolun stick'i hedefe bakar; assisted'da hiçbir stick nişan almaz.
  - Basılı tetik tutan kolla aynıdır.
  - Dört kombinasyonun stick etiketleri yukarıdaki tabloyla aynıdır.
  - Döngünün sonu başıyla aynı yerde; tutunma ve bırakma anlarında konum sıçramaz.
- **EditMode `ModeTrySimTests`:**
  - Sağ kolda `each arm` yalnız sağ, `left stick` yalnız sol stick'le hızlanır.
  - Kol değişince hız ve konum korunur; tetik bırakılınca kol kopmaz.
  - Pompa `MaxSwingSpeed`'i geçirmez; ip boyu sabit kalır.
- **PlayMode `ModeSelectScreenTests`:** mevcut testler değişmeden geçer. Ek: `FocusRow` ve cevap değişimi sahneye doğru ayarları iletir. Denemede sol stick cevabı değiştirmez; `Back` ekranı kapatmadan seçeneklere döner; `Confirm` denemeden de iki ayarı kaydeder.
- **Ekran görüntüsü:** dört kombinasyon, iki odak, bir deneme; 1920×1080 ve 1280×720'de taşma ve binme kontrolü.

## Task'lar (`TASKS.md` Active)

| Kod | Başlık | Etiket | Bekler |
|---|---|---|---|
| ME1 | `ModeDemoSim` ve EditMode testleri | #code | |
| ME2 | Kumanda: gövde PNG'si, oynayan stick'ler, tetikler, etiketler | #code | ME1 |
| ME3 | Canlı sahne: disk, node'lar, karakter, kollar, nişan işaretleri | #code | ME1 |
| ME4 | Ekranın yeni düzeni ve hareketi; testler ve ekran görüntüleri | #code | ME2, ME3 |
| ME5 | Eski klip kodunu sil; `ui-motion.md`, `grapple.md`, ON8 notunu güncelle | #code | ME4, ME7 ve geliştiricinin görsel onayı |
| ME6 | Yeni mod ekranı ve deneme gamepad testi | #test | ME4, ME7 |
| ME7 | Diskte deneme ("X try"): `ModeTrySim`, kontrol geçişi, testler | #code | ME4 |
| ME8 | Denemede nişan: üç node, normal / assisted atış, testler | #code | ME7 |
| ME9 | Yeni oyuncuya öneri: `new here?` etiketi, ilk açılış seçimi, testler | #code | ME8 |

İş `feature/sallanma-stick` dalında sürer; yeni ekran o daldaki swing stick ayarına bağlı.

SS6'nın 7. maddesi (satır okunuyor mu) ME6'ya geçer. ON12'deki mod ekranı bakışı da yeni ekranla yapılır.

## Gamepad testinde bakılacaklar (ME6)

1. Hangi soruda olduğun ilk bakışta belli mi?
2. `each arm` ile `left stick` farkı kumandaya bakınca anlaşılıyor mu?
3. `swing`'e geçince sahnenin atlaması yardımcı mı, rahatsız edici mi?
4. Sahne cevap seçerken dikkat dağıtıyor mu?
5. Hiçbir şeyi değiştirmeyen için A'ya bir kez basmak yetiyor mu, giriş kilidi yavaş mı?
6. Ana menüden geçiş ve onaydaki çıkış akıcı mı?
7. "X try" fark ediliyor mu, ne yapılacağı yazı okumadan anlaşılıyor mu?
8. Denemedeki sallanma oyundakine yeterince benziyor mu? Asıl oyuna girince yanıltıcı geliyor mu?
9. Deneme, swing tutorial'ın ilk sallanma anını zayıflatıyor mu?
10. Denemede normal ile assisted farkı birkaç atışta anlaşılıyor mu? Sol stick hem sallayıp hem nişan alınca (`normal` + `left stick`) kafa karıştırıyor mu?
