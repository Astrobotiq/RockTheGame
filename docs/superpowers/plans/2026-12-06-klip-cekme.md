# Klip çekme düzeni — uygulama planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Gamepad'den (Select+Y / Select+B) OBS'e "son 30 saniyeyi kaydet" ve "kaydı başlat/bitir" komutu veren, ayrıca oyuncuyu ortalayan 9:16 dikey kamerayı Display 2'ye çizen, yalnızca Editör'de çalışan bir geliştirici aracı.

**Architecture:** Kayıt OBS'te (replay buffer + kayıt, NVENC). Unity tarafı: obs-websocket v5 istemcisi + gamepad kombinasyonu + titreşim geri bildirimi (`ClipCaptureTrigger`), ve ayrı bir `Camera` (`VerticalClipCamera`) + kameraya özel CRT Volume. Hepsi `#if UNITY_EDITOR`, bir Editör menüsüyle açılır, çalışma anında yaratılır; sahne dosyalarına dokunulmaz.

**Tech Stack:** Unity 6000.3.10f1, URP Render Graph, Input System 1.18, Cinemachine 3.1.6, UniTask, OBS 30+ (obs-websocket v5 dahili), Aitum Vertical (deneme sonucuna bağlı).

**Spec:** [`docs/superpowers/specs/2026-12-06-klip-cekme-design.md`](../specs/2026-12-06-klip-cekme-design.md)

## Global Constraints

- Bütün kod `#if UNITY_EDITOR` içinde; derlenmiş oyunda hiçbir parça yok.
- Kombinasyon: **Select basılıyken Y (`<Gamepad>/buttonNorth`)** = `SaveReplayBuffer`; **Select basılıyken B (`<Gamepad>/buttonEast`)** = kayıt başlat/bitir. Select = `<Gamepad>/select`.
- `PlayerControls.inputactions` ve oyuncu girdi kodu değişmez; tuşlar ayrı `InputAction`'larla dinlenir (`LobbyScreen.cs:143-149` gibi).
- Kayıt anında ekrana hiçbir şey çizilmez. Geri bildirim yalnızca titreşim: kaydet = 1 vuruş, başlat = 2 kısa vuruş, bitir = 1 uzun vuruş, hata = 3 hızlı vuruş + `Debug.LogWarning`.
- OBS adresi varsayılan `ws://127.0.0.1:4455`; şifre `EditorPrefs`'te, **repoya girmez**.
- Menü yolu `Rock The Game/Klip/Klip tetiği` (aç/kapa, varsayılan kapalı, `EditorPrefs`).
- Dikey kamera: Display 2 (`targetDisplay = 1`), 9:16, oyuncuyu ortalar (öne bakış yok), başlangıç ortho 16, HUD yok, hit sarsıntısı var.
- Dikey CRT pikseli yataydakiyle aynı en-boy oranında ve dünyada aynı boyda.
- Ana kameranın görüntüsü CRT değişikliğinden sonra birebir aynı kalmalı.
- Editör kullanıcının canlı oturumu: **Play Mode'a girip çıkmadan ya da sahne/prefab kaydetmeden önce kullanıcıya sor.**
- Yeni tunable'lar SO'da (`ClipCaptureSettingsSO`); async işler UniTask.
- Yorumlar Türkçe (çevredeki dosyalar gibi).

## Review Focus

1. **OBS kapalı / şifre yanlış / replay buffer başlatılmamış:** kombinasyona basınca oyun takılmaz, hata titreşimi + Console'da ne yapılacağını söyleyen uyarı. → Task 2'de `ObsRequestResult` hata yolu testi.
2. **Kombinasyon basılı tutulursa** tek komut gider (tekrar tetiklenmez); Y'ye önce basıp sonra Select'e basmak tetiklemez (yanlışlıkla kayıt). → Task 2'de `ClipComboDetector` testleri.
3. **Play Mode'dan çıkışta** WebSocket kapanır, dikey kamera ve Volume yok edilir, sonraki Play Mode'da çift kamera/çift bağlantı olmaz. → Task 2 ve Task 4'te manuel adım.
4. **Kamera zoom değişince** (oda 8 `cameraSize` 14.08, çerçeve bölgeleri) dikey CRT pikseli yine ana kameranınkiyle aynı boyda. → Task 4'te `VerticalCrtMath` testi farklı ortho değerleriyle.
5. **Multiplayer / oyuncu yokken** (lobi, oyuncu henüz doğmamış, ölüm-respawn): dikey kamera hata atmaz, son bilinen konumda bekler; respawn'da yeni konuma kesme ile atlar. → Task 4'te manuel adım.

