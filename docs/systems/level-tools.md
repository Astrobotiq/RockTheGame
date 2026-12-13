# Oda kurma araçları

*Son kod doğrulaması: 2026-12-14 (OA1).*

## Tasarım niyeti

Bir odayı 3–4 saatte değil 1–2 saatte kurmak: test döngüsünü, yerleştirmeyi ve bitirme kontrolünü hızlandıran editör araçları. Zemin boyamaya dokunmaz. Plan: [`../oda-kurma-araclari-plani.md`](../oda-kurma-araclari-plani.md).

Ortak kurallar: build'e hiçbir şey girmez; menü kökü `Rock The Game/Oda araçları/…`; sahneyi değiştiren her işlem tek `Undo` adımıdır; hiçbir araç sahneyi ya da prefab'ı kaydetmez.

## Nokta hangi odada

`RoomGraph.FindContaining(shapes, p) -> int?` (saf, EditMode testli). Ek alanlar dahildir; hiçbir odada değilse `null`. İki odanın dikişindeki nokta, liste sırasından bağımsız olarak **küçük kimlikli** odaya düşer. Editör araçları bunu kullanır.

Oyun içindeki `RoomManager.FindRoomAt` ayrı bir kuraldır (noktanın en derinde olduğu oda); bkz. aşağıdaki kenar durum.

## Buradan oyna (OA1)

| Yol | Başlangıç noktası |
|---|---|
| Scene view sağ tık → `Rock The Game/Oda araçları/Buradan oyna` | Sağ tıklanan nokta |
| Aynı menü → `Seçili checkpoint'ten oyna` | Seçili `Checkpoint`'in konumu |
| **Shift+P** (Scene view odakta) | Seçili checkpoint varsa o, yoksa imleç |

Menüde iki satırdan biri soluktur: checkpoint seçiliyse "Buradan oyna", değilse "Seçili checkpoint'ten oyna". Kısayol `Edit > Shortcuts`'tan değiştirilebilir.

- Nokta hiçbir odada değilse Play'e girilmez, konsola uyarı yazılır. Açık sahnede `LevelBootstrapper` yoksa, prefab düzenleme açıksa ya da derleme hatası varsa da aynı.
- Oyuncu o noktada, o oda güncel olarak başlar; kamera noktaya oturur.
- Ölünce aynı noktaya dönülür. Oyuncu yeni bir checkpoint'e dokununca (ya da başka odaya geçince) normal kural devam eder.
- Sahne değişmez, kaydedilmez.

Nasıl çalışır: `PlayFromHere` noktayı `SessionState`'e yazar (`LevelBootstrapper.EditorStartPosKey`); `LevelBootstrapper.SetupLevel` bir kez okuyup siler, odayı noktadan seçer ve respawn için Play boyunca yaşayan gizli bir `EditorSpawnPoint` objesi verir. Seviye Başlatıcı'nın oda ▶ düğmesi bu anahtarı temizler. Runtime tarafındaki kısım `#if UNITY_EDITOR` içindedir.

Kod: `Editor/PlayFromHere.cs`, `Editor/PlayFromHereLogic.cs`, `LevelChange/LevelBootstrapper.cs`, `LevelChange/RoomGraph.cs`. Testler: `Assets/Tests/EditMode/LevelTools/`.

## Bilinen kenar durumlar

- Dikişte başlayıp ölünce `RespawnManager` odayı `FindRoomAt` (en derin oda) ile seçer; bu, başlangıçta seçilen küçük kimlikli odadan farklı olabilir. Konum aynıdır.
- Nokta duvarın içinde olup olmadığına bakılmaz; yalnız oda sınırı kontrol edilir.
- Sağ tık menüsü Unity'nin kendi Scene view menüsüdür (`CONTEXT/GameObjectToolContext`): varsayılan araç bağlamı dışında (özel bir `EditorToolContext` açıkken) satırlar görünmez, Shift+P çalışır.
- `2D/Animation/Visibility Panel` de Shift+P kullanır; o yalnız Skinning Editor içinde geçerlidir.
