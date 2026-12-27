# Rock The Game — Oyun Tasarım Belgesi

*Sürüm 1.0 · 21 Eylül 2026 · Durum: geliştirme aşamasında (~22/60 oda hazır)*

---

## 1. Oyun bir bakışta

**Rock The Game**, iki kollu bir kanca (grappling hook) etrafında kurulmuş, hızlı ve zorlu bir 2D pixel-art platformer.

Oyuncu, birbirine bağlı odalardan geçerek ilerler. Her oda küçük bir bulmaca-refleks sınavıdır: sallan, fırla, tırman, hazard'ları atlat, bir sonraki odaya geç. Ölüm tek vuruşluktur ama respawn anındadır, yani "bir daha dene" hissi hiç kopmaz.

| | |
|---|---|
| **Tür** | 2D platformer, hız ve momentum odaklı |
| **Ana fikir** | Sallanmak, fırlamak ve tırmanmak için iki bağımsız kanca |
| **Hedef süre** | 2-3 saat |
| **Hedef boyut** | ~60 oda |
| **Platform** | PC, yalnızca gamepad |
| **Çok oyunculu** | Online, iki kişi: yarış ve birlikte modları (Steam) |
| **Motor** | Unity 6 (URP, 2D) |

### Tek cümlelik vaat
> *Sallanırken uçuyormuş gibi hisset, düşerken "bir daha" de.*

---

## 2. Tasarım sütunları

Bir karar tereddütte kalırsa bu dört maddeye bakılır.

1. **Heyecan ve akış.** Oyuncu hareket ederken hızlanmalı, ritim bulmalı, bırakmak istememeli.
2. **Kanca her şeyin merkezinde.** Yeni bir mekanik ya da seviye fikri kancayla nasıl konuşuyor? Konuşmuyorsa gözden geçirilir.
3. **Zor ama adil.** Oyuncu ara sıra kızmalı ama hiçbir zaman "haksızlık" hissetmemeli. Ölüm hızlı ve ucuz, öğrenmek kolay olmalı.
4. **Oyunu mekanik ve seviye doldurur.** Hikâye oyuncuya zorla anlatılmaz, seviyelerin içinden sezdirilir (bkz. §7). Çeşitlilik yeni mekaniklerden, yeni dünyalardan ve tuhaf seviye fikirlerinden gelir.

---

## 3. Hedef kitle ve his

**Kimler için?** Hem zorlu platformerları seven hardcore oyuncular hem de "zor oyunları pek oynamam ama bu ilgimi çekti" diyen orta seviye oyuncular.

**Nasıl hissettirmeli?** Zorluk seviye seviye artar. Oyuncu zaman zaman eğlenir, zaman zaman kızar. Bir odada kaç kez ölüneceği odanın zorluğuna göre değişir, sabit bir hedef yoktur.

**Erişilebilirlik.** Oyunun yumuşak tarafı Celeste'ten ilhamla eklenen koşma, zıplama, dash ve duvar tırmanma gibi "oyuncu dostu" mekaniklerdir. İleride kullanıcı dostu olmak adına mekanikler eklenip çıkarılabilir. Bir yardım modu (oda atlama, hız ayarı gibi) konuşuldu ama karar verilmedi (bkz. §12).

---

## 4. İlham

- **Celeste**: oda tabanlı yapı, tek vuruşta ölüm, hızlı respawn, dash, "zor ama adil" hissi.
- **Mario oyunları**: sınırsız yaratıcı dünyalar ve temalar.
- **Bilerek alınmayanlar**: Celeste'in hikâyesi ve kovalamaca sahneleri.

> Swing ve slingshot mekanikleri başka bir oyundan alınmadı. Bunlar geliştiricinin özgün fikridir. Proje yıllar önce yalnızca sallanarak hareket eden bir karakterle başladı, yürüme ve diğer hareketler sonradan eklendi.

---

## 5. Oynanış

### 5.1 Kontroller (gamepad)

| Tuş | Ne yapar |
|---|---|
| Sol stick | Hareket, dash yönü |
| Güney tuşu (A / ✕) | Zıplama |
| Batı tuşu (X / □) | Dash |
| **Sol tetik** | Sol kancayı fırlat / bırak |
| **Sağ tetik** | Sağ kancayı fırlat / bırak |
| Sol ya da sağ bumper | Duvara tutun (ikisi de iki yöne) |

