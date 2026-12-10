# Kanca ayarlarını yeni harekete uydurma (swing, çift kanca, slingshot, spiral)

*2026-12-10. Celeste hareket yeniden yazımından sonra (CM1–CM20, [`hareket-yeniden-yazim-plani.md`](hareket-yeniden-yazim-plani.md) §3.6: "kanca değerleri aşama 3'ün testinde gözden geçirilir"). Görevler: `TASKS.md` → KA1–KA8.*

## Durum (2026-12-10)

Geliştirici KA1'in ilk sorusuna "kısa" dedi ve B'yi seçti; KA2 (kanca uçuşu) ve KA4'ün hız kısmı (sapan 65 → 73, swing 28 → 32, "biraz da max sallanma hızını arttır") uygulandı. Simülasyon: çapraz sapan menzil 41.5 / dik tepe 20.2, çapraz swing menzil 7.9 / dik tepe 3.8. Açık: KA1'in 2–4. soruları (dikey, sallanma hafifliği, sapan eğrisi), kural maddesi onayı, gamepad testi (KA3).

## Sorun

Kanca durumlarının içi (sarkaç, yay, sapan) yeniden yazımda **bilerek değişmedi**. Değişen, oyuncunun kancadan çıktıktan sonra uçtuğu hava:

| | Eski hava (16 Kasım–9 Aralık) | Yeni hava (CM4–CM6) |
|---|---|---|
| Yerçekimi | 32 × (yükselirken 3, düşerken 1.5) = 96 / 48 | 128.6 (tepede yarım), tek kural |
| Düşüş sınırı | 32 | 22.9 (stick aşağı 34.3) |
| `MaxRun` üstündeki yatay hızın sönmesi | ~20–24 b/sn², stick'e az bağlı | stick ileri 37 b/sn², stick boş **93 b/sn²** |
| `MaxRun` (hız sınırı) | 10 | 12.86 |

Kanca değerleri eski havaya göre ayarlanmıştı (`feel-notlari.md` 2026-11-17 satırları: `MaxSwingSpeed` 28, `AirOverspeedReduce` 20 "yana slingshot eskisi kadar gitsin", `SpiralExitBoost` 6 / `SpiralExitHoldTime` 0.45).

### Ölçüm (60 Hz simülasyon, aynı fırlatma hızları)

Kaynak: hava kurallarının adım adım taklidi (`RunMath` + `JumpMath` sırası). Eski satırlar yaklaşık (eski fren 20 alındı). Bırakış yerden yükseklik 0 kabul edildi, "menzil" = aynı yüksekliğe geri inilen x.

| Fırlatma | Yeni, stick boş | Yeni, stick ileri | Eski |
|---|---|---|---|
| Swing 45°, 28 b/sn | tepe 1.5, menzil 1.9 | tepe 1.5, menzil 5.5 | tepe 1.9, menzil 7.2 |
| Swing dik, 28 | tepe 2.9 | tepe 2.9 | tepe 3.9 |
| Sapan 45°, 65 | tepe 8.0, menzil **11.0** | tepe 8.0, menzil **25.9** | tepe 10.6, menzil **39.1** |
| Sapan dik, 65 | tepe 16.0 | tepe 16.0 | tepe 21.5 |
| Yerden hop 10 / 12 | tepe 0.6 | tepe 0.6 | tepe 0.7 |

