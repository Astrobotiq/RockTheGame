# Yerçekimi Alanları — Tasarım

*2026-11-24 · Durum: tasarım, onay bekliyor*

## 1. Niyet

Super Mario Galaxy'nin 2D bölümlerindeki yerçekimi alanlarından ilham: bazı yerlerde yerçekimi ters döner, karakter tavanda yürür. Gezegen etrafında dönme **yok**; yalnızca yukarı ve aşağı.

**Neden:** Seviyelerde oyuncu bazen odanın tabanını, bazen tavanını kullansın, "şimdi hangi yön?" sorusu onu sürekli şaşırtsın. Kancayla bağı (GDD sütun 2): ters yerçekiminde sarkaç node'un **üstünde** salınır, node ile yerçekimi sallanırken çevrilir.

## 2. Hedefler / hedef olmayanlar / başarısızlık sayılanlar

**Hedefler**
- İki tetik: **yerçekimi bölgesi** (içine girince yön değişir) ve **yerçekimi node'u** (etrafında bir tur dönünce odanın yerçekimi çevrilir).
- Oyuncunun bütün hareket seti (koşma, zıplama, coyote/buffer, dash, duvar, kenar tırmanma, tek ve çift kanca, slingshot) ters yerçekiminde aynalanmış olarak çalışır.
- Oda görselleri (arka plan okları vb.) o anki yöne göre güncellenir.

**Hedef olmayanlar (ilk sürüm)**
- Sola/sağa yerçekimi, döner kamera.
- Düşmanlar, asit, toplanabilirler, ölüm parçaları, polen gibi diğer nesnelerin yerçekimi — hepsi normal kalır.
- Multiplayer'da node'un iki oyuncuyu birden etkilemesi.
- Son sanat. Oklar için yer tutucu görsel yeter; görünüş ayrı bir karar.

**Başarısızlık sayılır (teknik olarak çalışsa bile)**
- Normal yerçekimindeki his değişirse (`bozulmamali-davranislar.md` testleri ve `PlayerStatsSanityTests` yeşil kalmalı).
- Dönüşte kontrol gecikirse ya da oyuncu yönü okuyamazsa ("haksız" his).
- Ters yerçekiminde bir hareketin yarım çalışması (ör. tavanda coyote yok, duvarda yanlış yöne kayma).

## 3. Kararlar (kullanıcı)

| # | Karar |
|---|---|
| 1 | Yalnızca yukarı/aşağı. Kamera dönmez; sol stick hep ekran-yönlü (sağ = ekranın sağı, yukarı = ekranın yukarısı). |
| 2 | Bölge sınırında **hız aynen korunur**, yalnızca çekim yönü değişir (aşağı düşerken kırmızıya girersen yavaşlar, durur, yukarı "düşersin"). |
| 3 | Fizik **anında** döner; görsel ~0.15 sn'de, hareket yönüne doğru takla atarak döner. |
| 4 | Node'lu odada odanın tamamı **tek bir alandır**. Node bir tur dönülünce oyuncunun yerçekimi çevrilir ve oda bundan haberdar edilir; oda görselleri güncellenir. Bölge ve node aynı odada karışmaz. |
| 5 | Zıplama hep o anki zeminden uzağa; dash değişmez (zaten yerçekimsiz); tavana inmek dash hakkını yeniler; duvar kayması yerçekimi yönüne; kanca normal çalışır. "Görelim, beğenmezsem değiştiririz." |
| 6 | Ölünce yerçekimi respawn noktasındaki hâline döner. |
| 7 | Bir bölgeden çıkınca yerçekimi **varsayılana (aşağı) döner**. Kenarı açık bölgede sınırda inip çıkma ve ters yerçekimiyle üst odaya geçince geri düşme kabul; seviye tasarımı bunu ya kullanır ya da kenarı kapatır / üst odanın girişine bölge koyar. |

## 4. Yaklaşımlar

