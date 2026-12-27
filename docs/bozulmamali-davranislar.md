# Bozulmamalı davranışlar

*5 Kasım 2026'da geliştiriciyle yapılan soru-cevaptan derlendi; 10 Aralık 2026'da Celeste tarzı hareket yeniden yazımı için güncellendi (v2, [`hareket-yeniden-yazim-plani.md`](hareket-yeniden-yazim-plani.md); kalkan kurallar: W6, H3, H4). Oyuncu hareketi için yazılacak testlerin kaynağı bu liste: test, kodun bugün ne yaptığını değil, burada yazanı korur. Aynı gün kanca için v3 ([`kanca-yeniden-yazim-plani.md`](kanca-yeniden-yazim-plani.md), KY2 onayı): KY görevleri tamamlandı (2026-12-10), v3 maddelerinin hepsi kodda ve testli; hangi kural hangi testte: o belgenin sonundaki tablo.*

Sayısal değerler `PlayerStats.asset`'ten gelir ve buraya yazılmaz; ayarlanabilirler. Korunan şey kuraldır. Bilinçli bir kuralı değiştirmeden önce önce bu dosya güncellenir.

## Dash

| ID | Kural |
|---|---|
| D1 | Oyuncunun aynı anda en fazla bir dash hakkı vardır. |
| D2 | Hak yalnızca dört durumda yenilenir: yere inmek, tek ya da çift kancaya tutunmak, launch pad ve respawn. Hyper, dash `HyperRefillDelay`'i geçtikten sonra yapıldıysa yere iniş sayılır *(1 Aralık 2026, deneme, geliştirici onayı bekliyor)*. Dash başladıktan sonraki `DashRefillCooldown` içinde yere değmek hakkı yenilemez. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| D3 | Oyun, respawn'da olduğu gibi dash hakkı dolu başlar. |
| D4 | Aynı dash, kare hızından bağımsız olarak her seferinde aynı mesafeyi gider. *(16 Kasım 2026)* |
| D5 | Dash yönü 8 yönden biridir. Stick bir eksene yakınsa (yapışma açısı içinde) dash tam o eksende gider: hafif eğik stick çapraz dash vermez. Stick boşsa bakılan yön. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| D6 | Dash yönü tuşa basıldığı karede değil, hit-stop bittiği adımda okunur: tuştan hemen sonra stick'i çevirmek dash'i o yöne gönderir. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| D7 | Dash atılamayan bir anda (hak yok, hit-stop) basılan dash, buffer süresi içinde mümkün olursa atılır. *(10 Aralık 2026, hareket yeniden yazımı v2)* |

## Koşu ve hava

| ID | Kural |
|---|---|
| K1 | Koşu dijitaldir: stick eşiğin üstündeyse tam hedef hız, altındaysa sıfır. Stick'in ne kadar eğik olduğu hızı değiştirmez. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| K2 | Yatay hız hedefe ivmeyle yaklaşır (anlık değil). Havada ivme yerdekinin sabit bir katıdır; durmak da aynı ivmeyle olur. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| K3 | Hız koşu sınırının üstündeyken stick aynı yöndeyse hız yavaş söner: ileri basmak momentumu, stick'i bırakmaktan daha hızlı söndürmez. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| K4 | Yere inişte yatay hız kesilmez; sınırın üstündeyse K3'e göre söner. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| K5 | Zıplamak stick yönünde sabit bir ek yatay hız verir. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| K6 | Düşerken stick yerçekimi yönüne basılıysa düşüş sınırı daha yüksektir (hızlı düşüş); ters yerçekiminde aynalı. *(10 Aralık 2026, hareket yeniden yazımı v2)* |

## Çömelme

*(13 Aralık 2026, KH6; Celeste davranışı. Testler `DuckRulesTests` geliştirici onayı bekliyor.)*

