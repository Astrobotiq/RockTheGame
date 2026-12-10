# Multiplayer cezası: dash tuzağı

*Oluşturma: 2026-12-05 (Opus tasarımı; uygulama Sonnet oturumunda). Durum: **kurallar kullanıcıyla kararlaştırıldı, kod yok.** İlgili: [`systems/multiplayer.md`](systems/multiplayer.md) (Ceza, Mesajlar), [`multiplayer-ceza-balonu-plani.md`](multiplayer-ceza-balonu-plani.md), `Death/SpikePath/`, GDD §9.*

## Sorun

Bugün 3. bayrağı alan oyuncu rakibini her durumda bir oda geri yollar. Öndeki oyuncu zaten geride olanı daha da geri atınca fark büyür; kullanıcıya göre bu çok acımasız (2026-12-05). Fikir taraması dört agent'la yapıldı (geride kalanı güçlendirme, ilerlemeyi silmeyen cezalar, karar/risk, araştırma); kullanıcı kendi fikrini seçti: öndeki oyuncu rakibi geri atmaz, onun dünyasına **tek seferlik bir diken tuzağı** kurar.

## Kurallar (kullanıcı kararı, 2026-12-05)

3. bayrak alındığında sayaç bugünkü gibi 0'a döner. Sonra **gönderen**, bildiği iki odanın ilerlemesini karşılaştırır:

| Durum | Ne olur |
|---|---|
| Gönderen **önde** | Ceza yok. Gönderen **tuzak hakkı** kazanır. Bir sonraki dash'inin yolu rakibin dünyasında diken yolu olur. |
| **Aynı oda** | Bugünkü ceza: rakip balonla bir oda geri. |
| Gönderen **geride** | Bugünkü ceza: rakip balonla bir oda geri. |

- **İlerleme sırası:** ana yolda `RoomId`. Yan oda kendi öncesiyle aynı sayılır (`RaceRules.PreviousRoomId`; 22 → 11). Yani 22'deki oyuncuyla 11'deki oyuncu "aynı oda"dır. Gönderen, rakibin odasının komşularını kendi sahnesinden okur (iki taraf aynı sahneyi oynar).
- **Karar 3. bayrak anında verilir.** Rakip sonra öne geçse de kazanılan hak durur. Rakibin bilinen odası birkaç yüz ms eski olabilir; kabul edilir.
- **Hak birikir mi:** dash atmadan 3 bayrak daha toplanırsa hak 2 olur, sonraki iki dash'in her biri ayrı tuzak kurar. Aynı anda birden çok tuzak olabilir.
- **İstismar serbest:** öndeki oyuncu bilerek geri dönüp dar bir geçide dash atabilir. Bedeli kendi zamanı.
- **Birlikte modunda** bayrak yok, bu sistem de yok. İlk odadaki rakibe oda cezası bugünkü gibi boşa gider; tuzak ise ilk odaya da kurulabilir.

## Tuzak

### Dash'ten çizgiye (gönderen tarafı)

