# Efekt Stüdyosu: eksik listesi ve site planı

**Durum (2026-12-24): plan onaylandı. Stüdyonun ilk sürümü hazır: `tools/efekt-studyosu/`, `efekt-studyosu.cmd`. Kullanıcı 3 yerine daha çok seçenek istedi: 8 stil (kâğıt kesik, şeker, baskı noktası, fırça, jöle, Bauhaus, kurdele, çizgi film), karakter için 19 efekt; stil seçimi stüdyoda yapılıyor.** Kod ve prefab okuması + mevcut tozların çizdirilmesiyle hazırlandı; Play Mode'da oynanmadı. Kırılan platformun geri birleşmesi kapsam dışı (kullanıcının kendi fikri var).

**Unity içe aktarıcısı (2026-12-24):** `Rock The Game/Efekt Stüdyosu/Efekt içe aktar` (`EffectSheetImporter.cs`) toz ve patlama PNG'sini prefab yapar; izler henüz desteklenmez. Onaylanan 12 toz ve patlama `Assets/Prefab/New/Player/FX/FX_Studyo_<id>.prefab` olarak hazır (inis, kosu, zipla, sert, donus, dashp, sekme, birak, sapanp, dzipla, dogma, carpma). Her birinin 12 karesi site PNG'siyle ölçüldü: en kötü karede çizim piksellerinin %1'inden azı farklı. Çizim sağa ve yukarı bakar; sola dönmek için objeyi Y'de 180 çevir (11'inde ölçüldü, inis simetrik), duvar efektlerinde objeyi duvara göre döndür. Ölçerken `Simulate`'in `fixedTimeStep`'i kapalı olmalı, yoksa kısa efektlerde komşu kare görünür. Oyuncuya bağlandı (`PlayerEffectSettings.asset`, `PlayerVFXManager`); Play Mode testleri (`PlayerEffectTests`) geçti; gamepad ile denenmedi. Dash izi de bağlandı: TrailRenderer yerine `PaperTrail` (kendi mesh'i, desen dünyada sabit); siteyle fark yalnız kenar yumuşatmasında (%1,6–3,1). Sallanma, hızlı düşüş ve launch pad izleri de aynı sınıfla bağlandı (siteyle fark %2,8–7,9, ince izlerin kenarlarında); gövde kopyaları `PaperCopy` + `PaperSilhouette` shader'ı. Sapan (kurdele) ve hyper (fırça) izleri de `PaperTrail`'in `TrailShape` seçenekleri olarak bağlandı (siteyle fark %2,6 ve %4,3). Oyuncunun onaylı izlerinin hepsi oyunda. Rakip ve kayıt hayaleti hâlâ eski tozları ve eski izi kullanıyor.

Bugünkü tozlar, soldan sağa zıplama, iniş, koşu, eski ölüm, eski kırılma: `docs/superpowers/shots/efektler-bugun.png` (gri/kahve/beyaz düz kareler; son ikisi oyunda artık görünmüyor).

## 1. Eksik listesi

Öncelik: **1** = oyunun ana hissi, **2** = belirgin boşluk, **3** = olsa iyi olur.

### Karakter

| # | An | Bugün | Olması gereken | Öncelik |
|---|---|---|---|---|
| K1 | Sapan fırlatma ve uçuş | Hiç iz yok; oyunun en hızlı hareketi | Güçlü çıkış patlaması + kendine ait iz | 1 |
| K2 | Dash başlangıcı | Yönlü bir patlama yok | Dash'in tersine tek, net şekil | 1 |
| K3 | Dash süresi | 4-5 soluk kopya + düz renk geçişli şerit | Karaktere ait kopya ve iz | 1 |
| K4 | Sallanma izi | Hızdan bağımsız aynı şerit | Hızla kalınlaşan, uzayan iz | 1 |
| K5 | İniş | Düşme hızından bağımsız aynı kare patlaması | Yumuşak ve sert iniş, iki boy | 1 |
| K6 | Koşu | Gri kareler | Adım tozu | 1 |
| K7 | Zıplama | Gri kareler | Yerden itme şekli | 1 |
| K8 | Kancayı bırakma | İz birden kesilir | İzin kopup sönmesi, küçük fırlama işareti | 1 |
| K9 | Duvar zıplaması, tırmanma zıplaması | Hiç yok | Duvardan yana itme tozu | 2 |
| K10 | Duvardan kayma | Hiç yok | Sürekli sürtünme izi | 2 |
| K11 | Hyper, super | Normal zıplama tozu | Yere yakın hız izi | 2 |
| K12 | Wallbounce | Havada, ayağın altında yer tozu | Duvarda çarpma şekli | 2 |
| K13 | Ani dönüş (kayma) | Yalnız animasyon | Kayma tozu | 2 |
| K14 | Yeniden doğma | Yalnız ekran geçişi | Belirme efekti | 2 |
| K15 | Sapanla duvara çarpma ve iniş | Yok / normal iniş | Sert çarpma | 2 |
| K16 | Launch pad'den fırlama | Pad'de var, oyuncuda yok | Kısa iz | 2 |
| K17 | Yerçekimi dönüşü, hızlı düşüş, kenara çıkma, sapan dolumu | Yok ya da çok az | Küçük işaretler | 3 |

