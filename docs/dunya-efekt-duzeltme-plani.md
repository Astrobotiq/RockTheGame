# Dünya efektleri: düzeltme planı (2026-12-25 denetimi)

Dört grup kodda ve görüntüde stüdyo çizimleriyle karşılaştırıldı. Aynı anlar, aynı ölçek; her çiftte üst sıra stüdyo, alt sıra Unity: [karsilastirma-2026-12-25](ui-research/efektler/karsilastirma-2026-12-25/). Node karelerindeki koyu zemin, kareyi çıkaran betiğin zemin rengidir, fark değildir.

Kaynak: `tools/efekt-studyosu/js/dunya.js` (`D.<id>`), `js/nesne.js`; seçimler `tools/efekt-studyosu/secimler/2026-12-25-dunya.json`. Bu plan ile `dunya-efekt-plani.md` çelişirse bu plan geçerlidir.

## Doğru çıkanlar (dokunma)

Su halkası, spiral, tam tur, taç mührü, asit, yerçekimi üçgenleri, karo dikeninin boya şekli, kırılan bloğun hareketi. `sarma`nın yapılmaması da doğru: dört odada yolun uçları arazinin arkasında.

## Öncelik 1: hatalar

**F1. Süre çarpanları yanlış okunmuş.** JSON'daki `sure` alanı çarpan değil, stüdyo kartının gösterim süresidir (`EFFECTS[].life`). Onaylanan çarpan `ayar.life` ve hepsinde **1**. Çizimlerdeki `L` budur.

| Değer | Şimdi | Olacak | Bugünkü sonuç |
|---|---|---|---|
| `DoorVisualSettingsSO.chordLife` | 0,8 | 1 | teller erken söner |
| `DoorVisualSettingsSO.strikeLife` | 0,8 | 1 | çizgiler 0,45 yerine 0,36 sn'de biter |
| `StarStickerSettings` `trailLife` | 1,2 | 1 | iz uzun |
| `StarStickerSettings` `swellLife` | 0,9 | 1 | kabarma hızlı |
| `FairySettings` `FlakeLifeScale` | 1,6 | 1 | pullar 0,7 yerine 1,12 sn yaşar, kuyruk çok uzun |
| `RaceFlagSettings` `FlipLife` | 1,1 | 1 | kareler yavaş döner |
| `M_SwapScales` ve shader varsayılanı `_FlipTime` | 0,154 | 0,22 | pullar çok hızlı döner |

Hem koddaki varsayılanı hem asset'i değiştir. Doğru olanlar: asit `_PopTime` 0,9, `paintTime` 1, `shatterTime` 0,5, node süreleri. `FlipDelay` 0,6 kalır (bez 0,85 sn'de açılıyor).

**F2. Oda havası derlenmiş oyunda hiç çalışmaz.** `BackdropKick.Spawn`, `RuntimeInitializeOnLoadMethod(AfterSceneLoad)` ile yalnız oyunun açıldığı ilk sahnede çağrılır. İlk sahne `MainMenu`, orada `LevelBackdropStyle` yok; `NewScene` sonradan yüklenince kimse doğurmaz. Editor'de `NewScene`'den Play'e basınca fark edilmez.
- `SceneManager.sceneLoaded`'a abone ol (önce çıkar, sonra ekle), her yüklemede eksikse bir tane doğur; ilk sahnede iki tane doğmasın.
- Eski nesnenin `OnDestroy`'u `_BackdropKickOn`'u 0 yaparken yenisinin 1'ini ezmemeli.
- Kabul: PlayMode testi. Arka plansız boş sahneden, arka planlı sahneye geçince tam bir `BackdropKick` var ve `_BackdropKickOn` 1. Sahneye elle nesne ekleme.

**F3. Yıldızın kabaran kenarı iki kat kalın.** Stüdyoda `lineWidth` konturun iki yanına yayılır, dışarıda yarısı görünür. `_PaperWidth` ise tamamen dışarıdadır. `CollectFxMath.Swell` sonucu 0,5 ile çarpılmalı. Bugün yıldız çiçek gibi şişiyor. `Swell_MatchesStudioCurveScaledToStarRadius` beklentisi de yarıya iner; nedeni test yorumuna yazılır.

**F4. Bayrak döndükten sonra bozuk kalıyor** (`yakin-bayrak.png`, alt sıra). Kumaş kıvrımındaki iki gölge rengi (açık gri, koyu) yer değiştirmiyor; dik siyah ve beyaz kırıntılar kalıyor. Koyu gölge, dış konturla aynı ya da çok yakın renkte, o yüzden yalnız renge bakarak ayrılamaz.
- Önce dört rengi sprite'tan oku. Gölge rengi de karşılığına dönsün: açık gölge koyu gölgeye, koyu gölge açık gölgeye.
- Dış konturu konumla ayır: bir piksel üstü, altı ya da sağı saydam olan piksel konturdur, rengi değişmez.
- Kabul: 10 boş karenin hepsinde `_Flip` 10 iken bez, ilk hâlinin temiz renk tersi; kontur aynı.

## Öncelik 2: çizimden gözle görülen farklar

