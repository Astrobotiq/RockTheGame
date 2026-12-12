# Hareket sisteminin yeniden yazımı (Celeste çekirdeği + kanca)

*2026-12-10. Branch: `feature/celeste-movement`. Kullanıcının isteği: "Arkadaşım Celeste'i rahatça oynadı, benim oyunumu beceremedi. Hareket şemasını tamamen değiştir, A'ya bastıkça daha yükseğe zıplamayı kaldır, duvar tırmanmasını ve duvar zıplamasını baştan yaz, Celeste'e çok daha benzesin, ondan 100 kat iyi olsun. Olmayacaksa nedenini kanıtla." GDD bu iş için bağlayıcı değil (kullanıcı: "her şeyi değiştirebilirsin").*

Önceki analiz: [`precision-platformer-plani.md`](precision-platformer-plani.md) (2026-11-14). O belgedeki tolerans işleri (köşe düzeltmesi, değmeden duvar zıplaması, zamanlayıcılar fizik adımında, yer/hava tek durum, 0.05 sn hit-stop) **yapıldı**. Arkadaş testi yine de başarısız oldu. Demek ki sorun toleranslarda değil, **hareketin kendisinde**: fizik sabitlerinde, girdinin yorumlanmasında ve duvar modelinde.

Bu bir plan. Kodda henüz hiçbir şey değişmedi.

---

## 1. Teşhis: arkadaşın neden beceremediği, sayılarla

Çeviri: Celeste'te tile 8 px, RTG'de tile 1 birim, oyuncu ikisinde de 1 tile genişliğinde. Celeste ekranı 180 px = 22.5 tile yüksekliğinde, RTG kamerası ortho 12 = 24 birim. **İki oyunun ekranı neredeyse aynı ölçekte**, yani Celeste sayıları `px / 8` ile doğrudan karşılaştırılabilir.

| Ölçü | RTG bugün (`PlayerStats.asset`) | Celeste | Oyuncunun hissettiği |
|---|---|---|---|
| Tam zıplamada havada kalma süresi | **~1.16 sn** (tepeye 0.61, iniş 0.55) | **~0.66 sn** (tepeye 0.36, iniş 0.30) | %75 daha uzun havada: "yavaş, yüzüyor" |
| Yerçekimi (yükselirken) | 32 b/sn² | 112.5 b/sn² (0.2 sn tutma penceresinden sonra) | Celeste'te tepe keskin, RTG'de yuvarlak ve uzun |
| Havada durma (stick bırakınca 10 → 0) | 0.42 sn (`AirDrag` 24) | 0.14 sn (125 × 0.65) | "Havada kayıyor, istediğim yerde duramıyorum" |
| Havada geri dönme (+10 → −10) | 0.33 sn (`AirAcceleration` 60) | 0.25 sn | Düzeltme gecikiyor |
| Yerde koşu | **Analog**: stick yarım eğikse yarım hız; ivme yok | **Dijital**: −1/0/+1; 0.09 sn'de tam hız | Aynı hareket her seferinde farklı hızda; mesafe tutturulamıyor |
| Değişken zıplama | Tuş bırakılınca 3× yerçekimi, **0.6 sn boyunca** her an etkiler | 0.2 sn'lik pencere, sonrası tuştan bağımsız | Yükseklik tuşu tam ne zaman bıraktığına sürekli bağlı: tutarsız |
| Dash yönü | **Serbest analog**, 0.1 ölü bölge | 8 yön | Yatay dash istenirken stick hafif eğik → çapraz dash. Gamepad'de en sık "ben bunu yapmadım" anı |
| Dash girdisi | Buffer yok | 0.08 sn buffer | Bir kare erken basılan dash kayboluyor |
| Duvar kayması | 2 sn sonra **zorla düşürür** | Süre sınırı yok, yavaş başlayıp hızlanır | "Duvardan durduk yere düştüm" |
| Tırmanma tuşu | Duvarın **tarafındaki** bumper | Tek tuş | Sağ duvar için RB, sol için LB: düşünmeyi gerektiriyor |
| Tutunurken zıplama | Stick ne olursa olsun **dümdüz yukarı** | Stick duvardan uzaksa duvar zıplaması, değilse tırmanma zıplaması | Tutunurken duvardan atlayamıyor, önce bumper'ı bırakmak gerekiyor |
| Duvar tepesinden çıkış | 0.1 sn yukarı tut + 0.2 sn kilitli animasyon | Otomatik, fiziksel "climb hop", iptal edilebilir | Kontrol 0.3 sn elden alınıyor |
| Duvar zıplaması mesafesi | 0.125 (asset) | 0.375 | Duvara "değdim sandım" ama değmemiş |
| Fizik adımı | 50 Hz | 60 Hz | Girdi gecikmesi 0–20 ms arası oynuyor |

