# Diken Yolu (SpikePath) — Tasarım

*2026-11-29 · Durum: tasarım, onay bekliyor · Önizleme: `docs/ui-research/spike-arc/preview.html`*

## 1. Niyet

Node'ların ve blokların etrafına, istenen açıda ve merkezden istenen uzaklıkta **diken yayı / çerçevesi / şeridi** koyabilmek. Şekil ve öldürme alanı değerlerden **otomatik** üretilir; elle collider çizilmez.

**Neden:** Bugünkü dikenler oda başına bir Tilemap (16 px ızgara). Node etrafındaki dairesel diziliş basamaklı çıkıyor (oda 9), oval ve yay yapılamıyor. Referans: Celeste'in kristal spinner'ları. Görünüş piksel art olmak zorunda değil (kullanıcı, 2026-11-29); projenin pürüzsüz shader çizgisiyle (asit kabuğu, halftone kararı) uyumlu.

## 2. Hedefler / hedef olmayanlar / başarısızlık sayılanlar

**Hedefler (ilk sürüm)**
- Tek bileşen (`SpikePath`) ile üç şekil: **yay/oval**, **köşeleri yuvarlatılmış kutu**, **düz çizgi**. (Serbest eğri ikinci sürümde; aşağıda.)
- Bir şekil üzerinde **birden fazla görünür aralık** (aralar boşluk = giriş/çıkış).
- **Yön:** iki yana, dışa, içe.
- **Uçlarda incelme:** dikenler aralığın uçlarında küçülerek biter.
- **Hedefe otur:** bir hedef seçilince yarıçap/yarı boy "hedefin boyu + boşluk" olur.
- **İki görsel stil**, inspector'dan tek tıkla değişir: **Yumuşak** ve **Kuvars kümesi** (önizlemede seçilen).
- **Scene view tutamaçları:** yarıçap, yarı boy, açıları sahnede sürükleyerek ayarlama.
- Değer değiştikçe mesh ve collider editörde anında güncellenir.

**Hedef olmayanlar (ilk sürüm)**
- Serbest eğri (Unity Splines) ve **dönme** (yayın merkez etrafında dönmesi). Mimari ikisine hazır olmalı (§6), ama uygulanmaz.
- Mevcut Tilemap dikenlerini değiştirmek / odalara yeni dikenleri yerleştirmek (seviye tasarımı işi, ayrı karar).
- Kristal, Düz sivri ve Yıldız topuz stilleri (önizlemede denendi, seçilmedi).
- Temas tepkisi (asitteki gibi), ses, parçacık.

**Başarısızlık sayılır (teknik olarak çalışsa bile)**
- Görünmeyen bir yerin öldürmesi ("zor ama adil", GDD §2). Öldürme alanı her yerde görselin **içinde** kalmalı.
- Tehlikenin arka planda ya da node halkasının üstünde kaybolması (iki arka plan stilinde de okunmalı).
- Stil değiştirmenin materyal kopyalamayı, sahneyi yeniden kurmayı ya da birden fazla tıklamayı gerektirmesi.

## 3. Kararlar (kullanıcı)

| # | Karar |
|---|---|
| 1 | Shader ile çizim; piksel art şart değil. SpriteShape kullanılmayacak, kendi bileşenimiz. |
| 2 | Şekil üreticisi bileşenden ayrı: yeni şekil = yeni orta çizgi üreticisi; mesh, collider, shader değişmez. |
| 3 | İlk sürüm kapsamı §2'deki gibi; serbest eğri ve dönme ikinci adım. |
| 4 | Stil: **Yumuşak** ve **Kuvars kümesi**, ikisi de; editörde hızlı değiştirilebilir. |
| 5 | Öldürme alanı **cömert bant**: yalnız gövde ve dikenlerin kaynaştığı dip; diken uçları ve aralardaki boşluklar öldürmez. Diken başına collider yok. |

## 4. Yaklaşımlar (değerlendirilen)