**F5. Takas pulları** (`yakin-takas.png`):
- Eski yerdeki pul gri-mavi saydamlaşıyor. Stüdyoda opak kalır, boyu küçülür: q ≥ 0,5 iken boy `|cos(qπ)|·(1−q)`, `alpha` 1.
- Ortadan kenara gecikme yok. Stüdyoda pul, taranan şeridin orta satırından her pul satırı uzaklıkta `0,12·_FlipTime` geç döner. Gecikmeyi `_State`'in boş `a` kanalına yaz, `Apply`'da o anda değişen hücrelerin orta satırından hesapla. `_until` en büyük gecikmeyi de kapsasın. Gecikme sırasında hücre eski yerinde dönmemiş, yeni yerinde henüz yok görünür; collider zamanı değişmez.
- Bir pul 2×2 hücredir ve her hücre kendi anını okuduğu için pul ortadan basamaklı bölünüyor. Zaman pul başına tek hücreden okunsun; o hücrenin çerçevesi farklıysa parça kendi hücresini kullanır. **Hangi hücrenin dolu göründüğü yine hücre hücre kalır**, collider ile görüntü ayrılmasın.

**F6. Kırılan blokta kontur iki kat kalın.** Stüdyo önce konturu, sonra rengi çizer; konturun yarısı rengin altında kalır. `BlockShatter.Draw`'da her çerçevenin iki `Outline`'ı renk dörtgenlerinden **önce** çizilmeli. Genişlik 0,055 kalır.

**F7. Diken yolunda boya bant oluyor** (`5-diken-yol-karo.png`, ikinci sıra). Yumuşak stilde boya dikenlerin arasını da dolduruyor; onaylanan şey ayrı ayrı boyanan uçlardı.
- `SpikePath.shader`: arka (uzun) katmanın o noktadaki dikenini bul (`spikesSide`'daki aynı merkez, boy, `taper`, `cornerLimit`). Derinliği o dikenin gerçek ucundan ölç, yalnız o dikenin üçgeni içini boya. Aralar ve ön kısa dikenler boyasız.
- Alt kenar üç dilli damla gibi bitsin, altında ince mürekkep çizgi olsun (stüdyo `D.diken`, `pal 1`).
- Boya kapalıyken (`_PaintPoint.z` 0) çıktı ve maliyet bugünküyle aynı kalsın. Kuvars stili bugünkü gibi kalabilir.

**F8. Tuzak yırtığı** (`yakin-tuzak.png`):
- Köşelerde kesik dörtgen uçları çıkıntı yapıyor. Stüdyoda birleşimler yuvarlak. `FxMesh`'e yuvarlak birleşimli kontur ekle (köşeye küçük yelpaze) ve yırtıkta kullan; kare çerçevelerin görünüşü değişmesin.
- İlk 0,27 sn'de yırtığın ortasında ince renkli çizgi var. Dikenler yükselene kadar yalnız `SpikePath`'in çizimi gizlensin. Öldürme anı 0,6 sn, collider ve `OnEnable`'da büyümüş uyanma aynen kalır; `Settle` ve kırılma yolunda çizim mutlaka açık olsun.

**F9. Karo dikeni boyası borunun üstüne çıkıyor.** Damla `Spike` sırası +2 = 3, borular 2. Damla dikenin önünde, borunun arkasında kalmalı: dikenle aynı sıra (1), kameraya biraz yakın z. Room 3'te boru yanında kareyle doğrula.

**F10. Folyo izi yıldıza göre kalın.** Oyundaki yıldızın yarıçapı 0,667, stüdyodaki 0,86. İz kalınlığını ve şerit aralığını `starRadius / 0,86` ile ölçekle (F3'teki kabarma da böyle).

**F11. Peri pulunun konturu yatayda iki kat.** Şimdi 0,093 birim, stüdyoda 0,045. `M_FairyFlake` `_InkWidth` 0,14 → 0,10 ve `PlaceFlake`'teki `fill` 0,36 → 0,40 (dolgu boyu değişmez).

## Kullanıcıya bırakılan

Oyundaki peri stüdyodakinden yaklaşık 1,5 kat büyük, pullar aynı boyda; yanında küçük kalıyorlar. `FlakeSize` 1 kalsın, kullanıcı oynayınca karar verir.

## Çalışma kuralları

- Sıra: F1, F2, F3, F4, sonra F5–F11. Yeni özellik, refactor ve başka ayar değişikliği yok.
- Prefab ve sahne kaydetme. Commit atma. `TASKS.md`'ye dokunma. Yeniden birleşme (re-assembly) kapsam dışı.
- Her maddeden sonra aynı anların stüdyo ve Unity karesini yan yana çıkar. Stüdyodaki anı `ayar` ile çiz, `sure` ile değil.
- Saf hesap değişince EditMode testi güncellenir; beklenen sayı stüdyo formülünden gelir, koddan kopyalanmaz.
- Bitince: derleme, bütün EditMode, `SwapBlockRulesTests`, `DashTrapFlowTests`, `PenaltyFlowTests` ve F2'nin testi. PlayMode için önce kullanıcıdan izin iste.
- `docs/systems/` içindeki ilgili satırları ve doğrulama tarihlerini, `dunya-efekt-plani.md`'deki yanlış süreleri düzelt.