Dokunulmayacaklar: ölüm ve asit efekti (zaten tasarlanmış); kol efektleri (tutunma flaşı ve gerilim halkaları daha önce elendi, `docs/kol-gorseli-plani.md`); hak yenilenmesi (karar: yalnız parlama).

### Dünya

| # | An | Bugün | Öncelik |
|---|---|---|---|
| D1 | Normal, hareketli ve spiral node'a tutunma/bırakma | Node tepki vermiyor (yalnız saat ve çiçek veriyor) | 1 |
| D2 | Platform kırılması | Odalardaki platformda hiç parçacık yok; 4 karelik sprite | 1 |
| D3 | Kırılacak platforma basma | Görsel uyarı yok | 2 |
| D4 | Checkpoint | Görsel tepki yok | 2 |
| D5 | Pena (anahtar) toplama ve kapıya uçuş | Patlama ve iz yok | 2 |
| D6 | Swap block değişimi | Yer tutucu kareler | 2 |
| D7 | Tetiklenen platformun çalışması | **Çıkarıldı (2026-12-25):** oyunda iniş halkası, büyüyen noktalar ve halftone iz zaten var | - |
| D8 | Perinin uçuş izi | Hazır, düz şerit | 3 |
| D9 | Asit kabarcığı, asit sisi, akan asit | Eski stil | 3 |
| D10 | Tam tur node'u, kapı çarpması, dash tuzağı, yarış bayrağı | Zayıf ya da yok | 3 |
| D11 | Yerçekimi alanının sınırından geçme (12 odada alan var) | Karakter takla atıyor, geçilen noktada işaret yok | 2 |
| D12 | Yıldız parçalarının yerine geri uçması | İz yok, yerine oturunca tepki yok | 2 |
| D13 | Yıldız parçalarının birleşmesi | Parlama ve ses var, patlama yok | 3 |
| D14 | Dikene çarpma | Karakter patlıyor, diken tepki vermiyor (asit veriyor) | 3 |
| D15 | Başa dönen platformlar (`WrappingPlatformManager`, 5 odada) | Yolun sonunda birden kaybolup başta beliriyor; ekranda görünüp görünmediğine bakılmadı | 3 |
| D16 | Odaların havası (uçuşan toz, kâğıt parçası) | Arka planda şekiller var, havada uçuşan bir şey yok | 3 |

D11-D16, 2026-12-25'te odalarda kullanılan bütün nesneler taranarak eklendi (kod, prefab ve belge okuması; Play Mode'da bakılmadı). Öncelikler öneri.

**Kural (kullanıcı, 2026-12-25): birbirinden farklı her nesnenin kendi efekt fikri olur; karakterin stilleri nesnelere giydirilmez.** Palet, okunurluk ve "tek fikir" ortak kalır. Fikir nesnenin malzemesinden ve yaptığı işten çıkar.

**D1 kararı (2026-12-25): B "Su halkası".** Parçacık yok; tutununca node'un kendi halkalarından dışa, bırakınca içe bir dalga geçer. En dış halka (menzil 10) hiç oynamaz. Seçilmeyenler: gerilen zar, renk adımı. Stüdyoda ayarlanabilir (`CORE.rings`: güç, dalga sayısı, süre, genişlik, yaylanma); ayarı onaylanmadı, Unity'ye bağlı değil. Unity'de `CircularRings` / `CircularRotationRing` shader'larına yarıçap kayması olarak girer, `IGrabReactive` haberiyle başlar; `HaloLink.cginc` birleşmesiyle uyumuna bakılacak. Halkası olmayan spiral node'un kendi fikirleri aşağıda.

