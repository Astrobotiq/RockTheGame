# Peri kavanozu: geçirgen kavanoz, sallanan zincir, ses ve titreşim

*2026-11-30. Kullanıcı kararları: kavanoz ölüm kafaları gibi **geçirgen** olur (oyuncuyu durdurmaz, değince zincirinde sallanır); zincirler kavanozla birlikte saçılmaz, kırılmadan sonra tavanda **sallanır**. Ses ve titreşim iki araştırma agent'ının raporundan derlendi. Bütün sayılar başlangıç önerisidir, his kararı kullanıcının (CLAUDE.md kural 4).*

İlgili: [`superpowers/specs/2026-11-29-fairy-jar-design.md`](superpowers/specs/2026-11-29-fairy-jar-design.md), [`peri-kavanoz-gorsel-plani.md`](peri-kavanoz-gorsel-plani.md), [`systems/collectibles.md`](systems/collectibles.md), [`bozulmamali-davranislar.md`](bozulmamali-davranislar.md) (J1–J5).

> Not: Koddaki davranış (2026-11-30): dash ile kırılınca peri **yukarı uçup solar** (`Gone`), node etrafında dönen peri yalnızca yerçekimiyle kırılmada vardır ve **canlıdır**. Bu plan buna göre yazıldı.

---

## A. Etkileşim ve zincir

### A1. Geçirgen kavanoz (J3 değişir)

- Asılı kavanozun `BoxCollider2D`'si oyuncuyu durdurmaz. Önerilen: collider asılıyken de **trigger** (düşerken zaten öyle). Kinematik çözücü trigger'ı görmez, oyuncu içinden geçer. Dash algılama (`SweepDash`, `BeforeMove`) collider'ın katılığına bağlı değil, aynen kalır; J1, J2, J4, J5 değişmez.
- **Yeni J3:** "Dash'siz temas kavanozu kırmaz, hak vermez. Oyuncu kavanozun içinden geçer, kavanoz zincirinde sallanır." `FairyJarRulesTests`'teki J3 testi (`Kavanoz katı olmalı`) buna göre değişir. Oyun açısından kritik bir test olduğu için **değişikliği kullanıcı onaylar** (kural 3). `bozulmamali-davranislar.md` ve spec'teki "katı" satırları da güncellenir.
- Ölüm kafaları kavanozu etkilemez (kafa `Ground`/`DeadHead` dışını görmez). Kavanozun üstünde durulmaz (zaten durulmuyordu).
- `FairyJarChainScatter`, `ChainBeads` particle'ı ve `M_FairyJarBead.mat` kaldırıldı (2026-11-30, kullanıcı onayıyla; saçılmayı sevmedi).

### A2. Sallanma modeli: Verlet ip

Tek zincirde kavanoz sarkaçtır, ama **V düzeninde iki gergin ip 2D'de kavanozu kilitler** (üçgen sabittir): sarkaç modeli V'de çalışmaz. Önerilen tek model, her zincir için bir **Verlet ipi**:

