# Yerçekimi sınırında titreme ve dönme: teşhis ve plan

*2026-12-15. Durum: plan, kod değişmedi. İlgili: [`systems/gravity.md`](systems/gravity.md), kural G10b ([`bozulmamali-davranislar.md`](bozulmamali-davranislar.md) "Yerçekimi").*

## Sorun

Oyuncu iki yerçekimi bölgesinin arasında (ya da Up bölgesi ile bölgesiz alan arasında) kalınca titriyor ve sürekli dönüyor.

## Kök neden

İki parça var, ikisi birlikte görünüyor.

### 1. "Yakınsak sınır" sürtünmesiz bir çukur

Sorun yalnızca **iki tarafın da oyuncuyu sınıra ittiği** sınırda çıkar: altta Up bölgesi, üstte Down bölgesi ya da hiç bölge yok. (Tersi, yani üstte Up altta Down, oyuncuyu sınırdan uzaklaştırır; orada sorun yok.)

- `GravityZoneTracker.Collect` yönü her fizik adımında oyuncu **kutusunun bölgeye değip değmediğinden** okur. Ara bant, gecikme ya da histerezis yok (bilerek: bir adım gecikme sallanırken hızı büyütüyordu).
- Kutu Up bölgesine değdiği adım yön yukarı döner, oyuncu yavaşlar, geri çıkar; çıktığı adım yön aşağı döner, geri düşer.
- İki tarafta da aynı `CoreGravity` (128.6) ve aynı `MaxFall` var, sönüm yok. Oyuncu girdiği hızla çıkar: **salınım hiç sönmez**, genliği girişteki yükseklik kadar kalır. G10b bunu bilerek kural yapmış ("sınırda salınmalı, hız büyümemeli").

Simülasyon (`JumpMath.GravityStep` ile aynı adım, 3 sn):

| Sınırın üstünden bırakılma yüksekliği | Yön değişimi | İki değişim arası |
|---|---|---|
| 3 birim | 8 | 18 adım (0.3 sn) |
| 0.5 birim | 19 | 8 adım (0.13 sn) |
| 0.05 birim | 75 | **2 adım (0.03 sn)** |

