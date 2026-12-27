# Playtest kaydı

Yanımızda oynamayan tester'ın oturumunu dosyaya yazar; dosya elle istenir, editörde rapor ve hayaletle incelenir. Sunucu yok. Kararlar ve gerekçeler: [`../playtest-kaydi-plani.md`](../playtest-kaydi-plani.md).

*Son kod doğrulaması: 2026-12-27.*

## Kullanım

1. **Build:** `Rock The Game → Build → Windows (playtest)` → `Builds/Playtest/`. Ziplerken `RockTheGame_BurstDebugInformation_DoNotShip` ve kendi `PlaytestKayitlari` klasörünü dışarıda bırak.
2. **Tester** oynar, exe'nin yanındaki `PlaytestKayitlari` klasörünü yollar (`OKU-BENI.txt` anlatır).
3. **Gelen klasör** repo kökünde `playtest-verisi/<tester adı>/` altına konur (git dışında). Her tester ayrı klasör; alt klasörler fark etmez, aynı oturumun kopyası bir kez sayılır.
4. **Rapor:** `Rock The Game → Playtest → Rapor çıkar` → `playtest-verisi/rapor.md`.
5. **İzleme:** `Rock The Game → Playtest → Ölümleri izle`.

### Ölümleri izle penceresi

| Ne | Nasıl |
|---|---|
| Ölüm noktaları | Oturum ve oda seç; odadaki bütün ölümler Scene view'da çarpı. Oyun sahnesi (`OyunSirasi`) açık olmalı, pencere açma düğmesi gösterir |
| Son 10 saniyenin yolu | Listeden bir ölüm seç; çizgi ölüm noktasında biter |
| Hayalet | Play'e gir, **İzle**. Oyuncu o odanın başına konur (uzaktaki odanın içeriği kapalı olduğu için), hayalet Scene view'da oynar |
| Denetim | Oynat/Durdur, zaman kaydırıcı, ¼ · ½ · 1× hız, sonraki ölüm, kameranın izlemesi |

"Bu oda kayıttan sonra değişti" uyarısı, odanın prefab özetini build'dekiyle karşılaştırır.

## Nasıl çalışır

- **Kaydedici** (`PlaytestRecorder`) yalnız `PLAYTEST_LOG` tanımlı build'de kendini kurar. Tanım build sırasında verilir; `ProjectSettings` değişmez, editörde ve diğer build'lerde kayıt yoktur. Sahneye ve `Player.prefab`'a bağlı değildir.
- **Dosyalar:** oturum başına klasör, `events.jsonl` (oturum, sahne, oda, ölüm, kapanış) ve `moves.bin` (5 saniyelik `GhostRecording` blokları). Konumlar odanın yerelinde.
- **Sıklık:** oyuncu her karede okunur, saniyede 15 kare yazılır.
- **Saat (`t`):** ölçekli oyun saati, pause'da durur. Olaylar ve hareketler aynı saattedir. Ana menüde saat işler ama hareket yazılmaz; rapor süreyi harekete göre keser.
- **Ölüm nedeni:** `PlayerHealth.LastCause`. Tehlike olmayan yeni bir ölüm yolu `Kill()`'den önce `NoteCause` çağırmalı, yoksa "bilinmiyor" görünür.
- **Çökme:** en fazla son 5 saniyelik hareket kaybolur; yarım satır ve yarım blok okunurken atılır. Yazılamayan klasörde oyun kayıtsız sürer.

## Raporun tanımları

- **Oyuncu başına ölüm:** odadaki ölüm / odaya giren tester. Menüden Retry ayrı sütundadır.
- **Geçen:** odadan, o turda daha önce girmediği bir odaya çıkan.
- **Burada bırakan:** son oturumu bu odada biten.
- **Ölüm noktası:** birbirine 2 birimden yakın ölümler.
- **Az veri:** 3'ten az tester.
- Çok oyunculu bölümler ne raporda ne izlemede sayılır.

## Sabitler

| Sabit | Değer | Yer |
|---|---|---|
| Kayıt sıklığı | 15 Hz | `PlaytestRecorder.FrameRate` |
| İzlenen süre | 10 sn | `PlaytestReplay.Seconds` |
| Küme yarıçapı | 2 birim | `PlaytestAnalysis.ClusterRadius` |
| Yeterli oyuncu | 3 | `PlaytestAnalysis.EnoughPlayers` |

## Kod

- `New-Scripts/Playtest/`: `PlaytestRecorder`, `PlaytestLogWriter`, `PlaytestEvent`, `PlaytestMoves`, `PlaytestBuildInfo`, `PlaytestBuild` (editör).
- `New-Scripts/Editor/`: `PlaytestAnalysis`, `PlaytestReport`, `PlaytestReplay`, `PlaytestGhostPlayer`, `PlaytestDeathsWindow`.
- Testler: `Assets/Tests/EditMode/Playtest/`, `Assets/Tests/PlayMode/PlaytestRecorderTests.cs`.

## Bilinen kenar durumlar

- **Hareketli platform, saat ve benzeri nesnelerin yeri kaydedilmez:** izlerken başka yerde görünebilirler.
- **Basılan tuşlar kaydedilmez.**
- **Oda değişti uyarısı yalnız oda prefab'larına bakar.** Odanın kullandığı ortak parçalar (diken, platform prefab'ı) ve sahnede yapılan değişiklikler uyarı vermez.
- **Farklı build'lerin kayıtları raporda ayrılmaz,** yalnız uyarı çıkar.
- **Öldürenin adı nesne adıdır:** adı "Square" kalan nesne raporda da öyle görünür.
- **`events.jsonl` alan adları ve `moves.bin` düzeni dosya biçimidir;** değiştirmek eski kayıtları okunmaz yapar.
