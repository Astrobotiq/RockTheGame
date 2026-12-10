# İnen saatlerin asite batışı: araştırma ve öneri

> **Durum (2026-12-08):** Kullanıcı **Paket 1 + 2**'yi seçti (mockup: [`ui-research/saat-asit/batis-mockup.html`](ui-research/saat-asit/batis-mockup.html), "Paket 1 + 2" hazır seçimi = aşınma "Yenme"). **Uygulandı (2026-12-08), oynanarak denenmedi:** AB1–AB4 ve AB6–AB9 kodda; derleme temiz, `ClockAcidMathTests` 14/14, `ClockPulseMathTests` 28/28; su çizgisi ve aşınma edit modunda render edilerek doğrulandı. Kalan: AB5 ve AB10 (gamepad + kulak testi). Plandan sapmalar: boğuk tik/çalma ayrı dosya değil `AudioLowPassFilter`; partiküller `FX_AcidImpact` değil kendi `FX_ClockAcidFizz`/`FX_ClockAcidSteam`; ayarlar (yalpa dahil) `ClockAcidSettingsSO`'da. Sistem dokümanı: [`systems/hazards.md`](systems/hazards.md) "Batan saat".
>
> Kaynak: üç paralel inceleme. (1) Asit kodu ve shader'ı, (2) ses ve titreşim altyapısı, (3) oyunlarda ve VFX/ses tasarımında "sıvıya batma" teknikleri (web). İlgili: [`asit-tepki-plani.md`](asit-tepki-plani.md), [`systems/hazards.md`](systems/hazards.md), [`saat-node-dalga-plani.md`](saat-node-dalga-plani.md).

**Hedef:** `RoomNew-ClockTest`'te `ClockDrop` ile inen saatler asit havuzuna girerken asit tepki versin; saat "içinden geçiyor" değil "batıyor" gibi görünsün ve duyulsun.

---

## 1. Şu anki durum

- **Batan kısım zaten gizli.** Saatin kökünde `SortingGroup` var (`Background`, −40), asit `Default`/0'da ve opak; shader yalnız dalgalı yüzeyin üstünü atıyor (`PixelArtAcid.shader:176-179`). Su çizgisi asidin piksel dalgasını izliyor. Yani "maske" sorunu yok; eksik olan **çizgideki tepki**.
- **Asit yalnız oyuncu ölümüne tepki veriyor.** `AcidReaction` `DeathZone.Killing/Killed`'i dinliyor; `TriggerImpact` private (`AcidReaction.cs:139`). Dışarıdan tek giriş `DebugImpact` (yalnız Play Mode, damlaları siliyor).
- **Havuz başına tek darbe yuvası** (`_AcidImpact`): yeni darbe eskisini ezer. 8 saat aynı havuza girince birbirinin dalgasını keser.
- **`AcidAttractor`** saate bugün takılabilir (asit saate doğru kabarır, köprü açılır), ama yalnız en yakın saat kabartır, köprü saatin **önüne** çizilir ve saatin collider merkezi yüzeyin altına inince çekim kesilir.
- **Ses:** `AcidReactionSettings.splashCue/sizzleCue` boş; projede asit/fokurdama sesi yok. `AudioManager` çalan sesin düzeyini sonradan değiştiremez, döngüyü cue başına durdurur (iki saat aynı döngüyü paylaşamaz).
- **Titreşim:** sürekli titreşim tek global yuva (duvar kayması, spiral onu kullanıyor); tek atımlıklar karışıyor (en güçlü kazanır).
- **Saat tarafı:** `ClockDrop.PositionAt(t)` deterministik; asite giriş anı önceden hesaplanabilir. Asite giriş olayı yok. `ClockPendulum.Ticked` her tikte bedava bir kanca.
- Bu odada asit 200×18.27 ölçekli, `_PixelScale` ≈ (3200, 292); yüzeyin üstünde ≈26 px kabarma payı var.

## 2. Teknik menüsü (katman katman)

★ = 480×360 CRT'de okunur (araştırma kaynakları rapor ekinde, §7).

