# Çok oyunculu

*GDD §9. Durum: **tasarım onaylandı; MP 1–9 kodda** (mesajlar, `RaceSession` kuralları, Unity Transport ve Steam taşıyıcıları, lobi ve Steam daveti, rakip hayaleti, bayraklar, ceza, geri sayım, HUD, kayıt, devam etme, kopma, bitiş ve sonuç). **Steam bağlantısı iki bilgisayarda henüz denenmedi** (MP 0). Son kod doğrulaması: 2026-12-25 (dash tuzağı yırtık efekti: derleme, EditMode, kare görüntüsü; bayrak "Dönen kareler" efekti, shader kare görüntüsüyle bakıldı, yarışta denenmedi; HZ2–HZ4: hayaletin yeni iz ve tozları, EditMode testleri geçti, Play Mode'da bakılmadı; önceki: 2026-12-23 BA9: hayalet gövde animasyonu eşliği `GhostParityTests` ile; mesaj ve kayıt biçimi aynı, iki pencere denemesi yapılmadı; önceki: 2026-12-17 KR7: kayıt hayaleti işareti, EditMode testleri geçti, Play Mode'da gözle bakılmadı; önceki: 2026-12-13 KH8: hayalet oyuncunun gövde ölçeğini (esneme, çömelik duruş) alır, protokol v11, kayıt sürüm 3; önceki: 2026-12-12 "kâğıt kesik" hayalet görünüşü HK1–HK3; gözle ve gamepad testi HK5 bekliyor; önceki: 2026-12-10 protokol v9: mesaj biçimi aynı, Celeste hareketine geçiş eski sürümle bağlanmayı keser, CM14; kayma artık `NormalState.IsWallSliding` bayrağı, tutunma `ClimbState`; önceki: 2026-12-07 hayalet görsel eşitliği HG1, HG3–HG5: oyuncunun kol kodu, ters yerçekimi taklası, taç/el hak renkleri, kırpma, toz, balonda yatış; protokol v8; Play Mode'da gözle bakılmadı (HG6); önceki: dash tuzağı DT1–DT4: protokol v7; PlayMode ve iki pencere denemesi bekliyor; önceki: 2026-11-24 balon cezası BB1–BB2, BB4–BB6: iris yerine balonla taşınma, shader'lı balon, ses/titreşim, rakibin görmesi, protokol v6; önceki: yarış kaydı sistemi kapatıldı, ceza sonrası açık başlayan kapılar; 2026-11-23 hayalet platform/tehlike konturu, snapshot taşıyıcı/node ve Death mesajı, protokol v4; ceza sonrası oda sıfırlama; önceki: 2026-11-14 Steam ilk deneme, kayıt ayrımı, linger, lobi bekleme ve varış animasyonu).*

## Tasarım niyeti

İki kişi aynı oyunu online ve aynı anda oynar. Rakibini ekranda görürsün ama o senin dünyana dokunmaz. "Beraber oynuyormuş" hissi verir, tek kişilik oyunun zorluğunu ve ritmini bozmaz.

**Tek kişilik oyun bu sistemden etkilenmez.** Bu, tasarımın birinci kuralıdır, diğer bütün kararlar ona uyar (bkz. "Tek kişilik oyunun korunması").

## Kararlar

