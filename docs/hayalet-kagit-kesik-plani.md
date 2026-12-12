# Hayalet görünüşü: C "Kâğıt kesik" (HK1–HK5)

Karar tarihi: 2026-12-12. Mockup: [`ui-research/hayalet/yonler.html`](ui-research/hayalet/yonler.html) (kart C).
Kapsam: iki hayalet de, çünkü ikisi aynı `GhostView`'dan kurulur: multiplayer rakibi (`MultiplayerSession`) ve kayıt
hayaleti (`SelfRace/SelfRaceRoom`). Önceki iş (kollar, eller, yerçekimi, taç): [`hayalet-gorsel-esitlik-plani.md`](hayalet-gorsel-esitlik-plani.md).

## Niyet

Bugünkü hayalet oyuncunun %55 saydam, tint'li kopyası. Kullanıcının yorumu: "soluk ve sıkıcı, oyunun bir parçası
gibi değil, çirkin bir pembe". Pembe, oyuncunun pembe gövdesinin tint ve saydamlıkla kâğıt zemine karışmasından
geliyor; rengi değiştirmek tek başına çözmez.

Yeni hayalet, oyuncunun **kâğıttan kesilmiş düz renk silüeti**: opak, tek mürekkep rengi, iç detay yok, kalın kâğıt
beyazı kenar ve hafif gölge. Oyuncu renkli sticker'sa hayalet aynı sticker'ın arkası. Fikir matbaa mürekkepleri:
oyuncu magenta, hayaletler öteki mürekkepler.

## Hedefler