### Shader (asit tarafı)
| # | Teknik | Neden batma hissi verir | Maliyet |
|---|---|---|---|
| S1 ★ | **Saat başına kalıcı su çizgisi tepkisi.** Yeni uniform dizisi `_AcidSink[8]` = (x px, yarı genişlik px, güç, çukur px). Saatin çevresinde hafif çukur (menisküs), parlak köpük çizgisi, yoğun kaynama. Her kare CPU'dan yazılır (`_AcidAttract` gibi, yaşa bağlı değil). | Sıvı cismi "taşıyor"; temas noktası belli. Tek yuva sorununu çözer, 8 saat aynı anda. | Orta (shader + `AcidReaction` API) |
| S2 ★ | **Giriş darbesi.** `AcidReaction.Splash(worldPoint, strength, velocity)` public; mevcut çukur + dalga + damla tacı. Güç iniş hızından (hızlı saat = büyük sıçrama). | Kütle ve hız okunur. | Küçük (var olanı açmak) |
| S3 | Giriş öncesi asidin saate uzanması (`AcidAttractor`). | Beklenti. | Küçük ama köprü saatin önüne çiziliyor; düzeltmek orta. **Önerilmez** (ilk paket için). |

### Shader (saat tarafı)
| # | Teknik | Neden | Maliyet |
|---|---|---|---|
| C1 ★ | **Yüzeyin hemen üstünde aşınma bandı.** Saat sprite'ları için küçük sprite shader: yüzeyden yukarı birkaç piksel yeşile boyama + gürültü eşikli parlak kenar (dissolve). Asit dalgasını aynı `_Time` ile yeniden hesaplar (`RoomClip.cginc` kalıbı). | Su değil **asit**: metal/ahşap yeniyor. | Orta-büyük. Sprite-Lit'in ışığını kaybetmeme riski. |
| C2 | Tüm saati batma oranıyla hafif yeşile/koyuya çekmek (`SpriteRenderer.color`, kafalardaki `HeadTint` gibi). | Ucuz bir "kirlenme". | Çok küçük |

### Parçacık
| # | Teknik | Neden | Maliyet |
|---|---|---|---|
| P1 ★ | **Su çizgisinde sürekli fokurdama:** saatin genişliği boyunca 2 px kabarcıklar, batma oranı arttıkça sıklaşır (`FX_AcidImpact` + `EmitParams`). | "Tepki veriyor"un ana sinyali; her hızda çalışır. | Küçük |
| P2 ★ | **Buhar/duman puf'ları** birkaç saniyede bir, iri ve az (plan B3 ile aynı iş). | Isı ve kimya. | Küçük-orta |
| P3 ★ | **Son "glup":** saat tamamen batınca bir küme iri kabarcık + yüzeyde küçük kubbe. | Net bir bitiş. | Küçük |
| P4 | Saatten kopan dişli/akrep yüzüp batar. | Hikâye anlatır. | Büyük; sonraya. |

### Ses
| # | Teknik | Neden | Maliyet |
|---|---|---|---|
| A1 | **Giriş sesi** ("plop" + cızırtı), hızlı saatte daha yüksek. Mesafeyle kısılır (`ClockTickAudio` kalıbı). | Sıçramayı sesle bağlar. | Küçük + ses dosyası |
| A2 | **Cızırtı döngüsü**, saat başına kendi `AudioSource`'u; düzey = mesafe × batma oranı; dipte söner. (`AudioManager` canlı düzey değiştiremediği için.) | Sürekli tepki; yalnız yakındaki saat duyulur. | Orta |
| A3 ★ | **Tik sesinin boğulması.** Node yüzeyin altına inince tik, önceden alçak geçiren filtreyle üretilmiş "boğuk" bir varyanta geçer (numpy ile, ≈500–650 Hz). Çalma sesi de batmışsa boğuk + kabarcık katmanlı çalar. | Araştırmada **etki/emek oranı en yüksek ses fikri**: saat "su altında" duyulur. | Küçük |
| A4 | %70 batınca metal inleme / gıcırtı (uyarı). | Yarışta baskı. | Küçük + ses |

Ses dosyaları projede yok. Ya CC0 kaynaktan (`FairyJar/SOURCE.txt` düzeni) ya da `tools/audio/` gibi numpy sentezle üretilir. Kesintisiz döngü için `Penalty/SOURCE.txt`'teki "her frekans tam tur" kuralı.

### Titreşim
- **Sürekli titreşim yok.** Dekor, yavaş ve oyuncudan bağımsız bir olay. Tik kuralı (saat planı: tikte titreşim yok), "en güçlü titreşim oyuncunun kendi hareketinde" kuralı (peri planı) ve tek global sürekli yuva buna karşı.
- En fazla: **oyuncu o saate tutunuyorsa** asite girişte tek, kısa, hafif atım (sağ motor ≈0.15, ≈0.15 sn). İsteğe bağlı: oyuncu tutunurken saat tamamen batarsa bir atım daha. `ClockVibrationSettingsSO`, varsayılan kapalı; gamepad'le A/B.

