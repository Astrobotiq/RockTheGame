# Oda 7: ikinci node'un altındaki diken yayı aşağı insin

**Durum:** yapıldı (2026-12-26), oynanmadı. Prefab: `RoomNew-7 Variant`. Sayılar aşağıda.

## Kullanıcının isteği

> Oyuncunun daha rahat geçebileceği hale getirelim. Gösterdiğim spike'ı aşağı indirelim. Zemini de ona uygun şekilde güncelle.

Resimdeki el yazısı: "Biraz aşağı indir."

## Hangi parça

- Daire içine alınan: sağdaki node'un (yaklaşık 34,5, 18,5) altındaki **büyük diken yayı**. Yaklaşık x 26,5–41,5; uçları y 14–16,5, en alt yeri y 10,5.
- Altındaki zemin de yayla birlikte alçalacak (yaklaşık x 28–40, üstü y 11–12).
- Node'un hemen altındaki **küçük yay işaretlenmedi**, yerinde kalır.

Yukarıdaki koordinatlar resimden okunmuştu; prefab ölçüleri aşağıda.

## Yapılan (çizimdeki koordinatlarla)

| | Önce | Sonra |
|---|---|---|
| Büyük yayın merkezi (yarıçap 8, aynı) | y 18,46 | y 16,46 |
| Büyük yayın orta çizgisinin en alt yeri | y 10,46 | y 8,46 |
| Altındaki zeminin üstü (x 28–40) | y 11,25–13,25 | y 9,25–11,25 (24 karo silindi) |
| Sağdaki küçük yayın (x 40–45) başlangıç açısı | 147° | 186° |
| Soldaki küçük yayın (x 24–28) bitiş açısı | 397° | 377° |
| Dikene değmeden geçen en uzun ip | 6,87 | 7,57 |
| İki yay arasındaki pay (geçen ip boylarının aralığı) | 3,38 | 4,08 |
| Platformun kenarından düşüp node'a tutunma penceresi | 283 ms | 417 ms |
| Kısa zıplayıp tutunma penceresi | 100 ms | 150 ms |

- İniş **2 birim**: önce 1 birim indi, kullanıcı "1 birim daha aşağı indir" dedi.
- İki yandaki küçük yayların üst uçları, inen büyük yayın içine girmesin diye kısaltıldı. Sağdakinin ucu büyük yaya birleşiyor (öldüren alanları 0,13 birim iç içe), soldakinde 0,25 birim aralık var; oyuncu oradan geçemez.
- Son dört satır basitleştirilmiş simülasyonla hesaplandı (`olcu.py` hareket değerleri, 1 × 1 oyuncu, dash yok), oynanarak ölçülmedi.
- Node'un altındaki küçük yay, node'lar, giriş, çıkış, checkpoint, oda sınırı ve kamera değişmedi.
