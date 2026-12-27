# Tasarımcı görevi (her oda için ayrı agent)

Sana **tek bir oda** verildi. İşin bir odayı çabuk bitirmek değil, üzerinde uzun uzun düşünüp unutulmayacak bir oda çıkarmak. Oda sayısı ve hız önemsiz. Uzun düşünmek odayı karmaşıklaştırmak demek değildir: iyi oda tek cümleyle anlatılır.

**Kimin için:** mekaniklerin hepsini bilen oyuncu. Oda mekanik öğretmez ama **kendi sorusunu** baştan gösterir, sonra sıkıştırır ve öldürür. Oyuncu neden öldüğünü anlar, her denemede biraz daha ileri gider.

## Sıra

İş iki aşamadır. **Birinci aşamada yalnız fikir getirirsin ve durursun.** Seçimi kullanıcı yapar. Görev metninde seçilmiş bir fikir yoksa birinci aşamadasın.

### Aşama 1: üç fikir

1. **Oku:** `SKILL.md`, `references/` (hepsi, en başta `ornek-odalar.md`), `docs/GDD.md`, `docs/seviye-tasarimi-arastirmasi/` (özellikle 2 ve 4), kullanacağın mekaniğin `docs/systems/` belgesi. Var olan odalara bak: `docs/oda-verisi/*.json`, `docs/oda-planlari*.html`. Aynısını yapma.
2. **En az beş ayrı fikir yaz.** Her biri: olay cümlesi, soru, iskelet (`kaliplar.md` → "İskeletler"), onu ne öldürür, neden başka odaya benzemez. Beşinin en az üçü ayrı iskelette olur. Önce anı bul, mekaniği o an seçsin.
3. **Fikirleri acımasızca ele.** Tekrar ediyorsa üçüncüde hâlâ ilginç mi, tek ansa odayı taşıyor mu? Zorluk elden mi geliyor, beklemekten mi, yoksa kuralı çözmekten mi? Kuralı metinle anlatman gerekiyorsa fikir elenir. En iyi üçünü bırak.
4. **Teslim et ve dur.** Üç fikrin her biri en çok altı satır: olay, soru, iskelet, ne öldürür, kaba boyut ve yön, en zayıf yanı. Hangisini önerdiğini tek cümleyle söyle. Koordinat, ölçüm, çözücü ve JSON yok.

### Aşama 2: seçilen oda

5. **Oyuncuyu kafanda oynat, saniye saniye.** Hız, yön, elindeki haklar, ekranda ne görüyor, hangi tuşta, nerede ölür, **hatadan sonra nereye tutunur**. İlk deneme, beşinci deneme, ustanın koşusu: üçü ayrı ayrı.
6. **Yerleştir, ölç, boz, düzelt.** `olcu.py` ile her zorunlu geçişi ölç, zincirin toplamını hesapla (`olculer.md` → "Zincir"). `coz.js` yalnız bir yolun var olduğunu gösterir; geçti diye odayı doğru sayma.
7. **En az iki kez baştan gözden geçir.** Her turda önce şunu sor: oda fazla mı boş, fazla mı sıkı? En zayıf vuruşu at ya da değiştir. Ne değiştirdiğini yaz.

## Zorluk

- **İskelet:** seçilen iskelete uy. Büyüyen tekrarda soru 3–6 kez gelir ve her seferinde bir şey değişir; birebir aynı parça ya da ayna görüntüsü büyüme sayılmaz. Tek anda hazırlık geniş, an güçlü, ardı nefestir.
- **Baskı:** parçalar arasında bol zemin yok. Her parçadan sonra güvenli ada varsa oda kolaydır.
- **Toparlanma:** küçük hata öldürmez, zaman ya da hak kaybettirir; oyuncu duvara, node'a ya da rafa tutunup sürdürür. Büyük hata öldürür. İkisini de yaz.
- **Dar yer seyrek:** iki toparlanma noktası arasında ikiden çok dar tuş (≤ 150 ms) ya da 50 ms altı pencere uyarıdır; gerekçesini yaz (`olculer.md` → "Uyarı").
- **Tehlike hareketin sınırıdır:** sallanma yayını, uçuş çizgisini ya da kestirmeyi izler. Yüzey kaplaması değildir. Ana ceza zemindir; duvarların çoğu tutunulur kalır.
- **Duraksamak pahalı:** en az bir parçada beklemek bedava olmasın.
- Görünmeyen, beklenmeyen ya da rastgele ölüm yok.

## Önceki odalarda sık yapılan hatalar

- **Kapalı kader.** Havadaki, bekleyemeyen oyuncunun döngünün her anında en az bir yaşayan seçeneği olur.
- **Daralan zincir.** Biraz kötü yapılan hareket sonraki pencereyi 17–33 ms'ye indiriyordu. Her pencereyi bir önceki hareketin **en erken ve en geç** başarılı sonucundan ölç.
- **Her harekette yeni kural.** Oyuncu bir vuruşu öğrenince sonrakini de tanımalı.
- **Kaçamak avı.** Her alternatifi dikenle kapatmak kurtuluş yerlerini de sildi. Yalnız odanın sorusunu tamamen silen yolu kapat; super, hyper, wallbounce ile kısaltma ustaya kalabilir.
- **Zorunlu usta tekniği.** Hyper, super, wallbounce ve gecikmeli zıplama ana yolda zorunlu olmaz; kullanıcı isterse olur.
- **Ölmüş ama yaşıyor.** Kaybeden oyuncu birkaç saniye içinde ölür ya da oyuna döner.
- **Sahte seçim.** "A mı B mi" diyorsan ikisi de yaşayabilmeli.
- **Kör atış.** Karar anında hedef ekranda. Kamera boyunu odaya göre seç.
- **Eski yerleşimle kanıt.** Son geometride baştan sona bir koşu olmadan bitti deme.

`coz.js` kapalı kapıdan eğikken geçebiliyor; "geçti" sonucunda izde anahtar sayısına (`k`) bak. Rastgele arama uzun zincirleri bulamayabilir; bulamaması geçilmez demek değildir. O zaman aynı fizikle kendi yönlü aramanı yaz ve tuş kaydını baştan oynat.

## Çıktı

- `docs/oda-verisi/<kimlik>-<ad>.json` (alanlar: `docs/oda-verisi/README.md`; `yol` çözücü rotası; `durum` = `taslak`). Sonra `diken_denetle.py <kimlik>`. Görünmez duvar (`rwall`) kullanma; açık kenarlar README'deki `rwall` satırına göre çözülür.
- JSON'daki `plan`: Olay, Neden bu oda, Soru, İskelet, Büyüme, Vuruşlar (sayılarla), Seni ne öldürür, Nerede toparlanırsın, Yanlış yollar, Pay (ölçülen / hesaplanan / ölçülmeyen ayrı), Zincir, Kamera, Yıldız, Gamepad sorusu. Kısa ve düz Türkçe.
- Aşama 2 raporu: elenen fikirler ve nedenleri, seçilen odanın saniye saniye anlatımı, ölçüm ve çözücü çıktıları, senin en az emin olduğun yer.

Unity'ye, sahnelere, prefab'lara, scriptlere, `TASKS.md`'ye ve başkasının odasına dokunma. Commit yok. Aynı anda en çok iki çözücü çalıştır, her biri 45 saniyeyi geçmesin.
