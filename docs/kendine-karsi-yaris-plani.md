# Kendine karşı yarış (kayıt hayaleti) planı

> 2026-12-06. Kaynak: `TASKS.md` → Someday "Hayalet kayıt (kendine karşı yarış)". Görevler `TASKS.md` → Active → "Kendine karşı yarış" (KR1–KR9).

## Ne

**Oda 24 kayıt odası:** oyuncu odayı geçerken hareketleri kaydedilir. **Oda 25 yarış odası:** oda 24'ün aynısı; oyuncu orada kendi oda 24 koşusunun hayaletine karşı yarışır. Hayalet bitişe oyuncudan önce varırsa oda baştan başlar. Amaç oyuncunun kendinden daha iyi olması.

Bu **multiplayer hayaleti değil.** Ağ yok, rakip yok, ceza yok. Multiplayer yarışında da **açık** (kullanıcı kararı); o zaman ekranda iki hayalet olabilir, bu yüzden ikisinin de üstünde **hangisi olduğunu söyleyen bir gösterge** olmalı (KR5/KR6).

**Oyundaki yeri (2026-12-26):** `OyunSirasi.unity`'de oda 24'ün hemen arkasında oda 25, sonra 29. Sahnedeki `roomId` 63 ve 64.

## Kararlar

Kullanıcının verdiği (2026-12-06):

1. **Oda 24 kaydeder, oda 25 yarıştırır.** Oda 25, `Assets/Prefab/New/Room/RoomNew-24 Variant.prefab`'ın prefab varyantı: oda 24'te sonradan yapılan değişiklik oda 25'e de geçer.
2. **Kayıt bir kez.** Oyuncu kayıt odasını bir kayıtta (save) bir kez bitirir; "en iyi koşu" yok. Tek kişilik kayıt sistemi henüz olmadığı için şimdilik oda 24 her bitişte dosyayı **üstüne yazar**; kayıt sistemi gelince dosya kayıt yuvasına bağlanır.
3. **Oda 25'te ölünce hayalet de baştan başlar.** Her deneme ayrı yarış. Buna uygun olarak oda 24'ten yalnız **son, başarılı deneme** kaydedilir: son doğuştan (odaya giriş ya da respawn) bitişe kadar; ölümler kayıtta yok.
4. **Hayalet önce biterse oda baştan.** Hayaletin kaydı bittiği anda oyuncu bitişe varmamışsa oda yeniden başlar (oyuncu doğuş noktasına, oda sıfırlanır, hayalet baştan). Kazanınca oyun akışı değişmez, oyuncu devam eder.
5. **MP'de açık**, göstergeyle.

Teknik varsayımlar (değiştirilebilir):

6. **Odaya göre konum.** Kayıt konumları ve kanca uçları oda 24'ün `transform`'una göre yerel saklanır, oynatırken oda 25'in `transform`'una göre dünyaya çevrilir. İki oda dünyada farklı yerde durabilir.
7. **Bitiş tetikleyicisi.** Odanın çıkışına konan `SelfRaceFinish` (BoxCollider2D trigger). Prefabda olduğu için oda 25'te de aynı yerel yerde. Oda komşuluğuna bağlı değil (TestRooms'ta odalar bağlı değil).
8. **Konum kaydı, girdi kaydı değil.** Poz saniyede 30 kez örneklenir (KR1). Girdi kaydı determinizm isterdi (hit-stop, DOTween, UniTask).
9. **Koşu saati ölçekli zamanla** (`Time.deltaTime`): pause ve hit-stop hem koşuyu hem hayaleti durdurur.
10. **Oda yeniden başlatma şimdilik ölüm akışıyla** (`PlayerHealth.Kill()`): sıfırlama, respawn ve hayalet yeniden başlatma bedavaya gelir. Ayrı bir "hayalet kazandı" efekti istenirse KR5 tasarımında.
11. **Hayalet görseli `GhostView`'dan**, başka renk ve nesne adıyla (`[Self Ghost]`; MP'ninki `[MP Ghost]`). `GhostView.CreateFrom`'a isteğe bağlı `tint` ve ad parametresi; MP çağrısı değişmez. `InBubble` hep false.
12. **Platformlar koşu başında sıfırlanır.** `PlatformController` oyunun genel saatiyle döner, odaya girişte sıfırlanmaz (yalnız ölümde). Kayıt ve yarış aynı fazdan başlasın diye `SelfRaceRoom` koşu başında (giriş ve respawn) odanın `IResettable`'larını `ResetToDefault` ile sıfırlar.
13. **Dosya:** `persistentDataPath/self-race/<courseId>.ghost` (editörde `self-race-editor/`). Multiplayer `RaceSaveStore`'dan bağımsız. Kayıt yoksa (ör. geliştirici doğrudan oda 25'ten başladıysa) oda 25 hayaletsiz, normal oda.

## Kod yerleşimi

