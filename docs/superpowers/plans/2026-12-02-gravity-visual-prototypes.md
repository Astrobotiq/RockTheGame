# Yerçekimi görsel prototipleri: 5 tasarım Unity'de, yan yana test odası

*Tarih: 2026-12-02. Dal: `feature/gravity-visual-prototypes` (`feature/hyper-dash` ucundan). Uygulayan: Sonnet 5.5 alt ajanları, planlayan/denetleyen: Opus.*

## Amaç

Kullanıcı tasarımları arkadaşlarına **oyunda** gösterip fikir alacak. Bitmiş ürün değil, her tasarımın son HTML hâlinin Unity'de görünür ve oynanır karşılığı. Kalite çıtası: "HTML'deki gibi görünüyor ve çalışıyor". Final kod değil; ama mevcut yerçekimi sistemini bozmamalı ve mevcut odalar (oda 102/103 dahil) bugünkü gibi kalmalı.

## Kapsam: 5 tasarım (HTML = şartname)

| Kod | Tasarım | Şartname (kaynak kod dahil oku) |
|---|---|---|
| A | Madde · "Safra" r2 | `docs/ui-research/yercekimi-v4/a-madde-r2.html` |
| B | Sınır · tarak + eksantrik halka r2 | `docs/ui-research/yercekimi-v4/b-sinir-r2.html` |
| C | Işık · "Düşen gölge" r2 | `docs/ui-research/yercekimi-v4/c-isik-r2.html` |
| D | Rock · "B Yüzü" r2 | `docs/ui-research/yercekimi-v4/d-rock-r2.html` |
| F | Basit · renk alanı + üçgenler (Mario Galaxy fikri) | `docs/ui-research/yercekimi-v4/f-basit.html` (varsayılan: Mavi/Kırmızı palet, üçgen gücü 0.35) |

İlk tur varyantları ve E (Galaxy ışıltı) kapsam dışı.

HTML'ler 1 birim = 15 px çiziyor; Unity'de 1 dünya birimi = 1 birim. Piksel değerleri /15 ile birime çevrilir.

## Mimari (en küçük ek)

Mevcut sisteme dokunuş:
- `FullRotationNode`: yalnızca `public float Progress => _currentProgress;` eklenir (okuma). Başka değişiklik yok.
- `GravityArrowsVisual` ve `GravityArrows.shader` değişmez (oda 102/103 onları kullanmaya devam eder).

Yeni (hepsi `New-Scripts/Gravity/Prototypes/`, namespace `New_Scripts.Gravity.Prototypes`):

