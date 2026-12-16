# Tek karelik boşluğa girip duvarda sıkışma

*2026-12-14. Task'lar `TASKS.md`'de TB1–TB3 (eklenirse). Uygulama Sonnet oturumunda; bu belge kendi başına yeterli olacak şekilde yazıldı.*

## Belirti

Karakter duvardaki tek kare yüksekliğindeki bir girintiye (iki blok arasında 1 birimlik cep) girebiliyor ve orada duvarın içinde kalıyor. Dash ile daha sık oluyor olmalı (doğrulanmadı).

## Neden (hipotez, koddan ve Editor değerlerinden; Play'de yeniden üretilmedi)

Sayılar (2026-12-14, Editor'den okundu):

| Değer | Nerede | Değer |
|---|---|---|
| Oyuncu collider'ı | `Player.prefab` BoxCollider2D | 1.0 × 1.0 |
| Karo | Grid cellSize | 1.0 × 1.0 |
| `skinWidth` | `Player.prefab` → `KinematicPhysicsHandler` | 0.02 |
| `boxShrinkOffset` | aynı yer (koddaki varsayılan 0.1, prefab 0.05) | 0.05 |
| `DashCornerCorrection` / `CeilingCornerCorrection` | `PlayerStats.asset` | 0.25 / 0.25 |
| Ground / Pipes / Spike composite | oda prefab'ları | `Outlines` (yalnız kenar çizgisi, içi boş) |

1. Oyuncu yerde `skinWidth` kadar havada durur: altı 0.02'de, üstü 1.02'de. 1 birimlik girintinin tavanı 1.00'de, yani oyuncu **sığmaz**.
2. `ResolveHorizontalCollisions` (`KinematicPhysicsHandler.cs:160`) yatay kutuyu `boxShrinkOffset` kadar kısaltır: her kenardan 0.025. Kısaltılmış kutunun üstü 0.995'e iner, girinti tavanına değmez, cast "yol açık" der. Oyuncu girer ve tavanın 0.02 içine gömülür.
3. `TryHorizontalCornerCorrection` (dash, `:264`) aynı kısaltılmış cast'i kullanır ve oyuncuyu dikeyde 0.25'e kadar kaydırıp girintiye kendisi hizalar.
4. Aynı hata dikeyde de var: `ResolveVerticalCollisions` (`:190`) kutuyu yatayda kısaltır. 1 birim genişliğindeki tavan deliği ya da baca için `TryCeilingCornerCorrection` (`:235`) oyuncuyu yana kaydırıp içine sokabilir.
5. Gömülünce çıkamama: zemin collider'ları `Outlines`. Duvarın içi collider sayılmadığı için `ResolvePenetrations` (`:142`) yalnızca kenar çizgileriyle tek bir `Physics2D.Distance` sonucu alır. Hem tavana hem zemine değen kutuda doğru itme yönü güvenilir değil. Üstelik her karede yerçekimi cast'i zemine 0 mesafede çarpar ve `(0 − skin) × −1 = +0.02` ile oyuncuyu tekrar tavana iter.

Kök neden 2 ve 4: **hareket cast'leri, oyuncunun yüzeylerle arasında bıraktığı `skinWidth` boşluğundan daha fazla kısaltılıyor.** Kısaltma, yanından geçilen zemine ve duvara takılmamak için var. Oyuncu zaten `skinWidth` (0.02) uzakta durduğu için toplam kısaltmanın `2 × skinWidth`'ten (0.04) küçük olması yeterli.

## Düzeltme

### TB1: Önce hatayı yakalayan PlayMode testi

`Assets/Tests/PlayMode/` altına `NotchRulesTests.cs` (`PlayerRuleTestBase`'ten). Kodu düzeltmeden önce yazılır ve **kırmızı** olduğu görülür. Kırmızı olmazsa hipotez yanlıştır: dur ve kullanıcıya rapor et.

Geometri: test, odalardaki gibi `CompositeCollider2D` (`geometryType = Outlines`, `Rigidbody2D` static) altında birleşen BoxCollider2D'lerle kurulmalı. Düz BoxCollider'la 5. madde görünmez. Tabanın `SpawnBox`'ına bak; gerekirse base'e `SpawnOutlinedBlocks(params Rect[])` gibi tek bir yardımcı ekle. Katman `GroundLayer` (6).

Senaryolar:
1. **Yürüyerek girinti:** zemin, sağda duvar, duvarda zemin hizasında 1×1 girinti (girinti tabanı = zemin üstü). Sağa 1 sn yürü. Beklenen: oyuncunun x'i duvar yüzeyinin solunda kalır, oyuncu kutusu (`Physics2D.OverlapBox`, gerçek boyut − 0.005) hiçbir ground collider'la çakışmaz.
2. **Dash ile girinti:** aynı geometri, girinti tabanı zeminden 0.2 yukarıda (köşe düzeltmesinin hizalayacağı mesafe). Havada girintiye doğru yatay dash. Beklenen: aynı iki koşul.
3. **Tavan deliği:** tavanda 1 birim genişliğinde baca, oyuncu bacanın 0.2 yanından dik zıplar. Beklenen: oyuncu bacaya girmez, kutusu çakışmaz.
4. **Kontrol (kırmızı olmamalı):** 2 birim yüksekliğindeki girintiye yürüyerek girilebilir. Bu, düzeltmenin meşru boşlukları kapatmadığını gösterir.

### TB2: Hareket cast'lerinin kısaltmasını ayır

`KinematicPhysicsHandler`:
- Yeni alan: `[SerializeField] private float castShrinkOffset = 0.01f;` + Türkçe tooltip: "Hareket cast'lerinin kısaltması. 2 × skinWidth'ten küçük olmalı, yoksa oyuncu tam boyundaki boşluklara girer."
- `ResolveHorizontalCollisions` (`:167`) ve `ResolveVerticalCollisions` (`:197`) `boxShrinkOffset` yerine `castShrinkOffset` kullanır.
- `UpdateSensors` (`:292`, `:305`) **`boxShrinkOffset`'te kalır**: duvar/zemin sensörlerinin davranışı bu task'ta değişmez.
- Köşe düzeltmeleri bu iki fonksiyonu kullandığı için ayrıca değişmez.
- `Player.prefab`'te yeni alan varsayılan değeri (0.01) alır; prefab'ı `unity command eval` ile kontrol et, YAML elle düzenlenmez.

Kabul:
- TB1'in 4 senaryosu yeşil.
- Tam PlayMode suite yeşil (oyuncu kodu, CLAUDE.md kural 1). Özellikle `WallRulesTests`, `DashRulesTests`, `ToleranceRulesTests`, `AirEntryRulesTests`: köşe düzeltmesi ve duvar kenarına takılma burada görünür.
- EditMode yeşil, derleme temiz; çıktılar raporlanır.
- `docs/systems/movement-core.md` → "Köşe düzeltmesi" bölümüne bir satır: cast kısaltması < 2 × skinWidth kuralı ve nedeni. "Son kod doğrulaması" tarihi güncellenir.

**Eğer TB2 sonrası senaryo 1–3 hâlâ kırmızıysa:** 5. madde (Outlines + tek `Distance`) baskın demektir. `ResolvePenetrations`'ı birden fazla geçişle (çakışma kalmayana ya da 4 tura kadar) çözecek şekilde değiştirmeyi dene. Ground composite'lerini `Polygons`'a çevirmek birçok oda prefab'ını değiştirir: kullanıcıya sormadan yapma.

### TB3: Gamepad testi (kullanıcı)

- Bilinen girintiye (ekran görüntüsündeki oda) yürüyerek, zıplayarak, dash ile gir: oyuncu girmez ya da gömülmez.
- Duvar kenarlarında koşarken, dash'te ve zıplarken takılma ya da tutuk his var mı? Köşe düzeltmesi (tavan kenarından kayarak geçme) eskisi kadar affedici mi?
- Duvara tırmanma ve kenara tırmanma eskisi gibi mi?

## Dışarıda

- Collider genişliğini 0.8'e almak ayrı bir karar (görsel hizası, 1 karelik bacaların geçilebilir olması, ulaşım izleri). Bu düzeltme genişlikten bağımsız olarak gerekli: sorun yükseklikte.
- `boxShrinkOffset`'in koddaki varsayılanı (0.1) ile prefab değeri (0.05) farklı; bu task'ta dokunulmaz.
