# Doku sıkıştırma

Tarih: 2026-12-04. Task'lar: **TXC1**, **TXC2** (#code), **TXC3** (#test) — `TASKS.md`.

## Neden

NewScene açılışında sahnenin bağlı olduğu varlıklar ~50 MB, bunun 44 MB'ı doku (Play Mode ölçümü, `Profiler.GetRuntimeMemorySizeLong`, Editor'a özel ikonlar dahil). Toplam bütçenin çok altındayız; bu iş acil değil, ucuz kazanç. `RoomManager` uzak odaları kapatır ama varlıklarını boşaltmaz: tüm odaların dokuları açılışta birlikte yüklenir, yani sahne büyüdükçe bu kalemler de birikir.

Bütün aşağıdaki dokular şu an `Compression: None` (RGBA32/RGB24), Standalone override'ı yok.

## TXC1: Büyük, yumuşak dokuları sıkıştır

| Doku | Boyut | Şimdi | Ayar |
|---|---|---|---|
| `Assets/Sprites/Hazard/HazardCore_Circle.png` | 512×512 | Sprite, Trilinear, mips, ~2.7 MB | Compressed High Quality (BC7) |
| `Assets/Sprites/Hazard/HazardCore_Square.png` | 512×512 | aynı | aynı |
| `Assets/Sprites/Hazard/HazardCore_Circle_LampMask.png` | 512×512 | Default, RGB24, mips, ~2.4 MB | Maske tek kanal mı bak: tekse `Single Channel` + BC4; değilse BC7 |
| `Assets/Sprites/Hazard/HazardCore_Square_VentMask.png` | 512×512 | aynı | aynı |
| `Assets/Sprites/Pipe/plums.png` | 800×608 | Sprite, **Point**, mips yok, ~3.9 MB | BC7; Point filtre yüzünden kenarları gözle kontrol et, bozuluyorsa geri al ve not düş |
| `Assets/Sprites/Environment/IMG_20260713_160601.jpg-removebg-preview.png` | 577×433 | Sprite, Point, ~2 MB | Blok sıkıştırma 4'ün katı ister: önce sahnede gerçekten kullanılıyor mu bak; kullanılıyorsa 576×432'ye kırp/ölçekle (kullanıcıya sor) sonra BC7 |

Yapılışı: import ayarı `unity command eval` ile `TextureImporter` üzerinden (`textureCompression = CompressedHQ`, gerekirse `SetPlatformTextureSettings`), sonra `SaveAndReimport()`. Önce/sonra her dokunun `Profiler.GetRuntimeMemorySizeLong` değerini yaz.

**Dokunma:** Pixel art olan küçük dokular (`Pixel Adventure 1/...`, `Skeleton.png`, `FullGamepadInputs_Tileset.png`, `Terrain Sliced`) sıkıştırılmaz; toplamları ~3 MB ve blok sıkıştırma piksel renklerini bozar.

**Bitti:** 6 dokunun toplamı ~16 MB'tan ~4 MB civarına iner (rakamı raporla); compile ve konsol temiz (4'ün katı uyarısı yok); her doku için Game View'da önce/sonra ekran görüntüsü `docs/` dışına, kullanıcıya gösterilir.

## TXC2: Jost-800 font atlasını küçült

`Assets/UI/Fonts/Jost-800-Heavy SDF.asset`: statik atlas (`m_AtlasPopulationMode: 0`), **205 glif** için 2048×2048 Alpha8, okunabilir (RW) → ~8 MB, tek başına en büyük kalem. `Assets/Resources/UI/UiTheme.asset` üzerinden her zaman yüklü; `MainMenu.unity` de kullanıyor.

Yapılış: TMP Font Asset Creator ile aynı karakter setini 1024×1024 (padding 8 → gerekirse 6, SDF kalitesine bak) atlas ile yeniden üret, mevcut asset'in üstüne yaz (GUID değişmesin, referanslar kopmasın). Statik atlasın okunabilir olması gerekmez.

**Bitti:** atlas 1024×1024, Türkçe karakterler dahil 205 glifin hepsi yerinde (eksik glif uyarısı yok), ana menü ve UiTheme kullanan ekranlarda yazılar bulanıklaşmamış (önce/sonra ekran görüntüsü), bellekte ~8 MB → ≤2 MB.

## TXC3: Gözle kontrol (kullanıcı)

Hazard çekirdekleri (lamba/havalandırma maskeleri dahil), boru eriği ve Jost başlıkları oyunda ve ana menüde: renk bantlanması, kenar kirlenmesi, yazı kenarlarında bulanıklık var mı? Bozulan doku TXC1 notundaki gibi eski haline alınır. Seviye arka planı üstünde değerlendir (bkz. okunurluk kuralı).