1. **`GravityZoneShaderVisual`** (bölgeyle aynı objede; `GravityArrowsVisual` gibi quad kurar, UV = bölgenin sol-alt köşesinden dünya birimi). Her karede değil, değişince `MaterialPropertyBlock` ile şunları yazar:
   - `_Direction` (+1 aşağı, −1 yukarı), `_PrevDirection`, `_FlipTime` (çevrilme anındaki `Time.timeSinceLevelLoad`; shader `_Time.y` ile kıyaslar, ikisi aynı saat olmalı: hangisi uyuyorsa onu kullan ve belgele), `_ZoneSize` (birim), `_BoundaryEdges` (x=sol, y=sağ, z=alt, w=üst; 1 = bu kenarda sınır işareti çiz), `_WaveOrigin` (dalga merkezi, bölge UV'sinde birim; atanmışsa node konumu, yoksa sınır kenarının ortası), `_PlayerPos` (bölge UV'sinde; C'nin gölgesi ve oyuncu hizasında tepki veren sınırlar için, her karede).
   - Inspector: `Transform waveOrigin` (isteğe bağlı), `Vector4 boundaryEdges`, sorting layer/order (varsayılan `Background`, 10).
   - Ölüm sıfırlamasında (`DirectionChanged` ama `Flipped` yok) çevrilme animasyonu oynamaz, doğrudan yeni hâle geçer.
2. **`GravityNodeShaderVisual`** (node prefab'ının görsel çocuğunda; quad/sprite + materyal). `FullRotationNode.Progress`, atanmış `GravityZone` ve oyuncu konumunu okur; `_Progress` (0..1), `_Direction`, `_PrevDirection`, `_FlipTime`, `_PlayerAngle` (node'dan oyuncuya açı, radyan) yazar.
3. **Her tasarım için:** `Assets/Shader/GravityProto/GravityZone_X.shader` + `GravityNode_X.shader`, `Assets/Material/GravityProto/Mat_GravityZone_X.mat` + `Mat_GravityNode_X.mat`, prefab varyantları `Assets/Prefab/New/Gravity/Prototypes/GravityZone-X.prefab` (GravityZone.prefab varyantı: `GravityArrowsVisual` kaldırılır, `GravityZoneShaderVisual` eklenir) ve `Node-GravityFlip-X.prefab` (Node-GravityFlip varyantı: eski ilerleme halkası/gökkuşağı görseli gizlenir, `GravityNodeShaderVisual`'lı çocuk eklenir; kancalanma ve tur mantığı aynen kalır).
4. **Ek parça (yalnızca C):** oyuncunun temas gölgesi. `GravityContactShadow` bileşeni: oyuncu bölgedeyken yerçekimi yönünde `Physics2D.Raycast` (zemin layer'ı) ile ilk yüzeyi bulur, oraya 1×0.25 birimlik elips sprite koyar; uzaklığa göre saydamlık/boy (HTML'deki değerler). Yalnızca `GravityZone-C` prefab'ında.

Shader kuralları: unlit, şeffaf (`Blend SrcAlpha OneMinusSrcAlpha`), URP 2D'de çalışan mevcut shader'larla aynı kalıp (`GravityArrows.shader`'ı şablon al), doku yok, her şey prosedürel; renkler opak karışımlarla (HTML'deki hex'ler). Dalga gecikmesi = node'a uzaklık / hız. Kenar yumuşatma `fwidth`.

## Test odası

- Sahne: `Assets/Scenes/TestRooms.unity` (yalnızca test sahnesi). Yeni oda **`RoomNew-GravityVisuals`**, oda kimliği boş bir değer (102/103'ten sonra ilk boş), sahnede başka odalarla çakışmayan bir yerde. Kuruluş, kamera sınırları ve `RoomManager` kaydı `RoomNew-GravityTest`'ten kopyalanır.
- **5 bölme yan yana**, soldan sağa A, B, C, D, F. Her bölme 32 birim geniş, 18 birim yüksek: zemin (y 0–2) ve tavan (y 16–18) mevcut test odalarının zemin yöntemiyle (turuncu + pembe krema).
  - Bölmenin ilk 6 birimi normal yerçekimi (bölmeler arası geçiş ve "dışarısı").
  - x 6–30: tasarımın **bölgesi** (`GravityZone-X`), yön **Up**, `boundaryEdges` = sol ve sağ 1, alt/üst 0. Sol ve sağ kenar = oyuncunun girip çıktığı sınır (kısmi bölge durumu).
  - Bölgenin ortasında (x 18, y 9) `Node-GravityFlip-X`, `zone` = o bölmenin bölgesi, `waveOrigin` = node. Tur atınca bölge Down olur (oda kaplayan bölge + node durumu).
  - Karşılaştırma için bölgenin içinde, x 26 y 11'de normal (gökkuşağı) bir node ve zeminde 2 birimlik diken.
  - Bölme üstünde, tavan içinde okunur dünya yazısı: "A · Safra", "B · Tarak", "C · Gölge", "D · Plak", "F · Basit" (TextMeshPro, yalnızca etiket).
- `TestRooms` başlangıç odası bu oda yapılır (test sahnesi olduğu için kalıcı bırakılır; `NewScene`'e dokunulmaz). Bu doğrulanamazsa geri alınır ve kullanıcıya nasıl seçileceği yazılır.
- Diğer odaları ve prefab'ları değiştirme; kullanıcının çalışma ağacındaki ilgisiz değişikliklere (`RoomNew-21 Variant.prefab`, materyaller, ayarlar) dokunma.

## Fazlar

**Faz 1 (tek Sonnet ajanı):** `FullRotationNode.Progress`, iki ortak bileşen, 5 prefab varyantı + 5'er materyal (geçici olarak hepsi aynı basit yer tutucu shader: düz renk + yön), test odası ve bölmeler. Bitti ölçütü: derleme temiz, EditMode testleri geçer, Play Mode'da her bölmede girince yön dönüyor, node turu bölgeyi çeviriyor, yer tutucu görsel yönle değişiyor; mevcut `GravityRulesTests` PlayMode'da geçer.

**Faz 2 (5 Sonnet ajanı paralel, X başına bir ajan):** yalnızca kendi `GravityZone_X` / `GravityNode_X` shader'ını ve materyalini (gerekirse kendi prefab varyantını) yazar, şartname HTML'ini birebir taşır. **Sahneye dokunmaz.** C# yalnızca C ajanı ekler (`GravityContactShadow`). Derleme/Play Mode Editor'ü paylaşır: her ajan Play Mode'a girmeden önce Editor Play Mode'daysa bekler; kendi bölmesinin ekran görüntüsünü alıp HTML ile karşılaştırır.

**Faz 3 (Opus):** her bölmeyi Play Mode'da, oyun kamerasıyla (ortho ≥12, CRT açık, arka plan shader'ı ile) çeker; çevrilmeyi tetikler; HTML ile karşılaştırır; sapmaları ilgili ajana düzelttirir. Sonra derleme + EditMode + PlayMode tam paket. `docs/systems/gravity.md`'ye "görsel prototipleri ve test odası" notu.

## Bilinçli sınırlar

- Bunlar sunum prototipleri: performans, multiplayer hayaleti, oda geçişinde sıfırlama ayrıntıları ve ses kapsam dışı.
- Gamepad hissi ve okunurluk kararı kullanıcının ve arkadaşlarının (CLAUDE.md kural 4).
- Commit yalnızca kullanıcı isteyince; push yok.