---

### Task 1 (KC1): Deneme — OBS'ten neler tetiklenebiliyor, ikinci Game view maliyeti

Kod repoya girmez (geçici script scratchpad'de ya da Editör'de silinir). Çıktı: `docs/klip-cekme-deneme.md`.

- [ ] **Step 1:** OBS'te Tools → WebSocket Server Settings: açık, port 4455, şifre ayarlı. `GetVersion` isteğiyle bağlantıyı doğrula (geçici bir Unity Editor script ya da `websocat`/Python ile; makineye bir şey kurmadan önce kullanıcıya sor).
- [ ] **Step 2:** Aitum Vertical'ı kullanıcı kurar (sen kurma; adres: obsproject.com eklenti sayfası). `CallVendorRequest` ile vendor adı `aitum-vertical-canvas` üzerinden replay buffer kaydetme ve kayıt başlat/durdur isteklerinin var olup olmadığını dene; eklentinin belgelerindeki istek adlarını yaz.
- [ ] **Step 3:** Kullanıcıya sorup Play Mode'a gir. İkinci Game view aç, Display 2, 9:16. Geçici bir kamera ile (`targetDisplay = 1`) çizdir. OBS'te iki pencereyi yakala, replay buffer açık. Profiler ya da `Stats` ile kare hızını ölç: Display 2'siz / Display 2'li / Display 2 + OBS.
- [ ] **Step 4:** `docs/klip-cekme-deneme.md`'ye yaz: istek adları ve çalışıp çalışmadığı, üç ölçüm, Display 2'nin URP + CRT ile doğru çizilip çizilmediği (ekran görüntüsü). **Dur ve kullanıcıya iki yolu sor:** (A) Aitum çalışıyor → Task 5 Aitum yoluyla; (B) çalışmıyor → yan yana tek kanvas + ffmpeg bölme (ffmpeg kurulumu ve elle/otomatik bölme kararı da kullanıcının).

---

### Task 2 (KC2): OBS istemcisi + gamepad kombinasyonu + titreşim

**Files:**
- Create: `Assets/Scripts/New-Scripts/Dev/Clip/ObsWebSocketClient.cs` — v5 bağlantı, Hello/Identify, istek/yanıt eşleme
- Create: `Assets/Scripts/New-Scripts/Dev/Clip/ObsAuth.cs` — saf kimlik doğrulama hesabı
- Create: `Assets/Scripts/New-Scripts/Dev/Clip/ClipComboDetector.cs` — saf kombinasyon mantığı
- Create: `Assets/Scripts/New-Scripts/Dev/Clip/ClipCaptureTrigger.cs` — MonoBehaviour: InputAction'lar, istemci, titreşim
- Create: `Assets/Scripts/New-Scripts/Dev/Clip/ClipCaptureSettingsSO.cs` + asset `Assets/SO/Dev/ClipCaptureSettings.asset` (4 `RumbleProfile`, OBS adresi)
- Create: `Assets/Scripts/New-Scripts/Editor/ClipCaptureMenu.cs` — menü, `EditorPrefs`, şifre alanı (küçük `EditorWindow` ya da `EditorInputDialog`), `[InitializeOnLoad]` + `playModeStateChanged` ile çalışma anında `ClipCaptureTrigger` yaratma
- Test: `Assets/Tests/EditMode/ObsAuthTests.cs`, `Assets/Tests/EditMode/ClipComboDetectorTests.cs`

