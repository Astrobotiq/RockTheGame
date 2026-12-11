# Oda geçişi çevirme raporu (kuru çalıştırma)

*Sahne: NewScene · 2026-12-12 · hiçbir şey değiştirilmedi*

## 1. Tetikleyiciler: bugünkü değer ↔ yeni sistemin seçimi

Yeni sistem: hedef = ortak kenarın karşısındaki oda, yön = ortak kenarın yönü, checkpoint = tetikleyici konumuna en yakın.

| Oda | Hedef | Bugünkü yön | Yeni yön | Bugünkü checkpoint | Yeni checkpoint | Sonuç |
|---|---|---|---|---|---|---|
| 1 | 2 | Right | Right | Checkpoint1 (oda 2) | Checkpoint1 | aynı |
| 2 | 1 | Left | Left | **yok** | Checkpoint2 | bugün checkpoint yok |
| 2 | 3 | Right | Right | Checkpoint1 (oda 3) | Checkpoint1 | aynı |
| 3 | 2 | Left | Left | **yok** | Checkpoint2 | bugün checkpoint yok |
| 3 | 4 | Right | Right | Checkpoint1 (oda 4) | Checkpoint1 | aynı |
| 4 | 3 | Left | Left | Checkpoint1 (oda 3) | Checkpoint1 | aynı |
| 4 | 5 | Up | Up | Checkpoint1 (oda 5) | Checkpoint1 | aynı |
| 5 | 33 | Right | Right | Checkpoint1 (oda 33) | Checkpoint1 | aynı |
| 6 | 33 | Left | Left | Checkpoint2 (oda 33) | Checkpoint2 | aynı |
| 6 | 7 | Up | Up | Checkpoint1 (oda 7) | Checkpoint1 | aynı |
| 7 | 8 | Right | Right | Checkpoint1 (oda 8) | Checkpoint1 | aynı |
| 8 | 7 | Left | Left | Checkpoint1 (oda 7) | Checkpoint1 | aynı |
| 8 | 9 | Right | Right | Checkpoint1 (oda 9) | Checkpoint1 | aynı |
| 9 | 10 | Left | Left | Checkpoint1 (oda 10) | Checkpoint1 | aynı |
| 10 | 11 | Down | Down | Checkpoint1 (oda 11) | Checkpoint1 | aynı |
| 11 | 12 | Down | Down | Checkpoint1 (oda 12) | Checkpoint1 | aynı |
| 11 | 22 | Right | Right | Checkpoint1 (oda 22) | Checkpoint1 | aynı |
| 12 | 13 | Right | Right | Checkpoint1 (oda 13) | Checkpoint1 | aynı |
| 13 | 12 | Left | Left | Checkpoint1 (oda 12) | Checkpoint1 (1) | checkpoint farkı: işaret öner |
| 13 | 14 | Up | Up | Checkpoint1 (oda 14) | Checkpoint1 | aynı |
| 14 | 15 | Left | Left | Checkpoint1 (oda 15) | Checkpoint1 | aynı |
| 15 | 14 | Right | Right | Checkpoint1 (oda 14) | Checkpoint1 | aynı |
| 15 | 16 | Left | Left | Checkpoint1 (oda 16) | Checkpoint1 | aynı |
| 16 | 15 | Right | Right | Checkpoint1 (oda 15) | Checkpoint1 | aynı |
| 16 | 17 | Up | Up | Checkpoint1 (oda 17) | Checkpoint1 | aynı |
| 17 | 18 | Right | Right | Checkpoint1 (oda 18) | Checkpoint1 | aynı |
| 18 | 19 | Right | Right | Checkpoint1 (oda 19) | Checkpoint1 | aynı |
| 19 | 18 | Left | Left | Checkpoint1 (oda 18) | Checkpoint1 | aynı |
| 19 | 20 | Right | — | Checkpoint1 (oda 20) | Checkpoint1 | **komşu değil** (kutular değmiyor) |
| 20 | 21 | Right | Right | Checkpoint1 (oda 21) | Checkpoint1 | aynı |
| 20 | 19 | Left | — | Checkpoint1 (oda 19) | Checkpoint1 | **komşu değil** (kutular değmiyor) |
| 22 | 11 | Left | Left | Checkpoint1 (oda 11) | Checkpoint1 | aynı |
| 33 | 5 | Left | Left | Checkpoint2 (oda 5) | Checkpoint2 | aynı |
| 33 | 6 | Right | Right | Checkpoint1 (oda 6) | Checkpoint1 | aynı |

Toplam 34 tetikleyici, 5 satırda fark/uyarı var.

## 2. Yeni açılacak yönler (bugün tetikleyicisi yok, grafikte komşu)