**Stüdyoda üçer fikir, seçim bekliyor (`js/nesne.js`, 2026-12-25):**

- **D2-D3 kırılan platform:** A içe kapanan kareler, B dönen karo, C dökülen çerçeveler. Collider zamanı değişmez (kırılma başladıktan 0,25 sn sonra kapanır); hiçbiri geri birleşmeye dokunmaz.
- **D5 pena:** A titreşen tel, B akor vuruşu, C dönen pena. Uçuş süresi (0,4 sn) ve telin kopması bugünkü gibi. Kapı tasarımı parçacığı dışarıda bırakmıştı; üçü de parçacıksız.
- **Spiral node (D1):** A çizgide yürüyen şişkinlik, B kurulan yay (`_Curl` ile), C çizgide koşan noktalar. Tutununca dışa, bırakınca içe. Ters dönen spiralin kanatları zaten açılıp yeniden burulur; ona ayrı fikir çizilmedi.
- **D4 checkpoint:** A sahne bandı, B taç mührü, C sahne ışığı. Bugün görünmez bir tetik; hangisi seçilirse yeni bir görsel nesne gerekir.
- **D6 takas bloğu:** A pullu kumaş, B soyulan çıkartma, C zıplayan karolar. Hücrelerin geçiş zamanı (collider) değişmez, yalnız görüntü.
- **D8 peri:** A kanat pulları, B kesik uçuş çizgisi, C ikiz kurdele. Bugünkü `TrailRenderer`'ın (0,25 sn) yerine.
- **D9 asit:** A şişip patlayan kabarcık, B sıçrayan damla, C gezen köpük. Dalga, köpük ve ölüm tepkisi zaten var; bunlar yalnız yüzeyin canlılığı. 16 piksel/birim ızgarada. B zararlı bir şey sanılabilir. Eski `FX_AcidBubble`/`FX_AcidFog` hiçbir odada doğrudan kullanılmıyor; akan asit yalnız 2. odada, ona fikir çizilmedi.
- **D10 tam tur node'u:** A bir tur atan ibre, B ayrılan dilimler, C dikişten çıkan vuruş. Yalnız test odasında; yerçekimi node'u kendi görselini kullanıyor.
- **D10 kapı çarpması:** A zemin teli, B köprü yaylanması, C vuruş çizgileri. Tellerin titremesi zaten var, üstüne eklenir.
- **D10 dash tuzağı:** A sırayla batan dikenler, B yırtılan kâğıt, C kabaran mürekkep. Öldürmeye başlama anı (0,6 sn) aynı. A'da bazı dikenler öldürmeden önce tam boya ulaşır.
- **D10 yarış bayrağı:** A şaklayan kumaş, B dönen kareler, C titreyen direk. Hazır sprite'ın kalkışı kalır.
- **D11 yerçekimi sınırı:** A koşan üçgenler, B esneyen sınır, C kopan üçgen. Üçgenlerin yön değiştirmesi bölge çevrilince zaten oluyor, o yüzden önceki "üçgenler yeni yöne döner" fikri bırakıldı.
- **D12 yıldız parçasının dönüşü:** A toplanan kesik çizgi, B köşesinden yapışma, C folyo izi. Uçuş (0,6 sn) aynı.
- **D13 birleşme:** A kapanan dikişler, B kabaran kâğıt kenar, C sırayla fırlayan kollar. Oyunda basılma, parıltı, ses ve titreşim zaten var; eklememek de iyi bir seçenek.
- **D14 diken:** A diyapazon, B boyanan uçlar, C tuş dalgası. Öldürme alanı değişmez. Ekran yaklaşık 0,33 sn'de kapandığı için ilk 0,25 sn'de okunmalı.
- **D15 başa dönen platform:** A nokta nokta sönme, B kâğıt yarığı, C akordeon. Üstünde durulan süre (collider) değişmez. Uçların ekranda görünüp görünmediğine oyunda bakılmadı; görünmüyorsa gerek yok.
- **D16 oda havası:** A rüzgârla kıpırdayan şekiller, B kâğıt kırpıkları, C uçuşan baskı noktaları. Arka plan belgesinin kuralı "kendi kendine hareket etmez"; yalnız A buna uyar (sadece oyuncu geçince kıpırdar).

