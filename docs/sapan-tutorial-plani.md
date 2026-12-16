# Sapan tutorial'ı planı (RoomNew-10-New, üç node + kelebek)

*Plan: 2026-12-17 (Opus). Uygulama: Sonnet, aşağıdaki SR task'larıyla (TASKS.md'ye henüz eklenmedi, onay bekliyor). Kod yok. Mockup: [`ui-research/sapan-tutorial/oda10-akis.html`](ui-research/sapan-tutorial/oda10-akis.html).*

## Amaç

Oda 10'da slingshot'ı üç adımda öğretmek:

1. **Node 1:** slingshot nasıl atılır (iki kol aynı node'a).
2. **Node 2:** bir kez daha at (tekrar, kas hafızası).
3. **Hak bitti:** sapan havada biter, oyuncu havada durur, **kelebek önüne gelir**, "kelebeğe dash at". Kelebeği alınca **node 3 ekranın üstünden iner**, "slingshot'ı tekrar kullan".

Kelebek ve node 3 başta odada **yok**. Böylece oyuncu "hak bitti → kelebek yeniler → yeni node'da tekrar at" bağlantısını, tasarımın kendisi göstererek öğrenir. Her adımda oyun durur ve yazılı ipucu çıkar (oda 5 ve oda 6 ile aynı dil).

## Oda bugün (prefab'dan okundu, 2026-12-17)

`Assets/Prefab/New/Room/RoomNew-10-New Variant.prefab`, kök (699, 54). Hücre 1 birim; dünya x = 699 + hücre x.

| Şey | Dünya | Not |
|---|---|---|
| Oda sınırı | x 664.0 – 813.3, y 38.2 – 89.8 | |
| Başlangıç zemini | x 665 – 687, üst y 48 (basamaklı: 46, 44) | `Checkpoint1` (684.4, 49.9) |
| Orta sütun | x 732 – 743, üst y 49 | `Checkpoint2` (735.9, 51.5) |
| Çıkış bloğu | x 802 – 816, üst y 72 (altında basamaklı duvar) | `Checkpoint2 (1)` (806.9, 74) |
| Ölüm alanları | y 37, x 684 – 722 · y 42, x 737.5 – 810.5 | iki çukur |
| Node `Circle (1)` | (700.87, 56.75) | → **N1** |
| Node `Circle` | (749.18, 56.75) | → **N2** |
| Node `Circle (2)` | (777.68, 71.75) | → **N3** (başta gizli) |
| `Fairy` (serbest peri / kelebek) | (769.5, 68.5) | başta gizli olacak |
| `CameraTriggerArea` | merkez (772.9, 66.2), 80 × 45 | odayı tek kadrajda tutuyor |
| Statik yazı | "USE [LS] TO WALK", (697.6, 46.4) | çukurun üstünde; artık kopya gibi duruyor, bkz. açık soru 3 |

Slingshot'ın bu planı belirleyen kuralları ([`systems/grapple.md`](systems/grapple.md)): iki kol aynı node'a (`NodeCoincidenceThreshold` 0.5) ve `CanSlingshot`. Fırlatış **oyuncudan node'un merkezine** doğru, sabit 16.5 birim (55 b/sn × 0.3 sn), sonra `SlingEndSpeed` 35 ile uçuş. Hak **yalnızca** yere inmek, peri, launch pad ve respawn ile yenilenir; kancaya tutunmak yenilemez.

Bu yüzden akış kendiliğinden doğru çalışıyor: N1'den atış → sütuna iniş (hak yenilenir) → N2'den atış → hak biter → kelebek tek çıkış yolu.

## Oyuncu ne yaşar (adım adım)

| # | Adım | Ne olur | Biter |
|---|---|---|---|
| 0 | `Wait1` | İpucu yok. Kelebek ve N3 gizli. | Oyuncu başlangıç zemininden zıpladı, havada, anchor yok, N1 `TryCastGrapple` ile erişilebilir, `CanSlingshot`. |
| 1 | `Slow1` | `timeScale` 1 → 0.1 (0.15 sn), sonra tepede 0. | Tepe (dikey hız ≤ 0). |
| 2 | `Hold1` | Zaman 0. İpucu: **"SLINGSHOT"** başlık + "LT + RT" (iki tetik animasyonu, N1'in iki yanında). Kol nişangâhları N1'de. | `SlingshotState`'e girildi → `Sling1`. Tek kolla tutunma (`SwingingState`) olursa zaman durmaya devam eder, ipucu "RT"yi söner, "LT" kalır (oda 6 `Refilled` gibi). |
| 3 | `Sling1` | Zaman anında 1, ipucu çıkar. Oyuncu sütuna uçar. | Sütuna iniş (`IsOnGround`, hak yenilendi) → `Wait2`. Ölüm → `Wait1`. |
| 4 | `Wait2` → `Slow2` → `Hold2` | Aynı N1 kalıbı, N2 ile. İpucu: **"AGAIN!"** + "LT + RT". Yazı daha kısa: oyuncu artık biliyor. | `SlingshotState` → `Sling2`. |
| 5 | `Sling2` | Zaman 1. Sapan dash'i (0.3 sn) biter. | Sapan dash'i bitip hava uçuşuna geçildiği karede (`AirEntry.SlingshotLaunch`, `IsSlingshotFlight`) → `Freeze3`. |
| 6 | `Freeze3` | Zaman 0.15 sn'de 0. Kollar zaten "tükendi" renginde; kısa bir **"OUT OF SLINGSHOT"** etiketi ellerin yanında yanıp söner. **Kelebek kadraj dışından uçarak gelir** (unscaled, ~0.6 sn, yıldız izi), oyuncunun önünde (fırlatış yönünde) dash menzili içinde durur. | Kelebek vardı → `AimFairy`. |
| 7 | `AimFairy` | İpucu: **"DASH TO THE BUTTERFLY"** + LS (kelebeğe doğru). | Sol stick kelebeğe 20° içinde, 0.2 sn (oda 6 `Aim` ile aynı). Assisted modda nişan adımı atlanır, doğrudan `Dash`. |
| 8 | `DashFairy` | "LS" söner, "X" girer. Zaman hâlâ 0. | `DashState` → `Dashing`. Nişan 0.3 sn kaybolursa `AimFairy`. |
| 9 | `Dashing` | Zaman anında 1 (dash kesilmesin). | Kelebek toplandı (`Collectible.OnCollected`) → `Freeze4`. Dash bitti ama toplanmadı → zaman 1 kalır, oyuncu düşer (bkz. kenar durum 2). |
| 10 | `Freeze4` | Hak yenilendi (kollar parlar, `SlingshotRefillEffect`'in mevcut juice'u). Zaman 0.08 sn'de 0. **N3 ekranın üst kenarından iner** (unscaled, yay ile ~0.7 sn: düşer, hafif aşar, oturur; inişte küçük toz/halka + kısa titreşim). | N3 yerine oturdu → `Hold4`. |
| 11 | `Hold4` | İpucu: **"SLINGSHOT AGAIN"** + "LT + RT", N3'ün iki yanında. | `SlingshotState` → `Done`. |
| 12 | `Done` | Zaman 0.3 sn'de 1. İpuçları çıkar. Kelebek ve N3 oturum boyunca odada kalır (normal peri gibi 3 sn'de yeniden doğar). | — |

**Neden `Freeze3` sapan dash'inin bitiminde:** o an oyuncu fırlatış yönünde, hâlâ yükseliyor; yere düşmeden önce en uzun karar süresi orada. Tepeyi beklemek (oda 5 gibi) oyuncuyu ikinci çukurun üstünde, N3'e daha uzak bırakır.

## Yerleşim (ilk öneri, Play Mode'da ölçülmeli)

Aşağıdaki sayılar tahmin; SR1'de sahte girdiyle ölçülecek (oda 6'da yapıldığı gibi).