Yerdeyken kanca yalnızca **sağ tetikle** atılır. Bu bilinçli bir tercih; iki tetik de havadayken çalışır.

Her kanca, o kolun stick'inin gösterdiği node'a atılır (**normal** nişan). İsteyen oyuncu oyuna girerken **assisted** nişanı seçebilir: menzildeki node kendiliğinden seçilir ve işaretlenir, tetik yeter; eğik sağ stick sağ kola nişanı geri verir. Fizik, kancalar ve haklar aynıdır; çok oyunculuda herkes kendi seçimini kullanır, ceza yoktur (`systems/grapple.md`).

Sallanırken her kanca kendi stick'iyle pompalanır (**each arm**, varsayılan). İsteyen aynı ekranda **swing stick: left stick** seçer: hangi kolla tutunursa tutunsun sol stick'le sallanır (çift kancada da yalnız sol, tam güç); sallanırken boştaki kola sağ stick'le nişan alınır, sağ stick boşsa kendi stick'i geçerlidir.

### 5.2 Hareket seti

> Nasıl çalıştığı, değerler ve koddaki farklar: [`systems/movement-core.md`](systems/movement-core.md), [`systems/grapple.md`](systems/grapple.md), [`systems/wall-movement.md`](systems/wall-movement.md).

**Temel hareket**
Hareket Celeste gibi oynar (2026-12-10 yeniden yazımı, [`hareket-yeniden-yazim-plani.md`](hareket-yeniden-yazim-plani.md)): süreler ve oranlar Celeste'in, uzunluklar oyunun ölçeğinde.
- **Koşma ve zıplama.** Koşu dijitaldir ve hızlı tepki verir; yere inince momentum korunur. Tuşu erken bırakmak alçak zıplama verir. Havada stick aşağı hızlı düşüştür. Kenardan düştükten hemen sonra hâlâ zıplayabilirsin (coyote time), zıplama tuşuna biraz erken basmak da sayılır (jump buffer).
- **Dash.** Sekiz yönde kısa, güçlü, yerçekimsiz bir atılma; yön hit-stop bitince okunur, erken basılan dash saklanır. Bir seferde **bir** hakkın var; yere inince ya da kancaya tutununca yenilenir.
- **Dash teknikleri.** Yere değerken dash'i zıplamayla kesmek: çapraz aşağı dash'ten hyper/wavedash, yatay dash'ten super; duvar dibinde yukarı dash + zıplama wallbounce.

**Kanca ailesi (oyunun kalbi)**
- **Tek kanca (swing).** Bir tetikle en uygun kanca noktasını (node) yakalarsın ve zıplayışınla aynı yerçekimiyle sarkaç gibi sallanırsın; sallanma enerjiyi korur, stick pompalar. Kancadan **yalnızca tetiği bırakarak** çıkılır (zıplama tuşu sallanırken bir şey yapmaz), sonrası normal havadır. Yerdeyken kanca bir **gevşek iptir**: sıçrama yok, yerde koşmaya devam edersin; yerden ayrılıp (zıplama, kenardan düşme) ip gerilince sallanma başlar.
- **Çift kanca.** Sallanırken öbür kolla başka bir noktayı yakalarsan iki kol da tutar: iki yaylı ip arasında yumuşak sallanırsın. Bir tetiği bırakınca öbür kolla devam edersin; her tutunuş dash hakkını yeniler.
- **Slingshot (sapan).** Öbür kolu **aynı noktaya** bağlarsan karakter kısa bir gerilmeyle geri çekilir, sonra **yönlü bir büyük dash** gibi fırlar: tutunduğun yerden node'un merkezine doğru, yerçekimsiz sabit hız ve sabit sürede, her seferinde aynı mesafe. Havada bir kez kullanılır (hak yoksa ikinci kol hiçbir şey yapmaz); yere inince ya da özel bir toplanabilirle yenilenir.
- **Dönen node.** Bazı noktalar etrafında tam 360° döndüğünde ödül verir (örneğin hız patlaması).
- **Spiral node.** Tek kolla tutununca oyuncuyu kendi yönünde döndürür; stick hızı değiştirir ama dönüşü durdurmaz. Doğru anda bırakmak fırlatır. Ters dönen türü her 360°'de yön değiştirir.

