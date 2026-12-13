# Oda sistemi: sonraki adımlar planı

*2026-12-12 · Durum: 1, 2 ve 4 uygulandı (`feature/oda-os`, gözle kontrol bekliyor); 3 (geçiş animasyonu) açık. Temel sistem: [`systems/room-transition.md`](systems/room-transition.md).*

Sıra öneridir; her madde tek başına yapılabilir.

## 1. "Yeni oda oluştur" düğmesi (değer: yüksek, iş: küçük)

**Amaç:** Üç adımlı tarifi tek tıka indirmek.

- Menü `Rock The Game/Yeni oda`: seçili odanın hangi yanına (sağ, sol, üst, alt) ve hangi boyutta sorar.
- Oluşturur: `Room` + sınır kutusu (komşuyla 1 birim dikiş), zemin karoları için boş Tilemap, bir `Checkpoint`, sıradaki boş `roomId`.
- Kod: `Editor/RoomCreator.cs`; yer hesabı saf fonksiyon (`RoomGraph` yanında) ve EditMode testli.
- Bitti ölçütü: oluşturulan oda denetimden uyarısız geçer ve komşusuna yürünebilir.
- Açık karar: oda prefab variant olarak mı kaydedilsin (mevcut düzen), yoksa sahnede mi kalsın.

## 2. `roomId` yardımı (değer: orta, iş: küçük)

**Tam otomatik yapılmaz:** yarış sıralaması ve ceza "ana yol = kimlik − 1" kuralına dayanıyor; numaranın değişmesi kayıtlı yarışları da bozar.

- Room inspector'ında "Sıradaki boş kimlik" düğmesi.
- Denetime iki kontrol: kimlik 0 ya da altı; ana yol kopuk (`id − 1` komşu değil ve `previousRoomId` boş) → bilgi satırı.
- Bitti ölçütü: yeni kontroller EditMode testli, NewScene çıktısı gözden geçirilmiş.

## 3. Geçiş animasyonu (değer: senin kararın, iş: orta)

Bu bir his işi; önce neyin rahatsız ettiği bilinmeli. OG10 gamepad testinden notlar gelmeden kod yazılmaz.

- Ölçülecekler: kayma süresi (bugün 0,5 sn), geçiş sonrası bekleme (0,5 sn), yukarı geçişte verilen tam zıplama.
- Olası denemeler: süreyi mesafeye göre ölçekleme; kenara paralel kısa geçişlerde daha hızlı kayma; L biçimli odada köşe dönerken yumuşatma.
- Yöntem: değerleri tek bir ayar SO'suna taşı, eski ve yeni değeri yaz, sen dene.

## 4. Küçük temizlikler (fırsat oldukça)

- `RoomClippedRenderer` halo'yu ek alanlı odada tek dikdörtgene göre kırpıyor (yalnız görsel).
- `CameraOverrideZone` gizmo'su aynı şekilde (yalnız editör).
- `RoomExitMarker` modunu inspector'da değiştirince collider ve katman editörde hemen güncellensin (`OnValidate`).

## Sıra önerisi

1 → 4 → 2; 3 yalnız testten şikâyet çıkarsa.