| ID | Kural |
|---|---|
| DK1 | Yerde stick yerçekimi yönüne basılıyken oyuncu çömelir: kutu kısalır, ayak yerinde kalır. Ters yerçekiminde ayak tavan tarafıdır. |
| DK2 | Stick bırakılınca, üstte yer varsa kalkar. |
| DK3 | Üstte yer yoksa kalkılmaz. Durmuşken tavan kenarında sıkışıldıysa açık tarafa kayıp kalkar. |
| DK4 | Yerde çömelikken yürünmez; hız sönerek durulur. |
| DK5 | Aşağı basılıyken zıplama çömelik yapılır; düşerken yer varsa kendiliğinden kalkılır. |
| DK6 | Yerden ayrılınca (düşme), dash, kanca, launch pad ve duvar zıplamasında yer varsa kalkılır. Respawn ayakta başlar. |
| DK7 | Çömelikken duvara tutunulmaz. |

## Dash'li pad

*(26 Aralık 2026; plan: [`dash-pad-plani.md`](dash-pad-plani.md). Üç sayı (`LaunchPadDashMultiplier`, `LaunchPadDashGrace`, `LaunchPadDashFreeze`) gamepad onayı bekliyor.)*

| ID | Kural |
|---|---|
| PD1 | Pad'e bakan dash'le girilen fırlatma daha hızlıdır ve temasta kısa bir donma vardır; dash'siz fırlatma değişmez. "Bakmak": dash yönü fırlatma yönünün tersiyle en çok 60° (düz pad'de aşağı ve çapraz aşağı sayılır, yatay sayılmaz). Ek tuş yoktur. |
| PD2 | Dash kendi süresi dolarak bittiyse kısa bir tolerans boyunca hâlâ sayılır. Tolerans fizik adımında sayılır, hit-stop'ta azalmaz. |
| PD3 | Araya kanca, sapan, duvar, iniş, başka fırlatma, oda geçişi ya da respawn girerse biten dash sayılmaz. |
| PD4 | Pad oyuncudan önce çalışır: pad'in üstünde dash + zıplama hyper ya da super'a dönüşmez. |
| PD5 | Art arda dash'li zıplama birikmez: her biri aynı yüksekliğe atar. |

Testler: `LaunchPadDashRulesTests` (PD1–PD5), `LaunchDirectionMathTests` (PD1, PD2 sınırları).

## Swing

| ID | Kural |
|---|---|
| S1 | Sallanırken çarpılan yüzey 45°'den az eğikse karakter yere iner. |
| S2 | Çarpılan yüzey daha dikse (örneğin duvar) kanca kopar ve karakter havaya geçer. |
| S3 | Sallanırken dash atılamaz. |
| S4 | Sallanırken duvara tutunulamaz. |
| S5 | Sarkaç dünya yerçekimiyle (`CoreGravity`) sallanır (test vitesi (SV, `docs/sallanma-vitesi-plani.md`) sarkaç yerçekimini değiştirir; bu kural vites 4'tür ve testler orada koşar, oyun 2026-12-26'dan beri vites 3 ile açılır: yerçekimi × 0,75). Bırakışın tepesi, salınımın o hızla çıkabileceği yükseklikle aynıdır (v²/2g, ±%5). *(10 Aralık 2026, kanca v3)* |
| S6 | Sarkaç enerji korur: girdisiz tam turda hız kaybı %1'in altındadır, ip boyundan ve hızdan bağımsız. *(10 Aralık 2026, kanca v3)* |
| S7 | Kancaya girerken hızın ipe teğet bileşeni korunur, ip doğrultusundaki bileşen atılır. *(10 Aralık 2026, kanca v3)* |
| S8 | Stick'le pompalamak hızı yalnızca `MaxSwingSpeed`'e kadar artırır; yerçekimiyle kazanılan hız kesilmez. *(10 Aralık 2026, kanca v3)* |
| S9 | Sallanırken zıplama tuşu bir şey yapmaz; kancadan yalnızca tetiği bırakarak çıkılır (S10). *(10 Aralık 2026, kanca v3; aynı gün denendi: zıplayarak bırakış beğenilmedi, kaldırıldı)* |
| S10 | Tetiği bırakmak zıplamasız bırakıştır: teğet hız, tutma yok. *(10 Aralık 2026, kanca v3)* |
| S11 | Kancadan sonra havada normal hava kuralı geçer (K2–K3, H2); kancaya özel yatay ya da yerçekimi kuralı yoktur. *(10 Aralık 2026, kanca v3)* |
| S12 | Yerden kancada sıçrama yoktur: ip yerde gevşektir, oyuncu yerde serbestçe koşar; yerden ayrıldığı an (zıplama, kenardan düşme) salınım başlar. İp boyu yerden ayrıldığı andaki boyda kilitlenir; salınım o boyla başlar, düşüşte uzamaz. Kenardan yürüyerek düşülüp node boşluk tarafındaysa ip salınımın başında biraz kısalır ki geri sallanış bırakılan kenara çarpmasın; zıplayınca ve node arkadayken kısalmaz. *(10 Aralık 2026, kanca v3; boy kilidi ve yürüyerek düşmede kısalma 13 Aralık 2026, geliştirici kararı)* |

