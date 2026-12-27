# Tehlikeler

*GDD §2 (sütun 3), §5.3, §6.2 "Tehlikeler". Son kod doğrulaması: 2026-12-27 (yönlü diken: derleme, EditMode 2234/2234, PlayMode 585/586, kalan tek test koşu çakışması; gamepad denenmedi; sınırda diken görünüşü: collider önce/sonra aynı); 2026-12-25 (boyanan diken uçları ve asit kabarcığı: derleme, EditMode testleri, kare görüntüleri); 2026-12-17 (SZ8: odalar Duvar şekline taşındı; SZ7: oda denetimi `DikenCebi` kuralı; SZ6: Duvar editörü; SZ5: uç kapağı, köşe dikenleri, Duvar görünümü; SZ4: öldürme bandı PolygonCollider2D, uca kadar; 2026-12-09: batan saatin güvenli alanı; 2026-12-08: asite batan saat; 2026-12-05: diken yolu inspector kaydırıcıları, Kuvars kristal omurga; 2026-12-04: diken yolu Hedefe otur ve override temizliği; 2026-12-03: diken yolu; 2026-11-30: asit çekimi ve köprü; 2026-11-18: asit temas tepkisi).*

## Tasarım niyeti

Düşman yok; tehlike her zaman ortamdan gelir. Tek temas öldürür (tek yönlü dikenden uzaklaşmak dışında, aşağıda "Yönlü diken"), bu yüzden her tehlike **okunur** ve **öngörülebilir** olmalı (zor ama adil). GDD §6.3'e göre en sık kullanılan üçlü: launch pad + hareketli/dönen ölümcül tuzak + tek yönlü platform.

## Nasıl öldürür

Bütün tehlikeler aynı tek bileşene dayanır: **trigger** bir collider üzerinde `DeathZone`. Oyuncu trigger'a girince `IKillable.Kill()` çağrılır; tek istisna yönlü dikendir (aşağıda). Sonrası [`death-respawn.md`](death-respawn.md).

- Tehlikeler **katı değildir**: oyuncu üstlerinde duramaz, onlara tutunamaz, içlerine girer ve ölür (yönlü dikende uzaklaşarak çıkabilir).
- Diken, asit ve `MovingDeath`'in öldürücü collider'ı `Death` katmanında (8). Bu katmanın tek kod etkisi, kenardan çıkmanın tehlikeli bir yüzeye tırmanmayı reddetmesi ([`wall-movement.md`](wall-movement.md)). Öldüren katman değil, `DeathZone`. Yeni bir tehlikeyi `Death` katmanına koymayı unutmak öldürmeyi bozmaz, ama kenardan çıkma onu güvenli zemin sanabilir.

### Yönlü diken (27 Aralık 2026)

Oyuncu tek yönlü dikenden **uzaklaşıyorsa** yaşar. Kural yalnız ölüm eksiltir. Niyet ve gerekçe: [`../superpowers/specs/2026-12-27-yonlu-diken-design.md`](../superpowers/specs/2026-12-27-yonlu-diken-design.md). **Gamepad ile henüz denenmedi.**

**Kural.** Göreli adım = oyuncunun son fizik adımındaki yer değiştirmesi − dikenin temas noktasındaki yer değiştirmesi. Göreli adımın, dokunulan **her** yönde `SpikeAwaySpeed`'den hızlı uzaklaşması gerekir (`SpikeDirectionRule`). `Velocity` kullanılmaz.

| Durum | Sonuç |
|---|---|
| Dikenden uzaklaşmak | Yaşar |
| Dikene doğru gitmek, paralel gitmek, durmak | Ölür |
| Uzaklaşırken girip içeride geri dönmek | O adımda ölür |
| Hareketli diken arkadan yetişir | Ölür |
| Hareketli diken uzaklaşır, oyuncu durur | Yaşar |
| Diken ve oyuncu aynı platformda birlikte gider | Ölür (göreli hız 0) |
| İç köşe: dokunulan yüzlerden biri öldürüyor | Ölür |
| Diken karosu ile zemin karosuna birlikte dokunmak | Ölür |
| Yerçekimi ters | Aynı; yalnız dikenin yönüne bakılır |

**Hangi tehlikeler yönlü.**

| Yönlü | Her temasta öldürür |
|---|---|
| Dışa ya da içe `SpikePath`; Duvar şekli (daima dışa) | İki yana bakan `SpikePath` (dash tuzağı dahil) |
| `Spike` Tilemap'inin dört diken karosu | `alwaysKills` açık yol; listede olmayan karo (zemin karosu) |
| | Asit, `MovingDeath` ve öbür hareketli nesneler |

- **`SpikePath`:** yol iç köşelerde parçalara ayrılır. Dokunulan her parça, kutu merkezine en yakın noktasının yönünü verir. Dış köşe ve yayda bu yüzden tek yön vardır. İçe bakan yolda yön normalin tersidir.
- **Karo dikeni (`SpikeTileFacings`, `RoomNew.prefab`'daki `Spike` objesi):** karo → yön listesi (`Idle` yukarı, `down-Idle` aşağı, `left-Idle` sola, `right-Idle` sağa). Dokunulan **bütün** diken karoları oy verir. Karo şekilleri hücre hücre sınanır, çünkü `CompositeCollider2D` hangi karo olduğunu söylemez. **Yeni bir diken karosu listeye yazılmazsa hep öldürür.**
- **Zemin karoları bilerek ölümcül:** 5, 8-New, 12, 13, 18 ve 28. odaların `Spike` katmanında zemin karoları var. Listede değiller, her yönden öldürürler. Oda 13'ün açık tabanı (üstünde asit yok) dahil. Değiştirilmeyecek.

**Hareketin bilinmediği anlar.** Hit-stop, respawn, oda geçişi, ışınlanma (oyuncu ya da diken bir adımda 2 birimden fazla yer değiştirirse) ve yolun henüz poz saklamadığı ilk an.
- Banda **yeni giriş** öldürür.
- **Zaten içerideyken** karar ertelenir; hareket bilinen ilk adımda verilir.

**`DeathZone` akışı.** Aynı objede `IDirectionalHazard` yoksa, `IsDirectional` kapalıysa, `DirectionalSpikes` kapalıysa ya da giren oyuncu değilse eski yol çalışır.
- `OnTriggerEnter2D`: hareket biliniyor ve kural "yaşar" diyorsa bir şey yapmaz, yoksa öldürür.
- `OnTriggerStay2D`: yalnız yönlü tehlikede; yalnız kural "ölür" diyorsa öldürür.
- İki yol da aynı `Die` sırasını kullanır. Stay oyuncu dururken de gelmeli: `Player.prefab` gövdesi "Never Sleep" kalmalı.

**Adım bilgisi.** Oyuncu: `PlayerController.TryGetFixedStep`; başlangıç noktası `FixedUpdate`'in başında, durum mantığından önce okunur. Hareketli diken: `SpikePath` her fizik adımının sonunda (`WaitForFixedUpdate` coroutine'i) pozunu saklar; tetikleyici o pozla şimdiki pozun temas noktasındaki farkını alır. Dönen ebeveyn de böylece hesaba girer. Interpolation açık gövdede transform değil gövdenin fizik pozu kullanılır. Karo dikeni durağan sayılır (adım 0).

