# Sahte sıfırlama (ölüm sayacı şakası)

*GDD §5.3 (ölüm ucuz), §7 (4. duvarı yıkan NPC). Plan: [`../sahte-sifirlama-plani.md`](../sahte-sifirlama-plani.md). Son kod doğrulaması: 2026-12-17 (SS1–SS6 iskeleti; odaların asıl tasarımı SS8, kullanıcıda).*

## Tasarım niyeti

Bir odanın arka planında kocaman bir geri sayım var; oyuncu her öldüğünde bir azalır, NPC "sıfıra inerse baştan başlarız" der. Sayı 0'a inince oyuncu **1. seviyeye benzeyen bir odaya** doğar ve her şeyin sıfırlandığını sanır; yan odaya geçince şakayı anlar. Ceza yok, tek seferlik bir olay odası; ölümün hızlı ve ucuz kalmasıyla çelişmez.

## Akış

1. **Sayaç odası (S)**: kocaman rakam (`startCount`, varsayılan 10) ve NPC (ölünce ilerleyen satırlar). Oyuncu S'deyken her ölüm sayıyı 1 düşürür.
2. Sayıyı **0'a indiren ölümde** respawn noktası sahte odaya (F) çevrilir. İris kapanır, F'de açılır.
3. **F** ("1. seviye" taklidi): normal respawn sekansıyla girilir, oyuncu farkı bilmez. F'de ölünce F'de doğar.
4. F'nin yanındaki **şaka odası (J)**: girişte (`Room.OnRoomEntered`) şaka açığa çıkar (`Revealed`). Sayaç "—" olarak donar, F'ye bir daha atılmaz.

## Nasıl çalışır

`PlayerHealth.OnDeath` ölüm anında (iris kapanmadan) çalışır; `RespawnManager` respawn noktasını iris kapandıktan sonra okur. Bu yüzden `FakeResetController` OnDeath'te noktayı mevcut `CheckpointEvent` kanalına (`TransformEventChannelSO`) yayınlamakla yetinir: yeni respawn yolu yoktur, `SnapToRespawnRoom` kamerayı F'ye alır (`death-respawn.md`).

| Parça | Dosya (`New-Scripts/FakeReset/`) | Not |
|---|---|---|
| `FakeResetLogic` | saf C#, EditMode testli | `Counting → Triggered → Revealed`; `OnDeath()` yalnız 0'a indiren ölümde true |
| `FakeResetStateSO` | `SO/FakeResetState.asset` | Kalan sayı + evre, `OnChanged`. `IResettable` değil: ölümler arasında kalmalı. Her oyun başında (`SubsystemRegistration`, domain reload kapalıysa da) ve `OnEnable`'da sıfırlanır |
| `FakeResetController` | S odası **kökünde** | `PlayerHealth.OnDeath`'e abone. Yalnız `countingRoom.IsCurrent` iken sayar. F noktasını `FakeResetSpawn.Current`'tan alır |
| `FakeResetSpawn` | F odası **kökünde** | Odalar ayrı prefab olduğu için sahne referansı yok; işaret kendini kaydeder. Kökte olmalı (dinamik içerik uyuyunca kapanır, kayıt düşer) |
| `FakeResetReveal` | J odası kökünde | `Room.OnRoomEntered` → `state.Reveal()` |
| `FakeResetCounterView` | S'deki `CounterDigit` (TextMeshPro, Background sorting layer) | Sayı değişince `UiSpring` vuruşu + kâğıt rengine parlama, unscaled zaman. Efekt shader'sız (varsayım) |
| NPC | mevcut `NPCDialogueController` | S: `Sequential` + `OnPlayerDeath`; J: `Sequential` + `OnTriggerEnter` |

Odalar: `Assets/Prefab/New/Room/Test/RoomNew-FakeResetCounter` (id 110), `…Level1` (111), `…Joke` (112). F ve J yan yana (komşu, sağda J); S uzakta, F'ye yalnız respawn ile ulaşılır. Şimdilik yalnız zemin ve bir checkpoint var.

## Tunable'lar

- `FakeResetStateSO.startCount` (10): tasarımcı ayarı, his ayarı değil.
- `FakeResetCounterView`: `punchVelocity` 14, `springStiffness` 220, `springDamping` 9, `flashSeconds` 0,45; renk kobalt `#2343c8` → kâğıt. Başlangıç önerisi, gamepad ile ayarlanır.

## Varsayımlar ve bilinen kenar durumlar

- Sayı oturum boyunca bellekte; kayıt dosyası yok, oyun açılınca baştan.
- Sayaç şaka sonrası "—" olarak kalır; şaka bir kez olur.
- F'nin oda kartı numarası `RoomId`'dir (111); sahte "01" göstermek için `Room`/`RoomTitleCard`'a ayrı bir görünen-numara alanı gerekir, yapılmadı. Gerçek oda 1'in `roomId`'sini kopyalamak yarış kurallarını ve denetimi bozar.
- F'nin checkpoint'ine oyuncu değince aynı noktayı kanala bir daha yazar (zararsız).
- Oda denetimi: S, tasarım gereği komşusuz uyarısı verir (S uzakta); gerçek akışa bağlanınca düzelir. F–J temiz.
- Çok oyunculu: sayaç yarış odalarına konmamalı (`multiplayer.md`); iskelet ana zincire bağlı değil.
- Ölüm sırasında oyuncu S'de değilse (komşu oda) sayılmaz; sayaç yalnız S içindeki ölümleri sayar.

## Testler

`FakeResetLogicTests` (EditMode: sayma, tek tetik, Revealed sonrası donma, metin), `FakeResetFlowTests` (PlayMode: öl ×2 → F'de doğ → J'ye gir → donar; S dışı ölüm sayılmaz).