- `Assets/Scripts/New-Scripts/SelfRace/`, assembly `RockTheGame.SelfRace` (namespace `New_Scripts.SelfRace`), referanslar `RockTheGame.Runtime` + `RockTheGame.Multiplayer`. Multiplayer assembly'si SelfRace'i **bilmez**. (KR1'de kuruldu.)
- Gösterge iki hayalete de gerektiği için gösterge bileşeni `GhostView`'un yanına (Multiplayer/Ghost) konur; her iki taraf kendi etiketiyle çağırır.

## Görevler

### KR1: Kayıt verisi, örnekleme, ikili kodlama (#code) — bitti
`SelfRace/GhostRecording.cs`, `GhostRecordingTests` 9/9.

### KR2: Kayıt dosyası ve oda koordinatı (#code) — bitti
`SelfRace/SelfRaceStore.cs`, `SelfRace/RoomSpace.cs`, `Editor/SelfRaceMenu.cs` (menü `Tools/Kendine Karşı Yarış/…`), `SelfRaceStoreTests` + `RoomSpaceTests`. Plan metni:
`SelfRaceStore` (`TryLoad(courseId)`, `Save(courseId, recording)`, `Delete(courseId)`; geçici dosyaya yaz + taşı, `RaceSaveStore` deseni). `RoomSpace.ToLocal/ToWorld(Transform room, Vector2)` ve kayıt karesini (konum + iki kanca ucu) çeviren yardımcı. Editör menüsü `Rock/Kendine karşı yarış kaydını sil`.
**Bitti:** geçici klasörde gidiş-dönüş, bozuk dosya `null`, oda koordinatı gidiş-dönüş (döndürülmemiş ve kaydırılmış oda) EditMode testleri.

### KR3: Oda 25'i kur (#level) — bitti
Oda 25 (68.26, 0)'da, iki oda `RoomManager`'da. **Odalar birbirine bağlı değil**: geçiş ve komşuluk kullanıcının kararı (arada başka oda olabilir). Hayalet oda yereline göre çizildiği için oda 25'in dünyadaki yeri yarışı etkilemez. `SelfRaceFinish` kullanıcının seçtiği yerde, kapının arkasında (yerel 10, -11). Plan metni:
`unity command eval` ile `RoomNew-24 Variant.prefab`'tan varyant `RoomNew-25 Variant.prefab`, TestRooms'ta oda 24'ün yanına (çakışmadan) yerleştir, `roomId = 25`. Oda 24'e bitiş tetikleyicisi (KR4 bileşeni gelene kadar boş trigger) prefab içinde, çıkışta. Kullanıcı yerleşimi onaylar.

### KR4: Oda 24'te kayıt (#code) — bitti
`SelfRace/SelfRaceRun.cs`, `SelfRace/SelfRaceRoom.cs` (oda 24 prefabında Kayıt, oda 25 varyantında Yarış), `SelfRaceRunTests`. KR6 aynı bileşenin Yarış modunu doldurur. Plan metni:
`SelfRaceRoom` (MonoBehaviour, `Room`'un altında): `mode` (Kayıt / Yarış), `courseId`, bitiş için `SelfRaceFinish` referansı. Kayıt modunda: oda girişinde ve her respawn'da (oyuncu gizliden görünüre geçti) `GhostRecorder.Reset`, her `Update`'te koşu saati ilerler ve poz okunur (alanlar `LocalPlayerBroadcaster.ReadPose` ile aynı, taşıyıcı/node hariç; konum oda yereline çevrilir); ölümde kayıt atılır; bitiş tetikleyicisinde `Finish` + `SelfRaceStore.Save`. Odadan bitişsiz çıkarsa kayıt atılır.
**Bitti:** Play Mode'da oda 24 bitince dosya yazılıyor (log: süre, kare sayısı); ölüp tekrar geçince yalnız son deneme kayıtlı.

### KR5: Gösterge ve süre HUD'u tasarımı (#art, HTML mockup)
İki hayaleti ayıran gösterge (renk + başın üstünde küçük işaret: rakip / sen) ve oda 25 HUD'u (anlık süre, hayalete fark, kazandın; hayalet önce bitince ne görünür: oda baştan anı). Bauhaus + brütalist, `ui-motion.md` kontrol listesi, seviye arka planında okunurluk. 2–3 yön, kullanıcı seçer.

### KR6: Oda 25'te hayaletle yarış (#code) — bitti
`SelfRaceRoom` Yarış modu, `SelfRaceRules`, `GhostView.CreateFrom(tint, objectName)`. Sahte kayıtla Play Mode'da denendi. Geçici sarı açık arka planda çok soluk: KR5 gösterge tasarımı okunurluğu çözmeli. Plan metni:
`GhostView.CreateFrom(..., Color? tint = null, string objectName = null)`. `SelfRaceRoom` yarış modu: oda girişinde ve her respawn'da kayıt yüklüyse koşu saati 0, `[Self Ghost]` görünür, her karede `GhostRecordingSampler.TrySample` → oda 25 dünyasına çevir → `Apply`. Ölümde hayalet gizlenir (respawn'da baştan). Koşu saati `recording.Duration`'ı geçer ve oyuncu bitişe varmamışsa `PlayerHealth.Kill()`. Bitişe önce varırsa yarış biter, hayalet kaybolur. Odadan çıkınca hayalet kapanır. Geçici renk sıcak sarı (`1, 0.85, 0.4, 0.55`).
**Bitti:** `GhostViewTests` geçiyor; Play Mode'da hayalet oda 24 koşusunu oda 25'te birebir izliyor, yavaş kalınca oda baştan başlıyor.

### KR7: Gösterge (#code)
KR5 seçimine göre; MP hayaleti ve kayıt hayaleti farklı etiket. Gizli hayalette gösterge de gizli.

### KR8: Süre HUD'u ve belge (#code)
KR5 seçimine göre oda 25 HUD'u (`UiSpring`/`UiMenuMotion`), `docs/systems/self-race.md` + `systems/README.md` satırı, GDD'ye bir paragraf.

### KR9: Gamepad testi (#test)
Oda 24 → 25: hayalet yolu doğru mu, ölünce baştan başlama, hayalet önce bitince oda baştan başlaması adil hissettiriyor mu, HUD okunuyor mu. İki pencere MP: iki hayalet ve göstergeler karışıyor mu. `feel-notlari.md`.