**Interfaces:**
- Produces: `static string ObsAuth.Compute(string password, string salt, string challenge)`
- Produces: `enum ClipCommand { None, SaveReplay, ToggleRecord }`; `ClipComboDetector.Update(bool selectHeld, bool northPressedThisFrame, bool eastPressedThisFrame) -> ClipCommand`
- Produces: `UniTask<ObsRequestResult> ObsWebSocketClient.SendAsync(string requestType, object data = null)`; `readonly struct ObsRequestResult { bool Ok; int Code; string Comment; string ResponseJson; }`; `UniTask<bool> ConnectAsync(string url, string password, CancellationToken ct)`
- Produces: `ClipCaptureTrigger.OnCommand` (Task 5'in dikey kanvas isteklerini eklemesi için tek giriş noktası): `UniTask HandleAsync(ClipCommand cmd)`

- [ ] **Step 1: Failing tests**

```csharp
[Test] public void Compute_MatchesObsV5Algorithm() =>
    Assert.AreEqual("1Ct943GAT+6YQUUX47Ia/ncufilbe6+oD6lY+5kaCu4=",
        ObsAuth.Compute("supersecretpassword",
            "lM1GncleQOaCu9lT1yeUZhFYnqhsLLP1G5lAGo3ixaI=",
            "+IxH4CnCiqpX1rM9scsNynZzbOe4KhDeYcTNS3PDaeY="));
```
(Değer Python'la hesaplandı: `b64(sha256(b64(sha256(pw+salt)) + challenge))`.)

`ClipComboDetectorTests`: `SelectHeld_NorthPressed_ReturnsSaveReplay`; `SelectHeld_EastPressed_ReturnsToggleRecord`; `SelectNotHeld_NorthPressed_ReturnsNone`; `NorthPressedThenSelect_ReturnsNone` (Y basılıyken Select'e basmak tetiklemez, çünkü "pressedThisFrame" Select'ten önceydi); `HoldingCombo_SecondFrame_ReturnsNone`.

- [ ] **Step 2:** `unity command run_tests --mode EditMode --filter ObsAuthTests` ve `ClipComboDetectorTests` → FAIL (tip yok).
- [ ] **Step 3:** `ObsAuth`, `ClipComboDetector` yaz. İstemci: önce hazır kütüphane (`obs-websocket-dotnet`) Unity'de çalışıyor mu bak (NuGet DLL + Newtonsoft bağımlılığı; proje `com.unity.nuget.newtonsoft-json` içeriyor mu kontrol et). Ağırsa ya da uyumsuzsa `System.Net.WebSockets.ClientWebSocket` + `JsonUtility`/Newtonsoft ile küçük istemci (op 0 Hello → op 1 Identify `rpcVersion 1` → op 2 Identified; op 6 Request / op 7 RequestResponse, `requestId` Guid). Seçimi commit mesajında gerekçelendir. Yeni asmdef referansı gerekirse `RockTheGame.Runtime.asmdef`'e ekle.
- [ ] **Step 4:** Testler PASS; `unity command recompile` temiz.
- [ ] **Step 5:** `ClipCaptureTrigger`: `select`, `buttonNorth`, `buttonEast` için üç `InputAction`; komut gelince `SaveReplayBuffer` / `ToggleRecord` gönder, yanıta göre titreşim (`HapticManager.Instance.Vibrate`). `ToggleRecord` yanıtındaki `outputActive`'e göre başlat (2 kısa) / bitir (1 uzun). Bağlantı yoksa bir kez yeniden bağlanmayı dene, olmazsa hata titreşimi + `"OBS'e bağlanılamadı: OBS açık mı, WebSocket Server açık mı, şifre doğru mu? (Rock The Game/Klip)"`. `501`/`604` (replay buffer kapalı) için `"OBS'te Replay Buffer başlatılmamış."`. Play Mode çıkışında bağlantıyı kapat.
- [ ] **Step 6:** Rumble değerleri (başlangıç, his kullanıcının): kaydet 0.12 sn sabit 0.6; başlat 2×0.06 sn 0.5, arada 0.08 sn; bitir 0.35 sn 0.5; hata 3×0.05 sn 0.8, arada 0.05 sn. Çok vuruşlu profiller tek eğride (`AnimationCurve` basamaklı) ya da UniTask ile ardışık `Vibrate`.
- [ ] **Step 7:** Kullanıcıya sorup Play Mode'da dene: OBS kapalıyken Select+Y → uyarı, oyun akıyor; OBS açık + replay buffer → klasöre dosya düşüyor; Select+B iki kez → kayıt dosyası. Play Mode'dan çık-gir → Console'da çift bağlantı yok.
- [ ] **Step 8: Commit** `feat(clip): gamepad kombinasyonuyla OBS replay/kayıt tetiği (KC2)`

---

### Task 3 (KC3): Tetik gamepad testi #test (kullanıcı)

Kullanıcı yapar: Select+Y ve Select+B oynanış sırasında rahat mı, yanlışlıkla tetikleniyor mu, titreşimler ayırt ediliyor mu, klipte gösterge yok mu. Notlar `docs/feel-notlari.md`.

---

### Task 4 (KC4): CRT'yi kameranın Volume yığınından oku

**Files:**
- Modify: `Assets/Scripts/CRTEffect/CrtRenderPass.cs:58-62` — `VolumeManager.instance.stack` yerine `cameraData` üzerinden kameranın yığını (URP 17: `cameraData.camera.GetUniversalAdditionalCameraData().volumeStack`, null ise global yığın)

- [ ] **Step 1:** Kullanıcıya sorup Play Mode'a gir, değişiklikten **önce** oda 1 ve oda 8'de `capture_game_view --source screen` ekran görüntüleri al (scratchpad).
- [ ] **Step 2:** Değişikliği yap, derle.
- [ ] **Step 3:** Aynı yerlerden **sonra** görüntüleri al; piksel farkı (Python, `-I`) sıfır ya da yalnızca `_CrtTime` gürültüsü. Fark varsa dur ve raporla.
- [ ] **Step 4: Commit** `refactor(crt): değerleri kameranın kendi Volume yığınından oku (KC4)` — gerekçe: dikey klip kamerası ayrı piksel çözünürlüğü kullanacak.

---

### Task 5 (KC5): Dikey kamera

**Files:**
- Create: `Assets/Scripts/New-Scripts/Dev/Clip/VerticalCrtMath.cs` — saf hesap
- Create: `Assets/Scripts/New-Scripts/Dev/Clip/VerticalClipCamera.cs`
- Modify: `ClipCaptureSettingsSO.cs` — `verticalOrtho = 16`, `followSmoothTime = 0.15f`
- Modify: `Assets/Scripts/New-Scripts/Editor/ClipCaptureMenu.cs` — tetikle birlikte dikey kamerayı da yarat
- Test: `Assets/Tests/EditMode/VerticalCrtMathTests.cs`

**Interfaces:**
- Consumes: KC4'ün kamera yığını desteği
- Produces: `static Vector2 VerticalCrtMath.PixelResolution(Vector2 mainRes, float mainOrtho, float mainAspect, float vertOrtho, float vertAspect)` — formül: `x = mainRes.x * (2*vertOrtho*vertAspect) / (2*mainOrtho*mainAspect)`, `y = mainRes.y * vertOrtho / mainOrtho`

- [ ] **Step 1: Failing tests**

```csharp
[Test] public void Ortho12To16_480x360() {
    var r = VerticalCrtMath.PixelResolution(new Vector2(480,360), 12f, 16f/9f, 16f, 9f/16f);
    Assert.AreEqual(202.5f, r.x, 0.01f); Assert.AreEqual(480f, r.y, 0.01f); }
[Test] public void MainZoomedOut_VerticalPixelsShrinkInCount() {   // oda 8: 14.08
    var r = VerticalCrtMath.PixelResolution(new Vector2(480,360), 14.08f, 16f/9f, 16f, 9f/16f);
    Assert.AreEqual(172.6f, r.x, 0.1f); Assert.AreEqual(409.1f, r.y, 0.1f); }
```

- [ ] **Step 2:** FAIL → **Step 3:** yaz → **Step 4:** PASS.
- [ ] **Step 5:** `VerticalClipCamera`: `Camera` (ortho, `targetDisplay = 1`, 9:16 `rect` değil, Display 2 Game view'i 9:16'ya ayarlanır), `UniversalAdditionalCameraData.volumeLayerMask` = yeni katman `ClipVertical` (Tags & Layers'a ekle; ana kamera bu katmanı görmesin). Aynı katmanda bir global `Volume`, profili çalışma anında ana profilin kopyası; `pixelResolution` her `LateUpdate`'te `VerticalCrtMath`'ten (ana kameranın canlı ortho'su ve aspect'i). Takip: yerel oyuncu `PlayerController` konumuna `Vector3.SmoothDamp`; oyuncu yoksa yerinde kal; ışınlama/respawn gibi tek karede > 8 birim sıçramada kesme. Oda sınırına kenetle (`Room.RoomBounds`, `CameraController.ClampFollowTargetToBounds`'a bak, yeniden kullanılabiliyorsa onu kullan).
- [ ] **Step 6:** Arka plan: Main Camera'nın çocuğu olan arka plan shader objesini dikey kamerada nasıl gösterileceğini incele (kopya çocuk ya da kamera-göreli shader); oda geçişinde ve ölümde doğru mu kontrol et. Sarsıntı: `CinemachineImpulseListener` eşdeğeri — dikey kamera Cinemachine dışında olduğundan `CinemachineImpulseManager.Instance.GetImpulseAt` ile konum ofseti ekle.
- [ ] **Step 7:** Kullanıcıya sorup Play Mode: Display 2 Game view'de oda 1, 4 (dikey boşluk), 8 ekran görüntüleri, ortho 14 / 16 / 18 üçlüsü (scratchpad'e, yolları kullanıcıya ver). Play Mode çıkışında kamera, Volume ve profil kopyası yok ediliyor mu.
- [ ] **Step 8: Commit** `feat(clip): oyuncuyu ortalayan 9:16 dikey klip kamerası (KC5)`

---

### Task 6 (KC6): OBS düzeni ve rehber (KC1 kararına göre)

**Files:**
- Create: `docs/systems/klip-cekme.md` (+ `docs/systems/README.md`'ye satır)
- Modify (yalnızca A yolu): `ClipCaptureTrigger.HandleAsync` — dikey kanvas için `CallVendorRequest` (`aitum-vertical-canvas`, KC1'de bulunan istek adları); yatay ve dikey isteklerden biri başarısızsa hata titreşimi.

- [ ] **Step 1:** Rehber: OBS WebSocket açma, şifreyi `Rock The Game/Klip` menüsüne girme; yatay sahne (Game view'i ayrı pencere, Window Capture, toolbar kırp, 1920×1080); dikey (Display 2 Game view, 9:16, Aitum dikey kanvas 1080×1920 ya da B yolunda yan yana düzen); replay buffer 30 sn iki kanvasta; NVENC; ses = masaüstü sesi, mikrofon kapalı; kayıt klasörü `Videos\RockTheGame-Klipler`; kombinasyonlar ve titreşim anlamları; sık hatalar (Console mesajları).
- [ ] **Step 2:** A yolunda vendor isteklerini ekle, derle, KC2'nin Play Mode denemesini tekrarla: tek kombinasyon iki dosya üretiyor.
- [ ] **Step 3: Commit** `docs(clip): OBS kurulum rehberi + dikey kanvas tetiği (KC6)`

---

### Task 7 (KC7): Dikey kadraj seçimi ve uçtan uca klip testi #test (kullanıcı)

Kullanıcı: KC5 ekran görüntülerinden ortho seçer; rehberle OBS'i kurar; bir anlık ve bir planlı klip çeker; iki dosya aynı anı mı gösteriyor, dikeyde oyuncu kadrajda mı, kare hızı düştü mü, ses var mı. Notlar `docs/feel-notlari.md`; seçilen ortho `ClipCaptureSettings.asset`'e yazılır.
