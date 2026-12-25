# Dünya efektleri: Efekt Stüdyosu seçimlerini Unity'ye bağlama

Seçimler: `superpowers/specs/2026-12-24-efekt-studyosu-design.md`; ayarlar `tools/efekt-studyosu/secimler/2026-12-25-dunya.json`. Çizimler `tools/efekt-studyosu/js/core.js`, `js/dunya.js`. Gruplar sırayla yapılır, her gruptan sonra kullanıcı oynar.

Ortak kurallar: yalnız görünüm (collider, öldürme, hareket, süre değişmez); hit-stop ve pause'da durur; dinlenen nesne ek iş yapmaz; kare başına bellek ayrılmaz.

## Grup 1: node'lar

| Efekt | Tetik | Çizim | Ayar |
|---|---|---|---|
| Su halkası (`tut` / `nbirak`): normal ve hareketli node | `IGrabReactive`: her tutunmada dışa; node'u tutan kol kalmayınca içe | `CircularRings`: halka sınırları `_WaveRadii` ile kayar; en dış halka sabit | `UI_CircularRings` shader'ı: `_WaveSize` 1, `_WaveHard` 0,3, `_WaveSpread` 1, `_WaveOutTime` 0,6, `_WaveInTime` 0,5 |
| Yürüyen şişkinlik (`sarmal`): spiral node | `SpiralNode` kendisi `IGrabReactive` olur | `SpiralNode.shader`: çizgi kalınlığı `_PulsePos` çevresinde artar, merkez nokta bir kez büyür | `_PulseSize` 0,75, `_PulseTime` 0,6 |
| Dikişten çıkan vuruş (`tam`): tam tur node'u | `FullRotationNode.TriggerRotationEffect` | `CircularRotationRing`: başlangıç açısından yelpaze gibi 5 çizgi | `_BurstSize` 1, `_BurstTime` 0,6 |

- **Bağlama:** prefab değişmez. `NodeHaloLink` (her normal halkada var) `Start`'ta, üstündeki collider'da başka bir tepki yoksa `NodeRingWave` ekler. Saat ve çiçek kendi tepkisini korur.
- **Halka birleşmesi:** dalga, iki halkanın dikişine yaklaşırken söner; dikişte iki yan da dinlenme halkasını çizer.
- **Dokunulmayan:** yerçekimi node'u (kendi görseli; `_Burst` onun materyalinde yok), ters dönen spiral (ayrı shader, yeni özellikleri okumaz), çiçek, saat.
- **Riskler:** halkalar arka planda ve büyük; dalga CRT'de az seçilebilir. Ölümde kol bırakıldığı için içe dalga da oynar.
- **Durum (2026-12-25):** bağlandı. Derleme temiz, EditMode 2113/2113; kareler stüdyo çizimiyle yan yana karşılaştırıldı. PlayMode ve gamepad yapılmadı. Tam tur node'u yalnız test odasında değil: `Node-EventTrigger` oda 17, 85 ve 86'da.

## Grup 2: toplanan ve dokunulanlar

| Efekt | Tetik | Çizim | Ayar |
|---|---|---|---|
| `pena` Akor vuruşu | Pena uçarken 0,03 / 0,15 / 0,27. sn | `DoorStringsVisual` içinde `InkWire` (mürekkep + renk çizgisi): uçuş yönüne dik üç titreyen tel; pena sallanır | `DoorVisualSettingsSO` (güç 1, süre 1) |
| `kapi` Vuruş çizgileri | `DoorJuicyVisual.OnImpact` (çarpma) | Kapının kapanan ucunun iki yanında üçer çizgi (kâğıt, sarı, kâğıt). Yatay ya da döndürülmüş kapıda yön kapının hareketinden | `DoorVisualSettingsSO` (güç 1, süre 1) |
| `geri` Folyo izi | Yıldız parçaları geri uçarken | `FoilTrail`: aynı eğrinin geçmişi boyunca üç renk şerit ve mürekkep altlık; varınca kısalır | `StarStickerSettingsSO` (güç 1, süre 1; malzeme `M_FX_iz`) |
| `birles` Kabaran kâğıt kenar | Bütün yıldız açılınca | `StickerShine.Swell`: `_PaperWidth` kabarıp yaylanır, quad o kadar büyür, küçük ezilme | `StarStickerSettingsSO` (güç 1, süre 1) |
| `peri` Kanat pulları | Peri kavanoz dışındayken 0,055 sn'de bir | `FairyFx` havuzu: mürekkep konturlu yassı pullar, sağa sola salınıp süzülür. `TrailRenderer` koddan kapatılır | `FairySettingsSO` (güç 1, süre 1) |
| `bayrak` Dönen kareler | Yarış bayrağı ilk kez alınınca (bez açıldıktan sonra) | `RockTheGame/FlagCloth` shader'ı: bezde 6×4 kare soldan sağa döner, arkada sarı görünür, renkler yer değiştirir ve öyle kalır | `RaceFlagSettingsSO` (süre 1) |