| Yol | Ne | Artı | Eksi |
|---|---|---|---|
| **A. Yön işareti (seçildi)** | `PlayerController`'da `GravitySign` (+1 normal, −1 ters). Dikey hesap yapan her yer bu işaretle çarpılır. | Açık, okunabilir, testlenebilir. | ~80 satır / ~10 dosya. Gelecekteki oyuncu kodu işareti hatırlamalı. |
| B. Ayna katmanı | State'ler "zemin aşağıda" sanır; fizik katmanı ters yerçekiminde hız/girdiyi dikeyde aynalar. | Daha küçük diff. | Sızdırır: kanca noktası, duvar/kenar geometrisi dünya konumu okuyor; unutulan ayna sessiz "his" hatası olur. |
| Elendi | Karakteri 180° döndürmek (kod dünya yönüyle ışın atıyor, işe yaramaz); kamerayı/dünyayı çevirmek (karar 1'e aykırı). | | |

A seçildi; çünkü oyuncu kodu dünya konumlarını çok yerde okuyor, B'nin aynası oralara zaten girmek zorunda.

## 5. Tasarım

### 5.1 Çekirdek: `GravitySign`

- `PlayerController.GravitySign` (`int`, +1/−1) ve `SetGravitySign(int sign)`. Varsayılan +1. Değişince C# event'i `GravityChanged` (görsel ve testler için).
- Kural: oyuncu kodunda "aşağı" geçen her yer `-GravitySign` yönü olur. Tavan/zemin, "yerçekimi tarafı / karşı taraf" olarak okunur. `IsGrounded` = **yerçekimi tarafındaki** yüzeye değiyor; `IsTouchingCeiling` = karşı taraftaki.
- `PlayerStatsSO` değişmez; değerler yerçekimine göre yorumlanır (aynı his, aynalanmış).

**Dokunulacak yerler** (2026-11-24 tarama; kurucu son kez grep'lesin: `\.y\b|Vector2\.(up|down)|Gravity`):
- `KinematicPhysicsHandler`: zemin ve tavan sensörlerinin yönü (`:286`, `:318`), tavan köşe düzeltmesi (`:217–233`, "yukarı giderken" = yerçekimine karşı giderken), dikey çarpışmada tek yönlü platform kuralı (`:191`), hareketli yüzey taşıma (`:105`).
- `NormalState`: yerçekimi uygulama (`:376–412`), zıplama/hold-jump hızları, iniş kontrolü (`:264`), tavan kesmesi (`:456`), apex/fall çarpanlarının "yukarı/aşağı giderken" koşulları, duvar kayması kontrolü (`:525`).
- `SwingingState` (`:312`, `:348`, eğim kontrolü `:528`), `DualSwingingState` (`:122`, `:145`).
- `WallSlidingState` (`:66` kayma yönü, `:143` duvar zıplaması), `WallClimbingState` (zıplama; stick ekran-yönlü kalır), `LedgeClimbState` + `PlayerController` kenar algılama (`:598–646`: kenar ters yerçekiminde duvarın **alt** ucundadır).
- `AirEntry` profilleri ve `SurfaceCarry.JumpAddition` (dikey bileşenler).
- `DashState`: değişmez; yalnızca "yere inince yenilenir" `IsGrounded` üzerinden zaten doğru çalışır.
- Slingshot: fırlatma yönü dünya yönü olarak kalır (oyuncu nişan alıyor); sonrasındaki uçuş `NormalState` yerçekimini kullanır.

### 5.2 Yerçekimi bölgesi — `GravityZone`

- Yeni `New-Scripts/Gravity/GravityZone.cs`: `BoxCollider2D` trigger + `direction` (Down/Up).
- Oyuncu tarafında küçük bir `GravityZoneTracker` (oyuncuya ekli): içinde bulunduğu bölgelerin listesi; **en son girilen** geçerli. Hepsinden çıkınca Down'a döner (karar 7). Kural: oyuncunun yönü her an "içinde olduğu en son bölgenin o anki yönü, yoksa Down".
- Sınırda hızlı art arda geçişlerde görsel takla yarıda tersine dönebilmeli (hedef açıya doğru yay), baştan başlamamalı.
- Girişte yalnızca `SetGravitySign` çağrılır; hız dokunulmaz (karar 2).
- Bölgeler odanın bir parçasıdır; oda uyuyunca trigger'lar da uyur (tracker uyuyan bölgeyi listeden düşürmeli).

### 5.3 Yerçekimi node'u — `GravityFlipRotationEffect`

- Mevcut `FullRotationNode` + `IFullRotationEffect` kalıbı kullanılır; yeni node yazılmaz. Yeni `GravityFlipRotationEffect : MonoBehaviour, IFullRotationEffect` (örnek: `SpeedBoostRotationEffect`). Prefab: `Node-FullRotation.prefab`'ın varyantı.
- Node'lu oda, odanın tamamını kaplayan **tek bir `GravityZone`**'dur (karar 4). `OnFullRotationCompleted` → bu bölgenin yönü çevrilir; oyuncu bölgenin içinde olduğu için yerçekimi aynı adımda döner. Böylece karar 7 ile tek kural kalır, ayrı bir oda durumu gerekmez.
- Oyuncu odadan çıkınca Down'a döner. Bölge son yönünü korur; oyuncu geri gelince o yön uygulanır. Ölümde bölge yazıldığı yöne sıfırlanır (`PlayerHealth.OnDeath`, collectible'lar gibi; bkz. `docs/systems/death-respawn.md`). *Kurucu çağrısı.*
- Tetiklenme: `restrictionMode = OncePerConnection` (bir tutunuşta bir çevirme; tekrar çevirmek için bırak, tekrar tutun). *Kurucu çağrısı; gamepad testinde değişebilir.*
- Sallanırken yerçekimi döndüğü an sarkaç ters salınmaya başlar — istenen etki bu.

### 5.4 Oda alanı ve görsel haberi — `RoomGravity`

- Bir bölgenin yönü değişince (node ile) CLAUDE.md'deki kanal kalıbıyla duyurulur: `GravityDirectionEventChannelSO` (bölge + yeni yön). O bölgenin görselleri (`GravityArrowsVisual` vb.) dinler ve günceller. Sabit bölgelerin görselleri yalnızca kendi yönlerini gösterir.
- Oda uyanınca görsel, bölgenin o anki yönüyle başlar.

### 5.5 Ölüm ve respawn (karar 6)

Durum saklanmaz, konumdan türetilir (karar 7 ile tutarlı): node bölgeleri ölümde sıfırlanır, sonra respawn noktası bir bölgenin içindeyse o bölgenin yönü, değilse Down. Tracker respawn'da listesini temizleyip bir kez yeniden hesaplar (ışınlanma trigger exit/enter sırasını bozabilir).

### 5.5b Yön değişirken yerde/duvardaysan *(kurucu çağrısı)*

- Yerdeyken yön dönerse kenardan düşmüş gibi sayılır: coyote süresi başlar, tamponlanmış zıplama korunur, hiçbir hak yenilenmez (dash, tavana değince normal kuralla yenilenir).
- Duvardayken yön dönerse duvarda kalırsın; kayma yönü yeni yerçekimine döner.
- Sallanırken dönerse yalnızca sarkaç yönü değişir, ip kopmaz.

### 5.6 Görsel

- Fiziksel dönüş anında; **yalnızca görsel kök** (sprite/göz/kol görsellerinin ebeveyni, Rigidbody'li obje değil) Z'de 0↔180° döner, ~0.15 sn, yatay hız yönüne doğru takla. Süre `PlayerStatsSO` ya da görsel ayar SO'sunda tunable.
- 180° dönüş X'i de aynaladığı için `PlayerAnimationController`'ın `flipX` mantığı ve `PlayerEyesController` ters yerçekiminde telafi edilmeli (karakter yine baktığı yöne bakmalı).
- `ArmController`/kollar dünya konumlu kanca noktalarına gittiği için etkilenmemeli; gamepad testinde bakılır.
- Arka plan okları: yer tutucu, shader tabanlı (UiConcrete/UiDither kalıbı gibi), oklar yerçekimi yönünde kayar. Son görünüş kullanıcının kararı; ayrı task.

### 5.7 Test

- **EditMode:** saf mantık varsa (bölge önceliği, respawn'da yön türetme) test edilir.
- **PlayMode:** `bozulmamali-davranislar.md`'deki çekirdek kurallardan seçilmiş bir grubun ters yerçekimi kopyaları (tavana iniş, tavanda coyote/buffer, ters duvar kayması, ters kenar tırmanma, ters sallanma). Bu liste öneridir; plan aşamasında kurucu `bozulmamali-davranislar.md`'den kural numaralarıyla somutlaştırır, insan onaylar (CLAUDE.md kural 3). Planda bunun için ayrı bir test günü ayrılır.
- Normal yerçekimindeki tüm mevcut testler değişmeden yeşil kalmalı.
- His testi: gamepad, insan yapar.

## 6. Kurucuya kalanlar

- Hangi küçük yardımcıların (ör. `Up => Vector2.up * GravitySign`) ekleneceği; diff'i küçük tutmak şartıyla.
- `GravityZoneTracker`'ın ayrı bileşen mi `PlayerController` içinde mi olacağı.
- Yer tutucu ok görselinin uygulanışı.
- Task'lara bölme (`TASKS.md`, günde en fazla 4 × 1–1.5 saat; her `#code`'un `#test`'i aynı gün ya da ertesi gün).

## 7. Riskler / dikkat

- **Tek yönlü platformlar:** ters yerçekiminde yerçekimine göre çalışır (alttan "inilir", üstten geçilir). *Kurucu çağrısı.*
- **Hareketli platformlar ve launch pad:** platform alt yüzeyinde taşıma `IsGrounded` üzerinden çalışmalı; launch pad kendi dünya yönünde fırlatır. Test edilmeli.
- **Oda geçişleri:** ters yerçekiminde yukarı "düşerek" üst odaya geçince, orada bölge yoksa Down'a dönülür ve oyuncu geri düşer (karar 7). Üst odanın girişine Up bölgesi koymak seviye tasarımcısının işi. Ayrıca `RoomTransitionTrigger` yukarı geçişte zıplama desteği veriyorsa ters yerçekiminde yanlış yöne olabilir; kontrol edilmeli.
- **Sınırda inip çıkma:** kenarı açık bölgelerde beklenen davranış; takla animasyonu bunu rahatsız edici yaparsa gamepad testinde konuşulur.
- **Kamera:** dikey bir önden bakma/ölü bölge varsa yerçekimine göre çevrilmesi gerekebilir (taramada açık bir şey görülmedi).
- **Multiplayer:** hayalet/rakip görseli `GravitySign`'ı göndermiyorsa ters görünmez; ilk sürümde kapsam dışı, not.