Tek tek küçük görünüyorlar. Toplamda oyuncu her saniye birkaç kez "istediğim olmadı" yaşıyor. Celeste'te bu neredeyse hiç olmuyor, çünkü her girdinin sonucu **tahmin edilebilir**: dijital koşu, 8 yön dash, kısa ve sert zıplama eğrisi, hiçbir zaman zorla elden alınmayan kontrol.

---

## 2. "100 kat daha iyi" — dürüst cevap ve kanıt

**Kısa cevap:** Temel hareket hissinde Celeste'ten 100 kat iyi olmak mümkün değil, çünkü ölçülebilen her eksende Celeste tavana çok yakın. Ama Celeste'te **olmayan** bir eksende (kanca) ondan açıkça daha derin olabiliriz. Planın hedefi bu: "Celeste kadar iyi bir çekirdek + Celeste'te olmayan bir katman".

**Neden 100× olamaz:**

1. **"100 kat" bir ölçü değil.** His tek bir sayıyla ölçülmez; ölçülebilen bileşenleri var: girdi gecikmesi, tutarlılık, tolerans pencereleri, öğrenme süresi. Her birinin bir tabanı ya da tavanı var.
2. **Gecikmenin tabanı var.** Gamepad'den ekrana zincir: kontrolcü yoklaması (~4–8 ms) + oyun simülasyonu + render + ekran (≥16 ms, 60 Hz). Celeste'in oyun içi payı 1 kare (16.7 ms). Bunu sıfıra indirsek bile toplam gecikme ~50–70 ms'den ~35–55 ms'ye iner: en iyi durumda **%20–30**, 100× değil. (120 Hz fizik adımı bunun bir kısmını gerçekten kazandırır; §3.7.)
3. **Tolerans pencereleri algı eşiğiyle sınırlı.** Coyote ve buffer ~0.1 sn. ~0.15 sn'nin üstüne çıkınca oyuncu "oyun benim yerime zıpladı" diye hissetmeye başlar; pencereler büyüdükçe hassasiyet ölür. 100× büyütmek oyunu bozar.
4. **Arkadaş testinde Celeste tavanda.** Arkadaşın Celeste'i "çok rahat" oynadı. "Çok rahat"tan 100 kat daha rahat diye bir ölçek yok (tavan etkisi). Gerçekçi ve ölçülebilir hedef: **aynı arkadaş, aynı tür testte, Celeste'teki kadar rahat** (§6).

**Nerede Celeste'ten iyi olabiliriz (ölçülebilir):**

| Eksen | Neden mümkün |
|---|---|
| Derinlik | Kanca (tek, çift, slingshot, spiral, hareketli node) Celeste'te yok. Celeste çekirdeği × kanca = Celeste'te olmayan kombinasyonlar (swing → yere iniş momentumu → hyper; swing → duvar → wallbounce). Sayılabilir: farklı hareket zincirlerinin sayısı. |
| Simülasyon gecikmesi | Celeste 60 Hz'e kilitli. Unity'de 120 Hz sabit adım + interpolasyon mümkün: oyun içi gecikme yarıya iner. |
| Girdi niyeti | Celeste dash yönünü dijital eksenlerden alır. Analog stick'te açı sektörü + eksene yapışma ile 8 yönü Celeste'ten daha az hatayla okuyabiliriz (§3.3). |
| Yapı | Celeste'in hareket kodu tek bir 5000 satırlık sınıf ve testi yok. RTG'de kural testleri var; hareket sayıları saf fonksiyonlarda EditMode testli olacak. |

