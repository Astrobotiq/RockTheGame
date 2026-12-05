# Saat node'u: kadran içi halka ve tik-tak dalgası

*Tarih: 2026-12-05. Opus planı; uygulama Sonnet oturumunda, görevler `TASKS.md` → "Saat node'u" başlığında (SN1–SN8).*
*Mockup: [Saat node'u: ses dalgası ile menzil](https://claude.ai/artifact/TPrhYVsPPkByFQtuCW3YCM) ("Öneri" paneli). Hedef görünüş kullanıcının 2026-12-05 oyun içi çekimi: node halkasının bütün renkleri kadranı doldurur, Roma rakamları üstünde durur.*

## Ne değişiyor, neden

Node'un 20 birimlik halkası (`Circle-BG`, yarıçap 10) kanca menzilini gösterir. Saat odasında bu halka saatlerin dışına taşıyor ve rahatsız ediyor. Karar:

1. **Saatlerdeki node'un halkası kadranın içine küçülür.** Renk dizisi aynı kalır, yalnızca kadran çapına sıkışır; rakamlar üstünde durur. Krem kadran yüzü (`Visual/DialFace`) kalkar.
2. **Menzil, sarkacın her vuruşunda yayılan bir dalgayla gösterilir.** Sarkaç sağ ya da sol uca vardığında (tik ve tak) node'un merkezinden bir halka çıkar, tam kanca menzilinde durur, kısa bir an parlar ve söner.
3. **Aynı anda tik-tak sesi çalar.** Her saatin periyodu farklı olduğu için dalgalar ve sesler hiç aynı anda gelmez (Time girişi hissi).

**Kapsam:** yalnızca `Assets/Prefab/New/Clock/` altındaki 8 saat. Diğer odalardaki node'lar ve `Circle-BG.prefab`'ın kendisi değişmez.
**Dokunulmayan:** node collider'ı (`CircleCollider2D` yarıçap 0.5), `Grapple` katmanı, `NodeDetector` mantığı. Oynanış aynı kalır, değişen yalnızca görsel.

## Ölçülen gerçekler

| Konu | Değer | Kaynak |
|---|---|---|
| Kanca menzili | 10 birim | `NodeDetector.detectionRadius` sahnede 10 (`NewScene.unity`, `TestRooms.unity`); koddaki varsayılan 15 kullanılmıyor |
| Halka | `Circle-BG` ölçek 20, `UI_CircularRings` (`_OuterRadius` 0.5, `_RingCount` 10, `_OuterFadeStart` 0.4), `RoomClippedRenderer` + `NodeHaloLink` taşır | `Circle-BG.prefab`, `docs/systems/grapple.md` §halka kırpma/birleşme |
| Saat prefab'ı | kök = kadran merkezi; `Visual` (ölçek 1.51–3.87), `Node` (kökte, ölçek 1) → `Circle-BG` (ölçek 20); `SortingGroup` Background/-40; içeride WindowBack 0, Pendulum 1, DialFace 1, Body 2, Numerals 3, halka -2 | `Assets/Prefab/New/Clock/*.prefab` |
| Kadran yarıçapı (dünya) | `r_px / 256 × Visual.scale`; r_px: Wall 139, GrandfatherA 119.75, GrandfatherB 99.25, GothicWood 99.75, GothicStone 115.25, Cuckoo 125.25, Mantel 210.75, Alarm 254 → hepsi ≈ 1.5 birim (kadran çapı 3) | ölçüm, bu oturum |
| Sarkaç | `ClockPendulum` (`Clockwork/`): açı = amplitude·sin(2π(t/period + phase)), `Time.time` ile | `ClockPendulum.cs` |
| Periyotlar | Wall 1.6, GrandfatherA 2.2, GrandfatherB 2.0, GothicWood 2.6, GothicStone 3.0, Cuckoo 1.0 sn; Mantel ve Alarm'da sarkaç yok | prefab'lar |
| Sesler | `Assets/Audio/SFX/Clocks/Tick_*.ogg` (6 tik-tak), lisanslar `docs/ses-kunyesi-saatler.md` | bu oturum |
| Ses kanalı | `AudioCuePlayEventChannelSO.RaisePlayEvent(AudioCueSO, Vector3 position)` | `Audio/` |

## Kararlar

- **Dalga stili: A tek halka** (kullanıcı, 2026-12-05, "Dalga stilleri yan yana" panosundan). Kalın pirinç halka (0.3 birim) + ince mürekkep kontur; menzil sınırında kalınlığı ×1.4 olur ve açık pirince (`#FFE08A`) parlar, sonra söner. B ve C yazılmaz.
- **Sınırda kalıcı soluk iz: YOK** (kullanıcı, 2026-12-05). Menzil yalnızca dalga anlarında görünür.
- **Sarkaçsız saatler (Mantel, Alarm): sabit ritimle dalga atarlar** (kullanıcı, 2026-12-05). Periyot saat başına ayarlanır, varsayılan 1 sn.

## Tasarım

### Kadran içi halka (SN1)

- Her saat prefab'ında `Node/Circle-BG` ölçeği kadran çapına göre küçülür. Halkanın görünen dış kenarı (`_OuterRadius` 0.5 × ölçek, sönme 0.4'te başlar) çerçevenin (bezel) iç kenarına oturmalı: başlangıç ölçeği ≈ `2 × kadran_yarıçapı / 0.82`, oyun içi çekimle (kullanıcının görüntüsü) ince ayar.
- `Visual/DialFace` silinir (halka kadranı zaten dolduruyor).
- Sıralama: halka `SortingGroup` içinde Background/-2, Numerals 3'ün altında, Body 2'nin altında kalır; kadran deliği şeffaf olduğu için görünür. Değişiklik gerekmez, doğrulanır.
- `NodeHaloLink`: komşu saatler 18 birim arayla; küçük halkalar birbirine değmez, birleşme devreye girmez. Doğrulanır.
- `RoomClippedRenderer` olduğu gibi kalır.

