# Kavanoz, peri, zincir: ikinci tur araştırma (2026-11-30)

Kullanıcı J2 + Z2 + P5 sonucunu beğenmedi ("AI art kokuyor"). Dört ajan baktı: sanat yönetmeni, bağlamsız "taze göz", referans araştırması, shader/particle/juice. Mockup: [`v2-yonler.html`](v2-yonler.html). **Karar (2026-11-30): kullanıcı mevcut görünümü korudu; sorun boydu. 1.4× + juice uygulandı; oyun içi görüntüden sonra **2.0×** seçildi** (`docs/superpowers/specs/2026-11-30-fairy-jar-juice-design.md`).

## Teşhis

1. CRT 480×360'a küçültüyor: ortho 6.4'te kavanoz yalnızca ≈ 17×28 CRT pikseli. Önceki seçim büyütülmüş mockup'tan yapıldı. Çizgi ≥ 0.095, nokta ≥ 0.14 birim; onay oyun ölçeğinde.
   - **Düzeltme (2026-11-30, Play modunda doğrulandı):** oyunda kamera en az ortho 12 (`CameraManager.prefab` `minOrthoSize`); 6.4 yalnızca editör değeri. Gerçek boy yukarıdakinin yarısı (≈ 15 CRT pikseli / birim).
2. Peri göz / gözlük / sinek gibi okunuyor: gövdesi, yüzü, yönü yok; ayna simetrisi.
3. Dörtgen ışık debug çizimi gibi ve arka plandaki şekillere karışıyor; kavanozu da örtüyor.
4. Hiyerarşi ters: en doygun şey zincir, en soluk şey ödül.
5. Eşit aralıklı boncuk, üç özdeş dört köşeli yıldız, her yerde aynı kalınlık, saat gibi hareket: "makine yapımı" hissi.
6. Üç ayrı çizgi dili ve ≈ 10 renk; gövdede mürekkep kontur yok.

Korunacaklar: sıcak sarı tek odak, perinin ışığın üstünde olması, "kapta ışık" fikri, tek ip / V farkı, shader yaklaşımı, kırılma parçaları.

## Yönler

- **A Gece şişesi** (öneri): koyu şişe, eğri mantar, parlak peri, tek renk ip + bir kırmızı boncuk. Zayıf yanı: mavi Tarama zemininde krem zemindeki kadar ayrışmıyor.
- **B Mobil**: Bauhaus / Calder; şekilli arka planla karışma riski.
- **C Reçel kavanozu**: kesme kağıt, şeker peri; yiyecek / NPC sanılma riski.

## Teknik notlar (uygulama için)

- Görsel boy 1.45× önerisi collider'ı (0.8×1.0) etkiler: yalnızca görsel mi büyüyecek, collider da mı, **kullanıcı kararı**.
- Ana 2D renderer'da Camera Sorting Layer Texture kapalı; kırılma efekti için ekran bükmesi ilk turda yok.
- Low / Medium kalite asset'leri CRT'siz başka renderer'a bakıyor (ajan bulgusu, doğrulanmadı).
- Kademeli zaman shader'da `floor(_Time.y*12)/12`; kanat hızı değişecekse faz kodda biriktirilir. `_Time` hit-stop'ta akar.
- Particle'lar `HitStopEvents`'i `FlowerPollen` gibi dinler.
- Ajan bulguları, doğrulanmadı: parçalar ters yerçekimi bölgesinde yanlış yöne düşebilir; peri izi `SetAlpha` ile sönmüyor ve sıfırlamada temizlenmiyor (ışınlanma çizgisi riski).
- Bugün toplamada görsel geri bildirim yok; hak yenilenince oyuncuda yalnızca iki el sprite'ı renk değiştiriyor.
- Eklenmeyecekler: tam ekran beyaz flaş, dokunmada hit-stop / shake, yumuşak hale, uzun koni, yoğun boşta particle.
- Yeni ayarlar `FairySettingsSO`'ya.

## Kaynaklar

- https://80.lv/articles/character-design-shape-language-and-readability/
- https://en.wikipedia.org/wiki/Twelve_basic_principles_of_animation
- https://www.premiumbeat.com/blog/how-to-create-line-boil-animations
- https://www.nps.gov/people/charley-harper.htm
- https://gdcvault.com/play/1016487/Juice-It-or-Lose
- https://gamedeveloper.com/design/vlambeer-co-founder-shares-advice-on-building-better-action-games
- Skill araması: oyun sanatı / juice için işe yarar bir skill bulunamadı; hiçbir şey kurulmadı.
