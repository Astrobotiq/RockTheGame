# Yıldız toplanabilir: ananasın yerine holografik sticker yıldız

*2026-12-11. Kullanıcının seçimi: mockup [`ui-research/toplanabilir/yildiz.html`](ui-research/toplanabilir/yildiz.html) → **Y4 Holografik sticker**. Görsel referans o paneldir (çizim kodu `// ---------- Y4 Holografik sticker ----------` bölümünde). Elenen yönler: aynı sayfadaki Y1–Y10 ve [`kaset.html`](ui-research/toplanabilir/kaset.html).*

## Ne değişiyor, ne değişmiyor

- **Değişen:** ananasın görünümü, ananas parçalarının görünümü, birleşme anı, toplama efekti, HUD ikonu, sesler.
- **Değişmeyen davranış:** `Collectible` kuralları (ölünce geri gelir, checkpoint'te kalıcı olur), `CoinEffect` sayacı, `AirborneCoinShardManager` kuralları (havada topla, yörüngede dön, erken inişte geri uç, hepsi alınıp yere basınca birleş, hedef ayrıca toplanır). Bu kurallara dokunmak gerekirse dur ve sor.
- **Amaç yok** (GDD §12 madde 4, karar 2026-12-11): yıldız yalnızca ek meydan okuma. Meta, harita, kilit açma ekleme.
- **Kod adları kalır:** `CoinEffect`, `AirborneCoinShardManager`, `CollectibleInventorySO.AddCoin`, `HudCounterPanel.pineappleIcon` yeniden adlandırılmaz (en küçük diff). Prefab adları değişir (YS4).

## Görünüm (Y4)

- **Silüet:** beş köşeli, köşeleri hafif yuvarlatılmış yıldız (iç yarıçap / dış yarıçap ≈ 0.5). Oyun boyu **≈ 1.6 birim** dış çap, kâğıt kenar dahil (ortho 12'de ≈ 24 CRT px). Ananas bugün `scale 8`, collider ≈ 1 × 1 birim.
- **Katmanlar (dıştan içe):** mürekkep halka `#140C1C` (≈ 1 CRT px = 0.067 birim) → kâğıt kenar `#F1E6C7` (≈ 2 CRT px) → gümüşi folyo (eğik gradyan `#E9E5F3 → #C9D3EE → #EAD9F1 → #D3ECE6`) → üstüne basılı sarı yıldız `#FCAE04` (%92, dış yarıçapın ≈ %56'sı) → holo parıltı katmanı.
- **Holo parıltı:** üç tip, malzemeden seçilir (oyunda karşılaştırmak için): **gökkuşağı bandı** (varsayılan; pembe → sarı → beyaz → camgöbeği → mor, yumuşak kenarlı eğik bant), **glitter noktaları**, **tarama çizgili holo**. Mockup'taki renk ve oranlar başlangıç.
- **Hıza bağlı:** parlaklık ve bandın kayması objenin **ekrandaki** hızından gelir (dünya hızı − kamera hızı). Böylece kamera kaydıkça duran yıldız da parlar, yörüngedeki parçalar çok parlar, oyuncu durunca yıldız sakinleşir. Boşta en az ≈ %10 parıltı kalır ve yıldız hafifçe süzülür (yukarı-aşağı ≈ 0.08 birim), tamamen ölü görünmesin.
- **Kâğıt kenar oyuncunun K2 konturuyla aynı dil**, ama oyuncu konturu render feature'ı (`PlayerOutline` katmanı) burada **kullanılmaz**: yıldızın kenarı kendi shader'ında, daha kalın, çıkartma kesimi gibi çizilir. Oyuncunun turuncusu (`#FF6736`) ve pembesi kullanılmaz.
- **Desen ve parıltı shader'da** (`docs/systems/` kalıbı: `SpiralNode.shader`, `HazardCore.shader`). Doku yok, SDF ile çizilir; CRT zaten pikselleştirir. Piksel art değil.

## Parça sayısı değişken (kullanıcı, 2026-12-11)

Bulmacalar her zaman 5 parçalı olmayacak. Bugün: oda 15 → 3 parça (2026-12-25'e kadar 2), oda 14 ve 17 → 3 (prefab varsayılanı), oda 26 → 4. Yıldız, bulmacanın `shards` listesinin uzunluğuna (`n`) göre kendiliğinden bölünür:

- Yıldız **10 dilime** ayrılır: her kol, merkezden ucuna giden çizgiyle ikiye. Dilim sınırları sırayla **vadi** (merkez → iç köşe) ve **sırt** (merkez → uç) çizgileridir.
- **n ≤ 5:** kesikler yalnızca vadilerden geçer, kollar bölünmez. 5 kol, sıralı `n` gruba olabildiğince eşit dağıtılır (n=2 → 3+2 kol, n=3 → 2+2+1, n=4 → 2+1+1+1, n=5 → 1'er). Kırılmış bir çıkartma gibi, parçalar eşit olmak zorunda değil.
- **6 ≤ n ≤ 10:** `n − 5` kol sırtından ikiye bölünür (yarım kollar), geri kalanı tam kol.
- **n = 1:** tek parça bütün yıldızdır. **n > 10:** desteklenmez, Editor'de uyarı ver, ilk 10'u kullan.
- Merkez beşgen parçalara vadi çizgilerinden bölünür; her parçanın merkezde kendi payı vardır (merkez sonradan "belirmez").
- **Parçalar tam yıldız boyunda dilimlerdir**, küçültülmez. Mockup'taki küçük kollar (≈ 0.5 birim, 7–8 CRT px) oyunda seçilemiyordu; dilimler 0.8–1.2 birim olur.
- **Her parça kendi kesim çizgisiyle çıkartmadır:** kâğıt kenar ve mürekkep halka kesik kenarları da sarar.
- Kesim yönü sabit: ilk vadi yukarı-sol, ilk parça `shards[0]`. Tasarımcı hangi parçanın nerede durduğunu `shards` sırasıyla seçer.

## Parça görünümü v2: silüet + dolu parça (kullanıcı, 2026-12-11)

İlk uygulamadaki dilimler oyunda iyi durmadı: havada şekilsiz "kırık pizza" gibi okunuyorlardı, tek kollu dilim de küçük kalıyordu. Alternatifler [`ui-research/toplanabilir/yildiz-parcalari.html`](ui-research/toplanabilir/yildiz-parcalari.html) sayfasındaydı, kullanıcı **P2 "Silüet + dolu parça"** yönünü seçti. Silüetin boş kısmının nasıl çizileceği [`yildiz-p2.html`](ui-research/toplanabilir/yildiz-p2.html) sayfasında karşılaştırıldı; seçim **G0 "İnce kesik çizgi"**, **silüet boyu 1.0** (ilk P2'de 0.8'di, küçük kalıyordu). Bu bölüm, yukarıdaki "Parça sayısı değişken" bölümünün görünüm maddelerinin ve aşağıdaki "Birleşme anı" bölümünün yuva kısmının yerine geçer. Dilim kuralı (`StarSliceLayout`, n ≤ 5 vadiden, n > 5 sırttan) aynen kalır.

- **Her parça bütün yıldızın boyunda çizilir.** Parçanın merkezi yıldızın merkezidir; görsel artık dilimin ağırlık merkezine kaydırılmaz.
- **Dolu kısım:** parçanın kendi dilimi, bugünkü gibi tam sticker: folyo, sarı baskı, holo. Kesik kenarlar da kâğıt kenar ve mürekkep alır. Kâğıt kenar dolu kısımda bütün yıldızınkinin yarısı kadar ince (≈ 0.07 birim). Mockup'taki `pw: 0.07` değeri, silüetin içinde kalın kâğıdın tıknaz durmaması için.
- **Boş kısım (silüet), yani yıldızın dilim dışında kalanı:**
  - Dolgu kâğıt rengi `#F1E6C7`, %55 opak.
  - Yıldızın dış çizgisi boyunca kesik mürekkep çizgi var. Kalınlığı ≈ 0.08 birim; kesik 0.13 birim, boşluk 0.09 birim, kenar boyunca ölçülür. Kesikler açıya göre yerleştirilirse uçlarda seyrelir, kenar uzunluğuna göre yerleştirmek tercih edilir.
  - Silüete kâğıt kenar ve holo yok.
- **Shader:** `StarSticker.shader` zaten tam yıldız SDF'sini ve dilim maskesini hesaplıyor. Silüet için dilim dışında kalan yıldız alanını (`sdStar` içi ve `slice > 0`) yukarıdaki gibi boyamak yeter. Yeni property'ler: `_GhostAlpha` (0.55, tam yıldızda 0), `_GhostDash` (0.13), `_GhostGap` (0.09), `_GhostLine` (0.08), `_SlicePaperWidth` (0.07). Tam yıldız (`_SliceFrom` 0 / `_SliceTo` 360) bugünkü gibi görünür.
- **Quad boyu:** parça quad'ı tam yıldızı ve silüet çizgisini sığdırmalı. Bugün dilim kadar bir alan çizildiyse büyüt.
- **Collider:** parçanın collider'ı yıldız merkezinde kalır, boyutu bugünkü gibi. Görsel büyüdü diye toplama alanı büyümez.
- **Yörünge:** parçalar bugünkü gibi kendi etrafında döner. Silüet tam yıldız olduğu için dönerken de bütün yıldız okunur.
- **Birleşme (yuva yerine):**
  - Her parça hedefin **merkezine** uçar; yuva ofseti yok, hepsi aynı noktaya gider. Dönüşü 0'a yumuşar.
  - Varınca silüetler üst üste biner, dolu kısımlar yıldızı tamamlar.
  - Birleşmenin son ≈ %25'inde silüetin opaklığı 0'a iner (`_GhostAlpha`).
  - Sonra "şap", ardından hedef yıldız ve holo dalgası, bugünkü gibi.
- **Oyunda kontrol:** okunurluk `Shapes` ve `Hatch` zeminde ölçülür, ortho 12'de. Kesik çizgi 1 CRT px'e iner. Kullanıcı mockup'ta bu kalınlıkla seçti, ama oyunda kaybolursa `_GhostLine` değerini 0.14'e çıkar (mockup'taki G1 kalınlığı) ve bunu kullanıcıya göster.

## Birleşme anı

- Bugün parçalar hedefe uçup kaybolur, hedef `mergeFlyDuration` sonra açılır. Yeni: her parça **kendi yuvasına** (hedef merkezi + dilimin ağırlık merkezi) uçar ve dönüşü yıldızdaki açısına oturur; son ≈ 0.1 sn'de "şap" diye yapışır (küçük ezilme, kâğıt kenarı bir kare beyaz).
- Hepsi oturunca parçalar kapanır, hedef yıldız aynı kare açılır ve üstünden **tek bir holo dalgası** geçer (≈ 0.7 sn, hız ne olursa olsun tam parlaklık).
- Yörüngede parçalar yavaşça kendi etrafında döner (≈ 90°/sn), hem okunurluk hem parıltı için.
- Erken iniş (geri uçuş) bugünkü kavisle kalır; parçalar uçarken dönüşü yuvalarındaki açıya ya da başlangıç açısına geri yumuşar.

## Task'lar

Hepsi `feature/star-collectible` dalında. Sahne ya da prefab kaydı ve Play Mode'a girip çıkmak kullanıcının canlı Editör'ünü etkiler: **önce sor**. Prefab/sahne işleri yalnızca `unity command eval` ile; `.unity` / `.prefab` YAML'ı elle düzenleme.

### YS1 · Yıldız dilim matematiği ve testleri (#code)

- Yeni saf statik sınıf `StarSliceLayout` (`New-Scripts/Collectible/`): `Build(int pieceCount)` → her parça için `fromAngle`, `toAngle` (yıldız merkezine göre, derece), ağırlık merkezi ofseti (birim yıldızda), `n` kuralları yukarıdaki gibi.
- Yeni saf statik `HoloShineMath`: ekran hızından (birim/sn) parıltı yoğunluğu (`idle` alt sınır, `gain`, `max`, yumuşatma zaman sabiti) ve faz ilerlemesi. Değerler YS2'deki SO'dan gelir.
- EditMode testleri (`Assets/Tests/EditMode/StarSliceLayoutTests.cs`, `HoloShineMathTests.cs`): n = 1…10 için açıların 360°'yi boşluksuz ve çakışmasız kapladığı; n ≤ 5'te tüm sınırların vadi açısında olduğu; n=2 → 3+2, n=3 → 2+2+1, n=4 → 2+1+1+1 kol; n=7 → 2 kol bölünmüş; ağırlık merkezlerinin dilimin açı aralığında durduğu; hız 0'da yoğunluğun `idle`, büyük hızda `max` olduğu.
- **Bitti:** derleme temiz, iki test dosyası geçiyor.

### YS2 · `StarSticker` shader'ı, malzeme ve ayar SO'su (#code)

- `Assets/Shader/StarSticker.shader` (URP 2D, sprite-unlit gibi; quad üstünde SDF):
  - Yuvarlatılmış yıldız SDF'si; dilim maskesi `_SliceFrom` / `_SliceTo` (derece; tam yıldız için 0/360). Parçanın SDF'si = yıldız ∩ açı dilimi, böylece kâğıt kenar ve mürekkep halka kesik kenarları da sarar.
  - Katmanlar ve renkler yukarıdaki "Görünüm" bölümündeki gibi, renkler malzeme property'si.
  - `_ShineType` (0 bant, 1 glitter, 2 tarama), `_Shine` (0–1 yoğunluk), `_ShinePhase`, `_ShineAngle` (hareket yönü), `_Sweep` (birleşme dalgası, −1 kapalı, 0–1 ilerleme), `_Flash` (kenar beyazlaması).
  - Kenarlar antialiased (`fwidth`), dünyada sabit kalınlık (kenar kalınlıkları birim cinsinden property).
- `Assets/Material/Collectible/M_StarSticker.mat`.
- `StarStickerSettingsSO` (`Assets/Scripts/New-Scripts/Collectible/`, asset `Collectible/SO/StarStickerSettings.asset`): boyut, süzülme genliği ve hızı, `HoloShineMath` değerleri, yörüngede dönüş hızı, birleşme "şap" ve dalga süreleri, toplama efekti değerleri. Başlangıç değerleri bu belgedeki gibi; hepsi gamepad testine kadar öneri.
- **Bitti:** derleme temiz; Editör'de bir test quad'ında tam yıldız ve n=3 dilimleri doğru görünüyor (Edit Mode ekran görüntüsü, ortho 12'de, `Shapes` ve `Hatch` arka planla; arka planı klonla, bkz. `docs/systems/background.md`).

### YS3 · `StickerShine`: ekran hızıyla parıltı (#code)

- `StickerShine` MonoBehaviour (görsel objede): her kare objenin ekran hızını hesaplar (`Camera.main` ile dünya → görüntü; dünya hızı − kamera hızı da olur), `HoloShineMath` ile `_Shine`/`_ShinePhase`/`_ShineAngle`'ı `MaterialPropertyBlock` ile yazar. Süzülmeyi de bu yapar (yalnızca görsel çocuk, collider kımıldamaz).
- Hit-stop'ta donar (ölçekli zaman). Obje kapalıyken çalışmaz.
- `PlayBurst(float seconds)` (toplama ve birleşme dalgası için `_Sweep`), `Flash()`.
- **Bitti:** derleme temiz; YS1 testleri geçiyor.

### YS4 · Prefab'lar: ananas → yıldız (#code)

- Unity'den yeniden adlandır (`AssetDatabase.MoveAsset`, GUID değişmez, 13 odadaki örnekler kendiliğinden güncellenir): `Collectable-Pineaplle` → `Collectable-Star`, `Collectable-Pineaplle-Part Variant` → `Collectable-Star-Piece Variant`, `PineapplePartManager` → `StarPieceManager`.
- `Collectable-Star`: kök ölçeği 1 yap, eski `visualObject` (ananas sprite'ı) yerine `M_StarSticker`'lı quad + `StickerShine`. Collider dünyada ≈ 1 × 1 birim kalsın (bugünkü değer); görselin büyümesi toplamayı kolaylaştırmasın. Bunu açıklamada belirt, kullanıcı testte karar verir.
- Parça varyantı: aynı görsel, dilimi YS5 atar.
- Odaların prefab override'larında eski ölçek (`scale 8`) ya da sprite override'ı kaldıysa temizle; kontrol: oda 1, 7, 10, 14, 15, 17, 22, 23, 26, 28, 29, 30, 32 prefab'larında yıldızların boyu ve konumu.
- Eski ananas sprite'larını silme (Someday'e bir temizlik satırı önerilebilir).
- **Bitti:** derleme temiz; 13 odanın hepsinde yıldız görünüyor (oda başına bir Edit Mode çekimi ya da tek bir liste: oda → yıldız sayısı → ölçek).

### YS5 · Parça yöneticisi: dilim atama ve yuvaya oturan birleşme (#code)

- `AirborneCoinShardManager.Start`: `shards.Count`'a göre `StarSliceLayout.Build`, her parçanın görseline `_SliceFrom/_SliceTo` (MaterialPropertyBlock) ve yuva ofsetini ata. Parçanın görseli kendi ağırlık merkezinde ortalanır, havada duran parçanın collider'ı görünen dilimin üstünde olur.
- Yörüngede parçalar `StarStickerSettingsSO` hızıyla kendi etrafında döner.
- `TriggerMergeAndUnlock`: her parça hedef + yuva ofsetine uçar, dönüşü yuva açısına tween'lenir, sonda "şap"; hepsi bitince hedef açılır ve `StickerShine.PlayBurst`. Mevcut kavis, süre ve ease alanları korunur.
- Geri uçuş ve ölüm sıfırlaması aynı; ölümde parça dönüşleri de başlangıca döner.
- Kural değişmez: ne zaman birleşip ne zaman geri uçtuğu bugünkü gibi. Bu yöneticinin bugün hiç testi yok (2026-12-11); kuralları kilitleyen bir PlayMode testi istenirse kullanıcı yazar ya da onaylar (CLAUDE.md kural 3).
- **Bitti:** derleme temiz; YS1 testleri geçiyor; Play Mode'da oda 15'te (2 parça) birleşme ve erken iniş bir kez gözle denendi (Play Mode'a girmeden önce sor).

### YS6 · Toplama efekti ve titreşim (#code)

- Yıldız toplanınca: kısa büyüyüp kaybolma (≈ 0.15 sn), holo dalgası, 5–6 küçük parıltı (yıldız renklerinde) ve HUD'a doğru uçan küçük bir iz. Var olan havuzlu efekt kalıbını kullan (`FairyFx`, `VFX` sorting katmanı); yeni bir tween sistemi yazma. Hit-stop ekleme (his kararı kullanıcının).
- Parça toplanınca: daha küçük bir parıltı.
- Titreşim: `StarVibrationSettingsSO` (`*VibrationSettingsSO` kalıbı, `HapticManager`): yıldız toplama, parça toplama (hafif), birleşme "şap". Başlangıç değerleri peri toplamaya (`fairyCollect`) yakın ama daha hafif.
- **Bitti:** derleme temiz; değerler belgede başlangıç önerisi olarak yazılı.

### YS7 · HUD ikonu (#art)

- `Assets/UI/Icons/` altına yıldız ikonu (sticker: kâğıt kenar + mürekkep, gümüşi folyo, sarı yıldız; holo yok, durağan). Boy, ananas ikonuyla aynı sanat pikseli ölçüsü (`HudCounterPanel.IconArtPixels` 24).
- `NewScene` → `Managers/HudCounter` → `pineappleIcon` alanına ata. Sahneyi kaydetmeden önce kullanıcıya sor.
- **Bitti:** Play Mode'da (`--source screen`) sayaç açılınca yıldız ikonu görünüyor; ekran görüntüsü.

### YS8 · Sesler (#art)

- `AudioCueSO`'lar: parça toplama (her parçada yükselen bir nota; perde `n` içindeki sıraya göre), birleşme "şap" + kısa akor, yıldız toplama, geri uçuş (inen kısa glissando). Mevcut `collectSoundCue` alanlarını kullan; geri uçuş ve birleşme için yöneticiye ses alanı gerekirse ekle.
- Ses kaynağı kullanıcının kararı: önce `docs/ses-arastirmasi/` kalıbıyla adayları sun, sonra bağla.
- **Bitti:** cue'lar bağlı, kullanıcı adayları seçmiş.

### YS9 · Belgeler (#code)

- `docs/systems/collectibles.md`: tablo (ananas → yıldız, prefab adları), "Tek nefeste" bölümüne değişken parça kuralı ve yuvaya oturan birleşme, görünüm özeti, "Son kod doğrulaması" tarihi.
- `docs/GDD.md` §6.2 toplanabilirler satırı ve §8.1 görsel dil cümlesi ("turuncu ananas").
- HUD bölümünde "ananas sayacı" → "yıldız sayacı" (kod adı `pineappleIcon` olarak kalır, bunu belirt).

### YS10 · Yıldız görseli gözle ve gamepad testi (#test)

- Play Mode, oyun kamerası (ortho ≥ 12), `Shapes` ve `Hatch` arka planlarında: yıldız uzaktan okunuyor mu; node, peri, oyuncu ve dikenle karışıyor mu.
- Parıltı: kamera kayarken ve dururken nasıl; üç parıltı tipini karşılaştır, birini seç.
- Bulmacalar: oda 15, 14 ve 17 (3 parça), 26 (4): parçalar okunuyor mu, birleşme yuvaya oturuyor mu, erken iniş, ölüm, checkpoint sonrası kalıcılık.
- Boy (1.6) ve collider (≈ 1) doğru mu.

### YS11 · Ses ve titreşim gamepad/kulak testi (#test)

- YS6 titreşimleri ve YS8 sesleri gamepad ve kulakla.
