# Playtest kaydı planı

> 2026-12-27. Görevler `TASKS.md` → Active → "Playtest kaydı" (PK1–PK7).

## Ne

Yanımızda oynamayan tester'ın oturumu, onun bilgisayarında build klasörüne kaydedilir. Oyuncu klasörü zipleyip yollar, biz projede açıp inceleriz. Cevaplanacak sorular:

- Oyuncular en çok hangi odada, odanın neresinde ve neden ölüyor?
- Ölümden önceki 10 saniyede ne yaptılar? (hayaletle izlenir)
- Hangi odada takıldılar, nerede bıraktılar?

## Kararlar

Kullanıcının verdiği (2026-12-27):

1. **Dosya, sunucu değil.** Kayıt build'in olduğu klasöre yazılır, oyuncudan elle istenir. Google Sheets ve otomatik gönderme yok.
2. **Oturum boyu:** oyun açılınca başlar, bırakılınca biter.
3. **Hareketler de kaydedilir;** ölümden önceki 10 saniye izlenebilir olmalı.

Teknik varsayımlar (değiştirilebilir):

4. **Hareket bütün oturum boyunca, saniyede 15 kare** (kullanıcı kararı; yarış hayaletleri 30). Ayrı bir "son 10 saniye" tamponu yok; 10 saniye okurken kesilir. Biçim kare başına 23–41 bayt, saatte yaklaşık 1–2 MB. Böylece ölmeden takılmalar da görünür.
5. **Yalnız playtest build'inde.** `PLAYTEST_LOG` tanımı build sırasında `BuildPlayerOptions.extraScriptingDefines` ile verilir; `ProjectSettings` değişmez. Editörde, normal build'de ve Steam sürümünde kayıt yok.
6. **Kayıt oyunu asla bozmaz.** Yazma hatasında kayıt kapanır, log'a bir satır düşer, oyun sürer.
7. **Kişisel veri yok.** Kayıtta isim, e-posta, bilgisayar adı bulunmaz. `OKU-BENI.txt` oynayışın kaydedildiğini söyler; kullanıcı da tester'a baştan söyler.
8. **Çok oyunculu oturum da kaydedilir**, `mode` alanıyla ayrılır. Rapor varsayılan olarak yalnız tek kişiliği sayar (ceza ışınlaması ve rakip etkisi ölçüyü bozar).

## Dosyalar

Her oturum ayrı klasör: `<exe klasörü>/PlaytestKayitlari/2026-12-27_21-40-05/`. Oraya yazılamıyorsa `persistentDataPath/PlaytestKayitlari/`.

| Dosya | İçerik |
|---|---|
| `events.jsonl` | Satır başına bir olay |
| `moves.bin` | Art arda hareket blokları |