---

## 3. Yeni hareket şeması

### 3.0 Ölçek kararı: Celeste oranları, RTG ölçeği

Celeste sayılarını birebir alırsak tam zıplama 4 birimden ~3.5'e, koşuyla zıplama mesafesi ~11.6'dan ~8 birime düşer: 32 odanın çoğu bozulur. Hissi belirleyen şey **süreler ve oranlar** (tepeye kaç sn, durmak kaç sn, hız/ekran oranı), uzunluklar değil.

**Öneri:** bütün uzunluk ve hızları tek bir ölçek katsayısıyla çarp: `k = 4 / 3.5 ≈ 1.14`. Süreler Celeste'le aynı kalır, zıplama yüksekliği bugünkü 4 birim olur, dikey seviye tasarımı yaşar. Ekranda karakter Celeste'tekinden %7 daha hızlı görünür (ekran yüksekliği/sn: 12.8/24 ÷ 11.25/22.5 ≈ 1.07), fark edilmez. `PlayerStatsSO`'da tek alan: `CelesteScale`. Aşağıdaki tablolarda "RTG" sütunu `Celeste/8 × 1.14`.

Yatay mesafeler yine de kısalır (koşuyla tam zıplama ~11.6 → ~9.2 birim), çünkü havada kalma süresi kısalıyor. Bu, hissin bedeli; §5.2.

### 3.1 Koşu