| Yaklaşım | Artı | Eksi | Sonuç |
|---|---|---|---|
| Rule/Random Tile + tutam sprite | Mevcut boyama akışı | Izgaraya bağlı oval, çaprazda seyrek, kare collider, çizim gerekir | Elendi |
| SpriteShape + kenar sprite'ı | Serbest eğri, hazır collider | Eğride bükülme (iç tarafta sıkışma), UV her tekrarda sıfırlanır | Elendi |
| SpriteShape + shader | Serbest eğri | UV dikişi, yay/açı için yine yardımcı bileşen gerekir | Elendi |
| **Kendi bileşen + orta çizgi + shader** | Her yarıçapta aynı diken, dikişsiz, her zoom'da keskin, çizim yok, şekilden bağımsız shader | Mesh/collider üretimini kendimiz yazarız | **Seçildi** |

## 5. Nasıl çalışır

### 5.1 Veri akışı

```
Şekil (yay/kutu/çizgi) ──► orta çizgi: [nokta, normal, s] listesi (yerel uzay)
                              │  görünür aralıklarla kesilir → 1..N alt yol, her biri s = 0..L
                              ├─► Mesh: şerit, UV0 = (s, n) dünya biriminde, UV1 = (L, 0)
                              ├─► EdgeCollider2D: alt yol başına bir tane (trigger)
                              └─► MaterialPropertyBlock: stil, diken boyu, aralık, gövde, incelme, yön
```

- **Orta çizgi** yerel uzayda üretilir; obje bir node'un child'ı olursa onunla birlikte hareket eder.
- Örnekleme: yay ve köşelerde açı başına sabit çözünürlük (ör. 5°) ve en az birim başına bir nokta; düz kenarlar uç noktalar yeter.
- Normal her noktada eğriye diktir (yay için radyal değil, oval için gerçek normal). "Dışa" = merkezden uzağa (çizgi şeklinde +Y).

### 5.2 Şekiller ve parametreler

| Şekil | Parametreler | Görünür aralık birimi |
|---|---|---|
| Yay/oval | `radiusX`, `radiusY` (eşitse daire) | derece, merkez etrafında (0° sağ, 90° yukarı, saat yönünün tersi) |
| Yuvarlatılmış kutu | `halfSize` (x, y), `cornerRadius` | derece, merkez etrafında (kutu çevresinde o açıdaki ışının kestiği nokta) |
| Düz çizgi | `length` (merkezden iki yana yarısı) | birim, soldan sağa |

- Görünür aralıklar: `List<Vector2>` (başlangıç, bitiş). Boş liste = tam şekil (yay/kutuda kapalı, dikişsiz döngü).
- Yay/oval'de açı **kutupsal açıdır** (sahnede görülen açı), parametrik açı değil.
- Kutuda `cornerRadius`, şeridin iç yarı kalınlığından küçük olamaz (iç tarafta kendi üstüne katlanmasın); bileşen bunu otomatik sınırlar ve inspector'da uyarır.

### 5.3 Ortak ayarlar (bileşende, örnek başına)

`style` (Yumuşak / Kuvars kümesi), `direction` (İki yana / Dışa / İçe), `spikeHeight` (birim), `spacing` (birim), `coreThickness` (gövde şeridi), `taperLength` (birim), `fitTarget` (Collider2D veya Renderer, isteğe bağlı) + `fitGap`.

**Hedefe otur (Claude'un kararı).** Tek seferlik düğme; hedef sonradan değişirse yeniden basılır (sürekli takip yok, sürpriz yeniden boyutlanma olmasın). Boy: hedefte `CircleCollider2D` varsa onun gerçek yarıçapı (ölçekle), yoksa `bounds`. `fitGap`, hedefin kenarından **öldürme alanının hedefe bakan kenarına** kadar ölçülür; böylece yön ne olursa olsun hedefle tehlike arasında en az o kadar güvenli boşluk kalır. Yalnız mevcut şeklin boyunu değiştirir (yay/oval'de yarıçap, kutuda `halfSize`), şekli değiştirmez.

Başlangıç değerleri: diken boyu 1.0, aralık 0.6, gövde 0.16, incelme 1.2 (2026-12-03, oyun ölçeğinde ortho 12 çekimden sonra; önizlemedeki 0.6 / 0.45 / 0.24 oyunda kalın bant ve dalgalı diş gibi okundu). Oyun hissi geliştiricinin kararı; gamepad testinde ayarlanır.