| Yön | Kenar | Açıklık | Ulaşılabilirlik tahmini |
|---|---|---|---|
| 5 → 4 (Down) | (152,47.2)–(166,47.2) | orta (159,47.2) | aşağı: düşerek ulaşılır |
| 7 → 6 (Down) | (304.8,124.9)–(332,124.9) | orta (318.4,124.9) | aşağı: düşerek ulaşılır |
| 7 → 10 (Right) | (354.9,124.9)–(354.9,150.2) | orta (354.9,137.6) | yan: açıklığa yürünüyorsa ulaşılır |
| 8 → 10 (Up) | (354.2,150.2)–(403,150.2) | orta (378.6,150.2) | yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz |
| 8 → 11 (Down) | (353.9,121.2)–(401.9,121.2) | orta (372.9,121.2) | aşağı: düşerek ulaşılır |
| 8 → 22 (Down) | (399.5,121.2)–(404,121.2) | orta (401.8,121.2) | aşağı: düşerek ulaşılır |
| 9 → 8 (Left) | (403,121.2)–(403,146.1) | orta (403,132.3) | yan: açıklığa yürünüyorsa ulaşılır |
| 9 → 16 (Right) | (430.9,120.3)–(430.9,146.1) | orta (430.9,133.2) | yan: açıklığa yürünüyorsa ulaşılır |
| 9 → 22 (Down) | (403,120.3)–(430.9,120.3) | orta (417,120.3) | aşağı: düşerek ulaşılır |
| 10 → 7 (Left) | (354.2,124.9)–(354.2,150.2) | orta (354.2,137.6) | yan: açıklığa yürünüyorsa ulaşılır |
| 10 → 8 (Up) | (354.2,150.2)–(403,150.2) | orta (378.6,150.2) | yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz |
| 10 → 9 (Right) | (403,121.2)–(403,146.1) | orta (403,132.3) | yan: açıklığa yürünüyorsa ulaşılır |
| 10 → 22 (Down) | (399.5,121.2)–(403,121.2) | orta (401.3,121.2) | aşağı: düşerek ulaşılır |
| 11 → 8 (Up) | (353.9,123.1)–(401.9,123.1) | orta (377.9,123.1) | yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz |
| 11 → 10 (Up) | (354.2,123.1)–(401.9,123.1) | orta (378.1,123.1) | yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz |
| 12 → 11 (Up) | (352.2,88.1)–(401.9,88.1) | orta (381.1,88.1) | yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz |
| 13 → 15 (Up) | (520.2,103.1)–(625.3,103.1) | orta (572.7,103.1) | yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz |
| 13 → 16 (Up) | (497,103.1)–(523.3,103.1) | orta (510.1,103.1) | yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz |
| 14 → 13 (Down) | (623,103.4)–(691.5,103.4) | orta (657.2,103.4) | aşağı: düşerek ulaşılır |
| 15 → 13 (Down) | (520.2,100.7)–(625.3,100.7) | orta (572.7,100.7) | aşağı: düşerek ulaşılır |
| 16 → 9 (Left) | (430,120.3)–(430,146.1) | orta (430,133.2) | yan: açıklığa yürünüyorsa ulaşılır |
| 16 → 13 (Down) | (497,100.1)–(523.3,100.1) | orta (510.1,100.1) | aşağı: düşerek ulaşılır |
| 16 → 22 (Left) | (430,108.3)–(430,122.1) | orta (430,115.2) | yan: açıklığa yürünüyorsa ulaşılır |
| 17 → 16 (Down) | (430,152.4)–(482.2,152.4) | orta (456.1,152.4) | aşağı: düşerek ulaşılır |
| 18 → 17 (Left) | (479,165.3)–(479,181.3) | orta (479,177.3) | yan: açıklığa yürünüyorsa ulaşılır |
| 21 → 20 (Left) | (668,268.8)–(668,282.2) | orta (668,278.2) | yan: açıklığa yürünüyorsa ulaşılır |
| 22 → 8 (Up) | (399.5,122.1)–(404,122.1) | orta (401.8,122.1) | yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz |
| 22 → 9 (Up) | (403,122.1)–(430.9,122.1) | orta (417,122.1) | yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz |
| 22 → 10 (Up) | (399.5,122.1)–(403,122.1) | orta (401.3,122.1) | yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz |
| 22 → 16 (Right) | (431.8,108.3)–(431.8,122.1) | orta (431.8,115.2) | yan: açıklığa yürünüyorsa ulaşılır |

## 3. Sınır sorunları (denetim çıktısı)

- Oda 10, Çakışma: Oda 10 ile oda 8 29.0 birim iç içe (en fazla 3).
- Oda 15, Çakışma: Oda 15 ile oda 16 3.1 birim iç içe (en fazla 3).
- Oda 18, Çakışma: Oda 18 ile oda 17 3.2 birim iç içe (en fazla 3).

Öneriler:
- **8/10:** 8 → y 132.2–150.2, 10 → y 121.2–132.2 (ortak duvarın ortasından böl).
- **19↔20:** oda 20'nin sol kenarını ~1.1 birim sola uzat (boşluk 1.03 > tolerans 0.5).
- **15↔16 (3.1), 17↔18 (3.2):** eşiği ucu ucuna aşıyor; dikişte 1–2 birim çakışma normal, istersen kutuyu kıs.

## 4. Eski `neighborRooms` ↔ yeni grafik

- Oda 8: eski [7,9,10] → yeni [7,9,10,11,22] (+11,22 −)
- Oda 9: eski [8,10] → yeni [8,10,16,22] (+16,22 −)
- Oda 10: eski [8,9,11] → yeni [7,8,9,11,22] (+7,22 −)
- Oda 11: eski [10,12,22] → yeni [8,10,12,22] (+8 −)
- Oda 13: eski [12,14] → yeni [12,14,15,16] (+15,16 −)
- Oda 15: eski [14,16] → yeni [13,14,16] (+13 −)
- Oda 16: eski [15,17] → yeni [9,13,15,17,22] (+9,13,22 −)
- Oda 19: eski [18,20] → yeni [18] (+ −20)
- Oda 20: eski [19,21] → yeni [21] (+ −19)
- Oda 22: eski [11] → yeni [8,9,10,11,16] (+8,9,10,16 −)