- Hiçbir prefab ya da sahne kaydedilmez. Asset değişikliği: `StarStickerSettings` (iz malzemesi), `RaceFlagSettings` (bez malzemesi), yeni `M_FlagCloth`.
- Dokunulmayan: toplama alanları, kapı/collider zamanlaması, pena uçuş süresi, yıldız uçuş eğrisi, peri kuralları. Kapı tellerinin titreşmesi aynen kalır.
- Riskler: ince çizgiler CRT'de (≈15 px/birim) kaybolabilir; perinin `TrailRenderer`'ı prefab'da durur (istenirse sonra silinir); bayrak yalnız yarış modunda görülür.

Durum (2026-12-25): bağlandı. Derleme temiz, EditMode 2118/2118, altı efektin kare görüntüsü alındı. PlayMode, Play Mode ve gamepad yapılmadı.

## Grup 3: platformlar ve tehlikeler

| Efekt | Tetik | Çizim | Ayar |
|---|---|---|---|
| `kir` Dökülen çerçeveler | `BreakableBlockUnit.BreakBlockAsync` | Sprite kareleri yerine dört eş merkezli çerçeve: önce gevşer, collider kapanınca ayrı ayrı dökülür (`BlockShatter`, kod mesh'i) | güç 0,75 |
| `takas` Pullu kumaş | Hücre çerçeve değiştirince | İki çerçevenin yerine birer quad ve `SwapScales` shader'ı; hücre durumu küçük bir dokudan okunur. Pullar dinlenirken de görünür | 0,22 sn çevirme |
| `diken` Boyanan uçlar | `DeathZone` oyuncuyu öldürünce | Diken yolu: `SpikePath.shader` uçları boyar. Karo dikeni: uçlara boya damlası mesh'i | yarıçap 1,7, süre 1 |
| `tuzak` Yırtılan kâğıt | `DashTrap` büyürken | Çizgi boyunca yırtık (`TrapTear`); dikenler büyümenin %45'inden sonra yükselir. Öldürme anı aynı (0,6 sn) | güç 1 |
| `asit` Şişip patlayan kabarcık | Kendiliğinden, 2,2 sn'de bir | `PixelArtAcid.shader`: 4,5 birimlik dilim başına bir kabarcık; quad yukarı doğru uzatılır | yarıçap 9 px, süre 0,9 |

- **`sarma` yapılmadı:** 12, 15, 16 ve 95. odalarda yolun uçları arazinin arkasında (12'de sağ uç oda dışında). Sönüp belirme görünmezdi.
- **Dokunulmayan:** collider'lar, kırılma ve yeniden oluşma (re-assembly), takas kuralları, öldürme alanları, tuzak süresi, asit dalgası ve temas tepkisi. Prefab ve sahne kaydedilmez.
- **Riskler:** pullar takas bloğunun dinlenme görünüşünü değiştirir; boya, sonraki diken ölümüne kadar %40 boyda kalır.

Durum (2026-12-25): bağlandı (`sarma` dışında). Derleme temiz, EditMode 2123/2123, beş efektin kare görüntüsü alındı. İlgili PlayMode testleri geçti (takas 15/15, tuzak 6/6, ceza 19/19). Play Mode'da gözle ve gamepad bakılmadı.

## Grup 4: oda ve checkpoint

| Efekt | Tetik | Çizildiği yer | Risk |
|---|---|---|---|
| `cekim` koşan üçgenler | Oyuncu bölgenin işaretli sınır kenarından hareket halinde girip çıkınca (`GravityZoneVisual` trigger'ı) | `GravityZone.shader` (yeni `_CrossPoint`, `_CrossTime`) | Çevrilme dalgasıyla çakışma: çevrilmeden sonraki 0,6 sn tetiklenmez, çevrilme gelirse dalga silinir |
| `hava` kıpırdayan şekiller | Oyuncu hareket ederek arka plan sütunlarından geçince (`BackdropKick`, sahneye eklenmeden çalışma anında doğar) | `BackgroundShapes.shader` büyük şekiller | Arka plan kendi kendine oynamaz; kamera kayması tetiklemez |
| `ckpt` taç mührü | Checkpoint ilk etkinleştiğinde (`CrownStamp`) | altındaki `Ground` zemini; zemin yoksa yok | Kapı geçişleri de checkpoint etkinleştiriyor |

Dokunulmaz: yerçekimi yönü, collider'lar, checkpoint ve respawn mantığı, sahne.

Durum (2026-12-25): `cekim` ve `hava` bağlandı. Derleme temiz, EditMode 2125/2125, kare görüntüsü alındı; Play Mode ve gamepad yapılmadı. `ckpt` onaylandı ve bağlandı (EditMode 2126/2126).
Grup 4 PlayMode (2026-12-25): `GravityRulesTests` 48/48, `PenaltyFlowTests` 19/19. Play Mode'da gözle ve gamepad bakılmadı.
Denetim düzeltmeleri (2026-12-25, `dunya-efekt-duzeltme-plani.md` F1–F11) uygulandı: derleme temiz, EditMode 2127/2127, yan yana kareler `ui-research/efektler/duzeltme-2026-12-25/`. PlayMode (F2 testi dahil) henüz çalıştırılmadı.