- Her zincir N noktalı (≈ 8–12) ip; tavan ucu sabit (`FairyJarChain` anchor'ı), alt ucu kavanozun `AttachPoint`'ine bağlı. Kavanoz ağır bir uç nokta. Birkaç kısıt iterasyonu, sönüm.
- **Tek zincir:** gerçek sarkaç gibi sallanır.
- **V:** kavanoz itilince bir ip gevşer, kavanoz kalkar ve geri düşer; yaylanan, salınan bir hareket. Yeterince canlı mı, playtest'te kullanıcı karar verir.
- Kavanozun görseli **ve** collider'ı (yani `transform.position`) ipin ucunu izler: dash nereye bakıyorsa oraya çarpar. Sapma `MaxSwingOffset` ile sınırlı (öneri ≈ kavanoz genişliğinin 0.6 katı), level tasarımı öngörülebilir kalsın. Spec'teki "kavanoz sabittir" kararı "kavanoz asıldığı yere bağlıdır, platforma bağlanmaz" olarak yorumlanır.
- **İtme (kafa kalıbı):** `GroundHeadPool.FixedUpdate`'teki gibi. Oyuncunun collider'ı kavanozla örtüşünce kavanoza oyuncunun hızından türetilen bir hız eklenir (`DeathBurstMath.HeadPush` / `AddCapped` yeniden kullanılır ya da aynı formül). Kavanoz başına itme aralığı (öneri 0.1 sn). Dash karesinde itme yok, kırılma var.
- **Hit-stop'ta ip donar** (`HitStopEvents.IsActive`), oyuncu ile aynı.
- **Ölüm / ceza sıfırlaması:** ip anında dinlenme pozuna döner, hız sıfırlanır.

### A3. Kırılmadan sonra zincir

- **Dash ile kırılma:** her ipin alt ucu serbest kalır. Zincir(ler) tavandan sarkar, kırılma anındaki hızla savrulur ve söner. V'de iki ayrı ip olur. `chainVisual` artık kapanmaz.
- **Yerçekimiyle kopma (`HandleFlipped`):** aynı; alt uç serbest kalır, kavanoz düşer. İp bölgenin **güncel yerçekimi yönünü** kullanır: bölge ters dönmüşse ip tavana doğru "düşer" ve orada kıvrılır. Bu tutarlı ama tuhaf görünürse kullanıcı karar verir (alternatif: ip hep aşağı sarkar).
- Sarkan ipe oyuncu değerse ip de hafifçe itilir (aynı itme, daha hafif). Öneri; gerekmezse atlanır.
- **Sıfırlama:** ipler kavanoza yeniden bağlanır, dinlenme pozu.

### A4. Kod yerleşimi (öneri)

- `FairyJarRopeMath` (saf): Verlet adımı, mesafe kısıtı, sönüm, sapma sınırı, itme hızı. **EditMode testli** (kural 3): sabit uç sabit kalır, ip boyu korunur, sönüm genliği azaltır, sapma sınırı aşılmaz, serbest uç yerçekimi yönüne sarkar.
- `FairyJarSwing` (MonoBehaviour, kavanozda): ipleri simüle eder, kavanoz konumunu sürer, `LineRenderer`'ları çizer, temas itmesini yapar. `FairyJar`'dan `Broken` / düşüş başlangıcı / sıfırlama sinyallerini alır. `FairyJarChain` editör aracı olarak kalır (tavan uçlarının kaynağı); oyunda çizimi `FairyJarSwing` yapar.
- Ayarlar `FairySettingsSO`'ya: `RopeSegments`, `RopeIterations`, `RopeDamping`, `JarPushSpeed`, `JarPushInherit`, `JarPushMaxSpeed`, `JarPushInterval`, `MaxSwingOffset`.
- **Boncuk shader riski:** `FairyJarBeadChain` düz parçalar için yazıldı (`textureMode = Tile`, uv.x hat boyunca). Çok noktalı kıvrık hatta boncuklar bükülebilir. Kıvrık hâlde bozuk görünürse boncuklar ip noktalarına göre ayrı quad'lar / particle olarak çizilir.
- Çok oyunculu: `FairyJar` bugün `FindFirstObjectByType<PlayerController>` ile tek oyuncuya bakıyor. Online'da her makinede tek yerel oyuncu var (titreşim raporu), sorun yok.

---

## B. Ses

### B0. Koddaki bulgular (önce bunlar)

1. **Dash ile kırılmada "hak geri geldi" sesi yok.** Yalnızca `breakCue` çalıyor ve o da yer tutucu (`PenaltyBubblePop`). Sesi `ResetSlingshot()`'a koymak doğru değil, çünkü o yere inişte de çağrılıyor.
2. **Konumlu ses neredeyse duyulmuyor.** `RaisePlayEvent(cue, position)` 3D çalıyor. Ortografik kamera z = −10'da, `minDistance` 1 olunca yaklaşık −20 dB kayıp oluyor (`AcidReaction` bu yüzden 2D çalıyor). Kırılma ve toplama sesi bugün kısık. Cue'da `is3D` açıksa params ile 2D'ye zorlanamaz.
3. **Hit-stop sesi durdurmaz** (0.05 sn, durdurmak kesik duyulur, doğru davranış). Tutorial'ın `timeScale = 0` donması da `AudioSource`'u durdurmaz.
4. **AudioManager loop'ları için uygun değil:** stop kanalı o cue'nun bütün kopyalarını fade'siz keser, havuz 30 kaynak. Kavanoz ve peri için **loop kullanılmaz**; gerekirse prefab'da yerel `AudioSource`.
5. Nota sistemi A minör pentatonik (`NotePaletteSO`, `Notes` mixer grubu, `docs/ui-research/bounce-pad/research/ses-ve-nota.md`). Tonal cue'larda pitch 1–1. `fmbell` / `sitar` kulak testinde beğenilmemişti.

### B1. İlkeler

- **Tek imza:** `SlingshotRefill` cue'su her yenilemede aynı çalar (kavanozu dash ile kırmak, canlı periyi toplamak). Gamda yükselen iki nota (E5 → A5), 150–250 ms, **varyasyonsuz** (öğrenilecek bir işaret), 2D, `Notes` grubu.
- **Yerçekimiyle kırılmada imza çalmaz:** hak gelmedi, periyi alman lazım. Ses bunu da öğretir.
- **Dokunma ile dash uçlarda ayrışır:** dokunma kısık, tonal değil, kısa bir "tink"; dash parlak çatlak, kuyruk ve imza.
- **Toplanabilir olan ses çıkarır, toplanamaz olan susar:** canlı perinin seyrek parıltıları var, uçup giden perinin yok.
- **Cam kırılmasının ağırlığı kırıntı kuyruğundadır** (TLOU2 cam sistemi: impact, thump, pane, debris).
- Tonal parçalar müzikle aynı gamda (Rayman Legends, mevcut bounce pad nota sistemi).

### B2. Olay envanteri

Uzam: **2D** ya da **S** (kısmi spatial: blend 0.4–0.6, `minDistance` 10–12, `maxDistance` ≈ 30). Öncelik: 1 en yüksek.

| Olay | Ses | Tasarım | Uzam | Önc. | Spam / kural |
|---|---|---|---|---|---|
| Kavanoz asılı, boşta | Yok | | | | |
| Kavanozda peri, boşta | Nice | 2–4 sn'de bir boğuk (lowpass) tek parıltı notası | S | 8 | Yalnızca oda current ve ekrandayken |
| **Oyuncu kavanozdan geçer** | Must | Yumuşak cam "tink" + kısa boncuk şıkırtısı; 3–4 klip, ses oyuncu hızıyla 0.6–0.9 | S | 5 | Kavanoz başına 0.25 sn (`NoteGate`); hız eşiğinin altında sessiz; dash'in kırdığı karede çalmaz |
| Sallanma / sakinleşme | Should | Dönüş uçlarında boncuk tıkı. 3 boncuk rengi = 3 sabit pentatonik nota (A6, C7, E7), 40–80 ms glock/marimba karakteri. Ses genlikle orantılı | S | 6 | Kavanoz başına ≤ 2 ses, ≥ 80 ms aralık, genlik eşiğinde biter |
| **Dash ile kırılma** | Must | T: parlak cam çatlağı (< 120 ms, 4–6 varyant) + K: kırıntı şıngırtısı (−12 dB, ≤ 600 ms, 3 varyant). Tonal nota yok (imza ayrı) | **2D** | 3 | Kavanoz başına bir kez |
| **Hak yenilendi (dash)** | Must | `SlingshotRefill` imzası | **2D** | **2** | Kırılmadan ≈ 20 ms sonra: `FixedUpdate`'te `_hitStopPending` tüketildiği satır. Dash sesiyle (3–8 kHz) çakışmasın diye orta register |
| Hit-stop | Ayrı ses yok | | | | |
| **Yerçekimiyle zincir kopması** | Should | İp pluck'ı (Karplus-Strong, 150 ms, +5 yarım ses kayan) + 2–4 boncuk tıkı | S | 4 | Kavanoz başına bir kez |
| Kavanozun düşüşü | Yok | Kısa (≤ 30 u/s) | | | |
| **Yüzeye çarpıp kırılma** | Must | Dash kırılmasının T + K'si + **thump** (60–90 Hz, 80 ms, pitch drop). İmza **yok** | S (blend 0.3) | 4 | |
| Havada kırılma (`maxFallDistance`) | Should | Thump'sız, daha kısık T + K | S | 6 | Kenar durum |
| Düşerken dash ile kırılma | Must | Dash kırılması + imza | 2D | 3 | |
| Kırılma sonrası sarkan zincir | Should | Boncuk tıkları, yükü olmadığı için bir derece tiz ve daha çabuk söner | S | 6 | Aynı kurallar |
| Cam parçaları seker | Yok | Kırıntı kuyruğuna pişmiş. Gerekirse ≤ 3 ses, 60 ms aralık | | | |
| Kapak düşer | Nice | Zemine ilk değişte tek kısık "tok" | S | 7 | |
| **Peri kurtuldu (yerçekimi, canlı)** | Should | Kanat çırpması pişmiş 3 notalı yükselen arpej (A–C–E), ≈ 300 ms | S | 4 | |
| Peri hedefe vardı | Should | Kısık tek "yerleşme" pingi (E6) | S | 6 | |
| **Canlı peri, boşta** | Should | Seyrek parıltı one-shot'ları, pentatonik üst register, 1.5–3 sn'de bir, tekrar etmeyen yürüyüş (`NoteSequencer` mantığı) | S | 7 | Peri başına 1, global 2 ses; yalnızca görünürken ve oda current iken; zamanlayıcı scaled (tutorial donmasında susar) |
| **Canlı peri toplandı** | Must | `SlingshotRefill` imzası + küçük peri "pop"u (`Collectible.collectSoundCue` imzayı gösterir) | **2D** | 2 | |
| Peri yeniden doğdu | Should | Kısık ters (reverse) parıltı | S | 7 | Oda current değilse sessiz |
| Dash ile kırıldı, peri uçup gider (`Gone`) | Should | Yukarı süzülen, solan glissando, imzanın −8 dB altında | 2D | 5 | |
| Ölüm / ceza sıfırlaması | **Yok** | Varsa yerel loop durur | | | İris ve ölüm sesi meşgul |
| Rakibin hayaleti | Yok | | | | Kavanoz yalnızca yerel oyuncuya tepki verir |

### B3. Mix

- Asla maskelenmez: dash, `SlingshotRefill`, ölüm, kanca.
- Öncelik: dash > imza > dash kırılması > toplama > arpej / kopma / yüzey kırılması > dokunma / boncuk > parıltı.
- Kavanoz sistemi aynı anda ≤ 4 ses; boncuk kavanoz başına ≤ 2; parıltı global ≤ 2.
- Müzik duck edilmez (pompalar). Ayrışmayı register ve EQ sağlar: tonal cue'larda 150–250 Hz altı kesik. Gerekirse imza sırasında parıltı ve boncuk ≈ 1 sn kodla bastırılır.
- Ekran dışı kavanoz S cue'larda sönük (yarım ekran ≈ 11 birim). Ortam benzeri sesler ek olarak görünürlük / oda kapısından geçer.

### B4. Üretim

- Repodaki emsal: `Assets/Audio/SFX/Penalty/generate_penalty_sfx.py` + `SOURCE.txt`, VCSL ve Kenney CC0 lisansları. Aynısı: `Assets/Audio/SFX/FairyJar/` + `generate_fairyjar_sfx.py` + `SOURCE.txt`. SFX'te yalnızca CC0 ya da kendi yapımın.
- **Cam T:** 5–15 ms gürültü (HP 2 kHz) + 3–5 inharmonik sinüs (oran 1 : 2.76 : 5.40 : 8.93, temel 2–4 kHz, 80–250 ms üstel sönüm). Varyant başına ±8 % kaydırma.
- **Kırıntı K:** 300–600 ms boyunca seyrelen 1–3 ms tıklar, her biri rastgele 3–9 kHz rezonant bandpass.
- **Thump:** 60–90 Hz sinüs, 80 ms, pitch drop.
- **Tonal** (imza, arpej, ping, parıltı, boncuk): bounce pad'le aynı aile (VCSL vibrafon / arp; glockenspiel ya da celesta varsa parıltıya daha uygun, doğrulanmadı), kök örnekten en çok ±4 yarım ses.
- Foley seçeneği: kadehe tırnak fiskesi (dokunma), plastik / tahta boncuk (tık), kavanoz kapağı düşürme (tok). Cam süs kırma ancak eldiven ve gözlükle.
- CC0 kaynaklar: ChipTone (sfbgames.itch.io/chiptone), Kenney, VCSL, Freesound yalnızca CC0 filtresiyle.

### B5. Kod (öneri)

- Yeni `FairyJarAudioSettingsSO` (`FlowerAudioSettingsSO` kalıbı); kavanoz ve peri yalnızca `SFX-Play` kanalını tutar. Klip yoksa sessiz geçer (`FlowerFeedback.PlayCue` koruması): bütün olaylar şimdiden bağlanır, klipler sonra gelir.
- Cue'lar: `JarTouch`, `BeadClick` (3 tek klip, pitch 1–1), `JarBreak` (T+K), `JarThump`, `ChainSnap`, `SlingshotRefill`, `FairyFreed`, `FairyArrive`, `FairyTwinkle`, `FairyRespawn`, `FairyFlyAway`; isteğe bağlı `LidTok`, `FairyInJarTwinkle`.
- 2D zorunlu cue'larda `is3D = false` ve `RaisePlayEvent(cue, params)` ile `Is3D = false`.
- Spam için `NoteGate` (kavanoz başına dokunma ve boncuk için birer, parıltı için global). Boncuk sesi saf `FairyJarAudioMath` ile: `VolumeMultiplier = InverseLerp(vMin, vMax, |v|)`, perde **sürekli değişmez**, boncuk rengine göre pentatonik dereceye kuantize. EditMode testli.
- `ResetJar` / `ResetToJar` ses çalmaz.
- `docs/systems/collectibles.md`'ye "Ses ve titreşim" bölümü + "Son kod doğrulaması" tarihi.

---

## C. Titreşim

### C0. Koddaki bulgular

1. **`HapticManager`'da öncelik yok, son gelen kazanır.** Bugün kavanoz kırılması (0.5 / 0.3) dash'in 1.0'lık titreşimini kesip zayıflatıyor. Dokunma titreşimi eklenirse ölüm ve dash titreşimini de keser. Çözüm adayı: motor başına "büyük olan kazanır" birleştirmesi (`NoteRumble.Compose` bunu zaten yapıyor).
2. **`timeScale = 0` olunca titreşim takılıyor olabilir.** `VibrateAsync` `Time.deltaTime` ile ilerliyor. Oda 6 tutorial'ının `Refilled` adımı kırılmadan hemen sonra zamanı durduruyor; kırılma titreşimi ≈ 0.4 / 0.25'te donup oyuncu node'a tutunana kadar sürebilir. `Slowing` (0.1) aşaması da titreşimi on kat uzatır. Gamepad ile doğrulanmalı. Aday çözüm: `unscaledDeltaTime` (pause zaten `ResetHaptics` çağırıyor).
3. `FairyJarBreakProfile`, `SwapBlockProfile`'ın birebir kopyası ve yanlış SO'da (`PlatformVibrationSettingsSO`).
4. Genel şiddet ayarı / kapatma yok (erişilebilirlik: XAG 110). Bu planın kapsamı dışında, ayrı iş.
5. Jump / Land zaten 1.0 / 1.0: yeni olaylar şiddetle değil motor dağılımı ve eğri şekliyle ayrışmalı. Celeste'te en güçlü titreşim oyuncunun kendi hareketinde (dash), olaylar bir kademe altta.

### C1. Olaylar ve başlangıç değerleri

Yeni `FairyVibrationSettingsSO` (`Collectible/`, asset `Assets/Vibration/FairyVibrationSettings.asset`, `Flower` / `Penalty` emsali); `FairyJarBreakProfile` buraya taşınır. Eğri zamanı 0..1.

| Olay | Titreşim | Değer |
|---|---|---|
| **Dash ile kırılma** (hit-stop dahil) | Must | `JarDashBreak`, 0.15 sn. Sol (0, 0.75) (0.35, 0.6) (1, 0); sağ (0, 1.0) (0.35, 0.7) (1, 0). ≈ 50 ms plato = hit-stop. Cam için sağ motor ağır. Yenileme ayrıca titreşmez |
| **Canlı peri toplama** | Should | `FairyCollect`, 0.12 sn. Sol (0, 0.2) (1, 0); sağ çift tık (0, 0.5) (0.3, 0) (0.45, 0.4) (1, 0). Oyundaki ilk toplanabilir titreşimi (tutarlılık kararı kullanıcının) |
| Kavanozdan geçmek | Nice, A/B, **varsayılan kapalı** | `JarTouch`, 0.05 sn, sol 0, sağ (0, 0.15) (1, 0), kavanoz başına 0.35 sn, dash'te yok, daha güçlü titreşim çalıyorsa atlanır. "Bir şeye çarptım" diye okunuyorsa kapalı kalır |
| **Düşen kavanozun çarpması** | Should | `JarFallImpact`, 0.14 sn, sol (0, 0.35) (1, 0), sağ (0, 0.1) (1, 0). Güç × (1 − clamp01((d − 3) / 7)); 10 birimden uzakta yok; yalnızca current odada |
| Zincir sallanması, kopma, parçalar, perinin uçuşu / varışı / yeniden doğması | Yok | Bilgi değeri yok, yorar |
| Ölüm / ceza sıfırlaması | **Kesinlikle yok** | Death titreşimini keser |

---

## D. Task önerisi

| ID | Başlık | Kat. | İçerik | Bağımlılık |
|---|---|---|---|---|
| FJE1 | Geçirgen kavanoz | #code | A1: collider trigger, J3 kuralı ve testi (kullanıcı onayı), spec ve `bozulmamali-davranislar.md`; `FairyJarChainScatter`'ı kaldırma listesi | FJV1–3 |
| FJE2 | Verlet ip matematiği | #code | A4: `FairyJarRopeMath` + EditMode testleri, `FairySettingsSO` alanları | |
| FJE3 | Sallanan kavanoz ve zincir | #code | A2–A3: `FairyJarSwing`, itme, kırılma / kopma sonrası sarkan ip, sıfırlama, hit-stop; boncuk shader'ının kıvrık hatta görünümü | FJE1, FJE2 |
| FJE4 | Sallanma gamepad testi | #test | Tek ve V zincir, itme gücü, V'nin canlılığı, ters yerçekiminde ipin hâli, dash'in sallanan kavanoza isabeti; `feel-notlari.md` | FJE3 |
| FJS1 | Ses olayları ve imza | #code | B5: `FairyJarAudioSettingsSO`, bütün olay noktaları (klipsiz sessiz), 2D düzeltmesi, `SlingshotRefill`'in dash kırılması ve peri toplamada çalması | |
| FJS2 | Cam / ip sentez sesleri | #art | B4: `generate_fairyjar_sfx.py` + `SOURCE.txt`: cam T, kırıntı K, thump, ip pluck, dokunma tink; cue asset'leri | FJS1 |
| FJS3 | Tonal peri sesleri | #art | İmza, kurtulma arpeji, ping, parıltı, yeniden doğma, uçup gitme glissandosu, 3 boncuk notası (VCSL, A minör pentatonik, pitch 1–1) | FJS1 |
| FJS4 | Boncuk ve parıltı zamanlaması | #code | `FairyJarAudioMath` + testleri, sallanmadan boncuk tıkı, canlı peri parıltı zamanlayıcısı, görünürlük / oda kapısı, ses sınırları | FJE3, FJS1 |
| FJH1 | Peri titreşim profilleri | #code | C1: `FairyVibrationSettingsSO`, `FairyJarBreakProfile`'ın taşınması, `JarDashBreak`, `FairyCollect`, mesafeli `JarFallImpact`, `JarTouch` (kapalı) | |
| FJH2 | HapticManager birleştirme ve donma | #code | C0.1 motor başına max birleştirme; C0.2 `timeScale = 0` donmasını önce oda 6'da doğrula, sonra düzelt; ilgili testler | FJH1 |
| FJS5 | Ses ve titreşim gamepad / kulak testi | #test | Dash ile dokunma ayrışıyor mu, imza duyuluyor mu, yerçekimi kırılmasında imza yokluğu anlaşılıyor mu, spam, oda 6 tutorial donması; `feel-notlari.md` | hepsi |

### Açık kararlar (kullanıcının)

1. `SlingshotRefill` imzası **launch pad**'de de çalsın mı? Tutarlı olur, ama pad'in kendi thump + notası var.
2. Peri toplama titreşimi oyundaki ilk toplanabilir titreşimi olacak; çilek / coin titreşimsiz kalsın mı?
3. Ters yerçekiminde kopuk ip tavana doğru mu "düşsün" yoksa hep aşağı mı sarksın?
4. Kavanozdan geçerken titreşim: A/B testine kadar kapalı.
