# Çiçek node'u (zamanlı kanca noktası)

Son kod doğrulaması: 2026-12-08

## Tasarım niyeti

Çiçek belli aralıklarla açılıp kapanan bir kanca noktası: yalnızca açıkken tutulur, kapanırken tutuluyorsa oyuncuyu bırakıp çiçekten dışa iter. Odadaki çiçeklerin birbirine göre zamanlaması (hangisi ne zaman açık) bölümün ritmini belirler.

## Level designer için

Çiçek koymak için `Assets/Prefab/New/Node/Node-Flower.prefab`'ı sürükle. Inspector'da ayarlanacak değerler:

| Bileşen | Alan | Ne işe yarar |
|---|---|---|
| Flower Cycle | **Ritim** | Süreler (kapalı / açılış / açık / uyarı / snap). Varsayılan `FlowerRhythm_Normal`. |
| Flower Cycle | **Faz kayması** | Oda uyandığında çiçeğin döngünün kaçıncı saniyesinden başladığı. Şeritteki sarı çizgi. |
| Flower Cycle | Bu çiçeğe özel süre | Ritmi yok sayar, süreleri yalnızca bu çiçek için açar ("Ritimden kopyala" ile başla). |
| Flower Bloom | **Görünüm** | Şekil ve animasyon. Varsayılan `FlowerStyle_Pasiflora`. |
| Flower Bloom | Yön | Çiçeğin kendi ekseninde dönüşü (-90: bir yaprak yukarı). |

"Gelişmiş" (bırakma itişi, snap hit-stop, collider) ve "Görünümü düzenle" bölümleri katlı gelir. Ritmi ya da görünümü düzenlemek o SO'yu kullanan **bütün** çiçekleri değiştirir. Yeni ritim/görünüm için `Create > RockTheGame > Flower`.

### Çiçek Zamanlayıcı (`Tools > Çiçek Zamanlayıcı`)

Odadaki her çiçek bir satır; faz renkleri kapalı (gri), açılıyor (açık yeşil), açık (yeşil), uyarı (turuncu), snap (kırmızı). Satırın altındaki mavi çizgi tutulabilir aralık. En alttaki "Tutulabilir çiçek" satırı her an kaç çiçeğe tutunulabildiğini gösterir; kırmızı = hiçbirine.

- **Kapsam:** oda alanına bir oda sürükle ya da sahnede bir şey seçip "Seçimden" (seçimin `Room`'unu bulur). Boşsa açık prefab'daki ya da sahnedeki bütün çiçekler.
- **Zaman:** cetvele tıkla/sürükle ya da ▶ ile oynat (0.25x / 0.5x / 1x). Edit Mode'da "Sahnede önizle" açıkken sahnedeki çiçekler o anki hâline geçer. Önizleme yaysızdır (aşım ve anticipation yok, `FlowerCycleMath.PreviewOpen`); pencere kapanınca, sahne/prefab kaydedilirken ya da Play'e girerken geri alınır.
- **Faz kayması:** şeridi yatay sürükle (0,05 sn adım, Shift ile 0,01). Undo'lanır, prefab örneğinde override olarak kaydedilir.
- **Satır adı:** tıkla = seç, çift tıkla = sahnede göster.
- **Play Mode:** canlı döngü saati; düzenleme kapalı.

t = 0 odanın uyandığı andır. Oda komşu olunca uyanır, yani oyuncu odaya girdiğinde çiçekler çoktan dönmeye başlamış olabilir: zamanlayıcı çiçeklerin **birbirine göre** zamanlamasını gösterir, oyuncunun giriş anını değil.

## Nasıl çalışır

- `FlowerCycle`: döngü saati `_time`, `OnEnable`'da faz kaymasından başlar ve `FlowerCycleMath.Evaluate` ile faza çevrilir. Kullanılan süreler `Timings`: ritim (özel süre kapalıysa ve ritim varsa) ya da kendi `timings` alanı. Node collider'ı yalnızca tutulabilirken açık.
- `FlowerBloom`: açılma değerini yaylarla sürer ve yaprak/taç/merkez shader'larına yazar. Bütün görünüm değerleri `FlowerBloomStyleSO.style` içinde (`FlowerBloomStyle`); bileşende yalnızca görünüm, yön ve editör önizleme açıklığı kalır.
- Editör: `FlowerTimelineWindow`, `FlowerCycleEditor`, `FlowerBloomEditor` (+ `FlowerRhythmSOEditor`), ortak şerit çizimi `FlowerTimelineDrawing`.

## Asset'ler

`Assets/Scripts/New-Scripts/Flower/SO/`:

- `FlowerRhythm_Normal`: kapalı 1,8 · açılış 0,5 · açık 2,2 · uyarı 0,7 · snap 0,15 (döngü 5,35 sn); ipucu 0,4, tutma açılışın 0,3'ünde başlar, coyote 0,1.
- `FlowerStyle_Pasiflora`: 2026-12-08'de `Node-Flower` prefab'ındaki değerlerden birebir taşındı.

## Bilinen kenar durumlar

- Görünüm şekli değişince (yaprak/katman sayısı, materyal, taç şeridi) çiçeğin modeli yeniden kurulmalı. Bunu `Node-Flower` prefab'ında yap: sahnedeki bir örnekte Rebuild modeli örnekte kurar, prefab'ın modelini "silinmiş" override'ı ile gizler ve yeni modeli eklenmiş obje olarak bırakır.
- Görünüm atanmamış çiçek çizilmez ve modelini yeniden kurmaz (kayıtlı model korunur).
- `Assets/Scenes/FlowerTest.unity` içindeki 4 gömülü çiçek eski bir kayıttan; görünüm atanmadı.