### 5.4 Görsel (shader)

- Yeni shader `RockTheGame/SpikePath`, `HazardAcid` gibi CG, unlit, şeffaf, 2D Renderer uyumlu.
- **Shader şekilden habersizdir:** UV0 = (s, n), UV1.x = L ve UV2 = orta çizginin o noktadaki **dünya uzayı teğeti** (birim vektör) okur. Teğet, ışığın ekranda hep sol üstten gelmesi için gerekir (önizlemedeki `tang` / `lightSide`); yalnız teğet olarak ışık hesabı yapılırsa aydınlık yüz daire çevresinde yer değiştirir (Claude'un kararı). Bütün çizim mantığı önizlemedeki koddan taşınır: `docs/ui-research/spike-arc/preview.html` (`spikesSide`, `quartzSide`, gövde, kontur, renk dalları). Önizlemedeki `pathCoords` (piksel → s, n) shader'a **taşınmaz**; onun yerini mesh UV'si alır.
- Diken sayısı her alt yolda `round(L / spacing)` → uçlar temiz, dikiş yok. Kapalı döngüde (boş aralık listesi) incelme uygulanmaz.
- Kenarlar `fwidth` ile yumuşatılır. Kontur ≥ 2 CRT pikseli (oyun kamerasında ≈ 0.07 birim) olmalı; CRT 480×360'a indiriyor (`hazards.md`).
- Stil: `_Style` float (0 Yumuşak, 1 Kuvars), MPB ile örnek başına. Shader içinde dal (uniform), materyal kopyası yok.
- Renkler **materyalde** (oyun genelinde tutarlı tehlike rengi): `_Light`, `_Mid`, `_Dark`, `_Ink`. Başlangıç: önizlemedeki "Mor kristal" (benim önerim; renk kararı henüz verilmedi, §8).
- Hareket: Kuvars'ta yol boyunca kayan parıltı, dikenlerde nefes yok (2026-12-04'te iki stilden de kaldırıldı) (önizlemedeki değerler). `_Time` kullanılabilir (yalnız süs; sıfırlamaya gerek yok).
- Sorting: `Platform` katmanı, order 1 (mevcut diken Tilemap'i ile aynı), node halkalarının (`Background`, -2) önünde.

### 5.5 Öldürme alanı

- Alt yol başına bir **EdgeCollider2D**, `isTrigger = true`, aynı objede `DeathZone`, obje `Death` katmanında (8). `DeathZone` değişmez.
- Çizgi orta çizgiden **ofsetlenir**, kalınlık `edgeRadius` ile verilir:
  - Yarı kalınlık `k = coreThickness/2 + spikeHeight × killFraction`.
  - İki yana: ofset 0, `edgeRadius = k`.
  - Dışa / içe: gövde yüzeyinden o tarafa bant; ofset ve yarıçap bu bandı kaplayacak şekilde (gövdenin diğer yüzü dahil).
- `edgeRadius` uçlarda yuvarlak taşma yapar: collider noktaları her uçtan `edgeRadius + endInset` kadar **kısaltılır**, böylece incelen uçlar öldürmez.
- **Cömert bant (karar 5):** bant dikenlerin dış hattına göre değil, **dolu dip kısmına** göre boyutlanır. Diken uçları ve dikenler arası boşluklar öldürmez; oyuncu uçları sıyırabilir. Bu bilinçli bir bağışlama (Celeste de hitbox'ı görselden küçük tutar).
- `killFraction` **stil başına** (Kuvars kümeleri daha seyrek; Claude'un kararı). Başlangıç: Yumuşak 0.55, Kuvars 0.25 (2026-12-03; ilk değer 0.35 / 0.2 idi. Mockup %55 gösteriyordu ve diken 1.0 / gövde 0.16 ile bant görselin ≈%26–40ını kaplıyordu. Kuvars 0.45 açık uçlarda ve kümeler arasında görselin dışını öldürdüğü için 0.25). Kesin değer gamepad testinde. `endInset` (0.45; 2026-12-03, ilk 0.4) ile birlikte ortak ayarlar SO'sunda: `SpikePathSettingsSO` (`New-Scripts/Death/SO/`). Doğrulama için Scene view'da öldürme alanı gizmo'su.
- Taşıyan obje hareket ediyorsa (hareketli node'un child'ı) Rigidbody2D gerekip gerekmediğini uygulayıcı mevcut hareketli tehlikelere bakarak seçer (`MovingDeath`).

### 5.6 Editör

- `[ExecuteAlways]` + `OnValidate`: değer değişince mesh, collider, MPB yeniden kurulur. Mesh asset olarak kaydedilmez (sahnede/prefab'da çalışma anında üretilir).
- Özel inspector (`New-Scripts/Editor/`): stil için büyük iki düğmeli seçici (tek tık), şekle göre yalnız ilgili alanlar, "Hedefe otur" düğmesi, `cornerRadius` uyarısı.
- Scene view tutamaçları: yarıçap/yarı boy, her görünür aralığın iki ucu (açı), çizgi boyu. Undo destekli.
- Menü: `GameObject > RockTheGame > Diken Yolu` (doğru katman, sorting, materyal ve SO ile hazır obje).
- Bir prefab: `Assets/Prefab/New/Death/SpikePath.prefab`.

### 5.7 Saf mantık ve testler

Orta çizgi üretimi (şekil → noktalar, normaller, s), aralık kesme, açı → kutu çevresi noktası, collider kısaltma ve yarı kalınlık hesabı **MonoBehaviour'dan ayrı statik bir sınıfta** (`SpikePathMath`); EditMode testleri: dairede uzunluk ≈ 2πr, aralık uçlarının doğru açıda olması, kapalı döngüde dikiş olmaması, kutuda köşe uzunluğu, collider'ın görsel içinde kalması (uçlarda ve yanlarda).

## 6. İkinci sürüme hazırlık (uygulanmaz)

- **Serbest eğri:** şekil enum'una `Spline` eklenir, `SplineContainer` örneklenip aynı orta çizgi listesine çevrilir. `com.unity.splines` 2.8.3 kurulu; asmdef referansı o zaman eklenir.
- **Dönme:** obje merkez etrafında `angularSpeed` ile döner; `IResettable` (başlangıç açısına döner, `LevelResetManager.Register`), `HitStopEvents.IsActive` iken bekler (`PlatformController.HoldForHitStop` ile aynı kural).

## 7. Riskler

- Tek bir node etrafında çok uzun yay = çok köşeli mesh; örnekleme yoğunluğu sınırlanmalı.
- Kuvars'ta yan prizmalar yatık olduğu için aralığın uçlarında dışa taşabilir; incelme bunu kapatmalı, öldürme alanı uçlardan kısaltıldığı için güvenli.
- Renk ve okunurluk yalnız önizlemede (Edit Mode çekimi, ortho 10) görüldü; oyun kamerası (ortho 6.4) ve CRT ile Play Mode'da kontrol edilmeli.

## 8. Uygulayıcıya / geliştiriciye kalan

- **Geliştirici:** son renk, diken boyu/aralığı ve `killFraction` (gamepad testi); hangi odalarda kullanılacağı.
- **Uygulayıcı:** örnekleme ayrıntıları, inspector düzeni, gizmo görünümü, hareketli ebeveynde Rigidbody2D kararı.

## 9. Doğrulama

Derleme temiz; `SpikePathMath` EditMode testleri yeşil; üç şekil × iki stil × üç yönün Edit Mode Game view çekimi (iki arka planda); Play Mode'da oyuncunun yayın içinden geçerken öldüğü ve uç/boşluktan geçerken ölmediği el ile kontrol; hareketli node'un child'ı olarak yayın node'la taşındığı. His ve okunurluk kararı geliştiricide.

## 10. Güncellenecek dokümanlar

`docs/systems/hazards.md` (yeni tür satırı + bölüm), `docs/systems/README.md` gerekirse, önizleme `docs/ui-research/spike-arc/`.
