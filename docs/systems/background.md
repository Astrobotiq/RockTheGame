# Seviye arka planı

*Son kod doğrulaması: 2026-12-25 (oyuncu geçince kıpırdama: derleme, EditMode, kare görüntüsü; Play Mode denenmedi). Önceki: 2026-12-12 (açık/koyu bilgisi: kod ve EditMode testi). Görünüm: 2026-11-26, Edit Mode'da Game view çekimleri; Play Mode ve gamepad denemesi yapılmadı.*

## Tasarım niyeti
Yalnız süs. Oyun bilgisi taşımaz, kendi kendine hareket etmez, öne çıkmaz. Tasarım: [`../superpowers/specs/2026-11-26-level-backgrounds-design.md`](../superpowers/specs/2026-11-26-level-backgrounds-design.md).

## Nasıl çalışır
`NewScene` → `Main Camera/LevelBackground`: kameranın çocuğu 200×120 birimlik quad (`Background` sorting layer, order -32768). Her zoom'u örtecek kadar büyük olduğu için C# kodu yok. Desen dünya konumundan hesaplanır (`Assets/Shader/LevelBackground.cginc`).

**Stil değiştirmek:** `Tools > Arka Plan Seçici` (aktif sahne; sahneyi kaydetmez, Ctrl+Z geri alır) ya da elle `LevelBackground`'un MeshRenderer materyali (`Assets/Material/Background/`):

| Materyal | Shader | Görünüm |
|---|---|---|
| `M_BackgroundHatch` | `BackgroundHatch.shader` | mavi zemin, yeşil çapraz tarama |
| `M_BackgroundShapes` (şu an takılı) | `BackgroundShapes.shader` | kırık beyaz zemin, titrek şekiller, kare serpintileri, dama kümeleri |

## Oyuncu geçince kıpırdama
Yalnız "Şekiller" stilinde, yalnız büyük şekiller. `BackdropKick` (`Background/`, sahneye eklenmez, oynanışta kendisi doğar) oyuncunun hareket ederek geçtiği desen sütunlarına (0,5 birim, 512 sütun) zaman ve yükseklik yazar; `BackgroundShapes.shader` her şeklin sütununu okuyup 1,1 sn sönen bir sallanma uygular (en çok ~0,8 birim / 0,8 radyan, dikeyde uzaklaştıkça zayıflar). Oyuncu 2 birim/sn'den yavaşsa ya da ışınlanırsa yazılmaz; arka plan kendi kendine hareket etmez. Her sahne yüklemesinde arka planlı sahne için bir tane doğar (`SceneManager.sceneLoaded`), oyun `MainMenu`'den başlasa da çalışır.

## Açık/koyu bilgisi

`LevelBackdropStyle` (`Background/`, `LevelBackground` quad'ında durması gerekir) materyalin `_BaseColor` parlaklığından global `_BackdropDark` shader değerini yazar (0 açık, 1 koyu; eşik 0.5). Arka plan seçici materyali değiştirince yeniler. Bileşen yoksa, quad ya da renderer kapalıysa değer 0'dır (kameranın düz mavisi açık zemin). Bu değeri mercek kavanoz ve kelebek peri okur ([`../peri-kavanoz-mercek-plani.md`](../peri-kavanoz-mercek-plani.md)).

Bileşen `NewScene`'de ekli (quad şu an kapalı olduğu için değer 0). `TestRooms`'ta yok: orada koyu zemin denenecekse `Main Camera/LevelBackground`'a eklenmeli.

## Ayarlar

| Property | Anlamı | Tarama | Şekiller |
|---|---|---|---|
| `_BaseColor` | zemin | mavi | kırık beyaz |
| `_Strength` | desenin zemine karışma oranı | 0.25 | 0.35 |
| `_Scale` | desen boyu | 1 | 1 |
| `_Parallax` | 0 dünyaya sabit, 1 ekrana yapışık; şekillerde büyük şekil katmanı | 0.1 | 0.75 |
| `_ParallaxChecker` / `_ParallaxSmall` | dama kümeleri / küçük kareler katmanı | - | 0.55 / 0.35 |
| `_Seed` | dağılım tohumu | 0 | 0 |
| `_Spacing` / `_LineWidth` / `_Wobble` | çizgi aralığı, kalınlığı, düzensizliği | 0.35 / 0.45 / 0.35 | - |
| `_Density` / `_Wobble` | dolu hücre olasılığı, kenar titrekliği | - | 0.6 / 0.06 |

Şekil boyu, hücre boyu ve eşli (kesişen) şekil oranı `BackgroundShapes.shader` içindeki sabitlerdir. Bir şekil 3×3 komşu hücreden taşmamalı: boyu ya da hücreyi değiştirirken buna bak.

## Bilinen noktalar
- CRT filtresi arka planı da pikselleştirir ve tarama çizgisi ekler; shader kenarları yumuşak olsa da ekranda keskin pikselli görünür.
- Hareket halinde tarama stilinde titreşim/moiré olup olmadığı denenmedi.
- Beyaz zemin odalardaki beyaz blok ve daireleri zayıflatabilir.
- Siyah ve kırmızı dolu şekiller güç artırılırsa oyun nesnesi sanılabilir.
- Oda başına farklı stil/ton yok.