| Alan | Bugün | Yeni (RTG) | Celeste (px) |
|---|---|---|---|
| `MaxRun` | 10 | 12.8 | 90 |
| `RunAccel` | ∞ (anlık) | 143 /sn² (0.09 sn'de tam hız) | 1000 |
| `RunReduce` (hız sınır üstündeyken, stick aynı yönde) | — | 57 /sn² | 400 |
| `AirMult` | ayrı `AirAcceleration`/`AirDrag` | 0.65 (havada ivme = yerdekinin 0.65'i, durma dahil) | 0.65 |
| Stick yorumu | analog `x × MoveSpeed` | **dijital** `MoveX ∈ {−1,0,1}`, eşik 0.3 | dijital |
| Yere iniş | hız `stick × 10`'a kesilir | **hız korunur**, `RunReduce` ile söner | korunur |

`AirDrag`, `AirAcceleration`, `AirControlMultiplier`, `AirOverspeedReduce`, `MomentumDecay` kalkar; tek kural: `hedef = MoveX × MaxRun`, `ivme = (|v| > MaxRun ve aynı yön) ? RunReduce : RunAccel`, havada × `AirMult`. Yerde ve havada aynı fonksiyon (`RunMath.Approach`, saf, testli).

### 3.2 Zıplama: sabit yükseklik

İstek: "A'ya bastıkça daha yükseğe zıplama" kalksın. **Yeni zıplama, Celeste'in tam zıplamasının eğrisini tuşa bakmadan uygular:** her zıplamada dikey hız `JumpHoldTime` (0.2 sn) boyunca `JumpSpeed`'de sabit tutulur, sonra normal yerçekimi; tepe yakınında yarım yerçekimi. Tuşa dokunmak da basılı tutmak da aynı zıplamayı verir.

| Alan | Bugün | Yeni (RTG) | Celeste |
|---|---|---|---|
| `JumpSpeed` | 16 (türetilmiş) | 15.0 | 105 px/sn |
| `JumpHoldTime` (otomatik tutma) | — | 0.2 sn | `VarJumpTime` 0.2 |
| `Gravity` | 32 (türetilmiş) | 128 /sn² | 900 |
| `HalfGravThreshold` (\|vy\| altında yarım yerçekimi) | `ApexThreshold` 3.5, ×0.5 | 5.7 | 40 |
| `JumpHBoost` (zıplarken stick yönüne ek hız) | — | 5.7 | 40 |
| `MaxFall` / `FastMaxFall` (stick aşağı) | 32 / — | 22.8 / 34.2 | 160 / 240 |
| `FastMaxAccel` | — | 43 /sn² | 300 |
| Tam zıplama yüksekliği / tepeye süre | 4 / 0.61 sn | **4.0 / 0.36 sn** | 3.5 tile / 0.36 sn |
| Havada kalma (aynı seviyeye) | ~1.16 sn | **~0.66 sn** | ~0.66 sn |

`JumpHeight`, `TimeToApex`, `FallGravityMultiplier`, `JumpEndEarlyGravityMultiplier`, `ApexHangGravityMultiplier`, `CelesteVariableJump` kalkar. Mevcut `PlayerStatsSO.HoldJumpSpeed` ve `VarJumpTime` mantığı yeniden kullanılır (zaten Celeste tutma penceresini uyguluyor; yalnızca "tuş basılı mı" sorusu hep "evet" olur).

**Kanıt istenen nokta: sabit yüksekliğin bedeli.** Celeste kısa zıplamayı (tuşa dokununca ~1 tile) bilerek tutar. Kaldırınca şunlar **yapılamaz hale gelir**:
- Alçak tavanlı, dikenli koridorda küçük sekme (tam zıplama tavana çarpar).
- Bir tile'lık basamağa, üstteki tehlikeye kafa vurmadan çıkmak.
- Kısa mesafeli, alçak bir boşluğu "sekerek" geçmek (tam zıplama ve uzun uçuş, hedefi aşar).

Bunlar oyunu bozmaz; **seviye tasarımı bu durumları kurmamalı** (ulaşım yolları aracı bunları bulur, §5.2). Karşılaştırma için `ShortHopEnabled` anahtarı (varsayılan kapalı) kalır: açıkken tutma süresi tuşa bağlanır, yani Celeste'in kendisi olur. Arkadaş testinde ikisi de denenir; karar kullanıcının.

### 3.3 Dash

| Alan | Bugün | Yeni (RTG) | Celeste |
|---|---|---|---|
| Yön | serbest analog | **8 yön** (45°'lik sektörler; eksenlere ±30° yapışma, çaprazlar daha dar) | 8 yön |
| Yön okuma anı | basıldığı kare | **donma bittiği adım** (stick'i tuştan bir kare sonra çevirmek cezalandırılmaz) | donmadan sonra |
| `DashSpeed` / süre / mesafe | 33.3 / 0.15 / 5 (CM2'de 0.14 → 0.15) | 34.2 / 0.15 / 5.1 | 240 / 0.15 / 4.5 tile |
| Dash sonu hız | ×0.34 (12.1) | 22.8 (yukarı dash'te ×0.75) | 160, yukarı ×0.75 |
| Dash buffer | yok | 0.08 sn | 0.08 |
| Hak yenileme bekleme | yok | 0.1 sn (dash'ten hemen sonra yere değmek hakkı hemen geri vermez) | `DashRefillCooldown` 0.1 |
| Donma | 0.05 sn, dünya dahil | aynı | 0.05 |

Sektör mantığı saf fonksiyon (`DashDirection.Snap8`, testli). Yapışma açısı `PlayerStatsSO`'da.

### 3.4 Duvar: baştan yazım

Yeni model Celeste'in: **kayma `NormalState`'in bir parçası, tırmanma tek durum (`ClimbState`), kenardan çıkış fiziksel bir sıçrama.** `WallSlidingState` ve `LedgeClimbState` silinir.

**Tutunma (`ClimbState`)**
- Tuş: **iki bumper'dan herhangi biri** (taraf önemsiz). Oyuncunun baktığı yöndeki ya da değdiği duvar tutulur. (Ayar menüsüne "tutunma: basılı tut / aç-kapa" seçeneği sonra eklenebilir.)
- Hız: yukarı 6.4, aşağı 11.4 b/sn (Celeste 45 / 80).
- **Maliyet bazlı dayanıklılık** (bütçe 110, Celeste'le aynı birim): sabit tutunma 10/sn (~11 sn), yukarı tırmanma 45.5/sn (~2.4 sn), tırmanma zıplaması 27.5 (bütçenin 1/4'ü). Bugünkü "her saniye 1, toplam 6" kalkar. Yanıp sönme uyarısı kalır, eşik "kalan ≤ 20" (Celeste `ClimbTiredThreshold`).
- Bitince karakter kayar (zorla düşmez, tutunma kilidi yok); yere inince dolar.
- Tutunma kilitleri (0.2 / 0.5 sn sabit kodlu) kalkar.

**Tutunurken zıplama (stick'e göre)**

| Stick | Sonuç | Değer (RTG) |
|---|---|---|
| Duvardan uzağa | **Duvar zıplaması** (dışarı) | yatay 18.5 (Celeste `MaxRun + JumpHBoost` = 130), dikey normal zıplama, 0.16 sn zorunlu yatay hareket |
| Boş ya da duvara doğru/yukarı | **Tırmanma zıplaması** (dümdüz yukarı, 27.5 dayanıklılık) | dikey normal zıplama |
| Tırmanma zıplamasından sonraki 0.2 sn içinde duvardan uzağa basmak | Duvar zıplamasına dönüşür ve **harcanan dayanıklılık iade edilir** (Celeste "climb jump refund") | |

**Kayma (`NormalState` içinde)**
- Koşul: havada, düşüyor, `MoveX` duvara doğru.
- Düşüş sınırı `WallSlideStartMax` (2.85 b/sn) ile başlar, `WallSlideTime` (1.2 sn) boyunca `MaxFall`'a doğru açılır. **Zorla düşürme yok.** Süre yere inince ve tutununca dolar. (Celeste kaynağında süre dolumunun tam koşulu uygulamada `Player.cs`'ten doğrulanacak.)
- `MaxWallSlideTime` kalkar.

**Duvar zıplaması (tutunmadan)**
- Havada, duvar `WallJumpCheckDistance` (0.43, Celeste 3 px × 1.14) içindeyken zıplama. Temas, stick ve düşüş şart değil (bugünkü gibi).
- `MoveX` ≠ 0 ise 0.16 sn zorunlu dışarı hareket; **`MoveX` = 0 ise zorunlu hareket yok** (Celeste "neutral jump": duvara geri dönüp aynı duvarda yükselmek mümkün).
- `WallSlideJumpForce`, `WallJumpForce`, `WallJumpInputLockoutTime` kalkar.

**Kenardan çıkış (climb hop)**
- Tutunurken duvarın tepesine ulaşınca (stick yukarı ya da yukarı tırmanırken) otomatik: yukarı 17.1, duvara doğru 14.3 b/sn (Celeste 120 / 100). Kilitli animasyon yok, sıçrama havada iptal edilebilir (dash, kanca).
- Tehlike kontrolü (`CheckLedge`'deki ölüm katmanı) korunur.
- `LedgeClimbHoldTime`, `LedgeClimbDuration`, `LedgeClimbSafetyOffset` kalkar.

### 3.5 İleri teknikler (dash'i zıplamayla iptal)

Var olan hyper/wavedash korunur, değerleri yeni ölçeğe göre güncellenir. Eklenir:
- **Super:** yerde yatay dash sırasında zıplama → yatay 37 (Celeste `SuperJumpH` 260), normal zıplama.
- **Wallbounce:** yukarı dash sırasında duvar yanında zıplama → dikey 22.8, yatay 24.2, tutma 0.25 sn (Celeste `SuperWallJump` 160 / 170 / 0.25).

Bunlar ustalık katmanı; ilk oyuncu bilmese de oyunu oynayabilir. Arkadaş testinin ölçtüğü şey değiller, aşama 4'te.

### 3.6 Kancayla birleşme (Celeste'ten iyi olduğumuz yer)

- **Hava kuralı tekleşir.** Bugün `AirEntry`'de beş ayrı yerçekimi kuralı var (swing bırakışında yükselirken 3×, dash sonunda sabit 1× ...). Yeni çekirdekte tek yerçekimi kuralı (§3.2) bütün havaya girişlerde geçerli; profiller yalnızca "zıplama tutması var mı" ve başlangıç hızını taşır. Oyuncu "kancadan nasıl çıktığıma göre farklı düşüyorum" diye ezber yapmaz. **Karar (2026-12-10, CM1): tek kural**, swing bırakışına ayrı kesme yok (`bozulmamali-davranislar.md` H2).
- **Momentum yere taşınır.** Yere inişte hız korunduğu için swing → iniş → koşu → hyper zinciri doğal olarak çalışır. Celeste'te bu hızı verecek bir kaynak yok.
- `SwingGravity`, `MaxSwingSpeed` gibi kanca değerleri bu planın dışında; yeni `Gravity` 32 → 128 olunca swing bırakış yayı kısalır, kanca değerleri aşama 3'ün testinde gözden geçirilir.

### 3.7 Döngü ve girdi

- **Fizik adımı 50 → 60 Hz** (`TimeManager` 1/60). Bütün değerler saniye cinsinden, ama adım sayısıyla yazılmış yerler (hyper'ın "4 kontrol adımı", köşe düzeltmesinin 4 adayı, testlerdeki adım beklemeleri) denetlenir. 120 Hz ayrı bir deney task'ı (Someday).
- Basma girdileri (zıplama, dash, tutunma) `Update`'te mandalla alınıp fizik adımında tüketilir; buffer'lar fizik adımında düşer. Bugün zıplama buffer'ı `Update`'te `Time.deltaTime` ile düşüyor.
- Ters yerçekimi: yeni her kural `GravitySign` ile aynalanır ([`systems/gravity.md`](systems/gravity.md)).

---

## 4. Mimari: ne kalıyor, ne değişiyor

| Parça | Karar |
|---|---|
| `PlayerController` (FSM bağlamı), `KinematicPhysicsHandler`, köşe düzeltmesi, `WallSpeedRetention` | **Kalır.** Sağlam temel (önceki analiz §3.2). |
| `NormalState` | **Hareket çekirdeği yeniden yazılır:** koşu/hava (`RunMath`), zıplama (`JumpMath`), yerçekimi ve düşüş sınırı, kayma. Kanca/dash geçişleri aynı kalır. |
| `WallClimbingState` | **Silinir**, yerine `ClimbState` (tutunma, tırmanma, dayanıklılık, zıplama seçimi, climb hop). |
| `WallSlidingState`, `LedgeClimbState` | **Silinir.** Kayma `NormalState`'e, kenar çıkışı `ClimbState`'e. |
| `DashState` | Yön (`DashDirection.Snap8`), yön okuma anı, sonu hız, buffer, super/wallbounce. |
| `AirEntry` | Sadeleşir: yerçekimi çarpanı alanları kalkar, profil yalnızca tutma ve başlangıç hızı. |
| `SwingingState`, `DualSwingingState`, `SlingshotState`, spiral | Dokunulmaz; yalnızca bıraktıkları havaya giriş profili güncellenir. |
| `PlayerStatsSO` | Yeni "Celeste çekirdeği" bölümü + `CelesteScale`; ölü ve kalkan alanlar silinir (listesi §3'te). Asset değerleri yeniden yazılır. |
| Saf mantık | `RunMath`, `JumpMath`, `DashDirection`, `ClimbStamina`, `WallSlideMath`: hepsi EditMode testli (CLAUDE.md kural 3). |
| Görsel ve diğer bağımlılar | `PlayerAnimationController` (kayma/ledge durum tipleri), titreşim (kayma artık bir bayrak), MP hayalet anlık görüntüsü (durum kodları değişir → `RaceProtocol` sürümü artar), tutorial'lar, `StaminaWarningFlash` eşiği. |

**Eski alanların silinme sırası (CM3'te belirlendi).** Branch her task sonunda derlenip oynanabilsin diye eski `PlayerStatsSO` alanları, onları okuyan kod yeni alanlara taşınınca silinir:

| CM | Silinecek alanlar |
|---|---|
| CM3 (yapıldı) | `MomentumDecay`, `WallJumpForce` (ölüydü) |
| CM4 | `MoveSpeed`, `AirAcceleration`, `AirDrag`, `AirControlMultiplier`, `AirOverspeedReduce` |
| CM5–CM6 | `JumpHeight`, `TimeToApex` (`Gravity`/`JumpVelocity` `CoreGravity`/`JumpSpeed`'e), `CelesteVariableJump`, `VarJumpTime`, `FallGravityMultiplier`, `JumpEndEarlyGravityMultiplier`, `ApexThreshold`, `ApexHangGravityMultiplier`, `TerminalVelocity` |
| CM8 | `DashEndMomentumMultiplier` (`EndDashSpeed`'e); `DashDistance`/`DashDuration` Celeste değerine |
| CM9 | `WallSlideMaxSpeed`, `WallSlideFriction`, `MaxWallSlideTime`, `WallSlideJumpForce`, `WallJumpInputLockoutTime` |
| CM10–CM12 | `ClimbSpeed`, `MaxWallStamina`, `StaminaWarningThreshold`, `ClimbVerticalJumpVelocity`, `LedgeClimbHoldTime`, `LedgeClimbDuration`, `LedgeClimbSafetyOffset` |

**Neden branch içinde eski/yeni anahtarı yok:** iki paralel fizik yolu her değişikliği iki kez yazdırır ve testleri ikiye böler. Karşılaştırma için `main` build'i zaten var. Tek istisna `ShortHopEnabled`.

---

## 5. Kırılacaklar ve riskler

### 5.1 Testler

Değişen davranış `bozulmamali-davranislar.md`'deki kuralların bir kısmını **bilerek** geçersiz kılar. Önce kural listesinin v2'si yazılır ve **kullanıcı onaylar** (CLAUDE.md kural 3: oyun için kritik davranışın testlerini insan onaylar), sonra testler yeniden yazılır. Etkilenmesi beklenen: `AirEntryRulesTests` (H1–H4), `WallRulesTests` (W*), `ToleranceRulesTests`, `HyperRulesTests`, `DashRulesTests`, `GravityRulesTests`, `PlayerStatsSanityTests` (6 sn dayanıklılık ve 2 sn kayma bantları), `WallSpeedRetentionTests` değişmez. Bant testleri yeni "his bütçesi" testine dönüşür: tepeye süre, havada kalma, durma süresi, dash mesafesi bantları.

### 5.2 Odalar

32 oda 4 birimlik yavaş zıplama, ~11.6 birimlik koşu zıplaması, 8 b/sn tırmanma ve 6 sn dayanıklılıkla kuruldu.
- Dikey: `CelesteScale` sayesinde zıplama yüksekliği 4 kalır. Tırmanma yukarı ~2.4 sn bütçe ile ~15 birim; bugün 6 sn × 8 = 48 birim. **Uzun duvarlar bozulur** (ama sabit tutunma 11 sn'ye çıkar).
- Yatay: koşuyla tam zıplama ~9.2 birim. 9.2–11.6 arası boşluklar dash olmadan geçilemez.
- Araç: ulaşım yolları (`docs/ulasim-yollari-plani.md`, RP6'daki yeniden ölçme menüsü) yeni fizikle bütün odaları yeniden ölçer, kırılan geçişleri listeler. Liste çıktıktan sonra düzeltme `#level` işi; hangi odanın nasıl değişeceği kullanıcının kararı.

### 5.3 Diğer

- Hayalet (MP): eski ve yeni sürüm birbirine bağlanamaz; protokol sürümü artar.
- Swing tutorial ve dash kavanozu tutorial'ı zamanlamaları değişebilir; PlayMode testleri gösterir.
- His kararları (kural 4): bütün başlangıç değerleri Celeste × `CelesteScale`. Her aşama sonunda gamepad testi; değer değişirse eski/yeni yazılır.

---

## 6. Başarıyı nasıl kanıtlarız

1. **Saf mantık testleri** (EditMode): eğri, ivme, sektör, dayanıklılık maliyeti.
2. **His bütçesi testi:** türetilmiş ölçülerin Celeste bandında kaldığını doğrular (tepeye 0.36 ± 0.03 sn, havada durma ≤ 0.16 sn, dash 5.1 ± 0.2 birim ...). Bir değer bandın dışına çıkarsa bilinçli karar gerekir.
3. **Kural testleri v2** (PlayMode, onaylı liste).
4. **Arkadaş testi (asıl ölçü):** 5 kısa, özgün test odası (koşu+zıplama, dash yönleri, duvar tırmanma+zıplama, iki duvar arası, karışık). Aynı arkadaş, önce `main` build'i, sonra branch build'i, aynı odalar. Ölçülen: oda başına ölüm sayısı, süre, 1–10 "kontrol keyfi" puanı, "ben bunu yapmadım" dediği anların sayısı. Hedef: branch'te ölüm ve "ben yapmadım" sayısının belirgin düşmesi ve puanın Celeste deneyimine yaklaşması. Odalar Celeste odalarının kopyası olmaz; aynı becerileri ölçen RTG odalarıdır.

---

## 7. Aşamalar ve task'lar

Her task 1–1.5 saat; `#code` ile `#test` aynı ya da ertesi gün. Önek **CM** (Celeste Movement).

| # | Task | Kat. | Bağımlılık |
|---|---|---|---|
| CM1 | Kural listesi v2 taslağı (düşen/değişen/yeni kurallar) → kullanıcı onayı | #code | — |
| CM2 | Fizik adımı 60 Hz + adım sayısıyla yazılmış yerlerin denetimi, girdi mandalı | #code | — |
| CM3 | `PlayerStatsSO` Celeste bölümü, `CelesteScale`, ölü alanların silinmesi, asset değerleri | #code | CM2 |
| CM4 | Koşu ve hava: `RunMath`, dijital `MoveX`, inişte momentum | #code | CM3 |
| CM5 | Sabit zıplama: `JumpMath`, `JumpHBoost`, yarım yerçekimi, hızlı düşüş, `ShortHopEnabled` | #code | CM3 |
| CM6 | `AirEntry` sadeleştirme (tek yerçekimi kuralı) | #code | CM5 |
| CM7 | Test: koşu, zıplama, hava kontrolü (gamepad) | #test | CM4–6 |
| CM8a | Dash 8 yön (`DashDirection.Snap8`), ayrı küçük task, 11 Aralık | #code | — |
| CM8 | Dash: yön okuma anı, sonu hız, buffer, yenileme beklemesi | #code | CM3 |
| CM9 | Kayma `NormalState`'e, `WallSlidingState` silinir | #code | CM4 |
| CM10 | `ClimbState`: tek tuş, hızlar, maliyet bazlı dayanıklılık, uyarı eşiği | #code | CM9 |
| CM11 | Tutunurken zıplama seçimi, neutral jump, iade | #code | CM10 |
| CM12 | Climb hop, `LedgeClimbState` silinir | #code | CM10 |
| CM13 | Test: dash ve duvar seti (gamepad) | #test | CM8–12 |
| CM14 | Animasyon, titreşim, hayalet protokolü yeni durumlara | #code | CM12 |
| CM15 | Kural testleri v2'yi yaz, his bütçesi testi | #code | CM1 onayı, CM12 |
| CM16 | Super ve wallbounce, hyper değerleri | #code | CM8, CM11 |
| CM17 | Ulaşım yollarıyla 32 odayı yeniden ölç, kırılanlar listesi | #code | CM12, RP6 |
| CM18 | Arkadaş testi için 5 özgün oda | #level | CM12 |
| CM19 | Arkadaş testi: `main` ve branch, ölçümler | #test | CM18 |
| CM20 | Belgeler: `movement-core.md`, `wall-movement.md` yeniden, GDD hareket bölümü | #code | CM15 |

Kırılan odaların düzeltmesi CM17'nin listesine göre ayrı `#level` task'ları olur (sayısı liste çıkınca belli olur).

Sıra: aşama 1 (CM1–7) yer/hava çekirdeği, aşama 2 (CM8–13) dash ve duvar, aşama 3 (CM14–15, CM20) bağlantılar ve testler, aşama 4 (CM16–19) ileri teknikler, odalar ve arkadaş testi. Aşama 1'in sonunda (CM7) oyun zaten "Celeste gibi koşup zıplayan" halde oynanabilir; arkadaşa erken bir deneme oynatmak isteğe bağlı.
