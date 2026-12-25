# Oda planı şablonu

Her alan doldurulur. Bilinmeyen alana "bilinmiyor" ve nasıl öğrenileceği yazılır.

```markdown
## <Oda adı> · <Kolay | Orta | Zor> · <genişlik × yükseklik>

**Olay:** <tek cümle, fiillerle>
**His:** <gergin ve yavaş | akış | keşif | nefes> 
**Asıl an:** <odanın sınadığı tek şey>
**Önkoşul:** <mekanik → öğretildiği oda; ya da "bu oda öğretiyor">
**Dizideki yeri:** <önceki oda ne bıraktı, sonraki oda ne ister>

### Vuruşlar
| # | Oyuncu ne yapar | Pay (olcu.py) | Güvenli yer | Hata olunca |
|---|---|---|---|---|

### Yerleşim
<zemin, node, tehlike, checkpoint, çıkış koordinatları; sol alt köşe (0, 0)>

### Yanlış yollar
| Oyuncu şunu dener | Ne olur | Neden kafası karışmaz |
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

## Doldurulmuş örnek (kısaltılmış)

**Alçak Uçuş · Orta · 90 × 26**

- **Olay:** Asidin üstünden taş gibi sekersin; ikincisinde tavan o kadar alçalır ki yere yapışarak uçman gerekir.
- **His:** akış. İki kısa patlama, arada bir nefes.
- **Asıl an:** alçak tavanın altındaki ikinci boşluk. İlk boşluk bu yüzden açık, ada düz ve tehlikesiz.
- **Önkoşul:** super ve hyper → onlara adanmış oda bulunamadı. Bu odadan önce asitsiz bir deneme odası gerekir.
- **Vuruşlar:**

| # | Oyuncu ne yapar | Pay (olcu.py) | Güvenli yer | Hata olunca |
|---|---|---|---|---|
| 1 | Super ile 15 birim | %75, ORTA | ada, 16 birim düz | asit, girişten başlar |
| 2 | Hyper ile 15 birim, tavan 3,5 yukarıda | %73, ORTA | çıkış zemini | asit, girişten başlar |

- **Yanlış yol:** 1. boşlukta zıpla + ileri dash %99: çok iyi oyuncu geçer. Super bu yüzden zorunlu değil, önerilen hareket. 2. boşlukta super'in tepesi 3,8; tavan 2,5'te keser, oyuncu kısa düşer (hesaplandı).
- **Yıldız:** yok. Oda tek nefeste akar; kolay bir yıldız akışı böler.
- **Gamepad sorusu:** Oyuncu tavanı görünce hyper'ı kendisi mi deniyor, yoksa super'le çarpıp mı öğreniyor?
- **Ölçülmeyen:** hyper'ın tavana sürtünmesi; betik tavanı bilmez.