Oyuncu sınıra yavaş gelirse (tepe noktası sınıra denk gelmiş zıplama, kancadan bırakılma, node'un bölgeyi oyuncunun altında çevirmesi) genlik küçük kalır ve yön saniyede ~25 kez döner.

### 2. Her yön değişimi tam takla tetikliyor

`SetGravitySign` → `GravityChanged`, her değişimde:

- `PlayerGravityVisual` 0↔180° taklaya başlar (`GravityFlipVisualDuration` 0.15 sn). Yarıda yön dönerse geldiği yoldan geri döner. Değişimler 0.15 sn'den sık gelince takla hiç bitmez, gövde ileri geri sallanır: **"dönme"**.
- Takla sürerken animatör `GravityFlip` sprite'ına geçer, gözler gizlenir; her değişimde açılıp kapanır: **"titreme"**.
- `NormalState.OnGravityChanged` zıplama tutmasını keser (`_varJumpTimer = 0`).

Yani fizik küçük bir salınım üretiyor, görsel bunu tam boy bir takla fırtınasına büyütüyor.

## Tek yönlü platform neden şu hâliyle çözmez

`KinematicPhysicsHandler` (satır ~217) tek yönlü platformu **yerçekimi yönünde ilerlerken** engel sayıyor. Yakınsak sınırda iki taraf da sınıra doğru "düşüyor", yani platform iki yönden de katı zemin gibi davranır. Up bölgesinden yukarı fırlayan oyuncu platformun altına çarpar: hızlanma kullanımı ölür.

## Çözüm önerisi

Üç katman. 1 ve 2 birlikte istenen kullanımı korur ve tuzağı kaldırır; 3 aynı hatayı odaya bir daha koymamayı sağlar.

### Katman 1: Dünya-sabit tek yönlü platform (tuzağı kaldırır, hızlanmayı korur)

Yerçekiminden bağımsız, yalnızca **dünyada aşağı** inerken üstünden engel olan tek yönlü platform. Yakınsak sınıra konunca:

- Up bölgesinden yukarı hızlanan oyuncu platformun içinden geçer ve fırlar (istenen hızlanma).
- Yukarıda Down tarafına geçip geri düşerse platformun üstüne iner, salınım biter.

Uygulama: mevcut `OneWay` katmanında kalır, collider'a bir işaret bileşeni (ör. `WorldFixedOneWay`) eklenir. `KinematicPhysicsHandler`'daki iki tek yönlü kontrolü (hareket cast'i ve yer sensörü) işaretli collider için `GravitySign` yerine dünya aşağısını kullanır; Up yerçekiminde oyuncu bu platformun alt yüzünü "zemin" saymaz. Görsel: mevcut tente (`OneWayAwning`), istenirse ayırt edici bir işaretle (renk kararı kullanıcının).

Neden yeni bir mekanik değil de bayrak: tasarımda zaten tek yönlü platform var; değişen tek şey yönün neye göre okunduğu.

### Katman 2: Takla titremesini sön (her durumda gerekli güvenlik ağı)

Sınırda salınım yine olabilir (node bölgeyi oyuncunun altında çevirir, oda tasarımında platform unutulur). Görsel bunu büyütmemeli.

- `PlayerGravityVisual` yeni yönü hemen taklaya çevirmez; yön **kısa bir süre (öneri 0.06 sn, ~4 adım) sabit kalırsa** takla başlar. Süre dolmadan eski yöne dönülürse hiçbir şey olmaz.
- Takla, `GravityFlip` sprite'ı ve göz gizleme `IsFlipping`'e bağlı olduğu için hepsi birlikte susar.
- Saf mantık ayrı yardımcıda (`GravityFlipVisualMath` yanında), EditMode testiyle.
- Fizik değişmez: yön hâlâ anında döner, sallanmadaki hız büyümesi koruması (F/G bölümleri) etkilenmez.

Sonuç: küçük genlikte oyuncu sınırda hafifçe "süzülür", gövde dönmez; büyük genlikte her geçişte okunur bir takla atar.

### Katman 3: Oda denetimi uyarısı

Oda denetimine (OA13 ile aynı yer) kontrol: Up bölgesinin üst kenarı Down bölgesine ya da bölgesiz alana açılıyorsa ve kenar boyunca katı zemin / dünya-sabit tek yönlü platform yoksa uyar. Node ile çevrilebilen bölgelerde iki yön de denetlenir.

### Bilerek önerilmeyenler

- **Yön değişimine bekleme süresi / histerezis (fizikte):** sınırda sallanan oyuncunun hızını büyütüyordu (tracker'ın yorumu); F/G bölümleri ve G10b bozulur.
- **Sınırda sönüm ya da asılı kalma bandı:** yeni bir hareket kuralı, hızlanma kullanımını da zayıflatır; Katman 1 + 2 sonrası gamepad testinde hâlâ gerekirse ayrıca konuşulur.

## G10b ile ilişki

G10b ("sınırda salınmalı, hız büyümemeli") değişmez: Katman 1 bir oda öğesi, Katman 2 yalnızca görsel. Dünya-sabit platformun kuralı için yeni bir PlayMode kuralı önerilir (G16 taslağı aşağıda); testi kullanıcı onaylar (CLAUDE.md kural 3).

> **G16 (taslak):** Yakınsak sınırdaki dünya-sabit tek yönlü platform: Up bölgesinden yukarı gelen oyuncu içinden geçer; Down tarafından düşen oyuncu üstüne iner ve yerde durur, yön değişimi kesilir.

## Görevler (öneri, TASKS.md'ye eklenmedi)

- **GT1: Takla sönümleme (görsel)** #code — `PlayerGravityVisual` kısa sabitlik süresi, saf yardımcı + EditMode testi, `PlayerStatsSO`'ya süre alanı.
- **GT2: Sınırda takla gözle ve gamepad testi** #test — test odası A bölümünde küçük ve büyük genlikle.
- **GT3: Dünya-sabit tek yönlü platform** #code — işaret bileşeni, `KinematicPhysicsHandler` iki kontrol, G16 PlayMode testi (onaylı), `gravity.md` güncellemesi.
- **GT4: Dünya-sabit platform gamepad testi** #test — test odasına yakınsak sınır + platform bölümü (H), hızlanma hissi.
- **GT5: Yakınsak sınır denetimi** #code — oda denetimine uyarı.
- **GT6: Denetim çıktısı kontrolü** #test.

Sıra önerisi: GT1 (küçük, hemen etkili) → GT3 → GT5.
