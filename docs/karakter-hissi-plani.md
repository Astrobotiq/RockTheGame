# Karakter hissi: esneme, dash sarsıntısı, hak dönüşü, çömelme (KH)

Tarih: 2026-12-13. Kaynak: Celeste'in yayımlanmış `Player.cs` dosyası (NoelFB/Celeste, MIT). Aşağıdaki Celeste satırları oradan aynen alındı. Bu dosyada olmayan şeyler "doğrulanmadı" diye işaretli.

Amaç: hareketin iskeleti (CM) bitti. Bu plan, oyuncunun karakteri "sıkı" hissetmesini sağlayan geri bildirim katmanını ve çömelmeyi ekler. His ayarı kullanıcının kararıdır (CLAUDE.md kural 4): bütün değerler SO'da durur, başlangıç değerleri Celeste'inkiler, kullanıcı gamepad ile dener.

GDD'de çömelme yok ve çelişen bir kural da yok (hareket yeniden yazımında GDD bağlayıcı değil).

Sıra: **KH1 → KH3/KH4 (bağımsız) → KH6 → KH8**. KH6, KH1'in `Squash` çağrısını kullanır.

---

## 1. Gövde esnemesi (KH1, test KH2)

### Celeste'te ne oluyor

| An | `Sprite.Scale` (en, boy) | Celeste'te nerede |
|---|---|---|
| Zıplama, super, duvar zıplaması, wallbounce, yaydan sekme | 0.6, 1.4 | `Jump`, `SuperJump`, `WallJump`, `SuperWallJump`, `Bounce` |
| Güçlü yay | 0.5, 1.5 | `SuperBounce` |
| Yandan yay | 1.5, 0.5 | `SideBounce` |
| Yere iniş | `Lerp(1, 1.6, squish)`, `Lerp(1, 0.4, squish)`; `squish` düşüş hızına bağlı | `OnCollideV` |
| Hızlı düşüş (sürekli) | `Lerp(1, 0.5, t)`, `Lerp(1, 1.5, t)` | `NormalUpdate` |
| Çömelme / kalkma | 1.4, 0.6 / 0.8, 1.2 | `NormalUpdate` (bkz. §4) |
| Her kare 1'e dönüş | iki eksen ayrı ayrı `Approach(…, 1, 1.75 × dt)` | `UpdateSprite` (0.6 → 1 ≈ 0.23 sn) |

**Dash'te esneme yok.** Dash kodunun hiçbir yerinde ölçek değişmiyor.

`squish` formülü bu dosyada; uygulayan kişi `OnCollideV`'deki iniş satırlarını kaynaktan okuyup aynen almalı.

### Neyin esneyeceği