**Ayarlar.**

| Ayar | Yer | Değer | Anlamı |
|---|---|---|---|
| `DirectionalSpikes` | `PlayerStatsSO` | açık | Kapatınca bütün dikenler her temasta öldürür |
| `SpikeAwaySpeed` | `PlayerStatsSO` | 0,05 birim/sn | Yaşamak için aşılması gereken uzaklaşma hızı |
| `alwaysKills` | `SpikePath`, yol başına | kapalı | Inspector'da **"Her temasta öldür"**; tek yolu eski kurala döndürür |

Karo dikeninde yol başına ayar yoktur.

**Görünüm efektleri (2026-12-25):**

- **Boyanan uçlar:** oyuncuyu diken öldürünce ölüm noktasının 1,7 birim çevresindeki uçlar pembeye boyanır (`DeathZone` → `SpikePaint`). Diken yolunda `SpikePath.shader`, karo dikeninde uçların üstünde damla mesh'i. Aynı anda tek boya; bir sonraki diken ölümüne kadar %40 boyda kalır. Öldürme alanı değişmez. Ayar: `Resources/VFX/HazardFxSettings`. Yumuşak stilde yalnız arka (uzun) dikenler, üç dilli damla kenarı ve ince mürekkep çizgiyle boyanır; karo damlası dikenin önünde, borunun arkasındadır.
- **Asit kabarcığı:** `PixelArtAcid.shader` yüzeyde 2,2 sn'de bir, 4,5 birimlik dilim başına bir kabarcık şişirip patlatır (`_PopRadius`, `_PopPeriod`, `_PopTime`, `_PopSlot`). Yalnız süs; öldürme alanı, dalga ve temas tepkisi aynı.

## Türler

| Tür | Prefab | Kurulum | Hareket |
|---|---|---|---|
| **Diken** | `RoomNew.prefab` içindeki `Spike` Tilemap'i | Tilemap + trigger `CompositeCollider2D` + `DeathZone` + `SpikeTileFacings`, her odada bir tane | Sabit; odaya boyanır |
| **Diken yolu** | `Death/SpikePath.prefab` ya da `GameObject > RockTheGame > Diken Yolu` | `SpikePath` + `DeathZone` + üretilen `PolygonCollider2D` bantları | Kendisi hareket etmez; hareketli objenin child'ı olursa onunla gider |
| **Asit** | `Death/Acid.prefab` | `AcidHazard` + `DeathZone` | Sabit |
| **Akan asit** | `Death/FlowingAcid.prefab` (`FX_AcidFog` varyantı) | `AcidHazard` + `DeathZone` + sis efekti | Sabit; akış görsel |
| **Hareketli ölümcül nesne** | `Death/MovingDeath.prefab` | `PlatformController` + `TransformPingPongStrategy` + `DeathZone` | İki nokta arası sabit hızla gidip gelir |
| **Hızlanan ölümcül nesne** | `Death/AccelDeath Variant.prefab` | `MovingDeath` + `AcceleratingPingPongStrategy` | Hızlanarak gider, uçta bekler, yavaşlayarak döner |
| **Dönen ölümcül nesne** | `Death/RotatingDeath Variant.prefab` | `RotatingPlatform Variant` + `DeathZone`, `keepUpright: 0` | Merkez etrafında daire çizer ve yörünge boyunca döner (prefab varsayılanı `radius` 5, `period` 4) |
| **Sınırdan sınıra akan ölümcül nesneler** | `Death/WrappingDeathManager Variant.prefab` | `WrappingPlatformManager` + `PlatformController`'lar + `DeathZone` | Tek yönde akar, uçtan başa sarar |

Hareketli tehlikeler platformlarla aynı sürücü/strateji altyapısını kullanır. Hareket, zamanlama ve sıfırlama kuralları için bkz. [`platforms.md`](platforms.md). Kendi ekseni etrafında yerinde dönen bir "testere" tipi yok; "dönen" olan, bir yörüngede dolaşan nesne.

### Diken yolu (`SpikePath`, 3 Aralık 2026)

Node ve blokların etrafına yay, yuvarlatılmış kutu ya da çizgi boyunca, shader ile çizilen dikenler. Mesh ve öldürme alanı değerlerden otomatik üretilir; elle collider çizilmez. Tasarım: [`../superpowers/specs/2026-11-29-spike-path-design.md`](../superpowers/specs/2026-11-29-spike-path-design.md). Çekimler `docs/ui-research/spike-arc/shots/`.

**Kurulum.** Hedefi (ör. bir node) seçip `GameObject > RockTheGame > Diken Yolu`: katman `Death`, sorting `Platform`/1, `M_SpikePath`, `SpikePathSettings`, `DeathZone` hazır gelir; hedefte collider ya da renderer varsa yay ona oturtulur. Transform ölçeği 1 olmalı; boy yarıçapla ayarlanır.

| Şekil | Boy | Görünür aralık |
|---|---|---|
| Yay/oval | `radii` | derece (0° sağ, 90° yukarı, saat yönünün tersi); boş = kapalı halka |
| Yuvarlak kutu | `halfSize`, `cornerRadius` | derece; boş = kapalı çerçeve |
| Çizgi | `lineLength` | soldan birim; ters girilen aralık çevrilir, taşan kırpılır |