## Nişan modu

| ID | Kural |
|---|---|
| A1 | Varsayılan **normal** moddur: tetik, o kolun stick'i yönündeki node'a atar; stick boşken hiçbir şey olmaz. *(12 Aralık 2026)* |
| A2 | **Assisted** modda stick'siz tetik işaretli node'a atar; işaretlenen node ile tutunulan node aynıdır. Yerde sol tetik yine bir şey yapmaz. *(12 Aralık 2026)* |
| A3 | Assisted modda bir kol bağlıyken öbür tetik menzilde başka node varsa ona (çift kanca), yoksa aynı node'a (sapan / L4) atar. *(12 Aralık 2026)* |
| A4 | Assisted modda eğik sağ stick, sağ kola normal moddaki nişanı verir. *(12 Aralık 2026)* |
| A5 | Nişan modu yalnızca "hangi node" sorusunu değiştirir; fizik, haklar, ceza ve sonuç kuralları moddan habersizdir. *(12 Aralık 2026)* |

Testler: `AssistedAimRulesTests` (A2–A4; A1 aynı sınıfta `ClassicMode_NoStick_DoesNotGrab` ve normal modda koşan bütün kanca testleri).

## Swing stick

| ID | Kural |
|---|---|
| SW1 | Varsayılan **each arm**'dır: her kolun salınımını (tek kanca, spiral) kendi stick'i yönetir, çift kanca iki stick'in ortalamasını okur. *(19 Aralık 2026)* |
| SW2 | **Left stick** ayarında tek kanca, spiral ve çift kanca yalnız sol stick'i okur; çift kancada sol stick tek başına tam güç verir. *(19 Aralık 2026)* |
| SW3 | Left stick ayarında tek kancayla sallanırken boştaki kol eğik sağ stickle, sağ stick boşsa kendi stick'iyle nişan alır. Assisted nişan bu ayardan etkilenmez. *(19 Aralık 2026)* |

Testler: `SwingStickRulesTests` (SW2, SW3), `SwingInputTests` (SW1–SW3).

## Slingshot