### Tik olayı (SN2)

- `ClockPendulum`'a `public event Action<int> Ticked` (işaret: +1 sağ uç, -1 sol uç).
- Uç anı = açısal hızın işaret değiştirdiği an: hız ∝ cos(2π(t/period + phase)). Kare atlamalarına dayanıklı olmak için saf fonksiyon: `ClockPendulumMath.CountTicks(float tPrev, float tNow, float period, float phase)` → aradaki uç sayısı ve sonuncunun yönü. `Update`'te `Time.time` ile çağrılır.
- Mantel/Alarm sabit periyotla tik atar: sarkaçsız bir `ClockTicker` aynı `Ticked` olayını sabit periyotla yayınlar (inspector'da `period`, varsayılan 1 sn, ve `phase`; aynı `CountTicks` mantığı yarım periyot yerine tam periyotta bir tik sayar). Ya da `ClockPendulum` görseli olmadan çalışabilir hâle getirilir (`amplitude` 0). Sonnet daha küçük diff'i seçer; `ClockRangePulse` iki kaynağı da aynı arayüzden (`Ticked`) dinler.
- **EditMode testi** (`Assets/Tests/EditMode/`): bir periyotta tam 2 tik, yönler sırayla değişir, faz kaydırması tik anını kaydırır, büyük `dt` (3 periyot) 6 tik sayar.

### Dalga shader'ı (SN3)

- Yeni `Assets/Shader/ClockRangePulse.shader` (Sprites/Custom altında, saydam). Tek quad, node merkezinde; dünya boyu `2 × (menzil + pad)`.
- Özellikler (MPB ile): `_Progress` (0–1 yayılma), `_Fade` (0–1 sönme), `_Radius` (dünya biriminde menzil), `_Width`, `_Color`, `_InkColor` (A'daki ince mürekkep kontur). Mesafe dünya biriminde hesaplanır ki quad ölçeği değişse de çizgi kalınlığı sabit kalsın (`HaloLink.cginc`'teki dünya birimi kalıbı).
- Yarıçap eğrisi: ease-out cubic, `R = _Radius × (1 − (1 − p)³)`; p = 1'de halka tam menzilde, kalınlığı ×1.4, sonra `_Fade` ile söner.
- `RoomClip.cginc` include edilir; renderer'a `RoomClippedRenderer` eklenir (komşu odaya taşmasın, `docs/systems/grapple.md`).
- Sıralama: saat `SortingGroup`'unun **dışında**, kendi renderer'ı, Background katmanında saatlerin üstünde (ör. -30) ya da Default/-1. Oyuncunun ve platformların altında kalmalı. Seçim okunurluk çekimiyle yapılır (`readability-on-level-background`: seviye arka plan shader'ı üstünde değerlendir).
- Seçilen stil dışındaki stiller yazılmaz. Kalıcı iz yok (karar).

### Dalgayı süren bileşen ve ayarlar (SN4)

- Yeni `ClockRangePulse` (`Clockwork/`): saat kökünde. `ClockPendulum.Ticked`'e abone olur; her tikte boştaki bir yuvayı başlatır. Dalga ömrü (~1.1 sn) en kısa yarım periyottan (Cuckoo 0.5 sn) uzun, bu yüzden **en az 3 yuva** (3 quad, havuz; çalışma anında `Instantiate` yok).
- **Menzil tek kaynaktan:** `NodeDetector`'a `public float DetectionRadius => detectionRadius;` eklenir, `ClockRangePulse` onu okur (`FindFirstObjectByType` bir kez, `Start`'ta). Bulamazsa ayardaki yedek değeri kullanır ve bir kez uyarır. Böylece menzil değişirse dalga da değişir.
- Yeni `ClockPulseSettingsSO` (`SO-per-system` kalıbı): süre 0.85 sn, sınırda bekleme 0.25 sn, kalınlık 0.3 birim, renk `#FCAE04` (pirinç), sınır parıltısı `#FFE08A`, mürekkep `#140C1C`, yedek menzil 10. Bütün saatler aynı asset'i kullanır.
- `HitStopEvents.IsActive` iken dalga donar (diğer görsellerle tutarlı); pause'ta `Time.time` zaten durur.
- Oyuncu menzildeyken ek vurgu **yok** (mockup'taki kesikli çizgi yalnızca açıklama içindi).

### Tik sesi (SN5)

- Her saat için bir `AudioCueSO` (`Assets/Audio/SO/Clocks/`), farklı tik-tak dosyası: Wall → `Tick_WallClock`, GrandfatherA → `Tick_GrandfatherLoop`, GrandfatherB → `Tick_OldSequence`, GothicWood → `Tick_SlowedTabletop`, GothicStone → `Tick_SlowedTabletop` (perde düşük), Cuckoo → `Tick_PocketWatch`. Bunlar uzun kayıtlar: SN5 her birinden **tek bir tik** kesmeli ya da `AudioCueSO`'nun izin verdiği başlangıç/süre ayarı kullanılmalı (Sonnet `AudioCueSO`/`AudioManager`'ın neyi desteklediğine bakar; kesme gerekiyorsa kısa `Tick_*_One.ogg` dosyaları üretilir).
- `ClockPendulum.Ticked` → `AudioCuePlayEventChannelSO.RaisePlayEvent(cue, node.position)`.
- Mesafe zayıflaması: odadaki 6 saat aynı anda çalınca gürültü olmamalı. `AudioManager` konumlu sesi destekliyorsa onu kullan; desteklemiyorsa oyuncuya mesafeye göre ses düzeyi (menzil içinde tam, 30 birimde 0) `AudioCuePlayParams` ile verilir. Değerler his meselesi: başlangıç değerini yaz, kullanıcı test etsin.
- Titreşim **yok** (sürekli tik titreşimi yorar).

### Feel ve juice (SN8)

Dalga ve ses çalıştıktan sonra, tikin ve tutunmanın "dokunulur" hissetmesi için küçük katmanlar. Hepsi görsel/işitsel; oynanış, collider ve menzil değişmez. Değerler başlangıç noktası, his kullanıcının kararı (CLAUDE.md kural 4); hepsi `ClockPulseSettingsSO`'da durur, yeni sabit yazılmaz.

**Yay için yeni kod yazılmaz:** `FairyJuiceMath.Spring` ve `FairyJuiceMath.PopScale` (`Collectible/`) yeniden kullanılır.

| # | Ne | Ne zaman | Başlangıç değeri |
|---|---|---|---|
| J1 | Kadran içi halkanın "nabız"ı: ölçek 1 → 1.08 → 1 yayla | her tikte | `PopScale`, 0.18 sn |
| J2 | Saat gövdesinin hafif geri tepmesi (yalnızca `Visual`, aşağı 0.03 birim, yayla döner) | her tikte | sertlik 400, sönüm 22 |
| J3 | Sınırda mini parıltı: dalga 10 birime vardığı an halkada 0.06 sn'lik parlama (shader'daki ×1.4 kalınlığa ek, renk beyaza %40 karışır) | dalga p = 1 | 0.06 sn |
| J4 | Tutunma vurgusu: oyuncu bu saatin node'una tutununca sarkaç genliği bir an büyür ve sönerek normale döner; o saatin tik sesi 1 kez daha yüksek ve tiz çalar; aynı anda bir dalga (zorla, tik beklemeden) | `PlayerController` kanca anchor'ı bu node'a atandığında | genlik ×1.6, 1.2 sn'de söner; ses +3 dB, perde ×1.12 |
| J5 | Bırakınca: kadran halkası kısa bir J1 nabzı | anchor bu node'dan kalkınca | J1 ile aynı |