Okuma:
1. **Yatay menzil en çok kaybeden.** Çapraz sapan stick boşken eskinin ~%28'i, stick ileriyken ~%66'sı. Sebep yerçekimi değil, `MaxRun` üstündeki hızın havada sönme hızı (Celeste'te bu kadar hızlı bir kaynak yok; Celeste kuralı kancanın verdiği hızı kısa sürede yer).
2. **Dikey kayıp ~%25.** Yeni yerçekimi daha ağır; ama eski "yükselirken 3×" kuralı da ağırdı, fark küçük.
3. **Sallanmanın kendisi hafif kaldı.** Sarkaç `SingleSwingGravity` 32, çift kanca `SwingGravity` 25 ile sallanıyor; koşu/zıplama/düşüş 128.6. Kancada "ay", bırakınca "dünya" hissi olabilir. Ölçülemez, gamepad kararı.
4. **Odalar** eski uçuşla kuruldu: sapanla aşılan boşluklar ve node aralıkları kısa gelebilir (geliştirici CM17'de oynayarak bakıyor).

PlayMode kural testleri (`SwingRulesTests`, `SlingshotRulesTests`, `MovingNodeRulesTests`, `SpiralNodeRulesTests`) tam koşuda geçti: kurallar sağlam, yalnızca sayılar/his sorunu.

## Seçenekler

### A. Olduğu gibi bırak

Kanca uçuşları kısa, Celeste'e en sadık. Odalar kısa uçuşa göre yeniden kurulur. Kancanın "oyunun kalbi" olma iddiası (GDD §2) zayıflar; önermiyorum.

### B. Kanca uçuşu profili (öneri)

Kancadan çıkışlar (tek kanca bırakışı, iki tetiği birden bırakma, sapan çıkışı, çiçek kapanınca bırakış) havaya bir **kanca uçuşu** bayrağıyla girer. Bu uçuşta `MaxRun` üstündeki yatay hız stick'ten bağımsız kendi ivmesiyle söner (`GrappleFlightReduce`, başlangıç 20 b/sn², eski his). Stick ters yöne basılırsa normal fren (`RunAccel × AirMult`) çalışır, yani oyuncu hâlâ durabilir. Hız `MaxRun`'a inince, yere inince, duvara tutununca ya da başka bir duruma geçince bayrak kalkar ve normal hava kuralı devam eder.

- **Yerçekimi tek kural kalır** (H2 bozulmaz). Yalnızca yatay sönme değişir; spiral çıkışının `AirBrakeHoldTime`'ı (SP8) aynı fikrin süreli hali, onunla birleştirilebilir.
- Dikey kayıp hızlarla telafi edilir (KA4): hedef tablo aşağıda.
- Kural listesine yeni madde gerekir (ör. **G-K1:** "kancadan çıkışta sınır üstü yatay hız stick'ten bağımsız `GrappleFlightReduce` ile söner; ters stick fren yapar"). Kural geliştiricinin onayına bağlı.

### C. Sallanma yerçekimi ölçeği (B ile birlikte ya da ayrı)

Sarkaç ve çift kanca yerçekimini k katına çıkar, hızları √k ile ölçekle: yay şekli ve yükseklikleri aynı kalır, salınım √k kat hızlanır, bırakış hızı √k kat artar (yeni ağır havada dikey kaybı da kapatır). Örnek k = 2: `SingleSwingGravity` 32 → 64, `MaxSwingSpeed` 28 → 39.6, `SwingForceMultiplier` 28 → 56 (ivme, k ile), `SwingGravity` 25 → 50, `DualSpringStiffness` 40 → 80, `DualSwingForceMultiplier` 20 → 40, `DualSpringDamping` 5.5 → 7.8 (√k).

Bağımlılıklar: spiral motoru `SpiralDriveAccel` / `SpiralOpposeAccel` sarkaç yerçekiminden büyük olmalı (`PlayerStatsSanityTests` → `SpiralDriveMath.GuaranteesLoop`), spiral `targetSpeed` (32) ve `SwingTutorial`'ın zaman yavaşlatma ve tepe tespiti (oda 5), `ArmVisual` ve hayalet kolları (`GhostArms`, `GhostEyeSourceFactory`) gerilim için `SingleSwingGravity`/`SwingGravity` okur, kendiliğinden uyar ama kol sarkması değişir (gözle bakılmalı). Saat sarkacı (`ClockPendulumMath`) bu değerlere bağlı değil.

Bu his kararı: "sallanma hafif mi geliyor?" sorusuna geliştirici "evet" derse yapılır.

## Hedef uçuş tablosu (B + KA4 için başlangıç)

| Fırlatma | Hedef (stick boş) | Hedef (stick ileri) |
|---|---|---|
| Sapan 45° | menzil ≥ 30, tepe ≈ 10 | menzil ≈ 35–40 |
| Sapan dik | tepe ≈ 20 | |
| Swing 45° (en hızlı) | menzil ≈ 6–7, tepe ≈ 2 | |
| Swing dik | tepe ≈ 4 | |

Sayılar eski hissi yakalamak için; geliştirici KA1'de "eskisi kadar gitmesin" derse küçültülür. Dikey hedefler hız artışıyla tutar: sapan 65 → ~73 (tepe 20), swing 28 → ~32 (tepe 4).

## Ayrıca düzeltilecekler (bulgular)

- **Sapan fırlatma eğrisi yok:** `SlingshotLaunchDuration` 0.01 < fizik adımı 0.0167; ease-out tek adımda bitiyor. Ya süreyi bir adımın tam katı yap (ör. 2 adım = 0.0333, ease görünür olur) ya da eğriyi ve alanı kaldır. His kararı; varsayılan öneri: alanı kaldır, anlık tam hız (bugünkü davranış, kod sadeleşir).
- **`grapple.md` eski:** tunable tablosu `HitStopDuration` 0.2 (gerçek 0.05), gerilme 0.1 / 10 (0.08 / 12), çift kanca yayı 25 / 5 (40 / 5.5), hop 8 (10) diyor; kenar durumu 2 "üç çıkış, üç farklı yerçekimi" artık yanlış (tek kural); kod listesinde silinen `WallSlidingState` var; tek kanca bırakışı "3×" anlatımı eski.
- **Ölü alanlar:** `SwingCollisionRadius`, `SwingInitialBoost` hiçbir yerde okunmuyor (`grapple.md` de ölü diyor). KA8'de silinir (asset kaydı alanları atar).
- **Hayalet protokolü:** fizik değişirse `RaceProtocol.Version` 9 → 10 (CM14'teki gibi; eski sürümle yarış farklı fizikle oynanmasın).

## Görevler

| Id | İş | Tür | Bağlı |
|---|---|---|---|
| KA1 | Kanca çıkışı gamepad turu ve karar: SlingshotTest, SpiralTest, MovingNodeTest, FlowerTest + bir oyun odası. Üç soru: (1) sapan/swing yatay menzili kısa mı (A mı B mi)? (2) dikey yeter mi? (3) sallanma bırakışa göre hafif mi (C)? Ayrıca sapan fırlatma eğrisi isteniyor mu? | #test | — |
| KA2 | Kanca uçuşu profili (B): `AirEntry`'ye bayrak + `GrappleFlightReduce` (`PlayerStatsSO`, 20); `RunMath`'e saf "kanca uçuşu sönmesi" (EditMode testli); `SwingRelease`, çift kancadan iki tetik bırakma, `SlingshotLaunch`, `ReleaseByNode` bu profili verir; spiral çıkışı `AirBrakeHoldTime` ile birleştirilir ya da yanında kalır (birleştirme SP8 testlerini bozmamalı). Kural maddesi taslağı geliştiriciye. | #code | KA1 = B |
| KA3 | KA2 gamepad testi: sapan ve swing menzili, ters stick'le durabilme, yere iniş momentumu (swing → iniş → hyper) | #test | KA2 |
| KA4 | Kanca hızları ve sapan: hedef uçuş tablosuna göre `MaxSlingshotSpeed`, `MaxSwingSpeed`/`SwingForceMultiplier`, `SwingHop*`; `SlingshotLaunchDuration` kararı (KA1); `PlayerStatsSanityTests`'e kanca uçuş bandı (sapan 45° menzil ve dik tepe, his bütçesi gibi saf simülasyon) | #code | KA1, KA2 |
| KA5 | KA4 gamepad testi + `feel-notlari.md` satırları | #test | KA4 |
| KA6 | Sallanma yerçekimi ölçeği (C), yalnızca KA1 "hafif" derse: tek + çift kanca değerleri × k / √k, spiral ivmeleri (sanity testi), `SwingTutorial` (oda 5) ve dash kavanozu tutorial'ı PlayMode testleri, kol ve hayalet kolu sarkması gözle | #code | KA1 = C |
| KA7 | KA6 gamepad testi (oda 5 tutorial'ı dahil) | #test | KA6 |
| KA8 | `grapple.md` güncel (tablo, kenar durumları, kod listesi, uçuş profili), ölü alanlar (`SwingCollisionRadius`, `SwingInitialBoost`) silinir, `RaceProtocol.Version` 10, tam PlayMode koşusu | #code | KA4 (KA6 varsa o da) |

Her değer değişikliği `feel-notlari.md`'ye eski → yeni ve *denenmedi* olarak yazılır (CLAUDE.md kural 4).