Sahnedeki oyuncu (2026-12-13'te `unity command eval` ile okundu):

```
Player (BoxCollider2D, PlayerController, …)
├─ LeftArmPivot / RightArmPivot (ArmController)
├─ LeftRope / RightRope (ArmVisual, Hand)
├─ Trail, VisualsManager, StaminaCanvas, Audio
└─ Visual (PlayerGravityVisual: ters yerçekiminde döndürür, ölçeğe dokunmaz)
   ├─ Animation (SpriteRenderer, Animator "Candy", PlayerAnimationController)
   │  └─ EyePosition
   ├─ Eyes (PlayerEyesController)
   └─ FX_JumpingDust / FX_LandingDust / FX_RunningDust
```

Animator kliplerinin hiçbiri ölçeğe dokunmuyor (11 klip kontrol edildi).

**Karar:** `Visual`'ın altına `Squash` adında yeni bir obje eklenir. **Pivotu ayak hizasındadır** (gövde kutusunun alt kenarı). `Animation` ve `Eyes` bu objenin altına taşınır, toz efektleri `Visual`'da kalır.

- Gövde, gözler ve sticker kenar çizgisi birlikte esner. Kollar, ipler, el, çarpışma kutusu ve toz esnemez.
- Ölçeğin merkezi ayak olduğu için karakter inişte yere gömülmez, zıplamada havaya kaymaz.
- Ters yerçekiminde `Visual` döndüğü için ayak tarafı kendiliğinden doğru kalır. Uygulamada bunu da kontrol et.
- `PlayerEyesController` göz konteynerlerinin `localScale`'ini kendisi yazıyor (satır ~303, ~325). `Squash` bir üst objede olduğu için bu yazmalar çakışmaz; yine de gözlerin esnemeden sonra yerinde kaldığını gözle doğrula.
- `PlayerAnimationController` `EyePosition`'ı okuyor; taşıma sonrası referanslar kopmamalı.

**Prefab/sahne değişikliği:** Editör kullanıcının canlı oturumu. Hiyerarşiyi `unity command eval` ile değiştir; prefab'ı ya da sahneyi **kaydetmeden önce kullanıcıya sor** (memory: live-editor-shared-with-user). `.unity` dosyasını elle düzenleme.

### Kod

- `PlayerSquashSettingsSO` (yeni, `Player/Visual/`): yukarıdaki tablonun her satırı ayrı bir alan, `ReturnRate = 1.75`, `HookReleaseScale` (**açık**, kullanıcı kararı 2026-12-13; değerler aşağıda). Varlık `Assets/…/Player` altındaki diğer SO'ların yanına.
- `SquashMath` (saf, statik): `Step(Vector2 scale, float rate, float dt)` → iki eksen ayrı `MoveTowards(…, 1)`; iniş için `LandingScale(fallSpeed, maxFall)`; hızlı düşüş için `FastFallScale(t)`.
- `PlayerSquash` (MonoBehaviour, `Squash` objesinde): `Squash(Vector2 scale)` ölçeği bir kerede ayarlar, `LateUpdate`'te `SquashMath.Step` ile 1'e döner. `PlayerController` bir referans tutar.
- Tetikler:
  - Havaya girişler **`AirEntry` profilinden** okunur (zıplama, duvar zıplaması, super, wallbounce, launch pad, climb hop). Hangi profilin hangi ölçeği vereceği SO'da bir tabloda durur. Böylece her state'e ayrı çağrı serpiştirilmez. Climb hop Celeste'te esnemez: varsayılanı 1, 1.
  - **Kanca bırakışı da esner** (kullanıcı kararı 2026-12-13): `SwingRelease`, `SpiralRelease`, `SlingshotLaunch` profilleri. Celeste'te karşılığı yok; başlangıç değeri bırakış hızının baskın eksenine göre seçilir: çoğunlukla yukarıysa zıplama gibi 0.6, 1.4; çoğunlukla yataysa Celeste'in yandan yayı gibi 1.4, 0.6 (`SideBounce` 1.5, 0.5'ten biraz hafif). Hız çok düşükse (ör. `MaxRun`'ın altında) esneme yok. Eşikler ve ölçekler SO'da.
  - İniş: `NormalState.OnLand` (satır ~141), düşüş hızı iniş anındaki dikey hızdır.
  - Hızlı düşüş: `NormalState.ApplyCustomGravity`'deki `stickTowardGravity` ile aynı koşul (satır ~580).
- Ters yerçekimi: ölçek yerel uzayda; `Visual` döndüğü için ayrı aynalama gerekmez.

### Bitti ölçütü

- `SquashMath` için EditMode testleri: 0.6 → 1 dönüşü ≈ 0.23 sn; eksenler bağımsız; iniş ölçeği hız 0'da 1, `MaxFall`'da tablodaki uca ulaşır.
- Compile temiz, EditMode yeşil. Oyuncu PlayMode testleri yeşil (çarpışma kutusu değişmediği için kırılmamalı).
- `docs/systems/player-outline.md` ya da `movement-core.md`'ye kısa "esneme" bölümü.
- Rapor: kullanılan başlangıç değerleri; kullanıcıdan gamepad testi istenir.

### KH2: gamepad testi

Zıplama, duvar zıplaması, hyper/super, launch pad, yüksekten iniş, hızlı düşüş, ters yerçekimi. Bakılacaklar: esneme ekranda (ortho ≥12) fark ediliyor mu; kollar ve ip gövdeden kopmuş gibi görünüyor mu; gözler yerinde mi. Değerler SO'dan oyun sırasında ayarlanır.

---

## 2. Dash ekran sarsıntısı (KH3, test KH5)

### Celeste

`DashCoroutine` içinde, donma bittikten sonra:

```
level.Displacement.AddBurst(Center, .4f, 8, 64, .5f, Ease.QuadOut, Ease.QuadOut);
Input.Rumble(RumbleStrength.Strong, RumbleLength.Medium);
SceneAs<Level>().DirectionalShake(DashDir, .2f);
```

Yani dash yönünde 0.2 sn sarsıntı, güçlü titreşim ve oyuncunun etrafında bir dalga (displacement). Celeste yay sekmelerinde de yön sarsıntısı yapıyor (`SuperBounce`, `SideBounce`: 0.1 sn).

### Bizde

- Titreşim zaten var: `DashState.EnterState` (satır ~85) `HapticManager.Instance.Vibrate(_context.VibrationSettings.Dash)`.
- **Düzeltme (uygulama, 2026-12-13):** sarsıntı aslında vardı: `DashState.EnterState` → `NotifyImpact` → `OnHighImpact` → `CameraController.TriggerShake`, güç `DashImpactMultiplier` (asset 0.5), ama donmadan önceki yönle. İkinci bir sarsıntı eklenmedi; var olan, yönün okunduğu yere taşındı ve gücü korundu (`DashShakeImpulse` alanı açılmadı).
- ~~Sarsıntı yok.~~ `CameraController.ShakeImpulse(Vector3 velocity)` (satır ~521) Cinemachine impulse üretiyor; bugün yalnızca ölüm ve peri kavanozu kullanıyor.
- Dalga (displacement) yok. Bu planın dışında; ileride bir shader işi.

### Kod

- `ShakeImpulse(dashDirection × DashShakeImpulse)` çağrısı, yön **donma bittikten sonra okunduğu yerde** yapılır (`DashState.ReadDirectionAfterFreeze`, satır ~120). Yön o anda kesinleşir.
- `DashShakeImpulse` (başlangıç 0.25; ölüm 0.35 civarında olduğu için daha hafif) yeni bir alan. Sarsıntı kamera ile ilgili olduğu için `PlayerStatsSO` yerine ölümün kullandığı desene uygun bir ayar SO'sunda durur; uygulayan kişi `DeathBurstSettingsSO.shakeForce`'a bakıp aynı yere koyar.
- Ters yerçekiminde yön dünya uzayında, ayrı işlem gerekmez.

**Bitti ölçütü:** compile temiz; bir dash = bir sarsıntı; hyper/super/wallbounce'ta dash iptal edilince ikinci sarsıntı yok. Kullanıcıya başlangıç değeri söylenir.

---

## 3. Dash hakkı dönüşünde parlama (KH4, test KH5)

### Celeste

`UpdateHair`: dash sayısı değiştiyse ve hak varsa saç **0.12 sn beyaz** olur (`FlashHairColor = Color.White`, `hairFlashTimer = .12f`). `RefillDash`'te ses ya da titreşim yok. Hak bitince saç `UsedHairColor`'a `6 × dt` hızla kayar.

### Bizde

- Hak bitince: `PlayerColorController.SetDashExhausted()` taç rengini değiştiriyor.
- Hak dönünce: `PlayerController.RefillDashOnGround()` (satır ~570) ve `RefillOnLand()` (satır ~595) yalnızca rengi sıfırlıyor (`ResetBodyColor` / `ResetAllColors`). Parlama yok.
- Hazır araç: `PlayerColorController.FlashOnce(Color, amount, seconds)` (satır ~108). Peri hakkı onayı bunu kullanıyor.

### Kod

- `PlayerController`'da tek bir nokta: `HasDashCharge` **false'tan true'ya döndüğünde** `ColorController.FlashOnce(white, amount, 0.12)`. Bunun için en kolay yol `ResetDash()`: önceki değer false ise parlat. Böylece yerde yenileme, iniş yenilemesi, hyper yenilemesi ve ileride kristal/kavanoz yenilemesi aynı yerden geçer.
- Zaten hakkı varken yenileme (`HasDashCharge` true kalıyorsa) parlamaz.
- Değerler (`RefillFlashColor`, `RefillFlashAmount`, `RefillFlashSeconds = 0.12`) `PlayerColorController`'ın kullandığı renk ayarlarının yanında durur.
- Ses ve titreşim **yok** (kullanıcı kararı 2026-12-13; Celeste'te de yok). Yalnızca parlama.
- Hayalet: `DashExhaustedShown` hayalete gönderiliyor. Parlama kayda girmez, bu planın dışında.

**Bitti ölçütü:** compile temiz; EditMode yeşil; dash → yere iniş = bir parlama; yerde dururken (hak zaten varken) parlama yok.

### KH5: gamepad testi (KH3 + KH4)

Dash ard arda, hyper, wavedash, dash-iniş-dash zinciri. Sarsıntı rahatsız ediyor mu, okunuyor mu? Parlama "hak geri geldi"yi bakmadan hissettiriyor mu?

---

## 4. Çömelme (KH6, test KH7)

### Celeste (`NormalUpdate`, `Ducking`)

- **Girme:** yerde, `MoveY == 1` (aşağı) ve `Speed.Y >= 0` → `Ducking = true`, ölçek 1.4, 0.6.
- **Çıkma:** yerde ve aşağı bırakılınca, üstte yer varsa (`CanUnDuck`) → `Ducking = false`, ölçek 0.8, 1.2. Yer yoksa yanlara `DuckCorrectCheck` piksel kadar bakar ve kalkabileceği yöne `DuckCorrectSlide` hızıyla kayar.
- **Yerde çömelikken:** `Speed.X = Approach(Speed.X, 0, DuckFriction × dt)`, `DuckFriction = 500` (koşu ivmesinin yarısı). Yürünmez, kayarak durulur.
- **Havada:** düşmeye başlayınca ve kalkabiliyorsa kendiliğinden kalkar ("Falling unducking").
- **Kutu:** normal 8×11 px, çömelik 8×6 px (boy ~%55). Üst kenar iner, alt kenar (ayak) sabit kalır.
- **Super ve hyper:** `SuperJump` zıplama anında `Ducking`'e bakar. Çömelikse yatay ×1.25, dikey ×0.5 (hyper), değilse super. Çapraz aşağı dash yerde karakteri kendiliğinden çömeltir; hyper'ın çömelme değerlerini kullanması bu yüzden. **Bizim `DashState.TryHyper`/`TrySuper` ayrımı bugün de buna denk; KH6 bunu değiştirmez.**
- **Demo dash** (çömelikken yatay dash, küçük kutu korunur) ayrı bir iş: KH9, Someday.

`DuckCorrectCheck` ve `DuckCorrectSlide` değerlerini ve çömelikken zıplamanın kesin davranışını uygulamadan önce `Player.cs`'ten oku; bu belge onları doğrulamadı.

### Bizde nasıl olacak

| Konu | Karar |
|---|---|
| Tuş | Sol stick aşağı, `MoveY` eşiği koşunun dijital eşiğiyle aynı (0.3; bkz. hareket planı §3.1). Havada aşağı hızlı düşüş olarak kalır, çakışma yok |
| Kutu | `BoxCollider2D` boyu `DuckHeightRatio` (başlangıç 0.55) ile çarpılır, ayak sabit kalacak şekilde `offset` kaydırılır. Ters yerçekiminde "ayak" yerçekimi tarafıdır (`GravitySign`) |
| Kalkma | Üstte yer yoksa kalkılmaz; Celeste'teki yana kayma düzeltmesi var |
| Yerde hareket | Çömelikken `MoveX` yok sayılır, hız `DuckFriction`'la söner |
| Görsel | KH1'in `PlayerSquash.Squash`'ı: girişte 1.4, 0.6; kalkışta 0.8, 1.2. Çömelik kalırken gövde sprite'ı ayrıca basık durmalı (esneme 1'e döner). **Karar (2026-12-13): basık taban duruş.** `Squash` objesine çömelikken kalıcı bir taban ölçeği (`DuckPose`, başlangıç 1.15, 0.6) uygulanır; esneme bu tabanın üstüne çarpılır ve tabana döner. Animasyonu kullanıcı sonra yapacak; o gelince `DuckPose` 1, 1 yapılır, kod değişmez |
| Kanca, dash, zıplama | Çömelikken hepsi çalışır. Zıplama: kalkabiliyorsa kalkıp normal zıplar; kalkamıyorsa çömelik zıplar (Celeste'teki davranışı kaynaktan doğrula) |
| Yerden ayrılma | Çömelik düşerse ve kalkabiliyorsa kendiliğinden kalkar |
| Hayalet | Çömelme durumu `GhostRecording`/`SnapshotBuilder`'a girmezse hayalet çömelmez → KH8 |

### Etkilenen yerler (uygulamadan önce oku)

- `KinematicPhysicsHandler`: `_boxCollider.bounds.size` ve `offset`'i her adımda okuyor (satır ~144, ~166, ~196), boyut değişimine hazır görünüyor. Köşe düzeltmesi ve `CornerCorrectionMath` boyutu kullanıyor mu, kontrol et.
- Kanca bağlantı noktası ve `NodeDetector` gövde merkezini kullanıyorsa, çömelince bu merkez kayar. Bilerek seç: kol omzu sabit mi kalsın, inmeli mi?
- `docs/bozulmamali-davranislar.md`: yeni "Çömelme" bölümü (girme, çıkma, tavan altında kalkmama, kutu boyu, havada kendiliğinden kalkma) ve karşılık gelen PlayMode testleri `Assets/Tests/PlayMode/`'a. Testleri kullanıcı onaylar (CLAUDE.md kural 3).
- Ulaşım yolları (RP): çömelme yeni bir hareket değil; ölçümler yeniden alınmaz.
- `docs/systems/movement-core.md`: "Çömelme" bölümü ve "Son kod doğrulaması" tarihi.
- `PlayerStatsSO`: `DuckHeightRatio`, `DuckFriction` (Celeste 500 px/sn² → RTG ölçeğinde `Px(500)`), `DuckCorrectCheck`, `DuckCorrectSlide`; `CelesteReference`'a Celeste sabitleri.

### Bitti ölçütü

- Compile temiz, EditMode yeşil, **tam PlayMode paketi yeşil** (oyuncu kodu, CLAUDE.md kural 1).
- Yeni PlayMode testleri: tavan altında çömelik kalma, kalkınca kutunun geri gelmesi, havada kendiliğinden kalkma.
- Belgeler güncellendi (yukarıdaki üç dosya).

### KH7: gamepad testi

Düz zeminde çömel-kalk; koşarken çömel (kayarak durma); alçak geçide çömelerek girip altında kalma, çıkınca kalkma; çömelikken zıplama, dash, kanca; ters yerçekimi. Hızlı düşüşle karışıyor mu (yere inerken aşağı basılı tutmak çömeltir, Celeste'te de böyle)?

---

## 5. Hayalet ölçek ve çömelme kaydı (KH8)

Kendine karşı yarış hayaleti ve MP rakibi aynı `GhostView`'u kullanıyor (HG planı). Esneme ölçeği ve çömelme durumu `SnapshotBuilder`/`GhostRecording`'e girmezse hayalet ne esner ne çömelir. `Squash` objesinin ölçeği her kayıt karesinde yazılır, `GhostView` aynı hiyerarşide uygular. MP mesaj biçimi (`RaceMessageCodec`) değişirse sürüm uyumuna dikkat. KH1 ve KH6'dan sonra.

**Uygulama (2026-12-13):** ayrı çömelme bayrağı yok, ölçek duruşu da taşıyor. Ölçek yalnız 1'den farklıyken yazılır; protokol 11, kayıt sürüm 3 (eski kayıtlar okunur). Eski sürümle MP bağlanmaz.

---

## 6. Kararlar ve açık sorular

Kararlar (2026-12-13): kanca bırakışı esner (§1); çömelik duruş şimdilik basık taban ölçek, animasyonu kullanıcı sonra yapar (§4); hak dönüşünde ses ve titreşim yok (§3).

Açık kalan:

1. Ekran dalgası (Celeste `Displacement.AddBurst`): ayrı bir shader işi, şimdilik yok.

## 7. Someday

- **KH9: Demo dash.** Çömelikken yatay dash, küçük kutu dash boyunca korunur (Celeste `DashBegin`'deki "Dash corner correction": yerde ve önü çömelik kutuya açıksa `Ducking = true`). KH6'dan sonra.
- **Ultra.** Çapraz aşağı dash ile yere inince yatay hız ×1.2. Bu belge doğrulamadı; uygulamadan önce `Player.cs`'ten oku.
- **Yönlü dikenler.** Celeste Classic'te doğrulandı (diken, hız dikene doğruysa ya da sıfırsa öldürür). Asıl Celeste'te `Spikes.cs` yayımlanmadığı için doğrulanmadı. Bizde `SpikePath` parça normallerini biliyor (`SpikePathTypes.Normal`). `DeathZone.OnTriggerEnter2D` tek sefer çalıştığı için kontrol `OnTriggerStay2D`'ye taşınmalı. Kanca hızlarıyla tasarlanmamış kestirmeler açabilir; tasarım kararı.