- **N1, N2 yerinde kalır.** Ölçülecek: başlangıç zemininden normal zıplamada N1 tepede menzile giriyor mu (oda 5'teki gibi marj küçük olabilir) ve N1'in sol-altından atılan sapan sütuna (x 732 – 743) iniyor mu. N1'den sütuna yatay 31 birim; sapan 45°'de ~15 (stick boş) – 25 (ileri) gidiyor. **İnmiyorsa N1 ~5 birim sağa ya da sütun sola** (karar geliştiricinin).
- **Kelebek konumu oyuncuya göre hesaplanır**, sabit değil: `Freeze3` anındaki konum + fırlatış yönü × `FairyOffset` (öneri 4.5; dash menzili 5, gerçekte ~7). Engel varsa (`obstacleMask`) mesafe kısalır. Neden: sapan yönü oyuncunun N2'ye nereden tutunduğuna göre ±30° değişiyor; sabit kelebek bazı atışlarda menzil dışında kalır. Öğretilen şey "dash ile yenile", nişan alma becerisi değil.
- **N3 sabit, elle yerleştirilir** (`Circle (2)` kullanılır, öneri (771, 74)'e yakın): kelebek bölgesinin (dash sonu ~ (762 – 766, 67 – 71)) kanca menzilinde (≤ 9, menzil 10) ve sol-altından atılan sapan çıkış bloğunun (x ≥ 802, y 72) üstüne çıkarmalı. `Hold4`'te N3 menzil dışındaysa akış zamanı bırakır ve `Done`'a geçer (kilitlenme yok).
- N3'ün **iniş başlangıcı** kameranın üst kenarının ~2 birim üstü (kamera alanı oda tepesine, y ~89'a kadar). İnerken kancalanamaz (collider kapalı ya da `Grapple` katmanı dışında); oturunca açılır.

## Kamera

`DashJarTutorialCamera` kalıbı (`CameraController.FrameArea`, öncelik 100, zoom değişmez, zaman 0'da `IgnoreTimeScale`):

- `Hold1` / `Hold2`: oyuncu + node orta noktası.
- `Freeze3` / `AimFairy` / `DashFairy`: oyuncu + kelebek.
- `Freeze4` / `Hold4`: oyuncu + N3; N3 kadrajın üst kenarından girer, yani kadraj inişten önce kurulur.
- Diğerleri: oyuncu kamerası (odanın `CameraTriggerArea`'sı).

## Kenar durumlar

1. **Ölüm:** respawn noktası `Checkpoint1` ya da `Checkpoint2`. `Done`'dan önce ölünce kelebek ve N3 yeniden gizlenir, akış sütundaysa `Wait2`'den, başlangıçtaysa `Wait1`'den başlar. `Done`'dan sonra ölünce ikisi yerinde kalır (oda normal bir bölüm olur).
2. **Kelebeği ıskalamak:** dash hakkı ve sapan hakkı yok, oyuncu çukura düşer, `Checkpoint2`'den `Wait2`. Nişan adımı (20°) ıskayı zaten zorlaştırıyor. İstenirse sonra: ıska olunca kelebek oyuncunun yeni önüne bir kez daha gelir (açık soru 2).
3. **Oyuncu N2'de sapan yerine sallanıp kendisi ilerlerse:** `Hold2` zamanı durdurduğu için ancak tek kolla tutunup bırakarak çıkabilir. Bırakırsa akış `Wait2`'ye döner, zaman 1; çukura düşer. Sütuna geri dönerse yeniden başlar.
4. **N1'i atlayıp doğrudan sütuna gelmek** (dash ile mümkünse): akış `Wait2`'den devam eder; N1 öğretimi kaçar ama N2 aynı şeyi öğretir.
5. **Çok oyunculu (`PauseManager.IsPauseBlocked`):** tutorial çalışmaz, **kelebek ve N3 baştan görünür** (hayalet yarışında oda herkes için aynı olmalı).
6. **Pause, oda uykusu, Retry/Quit:** `TutorialTimeScale` zamanı geri verir (oda 5/6 ile aynı). Bileşen `DynamicContent` altında.
7. **Hit-stop:** sapan fırlatışı `NotifyImpact` ile hit-stop yapıyor; `Sling2` sapan dash'inin bitişini durum makinesinden okur, hit-stop süresinden etkilenmez.
8. **Kalıcı kayıt yok:** oturumda bir kez (oda 5/6 gibi).

## Kod (yeniden kullanım önce)

- **Var, aynen kullanılır:** `TutorialTimeScale`, `TutorialHintGroup` (UiSpring 340/22, unscaled), `TryCastGrapple`, `IsInNormalAir`, `CanSlingshot`, `Collectible.OnCollected`, `SlingshotRefillEffect`, `FairyFx`, `CameraController.FrameArea`, oda 5/6'nın `Tutorial-Animation-TextEffect` ipucu grupları (Animator `UnscaledTime`).
- **Yeni:**
  - `Tutorial/SlingshotTutorialFlow.cs`: saf C#, girdilerden `Step` + `TargetTimeScale` (EditMode testli, `DashJarTutorialFlow` sözleşmesi).
  - `Tutorial/SlingshotTutorialSettingsSO.cs` + asset: `SlowScale`, `HoldScale`, rampalar, `AimConfirmTime`, `AimLostGrace`, `AimToleranceDeg`, `FairyOffset`, `FairyArriveDuration`, `NodeDropDuration`, `NodeDropHeight`.
  - `Tutorial/SlingshotTutorial.cs`: girdileri toplar, zamanı yazar, kelebeği ve N3'ü gösterir/gizler, `StepChanged`.
  - `Tutorial/SlingshotTutorialHints.cs` + `SlingshotTutorialCamera.cs`: oda 6'nın kalıbı (`VisibleHints`, `FocusFor` tabloları testli).
  - **Kelebeğin "gizli → uçarak gel" hâli:** `Fairy.Release` yalnızca `InJar`'dan çalışıyor ve kavanozsuz peri hep `Live` başlıyor. `Fairy`'ye küçük bir giriş eklenir: `Hidden` başlangıç + `Arrive(from, target)` (mevcut `Flying` yolunu ve yıldız izini kullanır, varınca `Live`). Yeni bir uçuş kodu yazılmaz.
  - **N3 inişi:** transform'u unscaled zamanla yay (`UiSpring` matematiği ya da DOTween `SetUpdate(true)`) ile indiren küçük bir `TutorialNodeDrop` bileşeni; inerken `CircleCollider2D` kapalı.
- **Belge:** `docs/systems/slingshot-tutorial.md` (+ `systems/README.md` satırı).
- **Kurallar:** PlayMode `SlingshotTutorialTests` (sahte girdiyle uçtan uca: N1 → sütun → N2 → kelebek → N3 → çıkış).

## Önerilen task'lar (TASKS.md'ye eklenmedi)

- `SR1` Oda 10 ölçümü ve yerleşim #code — N1→sütun ve N2→kelebek→N3→çıkış yollarını sahte girdiyle ölç, N1/N3 konumunu öner, ekran görüntüsü.
- `SR2` Sapan tutorial akışı #code — `SlingshotTutorialFlow` + settings + EditMode testleri.
- `SR3` Kelebeğin gizli başlayıp uçarak gelmesi #code — `Fairy` `Hidden` / `Arrive`, ölüm/Done sıfırlaması.
- `SR4` N3'ün ekranın üstünden inmesi #code — `TutorialNodeDrop`, iniş efekti ve titreşimi.
- `SR5` İpuçları ve kamera #code — dört ipucu grubu, `FocusFor`, prefab kurulumu.
- `SR6` PlayMode testi ve sistem belgesi #code
- `SR7` Sapan tutorial'ı gamepad testi #test — zaman durmaları, kelebek uzaklığı, N3 iniş hissi, yazıların okunurluğu.

## Açık sorular (geliştiricinin kararı)

1. **Oda 6 ile çakışma:** oda 6 zaten slingshot'ı ve kavanozla yenilemeyi öğretiyor ([`systems/dash-jar-tutorial.md`](systems/dash-jar-tutorial.md)). Oda 10 bunun yerini mi alıyor, yoksa oda sırası değişti mi? Kalırsa oda 10 "tekrar + serbest kelebek" olur, oda 6 "kavanoz".
2. Kelebek ıskalanınca bir kez daha gelsin mi, yoksa ölüm yeterli mi?
3. Başlangıçtaki "USE [LS] TO WALK" yazısı (çukurun üstünde) kalsın mı? Bu oda yürümeyi öğretmiyor gibi.
4. Yazılar İngilizce (oda 5/6 ile aynı); metinler: "SLINGSHOT", "AGAIN!", "OUT OF SLINGSHOT", "DASH TO THE BUTTERFLY", "SLINGSHOT AGAIN".

## Ölçüm sonuçları (SR1, 2026-12-17)

Gerçek oda 10 geometrisinde, sahte girdiyle (geçici PlayMode ölçümü, commit edilmedi). Plandaki tahminlerden farklar:

- **Zemin:** başlangıç zemini basamaklı yükseliyor (üst y 44 / 46 / 48), son kenar x 688. Sütun x 731–739 (üst y 49), solunda y 43'te alçak bir çıkıntı (x 727–731). Çıkış yapısı ters basamaklı bir duvar (x 801 / 804 / 807 / 809, üstü y 72): düz bir blok değil, sapanla **duvara** varılır ve tırmanılır.
- **N1:** orijinal yerde (700.87, 56.75) kenardan zıplayınca tepe (692.5, 52.4), N1'e 9.5: menzil sınırda (kenardan 1 birim önce zıplanırsa 10.25, 2 birimde yetmiyor) ve atış yetersiz: stick ileride sütunun kenarına (x 731.5) zor iniyor, stick boşsa çukura düşüyor. **N1 y 55.25'e (1.5 aşağı) alındı:** dash sonu (712.3, 59.1), iniş **(732.8, 49.5), stick'ten bağımsız**, N1'e 8.9. Sağa almak işe yaramaz (menzil dışı kalıyor). Kenardan 1.5 birimden fazla önce zıplayan oyuncu N1'i yakalayamaz (tutorial bekler, çukura düşer); aynı marj oda 5'te de var.
- **N2 (749.18, 56.75):** sütunun sağ kenarından (x 739) zıplayınca tepe (743.6, 53.4), N2'ye 6.5; kenardan 3 birim önce zıplayınca 9.2. Atış sonu (`Freeze3`) ≈ (761.5, 64.1); fırlatış açısı 22°–31°.
- **Dash 8 yöne yuvarlanıyor** (`DashAxisSnapAngle` 30°): fırlatış 31° ise dash 45° (dash sonu ≈ E + (3.8, 3.7)), 25° ise yatay. Kelebek bu yüzden **ham fırlatış yönünde değil, 8 yöne yuvarlanmış yönde** durmalı; ham yönde 1.1–1.9 birim ıskalıyor. `FairyOffset` 4.5 yeterli (dash 5.3 gidiyor).
- **Dash sonu (`Freeze4`):** (765.3, 67.9) [45°] ya da (766.4, 62.3) [yatay]; kenardan 3 birim önce zıplarsa (765.5, 61.2).
- **N3:** orijinal (777.68, 71.75) bu noktalara 12–15 uzak, menzil dışı. Kafes taraması: **(772, 68)** iki dash sonundan da menzilde (6.7 / 8.6) ve oradan atılan sapan her ikisinde de çıkış duvarına varıyor (x 806–808, y 51–61). **N3 (772, 68)'e alındı.** Sapan çıkış bloğunun üstüne (y 72) varmıyor: hiçbir N3 konumundan olmuyor (x=802'de en iyi y ≈ 62); oyuncu duvardan tırmanır.
- **Sütuna inmezse:** fırlatış sütunun solundaki alçak çıkıntıya (x 727–731, y 43) inebilir (kenardan 2 birim önce zıplayıp N1'e yakalanırsa): oradan sütuna çıkış yok; ölüm ve `Checkpoint1` ile yeniden.