| Konu | Karar |
|---|---|
| Etkileşim | Rakip bir **hayalet**: çarpışmaz, platformlara ve tehlikelere dokunmaz. Ağdan yalnızca birkaç olay geçer (bayrak, ceza). Her oyuncunun dünyası kendine aittir. |
| Modlar | **Yarış** ve **birlikte** ilk sürümden itibaren var, lobide seçilir. Altyapı aynı; birlikte modunda bayrak ve ceza kapalı. |
| Yarışın uzunluğu | Oyunun tamamı (60 oda). |
| Bayrak | Her odanın sonunda bir bayrak. Her oyuncu her odanın bayrağını **bir kez** alabilir (yoksa geri gönderilen oyuncu aynı bayrağı tekrar toplar). |
| Ceza | **Otomatik.** 3. bayrakta sayaç 0'a döner. Gönderen **aynı odada ya da gerideyse** rakip bir önceki odanın başlangıç checkpoint'ine gider (rakip oda 1'deyse boşa gider). Gönderen **öndeyse** ceza yok, bir **dash tuzağı hakkı** kazanır (aşağıda "Dash tuzağı"). |
| Bağlantı koparsa | Yarış kaydedilir, aynı iki kişi sonra kaldıkları yerden devam eder. |
| Ceza hedefi | **Alıcı belirler.** Gönderen önde değilse cezayı her zaman yollar (bildiği oda eski olabilir); `PenaltyMessage.TargetRoomId` yalnız bilgi. Alıcı cezayı **uyguladığı an** kendi odasının bir öncesine gider (`RaceSession.TryGetPenaltyTarget`); ceza oda geçişi ya da respawn sırasında bekletilirse hedef o sırada değişmiş olabilir. İlk odadaki, birlikte modundaki ya da bitirmiş oyuncuya ceza işlemez. Rakibin bayrak sayacı da 3'te alıcıda 0'a döner. |
| Rakibin odası | Yalnız güvenilir mesajlardan (`RoomEntered`, `ProgressSync`); `Snapshot.RoomId` kullanılmaz, çünkü iki kanal birbirine göre sıralı değil. |
| Platform | Steam. Geliştirme ve testte Steam'in ücretsiz test uygulaması (Spacewar, AppID 480); kendi AppID'si (100 $) mağaza sayfası / dış test zamanı alınır. |
| Ağ çözümü | Kendi ince arayüzümüz (`IRaceTransport`) + değiştirilebilir taşıyıcılar. Netcode for GameObjects ve Unity Relay/Lobby kullanılmaz. |

### Neden Netcode for GameObjects değil

6 Kasım 2026'da iki savunucu ve bir hakem agent'la karşılaştırıldı (kaynak kodu ve repo geçmişi kontrol edilerek). Karar: kendi ince katmanımız.

- **Hız:** NGO yerel ağda oynanabilir sürümü 1–2 akşam erken getirir, ama Steam aşamasında bu kazanç geri gider. NGO'nun Steam taşıyıcısı (community-contributions, Facepunch) RTT'yi sabit `0` döndürüyor (issue #247, 2024'ten beri açık; NGO gecikme telafisi yapamıyor), `Shutdown()` içinde `SteamClient.Shutdown()` çağırıyor (#267; yeniden bağlanma ve davetle çakışır), `NoNagle` kullanmıyor. Paket hâlâ 2.0.0, Windows DLL'i Ekim 2021'den. Net fark 0–1 akşam, tahmin hatası içinde.
- **Bakım:** Unity 6000.3 yalnızca NGO 2.x'i destekliyor. 6000.7'ye geçişte NGO 3.x, Netcode for Entities + Entities + Burst'ü zorunlu getiriyor.
- **Gecikme:** İki yol da ayarla tek yön + ~70–100 ms'ye iner (ölçülmedi); bizde tampon, Nagle ve saat tamamen kontrolümüzde.
- **Tek kişilik koruma:** NGO paketi, ILPP, `NetworkManager` ve prefab listesi yok; uçtan uca testler EditMode'da kalır (Stop hook yalnız EditMode koşuyor).

**Kararı değiştirecek koşullar:** tasarım paylaşılan duruma kayarsa (ortak platform/nesne, host otoritesi, 2'den fazla oyuncu, ~10'dan fazla mesaj tipi) ya da MP 1–MP 3 dört akşamı aşarsa NGO'ya geçilir. Facepunch.Steamworks 6000.3'te çalışmazsa karar değişmez, Steamworks.NET'e geçilir.

## Tek kişilik oyunun korunması

1. **Ayrı assembly.** Kod `RockTheGame.Multiplayer` assembly'sinde. Bu assembly `RockTheGame.Runtime`'ı görür, Runtime onu **göremez**. Tek kişilik kodun multiplayer'a bağlanması derleme hatası verir.
2. **Ayrı giriş.** Oyun `MainMenu.unity` ile açılır (7 Kasım): Tek kişilik ve yarış aynı sahneyi oynar: `OyunSirasi` (`MultiplayerSession.GameSceneName`, 2026-12-26; önceden `NewScene`, aşağıda `NewScene` diye geçen akışlar artık bu sahnededir). Çok oyunculu `MultiplayerLobby.unity`'yi açar; lobi bağlantı kurulunca `NewScene`'i yükler ve kendi nesnelerini çalışırken ekler.
3. **Runtime'a dokunuş yalnızca ekleme.** Gerekirse yeni bir olay ya da okuma özelliği eklenir; mevcut davranış değişmez. (6 Kasım: `PlayerEyesController`'a hayalet gözleri için yalnız okunur özellikler eklendi.)
4. **Oda prefab'larında yalnız işaret noktası.** `RaceFlagPoint`'in görüntüsü, collider'ı, `Update`'i yok; tek kişilik oyunda hiçbir şey yapmaz.
5. **Ayrı kayıt dosyası.** Yarış kaydı tek kişilik kayıttan bağımsız.
6. **Her aşamada testler.** 28 EditMode ve 36 PlayMode testi (bkz. [`../bozulmamali-davranislar.md`](../bozulmamali-davranislar.md)) her multiplayer aşamasından sonra yeşil olmalı.

## Bileşenler

Kod `Assets/Scripts/New-Scripts/Multiplayer/` altında. Taşıyıcılar ayrı asmdef'lerde, böylece Steam kütüphanesi ana koda girmez.

| Parça | Görevi | Bağımlılığı |
|---|---|---|
| `IRaceTransport` | Host ol / katıl / ayrıl, `Send(mesaj, güvenilir)`, bağlandı / koptu / mesaj geldi olayları | Yok |
| `InMemoryTransport` | İki ucu aynı süreçte bağlar | EditMode testleri |
| `UnityTransportAdapter` | Localhost, yerel ağ, doğrudan IP; `ReliableSequenced` ve `UnreliableSequenced` pipeline; `disconnectTimeoutMS: 15000`, `heartbeatTimeoutMS: 500`; gönderimden sonra `ScheduleFlushSend`; `NetworkSendQueueFull` gelirse kuyruk | `com.unity.transport` 2.6 (Relay yok) |
| `SteamTransport` | Steam relay bağlantısı (SteamNetworkingSockets `CreateRelaySocket` / `ConnectRelay`, adres SteamID); gönderimler `Reliable\|NoNagle` / `Unreliable\|NoNagle`; bağlantı linger ile kapanır (el sıkışmayı reddeden tarafın Hello'su karşıya ulaşır, iki taraf da nedeni görür); `SteamClient.Shutdown` yalnız uygulama kapanırken. Davet: `SteamInviteService` (iki kişilik, yalnız arkadaşlara açık Steam lobisi + davet arayüzü; kabul edilince lobi sahibinin SteamID'sine bağlanılır, bağlanınca lobiden çıkılır; oyun kapalıyken davet `+connect_lobby` ile açar) | Facepunch.Steamworks 2.5.2 (`Assets/Plugins/Facepunch`, yalnız Win64, `isExplicitlyReferenced`; `RockTheGame.Multiplayer.Steam` asmdef) |
| `RaceMessages` | Mesajları byte'a yazar / okur | Yok |
| `RaceSession` | Kurallar: mod, bayrak kaydı, 3'te ceza, rakibin odası, bitiş | Saf C# |
| `MultiplayerSession` | Kök nesne, `DontDestroyOnLoad`; taşıyıcıyı ve `RaceSession`'ı tutar, sahne yüklenince aşağıdakileri ekler | — |
| `LocalPlayerBroadcaster` | Saniyede 20 kez `Snapshot`; oda girişinde `RoomEntered` | `PlayerController`, `Room` (yalnız okur) |
| `GhostPlayer` (prefab) | Gelen konumlar arasında yumuşak geçiş, animator'ı sürer, odaya göre görünür/gizli. **Sahne kökünde durur, hiçbir `Room`'un altında değil** (oda uyutulunca kapanmasın) | Animator |
| `RaceFlagPoint` | Odadaki bayrak işaret noktası (editörde bayrak gizmo'su) | Yok |
| `RaceFlag` | Multiplayer'da işaret noktasına konan bayrak; dokununca `RaceSession`'a bildirir. İlk alınışta bezdeki kareler soldan sağa dönüp sarı arka yüzünü gösterir (`RockTheGame/FlagCloth`, `RaceFlagSettings` `ClothMaterial` / `FlipDelay` / `FlipLife`) | `RaceSession` |
| `PenaltyHandler` | Gelen cezayı uygular | Mevcut oda, kamera, geçiş parçaları |
| Multiplayer HUD | Bayrak sayacı, "Rakip: Oda 7", bağlantı uyarıları; kendi canvas'ı, `UI` katmanı | — |

### Kod (yazılanlar)

- `Assets/Scripts/New-Scripts/Multiplayer/RockTheGame.Multiplayer.asmdef` — `references: []`, `autoReferenced: false`
- `Multiplayer/RaceProtocol.cs` — `Version = 7`, `MaxPlayerNameLength = 32`
- `Multiplayer/Messages/RaceMessages.cs`, `RaceMessageCodec.cs` — 8 mesaj; `Snapshot` 45 bayt (iki kanca noktası doluyken), taşıyıcı ve iki node doluysa 93 bayt
- `Multiplayer/Transport/IRaceTransport.cs`, `InMemoryTransport.cs`
- `Multiplayer/Transport/UnityTransportAdapter.cs` — `com.unity.transport` 2.7.4; `UnityTransportSettings.Default`: port 7777, kopma 15000 ms (2026-12-26; önceden 5000, `OyunSirasi` yüklenirken editörde ~6 sn donup bağlantıyı koparıyordu; yarış sırasındaki 3 sn sessizlik kontrolü ayrı ve aynı), heartbeat 500 ms. Her pakete 1 baytlık tür öneki ekler (veri / "kabul edildin"); istemci host'un kabulünü görene kadar `Connecting` kalır, bu sırada kapanırsa `Rejected` olur (host dolu).
- `Multiplayer/MultiplayerSession.cs` — `[MP Session]`, `DontDestroyOnLoad`; taşıyıcı + `RaceLobbyFlow`. El sıkışma bitince `NewScene`'i `LoadSceneAsync` ile yükler (başlatıcıda sahne zaten yüklü), `sceneLoaded`'da (Start'tan önce) yayıncı, hayalet, ceza, bayraklar ve HUD'u kurar, oyuncuyu geri sayım boyunca `OnStartRespawn` ile dondurur, "Başla"da `OnEndRespawn`
- `Multiplayer/Save/` — `RaceSaveData` (JsonUtility: yarış kimliği, mod, rakip adı, oda, sayaç, alınmış bayraklar, süre, rakibin odası/sayacı, zaman), `RaceSaveStore` (build `persistentDataPath/multiplayer-race.json`; editör `multiplayer-race-editor.json`, Multiplayer Play Mode'un sanal oyuncusu `multiplayer-race-<id>.json` yazar. Editör ile build aynı klasörü paylaşır: 14 Kasım'daki ilk Steam denemesinde editörün geliştirici kaydı build'de "Devam et"i kendiliğinden açtı, kaydı olmayan arkadaşın oyunu el sıkışmayı reddetti, host yalnız "Rakip ayrıldı" gördü). Yerel durum değişince (oda, bayrak, ceza), kopunca ve lobiye dönerken yazılır
- `Multiplayer/Session/ConnectionWatch.cs` — 3 sn paket gelmezse sessiz; kopunca 30 sn pencere
- `Multiplayer/Penalty/RoomPlacement.cs` — oyuncuyu odanın başlangıcına koyar (ışınlama, checkpoint, kamera, oda); ceza ve devam etme ortak
- `Multiplayer/Session/RaceLobbyFlow.cs` — saf: `Hello` (sürüm uyuşmazsa `Failed`, modu host belirler, istemcinin `RaceSession`'ı host'un Hello'sundan) → `ProgressSync` + sahne yükle → `Ready` → iki taraf hazırsa 3 sn geri sayım → `Racing`. Devam (`resume`) ve yarış içinde yeniden bağlanma (`existingSession`): `Hello.Resume` iki tarafta aynı ve kimlikler eşit olmalı, yoksa iki taraf da açık mesajla `Failed`. Yeni yarışta istemci `Guid.Empty` yollar, host'un kimliğini alır
- `Multiplayer/Hud/` — `RaceHud` (`[MP HUD]`, overlay canvas, sortingOrder 100: sağ üstte süre, üstte pist şeridi `RaceTrackView` + `RaceTrackWindow` (bayrak sayacı ve rakip odası burada, bkz. `../ui-research/race-hud-track.md`), üst ortada bağlantı uyarısı, ortada 3-2-1 / BAŞLA!), `RaceHudText` (saf), `MultiplayerUISettingsSO` (`Resources/Multiplayer/MultiplayerUISettings`, Tiny5 font)
- `Multiplayer/Hud/RaceResultScreen.cs`, `RaceResultMath.cs` — **sonuç ekranı** (12 Kasım; mockup `uiResult`, `ui-research/mashup-ui.html`; kayıt: `ui-research/mp-result-play.png`). Yerel oyuncu bitirince `RaceHud` ekranı açar (`[MP Result]`, overlay sorting 120, `UiPixelScale`, CRT dışı). **1. oyuncu = host = mavi silindir, 2. oyuncu = istemci = kırmızı küp**; yerelin hangisi olduğunu sütun üstündeki plaka söyler (yerel sarı "SEN", bitirmiş rakip siyah "RAKİP", bitirmemiş rakip kâğıt "RAKİP …"). Sütun yüksekliği sıralamayı gösterir: kazanan (ya da berabere / birlikte) tam boy, kaybeden `kazanan süre / kaybeden süre` oranında, en az %45 (`RaceResultMath`, EditMode testli). Başlık levhada: Bitirdin! (rakip bekleniyor) / Kazandın! / Kaybettin. / Berabere! / Birlikte bitirdiniz!. Rakip bitirmeden yalnız yerel sütun yükselir, rakip bitirince onun sütunu da yükselir (yerel kaybedense yerelin sütunu kısalıp yeniden yükselir). Ağdan yalnız süre geldiği için ekranda ölüm/bayrak/ananas yok. "A: Lobiye dön" `CanReturnToLobby` olunca belirir. Eski düz metin (`RaceHud.ResultText`, `RaceHudText.Result`) veri olarak kaldı: `LastExitReason` ve testler onu kullanır, ekranda gösterilmez; sonuç ekranı açıkken sağ üstteki süre/bayrak satırları gizlenir. Hareket: `ui-motion.md` tablosu. Değerler (`riseDelay` 0,35 sn, `winnerExtraDelay` 0,18, `slamScale` 2,4, `bobAmount` 8) başlangıç önerisi, gamepad ile ayarlanır
- `Multiplayer/Lobby/` — `MultiplayerLobbyUI` (Mod Yarış↔Birlikte, Host ol, adres `127.0.0.1`, Katıl, Vazgeç, durum satırı; gamepad seçimi kapanan düğmeden kurtarılır), `MultiplayerLobbyBuilder` (menü **Rock The Game → Multiplayer → Lobi sahnesini kur**; `Assets/Scenes/MultiplayerLobby.unity`, build listesinde NewScene'den sonra)
- `Multiplayer/Steam/` — `SteamTransport`, `SteamInviteService`, `SteamBootstrap` (açılışta `SteamClient.Init(480)`; başarısızsa IP'ye düşer; editörde menü **Rock The Game → Multiplayer → Steam (editör)** ile açılır, varsayılan kapalı). `Multiplayer/Transport/IInviteService.cs` + `InviteServices`: Multiplayer çekirdeği Steam'i bilmez, Steam assembly'si kendini kaydeder. Lobide Steam açıksa "Bağlantı: Steam / IP" düğmesi
- `Multiplayer/Flags/RaceFinishPoint.cs`, `RaceFinishLine.cs` — bitiş: menü **Bitiş çizgisini yerleştir** ana yolun son odasına (bir öncekinden girilen en büyük kimlik; 21) işaret koyar. Dokunan bitirir (iki modda): süre durur, oyuncu donar, kayıt silinir, `Finished` gider. İki taraf da bitirince sonuç ekranı çıkar (aşağıda); A ya da Enter ile lobiye dönülür. Biri bitirdikten sonra kopma beklenmez
- `Multiplayer/Lobby/MainMenuUI.cs`, `MainMenuBuilder.cs` — ana menü (build index 0): Tek kişilik, Çok oyunculu, Çıkış; gamepad ile gezilir. Menüdeyken Steam daveti kabul edilirse (`IInviteService.HasPendingJoin`) lobiye geçilir, lobi bekleyen daveti alıp katılır. Lobide **Ana menü** düğmesi oturumu kapatıp menüye döner. Menü **Rock The Game → Ana menü sahnesini kur** (sahneyi bir kez kurar, build listesinin başına koyar) ve **Rock The Game → Multiplayer → Lobiye Ana menü düğmesini ekle**
- `Multiplayer/Lobby/MultiplayerEntry.cs`, `MultiplayerBuild.cs` — build'de `-multiplayer` (ya da `-mp-host`, `-mp-join <ip>`, Steam'in `+connect_lobby`'si) ile ana menü atlanıp lobi açılır, lobi `-mp-host`/`-mp-join`'de kendiliğinden başlar. Menü **Rock The Game → Build → Windows (multiplayer testi)** `Builds/Windows/`'a exe + `steam_appid.txt` + `OKU-BENI.txt` yazar; `.bat` dosyaları 7 Kasım'da kalktı (eskileri silinir). Arkadaşla deneme: [`../multiplayer-arkadasla-test.md`](../multiplayer-arkadasla-test.md). 6 Kasım: build ilk kez alındı (0 hata, 114 MB); build host, editör istemci olarak yarış başladı
- `Multiplayer/Dev/MultiplayerDevSettings.cs`, `MultiplayerDevLauncher.cs` — yalnız editör (`#if UNITY_EDITOR`); `NewScene`'de doğrudan Play'e basınca `MultiplayerSession`'ı "sahne yüklü" kipinde kurar. Lobiden girildiyse devreye girmez
- `Multiplayer/Ghost/` — `GhostTiming` (20 Hz, 0.1 sn gecikme; ışınlanma eşiği hızla ölçekli: 100 b/sn × geçen süre + 1, en hızlı hareket sapan 65 b/sn; sıra numarası gönderenin gerçek saatinden), `SnapshotBuilder`, `GhostInterpolator`, `GhostVisibility` (saf C#); `GhostView` (görseli çalışırken oyuncunun `Animation` sprite/animator'ından, kollarından ve gözlerinden kurar; prefab yok, sahne kökünde `[MP Ghost]`; bütün sprite'lar 10 sıra geride, kendi içindeki sıra korunur. Gövde ve gözler `Visual` kökünde: ters yerçekiminde oyuncudaki `PlayerGravityVisual` gibi 180° takla atar, takla sırasında gözler gizli, ışınlanmada anında. Gövdenin **kendi mürekkep materyali** var (HG1, HK2): oyuncununkini paylaşmaz; taç rengi gönderenin `DashExhausted` bitiyle 0,15 sn'de geçer. Balonda kök uçuş yönüne `poseAngleDegrees` kadar yatar, balon bitince anında dik), `GhostEyes` (yön çevirme, `EyePosition`'a göre dikey kayma, hıza göre göz bebeği; kendi rastgele aralığıyla kırpar, kuruluşta kırpma katmanı kapalı ve bebek normal sprite: kopyalandığı an oyuncunun gözündeki kalp/anahtar ya da kırpma karesi takılı kalmaz), `GhostArms` (HG3: oyuncunun iki `ArmVisual`'ının oyuncusuz kopyası, `ArmVisual.CreateDetached`; çizim oyuncu koluyla aynı kod, poz `GhostArmPose.Build` ile hayalet pozundan: omuz ofseti, collider altı/üstü, hız = bakış yönü × `Speed`, duvar yönü = bakış yönü, nişan yönü yok (ağdan gelmez, boştaki kol yalnız hıza göre sarkar), çift kancada ip boyu yok. Hareketli node'da anchor kayarken her kare yeni tutunma sayılmasın diye node kimliği başına bir anahtar `Transform`. Eller tek mürekkep (HK2)), `GhostEffectDetector` + `GhostEffects` (iz ve tozlar, aşağıda "Hayaletin izleri ve tozları"). Runtime'a ekleme: `PlayerVFXManager`'a okuma özellikleri, `ParticleEffectPool` (oyuncuyla ortak toz havuzu), `LocalPlayerBroadcaster` (`[MP Broadcaster]`, oda girişlerini `Room.OnRoomEntered`'dan alır)
- `Multiplayer/Ghost/GhostOutline*.cs`, `SceneObjectId.cs`, `MovingSurfaceRegistry.cs`, `Shader/GhostOutline.shader` — **rakibin platform/tehlike konturu** (MPG1–3). Platform fazı her oyuncuda ayrı gittiği için hayalet kendi dünyasındaki platformun üstünde durur; bunu göstermek için rakibin üstünde olduğu yüzey (taşıyıcı ya da tutunulan hareketli node) yerel dünyadaki aynı nesnenin collider şekliyle, **rakibin dünyasındaki pozda** kâğıt beyazı (#FFF6E0) kesik kontur olarak çizilir. Kimlik: `SceneObjectId` (kardeş sıralı yol → FNV-1a), tablo: `MovingSurfaceRegistry` (iki taraf aynı sahneyi oynadığı için aynı kimlikler). `GhostOutlineTracker` (saf zamanlama): basınca 0.1 sn giriş, ayrılınca 0.4 sn tam görünür kalıp 0.2 sn solar; rakibi öldüren hareketli tehlike (`DeathMessage`) ölüm pozunda donuk 0.6 sn (son 0.2 solma). Rakibin pozu yerel nesneyle 0.25 birimden yakınsa çizilmez. Kesik çizgi shader'da (LineRenderer `Tile` kipinde `uv.x` dünya uzunluğu), kalınlık ve kesik uzunluğu **ekran pikseli** (5 px, 14 dolu / 9 boş) olduğu için kamera zoom'unda görünüm sabit. Sıralama: kayıtlı yüzeylerle ölüm bölgelerinin en arkasındaki renderer'ın bir gerisi; yani kontur hiçbir yerel platform ya da tehlikenin önüne geçmez (arka plan sprite'ı daha arkadaysa kontur onun önünde kalır). Değerler `Resources/Multiplayer/GhostOutlineSettings` (`GhostOutlineSettingsSO`). **Hareketli node'da ip (MPG4): ek kod gerekmedi.** Snapshot'taki `LeftAnchor`/`RightAnchor` zaten node'un merkezi ve `PlayerController.FollowNode` her fizik adımında onu node'la birlikte taşıyor (`MovingNodeRulesTests` M1: 0.01 birim); sahnedeki 5 hareketli node'un hepsi sürücüsünün orijininde (ofset 0.00), yani ip ucu, aynı snapshot'tan ara değerlenen konturun ortasına denk gelir. Bu sıra bozulursa (node sürücüden ofsetli yerleştirilirse) ip ucu konturun ortasından kayar. İlk çekim: `docs/ui-research/hayalet-platform/ip-ucu-ilk-cekim.png`.
- `Multiplayer/Flags/` — `RaceFlagPoint` (işaret; Room'un doğrudan çocuğu, editörde sarı bayrak gizmo'su ve "Bayrak N" etiketi), `RaceFlagPlacement` (varsayılan yer: trigger'ın giriş tarafında 1.5 birim geri; yatay çıkışta ve merkezde aşağıdaki 6 birim içinde Ground/OneWay zemine iner), `RaceFlagPlacer` (menü **Rock The Game → Multiplayer → Bayrak işaretlerini yerleştir**, yalnız eksik odalar, Undo'lu), `RaceFlag` (`[MP Flag]`, Pixel Adventure `Flag.controller`: direk → dokununca bayrak kalkar; trigger 1.5×3 birim, tabanı işarette), `RaceFlagSettingsSO` (`Assets/Resources/Multiplayer/RaceFlagSettings.asset`). Runtime'a ekleme: `RoomTransitionTrigger.TargetRoom` / `.Direction` okuma özellikleri
- `Multiplayer/Penalty/PenaltyHandler.cs` — `[MP Penalty]`; `RespawnManager` dizisinin aynısı (iris kapanır → `LevelResetManager.ResetAll` → `RoomStateReset.ResetRoom` hedef odaya ve ayrılınan odaya (anahtarlar geri gelir, kapı `startOpen` hâline döner, sessiz; açık başlayıp girince kapanan kapılar da yeniden açılır; ananas ve kapalı başlayıp anahtarsız açılan kapılar hariç) → hedef odanın `InitialCheckpoint`'i → checkpoint etkinleşir → kamera `SnapToRoomBounds` → `RoomManager.TransitionToRoom` → 0.5 sn → iris açılır). Oyuncu kapalı, `IsPaused` ya da `PlayerTransitionState`'teyken bekler; cezalar sırayla. **Kamera notu (13 Kasım):** ceza öncesi oda hedef odanın komşusu olduğundan `Room.SetAsNeighbor` kamera override'ını bırakmıyordu ve `SnapToRoomBounds` kayıt listesini temizlemiyordu; geri atılınca eski odanın zoom'u (7. oda 13.5 → 6. oda 7.58) takılı kalıyordu. Artık `SnapToRoomBounds` normal geçişteki `PrepareForTransition` gibi override listesini ve öne bakış kalıntısını sıfırlıyor, komşu oda kendi override'ını bırakıyor. Play Mode'da 7→6→8→3 yerleştirmesiyle ölçüldü (lens 13.50, 7.58, 12.00, 12.00 = o odanın değeri; 3. odada `minOrthoSize` 12). Kayıtlı yarışa devam da aynı yolu kullandığı için düzeldi. Runtime'a ekleme: `PlayerController.IsPaused`. Multiplayer asmdef'e `UniTask` referansı eklendi
- `Multiplayer/Session/RaceRules.cs` (`FlagsPerPenalty = 3`, `FirstRoomId = 1`, `PreviousRoomId`: `RoomId − 1` komşuysa o, değilse komşulardan küçük en büyük; yan oda 22 → 11), `RaceSession.cs` — ağ bilmez; yerel olaylar gidecek mesajları döndürür, `Receive` gelenleri işler
- Testler: `Assets/Tests/EditMode/Multiplayer/` (`AssemblySeparationTests`, `RaceMessageCodecTests`, `InMemoryTransportTests`, `RaceSessionLocalTests`, `RaceSessionRemoteTests`, `UnityTransportAdapterTests` (gerçek localhost bağlantısı), `MultiplayerDevLauncherTests`, `GhostLogicTests`, `GhostViewTests`, `RaceFlagPlacementTests`, `RaceFlagTests`, `PenaltyRulesTests`); PlayMode `PenaltyFlowTests` (gerçek `NewScene`: 3 → 2, 22 → 11, oda 1'de işlemez, ölüyken bekler, ceza sonrası ölüm hedef checkpoint'te doğar)

### Editörde nasıl test edilir

**Kopma ve devam (6 Kasım'da iki pencerede doğrulandı):** yarış sürerken Player 2 Play'den çıkınca host donar, HUD'da "Rakip bağlantısı koptu, bekleniyor… (N)" görünür, host yeniden dinler. 30 sn içinde dönülmezse kayıt yazılır ve lobiye dönülür; lobi nedeni gösterir, "Devam et: Açık (Oda N, Bayrak K/3)" kendiliğinden açıktır. İki taraf Devam et ile Host / Katıl deyince herkes kendi kayıtlı odasının başlangıcında 3-2-1 ile sürdürür; süre kayıttan devam eder. Bu denemede ana editörün Console'undaki **Error Pause** CLI zaman aşımı hatalarıyla Play'i duraklattı; duraklayan host eski bağlantıyı kabul edip yenisini reddetti. Elle denerken Error Pause'u kapalı tut.

**Lobiden (asıl yol, 6 Kasım'da iki pencerede doğrulandı):** `MultiplayerLobby.unity`'yi aç, Player 2'yi etkinleştir, Play. Ana pencerede **Host ol**, Player 2'de **Katıl**. İki taraf `NewScene`'i yükler, HUD'da 3-2-1 görünür, oyuncular donuktur; **BAŞLA!**'da serbest kalırlar. Player 2 kendi son açtığı sahneyle başlayabilir (6 Kasım'da `NewScene` açtı); o zaman Player 2'de de lobiyi aç ya da geliştirici başlatıcısını kapat. İki tarafın başlama anı editörde ~0.4 sn farklı ölçüldü: arka plandaki ana editör `Ready`'yi geç işliyor. Gerçek ağda fark tek yönlü gecikme kadar olur.

**Doğrudan `NewScene`'den (geliştirici başlatıcısı):**

1. Menü **Rock The Game → Multiplayer → Geliştirici başlatıcısı**'nı aç (işaretli olur; Play Mode dışında değiştirilebilir). Kapalıyken tek kişilik oyun aynen çalışır, sahnede ağ nesnesi oluşmaz.
2. **Window → Multiplayer → Multiplayer Play Mode**'da bir sanal oyuncu (Player 2) etkinleştir. **İlk açılışta Player 2 penceresinin sahneyi yüklemesini bekle** (Game görünümünde oda görünene kadar); erken Play'e basılırsa Player 2 boş bir sahneyle başlar (6 Kasım'da görüldü, Multiplayer Play Mode'un ilk açılış zamanlaması).
3. Play'e bas. Başlatıcı Play süresince `Application.runInBackground`'u açar; yoksa odakta olmayan pencere durur ve 15 sn'de bağlantı kopar (PlayerSettings değişmez). Ana editör host olur (`[MP] Host dinliyor :7777`), sanal oyuncu `127.0.0.1`'e bağlanır; istemci host'tan önce açılırsa saniyede bir yeniden dener.
4. Console'da `[MP] Bağlandı`, `→ Hello`, `← ProgressSync` satırlarını gör. Yarış modunda `[MP] 22 bayrak kuruldu`.
5. Her pencerede rakibin karakteri cyan, kâğıttan kesilmiş düz bir silüet olarak (aşağıda "Hayaletin görünüşü"), kendi karakterinin arkasında görünür; ~0.1 sn geriden takip eder, animasyonlarını ve kanca iplerini oynatır. Rakip senin odanda ya da komşu odada değilse gizlenir. Rakip ölünce hayaleti ölüm noktasında kaybolur (snapshot'ın `IsHidden` biti, oyuncu nesnesi kapalıyken gider) ve respawn noktasında kaydırmadan yeniden belirir; `RespawnManager` oyuncuyu iris kapanınca açtığı için hayalet, ölen oyuncunun kendi ekranındaki iris açılmadan biraz önce görünür.
6. Yarış modunda her odada bir direk durur; dokununca bayrak kalkar, Console'da `[MP] Bayrak: oda N, sayaç K` ve `→ FlagCaptured` görünür, karşı pencerede `← FlagCaptured`. 3. bayrakta sayaç 0'a döner ve `→ Penalty` gider; karşı pencerede rakip havaya kalkar, balonla bir önceki odanın başına taşınır ve patlar (`[MP] Ceza: oda X → Y (balon)`). Birlikte modunda bayrak yok.

Ajan da iki pencereli akışı CLI ile sürebiliyor: Player 2 açıkken `unity` CLI varsayılan olarak kopyaya bağlanır; ana editör için `UNITY_PROJECT_PATH` proje köküne, kopya için `Library/VP/<id>` yoluna ayarlanır.

Rol elle seçilmez: Multiplayer Play Mode'un `CurrentPlayer.IsMainEditor` değeri belirler. Başlatıcı `NewScene`'e konmaz, `RuntimeInitializeOnLoadMethod` ile kökte `[MP Dev Launcher]` nesnesini oluşturur.

**Gamepad:** iki pencerenin aynı gamepad'i okuyup okumadığı henüz denenmedi. Klavyeyle (6 Kasım) odaktaki pencere kontrol ediliyor.

## Mesajlar

İki oyuncu eşittir. Host yalnızca bağlantıyı açan taraftır, oyun hakemi yoktur. Herkes kendi oyuncusunun tek yetkilisidir. Arkadaşlar arası oynandığı için hile koruması kapsam dışı.

| Mesaj | Ne zaman | Kanal | İçerik |
|---|---|---|---|
| `Hello` | Bağlanınca | Güvenilir | Protokol sürümü, mod, yarış kimliği, oyuncu adı, devam biti (v3) |
| `Snapshot` | Saniyede 20 kez | Güvenilmez | Sıra no, oda, konum, yön, 7 animasyon değeri + dash sayacı, iki kanca noktası, "ışınlandı" biti, "balonda" biti (v6, BB6), isteğe bağlı taşıyıcı ve sol/sağ tutunulan hareketli node (her biri kimlik + gönderenin dünyasındaki konum/dönüş, v4; ~45–93 byte). Kimlikler `SceneObjectId`, tablo `MovingSurfaceRegistry`; alıcı tarafı henüz yok (MPG3) |
| `RoomEntered` | Oda değişince | Güvenilir | Oda ID |
| `FlagCaptured` | Bayrak alınınca | Güvenilir | Oda ID, yeni sayaç |
| `Penalty` | 3. bayrakta | Güvenilir | Rakibin gideceği oda |
| `ProgressSync` | Bağlanınca / yeniden bağlanınca | Güvenilir | Oda, sayaç, alınmış bayraklar, süre |
| `Finished` | Son oda bitince | Güvenilir | Süre |
| `Death` | Hareketli bir tehlike öldürünce | Güvenilir | Öldüren tehlikenin kimliği + ölüm anındaki konum/dönüş (v4, MPG2). Sabit ya da bilinmeyen öldürende yollanmaz. `PlayerHealth.LastKiller` (`DeathZone` yazar) okunur |
| (v9) | — | — | Mesaj değişmedi; hareket fiziği değiştiği için sürüm arttı (CM14) |
| `Snapshot` v8 ekleri | Her snapshot | Güvenilmez | Kanca baytının boş bitlerinde ters yerçekimi, dash hakkı bitti, sapan hakkı bitti (HG4); paket büyümez |
| `Snapshot` v11 eki | Ölçek 1, 1 değilken | Güvenilmez | Gövde ölçeği (`BodyScale`, eksen başına 1 bayt, 0.01 adım; `GhostBodyScale`). Yarış kaydında aynı alan (kayıt sürüm 3; 1 ve 2 de okunur). Hayalet ayak pivotlu `Squash` ara objesini kurup ölçeği uygular (KH8). Çömelikken ölçek yerine `DuckMarker` (1.15, 0.6) yazılır; hayalet bunu çömelme animasyonuna çevirir (BA5, biçim değişmedi) |
| `DashTrap` | Tuzak hakkı varken dash bitince | Güvenilir | Tuzak kimliği (gönderende artan), oda ID, başlangıç, bitiş (protokol v7, DT2) |
| `TrapSprung` | Tuzak alıcıyı öldürünce | Güvenilir | Tuzak kimliği (v7) |
| `Ready` | Sahne yüklenince | Güvenilir | Yok (protokol v2, MP 7); iki taraf görünce 3 sn geri sayım |
| `Leave` | Pause menüsünden Quit | Güvenilir | Yok (protokol v5, MPP2). Alıcı 30 sn kopma beklemeden lobiye döner; kendiliğinden kopmadan (ağ, çökme) ayrılır. Yerel bitirdiyse yok sayılır (`pause.md` "Çok oyunculu") |

Animasyon için `PlayerAnimationController`'ın animator'a yolladığı 8 değer yeterli: `Speed`, `IsGrounded`, `VerticalVelocity`, `IsSwinging`, `IsDashing`, `IsWallClimbing`, `IsWallSliding`, `DashTrigger`. **`DashTrigger` bir bool olarak değil, her dash'te bir artan `DashCount` sayacı olarak gider:** güvenilmez kanalda tek bir paket kaybolsa da alıcı sayacın değiştiğini görüp dash animasyonunu oynatır.

Hayalet gelen konumları göndericinin sıra numarasıyla sıralar ve ~100 ms gerisinden çizer (20 Hz'de bir paket kaybını tolere eder; gerekirse 30 Hz + 67 ms). "Işınlandı" biti gelince tampon temizlenir ve geçiş yapmadan yer değiştirir (ölüm ve ceza sonrası kaymasın).

## Oyuna bağlanma

**Lobi.** Gamepad ile gezilen ekran: mod (yarış / birlikte), Host / Katıl (Unity Transport'ta IP, Steam'de davet), kayıtlı yarış varsa "Devam et".

**Lobi ekranı.** `LobbyScreen` (düzen B, 14 Kasım'da kesinleşti; mockup `../ui-research/lobby-v1.html`): çapraz kirişle bölünmüş iki yarı, solda host (mavi silindir, P1), sağda join (kırmızı küp, P2). Sol çubuk / d-pad yarıyı seçer, A onaylar, B vazgeçer ya da geri döner, LB/RB mod, Y bağlantı, X devam et. Mantık `MultiplayerLobbyUI`'da kalır, ekran yalnız çizer (kurallar `LobbyScreenMath`, EditMode testli). Overlay canvas, tam sayı sanat pikseli (`UiPixelScale`), unscaled zaman. Durumlar:

- **Boşta:** seçilmeyen yarı betona soluklaşır, kiriş seçilmeyen yana kayar, seçili yarının şekli yükselir, şekiller hafifçe yüzer.
- **Rakip bekleniyor** (host, `OpponentPresent` yok): sağ yarı düz beton, üstünde soluk sarı çapraz bantlar yavaşça kayar (`UiHazard` shader'ı, `_GapAlpha` ile saydam aralık, `_Scroll` ile kayma), P2 kesik çizgili "?" küp, "WAITING FOR P2".
- **Rakip geldi** (`LobbyScreenMath.RivalArrived`, yalnız host'ta; istemci kırmızı küple başlar): bantlar solar, sağ yarı soldan sağa kırmızıya boyanır (`RightSweep`), küp yukarıdan düşer ve çakılır (gölge ofseti büyüyüp oturur). Vazgeçmek bu animasyonu tetiklemez.
- **Geri sayım lobide görünmez.** El sıkışma bitince (`Loading`) oyun sahnesi lobinin yerine yüklenir; 3-2-1 oyun sahnesindeki `RaceHud`'dadır. Mockup'taki sarı disk üstünde ekstrüde sayı (B3) bu yüzden lobiye konmadı (14 Kasım kararı). Lobiyi geri sayıma kadar tutmak oturum ve sahne akışını değiştirir, ayrı karar.

Başlangıç değerleri (gamepad ile ayarlanır, `LobbyScreen` Inspector'ında): bant hızı 6 sanat pikseli/sn, bant saydamlığı 0,35, düşüş yüksekliği 160, çakılma gölge büyümesi ×2; düşüş yayı (220, 22), boya süpürmesi yayı (60, 14). Düşüş ~0,5 sn, boya ~0,9 sn sürer. Oyun sahnesi lobinin yerine geçince lobi donup kapandığından, lobiden gelinirken `MultiplayerSession` sahne yüklemesini `LobbyArrivalHoldSeconds` (1 sn) bekletir (14 Kasım; iki pencerede doğrulandı: animasyon tam oynuyor, ardından iki taraf da `Racing`'e geçiyor). Bekleme sırasında host vazgeçerse ya da bağlantı düşerse sahne hiç yüklenmez, iki taraf lobide kalır. Geliştirici başlatıcısında (sahne zaten yüklü) ve yarış içi yeniden bağlanmada bekleme yok.

**Lobi hata plakası.** Kopma ve uyuşmazlık nedenleri (ör. Devam et uyuşmazlığı ~115 karakter) ink plakada iki satıra sarılır; daha uzunsa yazı 8 → 5 sanat pikseline küçülür (14 Kasım'a kadar tek satırdı, kenarlardan taşıyordu). Mesajlar hâlâ Türkçe, ekranın geri kalanı İngilizce (UR-12 kararı bekliyor).

**Oda takibi.** `Room.OnRoomEntered` olayı dinlenir. Bu olayın her oda girişinde çağrıldığı uygulamada doğrulanmalı; çağrılmıyorsa `RoomManager`'a ek bir olay konur.

**Oda sırası.** `Room.RoomId` sıra numarası olarak kullanılır; yeni alan yok. `OyunSirasi`'nda odalar sahnede oynanış sırasıyla numaralıdır: 1–85 ana yol (bitiş 85'te, `RoomNew-86`, kapının arkasında), 86 = `RoomNew-22` (öncesi 39), 87 = `RoomNew-97` (öncesi 13). Oda eklenince ya da sırası değişince numaralar yeniden verilmeli. Aşağısı `NewScene` içindir: 1–21 ana yol; `RoomNew-22` (ID 22, 6 Kasım'da 0'dan düzeltildi) oda 11'den sağa açılan, tek çıkışı 11'e dönen bir **yan oda**. Kullanıcı kararıyla (6 Kasım) onda da bayrak var. Cezada öncesi 11 sayılır (`RaceRules.PreviousRoomId`, oda grafiğinden). Eski `RoomNew-MayIncluded` sahneden silindi.

**Bayrak yerleri.** Bir editör menü komutu, `RaceFlagPoint`'i olmayan her odaya onu varsayılan yere koyar: bir sonraki odaya (`RoomId + 1`) giden `RoomTransitionTrigger`'ın hemen önü. Geliştirici sonra sahnede sürükleyip istediği yere taşır. Komut tekrar çalıştırıldığında yalnızca eksik odaları doldurur, taşınmış işaretlere dokunmaz. Böyle bir geçişi olmayan odalarda (21 son oda, 22 yan oda) işaret oda merkezine konur ve havada kalabilir; elle taşınmalı. İşaretler 6 Kasım'da 22 odaya kondu (`NewScene`).

**Hayalet görünürlüğü.** Rakibin odası senin odan ya da komşu odalarından biriyse görünür, değilse gizlenir. Opak ve tek renk (aşağıda); `Player` katmanında, gerçek oyuncunun arkasında.

**Hayaletin görünüşü: "Kâğıt kesik" (HK1–HK3, 2026-12-12).** Karar ve gerekçe: [`../hayalet-kagit-kesik-plani.md`](../hayalet-kagit-kesik-plani.md). İki hayalet de (MP rakibi ve kayıt hayaleti) aynı `GhostView`'dan kurulur; `CreateFrom` renk değil **rol** alır (`GhostRole.Rival` / `Recording`; üçüncü rol `Screen` hayalet ekranının tel kafes hayaletidir ve bu bölüm onu kapsamaz, bkz. [`ghost-screen.md`](ghost-screen.md)).

| Parça | Görünüş |
|---|---|
| Gövde, kollar, eller, göz bebeği, kırpma | opak tek mürekkep: rakip `#18a3c8`, kayıt `#3a3746` |
| Göz beyazı | kâğıt `#fff8e6` |
| Taç | **sarı kalır**; dash hakkı bitince 0,15 sn'de mürekkebe döner |
| İz, toz | aynı mürekkep, düz tek renk, `effectAlpha` 0,55; gövde kopyası yok |
| Çevresi | 2 CRT pikseli kâğıt kenar + gölge (bkz. [`player-outline.md`](player-outline.md)) |
| Ceza balonu | değişmedi |

Renkler `Resources/Multiplayer/GhostVisualSettings` (`GhostVisualSettingsSO`), shader `Sprites/Custom/GhostInk` (yalnız dokunun alfasını kullanır; gövdede taç renklerine uyan piksel sprite'ın sarısında kalır). Taç renkleri `PlayerColorController`'daki hedeflerle aynı olmalı. **Sapan hakkı artık hayalette görünmez:** eskiden elin rengi değişiyordu, eller artık tek mürekkep (`SlingshotExhausted` biti hâlâ geliyor, çizimde kullanılmıyor).

**Hayaletin izleri ve tozları (HZ1–HZ3, [`../hayalet-efekt-plani.md`](../hayalet-efekt-plani.md)).** Rakip ve kayıt hayaleti oyuncunun efektlerinin gölgesini çizer; ekran hayaleti hiç çizmez. Şekil, süre ve genişlik `PlayerEffectSettings`'ten okunur, boy `effectSize` (0,75) ve süre `effectLife` (0,65) ile çarpılır. Shader `Sprites/Custom/GhostEffect`: her piksel karede bir kez boyanır (stencil 128), mürekkep çizgiler boşluk olur. Tozun sıra numarası (−20) izinkinden (−19) küçüktür: önce çizilen görünür; ikisi de hayaletin ve oyuncunun arkasında. Her şey `[MP Ghost Effects]` kökünde, dünyada sabit; kâğıt kenara girmez.

Ağ mesajı ve kayıt biçimi aynı: hangi efektin çıkacağını `GhostEffectDetector` (saf mantık, `GhostEffectDetectorTests`, 20 ve 30 Hz) pozdan bulur.

| Efekt | Kural |
|---|---|
| Koşu tozu | Yerde ve hızlı, `RunInterval` arayla |
| Zıplama, iniş, sert iniş | Yerden yükselerek ayrılma; yere değme; son 0,12 sn'deki düşüş `HardLandSpeed` üstündeyse sert |
| Dash patlaması ve izi | `IsDashing` / `DashCount`; yön sonraki ilk harekette. Dash'in ortasında beliren hayalette patlama çıkmaz |
| Sallanma izi | `IsSwinging` |
| Sapan patlaması ve kurdelesi | `SlingPoseDetector.Launching`; iz hız `SlingshotSwapMinSpeed` altına inene, yere, duvara ya da node'a değene kadar |
| Sapanla çarpma | Uçuş, süresinin %60'ı dolmadan kesilip hız hemen düşerse; yüzey gidişin baskın ekseni |
| Hızlı düşüş izi | Düşüş `MaxFall` × 1,02 üstünde 0,06 sn |
| Launch pad izi | Yükseliş `JumpSpeed` × 1,2 üstünde 0,06 sn; dash, salınım, sapan ya da yerçekimi dönmesinden kalan hız sayılmaz |
| Hyper izi | Dash'ten en çok 0,25 sn sonra havada, yatay hız (`DashSpeed` + `SuperJumpH`) / 2 üstünde; `MaxRun`'a inince ya da yerde biter |
| Duvar zıplaması | Duvardan ayrılıp duvardan uzaklaşarak yükselme |

Çizilmeyenler: ani dönüş, kanca bırakma, doğma, wallbounce. Işınlanmada iz silinir (tozlar çıktıkları yerde kalır); ölüm, oda gizleme ve ceza balonunda iz ve toz silinir.

**Kayıt hayaletinin işareti (KR7, 2026-12-17).** Yalnız kendine karşı yarışın kayıt hayaletinde (`SelfRaceRoom` → `GhostView.CreateFrom(..., withMarker: true)`; varsayılan yok, MP rakibinde işaret çıkmaz) başın üstünde küçük bir kronometre diski durur. Tasarım ve ölçüler: `docs/ui-research/kendine-karsi-yaris/gosterge-isaret.html` C yönü. `GhostMarker` hayaletin çocuğudur: hayaletle birlikte çizilir, hayalet gizlenince (`SetVisible(false)`, ölü poz) kapanır, sıralaması hayalet gövdesiyle aynıdır (gerçek oyuncunun arkasında). Sprite kodda üretilir (`GhostMarkerSprite`: 9×10 ızgara, mürekkep disk, kâğıt ibreler, 1 px kâğıt kenar, sağ-alta hafif gölge; 1 doku pikseli = 1 CRT pikseli, nokta filtre). Konum hayalet sprite sınırının 2 CRT piksel üstü; ters yerçekiminde baş tarafına (altına) geçer, glif dönmez. Hareket: her 0,6 sn'de 1 piksellik adım bob (yay yok), görününce 0,22 sn pop (0 → 0,5 → 1,35 → 1,15 → 1). Ayarlar `GhostVisualSettingsSO`'da (`markerPaper`, `markerShadow`, `markerPixelsPerUnit`, `markerGapPixels`, `markerBobSeconds`, `markerPopSeconds`); mürekkep hayaletin rolünden gelir. Saf hesap `GhostMarkerMath`, testler `GhostMarkerTests`. Gamepad ile okunurluk, ters yerçekimi konumu ve bob gözle bakılmadı (KR9). Sistem belgesinin tamamı KR8'de (`self-race.md`) yazılacak.

![Kâğıt kesik hayalet, oyun ölçeği](../ui-research/hayalet/hk-oyun-olcegi.png)

**Ceza akışı (balon, 2026-11-24).** Ceza ölüm gibi görünmesin diye iris yerine **balonla geri taşınma** var (tasarım ve gerekçe: [`../multiplayer-ceza-balonu-plani.md`](../multiplayer-ceza-balonu-plani.md)). `RespawnManager` hep aynı odada doğurur, ceza oda değiştirir; bu yüzden multiplayer assembly'de ayrı bir akış olur (`PenaltyHandler.ApplyAsync`):

1. **Kalkış + şişme (0,35 sn).** `OnStartRespawn` (oyuncu donar), `PlayerCollider` kapanır, oyuncu 1,5 birim yükselir, çevresinde balon şişer.
2. **Yolculuk (2,5–5 sn).** `PenaltyBubblePath`: oyuncu → iki oda arasındaki `RoomTransitionTrigger`'ın merkezi (kapı) → hedef odanın `InitialCheckpoint`'i + 1,5 yukarı. Süre `clamp(yol / seyirHızı)`, hız yumuşak başlar ve biter (`PenaltyBubbleMath.Ease`), yola dik küçük bir salınım biner. Kamera balonu normal takip eder; `PlayerRigidbody.position` da yazılır çünkü takip hedefi onu okur.
3. **Kapıda (0,5 sn, balon bekler).** Normal oda geçişinin aynısı: `LevelResetManager.ResetAll` + `RoomStateReset.ResetRoom(hedef, ayrılınan)`, `PrepareForTransition` + `PanAndZoomCameraAsync` + `FinalizeTransition`, ardından `RoomManager.TransitionToRoom(hedef)` (`OnRoomEntered` → `RaceSession` odası güncellenir). Sıfırlamalar checkpoint etkinleşmeden yapılır.
4. **Varış.** Balon 0,3 sn durur, patlar; checkpoint etkinleşir (sonraki ölüm orada), `PlayerCollider` açılır, `OnEndRespawn` oyuncuyu `NormalState` + `AirEntry.Fall` ile düşürür.

Kapı, ayrılınan odada hedefe açılan **ya da hedefte ayrılınana açılan** tetikleyicidir (geçişler çoğunlukla tek yönlü kurulu: 4 → 5 kapısı yalnız oda 4'te durur); 1–22 odanın hepsinde bulunur (`PenaltyHandler.TryFindDoor`). Bulunamazsa düz çizgiye düşer, geçiş yolun ortasında yapılır ve uyarı yazar. Balon boyunca collider kapalıdır: asit, `DeathZone`, testereler, checkpoint ve oda kapıları oyuncuya dokunmaz. Pause bu sürede zaten kapalıdır (`PlayerController.IsPaused`). İptalde (handler yok edildi, sahne değişti) balon silinir, collider açılır, oyuncu serbest kalır.

Ayarlar `Resources/Multiplayer/PenaltyBubbleSettings` (`PenaltyBubbleSettingsSO`): süreler, mesafeler, salınım, esneme, ses ve titreşim bağlantıları, balon materyali. Değerler başlangıçtır; his testi BB7'de.

**Görsel (BB4).** `PenaltyBubbleView` + `Sprites/PenaltyBubble` shader'ı (`Assets/Shader/PenaltyBubble.shader`, `LiquidLightCommon.cginc` paletini kullanır): hafif saydam pus, kenara doğru büyüyüp birleşen halftone noktalar, yanardöner ince kenar, üst-solda parlak yay; nokta ızgarası ve yay balon dönüp esnerken dünyaya sabit kalır (`_Rot`). Şişerken `InflateScale` (OutBack), uçarken hız yönünde esner (`StretchAmount`, ≤ %15), patlarken 0,4 sn'lik halka dışa yayılıp solar. Materyal atanmamışsa düz daireye düşer. **Uçma pozu:** Animator'da durum yok; oyuncu kökü z ekseninde gidiş yönüne ~70° yatırılır (gövde, gözler ve kollar birlikte), kalkışta yatar, varışta dikleşir, patlamada ve iptalde tam sıfırlanır.

**Ses ve titreşim (BB5).** `PenaltyBubbleSettingsSO` üç `AudioCueSO` tutar (şişme "bloop", yolculuk döngüsü, "pop"; hepsi 2D, SFX grubu) ve `SFX-Play`/`SFX-Stop` kanallarına yollar; döngü varışta ve iptalde `SFX-Stop` ile durdurulur. Titreşim `PenaltyVibrationSettingsSO` (şişme ve patlama, hafif). Sesler **yer tutucu**: `Assets/Audio/SFX/Penalty/generate_penalty_sfx.py` ile sentezlendi (lisans sorunu yok), kulakla değiştirilecek. `PenaltyBubbleAssetsTests` eksik atamayı yakalar (kod eksik atamayı sessizce atlar).

**Rakip balonu görür (BB6, protokol v6).** `SnapshotMessage.InBubble` ikinci bayrak baytının (yüzey bitleri) boş bitindedir, paket büyümez. `PenaltyHandler.IsInBubble` → `LocalPlayerBroadcaster.InBubbleSource` → snapshot. Balonda hız sıçraması (uzun odada 100 b/sn'yi geçer) `Teleported` sayılmaz, hayalet yumuşakça süzülür. Alıcıda `GhostPose.InBubble`; `GhostView` rakip görünürken çevresine soluk (%60) aynı balonu çizer, bit kapanınca patlatır, hayalet gizlenirse (başka oda) hemen kaldırır. Hayalet de yatar (HG5): açıyı kendi konum farkından bulur, poz ağdan gelmez.

Ceza, oyuncu ölüyken, duraklatılmışken ya da oda geçişinin ortasındayken o bitene kadar bekletilir; balondayken gelen ikinci ceza kuyrukta kalır, patlamadan sonra yeni balon bir önceki odaya gider.

## Dash tuzağı

Tasarım ve gerekçe: [`../multiplayer-dash-tuzagi-plani.md`](../multiplayer-dash-tuzagi-plani.md). Kod `Multiplayer/Trap/`, yalnız yarış modunda kurulur.

- **Önde mi:** `RaceRules.ProgressRank` (ana yolda `RoomId`, yan oda asıldığı odayla aynı: 22 = 11). Oda komşuları `RaceSession.NeighborRoomsOf` ile sahneden. Rakibin odası bilinmiyorsa önde sayılmaz. Haklar birikir (`LocalTrapCharges`), kayda girmez.
- **Kayıt (gönderen):** `DashTrapRecorder` (PlayerController'dan sonraki FixedUpdate) + `DashTrapTracker`. Çizgi dash'in başladığı odaya kırpılır; 2 birimden kısaysa (kısa dash'in tuzağı topa benziyordu), dash ölümle ya da ceza balonuyla kesildiyse hak harcanmaz.
- **Tuzak (alıcı):** `DashTrapField` + `DashTrap`: `SpikePath.prefab` çizgi şeklinde, hedef odanın `Room.DynamicContent`'i altında, rakibin renginde (host mavi, istemci kırmızı). Diken boyu 0,4, öldürme alanı 0,6 birim kalın. Diken yolu collider'ı uçlardan kısalır: diken boyu büyütülür de en kısa çizgide alan kalmazsa `DashTrap.Spawn` çizgiyi ortasından uzatır. Alıcının o anki odasındaysa 0,6 sn'de büyür ve büyürken öldürmez. Yalnız öldürdüğünde kaybolur (`PlayerHealth.LastKiller`); başka ölüm, ceza ve oda sıfırlaması dokunmaz.
- **Görünüm (2026-12-25, Efekt Stüdyosu "Yırtılan kâğıt"):** büyürken çizgi boyunca kâğıt yırtığı açılır (`TrapTear`, tuzağın çocuğu), dikenler büyümenin %45'inden sonra yükselir. Öldürmeye başlama anı (0,6 sn) aynı. Ayar: `Resources/VFX/HazardFxSettings.tearSize`. Dikenler yükselene kadar `SpikePath` çizimi gizlenir, yırtığın köşeleri yuvarlaktır.
- **Geri bildirim (gönderen):** pist şeridinde flamaların sağında diken işareti ("x2"), tuzak bırakılınca ~1,5 sn soluk kesik kontur (`DashTrapMarker`), `TrapSprung` gelince "rival hit your trap" bandı, ses (yer tutucu: balon patlaması) ve titreşim. Tuzak hakkı veren 3. bayrakta ceza bandı çıkmaz.
- **Ayarlar:** `Resources/Multiplayer/DashTrapSettings` ve `DashTrapVibrationSettings`. Değerler başlangıçtır; his testi DT5.

## Kayıt ve bağlantı kopması

**Kayıt.** Her oyuncu kendi ilerlemesini ayrı bir dosyaya yazar (`Application.persistentDataPath`): yarış kimliği, mod, rakip, oda, bayrak sayacı, alınmış bayraklar, süre. Oda girişinde, bayrakta ve cezada yazılır.

> **Şimdilik kapalı (2026-11-24).** `RaceSaveStore.Enabled` varsayılan `false`: varsayılan yola yazılmaz, lobi kaydı okumaz, bu yüzden "Devam et" düğmesi hiç görünmez ve iki taraf her seferinde yeni yarış başlatır (iki tarafın Devam et seçimi uyuşmayınca el sıkışma kopuyordu). Yarış içi kopup yeniden bağlanma kayıttan değil bellekteki oturumdan sürdüğü için etkilenmez. Geri açmak için `RaceSaveStore.Enabled = true`; kayıt kodu aynen duruyor. Aşağıdaki "Devam etme" anlatımı sistem açıkken geçerlidir.

**Devam etme.** Lobide kayıt varsa "Devam et" düğmesi görünür (açıkken mod kayıttan gelir). İki taraf da Devam et açıkken Host / Katıl der; `Hello.Resume` ve yarış kimlikleri karşılaştırılır. Uyuşmazsa iki taraf da kendi lobisinde açık bir mesaj görür; uyuşursa `ProgressSync` ile durumlar paylaşılır ve her oyuncu kendi kayıtlı odasının başlangıcına konur. Yarış bitişi henüz yok; kayıt silinmez, Devam et kapatılıp yeni yarış başlatılınca üzerine yazılır.

**Kopma.** Oturum katmanı 3 saniye rakipten paket gelmezse rakibi "koptu" sayar (taşıyıcıdan bağımsız); taşıyıcının kopma olayı da aynı yola girer. Hayalet gizlenir, "Rakip bağlantısı koptu, bekleniyor… (N)" yazısı çıkar. Adil kalsın diye oyuncu dondurulur (`OnStartRespawn`, geri sayımdaki gibi) ve süre durur. Host yeniden dinler, istemci saniyede bir yeniden katılmayı dener. 30 saniye içinde rakip dönerse el sıkışma yenilenir ve 3-2-1 ile sürer; dönmezse kayıt alınır ve lobiye dönülür.

**Sürüm uyuşmazlığı.** Protokol sürümleri farklıysa bağlantı baştan reddedilir.

## Testler

- **EditMode:**
  - mesajların yazılıp okunması;
  - `RaceSession` kuralları (bayrak bir kez, 3'te ceza ve sayaç sıfırlanması, oda 1'de boşa giden ceza, birlikte modunda ceza yok);
  - `InMemoryTransport` ile iki oturum arasında uçtan uca akış;
  - kayıt dosyasının yazılıp okunması.
- **PlayMode:**
  - ceza sonrası oyuncunun ve kameranın önceki odada olması;
  - hayaletin oda görünürlüğü;
  - mevcut 36 kuralın hâlâ yeşil olması.
- **Elle:**
  - Aynı bilgisayarda iki kopya: Multiplayer Play Mode paketi (yalnız editör, oyuna girmez) ya da bir build + Editor.
  - En sonda iki bilgisayar ve iki Steam hesabı. İkinci hesap ücretsiz açılabilir; hiç harcama yapılmamış "sınırlı" hesap arkadaşlık isteği gönderemez ama kabul edebilir.

**Gövde animasyonu eşliği (BA9).** `GhostParityTests` oyuncuyu sahte girdiyle oynatır ve üç hayaleti (rakip: 20 Hz mesaj + ara değer; kendi kaydı: 30 Hz; hayalet ekranı: 60 Hz) oyunun kendi yollarından besleyip Animator durumunu, sprite şeridini, bakışı ve takla açısını karşılaştırır. Bilinen farklar: itme, bekleme ve duvar yorgunluğu hayalette yok; ekran hayaletinde uçurum kenarı yok. Ayrıntı: [`movement-core.md`](movement-core.md).

## Aşamalar

Her biri tek akşamlık (Cuma, `#code`), sırayla:

0. **Steam'i iki bilgisayarda dene** (MP 9'un kodu 7 Kasım'da yazıldı, bu testi bekliyor): iki bilgisayar, iki Steam hesabı, ikisinde de Steam açık; build lobisinde "Bağlantı: Steam", host Host ol → davet, diğeri daveti kabul eder. Bkz. [`../multiplayer-arkadasla-test.md`](../multiplayer-arkadasla-test.md).
1. Multiplayer assembly'leri, `IRaceTransport`, `InMemoryTransport`, `RaceMessages` ve testleri
2. `RaceSession` kuralları ve testleri
3. `UnityTransportAdapter` ve iki kopyanın bağlanması
4. `LocalPlayerBroadcaster` ve `GhostPlayer` prefab'ı
5. `RaceFlagPoint`, yerleştirme komutu, `RaceFlag`; önce `RoomNew-22`'nin ID'si 22 yapılır (bayrak yeri `RoomId + 1` ile bulunur, ve ID 0 "bilinmiyor" ile karışıyor); ardından geliştiricinin `#level` akşamı: bayrakları yerleştirmek
6. Ceza akışı ve PlayMode testi
7. Lobi sahnesi ve multiplayer HUD
8. Yarış kaydı, devam etme, kopma yönetimi (`RaceSession`'a kayıttan yerel durumu geri yükleme eklenir; ilk bağlantı dahil her bağlantıda `ProgressSync` yollanır, yoksa rakip ilk odada "bilinmiyor" görünür)
9. `SteamTransport` (AppID 480), Steam daveti; yarış bitişi ve sonuç ekranı (7 Kasım)

## Kapsam dışı

- Rastgele eşleşme (yalnızca arkadaşla oynanır).
- Hile koruması.
- İkiden fazla oyuncu.
- Fiziksel etkileşim (itme, birbirine tutunma, paylaşılan platformlar).
- Tek kişilik kayıt sistemi (ayrı bir iş; yarış kaydı ondan bağımsız tasarlandı).