**Duvar**
- **Tırmanma.** Bumper'ı basılı tutarak duvara tutunur ve tırmanırsın. Dayanıklılık yapılana göre harcanır (sabit tutunma ~11 sn, yukarı tırmanma ~2.4 sn), azalırken karakter kırmızıya yanıp söner, yere inince dolar. Bitince kayarsın; hiçbir şey seni kilitlemez.
- **Kenardan çıkma (climb hop).** Tırmanırken köşede stick yukarıysa karakter hemen üste sıçrar.
- **Kayma.** Havada düşerken stick'i duvara doğru itince yavaş kayarsın; ~1.2 sn içinde normal düşüşe açılır. Kayarken zıplayabilir, tırmanabilir, dash atabilir ya da kanca fırlatabilirsin.
- **Duvar zıplaması.** Duvardan dışarı güçlü bir sıçrama; duvara yakın havadayken de çalışır. Stick boşsa aynı duvara dönebilirsin (neutral jump). Tutunurken stick duvardan uzaksa duvar zıplaması, değilse düz yukarı tırmanma zıplaması; bunu hemen dışarı çevirmek dayanıklılığı geri verir.

**His (game feel)**
- Dash ve slingshot fırlatışında kısa bir duraklama (hit-stop) ve gamepad titreşimi olur.
- Dash sırasında iz bırakan gölgeler, koşarken ve inerken toz efektleri vardır.
- Dash ve slingshot hakkı tükendiğinde karakterin rengi değişerek oyuncuyu bilgilendirir.

### 5.3 Ölüm ve yeniden doğma

> Ayrıntı: [`systems/death-respawn.md`](systems/death-respawn.md).

- **Can barı yok.** Bir hazard'a temas edersen ölürsün.
- Respawn **anında** ve en son alınan checkpoint'te olur.
- Ölünce odadaki kırılan platformlar, hareketli tuzaklar ve anahtarlar başlangıç durumuna döner.
- Checkpoint öncesi toplanan ödüller ölünce kaybolur, checkpoint'e ulaşınca kalıcı olur.
- *Fikir aşamasında:* hamster topu benzeri, hasarı emen toplanabilir koruyucu. Bkz. §12.

---

## 6. Seviye tasarımı

### 6.1 Yapı
Oyun odalardan oluşur. Oyuncu bir odanın sınırından komşu odaya girince geçiş olur (duvarla kapanmamış her kenar iki yönlü çıkıştır); geçiş sırasında kamera ve ekran akıcı biçimde değişir. Performans için yalnızca bulunduğun oda ve komşuları aktiftir.

Her odanın kendi checkpoint'i ve gerekirse kendi kamera ayarı (yakınlık/uzaklık) vardır. Odaların çoğunda kısa öğretici ipuçları bulunur.

### 6.2 Seviye elemanları

> Ayrıntı: [`systems/platforms.md`](systems/platforms.md), [`systems/hazards.md`](systems/hazards.md), [`systems/collectibles.md`](systems/collectibles.md).

**Platformlar**
- **Hareketli platformlar** (düz, dairesel, hızlanan).
- **Tetiklenen platformlar**: üstüne basınca hareket eder.
- **Kırılan platformlar**: üstüne çıkınca titrer ve parçalanır; basılan yerden başlayarak dalga hâlinde kırılır, bir süre sonra yeniden oluşur.
- **Tek yönlü platformlar**: aşağıdan geçilir, üstünde durulur.
- **Fırlatma pedleri (launch pad)**: üstüne basınca belirli bir yönde fırlatır. Pad'e doğru dash atılarak girilirse daha güçlü fırlatır ([`dash-pad-plani.md`](dash-pad-plani.md)). Hareketli ve döngüsel versiyonları var.
- **Takas blokları**: eş boyutlu pembe ve mavi iki çerçeve; dash'in süpürdüğü kısım karşı çerçevede aynı yerde belirir (bloğun tamamı değil), böylece tünel, merdiven ya da köprü kurulur.

**Yerçekimi** (ayrıntı: [`systems/gravity.md`](systems/gravity.md))
- **Yerçekimi bölgeleri**: içine girince yön yukarı/aşağı döner, hız korunur; çıkınca aşağı döner. Karakter tavanda yürür, bütün hareket seti aynalanır.
- **Yerçekimi node'u**: etrafında bir tur dönünce odayı kaplayan bölge çevrilir.

