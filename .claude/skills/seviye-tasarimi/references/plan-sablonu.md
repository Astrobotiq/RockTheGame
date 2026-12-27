# Oda planı şablonu

Bu şablon, kullanıcı üç fikirden birini seçtikten sonra doldurulur. Her alan doldurulur. Bilinmeyen alana "bilinmiyor" ve nasıl öğrenileceği yazılır.

```markdown
## <Oda adı> · <Kolay | Orta | Zor> · <genişlik × yükseklik>

**Olay:** <tek cümle, fiillerle>
**His:** <gergin ve yavaş | akış | keşif | nefes>
**Soru:** <odanın sorduğu tek şey>
**İskelet:** <`kaliplar.md` → "İskeletler"; bir önceki odanınki neydi>
**Büyüme:** <yalnız büyüyen tekrarda: 1. parça → 2. parça → 3. parça …; her okta değişen tek şey. Öteki iskeletlerde: hazırlık → an → nefes>
**Önkoşul:** <mekanik → öğretildiği oda; ya da "bu oda öğretiyor">
**Dizideki yeri:** <önceki oda ne bıraktı, sonraki oda ne ister>
**Kamera:** <boy ve neden; varsayılan 12 = 43 × 24>

### Vuruşlar
| # | Oyuncu ne yapar | Öncekinden farkı | Pay (yüzde / ms) | Küçük hata → nerede toparlanır | Büyük hata |
|---|---|---|---|---|---|

### Zincir
<toparlanma noktaları arasında: kaç tuş, kaçı dar, hesaplanan başarı; en kötü varıştan sonraki pencere>
<uyarı varsa (ikiden çok dar tuş, 50 ms altı): neden dar, nereden yeniden denenir, takılırsa hangi sayı gevşer>

### Yerleşim
<zemin, node, tehlike, checkpoint, çıkış koordinatları; sol alt köşe (0, 0)>

### Yanlış yollar
| Oyuncu şunu dener | Ne olur | Kusur mu, usta kestirmesi mi |
|---|---|---|

### Yıldız
<çoğu odada: yok. Varsa türü (rotada zor / kendi meydan okuması + üçüncü mekanik / bilerek kolay), yeri, payı, dönüş yolu, ölünce ne olur>

### Ekran
<karar anları ve o an görünen hedef; kamera bölgesi gerekiyorsa nerede>

### Gamepad'de sorulacaklar
<2–4 soru; cevabı değeri değiştiren cinsten>

### Ölçülmeyenler
<betiğin ölçmediği geçişler, test edilmemiş mekanik davranışları>
```

## Doldurulmuş örnek (kısaltılmış, kullanıcının 31. odası)

**31 · Zor · 37 × 52**

- **Olay:** Dikenli kuyuda iki yan arasında zikzak çıkarsın; her katta aynı sıçramanın önüne yeni bir şey girer.
- **Soru:** zıpla, çapraz dash at, karşı tarafa in.
- **İskelet:** büyüyen tekrar.
- **Büyüme:** boş blok → rafta gezen küp → blokta dönen top → aynı ikisi, top ters yönde.
- **Kamera:** boy 10. Dar kuyu, sıradaki raf görünür.
- **Vuruşlar:**

| # | Oyuncu ne yapar | Öncekinden farkı | Pay | Küçük hata | Büyük hata |
|---|---|---|---|---|---|
| 1 | Raftan ilk bloğa | – | %71, 450 ms | alttaki rafa düşebilir (denenmedi) | diken |
| 2 | Bloktan rafa | gezen küp | %68, 150 ms; küp 3 sn'nin 517 ms'sinde yol veriyor | bloğun üstünde bekle, ama blok kırılır | küp, diken |
| 3 | Raftan ikinci bloğa | dönen top | %71, 217 ms | dash inişte geri gelir | top, diken |
| 4–5 | Aynı ikisi, bir kat yukarıda | top ters döner | ölçülmedi | aynı | aynı |
| 6 | Bloktan çıkışa | yalnız zıplama | %42, 250 ms | – | diken |

- **Yıldız:** yok.
- **Gamepad sorusu:** Oyuncu topun ters döndüğünü sıçramadan önce fark ediyor mu?