### Zamanlama ve sahneleme
| # | Teknik | Neden | Maliyet |
|---|---|---|---|
| T1 ★ | **Girişte küçük sekme:** yüzeye değince ≈0.2 sn yavaşlayıp 1–2 px geri sekme, sonra batmaya devam. | Ağırlık ve sıvının direnci. | Küçük (`ClockDrop` eğrisi) |
| T2 ★ | **Batarken hafif yalpa** (±2°, yavaş). | Katı ama serbest bir cisim. | Küçük |
| T3 | Dibe yaklaştıkça tik hızlanır, fokurdama artar. | Zamana karşı yarış baskısı. | Orta (sarkaç ritmi değişir) |

## 3. Önerilen paketler

**Paket 1 — "batıyor" (önerilen ilk adım, ≈4–5 task):** S2 giriş darbesi, S1 kalıcı su çizgisi, P1 fokurdama, P3 son glup, A3 boğuk tik/çalma, A1 giriş sesi, T1 girişte sekme.
Bunlarla asit her saate ayrı ayrı tepki verir; saat girerken sıçrar, batarken çizgisi kaynar, sesi boğulur, bitince glup.

**Paket 2 — "asit yiyor":** C1 aşınma bandı, P2 buhar, A2 cızırtı döngüsü, T2 yalpa.

**Paket 3 — sonra/isteğe bağlı:** titreşim (varsayılan kapalı), A4 inleme, T3 hızlanan tik, P4 kopan parçalar, S3 asit uzanması.

## 4. Mimari taslağı (Paket 1)

- Yeni `ClockAcidSink` (`Clockwork/`), saatin kökünde `ClockDrop`'un yanında. Odadaki havuzu (`AcidReaction` + `AcidHeadHost.SurfaceY()` benzeri yüzey hesabı) bulur. Her `FixedUpdate`'te saatin alt kenarı ile yüzeyi karşılaştırır: girişte bir kez `Splash`, sonra her kare `SetSink(id, x, genişlik, oran)`; tamamen batınca glup. Ölümde (`IResettable`) her şeyi sıfırlar.
- `AcidReaction`'a iki public giriş: `Splash(...)` (damlaları silmeden, `Drip()` kalıbında) ve `SetSink/ClearSink(id)`. Shader'a `_AcidSink[8]` dizisi; `AcidImpact.cginc`'e çukur + köpük + kaynama terimi. Saf hesap (batma oranı, giriş gücü) `AcidImpactMath`/`ClockPulseMath`'te, EditMode testli.
- Ayarlar SO'da: `AcidReactionSettingsSO` (sink görünüşü) ve `ClockPulseSettingsSO` (giriş sekmesi, ses eşikleri).
- `ClockTickAudio` node yüzeyin altındaysa boğuk cue'yu çalar; `ClockDrop.Ring` aynı seçimi yapar.
- Editör önizlemesi (`ClockDropPreview`): asite giriş anı yolda işaretlenir ("asite giriş 6.2 sn").

## 5. Açık kararlar (kullanıcı)