- Hayalet her zeminde (kâğıt, kraft duvar, level arka plan shader'ı) net okunur, solmaz.
- Oyuncunun renklerinden hiçbirini taşımaz; tek istisna aşağıdaki **taç**.
- Kendi kayıt hayaletin ile multiplayer rakibi renkten ayrılır.
- HG1–HG5 davranışları aynen kalır: kollar ve eller, göz bakışı ve kırpma, ters yerçekimi taklası, dash kopyaları,
  iz, toz, ceza balonu, görünürlük.

## Hedef dışı

- Oyuncunun kendi dash art görüntüleri (`Ghost.prefab`), K2 konturu, hayalet platform konturu (`GhostOutlineView`).
- Hareket, ağ protokolü, kayıt biçimi: hiçbiri değişmez. Yalnız çizim.
- Hayaletin ses ve titreşimi.

## Başarısızlık sayılır (çalışsa bile)

- Hayalet oyuncunun önüne çizilir ya da oyuncuyla karıştırılır ("ikinci oyuncu" okuması; mockup'ta bilinen risk).
- Kol ile gövde arasında, gözlerin çevresinde dikiş ya da kenar çizgisi görünür.
- Cyan rakip mor-mavi diken/asit gibi tehlikelerle karışır.
- Taç dışında bir yerde oyuncu rengi (pembe, turuncu, eldiven beyazı) sızar.

## Kararlar

| Konu | Karar | Kimden |
|---|---|---|
| Yön | C "Kâğıt kesik" | Kullanıcı |
| Gövde, kollar, eller, dash kopyaları, iz, toz | Opak, tek düz mürekkep rengi (sprite alfası korunur, renk bilgisi atılır) | Öneri, kullanıcı onayladı |
| Renkler | Kayıt hayaleti koyu mürekkep `#3a3746`, MP rakibi cyan `#18a3c8` | Öneri, kullanıcı onayladı |
| Kenar | Dışta kâğıt beyazı kenar + hafif gölge, birleşik silüetin çevresinde (K2 maske sisteminin ikinci kullanımı) | Öneri, kullanıcı onayladı |
| Gözler | Göz beyazı kâğıt rengi, bebek mürekkep rengi; bakış ve kırpma sürer | Öneri, kullanıcı onayladı |
| Sıra | Hayalet gerçek oyuncunun arkasında (bugünkü `SortingOrderOffset`) | Öneri, kullanıcı onayladı |
| Taç | **Sarı kalır**: silüetteki tek renkli parça. Dash hakkı bitince silüet rengine geçer (HG4'teki `_Blend` geçişi) | Kullanıcı |

## Yaklaşımlar (kenar)

1. **Seçilen: K2 maske sisteminin ikinci kullanımı.** `PlayerOutlineFeature` birleşik silüeti tek maskeden çeviriyor:
   kol gövdeye dikişsiz bağlanır, gözlerin çevresine çizgi çekilmez. Hayaletler için ikinci bir rendering layer
   (`GhostOutline`) ve kendi ayarlarıyla ikinci bir halka. Oyuncu konturuyla aynı dil, aynı CRT pikseli ölçüsü.
2. Elenen: sprite başına kenar (shader'da alfa genişletme). Hızlı ama kol-gövde birleşiminde ve gözlerde dikiş
   bırakır; `player-outline.md` K2'de bu yüzden ekran uzayına geçti.
3. Elenen: silüetin büyütülmüş beyaz kopyası arkada. Kollar ve LineRenderer'lar için tutarsız kalınlık.

## Kısıtlar ve bilinenler

- Gövde `PaletteSwap` shader'ıyla çiziliyor; taç piksellerini `_TargetColor1..3` (sarı tonlar) tanımlıyor. Hayalet
  mürekkep shader'ı tacı aynı hedef renklerle tanır: eşleşen piksel sarı kalır (`_Blend` ile mürekkebe kayar),
  gerisi mürekkep olur.
- `PlayerOutlinePass` maskeyi `_PlayerOutlineMask` global adıyla yayınlıyor, `PlayerOutlineRing` `Player` sorting
  layer'ında `short.MaxValue` sırada çiziyor. İkinci kullanım için ikisi de ayarlanabilir olmalı: hayalet halkası
  hayalet renderer'larının hemen üstünde, **gerçek oyuncunun altında** sıralanır. Oyuncunun K2 davranışı değişmez.
- Feature `Assembly-CSharp`'ta (`Assets/Scripts/CRTEffect/Outline/`); `RockTheGame.Runtime` ona erişemez.
  Hayalet renderer'ları biti kodla alır (`renderingLayerMask`), sabit değer ya da ayar SO'su üzerinden.
- Hayalet renkleri bugün koda gömülü (`GhostView.DefaultTint`, `SelfRaceRoom.GhostTint`). Proje deseni gereği
  ayar SO'suna taşınır (`GhostVisualSettingsSO`: iki mürekkep rengi, kâğıt rengi, taç renkleri). Kenar genişliği ve
  gölge feature ayarında kalır (K2 gibi).
- Okunabilirlik oyunun gerçek arka planında ve ortho ≥ 12 kamerada değerlendirilir, düz zeminde değil.
- Play Mode'a girmeden önce kullanıcıya sorulur (editör onun canlı oturumu).

## Builder'a kalanlar

- Kenar genişliği (başlangıç önerisi: kâğıt 2 CRT pikseli, mürekkep halkası yok) ve gölgenin ofset/alfası. Feel
  kullanıcının işi: başlangıç değerlerini yaz, gözle test iste.
- Dash kopyalarının ve izin mürekkep alfası (bugünkü sönme eğrisi korunur, yalnız renk düzleşir).
- Ceza balonu bugünkü haliyle kalır; kenar balona taşmamalı (balon renderer'ı bit almaz).

## Uygulama notları (2026-12-12, HK1–HK4)

- Başlangıç değerleri (gözle ayarlanır): kâğıt kenar 2 CRT pikseli, mürekkep halkası 0, gölge (2, −2) piksel `#1d1a24` %30, efekt alfası 0,55, halka sırası −3.
- Taç hedefleri `Mat_Player`'dan değil `PlayerColorController`'dan: `Mat_Player`'daki renkler gövde sprite'ıyla eşleşmiyor (çalışma anında eziliyor).
- "Maske adı ayarlanabilir" yerine maske halkanın materyaline bağlandı (ada gerek kalmadı).
- Dash kopyaları, iz ve toz kenar **almaz** (yarı saydam; oyuncu konturunda da yoklar).
- Sapan hakkının el rengiyle gösterimi kalktı (eller tek mürekkep). İstenirse ayrı bir karar.
- Çekimler Edit Mode'da, oda 25'te, geçici kamera ve geçici oyuncu kopyasıyla: [`hk-oyun-olcegi.png`](ui-research/hayalet/hk-oyun-olcegi.png) (ortho 12), [`hk-yakin.png`](ui-research/hayalet/hk-yakin.png), [`hk-dash-salinim.png`](ui-research/hayalet/hk-dash-salinim.png). Play Mode ve iki pencere MP'de bakılmadı (HK5).

## Tasklar

- **HK1: Hayalet mürekkep shader'ı ve ayar SO'su** #code - `GhostInk` shader'ı (sprite + LineRenderer: renk = mürekkep,
  alfa = doku alfası × vertex alfası; gövde varyantında taç hedef renkleri sarı kalır, `_Blend` ile mürekkebe kayar),
  `GhostVisualSettingsSO` (Resources'tan yüklenir, iki renk + kâğıt + taç). EditMode: taç pikseli `_Blend` 0/1'de
  doğru renk, taç dışı piksel her zaman mürekkep.
- **HK2: Bütün hayalet renderer'ları mürekkebe geçer** #code - `GhostView` gövde, `GhostEyes` (beyaz = kâğıt,
  bebek = mürekkep), `GhostArms` (çizgi, kontur, el), `GhostDashFx` (kopyalar + iz), `GhostDust`; tint parametresi
  yerine SO'dan rol (kayıt / MP) ile renk. `SelfRaceRoom` ve `MultiplayerSession` rolü verir. Testler gerçek
  `Player.prefab`'la; oyuncunun materyaline dokunulmadığını doğrular.
- **HK3: Kâğıt kenar: K2 maskesinin ikinci kullanımı** #code - `PlayerOutlineFeature`'da maske adı, sorting layer/
  sırası ve gölge ayarlanabilir; renderer asset'ine `GhostOutline` layer'ıyla ikinci feature. Hayalet renderer'ları
  biti alır (balon hariç). Oyuncu K2'si birebir aynı kalır. `systems/player-outline.md` güncellenir.
- **HK4: Belgeler ve oyun içi çekim** #code - `systems/multiplayer.md` hayalet bölümü, `hayalet-gorsel-esitlik-plani.md`
  durum notu, oda 25'te kayıt hayaleti + MP çekimi `docs/ui-research/hayalet/` altına (Play Mode için önce sor).
- **HK5: Kâğıt kesik hayalet gözle ve gamepad testi** #test - iki pencere MP + oda 24 → 25: kâğıtta, kraftta ve
  dikenlerin yanında okunuyor mu, ikinci oyuncu gibi mi duruyor, kollar ve gözlerde dikiş var mı, taç sarı/mürekkep
  geçişi, ters yerçekimi; `feel-notlari.md`. Açık HG6 da buradaki görünüşle birlikte test edilebilir.

Sıra: HK1 → HK2 → HK3 (HK3 HK2'den bağımsız başlayabilir) → HK4 → HK5.
