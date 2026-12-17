# Klip çekme düzeni

*Tasarım: `docs/superpowers/specs/2026-12-06-klip-cekme-design.md`, plan: `docs/superpowers/plans/2026-12-06-klip-cekme.md`, deneme: `docs/klip-cekme-deneme.md`. Son kod doğrulaması: 2026-12-17 (KC1, KC2, KC4, KC5 Edit Mode'da; OBS ve Play Mode ile uçtan uca deneme henüz yok, KC3/KC7).*

Yalnızca **Editör** aracı (`#if UNITY_EDITOR`): derlenmiş oyunda yok. Kayıt OBS'te yapılır (oyun yavaşlamaz), Unity gamepad tetiğini ve oyuncuyu ortalayan dikey kamerayı sağlar.

## Gamepad kombinasyonları

| Kombinasyon | OBS isteği | Titreşim |
|---|---|---|
| Select basılıyken **Y** | `SaveReplayBuffer` (son 30 sn) | 1 vuruş |
| Select basılıyken **B** | `ToggleRecord` | başladı: 2 kısa vuruş; bitti: 1 uzun vuruş |
| (hata) | — | 3 hızlı vuruş + Console'da `[Klip]` uyarısı |

Basılı tutmak tekrar göndermez; önce Y'ye sonra Select'e basmak tetiklemez. Ekrana hiçbir şey çizilmez (klibe girer). Tuşlar ayrı `InputAction`'larla dinlenir, `PlayerControls.inputactions` değişmedi. Titreşim değerleri `Assets/Vibration/ClipCaptureSettings.asset` (başlangıç değerleri, hissi kullanıcı seçer).

## Kurulum (B yolu: tek kanvas, yan yana)

KC1'de Aitum Vertical kurulu olmadığı için B seçildi. Aitum kurulup `CallVendorRequest` çalışırsa A yoluna geçilebilir; kod tarafında tek giriş noktası `ClipCaptureTrigger.HandleAsync`.

1. **OBS WebSocket:** Tools → WebSocket Server Settings: açık, port 4455, şifre ayarlı.
2. **Unity:** menü `Rock The Game/Klip/OBS şifresi...` (şifre `EditorPrefs`'te, repoya girmez), sonra `Rock The Game/Klip/Klip tetiği` işaretli olsun (varsayılan kapalı). Play Mode'a girince tetik ve dikey kamera çalışma anında yaratılır, çıkınca yok edilir.
3. **Yatay görüntü:** Game view (Display 1) ayrı pencerede; OBS'te Window Capture, toolbar şeridi kırpılır.
4. **Dikey görüntü:** ikinci Game view, **Display 2**, 9:16 sabit oran, ayrı pencere; OBS'te aynı kanvasta yatay görüntünün yanına Window Capture. Kanvas = yatay 1920×1080 + dikey 608×1080 yan yana (ör. 2528×1080) ya da kullanıcının seçtiği düzen.
5. **Replay Buffer:** 30 sn, Start Replay Buffer basılı. Tek replay buffer iki görüntüyü birlikte kaydeder, bu yüzden "iki format aynı an" otomatik.
6. **Encoder:** NVENC. **Ses:** masaüstü sesi, mikrofon kapalı. **Kayıt klasörü:** `Videos\RockTheGame-Klipler`.
7. **Bölme:** klip çıkınca yan yana dosya ffmpeg ile ikiye bölünür (ffmpeg kurulu değil; kurulum ve elle/otomatik bölme kullanıcının kararı).

## Dikey kamera

`VerticalClipCamera`: ayrı `Camera`, `targetDisplay = 1`, 9:16, ortho `ClipCaptureSettingsSO.verticalOrtho` (başlangıç 16; seçim KC7'de kullanıcıda). Oyuncuyu öne bakışsız ortalar (`SmoothDamp`, `followSmoothTime`), tek karede 8 birimden fazla sıçramada keser (ışınlama/respawn). Odaya kenetlemez (varsayım: komşu uyuyan odanın boşluğu arka plan shader'ıyla dolar). Arka plan: `LevelBackground` kopyası. Sarsıntı: `CinemachineImpulseManager` ofseti. HUD görünmez (Screen Space Overlay Display 1'e çizer).

**CRT:** kameraya özel global `Volume`, adsız **31. katmanda**; ana kameranın Volume maskesinden bu katman çıkarılır, Play bitince geri verilir (`ProjectSettings/TagManager` değişmez). Değerler ana kameranın canlı CRT'sinden kopyalanır, yalnız `pixelResolution` `VerticalCrtMath` ile yataydakiyle aynı dünya piksel boyuna çevrilir. URP varsayılan modda kameraya Volume yığını vermez, global yığını her kamera çizilmeden önce günceller; bu yüzden ana değer kendi `VolumeStack`'imizle hesaplanır. `CRTEffect` `Assembly-CSharp`'ta olduğundan `CrtFilterVolume` türü reflection ile bulunur. `CrtRenderPass` kameranın kendi yığınını (varsa) okur, yoksa global yığına düşer.

## Sık hatalar (Console `[Klip]`)

- `OBS'e bağlanılamadı`: OBS kapalı, WebSocket Server kapalı ya da şifre yanlış.
- `OBS'te Replay Buffer başlatılmamış`: OBS'te Start Replay Buffer.
- `OBS ... başarısız (kod N)`: OBS'in döndürdüğü kod ve yorum yazılır.
