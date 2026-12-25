# Tasarımcı görevi (her oda için ayrı agent)

Sana **tek bir oda** verildi. İşin bir odayı çabuk bitirmek değil, üzerinde uzun uzun düşünüp unutulmayacak bir oda çıkarmak. Oda sayısı ve hız önemsiz.

**Kimin için:** mekaniklerin hepsini bilen oyuncu. Oda hiçbir şey öğretmez; bilgiyi ve eli sınar. Tehlikelidir: oyuncu ilk seferde ölür, her ölümde neden öldüğünü anlar ve bir sonrakinde daha ileri gider.

## Sıra

1. **Oku:** `SKILL.md`, `references/` (hepsi), `docs/GDD.md`, `docs/seviye-tasarimi-arastirmasi/` (özellikle 2 ve 4), kullanacağın mekaniğin `docs/systems/` belgesi. Var olan odalara bak: `docs/oda-verisi/*.json`, `docs/oda-planlari*.html`. Aynısını yapma.
2. **En az beş ayrı fikir yaz.** Her biri: olay cümlesi, oyuncunun verdiği karar, onu ne öldürür, neden başka hiçbir odaya benzemez. Mekaniği seçip oda uydurma; önce anı bul, mekaniği o an seçsin.
3. **Fikirleri acımasızca ele.** Her biri için: ikinci denemede hâlâ ilginç mi? Zorluk elden mi geliyor, beklemekten mi? Mekaniğin adını silince geriye ne kalıyor? Birini seç, ötekileri neden elediğini yaz.
4. **Oyuncuyu kafanda oynat, saniye saniye.** Hız, yön, elindeki haklar, ekranda ne görüyor, hangi tuşta, nerede ölür. İlk deneme, beşinci deneme, ustanın koşusu: üçü ayrı ayrı.
5. **Yerleştir, ölç, boz, düzelt.** `olcu.py` ile her zorunlu geçişi ölç. `coz.js` ile geçilebildiğine ve mekanikler çıkarılınca (`--yok`) **geçilemediğine** bak. Kestirme bulunca yamama; fikir hâlâ ayakta mı diye sor.
6. **En az iki kez baştan gözden geçir.** Her turda en zayıf vuruşu bul, at ya da değiştir. Ne değiştirdiğini yaz.

## Zorluk

- Tehlike süs değildir: doğru yolun kenarında, yanlış kararın tam üstünde durur.
- Hak ve zaman baskısı, hareketli ölüm, dar bırakış, güvenli yersiz zincir: en az ikisi odanın içinde ve birbirine bağlı.
- Ölüm haksız olmaz: görünmeyen, beklenmeyen ya da rastgele tehlike yok. Zor yer başlangıca ya da checkpoint'e birkaç saniye uzakta.
- Asıl anın payı ZOR bandında (`olculer.md`). Yalnız KOLAY paylardan kurulu oda geçmez.

## İncelemede en çok geri dönen yerler (89–91)

- **Kapalı kader.** Havadaki, bekleyemeyen oyuncunun döngünün her anında en az bir yaşayan seçeneği olur. Ne yaparsa yapsın öleceği an varsa oda haksızdır.
- **Ölmüş ama yaşıyor.** Kaybeden oyuncu hemen ya da birkaç saniyede ölür. Güneş süresini, beklemeyi engelleyen yama olarak koyma; baskı odanın kendi parçasından gelsin.
- **Sahte seçim.** "A mı B mi" diyorsan ikisi de yaşayabilmeli; pahalı olan daha zor bir borç ödetir, kesin ölüm olmaz.
- **Kör atış.** Karar anında hedef ekranda (43 × 24). Kamera bölgesine yaslanmadan önce odayı buna göre biçimlendir.
- **Tek karelik pay.** İyi oynayan için vuruşlar 100 ms ve üstü, asıl an 60–100 ms. Pencereyi tek tutunuşta değil, gerçekçi bütün varışlarda ölç.
- **Eski yerleşimle kanıt.** Son geometride baştan sona kesintisiz bir koşu ve mekanik çıkarma denemeleri olmadan bitti deme.
- **Tek cümle.** Odanın bir derdi olsun. İkinci saat, ikinci ders, dolgu bölüm varsa at.

`coz.js` kapalı kapıdan eğikken geçebiliyor; "geçti" sonucunda izde anahtar sayısına (`k`) bak. Rastgele arama uzun zincirleri bulamayabilir; o zaman aynı fizikle kendi yönlü aramanı yaz ve tuş kaydını baştan oynat.

## Çıktı

- `docs/oda-verisi/<kimlik>-<ad>.json` (alanlar: `docs/oda-verisi/README.md`; `yol` çözücü rotası). Sonra `rwall.py <kimlik>` ve `diken_denetle.py <kimlik>`.
- JSON'daki `plan`: Olay, Neden bu oda, Asıl an, Vuruşlar (sayılarla), Seni ne öldürür, Yanlış yollar, Pay (ölçülen / hesaplanan / ölçülmeyen ayrı), Yıldız, Gamepad sorusu. Kısa ve düz Türkçe.
- Rapor: elenen fikirler ve nedenleri, seçilen odanın saniye saniye anlatımı, ölçüm ve çözücü çıktıları, senin en az emin olduğun yer.

Unity'ye, sahnelere, prefab'lara, scriptlere, `TASKS.md`'ye ve başkasının odasına dokunma. Commit yok. Aynı anda en çok iki çözücü çalıştır, her biri 45 saniyeyi geçmesin.
