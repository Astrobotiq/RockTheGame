# Klip çekme düzeni (tanıtım klipleri)

*2026-12-06. Durum: tasarım, onay bekliyor.*

## Niyet

Oyunu sosyal medyada (Instagram Reels, TikTok, YouTube Shorts, X, Bluesky, Reddit) tanıtmak için düzenli klip çıkarmak. Geliştirici oyunu gamepad ile oynarken iki şekilde klip alacak:

- **Anlık:** güzel bir an denk gelir; gamepad'den bir kombinasyonla **son ~30 saniye** kaydedilir.
- **Planlı:** bir sahneyi kafasında kurar; kaydı gamepad'den başlatır, bitirir.

Her klip **iki formatta** çıkar: yatay 16:9 (X, Bluesky, YouTube, Reddit) ve dikey 9:16 (Reels, TikTok, Shorts).

## Hedefler

- Gamepad'i bırakmadan kayıt: klavyeye uzanmak yok (oyun yalnızca gamepad'le oynanıyor).
- Dikey klipte oyuncu kadrajda kalır; yatay görüntünün ortasını kırpmak yetmez (kamera hıza göre öne baktığı için oyuncu ortada değil, CRT'de dikey kırpma ~200 px genişlik bırakır).
- Kayıt oyunu yavaşlatmaz (hissi bozmasın).
- Yatay ve dikey aynı anı kaydeder (aynı tuşa basınca ikisi birden).

## Hedef dışı

- Videoyu kurgulamak, müzik/yazı eklemek, platformlara yüklemek (planlayıcı araç ve kurgu programı işi).
- Oyuncunun (son kullanıcının) klip alması. Bu yalnızca geliştirici aracı.
- Yatay klipte HUD'u gizlemek (ileride istenirse ayrı iş).

## Anti-hedefler (çalışsa bile başarısız sayılır)

- Kayıt sırasında kare hızı düşer ya da oyun hissi değişir.
- Kayıt aracı oyunun normal derlemesine (release build) sızar ya da oyunculara görünür.
- Kayıt anında ekrana bir gösterge çizilir ve klibe girer.

## Yaklaşımlar

1. **Sadece OBS, kod yok.** Replay Buffer + Aitum Vertical ile ortadan kırpma. Hızlı ama dikeyde oyuncu kaçar, tetik klavyede.
2. **Her şey Unity içinde (Recorder).** Sürekli kayıt + son parçayı saklama + dikey kamera. OBS'in hazır yaptığını yeniden yazmak; iki sürekli kayıt Editör'de kare hızını düşürebilir.
3. **Karma: kaydı OBS yapar, Unity komut verir ve dikey kadrajı sağlar.** ← **Seçilen** (kullanıcı, 2026-12-06).

Neden 3: kayıt ve geriye dönük saklama, bu işi zaten yapan ve ekran kartıyla kodlayan OBS'te kalıyor (oyun yavaşlamaz). Unity tarafı yalnızca gamepad tetiği ve oyuncuyu ortalayan dikey kamera.

## Mevcut durum (2026-12-06)

- OBS kurulu (`C:\Program Files\obs-studio`), **obs-websocket** dahil. Aitum Vertical eklentisi kurulu değil.
- `com.unity.recorder` 5.1.8 kurulu (bu tasarımda kullanılmıyor).
- CRT: `CrtRendererFeature` aynı renderer'ı kullanan **her kameraya** uygulanır. Piksel çözünürlüğü global `CrtFilterVolume.pixelResolution`'dan gelir (sabit bir `Vector2`, 4:3/16:9'a göre ayarlı). 9:16 bir kamerada aynı değer **dikdörtgen (uzun) piksel** verir.
- Oyun kamerası: Cinemachine + `CameraController`, ortho ≥ 12, 16:9.
- Gamepad'de kullanılmayan tuşlar: `select` (back/view), `buttonNorth`, `buttonEast`, stick basma. `start` = pause.
- Windows grafik API sırası: D3D12, sonra D3D11.
- Titreşim: `HapticManager.Instance.Vibrate(RumbleProfile)`.

## Tasarım

### 1. Gamepad tetiği (Unity, `ClipCaptureTrigger`)

- **Select basılıyken Y (`buttonNorth`)** → anlık: OBS'e "son 30 saniyeyi kaydet".
- **Select basılıyken B (`buttonEast`)** → planlı: kayıt yoksa başlat, varsa bitir.
- Select tek başına hiçbir şey yapmaz. Select, Y ve B oynanışta hiçbir eyleme bağlı değil (yalnızca `LobbyScreen` ve `PauseMenuPanel` B/Y'yi menü içinde kullanıyor), bu yüzden oyuncu girdi koduna dokunulmaz. *(Kullanıcı seçti, 2026-12-06. LB/RB elendi: oyuncu onları duvara tutunmak için basılı tutuyor, `NormalState.cs:253`.)*
- Tuşlar ayrı `InputAction`'larla dinlenir (`LobbyScreen`'deki gibi); `PlayerControls.inputactions` değişmez.
- Geri bildirim: ekrana hiçbir şey çizilmez (klibe girer). Bunun yerine **kısa bir titreşim**: kaydetme için bir vuruş, kayıt başlat için iki kısa vuruş, bitir için bir uzun vuruş. Yeni bir `RumbleProfile` / küçük bir ayar SO'su; mevcut `*VibrationSettingsSO` düzenine uyar. Hata (OBS kapalı, bağlanamadı) olursa üç hızlı vuruş + Console uyarısı.
- Bağlantı: OBS'in yerel WebSocket'i (`ws://127.0.0.1:4455`, şifre geliştiricinin makinesinde, **repoya girmez**: EditorPrefs veya repo dışı yerel dosya). Gerekli istekler: `SaveReplayBuffer`, `ToggleRecord` (ya da `StartRecord`/`StopRecord`), ve dikey kanvas için Aitum Vertical'ın kendi istekleri (aşağıda).
- **Yalnızca Editör** (`#if UNITY_EDITOR`); derlenmiş oyunda hiç yok. Bütün OBS düzeni Editör'ün Game view pencerelerine dayandığı için build desteği (Display 2'yi etkinleştirme, ikinci pencere, build içi açma kapama) gereksiz karmaşa olurdu. *(Benim kararım.)* Bir Editör menüsünden açılıp kapatılır (ör. `Rock The Game/Klip/Klip tetiği`), varsayılan kapalı.
- Multiplayer'da yalnızca yerel oyuncunun gamepad'i dinlenir.

### 2. Dikey kamera (Unity, `VerticalClipCamera`)

- Ayrı bir `Camera`, **Display 2**'ye çizer, 9:16. Klip tetiğiyle birlikte açılır, kapalıyken yok (performans maliyeti sıfır).
- Oyuncuyu ortalar: yerel oyuncunun konumunu yumuşak takip eder (`CameraController`'ın öne bakışını kullanmaz; dikeyde oyuncu ortada daha iyi okunur). Oda sınırına kenetlenip kenetlenmeyeceği builder'a kalmış; tercih: kenetlenir, ama uyuyan komşu odanın boş alanı görünmesin.
- Ortho boyu: dikey görüşte genişlik çok dar kalmasın diye yataydakinden büyük bir değer. Başlangıç önerisi ortho 16 (genişlik ≈ 18 birim). Bu bir görsel karar, kullanıcı ekran görüntüsünden seçer.
- CRT dikey kamerada da çalışır ve **piksel yataydakiyle aynı görünmeli: aynı en-boy oranında ve dünyada aynı boyda**. Bugün sahnenin profili (`Assets/Scenes/NewScene/Global Volume Profile.asset`) 480×360 kullanıyor; 16:9 ekranda bu pikseller kare değil, 4:3 oranında yatay dikdörtgen. Dikey kameranın `pixelResolution`'ı buna göre hesaplanır (ortho 16 / 12 oranı da hesaba katılır). `DefaultVolumeProfile.asset`'teki 320×240 sahnede ezildiği için hesaba katılmaz. *(Benim kararım: iki klip yan yana paylaşılınca aynı oyun gibi görünmeli.)*
- **Gerekli kod değişikliği:** `CrtRenderPass` değerleri global yığından okuyor (`VolumeManager.instance.stack`), kameranın kendi yığınından değil. Kameraya özel Volume ancak geçiş kameranın yığınını okursa (`cameraData.volumeStack` ya da eşdeğeri) çalışır. Bu, ortak CRT kodu (`Assets/Scripts/CRTEffect/`) değişikliğidir. Ana kameranın görüntüsü değişmemeli; değişiklikten önce ve sonra Play Mode ekran görüntüsüyle karşılaştırılır.
- Arka plan shader'ı (Main Camera'nın çocuğu) dikey kamerada da görünmeli; ya kopyalanır ya da dikey kamerayı takip edecek şekilde bağlanır. Builder kontrol eder.
- HUD dikey kamerada görünmez (Screen Space Overlay canvas Display 1'e çizer); dikey klip temiz kalır.
- Hit sarsıntısı dikey kamerada da olmalı (Cinemachine impulse dinleyicisi), çünkü vuruşun hissi klibin parçası.

### 3. OBS düzeni (kullanıcı kurar, builder rehber yazar)

- Yatay: Editör'de Game view (Display 1) ayrı bir pencereye alınır; OBS'te Window Capture + toolbar şeridi kırpılır. 1920×1080 kanvas.
- Dikey: ikinci bir Game view, Display 2, 9:16 sabit oran, ayrı pencere. **Aitum Vertical** eklentisinin dikey kanvasına Window Capture olarak eklenir; eklentinin kendi replay buffer'ı ve kaydı kullanılır.
- Ekran 1920 piksel yüksekliği göstermiyorsa dikey Game view küçültülmüş çizilir; CRT görüntü zaten ~360 piksel yüksekliğinde olduğu için OBS'te 1080×1920'ye büyütmek kaliteyi düşürmez.
- Replay buffer süresi 30 sn (OBS ayarı, iki kanvasta da). Kayıt klasörü repo dışında (ör. `Videos\RockTheGame-Klipler`).
- Encoder: donanım (NVENC). Ses: oyun sesi kaydedilir (masaüstü sesi), mikrofon kapalı.
- Rehber: `docs/systems/klip-cekme.md` (adım adım OBS kurulumu + gamepad kombinasyonları).

### Doğrulanacak riskler (ilk task)

İlk task bir **deneme**: aşağıdakileri dener, sonucu yazar ve **durur**. OBS tarafının hangi yolla kurulacağı (Aitum mu, yan yana kanvas mı) bu sonuca göre kullanıcıya sorulup seçilir; seçilmeden sonraki OBS task'ları yazılmaz. Yedek yol seçilirse ffmpeg kurulumu ve bölmenin elle mi otomatik mi yapılacağı da o zaman sorulur.

- Aitum Vertical'ın replay buffer'ını ve kaydını WebSocket'ten tetiklemek mümkün mü, istek adları ne? Mümkün değilse yedek plan: tek OBS kanvasında yatay ve dikeyi yan yana koymak, tek replay buffer, sonra ffmpeg ile ikiye bölmek (ffmpeg şu an kurulu değil).
- İki Game view + OBS kaydı açıkken Editör Play Mode kare hızı (60'ın altına düşmemeli).
- Editör'de ikinci Game view'in Display 2'yi gerçekten çizdiği ve URP + CRT ile doğru göründüğü.

## Builder'a kalanlar

- WebSocket istemcisi: hazır bir C# kütüphanesi mi (ör. obs-websocket-dotnet) yoksa `System.Net.WebSockets.ClientWebSocket` ile küçük bir istemci mi. obs-websocket v5 protokolü kimlik doğrulama (SHA256 challenge) ister; hazır kütüphane tercih edilir, Unity'de çalışmıyorsa elle yazılır.
- Script'lerin yeri: `New-Scripts/Dev/Clip/` (runtime) ve `New-Scripts/Editor/` (menü).
- Async işler UniTask ile.
- Sahneye nasıl girdiği (prefab, bootstrap, ya da menüden açılınca çalışma anında yaratılması). Tercih: sahne dosyalarına dokunmadan çalışma anında yaratılsın.

## Kullanıcıya bırakılan kararlar

- Dikey kameranın ortho boyu ve takip yumuşaklığı: Play Mode ekran görüntülerinden seçer.
- Titreşimlerin hissi: gamepad ile dener.