**Kullanıcının seçimleri (2026-12-25, 19 efektin hepsi stüdyoda onaylı).** Ayarların tamamı: `tools/efekt-studyosu/secimler/2026-12-25-dunya.json`. Güç ve süre belirtilmedikçe 1.

| Nesne | Seçilen |
|---|---|
| Node'a tutunma ve bırakma (D1) | Su halkası, "Dengeli" |
| Spiral node (D1) | A Çizgide yürüyen şişkinlik, güç 0,75 |
| Kırılan platform (D2-D3) | C Dökülen çerçeveler, güç 0,75 |
| Checkpoint (D4) | B Taç mührü |
| Pena (D5) | B Akor vuruşu |
| Takas bloğu (D6) | A Pullu kumaş |
| Peri (D8) | A Kanat pulları |
| Asit (D9) | A Şişip patlayan kabarcık |
| Tam tur node'u (D10) | C Dikişten çıkan vuruş |
| Kapı çarpması (D10) | C Vuruş çizgileri |
| Dash tuzağı (D10) | B Yırtılan kâğıt |
| Yarış bayrağı (D10) | B Dönen kareler |
| Yerçekimi sınırı (D11) | A Koşan üçgenler |
| Yıldız parçasının dönüşü (D12) | C Folyo izi |
| Yıldızın birleşmesi (D13) | B Kabaran kâğıt kenar |
| Diken (D14) | B Boyanan uçlar |
| Başa dönen platform (D15) | A Nokta nokta sönme |
| Oda havası (D16) | A Rüzgârla kıpırdayan şekiller |

Hepsi `js/dunya.js`'de çizili; bugünkü hâller koddan ve prefab'lardan okunan sayılarla çizildi, Play Mode'da karşılaştırılmadı. Unity'ye hiçbiri bağlı değil.

İyi durumda: launch pad, yıldız, peri toplama, kavanoz, çiçek poleni, saat, hareketli platform izi.

### Önce kodda düzelmesi gerekenler

Bunları hiçbir çizim çözmez:

1. Dash kopyasının saydamlık ayarı okunmuyor, prefab'daki tam değerden başlıyor (`GhostAfterimage.cs:44`). Doğrulandı.
2. Sapan durumu iz ve kopya koşullarında yok (`PlayerVFXManager.cs:90,104`). Doğrulandı.
3. İniş efekti düşme hızını almıyor, hız `OnLand`'de hazır (`NormalState.cs:166,189`). Doğrulandı.
4. Hyper izi belgede var, kodda yok: `IsHyperFlight`'ı kimse okumuyor. Doğrulandı.
5. Oyuncunun izi hiçbir yerde temizlenmiyor; yeniden doğarken boydan boya çizgi çizebilir. Kod doğrulandı, görüntü Play'de bakılacak.
6. Zıplama ve iniş tozu 1 saniyelik; bitmeden yeniden çağrılınca çıkmayabilir. Şüphe, Play'de bakılacak.
7. Yerde biten dash tam iniş efektini oynatıyor; hit-stop sırasında dash kopyaları üst üste biniyor. Kod okuması, Play'de bakılacak.

## 2. Mantıklı mı?

Evet. Görünüm işi çoğunlukla seçme işine çevrilebilir: site seçenek üretir, kullanıcı beğendiğini seçer. Poz Stüdyosu'ndan alınan gerçek Barda hareketleri burada hazır duruyor. İki sınırı var: site eksik **tetikleri** ekleyemez (listenin çoğu bugün koddan hiç çağrılmıyor) ve oyundaki hissi kanıtlayamaz; son karar gamepad ile verilir.

## 3. Siteden ne çıkacak?

| Yol | Artı | Eksi |
|---|---|---|
| A. Yalnız sprite şeridi, Animator oynatır | Sitede görünenin aynısı | Hıza, yöne, yüzeye uyamaz; her efekte ayrı obje ve controller |
| B. Yalnız Particle System ayarı | Esnek, hafif | Güçlü tek şekiller zor; site ile Unity farklı görünebilir |
| **C. Türe göre karışık (öneri)** | Her efekt doğru araçla | Unity tarafında bir içe aktarıcı gerekir |

**C'nin ayrıntısı.** Site her efekt için bir PNG + bir ayar dosyası (JSON) verir. Unity'de tek menü komutu bunlardan hazır prefab üretir; elle Particle System ayarlanmaz.

