# Sahte sıfırlama (ölüm sayacı şakası)

*Plan, 2026-12-17. Durum: yazıldı, TASKS.md'ye eklenmedi (kullanıcı onayı bekliyor). Uygulama iskeleti `feature/sahte-sifirlama` dalında.*

## Fikir

Bir odanın arka planında kocaman bir geri sayım var. Oyuncu her öldüğünde sayı bir azalır. Bir NPC "sayı 0'a inerse baştan başlarız" der. Sayı 0'a inince oyuncu **1. seviyeye benzeyen bir odaya** atılır; "her şey sıfırlandı" sanır. Yan odaya geçince bunun şaka olduğunu anlar: oyun hiç sıfırlanmadı. GDD §7'deki "4. duvarı yıkan NPC" ruhunda, ölmeyi diyalog ilerletmenin yolu yapan mevcut tasarımla (`NPCDialogueController` `OnPlayerDeath`) uyumlu.

GDD kontrolü: sütun 4 (hikâye seviyenin içinden sezdirilir, akış kesilmez) ve §7 (NPC = esprili, 4. duvar) ile uyumlu. §5.3 "ölüm hızlı ve ucuz" ile çelişmez: sayaç yalnızca bir odada çalışır, ceza yok. Yeni mekanik değil, yeni bir "olay" odası.

## Akış