**Tehlikeler**
- **Asit** ve akan asit.
- **Dönen, hızlanan, hareket eden ve sınırdan sınıra döngüyle akan ölümcül nesneler.**
- Düşman yok. Tehlike her zaman ortamdan gelir.

**Toplanabilirler**
- **Yıldız** (holografik sticker; kod adlarında "coin"): toplanan ödül; bazıları yere basmadan tek nefeste toplanmalıdır. Oyunda bir işe yaramaz, yalnızca ek meydan okumadır (§12 madde 4).
- **Gitar penaları (anahtar)**: her biri kapının kendi rengindeki telini koparır; hepsi toplanınca kapı açılır (ya da kapanır).
- **Slingshot yenileyici (peri)**: havada slingshot hakkını geri verir. Bir node'un etrafında döner ya da yanında süzülür; toplanınca birkaç saniye sonra yeniden belirir. Bazı yerlerde zincirle asılı bir **cam kavanozun** içindedir: kavanoz yalnızca dash ile kırılır ve hakkı hemen yeniler (dash ile slingshot arasında bağ). Yerçekimi node'u olan odalarda yerçekimini çevirmek zinciri koparır, kavanoz düşüp kırılır ve peri serbest kalır (hak bu yolla yenilenmez, periye dokunmak gerekir).
- **Kozmetik**: karakterin göz şeklini değiştirir.

**Diğer**
- **Kapılar** ve **anahtar-kapı bulmacaları.**
- **NPC'ler** (bkz. §7).
- **Güneş saati** (oda süre sınırı): odaya girince arka plandaki makinede güneş doğar; batana kadar odadan çıkılmazsa oyuncu ölür ve güneş yeniden doğar. Yalnız güneş makinesi olan odalarda. Ayrıntı: [`systems/clockwork.md`](systems/clockwork.md).

### 6.3 Hedef zorluk eğrisi
Şu an 22 oda mevcut. Sıklıkla kullanılan üçlü: **fırlatma pedi + hareketli/dönen ölümcül tuzak + tek yönlü platform**. Dönen node ve wrapping sistemleri nadir, "vitrin" mekanikler. 60 odaya çıkarken her yeni dünya/tema en az bir yeni ve ayırt edici mekanik tanıtmalıdır; ayrıntılı eğri henüz yazılmadı (bkz. §12).

---

## 7. Anlatı ve NPC'ler

Oyunu hâlâ bölüm tasarımı ve mekanik doldurur, ama hikâye **seviyelerin içinde, çevreyle anlatılabilir.** Oyuncu arka planda gördüklerinden, seviyenin kurgusundan ve kısa diyaloglardan bir şeyler sezer; hikâye oyuncunun ağzına verilmez. Bilinçli bir tercih: anlatmak için oyunun akışı kesilmez.

İlk fikir, Egg ve dondurma adamın seviyeler boyunca sezdirilen hikâyesi (fikirler `TASKS.md` → `Someday`).

NPC'ler ayrıca kısa, esprili, çoğunlukla **4. duvarı yıkan** diyalog parçacıkları için var. Oyuncuyla doğrudan konuşmak istemediğin anlarda araya giren bir ses gibidirler. Bunlar zorunlu bir sistem değil; aklına geldikçe eklenecek bir baharattır.

Teknik olarak diyalog satırları yazılıyor gibi görünür, sırayla ya da rastgele oynatılabilir ve istenirse yalnızca oyuncu ölünce bir sonraki satıra geçer (yani ölmek diyalog ilerletmenin bir yolu olabilir).

---

## 8. Sanat yönü

**Genel çizgi.** Basit pixel art. Sanat kaynağı kısıtlı olduğu için bilerek yalın tutuluyor; şu anki görsellerin hiçbiri final değil.

