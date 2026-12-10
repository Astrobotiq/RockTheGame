# Ses ihtiyacı envanteri

*Tarih: 2026-12-06. Beş paralel tarama (oyuncu, dünya nesneleri, tehlike/toplanabilir/oda akışı, UI/müzik/altyapı, ambiyans/kaçanlar). Aday sesler: `adaylar.html` (Freesound API, yalnız CC0 + CC-BY, NC yok). Dinlemek için: `.claude/launch.json` → `ses-arastirmasi` (http://localhost:8766/adaylar.html). Ham veri: `adaylar.json`.*

## Önce bilinmesi gerekenler (altyapı ve hatalar)

| # | Bulgu | Yer |
|---|---|---|
| 1 | **Hiçbir müzik çalmıyor.** `MusicOne` (Cyborg Ninja) hiçbir yerden çağrılmıyor; tek `RoomAudioController` (NewScene, RoomNew-1) müzik ve ambiyans cue'su boş. | `Audio/RoomAudioController.cs`, `NewScene.unity` ~107910 |
| 2 | **Hiç UI sesi yok**, MainMenu ve MultiplayerLobby sahnelerinde AudioManager/AudioListener yok. | `Managers.prefab` yalnız NewScene/TestRooms'ta |
| 3 | **Pause her SFX'i susturur** (`AudioListener.pause = true`); SFX havuzunda `ignoreListenerPause` yok → pause menüsü sesleri duyulmaz. UI mixer grubu da yok. | `Pause/PauseManager.cs:168` |
| 4 | **Ambiyans altyapısı var, içerik sıfır.** A/B kaynak + 1.5 sn crossfade var; aynı cue tekrar gelince baştan başlar, katman ve rastgele one-shot zamanlayıcı yok, pause'da donar. | `AudioManager.cs:160-169, 379-409` |
| 5 | Toplanabilir cue'ları **3D** (spatialBlend 1) ve dünyada çalınıyor → kamera z=-10 olduğu için ~20 dB kayıp. FairyJar/Acid bunu 2D çalarak çözmüş. | `Collectible.cs:124-126` |
| 6 | Dash ve sapan fırlatma **aynı klip** (`Dash-Slingshot.wav`). | `PlayerAudioData.asset` |
| 7 | `grappleLaunchCue` boş ve `PlayGrappleLaunch()` hiç çağrılmıyor. | `PlayerAudioController.cs` |
| 8 | Spiral cue'ları (loop/oppose/reverse/release) boş; sahnede `sfxStopChannel` atanmamış → loop atanırsa durmaz. | NewScene, TestRooms |
| 9 | Dual swing'den tek kola dönünce **connect sesi tekrar çalıyor** (hata). | `DualSwingingState.cs:85-95` |
| 10 | Duvar zıplamasının sesi yok (tırmanma zıplamasında var → tutarsız). | `WallSlidingState.cs:133`, `NormalState.cs:332` |
| 11 | Yer tutucu klipler hâlâ oyunda: `pickupCoin*.wav` (3 toplanabilir), `random (1)/(2)/(7).wav` (kapı, launch pad), `RoomTransition` → platformun `Accelerate-Platform-Going.ogg`'u. Kaynak/lisans notu yok. | `Assets/Audio/SFX/` |
| 12 | Boş cue'lar: `Flower-Grab/Snap/WarnTick`, `AcidReaction` splash/sizzle, `pollenCue`. | |
| 13 | Kullanılmayan: `jump.wav`, `random.wav`, `random (4-6)`, `sound.wav`, `Accelerate-Platform-Coming-Back.ogg`, Alarm/Strike/Cuckoo/Tower saat kayıtları, 6/7 müzik. | |
| 14 | **Müzik lisansları belgesiz.** Cyborg Ninja / Inspired / Ethernight Club Kevin MacLeod adlarına benziyor (CC-BY, künye ister), `retro-bgm-chan-*` Pixabay'e benziyor, Magic Scout kaynağı bilinmiyor. "silly symphony ... skeleton dance" ticari sürüm için güvensiz (GDD:283), kullanılmıyor → silinmeli. | `Assets/Audio/Music/` |

## Gruplar ve ihtiyaçlar

Öncelik: **P1** temel his / eksikliği göze batar, **P2** iyi olur, **P3** cila. "Var" = şu an çalan bir ses var (değiştirme önerisi olabilir).

### 1–5 Oyuncu
- **Zemin/Hava:** zıplama (var, `Jump.mp3` → WAV yap, 3D kapat) P1 · iniş yumuşak/sert ayrımı (var, tek ses) P1 · ayak sesi P2 · tavana kafa P2–P3 · hızlı uçuş rüzgârı loop P2–P3
- **Dash/Sapan:** dash (var ama sapanla aynı) P1 · şarjsız dash P2 · dash yenilendi (yalnız boşken) P1 · hyper zip P3 · sapan gerilme (var) · sapan fırlatma (ayrı ses) P1 · erken bırakınca iptal P2
- **Duvar:** tutunma P1 · tırmanma tıkırtısı P2 · kayma loop P1 · duvar zıplaması P1 · stamina uyarısı (kalp atışı, flaş hızına bağlı) P1 · stamina bitti P2–P3 · kenara tırmanma (şu an `Land.wav` çalıyor) P2
- **Kanca/Sallanma:** atma P1 · takılma (var, `FindingANode.wav` uzun) P1 · boşa P3 · tek kol bırakma P2 · sallanma whoosh (hıza bağlı) P1 · ip gerilmesi P3 · bırakıp fırlama P1 · ip kopması P2 · spiral loop/oppose/reverse/release P1–P2 · tam tur tıkı/tamamlandı P1–P2
- **Yerçekimi/Ölüm:** takla P1 · alan çevrildi (thrum) P1 · ölüm sting P1 · yeniden doğma P1 · hitstop darbesi P1

### 6 Platformlar
Tetikli platform devreye girme P1 · hızlanan platform ileri/geri (mevcut `Accelerate-*.ogg` buraya ait) P1 · durma/dönüş clunk P2–P3 · motor loop P3 · kırılan platform çatırtı + kırılma P1 · segment blok kırılması (voice limit) P1 · yeniden oluşma P2 · launch pad thump (`random (7)` yerine) P1 · tente fabric P3 · swap blok ek katman P3. *Not: platform stratejilerinde faz olayı yok; ses için faz değişimi algılaması eklenmeli.*

### 7 Node'lar
Spiral (yukarıda) · çiçek açılma P2 · tutunma/uyarı tıkı/kapanma P1 (cue'lar hazır, klip yok) · polen P3 · yerçekimi alanı uğultusu P3 · saat: Mantel/Alarm prefab'lara bağlanmamış P2, güneş sayacı bitişi (elde Alarm/Strike klipleri var) P1, son saniye uyarısı P2.

### 8 Kapı/Anahtar
Kapı teli kopma (gitar teli, sırayla tizleşen) P1 · anahtar uçuşu P2 · kapı açılma/kapanma (`random (1)/(2)` yerine) P1 · slam gövde + tel rezonansı P2.

### 9 Tehlikeler/Ölüm
Asit sıçrama + cızırtı (cue yuvaları boş) P1 · asit damla/fokurtu P3 · diken ölümü P1 · düşme P2 · iris kapanma P2 / açılma P1 (CRT kapanma/açılma) · checkpoint P1 · kafa düşmesi P3.

### 10 Toplanabilirler
Coin (2D'ye çek, yeni ses) P1 · anahtar parçası P1 · havadaki parça yükselen nota P2 · geri uçma P3 · birleşme akoru P1 · yeniden belirme P3 · coin combo sistemi yok (P3, kod işi). FairyJar ailesi tamam.

### 11 NPC / Oda akışı / Tutorial
NPC blip P1 · diyalog kutusu thunk P2 · oda geçişi whoosh (ödünç klip yerine; 4 yöne varyant olabilir) P1 · başlık kartı slam + sayı tikleri P2 · tutorial yavaş çekim/ipucu P2–P3 · dokunulan tabela P2 · cüce kusması (3D) P2.

### 12 Çok oyunculu / Yarış
3-2-1 + GO P1 · bayrak P1 · zafer P1 / kayıp P2 · rakip bildirim P2 · ceza gönderildi P2 · balon şişme/patlama (sentez yer tutucu) P2 · self-race rekor P2 · kopma uyarısı P3.

### 13 UI / Menü / HUD
Seçim gezinme, onay, pause aç/kapa, pause dilim tıkı **P0/P1** · ana menü girişi P1 · geri P1 · hata/geçersiz P1 · sekme P1 · lobi rakip katıldı P1 · sonuç ekranı drum roll P1 · HUD sayaç tiki P1 · toggle/slider (Ayarlar ekranı yok) P2. Ton: kısa, vurgulu, hafif çıtır (beton/tahta clack + chiptune blip), yay animasyonlarına oturan.

### 14 Ambiyans
Dünya: kâğıda çizilmiş **asitli tesisat + şeker fabrikası**, üç alt tat: (a) asit/boru odaları (çoğu), (b) saat odaları, (c) bahçe/oyun alanı (21, 6).

| Katman | Karakter | Tür | Odalar |
|---|---|---|---|
| Global oda tonu | sıcak CRT uğultusu + hafif tape hiss | loop, oda geçişinde durmaz | hepsi |
| Asit/boru yatağı | boru drone'u, uzak su akışı, yavaş fokurtu | loop, crossfade | asit odaları |
| Uzak fabrika | boğuk makine | loop, düşük | asit odaları |
| Pozisyonel asit / damlama | her `Acid`/`FlowingAcid`, duş borusu | 3D loop | ilgili odalar |
| Boru tatlandırıcıları | clank, knock, buhar, damla | rastgele 6–15 sn | asit odaları |
| Saat yatağı + tatlandırıcı | oda ölçekli tik, dişli, uzak çan, zemberek | loop + rastgele 10–25 sn | saat odaları |
| Bahçe yatağı + tatlandırıcı | esinti, yaprak, çizgi film cıvıltısı, arı | loop + rastgele | 21, 6 |
| Kâğıt/CRT dokusu | kâğıt hışırtısı, statik çıtırtı | nadir, 20–40 sn | hepsi, çok kısık |

Davranış: aynı yatak komşu odada sürer; pause'da yatak donmasın, −12 dB + lowpass; iris kapalıyken kısa duck; hitstop/tutorial slow-mo'da kısa lowpass. Gereken kod: `RoomAmbienceSO` (yatak, tatlandırıcı listesi, aralık), `RoomAudioController`'ı `RoomNew.prefab` tabanına koymak, "aynı cue çalıyorsa dokunma" kontrolü.

## Lisans kuralı
CC0 serbest. CC-BY seçilirse `docs/ses-kunyesi-saatler.md` gibi künyeye yazar + jenerik. `peri-kavanoz-etkilesim-ses-plani.md` SFX'te yalnız CC0 diyordu; saatlerde CC-BY kabul edilmişti. Sayfada "CC-BY'leri gizle" ile yalnız CC0 dinlenebilir.