- Dash düz bir çizgidir: `DashState` yönü baştan sabitler (`PlayerStatsSO.DashDistance` 5 birim, `DashDuration` 0,15 sn).
- Hak varken dash başlayınca (`PlayerController.CurrentState is DashState` geçişi) oyuncunun konumu **başlangıç** olarak alınır. Dash bitince (state değişince) gerçek konum **bitiş** olur. Duvara çarpan ya da hyper'la kesilen dash daha kısa bir çizgi verir. Bu doğru davranış, çünkü çizgi oyuncunun gerçekten geçtiği yer.
- Çizgi, dash'in başladığı odanın sınırlarına kırpılır (dash bir oda geçişinin üstünden atılırsa öbür odaya taşmaz). 2 birimden kısa kalan çizgi tuzak sayılmaz ve hak harcanmaz (kullanıcı, 2026-12-07; ilk karar 0,5 idi).
- Runtime'a dokunulmaz: `CurrentState` zaten public okunuyor. Kayıt multiplayer assembly'sinde (`LocalPlayerBroadcaster`'ın yanında ya da ayrı bir `DashTrapRecorder`).

### Mesajlar (protokol v6 → v7)

| Mesaj | Ne zaman | Kanal | İçerik |
|---|---|---|---|
| `DashTrap` | Hak varken dash bitince | Güvenilir | Tuzak kimliği (gönderende artan sayı), oda ID, başlangıç (Vector2), bitiş (Vector2); ~22 bayt |
| `TrapSprung` | Tuzak alıcıyı öldürünce | Güvenilir | Tuzak kimliği |

Kimlik, `TrapSprung`'ın hangi tuzağı kastettiğini gönderene söyler (aynı anda birden çok tuzak olabilir).

### Rakibin dünyasında (alıcı tarafı)

- Alıcı, gelen çizgide bir `SpikePath` kurar: `shape = Line`, `lineLength = |bitiş − başlangıç|`, konum başlangıçta, açısı çizgi yönünde, ardından `Rebuild()`. Görünüm ve öldürme alanı mevcut diken yolunun aynısı (`SpikePathSettingsSO`, `DeathZone`). Varsayılan ayarlar bir prefab'da (`Resources/Multiplayer/DashTrap` ya da bir `DashTrapSettingsSO`).
- Nesne hedef `Room`'un altına konur: oda uyuyunca tuzak da uyur, oyuncu o odaya varınca görünür. Rakibin odası tuzağın odasından ileride olsa da kurulur (ceza onu geri getirebilir).
- **Büyüyerek çıkış:** tuzak odası alıcının o anki odasıysa (rakip yetişmişse), dikenler ~0,6 sn'de büyür ve büyürken öldürmez. Uyuyan odaya kurulan tuzak doğrudan tam boy olur.
- **Tek seferlik:** `PlayerHealth.OnDeath` içinde `LastKiller` bu tuzaksa tuzak kaybolur (kısa bir kırılma/solma efekti) ve `TrapSprung` gider. Başka bir şeyle ölünürse tuzak yerinde kalır. Ölüm anında yok edildiği için oyuncu yeniden doğduğunda aynı tuzak bir daha öldüremez.
- **Sıfırlanmaz:** `LevelResetManager.ResetAll`, `RoomStateReset` ve oda cezası tuzağa dokunmaz. Yalnızca tuzak öldürünce gider. Yarıştan çıkılınca sahneyle birlikte gider. Kayıt kapalı olduğu için (`RaceSaveStore.Enabled = false`) tuzaklar kaydedilmez.
- **Güvenli bölge yok.** Checkpoint'in üstüne düşen tuzak bile en fazla bir kez öldürür ve oyuncu yeniden doğmadan yok olur, zinciri yoktur (kullanıcı, 2026-12-05). Geriye kalan tek uç durum: başka bir sebeple ölen rakibin, üstüne tuzak düşmüş bir checkpoint'te doğar doğmaz ölmesi. Bu da tek bir ek ölüm; kabul edildi.

### Geri bildirim

- **Gönderen:** hak varken HUD'daki bayrak sayacının yanında bir diken işareti yanar (hak 2 ise ×2). Dash bitince kendi dünyasında, çizginin olduğu yerde 1–2 sn kalan soluk bir kontur belirir (`GhostOutline` çizgi stili yeniden kullanılabilir). `TrapSprung` gelince kısa bir bildirim, ses ve titreşim.
- **Alıcı:** tuzak görünür bir diken yoludur, ayrı bir uyarı gerekmez. Öldürünce kırılma efekti tuzağın rakipten geldiğini söylemeli (rakibin rengi, ör. host mavi / istemci kırmızı). Bunun görseli ve sesi ayrı bir karar.
- `ui-motion.md` kuralı geçerli: HUD işareti belirirken ve harcanırken hareket eder.

## Uygulama sırası

| Kod | İş | Kabul |
|---|---|---|
| DT1 | `RaceRules.ProgressRank` (yan oda öncesine eşit) ve `RaceSession.OnLocalFlagReached`: önde ise `Penalty` yerine tuzak hakkı artar (`LocalTrapCharges`), değilse bugünkü `Penalty` | EditMode: önde → hak +1 ve `Penalty` yok; aynı oda ve geride → `Penalty`; 22 ↔ 11 aynı oda; hak birikir |
| DT2 | `DashTrapMessage`, `TrapSprungMessage`, codec, `RaceProtocol.Version = 7`; gönderende dash kaydı, oda kırpma, hak harcama | EditMode: codec gidiş-dönüş; kırpma ve kısa çizgi saf fonksiyonla test; `InMemoryTransport` ile uçtan uca mesaj |
| DT3 | Alıcıda tuzak kurulumu (`SpikePath` Line, oda altına), büyüyerek çıkış, tek seferlik öldürme, `TrapSprung` | PlayMode (kullanıcı onaylar): tuzak öldürür, ikinci kez öldürmez, başka ölümde kalır, ceza/oda sıfırlamada kalır |
| DT4 | HUD hak işareti, gönderende kontur, `TrapSprung` bildirimi/ses/titreşim; `systems/multiplayer.md` güncellemesi | İki pencerede deneme: işaret, kontur, bildirim görünüyor |
| DT5 | İki pencere testi ve gamepad his testi (kullanıcı) | Tuzak adil hissettiriyor mu, büyüme süresi, kontur okunuyor mu |

## Açık sorular (uygulamayı engellemez)

- Tuzağın görünüşü normal diken yolundan farklı olsun mu (rakibin rengi, `Quartz` stili)? Başlangıç: normal `SpikeStyle.Soft`, rengi rakibin renginde.
- Hak çok uzun süre kullanılmazsa (ör. oyuncu dash atmadan iki oda geçerse) sönmeli mi? Başlangıç: sönmez.