**Ana karakter: Barda** (ad 21 Aralık 2026'da kondu). Bayram şekerinden esinlenmiştir. Şekerin iki ucundaki büzgülü poşetin biri **taç**, diğeri **pelerin** olmuştur. Sevimlidir, ama oyunun tamamı sevimli olmak zorunda değildir.

**Dünyalar ve ton.** Şu ana kadar yapılan tüm odalar **yeşil, pis bir asit** ortamında geçiyor. İleride birbirinden çok farklı, kimi zaman birbiriyle uyumsuz temalı dünyalar gelecek. Uyumsuz tonların yan yana durması bilinçli bir tercih. Hedef, Mario'daki gibi sınırsız yaratıcı bir dünya.

**NPC'ler.** Çocuk kitaplarından taranmış basit illüstrasyonlar; Unity'de kemik eklenerek canlandırılır. Pixel art dünyayla bilerek çatışan bir stil karışımı.

**Ekran efekti.** **CRT filtresi kalıcıdır**: çocukluktaki tüplü televizyon hissi verir, post-process ile birlikte görüntüyü toparlar.

**Ses ve müzik.** Şu an geçici. Retro/chiptune ağırlıklı parçalar ve temel SFX'ler mevcut, ileride değiştirilecek.

### 8.1 Görsel Referanslar

`NewScene.unity` içindeki 22 odanın Game view çekimleri `docs/moodboard/level_01.png` … `level_22.png` dosyalarında durur. Her oda tamamen kadraja alınmış, CRT filtresi dahil, 1920×1080 çekildi. Oyuncu, HUD, partikül ve hareket yoktur. Odalar oyun içi kameradan yaklaşık 2-5 kat uzaktan görünür. Aşağıdaki değerlendirme 22 görselin 9'una (01, 02, 05, 09, 12, 13, 16, 19, 22) bakılarak yapıldı ve §1-§3 ile §8'deki hedeflerle karşılaştırıldı.

![Oda 5: kanca node'ları, asit ve öğretici yazılar](moodboard/level_05.png)
![Oda 9: büyük node, dikenler](moodboard/level_09.png)
![Oda 16: çoklu node ve fırlatma pedleri](moodboard/level_16.png)

**Görsel dil.** Düz gökyüzü mavisi arka plan; pembe kremalı turuncu zemin; koyu boru dekoru; gökkuşağı halkalı, parlayan kanca node'ları; parlak yeşil asit şeritleri; kırmızı fırlatma pedleri; gümüş dikenler; holografik çıkartma yıldız.

**Hedeflerle tutarlı olanlar**

| Hedef | Görselde ne görünüyor |
|---|---|
| Kanca her şeyin merkezinde (§2) | Node'lar odaların en baskın ve en okunur öğesi; oyuncunun gözü ilk oraya gidiyor. |
| Bilerek yalın pixel art (§8) | Düz renk alanlar, az doku, sade şekiller. |
| Kalıcı CRT filtresi (§8) | Tarama çizgileri, vinyet ve hafif ekran eğriliği tüm odalarda var; tüplü TV hissi veriyor. |
| Şimdilik tek dünya (§8) | 22 oda aynı paleti paylaşıyor. |
| Sevimli ama hepsi sevimli olmak zorunda değil (§8) | Sevimli taraf güçlü (şeker/kurabiye tonları); sevimsiz taraf henüz görünmüyor. |

**Uyumsuzluk ve belirsizlikler**

1. **"Yeşil, pis asit" tanımı görselle örtüşmüyor.** §8 tüm odaların yeşil, pis bir asit ortamında geçtiğini söylüyor. Görselde baskın renkler mavi, turuncu ve pembe; yeşil yalnızca asit şeritlerinde ve bazı borularda, o da temiz ve doygun bir yeşil. Ortam "pis" değil, parlak ve şekerli. Ya metin görsele göre ya da sanat metne göre güncellenmeli. Hangisinin doğru olduğu geliştiricinin kararı.
2. **Beyaz dikdörtgenler ve daireler.** Odalar 2, 9, 12, 16, 19 ve 22'de düz beyaz blok ve daireler var (bazı node'ların altında ve üstünde, platform hizasında). Bunların placeholder mı, tetikleyici görseli mi, bilerek mi olduğunu kodda doğrulamadım. Bugünkü hâliyle bitmemiş görünüyorlar ve yalın çizgiden farklı duruyorlar.
3. **Piksel ölçeği ve yazı tipi tutarsızlığı.** Öğretici yazıları en az iki farklı yazı tipi ve boyutunda ("USE L TO JUMP" ile "Move Right Arm"; "JUMP" döndürülmüş). Node'lar, borular ve zemin kremasının piksel yoğunlukları birbirinden farklı; 22. odadaki arazi kenarları basamaklı. "Basit pixel art" hedefiyle çelişmiyor ama bilerek yapılmış bir karışım gibi de durmuyor.
4. **Tehlike okunurluğu belirsiz.** Oda 9'daki gümüş dikenler turuncu zemine karşı küçük ve soluk (22. odadaki dikenler daha büyük ve net). Ama çekimler oyun içi zoom'dan 2-5 kat uzak, gerçek oyunda daha büyük görünürler. "Zor ama adil" (§2) için oyun içi kamerayla ayrıca kontrol edilmeli. Asit ise parlak yeşili sayesinde çok net okunuyor.
5. **Arka plan düz.** Gökyüzü tek düz mavi, derinlik veya parallax yok. Bu bir hata değil, ama "uçuyormuş gibi hisset" vaadini görsel olarak desteklemiyor.

**Bu görsellerle değerlendirilemeyenler**
- **Game feel:** hit-stop, titreşim, toz, dash gölgeleri, hız ve akış hissi. Durağan Edit Mode çekimlerinden görünmez.
- **Ana karakter:** yalnızca oda 5'te çok küçük bir görünüm var.
- **NPC illüstrasyonları:** hiçbir çekimde yok.
- **Çoklu dünya ve uyumsuz tonlar:** henüz yok.

Bunlar için Play Mode'da oyun içi kameradan (oyuncu ve HUD dahil, `source=screen`) yeni çekim gerekir.

---

## 9. Çok oyunculu

> Kararlar 6 Kasım 2026'da verildi. Ayrıntılı tasarım: [`systems/multiplayer.md`](systems/multiplayer.md). MP 1–8 kodda: editörde iki pencerede lobiden yarış oynanabiliyor (hayalet, bayrak, ceza, geri sayım, HUD), bağlantı koparsa beklenip kayıttan devam ediliyor; Steam ve yarış bitişi yok.

**Tek kişilik oyun bundan etkilenmez.** Çok oyunculu, ayrı bir girişten (lobi) açılan ayrı bir deneyimdir; ikisi aynı projede yaşar.

**Hayalet rakip.** Rakibini görürsün ama çarpışmaz, platformlara ve tehlikelere dokunmaz. Her oyuncunun dünyası kendine aittir.

**Yarış modu.** İki oyuncu oyunun tamamını yarışarak geçer. Her odanın sonunda bir **bayrak** vardır; her oyuncu her odanın bayrağını bir kez alabilir. **3 bayrak toplayan oyuncunun sayacı sıfırlanır.** Rakiple aynı odadaysa ya da gerideyse rakibini otomatik olarak 1 oda geriye gönderir (rakip ilk odadaysa ceza boşa gider). **Öndeyse** geri göndermez: bir sonraki dash'inin yolu rakibin dünyasında, onu bir kez öldürüp kaybolan bir diken tuzağı olur (2026-12-05 kararı, [`multiplayer-dash-tuzagi-plani.md`](multiplayer-dash-tuzagi-plani.md); kodda henüz yok). Başka bir etkileşim yoktur.

**Birlikte modu.** Bayrak ve ceza olmadan, iki kişinin yalnızca yan yana oynadığı hâl. İki mod da lobide seçilir.

**Bağlantı koparsa** yarış kaydedilir; aynı iki kişi sonra kaldıkları yerden devam eder.

**Kurallar**
- Oyun **online** olacak.
- **Her oyuncu kendi odasını görür**, respawn anında olur.
- İki oyuncu aynı ya da komşu odadaysa birbirlerini görürler.

**Teknik durum.** Hayalet yaklaşımı sayesinde mevcut oda, respawn ve kamera sistemleri tek oyunculu kalır; ağdan yalnızca konum ve birkaç olay geçer. Platform Steam; geliştirmede Steam'in ücretsiz test uygulaması kullanılır.

---

## 10. Teknik özet

- **Motor:** Unity 6000.3, URP 2D, Cysharp UniTask, DOTween, New Input System.
- **Oyuncu:** Kinematik karakter; durum makinesi (yer/hava ve duvar kayması tek durumda, dash, swing (çift kanca dahil), slingshot, tırmanma, oda geçişi).
- **Veri:** Karakter ayarları tek bir ScriptableObject'te (`PlayerStatsSO`); ses, titreşim ve toplanabilirler de ScriptableObject tabanlı.
- **Sinyaller:** Sistemler arası iletişim olay kanallarıyla (ScriptableObject) yapılır.
- **Aktif kod:** `Assets/Scripts/New-Scripts/` (`RockTheGame.Runtime` ve `RockTheGame.Editor` assembly'leri). `Assets/Scripts/` altındaki diğer dosyalar eski prototiptir ve kullanılmaz.
- **Test ve doğrulama:** `Assets/Tests/EditMode/` altında EditMode testleri; `unity command run_tests --mode EditMode`. Ajan oturumları, C# değişikliğinden sonra derleme + test kanıtı vermeden bitemez (`.claude/hooks/check-compile.sh`). Oyun hissi bu testlerin dışındadır, bkz. `docs/feel-notlari.md`.
- **Ana sahne:** `OyunSirasi.unity` (88 oda, sıralı; tek kişilik ve yarış). Build'de ayrıca `MainMenu` (ilk), `MultiplayerLobby` ve eski `NewScene` var.

---

## 11. Şu anki durum

| Alan | Durum |
|---|---|
| Hareket seti (koşma, zıplama, dash, swing, slingshot, duvar) | ✅ Tamam |
| Oda sistemi, checkpoint, respawn | ✅ Tamam |
| Platform ve tehlike çeşitleri | ✅ Geniş bir set hazır |
| Toplanabilirler, anahtar-kapı | ✅ Var |
| Oda sayısı | 🟡 ~22 / 60 |
| NPC diyalogları | 🟡 Sistem hazır, içerik az |
| Ana menü, pause, ayarlar, bitiş | ❌ Yok |
| Kalıcı kayıt (save) | ❌ Yok |
| Online çok oyunculu | ❌ Yok |
| Final sanat, ses ve müzik | ❌ Geçici |
| Diğer dünyalar / temalar | ❌ Henüz yok (yalnızca asit dünyası) |

---

## 12. Açık kararlar ve riskler

**Kararlar bekleyenler**
1. **Assist / yardım modu** olacak mı? Hem hardcore hem orta seviye hedeflendiği için bu önemli bir karar. İlk adım atıldı (12 Aralık 2026): stick'siz node nişanı (§5.1, assisted). Oda atlama, oyun hızı gibi diğer yardımlar hâlâ açık.
2. **Hamster topu** koruyucusu yapılacak mı? Yapılırsa tek vuruşta ölüm felsefesini ve zorluk dengesini değiştirir.
3. ~~**Çok oyunculu:** yarış mı, yalnızca birlikte oynama mı?~~ Karar verildi (6 Kasım 2026): ikisi de var, oyuncular birbirini engellemez (§9).
4. ~~**Toplanabilirlerin amacı:** ananas/altın neye yarıyor?~~ Karar verildi (11 Aralık 2026): bir amacı olması gerekmiyor. Celeste'in çilekleri gibi yalnızca isteğe bağlı ek meydan okuma sunar. Ananasın yerine holografik sticker yıldız geldi (`docs/yildiz-toplanabilir-plani.md`).
5. **60 odalık zorluk ve mekanik tanıtım eğrisi**: hangi dünyada hangi mekanik tanıtılacak?

**Riskler**
- **Ses/müzik lisansları:** Klasördeki parçaların bir kısmı üçüncü taraf (örn. Disney kısa filminden "The Skeleton Dance") ve ticari yayında sorun çıkarabilir. Yayın öncesi hepsi lisanslı, kendi yapımı ya da telifsiz olanlarla değiştirilmeli.
- **Çok oyunculu kapsamı:** ~9 akşamlık iş (`systems/multiplayer.md` §Aşamalar). Tam oyunluk yarış bir yarış kaydı gerektiriyor; tek kişilik kayıt sistemi de henüz yok.
- **Kapsam:** ~22 oda kaldığı için 38 oda daha üretmek gerekiyor. Asit dışında tema olmaması, çeşitlilik açısından da risk taşıyor.
- **Kod temizliği:** `Room.cs` bir editor namespace'ini (`EasyTextEffects.Editor...`) import ediyor; build'de sorun çıkarabilir. Eski prototip dosyaları (~25 adet) ve kullanılmayan sahneler temizlenebilir.

---

## 13. Kaynaklar

Bu belge, ilk GDD taslağı, projenin kaynak kodu, sahneleri ve prefab'larının taranması ile geliştiriciyle yapılan vizyon görüşmesinden derlendi. Görsel referanslar `docs/moodboard/` klasöründedir.