| ID | Kural |
|---|---|
| L1 | Hak, gerilme başlar başlamaz harcanır; gerilme sırasında tetikler bırakılsa bile geri gelmez. |
| L2 | Hak yalnızca yere inmek, slingshot yenileyici (peri), cam kavanozu dash ile kırmak, launch pad ve respawn ile yenilenir. Hyper, dash `HyperRefillDelay`'i geçtikten sonra yapıldıysa yere iniş sayılır *(1 Aralık 2026, deneme, geliştirici onayı bekliyor)*. |
| L3 | Kancaya tutunmak slingshot hakkını yenilemez. |
| L4 | Hak yoksa aynı node'a iki kolla tutunmak çift kanca olur. *(11 Aralık 2026, geliştirici kararı: çift kanca geri geldi)* |
| L5 | Fırlatış zıplama tuşundan bağımsızdır: tuş fırlatışı uzatmaz, kesmez, bir teknik vermez. *(16 Kasım 2026; kanca v3'te sapan tekniği (L8) önerildi, 10 Aralık 2026'da geliştirici kararıyla çıkarıldı)* |
| L6 | Fırlatış yönü, gerilme bittiği an oyuncunun konumundan node'un merkezine çizilen çizgidir: sapan node'un merkezinden geçerek gider. Stick yönü değiştirmez (sol stick sol kolun nişanı da olduğu için stick'le yön seçmek sapanı yamuk atıyordu). *(10 Aralık 2026 kanca v3; 11 Aralık 2026 geliştirici kararı: önce 8 yön, sonra serbest stick denendi, ikisi de kalktı)* |
| L7 | Fırlatış yerçekimsiz, sabit hız ve sabit sürelidir: aynı yöne her fırlatış aynı mesafeyi alır (±0.1). Bitince `SlingEndSpeed` ile normal havaya geçer (yukarı bileşen × `EndDashUpMult`); bir yüzeye çarparsa fırlatış o an biter. *(10 Aralık 2026, kanca v3)* |
| ~~L8~~ | *Kalktı (10 Aralık 2026, geliştirici kararı): sapan tekniği (fırlatışı zıplamayla kesmek) yapılmayacak; swing'den zıplayarak çıkış (eski S9) da beğenilmemişti.* |

## Çift kanca (zincirin yerine)

Sallanırken öbür tetik + öbür stick başka bir node'u yakalarsa iki kol da tutar (yaylı çift kanca, `SwingGravity` 25); tek tetiği bırakmak öbür kolla tek kancaya düşürür, ikisini bırakmak S10–S11 ile havaya geçer. *(11 Aralık 2026, geliştirici kararı: çift kanca geri geldi; zincir kalktı)*

| ID | Kural |
|---|---|
| ~~Z1~~ | *Kalktı (11 Aralık 2026): zincir yerine çift kanca.* |
| Z2 | Çift kancaya tutunmak dash hakkını yeniler (D2); slingshot hakkını yenilemez (L3). |
| ~~Z3~~ | *Kalktı (11 Aralık 2026): iki kol farklı node'ları tutabilir.* |
| C1 | Öbür kol başka bir node'u yakalarsa (havadaki gevşek ipten de) iki kol da tutar. *(11 Aralık 2026)* |
| C2 | Tek tetiği bırakmak öbür kolla tek kancaya düşürür. |
| C3 | İki tetiği birden bırakmak hızı koruyarak havaya geçirir (S10–S11). |
| C4 | Gevşek iplerle oyuncu `SwingGravity` ile düşer; dünya yerçekimi ve sallanma vitesi etkilemez. |
| C5 | Gergin ipler oyuncuyu yay gibi taşır; girdisiz sönümlenip durur. |
| C6 | İki stick'in X ortalaması yana pompalar. |
| C7 | Dik yüzeye çarpınca iki kanca da kopar. |
| C8 | Bir kolun node'u kapanırsa öbür kolla tek kanca sürer, itme hıza eklenir. |

## Duvar

| ID | Kural |
|---|---|
| W1 | Dayanıklılık yapılana göre harcanır: sabit tutunmak yavaş (~11 sn), yukarı tırmanmak hızlı (~2.4 sn), tırmanma zıplaması bütçenin dörtte biri. Aşağı inmek ve kaymak harcamaz. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| W2 | Dayanıklılık yalnızca yere inmek, launch pad ve respawn ile dolar; duvar zıplaması doldurmaz (W14 iadesi hariç). Hyper, dash `HyperRefillDelay`'i geçtikten sonra yapıldıysa yere iniş sayılır *(1 Aralık 2026, deneme, geliştirici onayı bekliyor)*. |
| W3 | Tırmanırken kanca atılamaz, kayarken atılabilir. |
| W4 | İki duvar arasında duvar zıplaması zinciri bilerek serbesttir; kayma zorla düşürmediği için (W11) yenilenecek bir kayma hakkı yoktur. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| W5 | Tutunurken stick duvardan uzaksa zıplama duvardan dışarı atar; stick boş, yukarı ya da duvara doğruysa düz yukarı atar (tırmanma zıplaması, dayanıklılık harcar). Kayarken ve havada (W7) zıplama hep dışarı atar. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| W7 | Havadayken duvar `WallJumpCheckDistance` içindeyse zıplamak, temas ve stick yönü olmadan, yükselirken de duvardan dışarı atar; daha uzaktan zıplamak duvar zıplaması değildir. *(16 Kasım 2026)* |
| W8 | Duvara varmadan önce, buffer süresi içinde basılan zıplama, duvara varınca duvar zıplaması olur. *(16 Kasım 2026)* |
| W9 | Kayarken stick'i duvardan çekip hemen zıplamak duvar zıplamasıdır; duvarın dibinde dikey zıplama olmaz. *(16 Kasım 2026)* |
| W10 | Tutunma tuşu iki bumper'dan herhangi biridir; hangi tarafın bumper'ı olduğu fark etmez. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| W11 | Kayma oyuncuyu zorla düşürmez. Kayma yavaş başlar, sürdükçe normal düşüşe doğru hızlanır; yere inmek ve tutunmak bu süreyi doldurur. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| W12 | Dayanıklılık bitince tırmanılamaz ve karakter duvardan kayar; tutunma kilidi yoktur. Yere inene kadar dayanıklılık dolmaz. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| W13 | Duvar zıplamasında stick yatay basılıysa kısa süre yatay girdi duvardan dışarı zorlanır; stick boşsa zorlama yoktur ve oyuncu aynı duvara geri dönebilir (neutral jump). *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| W14 | Tırmanma zıplamasından sonraki kısa süre içinde duvardan uzağa basmak zıplamayı duvar zıplamasına çevirir ve o zıplamanın harcadığı dayanıklılığı geri verir. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| W15 | Tutunurken duvarın tepesine varan oyuncu (stick yukarı ya da yukarı tırmanırken) otomatik olarak üste sıçrar (climb hop). Sıçrama sırasında kontrol elden alınmaz: dash ve kanca iptal eder. Tepesi tehlikeli duvardan sıçranmaz. *(10 Aralık 2026, hareket yeniden yazımı v2)* |

## Toleranslar

| ID | Kural |
|---|---|
| T1 | Yukarı giderken tavan köşesine `CeilingCornerCorrection`'dan az değen oyuncu yana kayıp geçer; daha fazla değen tavana takılır. *(16 Kasım 2026)* |
| T2 | Yatay dash'te bir köşeye `DashCornerCorrection`'dan az değen oyuncu dikey kayıp geçer; daha fazla değen durur. *(16 Kasım 2026)* |

## Havaya giriş

Yerçekimi değerleri `PlayerStats.asset`'ten okunur. v2'de bütün girişler aynı yerçekimi kuralını kullanır; girişler yalnızca başlangıç hızında ve zıplama tutmasında ayrılır ([`movement-core.md`](systems/movement-core.md) tablosu).

| ID | Kural |
|---|---|
| H1 | Zıplama yüksekliği tuştan bağımsızdır: dokunmak ve basılı tutmak aynı tam zıplamayı verir; yerden, coyote, duvar ve tırmanma zıplamalarında. `ShortHopEnabled` açıkken yerine tuşa bağlı kısa zıplama geçer. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| H2 | Bütün havaya girişlerde yerçekimi aynı kuraldır (zıplama, yürüyerek düşme, kanca bırakışı, slingshot, launch pad, dash sonu, boost'lu yüzey). Girişler yalnızca başlangıç hızında ve zıplama tutmasında ayrılır; tuş hiçbir girişte yerçekimini değiştirmez. Tek istisna SP8. Boost'lu yüzeyden zıplamada yüzey hızı yine eklenir. *(10 Aralık 2026, v2: 16 Kasım'daki üç ayrı çıkış kuralı kararı geliştirici onayıyla kaldırıldı; eski H3 ve H4 buraya katıldı)* |

## Hareketli node

| ID | Kural |
|---|---|
| M1 | Kanca anchor'ı tutunulan node'u her fizik adımında izler (bir adım geriden). Node pasifleşirse anchor son konumda kalır, kanca kopmaz. Respawn node bağlantısını siler; ham nokta atanan anchor sabittir. *(17 Kasım 2026)* |
| M2 | Tek kancada oyuncu node'la birlikte ilerler ve ip boyu korunur. Node oyuncuyu dik bir yüzeye götürürse S2 geçerli: kanca kopar. *(17 Kasım 2026; atalet sonrası "node'un altında kalır"dan değişti)* |
| M3 | Hareket eden node'dan tek kancayı bırakınca node'un hızı × `MovingNodeLaunchMultiplier` (1), oyuncunun o anki salınım hızının üstüne eklenir. *(17 Kasım 2026)* |
| M4 | Çift kancada oyuncu node'larla birlikte ilerler; iki tetik birden bırakılınca dünyaya göre hız korunur (ortalama node hızı aktarılır). Biri sabit biri hareketli node'da hız sonlu kalır. *(17 Kasım 2026; 11 Aralık 2026, geliştirici kararı: çift kanca geri geldi)* |
| M5 | Hareket eden node'dan slingshot çıkışında node hızı geçer. *(17 Kasım 2026)* |
| M6 | Node'un ivmesi salınıma geçer: duran node kalkınca oyuncu (tek ya da çift kancada) geride kalıp sallanır. *(17 Kasım 2026)* |
| M7 | Hareket eden node'u yakalayan oyuncu node'un hızını anında almaz; dünyaya göre hızı korunur, ip onu çeker. *(17 Kasım 2026)* |
| M9 | Hareketli node'dan bırakınca taşınan yatay hız `MovingNodeCarryDecayTime` (0.6 sn) içinde söner; hareketli duvardan ayrılırken taşınan hız sönmez. *(17 Kasım 2026)* |
| M8 | Sabit hızlı gerçek node'da (interpolation açık) anchor her adım aynı kaymayı görür (±%10). *(17 Kasım 2026)* |
| M1e | İp hareketli node'a ulaşır; fırlatma animasyonu yalnızca yeni tutunuşta baştan başlar. *(17 Kasım 2026)* |

## Spiral node

| ID | Kural |
|---|---|
| SP1 | Tek kancayla spirale durgun tutunan oyuncu spiralin yönünde tam tur atar; ip boyundan bağımsız. *(17 Kasım 2026)* |
| SP2 | Spiralin tersine giderek tutunan oyuncu yavaşlar, durur ve spiral yönüne döner; dönüş anlık değildir. *(17 Kasım 2026)* |
| SP3 | Stick spiralin hızını değiştirir ama dönüşü durdurmaz, çevirmez. *(17 Kasım 2026)* |
| SP4 | Spiral oyuncuyu bir yüzeye bastırırsa kanca kopar; oyuncu takılı kalmaz. *(17 Kasım 2026)* |
| SP5 | Spiralden bırakınca S10–S11 geçerli; SP8 ayrıca. *(10 Aralık 2026, kanca v3)* *(önce H2'nin ortak kuralı)* |
| SP6 | Çift kancada motor çalışmaz; aynı spirale iki kol normal slingshot'tır. *(17 Kasım 2026; 11 Aralık 2026, geliştirici kararı: çift kanca geri geldi)* |
| SP7 | Ters dönen spiral, tutunurken kendi yönünde `reverseEveryDegrees` (360°) dönünce yön değiştirir ve tutundukça her seferinde tekrarlar; bırakınca ilk yönüne döner. Normal spiral hiç yön değiştirmez. *(17 Kasım 2026)* |
| SP8 | Spiralden tetiği bırakarak çıkış, bırakış hızından hızlıdır (spin teğetinde itme + kısa süre havada fren yok). Yalnızca spiral node'a özel; kopma, çift kanca, slingshot ve respawn'da verilmez; spinin tersine ya da çok yavaşken verilmez. *(20 Kasım 2026)* |
| ~~SP9~~ | *Kalktı (10 Aralık 2026): zıplayarak bırakış (eski S9) kaldırıldı.* |

## Yerçekimi

Ters yerçekimi `PlayerController.GravitySign` ile ([`gravity.md`](systems/gravity.md)). Normal yerçekimindeki bütün kurallar değişmeden geçerlidir. *(25 Kasım 2026)*

| ID | Kural |
|---|---|
| G1 | Ters yerçekiminde oyuncu tavana düşer ve orada yerde sayılır; sensörler yer değiştirir. |
| G2 | Tek yönlü platform yerçekimine göre çalışır: yerçekimi yönünde gelince durdurur, tersinden geçilir. Yön değişimi hıza dokunmaz. |
| G3 | Tavanda tam zıplama normal tam zıplamayla aynı yüksekliği verir; tavana inmek dash hakkını yeniler. |
| G4 | Yerdeyken yön dönerse coyote işler, tamponlu zıplama korunur, hiçbir hak yenilenmez; karşı yüzeye çarpmak yükselişi keser. |
| G5 | Ters yerçekiminde duvarda kayma yerçekimi yönüne, duvar zıplaması duvardan dışarı ve yerçekimine karşıdır. |
| G6 | Kenar duvarın alt ucundadır ve climb hop (W15) yerçekimine karşı, aynalı çalışır; duvardayken yön dönerse duvarda kalınır. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| G7 | Ters yerçekiminde durgun tutunan oyuncu node'un üstünde dinlenir ve stick ekran-yönlü iter (sağ sağa). Stick bırakılmadıkça dönüş yönü yerçekimi değişse de aynı kalır. |
| G8 | Sallanırken yön dönerse ip kopmaz, sarkaç yeni yöne salınır; hafif eğik yüzeye çarpınca inilir, dik yüzeyde kanca kopar. |
| G9 | Bölgeye girince hız korunur, yalnızca çekim yönü değişir. |
| G10 | Bölgeden çıkınca yön aşağıdır; kenarı açık bölgede salınım büyümez; kapalı bölge sayılmaz. |
| G11 | Işınlanmadan sonra yön konumdan türetilir; üst üste bölgelerde son girilen kazanır. |
| G12 | Node etrafında bir tur bölgeyi çevirir; aynı tutunuşta yalnızca bir kez. |
| G13 | Ölünce bölge yazıldığı yöne, oyuncu respawn konumunun yönüne döner; ölüm yoksa bölge yönünü korur. |
| G14 | Yön dönünce bakış yönü (dash yönü) korunur; görsel kök 180° döner, fizik objesi dönmez; animasyon yerçekimine göre dikey hızı okur. |
| G15 | Bölge okları bölgenin o anki yönünü gösterir. |

## Hyper

Deneme: yerde çapraz aşağı dash + zıplama (`HyperEnabled` ile kapatılır). Tasarım: [`superpowers/specs/2026-12-01-hyper-dash-design.md`](superpowers/specs/2026-12-01-hyper-dash-design.md). *(1 Aralık 2026, geliştirici onayı bekliyor)*

| ID | Kural |
|---|---|
| HY1 | Yerde çapraz aşağı dash sırasında zıplamak yatayda `HyperSpeedX`, dikeyde zıplama hızının `HyperJumpYMultiplier` katını verir; stick açısı fark etmez. |
| HY2 | Dash'in hit-stop'u sırasında basılan zıplama da hyper yapar. Hit-stop'ta basılan zıplama kaybolmaz; pause menüsünde ve respawn'da yazılmaz. |
| HY3 | Dash `HyperRefillDelay`'den önce zıplanırsa hiçbir hak yenilenmez; sonra (son dash adımı dahil) zıplanırsa yere iniş gibi yenilenir. |
| HY4 | Havadan gelen çapraz aşağı dash yere değince zıplamak da hyper'dır (wavedash); gecikme dolduysa dash, slingshot ve stamina yenilenir. |
| HY5 | Yerde değilken, yatay ve düz aşağı dash'te hyper olmaz. |
| HY6 | Ters yerçekiminde hyper aynalanır (stick çapraz yukarı). |
| HY7 | Hyper uçuşu yerde bitince yatay hız korunur ve K3'e göre söner (K4); hyper mesafesi kare hızından bağımsızdır. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| HY8 | `HyperEnabled` kapalıyken hyper olmaz. |
| HY9 | Yerde yatay dash sırasında zıplamak super'dır: yatayda dash'ten hızlı sabit bir hız, dikeyde normal zıplama. Hak kuralları HY3 ile aynı. *(10 Aralık 2026, hareket yeniden yazımı v2)* |
| HY10 | Duvarın yanında yukarı dash sırasında zıplamak wallbounce'tur: duvardan dışarı ve normal zıplamadan yüksek; ters yerçekiminde aynalı. *(10 Aralık 2026, hareket yeniden yazımı v2)* |

## Kavanoz

Peri ve cam kavanoz ([`collectibles.md`](systems/collectibles.md), tasarım: [`../superpowers/specs/2026-11-29-fairy-jar-design.md`](superpowers/specs/2026-11-29-fairy-jar-design.md)). *(30 Kasım 2026, geliştirici onayı bekliyor)*

| ID | Kural |
|---|---|
| J1 | Dash ile kavanoza girmek kavanozu kırar ve slingshot hakkını hemen yeniler; peri hedefe gitmez, toplanamaz hâlde yukarı uçup kaybolur ve kavanoz sıfırlanana kadar dönmez *(30 Kasım 2026, geliştirici kararı)*. Dash kavanozun kenarına teğet geçse de kırar. |
| J2 | Kavanoz dash'i kesmez, yavaşlatmaz: kavanozla ve kavanozsuz dash aynı yolu alır. |
| J3 | Dash'siz temas kavanozu kırmaz, hak vermez; oyuncu kavanozun içinden geçer (ölüm kafaları gibi) *(30 Kasım 2026, geliştirici kararı; eskiden katıydı)*. |
| J4 | Kavanozun bölgesi node ile çevrilince kavanoz yeni yerçekimi yönünde düşer ve değdiği ilk yüzeyde kırılır. Zincirli kavanozda zincir kopmaz: kavanoz ipte düşer, ip ancak kavanoz yüzeyde kırılınca ayrılır ve tavanda kalır; ip kavanozu bir yüzeye ulaştırmıyorsa kavanoz ipte asılı kalır *(30 Kasım 2026, geliştirici kararı)*. Zincirsiz kavanoz eskisi gibi serbest düşer; hak yenilenmez, peri canlı uçar. Düşen kavanoz oyuncuyu itmez, öldürmez. |
| J5 | Ölüm kavanozu asılı hâline, periyi kavanozun içine döndürür; düşerken ölünse de bölgenin ölüm sıfırlaması kavanozu yeniden düşürmez. Dash ile kırılan kavanozdan giden peri süre dolsa da dönmez, yalnızca kavanozla birlikte (ölüm, ceza) geri gelir. |

## Düzeltilen sapmalar

- **S1 ve S2, 20° ve üstü eğimler (5 Kasım 2026):** Tek kanca çarpışmayı 0.5 yarıçaplı daireyle arıyordu. Oyuncunun 1x1 kutusunun köşesi yüzeye önce değiyor, daire yüzeye ulaşamıyor ve karakter sallanmada takılı kalıyordu; 50° ve 60°'de kanca da kopmuyordu. Artık arama oyuncunun kendi kutusuyla yapılıyor. *(Çift kanca KY10'da kalktı, bu kural artık yalnızca tek kolla sallanma için.)*

## Testler

`Assets/Tests/PlayMode/`: `DashRulesTests`, `RunRulesTests` (K1–K6), `SwingRulesTests`, `SlingshotRulesTests`, `WallRulesTests`, `ToleranceRulesTests`, `AirEntryRulesTests`, `MovingNodeRulesTests`, `SpiralNodeRulesTests`, `GravityRulesTests`, `FairyJarRulesTests`, `HyperRulesTests`; kancayla ilgili ek: `FlowerNodeRulesTests`, `SwingTutorialTests`, `DashJarTutorialTests`. Saf kurallar EditMode'da: `SwingMathTests` (S5–S8), `SlingMathTests` (L6, L7), `RunMathTests`, `JumpMathTests`, `DashDirectionTests`, `ClimbMathTests`, `HyperDashMathTests`, `CornerCorrectionMathTests`. D3, `Assets/Tests/EditMode/PlayerStartStateTests` içinde. Süre ve his bandı kontrolleri `PlayerStatsSanityTests`'te. Kanca maddelerinin (S, Z, L, M, SP, D2, H1, H2) test tablosu: [`kanca-yeniden-yazim-plani.md`](kanca-yeniden-yazim-plani.md) sonu. Testler gerçek `NewScene`'i yükler, oyuncuyu odalardan uzak bir alana taşır ve girdiyi taklit eder; oyun hissini ölçmezler.

## Henüz kural olmayanlar

- **Dayanıklılık uyarısı:** Son saniyelerde uyarı isteniyor ama henüz yok ve biçimi seçilmedi (`TASKS.md`). Eklenince buraya kural olarak girer.
