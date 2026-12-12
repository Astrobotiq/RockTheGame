# Sallanma vitesi ve ölümsüz test odası

*2026-12-11. Amaç: arkadaş testinde oyunculara sallanmanın farklı hızlarını oyunu kapattırmadan denetmek. Görevler: `TASKS.md` → SV1–SV5. İlgili: [`kanca-yeniden-yazim-plani.md`](kanca-yeniden-yazim-plani.md) (KY3: sarkaç dünya yerçekiminde, `SwingMath`), [`systems/grapple.md`](systems/grapple.md).*

## Kararlar (geliştirici, 2026-12-11)

- Vites **yalnızca sallanmanın ritmini** değiştirir. Kancadan çıktıktan sonraki uçuş (bırakış uçuşu), koşu, zıplama, dash, sapan her viteste aynı; tek yerçekimi kuralı (H2) bozulmaz.
- Ölümsüz test odası **oda 5'in yanına** eklenir; swing tutorial'ı (oda 5) yerinde kalır.
- **Çok oyunculu hesaba katılmaz:** vites yalnızca tek oyunculu oyunda, arkadaş testi için. Çok oyunculu koda, hayalet protokolüne dokunulmaz.

## Vites nasıl çalışır

Sarkacın yerçekimi `k` ile, hızları `√k` ile ölçeklenir. Böylece yayların şekli ve büyüklüğü (hangi yüksekliğe çıkıldığı, hangi açıya varıldığı) aynı kalır, yalnızca tempo değişir. Pompalama ivmesi de `k` ile ölçeklenir (yerçekimine oranı sabit kalsın).

| Vites | k | Sarkaç yerçekimi | `MaxSwingSpeed` | 5 birimlik ipte salınım | His |
|---|---|---|---|---|---|
| 1 | 0.25 | 32 | 17 | ~2.5 sn | eski oyunun sallanması |
| 2 | 0.5 | 64 | 24 | ~1.75 sn | |
| 3 | 0.75 | 96 | 29.4 | ~1.43 sn | |
| 4 | 1 | 128.6 | 34 | ~1.24 sn | şimdiki, varsayılan |

- Vites oyun kapanana kadar bütün odalarda geçerli (statik oturum değeri). Oyuncu vitesi test odasında seçer, sonraki odaları o viteste oynar. Oyun her açılışta 4 ile başlar.
- **Bilinen yan etki:** vites 1–3'te sallanma hafif, bırakış uçuşu ağır (128.6): bırakınca yayın vaat ettiğinden alçak kalınır. Bilinçli: oyuncuların bunu fark edip etmediği de bulgu.
- **Spiral:** motoru kendi hedef hızıyla döndürür; vites yalnızca spiraldeki yerçekimini hafifletir (motor ivmeleri zaten yerçekiminden büyük, tam tur garantisi bozulmaz).
- **Kol görseli:** `ArmVisual`'ın gerilme hesabı sarkacın o anki yerçekimini okur (vitesli değer).
- **Kurallar:** S5 "sarkaç dünya yerçekimiyle sallanır" maddesine not: "test vitesi (SV) sarkaç yerçekimini geçici olarak değiştirebilir; varsayılan vites 4 bu kuraldır". PlayMode testleri hep vites 4'te koşar; vites testleri kendi kurar ve geri alır.

### Kod (öneri)

- `PlayerStatsSO`: `SwingGearScales` = `[0.25, 0.5, 0.75, 1]` (vites başına `k`), `SwingGearDefault` = 4.
- Saf `SwingGear` (statik, oturum boyu): `Level` (1–4), `Scale` (`k`), `Shift(+1/−1)` sınırda durur, `Changed` olayı; `SwingMath`'e yardımcılar: `GearGravity(core, k)`, `GearMaxSpeed(max, k)` (√k), `GearPump(force, k)`. EditMode testli (sınırlar, ölçek, varsayılan, √k).
- `SwingingState`: yerçekimi, `MaxSwingSpeed`, `SwingForceMultiplier` vitesli değerlerle. `ArmVisual` gerilme yerçekimi vitesli.
- Olay: CLAUDE.md'deki kanal deseni (`EventChannelSO`) ya da `SwingGear.Changed`; vites kolu ve ekran yazısı dinler.