- **J4 bağlantısı:** anchor'ı dinlemek için mevcut bir olay var mı bakılmalı (`IGrabReactive` / `IGrabbableNode`, `Player/Nodes/`). Varsa node'a `IGrabReactive` uygulayan küçük bir bileşen eklenir; yoksa durumlara dokunmadan anchor'ı yoklayan bir bileşen. Oyuncu FSM'ine yeni kod yazılmaz.
- **Kapalı kalanlar:** kamera sarsıntısı, hitstop ve titreşim yok. Saniyede ~5 tikle hepsi yorucu olur. Yalnızca J4 için tek bir hafif titreşim düşünülebilir; bu SN7'de kullanıcıya sorulur.
- Okunurluk: J1–J2 menzil bilgisini taşımaz, yalnızca ritmi güçlendirir. Dalgadan dikkat çalarsa ilk kapatılacak J2.

## Görevler

Her görev 1–1.5 sa. Branch: `feature/clock-node-pulse` (`main`'den değil, saat prefab'larının olduğu dal üstünden; saat çalışması henüz commit edilmedi, önce kullanıcıya sorulur). Her görev bir commit, push yok. İlgisiz değişikliklere dokunulmaz.

| Kod | Kategori | İş | Kabul |
|---|---|---|---|
| SN1 | #code | Kadran içi halka: 8 prefab'da `Circle-BG` ölçeği, `DialFace` silinir | eval her prefab için halka ölçeğini raporlar; oyun kamerasından (ortho 12, CRT) bir saat çekimi kullanıcının görüntüsüyle aynı: renkler bezelin iç kenarına kadar, rakamlar okunur |
| SN2 | #code | `ClockPendulum.Ticked` + `ClockPendulumMath.CountTicks` + EditMode testi | derleme temiz, yeni testler geçer |
| SN3 | #code | `ClockRangePulse.shader` (seçilen stil, RoomClip) + materyal | derleme/shader hatası yok; Edit Mode'da `_Progress` 0, 0.5, 1 ile üç çekim: halka p=1'de tam 10 birimde |
| SN4 | #code | `ClockRangePulse` bileşeni (3 yuvalı havuz), `ClockPulseSettingsSO`, `NodeDetector.DetectionRadius`; 8 prefab'a eklenir; `docs/systems/grapple.md`'ye "Saat node'u" bölümü + "Son kod doğrulaması" | Play Mode'da oda 106'da 5 sn kayıt/çekim: her tikte dalga, aynı anda en fazla 3 yuva, oda dışına taşmıyor |
| SN5 | #code | Tik sesi: 6 `AudioCueSO`, tek-tik kesimi, mesafe zayıflaması | Play Mode'da konsol hatası yok; sesler tikle aynı karede tetikleniyor (log ile) |
| SN6 | #test | SN1–SN4 gözle kontrol (Play Mode, oda 106, seviye arka planı üstünde) | kullanıcı: node küçük ama okunur, dalga menzil sınırında net |
| SN8 | #code | Feel ve juice: J1–J5, değerler `ClockPulseSettingsSO`'da, `FairyJuiceMath` yeniden kullanılır | derleme temiz; Play Mode'da tutunma/bırakma ve tiklerde J1–J5'in tetiklendiği log/çekimle gösterilir; eski ve yeni değerler raporda |
| SN7 | #test | Gamepad + kulak + his testi (SN8 dahil) | kullanıcı: menzili dalgadan okuyabiliyor mu, dalga sıklığı rahatsız ediyor mu, sesler karışıyor mu, J1–J5 hoş mu yorucu mu, J4'e titreşim istiyor mu |

**Takvim** (TASKS.md'ye 2026-12-05'te eklendi, günde en fazla 4): 2026-12-07 SN1, SN2 (o gün GRS1, GRS2 de var) · 2026-12-08 SN3, SN4, SN5, SN6 · 2026-12-09 SN8, SN7. SN7 SN8'den sonra, aynı gün.

## Riskler

- **GDD §8.1:** "Node'lar odaların en baskın ve en okunur öğesi." Bu odada baskın öğe saatin kendisi olur; node küçülür. Okunurluk SN6'da seviye arka planı üstünde değerlendirilmeli.
- **Dalgalar arası boşluk:** iz olmadığı için oyuncu menzili yalnızca tik anlarında görür (en yavaş saat 1.5 sn'de bir). SN7'de özellikle sorulmalı.
- **Ses yoğunluğu:** 6 saat, saniyede ~5 tik. Mesafe zayıflaması yetmezse `NoteGate` benzeri seyreltme (FairyJarSwing'deki gibi) eklenebilir; bu planın dışında.