**Saat:** `t`, ölçekli oyun saati (`Time.deltaTime` toplamı; pause ve hit-stop'ta durur). Olaylar ve kareler aynı `t`'yi kullanır, ölüm anı kareyle böyle eşleşir. `real`, gerçek geçen süre.

**Olaylar** (hepsinde `t`, `real`, `type`):

| type | Alanlar |
|---|---|
| `session` | biçim sürümü, build bilgisi (PK3), oturum için rastgele kimlik |
| `scene` | sahne adı, `mode` (single / multiplayer) |
| `room` | `roomId`, oda nesnesinin adı, önceki oda |
| `death` | `roomId`, oda adı, odanın yerelinde konum, neden, öldüren nesnenin adı, son karedeki hız, odaya gireli geçen süre |
| `end` | temiz kapanış; yoksa oyun çökmüş ya da zorla kapatılmıştır |

Oda **adı** da yazılır, çünkü `roomId` sahneye göre değişiyor (oda 24, `OyunSirasi`'nda 63).

**`moves.bin` bloğu:** bayt uzunluğu (int32), blok başlangıcı `t` (float), `GhostRecordingCodec.Encode` çıktısı. Her 5 saniyede bir blok eklenip diske geçirilir: çökmede en fazla son 5 saniye kaybolur ve kodlayıcının bir saatlik kare sınırına takılınmaz. Yarım kalan son blok okunurken atılır.

**Koordinat:** konum ve kanca uçları, karenin kendi odasının yerelinde (`RoomSpace.ToLocal`). Oda sahnede taşınsa da kayıt doğru yere oturur.

## Kullanılacak hazır parçalar

- `SelfRace/PlayerFrameReader`: oyuncudan `RecordedFrame` okur.
- `SelfRace/GhostRecording.cs`: `GhostRecorder`, `GhostRecordingCodec`, `GhostRecordingSampler`.
- `SelfRace/RoomSpace`: dünya ↔ oda yereli.
- `Multiplayer/Ghost/GhostView`: hayaleti çizer.
- `PlayerHealth.OnDeath` / `LastKiller`, `RoomManager.CurrentRoomChanged`.
- `Editor/AttemptTrail`: Scene view'da iz ve çarpı çizimi (örnek).
- `Multiplayer/Lobby/MultiplayerBuild`: Windows build'i.

`GhostScreen/RollingGhostRecorder` kullanılmaz: yalnız Editör'de derlenir ve karar 4 yüzünden gerekmez.

**Yer:** `Assets/Scripts/New-Scripts/Playtest/`, assembly `RockTheGame.Playtest` (referanslar Runtime, Multiplayer, SelfRace). Diğer runtime assembly'leri onu bilmez. Okuma ve yazma kodu her zaman derlenir (test ve rapor için); yalnız oyunda kendini başlatan kısım `#if PLAYTEST_LOG && !UNITY_EDITOR` içindedir.

## Görevler

### PK1: Dosya biçimi ve ölüm nedeni (#code)
- Olay ve hareket bloğu yazıcısı/okuyucusu; oyuncuya bağlı olmayan saf kod.
- Ölümden önceki N saniyeyi kesen yardımcı: `(kareler, t, 10 sn)`. Önceki ölümün gizli karelerinde durur, eski hayata taşmaz.
- `PlayerHealth`'e `NoteCause(string)` ve `LastCause`; `LastKiller` gibi `OnDeath`'ten sonra temizlenir. Bugün `LastKiller` şu üç yerde boş kalıyor, birer satır eklenir: `PauseMenuPanel` Retry → `retry`, `RoomSunTimer` → `sun`, `SelfRaceRoom` → `ghost-won`. `DeathZone` ölümü → `hazard`, hiçbiri değilse `unknown`.

**Bitti:** EditMode testleri: gidiş-dönüş, yarım son blok, bozuk satır, kesme sınırları (10 saniyeden kısa hayat, arka arkaya ölüm). Ölüm akışı aynı, ilgili testler geçiyor.

### PK2: Oyundaki kaydedici (#code) — PK1'den sonra
- Sahneler arası yaşayan tek nesne, kendi kendini kurar; sahnelere ve `Player.prefab`'a dokunulmaz.
- Sahne yüklenince `PlayerController`, `PlayerHealth` ve `RoomManager`'ı bulup abone olur, sahne gidince bırakır. Ana menüde beklemede kalır.
- `PlayerFrameReader` her oyun karesinde okunur, 15 Hz yalnız yazma sıklığıdır (`GhostRecorder(15f)`): kısa dash'ler dash sayacından kaçmaz. Ara kareler izlerken `GhostRecordingSampler` ile doldurulur.
- Oyuncu ölünce nesnesi kapanır, bu yüzden okuma oyuncunun üstünde değil bu nesnede. Ölümde hız son okunan kareden alınır.
- Oyun kapanırken kalan kareler ve `end` yazılır.

**Bitti:** PlayMode testi geçici klasöre yazdırır: iki oda ve bir ölüm sonrası olaylar doğru sırada, ölüm anının karesi `moves.bin`'de var. Yazılamayan klasörde oyun hatasız sürüyor.

### PK3: Playtest build'i (#code) — PK2'den sonra
- Menü `Rock The Game/Build/Windows (playtest)`, çıktı `Builds/Playtest/`. Build kodu `MultiplayerBuild` ile ortaklaşır, kopyalanmaz.
- Exe'nin yanına `playtest-build.json`: tarih, commit, kaydedilmemiş değişiklik var mı, oda prefab'larının dosya özeti. Oturum bunu `session` olayına kopyalar.
- `OKU-BENI.txt`: oynayışın kaydedildiği ve `PlaytestKayitlari` klasörünün zipleneceği.
- Build almak uzun sürer ve Editör'ü kilitler; önce kullanıcıya sorulur.

**Bitti:** playtest build'i dosyaları üretiyor, multiplayer build'i üretmiyor.

### PK4: Rapor (#code) — PK1'den sonra
- Gelen klasörler repo kökünde `playtest-verisi/<tester>/<build>/` altına konur; klasör `.gitignore`'a eklenir.
- Menü `Rock The Game/Playtest/Rapor çıkar` (`unity command eval` ile de çağrılabilir) → `playtest-verisi/rapor.md`.
- Oda tablosu: giren oyuncu, **oyuncu başına ölüm**, geçme oranı, ortanca geçme süresi, burada bırakan, en sık neden ve öldüren. Ham ölüm sayısına göre sıralanmaz: ilk odalara herkes girdiği için yanıltır. `retry` ölümleri ayrı sütun.
- "Geçti": oyuncu odadan, daha önce girmediği bir odaya çıktı. Geri dönüş geçiş sayılmaz.
- Kümeler: birbirine 2 birimden yakın ölümler tek madde ("sol diken, 14 ölüm, 3 oyuncu").
- 3'ten az oyuncusu olan satır "az veri" diye işaretlenir.

**Bitti:** elle yazılmış iki oturumla EditMode testi; tablo beklenen sayıları veriyor.

### PK5: Ölümleri izleme aracı ve belge (#code) — PK1'den sonra
- Editör penceresi: oturum ve oda seç → ölüm listesi.
- Scene view: seçili odadaki bütün ölümler çarpı, seçilen ölümün son 10 saniyesi yol çizgisi.
- Play Mode'da **İzle**: `GhostView` ile son 10 saniye; oynat, durdur, zaman kaydırıcı, yavaş oynatma, sonraki ölüm. Kareler önce dünyaya çevrilir, sonra ara değer alınır (10 saniye iki odaya yayılabilir).
- Oda prefab'ının özeti build'dekinden farklıysa uyarı: "bu oda kayıttan sonra değişti".
- `docs/systems/playtest-kaydi.md` ve `systems/README.md` satırı.

**Bitti:** kaydedilmiş bir ölüm, aynı odada aynı noktada bitiyor.

### PK6: Kayıt testi (#test) — PK3'ten sonra
Playtest build'inde 10 dakika oyna; birkaç kez öl, bir kez menüden Retry, bir kez Alt+F4. Takılma hissediliyor mu, dosyalar oluşuyor mu, zipi yollamak tester için kolay mı?

### PK7: Rapor ve izleme testi (#test) — PK4, PK5 ve PK6'dan sonra
PK6'nın kaydını aç: ölümler hatırladığın yerlerde mi, 10 saniye ne olduğunu anlatıyor mu, rapor okunuyor mu? Sonra ilk gerçek tester'a yolla.

## Sınırlar

- **Hareketli platformların yeri kaydedilmez.** İzlerken hayalet doğru yoldadır ama platform başka yerde görünebilir.
- **Basılan tuşlar kaydedilmez.** "Bastım ama olmadı" anları hayaletten kesin anlaşılmaz.
- **Neden öldüğü tahmindir.** En kötü 2–3 oda için oyuncuya sormak ya da video istemek yine gerekir.

## Dışarıda

Otomatik gönderme, tuş kaydı, platform fazı, ses ve ekran kaydı. PK7'den sonra eksikliği hissedilirse ilk aday tuş kaydı.