**Yön:** iki yana, dışa, içe. **Stil:** Yumuşak ya da Kuvars kümesi (inspector'ın üstündeki iki düğme). Renkler `M_SpikePath` materyalinde. Kuvars'ta ışık her yerde **ekranın sol üstünden** gelir (shader mesh'in UV2 teğetini dünya uzayına çevirir).

**Varsayılanlar:** diken boyu 1.0, aralık 0.6, gövde 0.16, uç incelmesi 1.2, kontur 0.14 (oyun kamerasında ≈2 CRT pikseli).

**Kristal omurga (Kuvars, 5 Aralık 2026).** Gövde 0.28'den kalınsa düz koyu şerit yerine yol boyunca dizili, sırayla parlayan üç tonlu kristaller çizilir; kristal boyu gövdeyle büyür, tek yönlü dikende yarım şeridin ortasına oturur. Yalnız görsel: mesh ve öldürme bandı aynı. Yumuşak stil değişmedi. Seçenekler: `docs/ui-research/spike-core/preview.html`.

**Cömert öldürme bandı.** Yalnız gövde ve dikenlerin dibi öldürür; uçlar ve aralardaki boşluklar öldürmez. Bandın yarı kalınlığı `gövde/2 + diken boyu × killFraction`: Yumuşak 0.55, Kuvars 0.25. Band alt yol başına bir `PolygonCollider2D` trigger (`SpikeKillBand`): **her açık uca kadar gider, uç kısaltması yok** (`endInset` kaldırıldı). Uca yaklaşırken dikenin görsel incelmesiyle (`EffectiveTaperLength`, shader ile aynı smoothstep) dış kenar daralır, en az 0.12; yüzeyi/gövdeyi hep kaplar. Duvar şeklinde `Wall` ucunda ve kapalı yolda incelme yok. Kapalı yol dış + iç halka (delik) olur. Eski sürümün `EdgeCollider2D`si `Rebuild`de silinir. Değerler `New-Scripts/Death/SO/SpikePathSettings.asset`. Ayar atanmamışsa collider üretilmez (Play Mode'da uyarı).

**Dar görünüş (Oda 45–95, 25 Aralık 2026).** Bu odalardaki Kuvars dikenler görselce öldürme bandına yaklaştırıldı: diken boyu 0.35, aralık 0.5, `SpikePathSettingsTight.asset` (Kuvars killFraction 0.714) ve `M_SpikePathTight.mat` (kontur 0.07). Band değişmedi (0.35 × 0.714 = eski 1 × 0.25); en uzun uç banttan yaklaşık 0.25 birim taşar. Boyu değiştirirken killFraction = 0.25 / boy.

**Sınırda görünüş (Oda 68, 69, 70, 72, 97; 27 Aralık 2026).** Görüntü ile collider bir: diken boyu 0.2, aralık 0.3, `SpikePathSettingsFit.asset` (Kuvars killFraction 1.25) ve `M_SpikePathFit.mat` (kontur 0.05). Band yine aynı (0.2 × 1.25 = 0.25, yüzeyden 0.41); ölçülen en uzun uç 0.44, dar görünüşte 0.67. killFraction 1'i bilerek aşıyor: inspector kaydırıcısı 1'de biter, oynatılırsa band daralır. Oda verisinde `"diken": "sinir"`.

**Denetim (SZ7, 17 Aralık 2026).** Oda denetimi (`Rock The Game/Oda bağlantılarını denetle`) her etkin diken yolunun bandına 0.6 içinde, oyuncunun dikene değmeden basabildiği ya da tutunabildiği 2 karodan kısa alanları `DikenCebi` uyarısı olarak verir (oda, yol, konum, tür, uzunluk). Kural ve önizleme taraması: [`../spikepath-zemin-uyumu-plani.md`](../spikepath-zemin-uyumu-plani.md) §6.5 ve §9, [`level-tools.md`](level-tools.md).

**Uç ve köşe görünümü (SZ5, 17 Aralık 2026).** Bütün şekillerde: açık uçta gövde incelmez, **son dikenin dibinde yuvarlak kapakla biter** (eski `body += (1 - taper) * core` kanca gibi kıvrılan kuyruk çiziyordu; kalktı), incelme yalnız diken boyunu etkiler. Mesh açık uçlarda 0.2 uzar ki kapağın konturu kesilmesin. Uç bilgisi `SubPath.StartOpen/EndOpen` (kapalı halka ve `Wall` ucu = kapalı) tek yerden hem shader'a (UV1: L, kapalı, başlangıç açık, bitiş açık) hem `SpikeKillBand`e gider. **Duvar şeklinde (K1 · U3 · G1):** incelme 0.8 birim (`SpikePath.SurfaceTaperLength`, `taperLength` orada yok sayılır, bant `EffectiveTaperLength` ile izler); shader `_Dir = 3` (Duvar): diken yalnız dışa, gövde yüzeyden tam kalınlıkla dışarıda, kontur karonun içine girmez (mesh yüzeyde biter). **İç köşe:** iki yüzün alanı köşegende ayrılır; mesh UV3'ü komşu iç köşelerin duvar düzlemlerini taşır (`SpikePathMeshBuilder.CornerPlanes`) ve shader diken boyunu merkezin o düzleme uzaklığıyla sınırlar, böylece dikenler köşeye kadar sürer, köşegende V çizerek kısalır ve birbirini kesmez (eskiden köşegen dikenleri ortadan kesip yüz başına ~1.4 birim boşluk ve ink lekesi bırakıyordu). Öldürme bandı bu köşe kısalmasını izlemez: köşe cebinde (diğer duvara ≤ 0.4) görünen uçtan en çok ~0.17 taşar; 1×1 oyuncu oraya giremez. **Wall ucu:** yol bir iç köşede bitiyorsa (karşı yüz dikensiz duvar) köşegen yoktur; şerit duvar düzleminde yüze dik kesilir (`SpikeSurfaceCenterline.CutAtWall`), dikenler incelmeden duvara kadar tam boy sürer, kontur duvara girmez, bant aynı kesimle tam kalınlıkta biter. Köşegen yalnız iki yüz de dikenliyse (yol içi iç köşe). **Dış köşe yelpazesi:** S yayda referans yarıçapla ilerlediği için gerçek uzunluk yarıçapla büyür; `PathSample.FanRef` ve UV3.x (yanal ölçek λ = (gövde/2 + ofset) / FanRef) ile shader mesafeleri gerçek uzaya çevirir: diken köşe etrafında dönen katı bir üçgen (eşit açı aralığı, aynı gerçek genişlik), kontur her yarıçapta aynı kalınlıkta. Düz yüz ile yelpaze geçişinde aynı konuma iki satır konur (λ karışmasın). Çekimler `docs/ui-research/spike-surface/shots/sz5-*.png`; çekim betiği `Sz5Shots.cs.txt`.

**Duvar şekli (SZ6, 17 Aralık 2026).** Odanın `Ground` Tilemap'inin dış hattını izleyen diken yolu (`SpikePathShape.Surface`); oda kurarken duvara sarılmış kutu/çizgi diken yerine bu kullanılır, node çevresindeki yaylar kalır. **Odalar (SZ8, 17 Aralık 2026):** 24 (25 onun varyantı, miras alır), 2, 4, 4-New, 7, 8-New, 23, 30, 31, 32'deki duvara sarılı kutu/çizgi yolları Duvar'a taşındı (diken stili, boyu, aralığı aynı; ucu SZ7'nin uyardığı ya da 2 birimden kısa çıplak yüz bırakan yollar köşeye ya da cep kapanana dek uzatıldı). Değişmeyenler: Circle/node halkası yayları (oda 7, 23), havada asılı iki taraflı çizgiler (oda 23), iki platform arasındaki dikensiz kalın çekirdek (oda 2 `SpikePath (2)`). Ayrıntı ve SZ7 önce/sonra: [`../spikepath-zemin-uyumu-plani.md`](../spikepath-zemin-uyumu-plani.md) §10.
- **Ekleme:** odayı ya da içindeki bir objeyi seç, `GameObject > RockTheGame > Diken Yolu (Duvar)`. Seçili objenin (yoksa Scene view merkezinin) en yakın yüzüne 3 birimlik yol, `SpikePath.prefab`'dan, odanın `DynamicContent`'i altına konur (Undo'lu). Ground'u önce seçili objenin odasından arar (Prefab Mode'da prefab sahnesindeki oda), yoksa sahnedeki tek oda / referans noktasını kapsayan oda / tek `Ground`; bulamazsa uyarı penceresi ve Console uyarısı çıkar, bir şey eklenmez. `SpikePath.surfaceTilemap` karoyu tutar; karo değişince yol, bileşen yeniden kurulurken (Rebuild) güncel dış hattı kullanır.
- **Tutamaçlar:** yol seçiliyken iki tutamaç, **turkuaz = başlangıç**, **turuncu = bitiş**. Sürüklerken dış hat üstünde kayar, 0.5 birime yapışır, köşeye 0.35 birimden yakınken tam köşeye çekilir (`SpikeSurfaceMath.TrySnap`, `cornerPull`). Açık yolda her uç, diğer ucun döngüsünde kalır (farklı adaya geçemez). Yanlarında uç türü yazar: **dış köşe** (ötesinde yüz yok, dikenler yelpaze açar, incelme/bant yukarıdaki gibi), **duvar** (iç köşede biter, karşı yüz dikensiz duvar; incelme yok, dikenler duvara kadar tam boy), **yüz** (yüzün ortasında biter, U3 incelmesi). Kapalı döngüde tek tutamaç (başlangıç) vardır.
- **Inspector (Şekil = Duvar):** `Karo haritası`, **Diğer yandan dolaş** (`surfaceForward` çevirir: aynı iki nokta arasında dış hattın öbür yönünden gider), **Kapalı döngü** (`surfaceClosed`: başlangıçtan çıkıp bütün dış hattı dolaşır, bitiş yok sayılır), **Duvara yeniden otur** (karo değiştiyse dış hattı Tilemap'ten yeniden çıkarır, iki ucu güncel hatta yapıştırır; karo haritası boşsa Ground'u bulup atar; uçlardan biri dış hattan 0.75 birimden uzakta kalmışsa ya da iki uç artık farklı adadaysa **hiçbir şey değiştirmeden** nedeni yazar). `direction` ve `taperLength` Duvar'da gösterilmez (diken daima dışa, incelme sabit 0.8); `Görünür parçalar` ve `Hedefe otur` yoktur. Yay/kutu/çizgi inspector'ı değişmedi.
- **Çıplak yüz uyarısı (gizmo):** yolun bittiği yerden sonra aynı yüzde bir sonraki köşeye kadar **0 < mesafe < 1 birim** çıplak yüz kalıyorsa (oyuncunun durabileceği küçük cep) o aralık **sarı** çizilir, yanında "! N birim çıplak yüz" yazar; inspector de uyarır. Uç tam köşedeyse (mesafe 0) ya da en az 1 birim kalıyorsa uyarı yoktur. Hesap saf: `SpikeSurfaceMath.DistanceToNextCorner` + `IsPocket`. Öldürme bandı (kırmızı) bugünkü gibi `PolygonCollider2D`'den okunur, uca kadar.
- **Yumuşak / Kuvars:** stil bu şekilde de seçilir; yalnız bant kalınlığını (killFraction: Yumuşak 0.55, Kuvars 0.25) ve görünümü değiştirir, yol ve uç kuralları aynıdır. Kuvars'ta gövde ve bant daha dar olduğundan uçta çıplak yüz cebi aynı eşikle (1 birim) uyarılır.
- **Prefab Mode:** oda prefab'ı açıkken menü ve tutamaçlar aynı çalışır; Ground prefab sahnesinden bulunur. Kayıt sende: araç sahne/prefab kaydetmez.
- **Kod:** `Editor/SpikeSurfaceEditing.cs` (Ground bulma, oluşturma, yeniden otur, tutamaç/gizmo görünümü), `SpikePathEditor.cs` (menü, tutamaç, inspector). Testler `SpikeSurfaceEditingTests`.

**Küçük yarıçap.** Merkeze bakan taraftaki dikenler, şerit yarıçapın 0.9'unu geçmeyecek kadar kısalır ve öldürme bandı o tarafta onunla daralır. İnspector uyarır: bu yarıçapta iki yana/içe diken iç tarafı doldurur; "Dışa" yönü ya da daha büyük yarıçap kullan. Varsayılan ölçülerle bir node'a oturtulan yay (r=1.43) bu uyarıyı verir.

**Inspector.** Stil, şekil ve yön düğme sırasıdır; ölçülerin hepsi kaydırıcıdır (yanındaki kutuya kaydırıcı aralığının dışında değer de yazılabilir). Kutu tam genişlik/yükseklik olarak, yay "Daire / Oval" seçimiyle gösterilir (Daire modunda sahne tutamacı iki yarıçapı birlikte değiştirir). Görünür parçalar yay/kutuda başlangıç açısı + yay uzunluğu ve hazır yarım düğmeleriyle, çizgide iki uçlu kaydırıcıyla ayarlanır. Uyarıların düzeltme düğmesi vardır (ayar ata, ölçeği 1 yap, Dışa yap).

**Editör.** Sahnede boy tutamaçları ve her görünür aralığın iki ucu sürüklenir. Obje seçiliyken öldürme alanı objedeki gerçek `PolygonCollider2D` bantlarından okunup kırmızı çizilir ( Edit ve Play Mode, **Gizmos** düğmesi açık olmalı). "Hedefe otur" tek seferliktir: önce hedefin sınır kutusundan boy tahmin edilir, sonra boy oranı korunarak şekil ölçeklenir ve öldürme alanı ile hedefin gerçek collider'ları arasındaki en kısa mesafe `fitGap` olana dek ikiye bölmeyle aranır (`SpikePathMath.SolveIncreasing`). Bu yüzden köşeli, dönük ve başka bir diken yolu (renderer'ı verilir, collider'ları kullanılır) hedefte de tutar; hedefte collider yoksa sınır kutusu tahmini kalır. Dikdörtgen hedefte en yakın nokta köşe olduğu için kenarlarda boşluk `fitGap`'ten büyük kalır. Çizgide kapalıdır. `DeathZone` son collider'ın silinmesine izin vermediği için, hiç geçerli aralık kalmazsa o collider kapatılır. Inspector ve tutamaçlar elle henüz denenmedi. Prefab instance'ında `SetPoints` noktaları override olarak yazar; her `Rebuild` sonrası editörde (Play Mode dışında, bir sonraki editör adımında) override'lar kaydedilip `PrefabUtility.RemoveUnusedOverrides` en dış instance köküne uygulanır, böylece nokta sayısı düşünce dizi dışında kalan `m_Points` kayıtları dosyada birikmez (ayrıntı: [`../spikepath-override-temizligi.md`](../spikepath-override-temizligi.md)).

**Hareketli ebeveyn.** Hareketli node'un child'ı olduğunda kendi `Rigidbody2D`'si gerekmez: collider ebeveynin kinematic gövdesine bağlanır, onunla taşınır ve öldürür (Play Mode, 3 Aralık 2026).

**Test odası:** `RoomNew-MovingNodeTest`: `Node-Static` etrafında Yumuşak yay, `Node-Moving-Carry` node'unda Kuvars halka, zeminde Kuvars çizgi, boşlukta iki boşluklu Yumuşak kutu (odada ayrı bir blok yok). Tavana yakın `HedefeOtur-Ornekleri` grubu "Hedefe otur"u yan yana gösterir: aynı node'da boşluk 0 / 0.5 / 1.5, Dışa ile İki yana, Kuvars, dikdörtgen blokta kutu ve geniş blokta oval yay. Oval, hedefin yalnız genişlik ve yüksekliğine oturur; dikdörtgen hedefin köşelerinde boşluk neredeyse sıfıra iner. `HedefeOtur-Zorlu` grubu sınırları gösterir: iç içe üç halkalı "kale" (her halka bir öncekinin renderer'ına oturtuldu), 45° dönük blok ve ince uzun sütun. Her örneğin altında istenen ve ölçülen boşluk yazar. İlk ölçümde (2026-12-04) sınır kutusu tahmini köşeli hedefte 0.30, ovalde –0.08, diken yolu hedefte 3.15/2.71, dönük blokta 1.00 vermişti; düzeltmeden sonra hepsi istenen değerde (fizik mesafesiyle ±0.001, bağımsız geometrik ölçümle ±0.02). Okunurluk ve his gamepad ile henüz denenmedi.

**Kod:** `Death/SpikePath/` (`SpikePath`, `SpikePathMath`, `SpikePathMeshBuilder`, `SpikePathTypes`, `SpikePathSettingsSO`, `SpikeKillBand`, `SpikeSurfaceMath`, `SpikeSurfaceCenterline`), `Editor/SpikePathEditor.cs`, `Editor/SpikeSurfaceEditing.cs`, `Assets/Shader/SpikePath.shader`, `Assets/Material/Hazard/M_SpikePath.mat`; testler `SpikePathMathTests`, `SpikePathComponentTests`, `SpikePathMeshBuilderTests`, `SpikeKillBandTests`, `SpikeSurface*Tests`.

### `AcidHazard`

Yalnızca görsel ve kurulum yardımcısı:
- Collider'ı otomatik trigger yapar (`autoConfigureCollider`).
- Asit materyalini atar ve objenin dünya boyutuna göre shader'a `_PixelScale` gönderir. Böylece asit hangi boyuta çekilirse çekilsin pikselleri kare ve `referencePPU` (16) ölçeğinde kalır.
- `[ExecuteAlways]`: editörde ölçek değişince kendini günceller.
- Shader'a son yazdığı ızgara boyutunu `PixelScale` olarak verir (`AcidReaction` okur).

### Temas tepkisi (`AcidReaction`, 18 Kasım 2026)

Oyuncu sabit asite değdiğinde asit temas noktasında tepki verir. Plan ve araştırma: [`../asit-tepki-plani.md`](../asit-tepki-plani.md). Şu an yalnızca `Acid.prefab`'da; akan asit ve hareketli tehlike kabuğu planın B aşamasında.

**Olay sırası.** `DeathZone` iki C# olayı yayınlar:
- `Killing`: `Kill()`'den **önce**. Oyuncunun hızı ve konumu burada okunur, çünkü `OnDeath` içinde `RespawnManager` `Velocity`'yi sıfırlar.
- `Killed`: `Kill()`'den **sonra**. Asit titreşimi burada verilir; `HapticManager.Vibrate` çalanı kestiği için genel `Death` titreşimini bilerek ezer.

`Kill()` `try/finally` içinde: dinleyici hata atsa da oyuncu ölür. EventChannelSO yerine C# olayı, çünkü sinyal aynı objedeki bileşenler arasında, örnek başına ve `Kill()`'den önce senkron çalışmalı. SO kanal her ölümü her asite yayınlar ve göndereni filtrelemek gerekirdi.

**Ölümden sonra da süren iz (19 Kasım 2026).** İris ≈0.33 sn'de kapandığı ve ölüm anında genel ölüm parçacığı (`FX_PlayerDeath`) temas noktasının üstüne bindiği için ölüm anındaki tepki neredeyse görünmüyor. Bu yüzden asıl okunur iz ölümden **sonra**: temas noktasından iki yana yayılan dalgalar ve kaynayan kabarcıklar 4 sn sürer. Ölüm sıfırlaması (`ResetToDefault`, iris kapalıyken) yalnızca damlaları temizler, darbe yuvasını bilerek bırakır; iris açıldığında (≈1.3 sn) yüzey hâlâ dalgalı olur. Aynı asitte yeni bir ölüm yuvayı yeniden başlatır. Dalga kendi `_RippleDecay`'i ve süre sonuna doğru doğrusal bir sönümle tam 0'a iner.

**Temas noktası.** Trigger fizik adımından sonra gelir; oyuncu merkezi çoğu zaman zaten asidin içindedir ve `ClosestPoint` içerideki noktayı aynen döndürür. Bu yüzden konum bir adım (`Velocity × fixedDeltaTime`) geri sarılır, en yakın sınır noktası alınır, yüzey satırına (`_AcidLevel`) kilitlenir.

**Shader.** Tek darbe yuvası `_AcidImpact` = (x px, y px, yaş, güç), `MaterialPropertyBlock` ile; `AcidHazard`'ın `_PixelScale`'i korunur (önce Get). Ortak kod `Assets/Shader/AcidImpact.cginc`: temas sütununda çöken ve toparlanan çukur, temas çevresinde parlama, iki yana yayılan sönümlü dalga treni (`AcidRipple`) ve temas çevresinde kaynama (`AcidBoil`, kabarcık eşiğini düşürür). Darbe kendi 12 FPS'ine kesilir, ortam dalgası materyaldeki 8 FPS'te kalır. Ayarlar `Mat_PixelArtAcid` üzerinde; şu anki değerler test için **abartılı** (19 Kasım 2026, gamepad testinde ayarlanacak): `_ImpactDuration` 4, `_CraterDepth` 10 px, `_FlashRadius` 20 px, `_FlashTime` 0.5, `_RippleAmp` 9 px, `_RippleSpeed` 60 px/sn, `_RippleWavelength` 22 px, `_RippleDecay` 0.3, `_BoilRadius` 60 px.
- **Yaşı CPU sayar** (`Update`'te `Time.deltaTime`). Shader `_Time` kullanmaz: URP'de `_Time` sahne yüklemede sıfırlanmaz, `timeSinceLevelLoad` ile karşılaştırılsaydı ana menüden gelince tepki hiç görünmezdi.
- Yuva canlı değilse shader fonksiyonları tam 0 döndürür: darbe yokken görüntü eskisiyle aynı (donmuş zamanla ölçüldü, eşik üstünde 0 piksel fark).
- Bir asitte tek darbe yuvası var; süre (4 sn) respawn'dan uzun olduğu için aynı asitte yeni bir ölüm eski izi yeniden başlatır.

**Damlalar.** `FX_AcidImpact` (`Assets/Prefab/New/VFX/`), ilk temasta asidin child'ı olarak bir kez oluşturulur; `EmitParams` ile 2 px ve 3 px kare damlalar, oyuncunun hızına göre eğilir. Materyal `M_FX_AcidPixel` (Sprite-Unlit; 2D Renderer Particles/* shader'larını desteklemez). En küçük damla 2 px, çünkü CRT ekranı 480×360'a indiriyor ve 1 px titrer. Oda uyanınca ve ölüm sıfırlamasında (`IResettable`) temizlenir.

**Ayarlar.** `New-Scripts/Death/SO/AcidReactionSettings.asset`: güç (hız 4 → 40, taban 0.35), damla sayısı/hızı/boyu, koni 55°, oyuncu hızından pay, damla hız tavanı 9 (iris dairesinden kaçmasın), `acidDeathRumble` (0.35 sn), `splashCue`/`sizzleCue`. Sesler 2D çalar; cue boşsa ya da klibi yoksa sessiz geçer. Ses dosyaları henüz yok.

**İris penceresi.** İris yarıçapı `maxRadius`'tan −1'e lerp ettiği için görünen daire ≈0.33 sn'de kapanır. Tepkinin bütün değerleri ilk 0.25 sn'de okunacak şekilde seçildi.

**Doğrulama.** `AcidReaction.DebugImpact(localPoint, age, velocity)` yalnızca Play Mode'da çalışır: `Time.timeScale = 0` iken yaş ilerlemez, kare deterministik olur. Kareler `docs/ui-research/acid-reaction/`.

**Kapsam dışı.** Çok oyunculu rakip (`GhostView`) collider'sız; ölümünde tepki yok.

### Çekim ve köprü (yalnızca görsel, 30 Kasım 2026)

Hareketli bir tehlike asit havuzunun yakınından geçerken asit ona doğru uzanır. Öldüren yalnızca mevcut `DeathZone`'lar; köprü ve kabarma collider eklemez. Akan asitte (`hasSurface` kapalı) yoktur.

- **İşaretçi:** `AcidAttractor`, hareketli tehlike kabuğunda (`MovingDeath`, `RotatingDeath Variant`, `WrappingDeathManager Variant`; `AccelDeath` miras alır). Yeni bir hareketli tehlike prefab'ı yapılırsa eklenmeli.
- **Ölçüm:** `AcidReaction` her karede yakındaki işaretçilerin yüzeye en yakın noktasını bulur. Güç `AcidImpactMath.AttractStrength`: `attractDistance` (2.5) birimde 0, `contactDistance` (0.3) ve altında 1.
- **Havuz kabarması:** yalnızca en yakın tehlike. `_AcidAttract` = (x px, güç, yükseklik px, genişlik px); quad'ın tepe payıyla kırpılır (yüksekliği 4 birim olan havuzda ≈3 px, oda 22'deki 2 birimlik havuzda neredeyse 0).
- **Kabuk sarkması:** menzildeki her tehlike. `HazardAcid` `_HazardAttract` (nesne uzayında yön, güç); `_DripAmount` 0.12 birim, quad payıyla sınırlı. `directionalLobe` negatif genlikle açıya bağlı çukur (asit planı B7) için de kullanılabilir.
- **Köprü:** `AcidBridge` (prefab `Death/AcidBridge`, havuzun child'ı, ilk ihtiyaçta). `Sprites/Custom/AcidBridge`: havuzun piksel ızgarasında, havuzun renklerinde, konturlu değil; havuzun ve kabuğun arkasında çizilir.
- **Açılma ve kopma:** `AcidBridgeState` (EditMode testli). Güç `bridge.start` (0.7, ≈1.1 birim) üstünde açılır, boyun `growTime` (0.12 sn) içinde büyür. Boyun `neckWidth × sqrt(restLength / uzunluk)` ile incelir, `breakWidth` (0.25) altında kopar (uzunluk ≈2 birim): tek damla ve yüzeyde `dripImpactStrength` (0.25) darbe, temas parlaması atlanır. Yeniden açılmak için güç önce eşiğin altına inmeli.
- **Donma ve sıfırlama:** hit-stop'ta boyun yaşı ilerlemez. Ölüm sıfırlamasında ve ışınlanma boyu sıçramada (`maxStep` 1.5) köprü kopmadan kapanır.
- **Ayarlar:** `AcidReactionSettings.asset` (çekim, köprü), `HazardAcid` materyalleri (`_DripAmount`, `_DripSharpness`).
- **Test odası:** `RoomNew-AcidTest` (id 104, `TestRooms` sahnesinde x −1200): dikey, yatay ve dönen tehlike. Oyun odalarında şu an hiçbir havuzun yakınından hareketli tehlike geçmiyor.

### Batan saat (`ClockAcidSink`, 8 Aralık 2026)

İnen saat (`ClockDrop`) asit havuzuna girince batıyormuş gibi görünür ve duyulur. Yalnızca görsel ve ses: öldüren yine asidin `DeathZone`'u (kanca saatle iner, oyuncu asite girerse ölür). Plan, mockup ve kararlar: [`../saat-asit-batis-plani.md`](../saat-asit-batis-plani.md) (Paket 1 + 2, titreşim yok).

- **Bileşen:** `ClockAcidSink`, 8 saat prefab'ının kökünde (`Visual`, `Node` bağlı). Asidi kendisi bulur: x aralığı saatin x'ini kapsayan ve yüzeyi saatin başlangıçtaki tepesinin altında kalan en yüksek `AcidReaction`. Saatin alt/üst payı sprite mesh köşelerinden ölçülür.
- **Giriş (S2, T1):** tabanın yüzeyi geçtiği adımda bir kez `AcidReaction.Splash` (güç iniş hızından, 0.5 → 5 birim/sn, taban 0.2; daha güçlü canlı darbeyi ezmez) + plop sesi. Sekme `ClockDrop.PositionAt` içinde (`ClockAcidMath.SinkBounce`: gecikme 0.06 sn × hız, tepe 0.15 sn + 1–3 px sönümlü salınım), bu yüzden editör önizlemesi de aynı yolu gösterir. Asitte başlayan saat sıçratmaz ve sekmez.
- **Su çizgisi (S1):** shader'da ikinci bir dizi: `_AcidSink[8]` (x px, yarı genişlik px, güç, kubbe px) + `_AcidSinkParams` (çukur, dudak, köpük, kaynama yarıçapı px). Saat genişliğinde 2 px çukur, iki yanda 1 px dudak, +2 px köpük, 24 px yarıçapta yoğun kaynama. Genişlik saatin yüzey satırındaki gerçek silüetinden (`ClockAcidMath.RowExtent`, sprite üçgenleri). Yuva `AcquireSink`/`ReleaseSink` ile alınır; bir havuzda en çok 8 saat. Tek darbe yuvası (`_AcidImpact`) ayrı kalır, oyuncu ölüm tepkisi değişmedi.
- **Partikül (P1–P3):** kendi `FX_ClockAcidFizz` (2 px kabarcık/köpük, oran batma oranıyla %25 → %100) ve `FX_ClockAcidSteam` (0.7 sn'de bir, 1.5–2 sn ömür). Tamamen batınca 7 iri damla (`AcidReaction.EmitDroplet`) + 4 px kubbe (0.7 sn) + glup sesi, sonra çizgi 0.8 sn'de söner.
- **Aşınma (C1 "Yenme"):** oyunda `Visual` sprite'larının materyali `M_ClockAcidCorrode` (`Sprites/Custom/ClockAcidCorrode`, Sprite-Lit kopyası) ile değişir, yok olunca geri konur. Yüzeyin 16 px üstündeki bant gürültüyle oyulur (2 px hücre), eşik kenarı köpük renginde ışıktan bağımsız parlar, üstü yeşile çekilir; güç girişten 0.6 sn'de 1'e çıkar. Yüzey asidin dalgasından (aynı `_Time`, ızgara, 8 FPS) shader'da yeniden hesaplanır (`AcidReaction.GetSurfaceWave`).
- **Yalpa (T2):** batarken `Visual` ±2° döner (1.6 rad/sn); node ve collider dönmez.
- **Ses (A1–A3):** plop (3 varyasyon), glup, cızırtı döngüsü (saat başına kendi `AudioSource`'u, 2D, SFX grubu; düzey = mesafe × batma oranı, batınca 0.5 sn'de söner). Node yüzeyin altındayken tik kendi `AudioLowPassFilter`'lı kaynağından 600 Hz'de boğuk çalar (×0.8). Çalma (tutununca) her zaman saatin `ClockRing` kaynağından çalar; süzgeci her kare node'un yerini izler (0.25 sn'de 22 kHz ↔ 600 Hz, logaritmik), yani çalarken batan saatin sesi o an boğuklaşır; node altındayken çalmanın üstüne kabarcık biner. Mesafe kuralı tiklerle aynı (`ClockPulseMath.TickVolume`, 30 birimde sessiz). Klipler `tools/audio/generate_clock_acid_sfx.py` ile üretildi (`Assets/Audio/SFX/ClockAcid/`).
- **Güvenli alan (GA1/GA2, 9 Aralık 2026):** `ClockAcidSink.TryGetDeathTop` aynı asit aramasıyla asidin `DeathZone` collider'ının `bounds.max.y` değerini verir (görünen `SurfaceWorldY` değil, öldüren sınır; oda 27'de ≈ −3,1). `ClockRangePulse` bununla `ClockAcidMath.SafeGrabRadius` hesaplayıp tik dalgasını menzil yerine "asılı kalırsan ölmezsin" yarıçapına yayar; ayrıntı ve kararlar [`grapple.md`](grapple.md) "Saat node'u" ve [`../saat-guvenli-alan-plani.md`](../saat-guvenli-alan-plani.md). Yalnızca gösterge; öldüren hâlâ `DeathZone`. Dipteki saat her 2. tikte (`bottomTickEvery`) yarıçap `minSafeRadius` (0,3) üstündeyse dalga atar, asitte duran saat dalgasız. Bilinen sınırlar: çift kanca ve ters yerçekimi kapsanmıyor.
- **Ayarlar:** `Assets/Prefab/New/Clock/ClockAcidSettings.asset` (`ClockAcidSettingsSO`). Değerler mockup'tan başlangıç; gamepad ve kulak testi bekliyor.
- **Sıfırlama:** `IResettable` + `OnDisable` (oda uyuyunca): yuva, partikül, cızırtı, aşınma ve yalpa temizlenir.
- **Test odası:** `RoomNew-ClockTest` (106, `TestRooms`). Şu anki yerleşimde GrandfatherB asitte başlar (sıçrama yok), Alarm'ın tabanı yüzeyin 0.35 birim üstünde durur (asite hiç girmez).

## Hareketli tehlikelerin görünüşü

`MovingDeath` (ve `AccelDeath Variant`), `RotatingDeath Variant` ve `WrappingDeathManager Variant` aynı görünüşü kullanır: yerçekimi makinesinin havada tuttuğu asit. Tasarım araştırması `reports/Asit yerçekimi tehlike tasarımı.md`.

- **Asit kabuğu:** collider'lı objenin `SpriteRenderer`'ı. Sprite `HazardAcid_Quad` (1.5 birimlik dolgulu quad), materyal `M_HazardAcid_Circle` / `M_HazardAcid_Square`, shader `HazardAcid`. Taban şekil collider'ın kendisi; dalga ve küt dikenler yalnızca **dışa** taşar, görsel öldüren alandan küçük görünmez. Kutu, boyutunu transform ölçeğinden okur (`DisableBatching`, RisoSlab ile aynı).
- **Çekirdek:** `Core` child'ı, `HazardCore_Circle` / `HazardCore_Square` prefab'ı (çizilmiş sprite, shader `HazardCore`). Daire çekirdeğin 8 lambası sırayla yanar, kare çekirdeğin ızgara yarıkları yavaşça nefes alır (`*_LampMask` / `*_VentMask` dokuları).
- **`HazardCoreVisual`:** çekirdeği kare ve ortada tutar; boyutu kısa kenarın `_CoreFraction` katı (materyalden okunur, varsayılan 0.55). Hesap `HazardCoreMath`, test `HazardCoreMathTests`.
- Cihazın tamamı öldürür; çekirdek ayrı bir güvenli bölge değildir.
- Duvardan çıkan ezici bloklarda (oda 16) çekirdek başlangıçta duvarın arkasında kalır ve blok dışarı çıktıkça görünür. Bilerek böyle bırakıldı.
- Ayarlar (lamba hızı, dalga, diken, çekirdek boyu) `Assets/Material/Hazard/` materyallerinde.

## Ölünce sıfırlama

Hareketli tehlikeler `PlatformController` / `WrappingPlatformManager` üzerinden `IResettable`. Ölünce başlangıç konumuna ve fazına dönerler, yani her denemede aynı ritmi görürsün. Sabit tehlikelerde sıfırlanacak bir şey yok.

## Kod

- Asitte kalan kafalar: `Death/AcidHeadHost.cs` (sabit asitte Pool, hareketli tehlikelerde Blob), `AcidHeadPool.cs`; ayrıntı [`death-respawn.md`](death-respawn.md)
- Yönlü diken: `Death/SpikeDirectionRule.cs`, `Death/IDirectionalHazard.cs`, `Death/SpikeTileFacings.cs`, `Death/SpikePath/SpikePath.cs`, `Player/PlayerController.cs` (`TryGetFixedStep`)
- `Death/DeathZone.cs`, `Death/AcidHazard.cs`, `Death/AcidReaction.cs`, `Death/AcidImpactMath.cs`, `Death/AcidReactionSettingsSO.cs`, `Death/IKillable.cs`, `Death/PlayerHealth.cs`, `Death/HazardCoreVisual.cs`
- Görünüş: `Assets/Shader/HazardAcid.shader`, `Assets/Shader/HazardCore.shader`, `Assets/Sprites/Hazard/`, `Assets/Prefab/New/Death/HazardCore/`
- Hareket: `Platform/PlatformController.cs`, `WrappingPlatformManager.cs`, stratejiler
- Prefab'lar: `Assets/Prefab/New/Death/`, diken Tilemap'i `Assets/Prefab/New/Room/RoomNew.prefab`

## Bilinen kenar durumlar ve tasarım notları

1. **Hit-stop sırasında hareketli tehlikeler durur (16 Kasım 2026).** Dash başlangıcında ve slingshot fırlatışında oyuncu `HitStopDuration` (0.2 sn) donarken `PlatformController` / `TriggeredPlatformController` / `WrappingPlatformManager` de yerinde bekler, yani "hareketli tuzak + dash" kombinasyonunda tuzak kaymaz ([`movement-core.md`](movement-core.md)). Gamepad ile denenmedi; asit parçacıkları ve animasyonlar durmaz, bu görsel olarak yadırganırsa ayrıca bakılmalı.
2. **Okunurluk (oyun içi kamerayla, 6 Kasım 2026).** Oda 9'da dikenler gümüş ve koyu çerçeveli, mavi zeminde net okunuyor. En zayıf yer, node arkasındaki pembe ve lila halkaların üstündeki sıralar; çerçeve sayesinde yine seçiliyor. Oda 16'da kamera çok uzak (ortho 22) ve zemindeki dikenler ince bir noktalı çizgi gibi duruyor. Aynı odada beyaz ezici bloklar node'ların önünden geçerken node'u tamamen örtüyor. O zamanki beyaz kare ve daireler 15 Kasım 2026'da asit + çekirdek görünüşüne geçti (aşağıda "Hareketli tehlikelerin görünüşü").
3. **Rastgele hızlı wrapping** `minSpeed ≠ maxSpeed` ise ölümden ölüme farklı davranır. Ölümcül varyantta deterministik tutulmalı.
4. **Asit ve diken görsel olarak farklı katmanlarda yaşıyor.** Diken bir Tilemap (oda prefab'ının parçası), asit ayrı prefab. Diken eklemek boyamakla, asit eklemek prefab koymakla yapılıyor. Diken yolu (yukarıda) prefab tabanlı ikinci diken yolu; Tilemap dikenleri değiştirilmedi.
5. **GDD §6.2 tehlike listesi dikeni saymıyor**, ama her oda prefab'ında bir diken Tilemap'i var ve §8.1 dikenleri oda 9 ve 22'de gösteriyor.