## Vites kolu

- Odaya konan bir kol (prefab `Prefab/New/LevelDesign/SwingGearLever`). Gamepad'de etkileşim tuşu yok; kol **dash ile** çalışır (geliştirici kararı, 2026-12-11; ilk taslaktaki stick yukarı/aşağı tarifi kalktı).
- Tutamak, dört çentikli dikey rayda katı küçük bir blok (üstüne basılabilir). Vites 1 en altta, 4 en üstte.
- **Üstten aşağı dash** (dash yönü yerçekimine göre aşağı bileşenli, oyuncu tutamağın üstünde, dash tutamağa değiyor): tutamak bir çentik iner, **bir vites aşağı**. **Alttan yukarı dash** (yukarı bileşenli, oyuncu altında): bir çentik çıkar, **bir vites yukarı**. Her dash en fazla bir vites değiştirir; sınırda (1 ya da 4) durur, tutamak yalnızca sarsılır. Dash'siz temas ve yatay dash değiştirmez.
- Üstüne zıplayıp inince (dash'siz) tutamağın görseli hafifçe çöker ve geri seker; vites değişmez, oyuncu fırlatılmaz.
- Karar saf `SwingGearDashRule` (dash yönü + oyuncunun tutamağa göre konumu → +1/−1/0, EditMode testli); `SwingGearLever` dash'in değdiğini `Collider2D.Distance` ile okur, dash başına bir kez karar verir.
- Görünüş: tutamak yeni çentiğe yayla oturur (`UiSpring`; gövde sönümlü, oyuncuya doğru aşmaz; görsel çökme ayrı, aşan yayda), çentiklerde 1–4 rakamları, seçilen büyük ve sarı. Kolun üstünde "Sallanma vitesi 3 / 4". Değişince kısa titreşim (`PlayerVibrationSettingsSO.SwingGearShift`). Odadaki yazı: "Kola üstten dash: yavaşlat, alttan dash: hızlandır".
- Görsel (SV5, geliştirici seçimi 2026-12-11): **metronom**. Gri yamuk gövde, mürekkep ray ve taban, tepede kırmızı ağırlıklı sarkaç; sarkaç seçili vitesin temposunda sallanır (tam salınım 1.24 sn / √k, genlik ±35.5°, oyun zamanıyla). Seçili rakam mürekkep kutuda sarı; tutamağın üstündeki/altındaki oklar dash yönünü gösterir, sınırda kaybolur. Sprite'lar `Assets/Sprites/SwingGear/`. Gövde zemine oturur (prefab kökü = zemin); çentikler zeminden 2.8 / 4.1 / 5.4 / 6.7 birimde, vites 1'in altında 1.5 birim boşluk kalır ki oyuncu yerden alttan dash atabilsin. **Ses:** sarkaç her uca vardığında tik (sağ uç) / tak (sol uç, perde 0.85); oyuncu 6 birimde tam duyar, 20 birimden uzakta duymaz. Cue `Audio/SO/SwingGear/SwingGear-Tick`, klip `Audio/SFX/SwingGear/Metronome_Tick.wav`: BigSoundBank "Mechanical metronome" no. 0468 (Joseph SARDIN, CC0, <https://bigsoundbank.com/metronome-a-120bpm-s0468.html>) kaydından kesilmiş tek vuruş, tepesi saat tikleriyle eşit. Denenip beğenilmeyenler: beton cırcır, Bauhaus direk, uzayan sarkaç, kadranlı metronom, gövde renk seçenekleri.
- Vites 4 değilken ekranın köşesinde küçük bir "Vites 2" yazısı (oyuncu ve sen hangi viteste olduğunu bilsin); vites 4'te gizli.

## Ölümsüz test odası

- Oda 5'in yanına (öneri: oda 5'ten sonra, oda 6'dan önce; oyuncu tutorial'dan çıkıp doğrudan buraya girer). `NewScene`'de yeni oda, `RoomManager`'a kayıt, oda 5 ve 6 ile komşuluk ve geçişler. Sahne değişikliği geliştiricinin canlı editöründe: kaydetmeden önce ona sorulur.
- İçerik: düz zemin her yerde (düşünce ölünmez: ölüm katmanı, asit, diken yok), farklı yükseklik ve aralıklarda 5–7 normal node, bir node zinciri (zincir denemesi), bir sapan yeri, girişte vites kolu ve kısa yazı ("Kola üstten dash: yavaşlat, alttan dash: hızlandır").
- Checkpoint girişte. Odadan çıkış oda 6'ya.

## Test odası: yapılan (2026-12-11)

- **Yer:** oda 5 ile oda 6 arasında, dünya x 243–304.8, y 40–100; kök (243, 60). Odalar ışınlamasız, yan yana geçildiği için oda 6–22 (17 oda) **64 birim sağa** kaydırıldı; birbirlerine göre dizilişleri değişmedi. Dünya koordinatı tutan alanlar da kaydırıldı (iki `SinePingPongStrategy` node'unun uç noktaları); kamera sabit odakları hep (0,0) olduğu için dokunulmadı.
- **Oda 5'in geometrisi değişmedi.** Oda 5'te yalnızca veri değişti: çıkış tetiğinin hedefi oda 6 yerine test odası, komşu listesinde oda 6 yerine test odası. Oda 6'da da aynısı (geri dönüş tetiği ve komşu).
- **Yerleşim** (`RoomNew-SwingGear.prefab`, roomId 33): giriş platformu (taban y 60, oda 5'in geçidiyle aynı), vites kolu ve yanında 2 ve 4 birimlik iki basamak; 16 birim derin, dibi ölümsüz çukur ve sol yanında 3'er birimlik dönüş merdiveni (düşen oyuncu kolun önüne yürür); üç node (en yüksekteki zıplayıp tutunulan, ~8.5 birim iple; kanca menzili 10 olduğu için daha uzun ip mümkün değil), çukurda sapan node'u; çıkış platformu oda 6'nın geçidine denk. Checkpoint giriş ve çıkışta.
- Sahne kaydı geliştiricinin onayına bağlı.

## Riskler

- Oda 6 ve sonrası vites 4'e göre kuruldu; düşük viteste bazı geçişler zorlaşabilir (bırakış alçak kalır). Test için kabul.
- Swing tutorial'ı (oda 5) zamanı yavaşlatıp durduruyor; vites tutorial'dan önce seçilemez (oda 5'ten sonra), tutorial her zaman vites 4'te.
- Arkadaş testi build'i: SV bitince yeniden alınmalı (branch build'i zaten eski).

## Görevler

| Id | İş | Tür | Bağlı |
|---|---|---|---|
| SV1 | Vites çekirdeği: `PlayerStatsSO` alanları, saf `SwingGear` + `SwingMath` vites yardımcıları (EditMode testli), `SwingingState` ve `ArmVisual` vitesli değerler, S5 notu, PlayMode testi (vites 1'de salınım vites 4'ün ~2 katı sürer, bırakış uçuşu aynı kuralla) | #code | — |
| SV2 | Vites kolu: `SwingGearLever` (katı tutamak, dash ile vites, yaylı tutamak, yazı, titreşim) + köşe yazısı, prefab, PlayMode testi | #code | SV1 |
| SV3 | Ölümsüz test odası: oda 5'in yanına, `RoomManager` kaydı, komşuluk ve geçişler, node yerleşimi, kol | #level | SV2 |
| SV4 | Gamepad turu: dört vites, kolun kullanımı, odanın akışı; build yeniden alınır | #test | SV3 |
| SV5 | Vites kolu görseli (yer tutucunun yerine) | #art | SV2 |