- **Dağılan parçalar** (koşu, kayma, kırılma): küçük parça resimleri + Particle System.
- **Tek vuruş şekilleri** (dash patlaması, iniş, zıplama, tutunma): kare kare çizilmiş şerit. Bunu da Particle System oynatır (tek parçacık, Texture Sheet Animation), Animator değil: tek `Play()` ile çalışır, ayrı controller istemez. Animator yalnız gövde animasyonuna kare kare kilitli bir şey gerekirse.
- **İzler** (dash, sallanma, sapan): şerit dokusu + genişlik ve renk eğrisi, Trail Renderer'a. Hıza göre kalınlaşma küçük bir kod işi.

Site yalnızca Unity'de birebir karşılığı olan özellikleri sunar. Kabul ölçüsü: aynı efektin site ve Unity görüntüsü yan yana konduğunda aynı görünmesi.

## 4. Site: Efekt Stüdyosu

`tools/efekt-studyosu/`, `efekt-studyosu.cmd` ile açılır; internet gerekmez.

```
+--------------+--------------------------------+------------------+
| EFEKTLER     |   sahne: Barda hareketi        | 6 SEÇENEK        |
| K1 Sapan   o |   döngüde oynar, efekt         | [ ][ ][ ]        |
| K2 Dash    + |   doğru anda çıkar             | [ ][ ][ ]        |
| K5 İniş    o |                                | "Buna benzer 6"  |
| ...          |   [Bugünkü | Yeni] [Yavaş]     | Boy   -----o--   |
|              |   [Arka plan] [CRT] [Uzaklık]  | Miktar --o-----  |
| o yok + onay |                                | Süre  ---o----   |
+--------------+--------------------------------+------------------+
```

- **Çizim bilgisi istemez.** Efekt seçilir, altı seçenek canlı oynar, beğenilenden "buna benzer altı" istenir. İnce ayar birkaç sürgü: boy, miktar, süre, hız, sertlik, renk.
- **Gerçek koşulda bakılır:** gerçek Barda kareleri, oyundaki kamera uzaklığı, oyunun krem arka planı ve soluk şekilleri, yaklaşık CRT. Hareket hızları `PlayerStatsSO`'dan alınır.
- **Bugünkü / Yeni** yan yana, yavaş çekim ve tek kare ilerletme.
- **Hepsi birlikte:** koş, zıpla, dash, sallan, in dizisi; efektler aynı aileden mi, ekran kalabalık mı görülür.
- **Dışa aktar:** onaylanan bütün efektler tek klasöre.
- İsteyen kendi parça PNG'sini yükleyebilir.

**Görsel kurallar** (oyundaki kararlardan): az ve büyük şekil, tek fikir; yalnız oyunun paleti; krem arka planda mürekkep konturla ya da koyu tonla okunur; düz kare yok, arka plandaki karelerle karışıyor; CRT'de titreyecek kadar küçük parça yok.

**Dahil değil:** ses, titreşim, ekran sarsıntısı, shader efektleri, geri birleşme.

## 5. Sıra

1. **Stil denemesi (küçük, atılabilir sayfa).** Üç efekt (koşu, dash, sapan izi) üç stilde: *Kâğıt kesik* (oyuncunun çıkartma konturuyla aynı dil), *Şeker* (ambalaj kırpığı ve şeker parçası), *Baskı noktası* (hareketli platform iziyle aynı dil). Kullanıcı birini seçer. Sonraki her şey buna bağlı.
2. **Uçtan uca tek efekt.** Site iskeleti + iniş tozu + Unity içe aktarıcısı. Site ile Unity görüntüsü karşılaştırılır; tutmazsa bütün siteyi kurmadan öğrenilir.
3. **Karakter, öncelik 1** (K1-K8) ve yukarıdaki kod düzeltmeleri.
4. **Karakter, öncelik 2** (K9-K16).
5. **Dünya** (D1-D16, D7 hariç).

Her adımın sonunda gamepad testi var. Rakip hayaleti iz ve tozları ayrı kopyalıyor (`GhostDashFx`, `GhostDust`); yeni efektler oraya ayrıca bağlanmalı.

**Unity kuralları:** `Sprite-Unlit-Default` ya da özel shader; oyuncunun üstündekiler `VFX` katmanında; ölümde ve oda uyanınca temizlenir; hit-stop'ta donar; ayarlar ScriptableObject'te.