1. **Sayaç odası (S)**: arka planda büyük rakam (başlangıç `startCount`, öneri 10). NPC burada, ilk karşılaşmada kuralı söyler. Her ölümde sayı 1 düşer (rakam kısa bir vuruşla değişir).
2. Sayı **0'a inen ölümde** normal respawn yerine oyuncu sahte odaya (F) alınır. Iris kapanır, F'de açılır: oyuncu "baştan başladım" sanır.
3. **Sahte "1. seviye" (F)**: oda 1'in görünümünü taklit eder (aynı tile'lar ve arka plan, oda başlık kartı "1"). Giriş geçişi normal respawn sekansıdır, yani oyuncu farkı bilmez. Kısa, zararsız bir bölüm; sağ kenarı yan odaya (J) açık.
4. **Şaka odası (J)**: F'den J'ye geçilince şaka ortaya çıkar (NPC satırı: "sıfırlanmadı, sadece oda boyadık", sayaç "0" yerine "∞"/"—" olur). Durum `Revealed` olur: sayaç artık ölümleri saymaz, F'ye geri atma bir daha olmaz.
5. F'de ölünce respawn F'de kalır (checkpoint F'de). J'den sonra normal ilerleme.

## Mevcut sistemlerle bağ (doğrulandı)

- `PlayerHealth.OnDeath` (ölüm anında, iris kapanmadan çalışır; `death-respawn.md`): sayacı düşüren dinleyici buraya bağlanır.
- `RespawnManager` respawn noktasını **iris kapandıktan sonra** `_currentRespawnPoint`'ten okur (`RespawnSequenceAsync`) ve başka odaya taşıyorsa `SnapToRespawnRoom` kamerayı kaymadan o odaya alır. Yani `OnDeath` sırasında `TransformEventChannelSO` (`_checkpointActivatedChannel`) ile F'nin checkpoint'ini yayınlamak yeterli: yeni bir respawn yolu yazılmaz, abone sırası da önemsiz (okuma 0,5 sn sonra).
- `NPCDialogueController` (+ `NPCDialogueBubble`): satırlar ve `OnPlayerDeath` ilerleme modu hazır. Şaka odası satırı için de aynısı. Yeni kod gerekmez.
- `Room.OnRoomEntered` (UnityEvent): J'ye girişte `Reveal` tetiklenir. F ve J, oda sınırlarına göre komşu olur (kapı yok; `room-transition.md`). F ve J, S'nin komşusu olmamalı (RoomGraph yalnız komşu odaları aktif tutar); uzak bir koordinata konur, yalnızca S'den ve J'den dolaylı değil, doğrudan respawn ile ulaşılır.
- Sıfırlama: ölünce `LevelResetManager.ResetAll()` zaten çalışır; sayaç durumu `IResettable` DEĞİL, çünkü ölümler arasında kalmalı. CLAUDE.md'deki desen gereği durum bir ScriptableObject'te tutulur.
- Çok oyunculu: sayaç yalnızca tek oyunculu akışta aktif olur (`multiplayer.md`'ye bakılacak; yarış odalarında kullanılmaz). Bu odalar ana ilerleme zincirine, yarış sıralamasını (`roomId − 1` kuralı) bozmayacak şekilde konur ya da test odası olarak kalır.

## Tasarım kararları (varsayımlar)

- Sayı oturum boyunca bellekte tutulur, kayıt dosyasına yazılmaz (oyunun henüz kaydı yok). Oyun yeniden açılınca baştan başlar.
- Başlangıç sayısı SO'dan ayarlanır (varsayılan 10; his ayarı oyuncunun değil, tasarımcının işi).
- Sayı 0'a inince "ölüm sayısı" değil "kalan" gösterilir; ölüm sayacı olarak da kullanılabilir ama şaka "sıfıra iniyor" üzerine kurulu.
- Şaka bir kez olur; Revealed sonrası sayaç donar.
- Odaların asıl tasarımı ve zemin boyama kullanıcıya kalır; iskelet yalnızca çalışan mekanizmadır.

## Mimari

| Parça | Ne | Not |
|---|---|---|
| `FakeResetLogic` (saf C#) | Durum makinesi: `Counting → Triggered → Revealed`. `OnDeath()` sayıyı düşürür ve sıfırlanıp sıfırlanmadığını döner; `Reveal()`. | EditMode testli |
| `FakeResetStateSO` | Kalan sayı + faz, `OnChanged` olayı, `ResetState()` (oyun başlangıcında/`OnEnable`'da, domain reload kapalıysa da temizlenir) | SO-per-system deseni |
| `FakeResetController` (MonoBehaviour) | `PlayerHealth.OnDeath`'e abone; mantığa sorar; sayı 0'a indiyse `TransformEventChannelSO.RaiseEvent(F checkpoint)`; `Reveal()` J'nin `OnRoomEntered`'ından çağrılır | Oda S'de |
| `FakeResetCounterView` | Arka plandaki kocaman rakam: dünya uzayında, arka plan katmanı, rakam değişince kısa vuruş. Okunurluk gerçek arka plan shader'ı üstünde değerlendirilir; rakam için shader/`TextMeshPro` dünya metni, efekt shader ile | `ui-motion.md` ilkesi: rakam değişimi hareketli olur |
| NPC | Mevcut `NPCDialogueController` satırları | Yeni kod yok |
| Odalar | `Assets/Prefab/New/Room/Test/` altında `RoomNew-FakeResetCounter`, `RoomNew-FakeResetLevel1`, `RoomNew-FakeResetJoke` | Prefab olarak düzenlenir |

## Task listesi (TASKS.md'ye eklenmedi, onay bekliyor)

- **SS1** `FakeResetLogic` + EditMode testleri (sayma, 0'da tetik, Revealed sonrası donma, başlangıç sayısı sınırları). #code
- **SS2** `FakeResetStateSO` + `FakeResetController` (OnDeath bağı, checkpoint kanalı, reveal). #code
- **SS3** `FakeResetCounterView` (kocaman arka plan rakamı, değişim vuruşu). #code
- **SS4** Üç test oda prefab'ı iskeleti (sayaç odası + NPC, sahte 1. seviye, şaka odası), komşuluk ve checkpoint'ler, `Oda bağlantılarını denetle` temiz. #code
- **SS5** PlayMode testi: öl ×N → F'de yeniden doğ → J'ye gir → Revealed, sonraki ölümde F'ye atma yok. #code
- **SS6** `docs/systems/fake-reset.md`, `death-respawn.md` ve `README.md` bağlantısı. #code
- **SS7** Gamepad testi: şaka ritmi, sayı vuruşu, F→J geçişinde "anladım" anı, NPC metni. #test
- **SS8** Odaların gerçek tasarımı ve zemin boyama (kullanıcı). #level

## Açık sorular (kullanıcıya)

1. Sahte oda oda 1'in birebir kopyası mı olsun, yoksa "neredeyse aynı" (ince bir ayrıntı oyuncuya ipucu verir)? Varsayım: ince ayrıntı yok, iskelette boş.
2. Şaka sonrası sayaç tamamen kaybolsun mu, yoksa "∞" olarak kalsın? Varsayım: "—" olarak kalır.
3. Şaka oyunun hangi noktasında? Varsayım: ana zincire bağlanmaz, test odaları.