1. ~~Hangi paket(ler)?~~ **Karar (kullanıcı, 2026-12-08): Paket 1 + 2.** S1, S2, P1, P2, P3, A1, A2, A3, C1 ("Yenme"), T1, T2. Paket 3 (titreşim, A4, T3, P4, S3) şimdilik yok.
2. ~~Tamamen batan saat tutulabilir mi?~~ **Karar (kullanıcı, 2026-12-08): (a).** Kanca saatle asite iner; oyuncu asite girerse ölür (bugünkü davranış). Node batınca bırakma ya da iniş mesafesini kısma yok; ikisi de bu oyuna uymuyor.
3. ~~Aşınma görünüşü~~ **Karar: "Yenme"** (mockup'taki gibi: yüzeyin ≈16 px üstüne kadar gürültü eşikli oyuk + parlak köpük renkli kenar + yeşile çekme). İz kalıcı değil: bant hep yüzeye göre hesaplanır, saat ölümde başa dönünce temizdir.
4. **Titreşim:** Paket 3'te; şimdilik yok.
5. ~~Mockup~~ Yapıldı: [`ui-research/saat-asit/batis-mockup.html`](ui-research/saat-asit/batis-mockup.html). Uygulama mockup'taki piksel ölçülerini başlangıç değeri alır; his kullanıcının (CLAUDE.md kural 4).

## 6. Task'lar (Paket 1 + 2)

Hepsi `feature/` dalında, task başına bir commit, push yok. Her `#code` task'ı: derleme temiz, ilgili EditMode testleri; değerler SO'da (yeni sabit yok); `docs/systems/hazards.md` asit bölümüne ve saat dokümanına kısa not + "Son kod doğrulaması" tarihi. Play Mode'a girmeden önce kullanıcıya sorulur (editör paylaşımlı). Test odası: `RoomNew-ClockTest` (`TestRooms`), 8 saat 5–27 sn.

- **AB1 `#code` Asite giriş: sıçrama + sekme.** `AcidReaction`'a public `Splash(Vector2 worldPoint, float strength, Vector2 velocity)`: `TriggerImpact`'i sarar, damlaları silmez (`_fx.Clear` yok), daha güçlü canlı darbe varsa ezmez (`Drip()` kalıbı). Yeni `ClockAcidSink` (`Clockwork/`, saat kökünde, `ClockDrop` yanında): odadaki asidi bulur, yüzey y'sini `AcidHeadHost.SurfaceY()` hesabıyla alır; saatin görsel alt kenarı yüzeyi geçtiği adımda bir kez `Splash` (güç = iniş hızı px/sn'den, `AcidImpactMath`'e saf fonksiyon). `ClockDrop`'a girişte sekme (T1): `PositionAt`'a yüzeye göre küçük gecikme + 1–3 px geri sekme (mockup `bottomAt`); editör önizlemesi aynı fonksiyonu kullandığı için otomatik doğru kalır. `ClockDropPreview` yolda "asite giriş X sn" işareti. `IResettable`: ölümde giriş bayrağı sıfırlanır. **Test:** giriş gücü ve sekme eğrisi EditMode. **Bitti:** 8 saat sırayla sıçratıyor, hızlı saat büyük; önizleme oyunla aynı yerde.
- **AB2 `#code` Su çizgisi shader dizisi (S1).** `PixelArtAcid` + `AcidImpact.cginc`'e `_AcidSink[8]` (float4: x px, yarı genişlik px, güç 0–1, çukur px). Terimler: saat genişliğinde 2 px çukur, kenarlarda 1 px menisküs dudağı, bu aralıkta 3 px köpük, kaynama eşiğini düşüren kalıcı terim (`AcidBoil` kalıbı). `AcidReaction.SetSink(id, x, halfWidth, strength)` / `ClearSink(id)`, her kare `MaterialPropertyBlock` (önce Get, `_PixelScale`'i koru). `ClockAcidSink` girişten tamamen batmaya kadar yazar, sonra 0.8 sn'de söner. Genişlik: saatin su çizgisindeki gerçek silüeti (sprite alfa satırından ya da `Body` bounds'tan, basit olan). **Bitti:** 8 saat aynı anda kendi çizgisini taşıyor; eski tek darbe yuvası bozulmadı (oyuncu ölüm tepkisi aynı).
- **AB3 `#code` Fokurdama ve glup (P1, P3).** `FX_AcidImpact` + `EmitParams`: su çizgisinde saat genişliği boyunca 2 px kabarcıklar, oran batma oranıyla artar (mockup: 0.04 sn'lik yuvada 3 aday, %25 → %100). Tamamen batınca 7 iri kabarcık + yüzeyde 4 px kubbe (`_AcidSink`'in ters işaretli son karesi ya da `Splash` düşük güç). Ayarlar `AcidReactionSettingsSO`. **Bitti:** CRT'de ortho ≥12 ile okunuyor; 8 saat birlikteyken parçacık sınırı (128) aşılmıyor (gerekirse `maxParticles` artır).
- **AB4 `#code` Boğuk tik, boğuk çalma, giriş sesi (A3, A1).** `tools/audio/generate_clock_acid_sfx.py` (numpy, sabit tohum): her saatin tik klibinden ve `Ring_*.wav`'dan ≈550–650 Hz alçak geçiren "boğuk" varyant; çalmaya kabarcık katmanı + glup; giriş sesi 3 varyasyon (0.25–0.4 sn, plop + kısa cızırtı). Cue'lar `Assets/Audio/SO/Clocks/`. `ClockTickAudio`: node yüzeyin altındaysa boğuk cue. `ClockDrop.Ring`: batmışsa boğuk çalma. Giriş sesi `ClockTickAudio.Play` gibi mesafeyle kısılır, 2D. `SOURCE.txt` güncelle. **Bitti:** sesler projede, cue'lar bağlı.
- **AB5 `#test` Paket 1 gamepad + kulak testi.** Sıçrama/sekme hızla doğru ölçekleniyor mu, su çizgisi ve fokurdama oyun kamerasında okunuyor mu, 8 saat aynı anda gürültü mü, boğuk tik "su altı" gibi mi. Bulgular `feel-notlari.md`.
- **AB6 `#code` Aşınma shader'ı (C1, "Yenme").** Saat sprite'ları için `ClockAcidCorrode` shader (Sprite-Lit tabanlı, ışık korunur; mümkünse Shader Graph değil elle, `RoomClip.cginc` kalıbı). Uniform: dünya yüzey y'si (asidin dalgasını aynı `_Time`, `_WaveFrequency`, `_WaveAmplitude`, `_FPS` ile yeniden hesaplar), bant yüksekliği (≈16 px), gürültü ölçeği, kenar rengi (`_FoamColor`), yeşile çekme oranı. Bant içinde gürültü < eşik → saydam, eşik kenarı → köpük rengi, üstü → yeşile çekme (mockup `drawClock`). **Bitti:** shader tek bir saatte elle denendi; ışık ve CRT ile doğru.
- **AB7 `#code` Aşınmayı saatlere bağla.** 8 saat prefab'ının `Visual` çocuklarına materyal (ya da yalnız oda örneklerine override; prefab'ı değiştirmeden önce kullanıcıya sor). `ClockAcidSink` yüzey y'sini ve bant gücünü (girişten 0.6 sn'de büyür) `MaterialPropertyBlock` ile yazar; `ClockJuice`'un MPB'leriyle çakışmasın. Ölümde sıfır. **Bitti:** 8 saatte de bant su çizgisini izliyor, asidin dalgasıyla aynı satırda.
- **AB8 `#code` Buhar ve yalpa (P2, T2).** `FX_AcidImpact`'e buhar child'ı (asit planı B3 ile aynı iş; orada da kullanılabilir): 0.7 sn'de bir, iri ve az, 1.8 sn ömür. `ClockDrop`'a batarken ±2° yavaş yalpa (yalnız görsel kök `Visual`'a, node ve collider dönmez; ayar `ClockPulseSettingsSO`). **Bitti:** buhar CRT'de okunuyor, yalpa kancayı sarsmıyor.
- **AB9 `#code` Cızırtı döngüsü (A2).** Kesintisiz döngü (numpy, `Penalty/SOURCE.txt`'teki tam tur kuralı, ≈2.5 sn). Saat başına kendi `AudioSource`'u (SFX mixer grubu, 2D, loop): düzey = `ClockPulseMath.TickVolume(mesafe)` × batma oranı, her kare; tamamen batınca 0.5 sn'de söner; ölümde ve oda uyuyunca durur. (`AudioManager` canlı düzey ve örnek başına durdurma desteklemediği için.) **Bitti:** yalnız yakındaki saatler duyuluyor, 8 saatte yığılma yok.
- **AB10 `#test` Paket 2 gamepad + kulak testi.** Aşınma okunuyor mu ve saatin pikselleriyle uyumlu mu, buhar fazla mı, yalpa rahatsız ediyor mu, cızırtı yorucu mu. Paket 1 ile birlikte son değerler `feel-notlari.md`.

## 7. Araştırma kaynakları (seçme)

- 2D yay tabanlı su yüzeyi: [Prime31 bölüm 1](https://prime31.github.io/water2d-part1), [bölüm 2](https://prime31.github.io/water2d-part2), [Tuts+ 2D water](https://code.tutsplus.com/creating-dynamic-2d-water-effects-in-unity--gamedev-14143t)
- Dissolve/yanma kenarı: [gamedev.net sprite dissolve](https://gamedev.net/shaderlab/14-sprite-dissolve-effect/), [Godot 2D burn edge](https://godotshaders.com/shader/2d-dissolve-with-burn-edge/)
- Su altı ses boğma: [Arma 3 ses filtreleri](https://community.bistudio.com/wiki/Arma_3_Sound:_Filters) (≈650 Hz alçak geçiren)
- Asit foley: [Krotos acid gun](https://www.krotosaudio.com/acid-gun-in-weaponiser-1-2-0/)
- Titreşim ölçülülüğü: [Meta haptics yönergeleri](https://developers.meta.com/horizon/documentation/unity/unity-haptics-design-guidelines/)
- Not: Belirli bir 2D oyunun lav/asit batırmayı nasıl yaptığına dair geliştirici yazısı bulunamadı; oyun örnekleri genel bilgi.
