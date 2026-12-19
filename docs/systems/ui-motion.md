# UI hareket kuralları: UI hiçbir zaman donuk olmaz

Son kod doğrulaması: 2026-12-19 (mod seçim "Kumanda" düzeni, ME5); 2026-12-19 (mod seçim "swing stick" satırı); 2026-12-12 (mod seçim ekranı, assisted hedef işareti); 2026-11-20 (HUD stamina halkası kaldırıldı, karakter yanıp sönüyor); 2026-11-14 (HUD anahtar halkası gel-git; çok oyunculu lobi bekleme ve varış; 2026-11-13 yarış HUD pist şeridi; 2026-11-12 MP sonuç ekranı, oda başlık kartı; ana menü 2026-11-09). Kaynak araştırma: [`../ui-research/menu-juice.md`](../ui-research/menu-juice.md). Görsel yön: [`../ui-research/mashup-ui.html`](../ui-research/mashup-ui.html) (Bauhaus + brutalist beton).

**Kural:** Bu projede yeni ya da değiştirilen her UI ekranı aşağıdaki kontrol listesini geçmeden "bitti" sayılmaz. Statik, yalnızca renk değiştiren bir seçim vurgusu eksik iştir. (Gerekçe: ana menü ilk hâlinde "donuktu", seçimde yalnızca dikdörtgen yer değiştiriyordu.)

## Kontrol listesi (her ekran için)

1. **Seçim yer değiştirmez, hareket eder.** İmleç/levha hedefe kayar (gerilir), anında zıplamaz.
2. **Seçilen öğe tepki verir:** büyür (~1,08x), hafif kayar (~28 birim), diğerleri soluklaşır (~%70). Sadece renk değişimi yetmez.
3. **Sahne öğeleri seçime cevap verir:** şekiller, başlık, çizgiler her seçenek için *sabit bir pozda* yerleşir. Aynı seçenek her seferinde aynı pozu alır; rastgele titreme (jiggle) yok.
4. **Sert gölge "çakılır":** seçim değişince gölge ofseti kısa süre büyür, sonra oturur.
5. **Giriş animasyonu var, ≤ ~0,6 sn:** parçalar sırayla yerine gelir; bu sürede gezinme kilitli.
6. **Boşta sürekli ama hafif hareket:** en az bir öğe (halka nefesi, derinlik sürüklenmesi). Abartı yok: okunabilirlik ve hızlı gezinme önce gelir.
7. **Çıkış/geçiş de hareketli** (en azından kısa bir kapanış), ani kesilme değil.
8. **Okunabilirlik testi:** hareket halindeyken metin okunuyor mu? Okunmuyorsa hareketi azalt (Persona'nın dersi).

## Neyi kullanırız, neyi kullanmayız

Kullan: yay (spring) hareketi, poz sistemi, kayan imleç, gölge çakılması, dalga/stagger, açık halka imleç, geometrik şekillerin boyut değişimi, ekstrüde yazı.
Kullanma: aşırı eğim/kolaj (Persona'nın punk dili, bizimki geometrik), su/akışkanlık (betonla çelişir), uzun geçişler, sürekli hareketli geniş arka plan (platformer menüsü hızlı gezilmeli), kanca ipi (denendi, iptal edildi).

## Hazır parçalar (önce bunları kullan, yenisini yazma)

| Parça | Ne yapar |
|---|---|
| `UiSpring` | Hedefe aşarak yerleşen yay. Her an yeniden hedeflenebilir (DOKill yok), hep aynı noktada durur. Hareketin temeli. |
| `UiMenuMotion` | Menü hareketi: poz, kayan imleç, etiket, delik, giriş+kilit. Yeni menü ekranı için bunu kopyala/genelleştir; sıfırdan yazma. |
| `UiExtrudedText` | Ekstrüde yazı (derinlik dengeden). |
| `UiArc` | Dinamik daire/halka/yay (boyut değişimi `localScale` ile, mesh yeniden üretilmez). |
| `UiConcreteSurface` | Beton/boya yüzey. |
| `UiThemeSO` | Palet, font, denge, çerçeve/gölge. Renk/font elle yazılmaz. |

## Önce shader'ı düşün

Yüzey etkisi (desen, örtü, şerit, kayan doku, benek) **shader'da** yapılır; doku üretip `uvRect` oynatmak ya da çok kopya nesneyle taklit etmek değil. Gerekçe: shader mesh'i ve canvas'ı kirletmez (CPU her kare en çok bir malzeme vektörü yazar), ekran çözünürlüğünden bağımsız çizer, doku/nesne yükü yok. Kalıp: UI shader'ı `Assets/Shader/`, konumu mesh köşesinden alır (kök canvas uzayı, `_ArtPixel`), malzeme `UiThemeSO`'da tutulur (build'e girsin diye), bileşen malzemenin örneğini alıp özelliklerini yazar. Örnekler: `UiConcrete` (beton benek/kalıp), `UiDither` (pause karartma). Shader olmayan işler: konum/ölçek/dönüş animasyonu (`UiSpring` + transform), yerleşim. Aday listesi ve durum: aşağıda "Shader adayları".

## Shader adayları (2026-11-09 denetimi)

| Aday | Şu an | Neden shader | Durum |
|---|---|---|---|
| Pause karartma/dither | `UiDither` shader | Doku + `uvRect` her adımda canvas'ı kirletiyordu | Yapıldı |
| Tehlike şeridi (oda kartı, MP sonuç bandı) | `UiHazard` shader + `UiHazardStripes` bileşeni | 45° çapraz sarı/ink şerit (16 pikselde 8), piksel basamaklı, her uzunlukta dikişsiz, doku yok; denge < 0,3'te düz sarı. Hiçbir `Graphic`'e eklenebilir (Image, `UiPolygon`) | Yapıldı; oda başlık kartı kullanıyor (`RoomTitleCard`). MP sonuç task'ında da `UiHazardStripes` ekle (malzeme `UiThemeSO.HazardMaterial`) |
| Dilim/daire/çokgen: dolgu + çerçeve + sert gölge | Her şekil için 2-3 `UiArc`/`UiPolygon` (pause'da ~26 grafik) | SDF shader'ı tek dörtgende dolgu+çerçeve+gölge çizer, kenar yumuşatma her ölçekte, çerçeve/gölge malzeme parametresi | Öneri, yapılmadı |
| Dilim/etiket renk geçişi (gri→sarı) | `Graphic.color` her karede değişiyor, mesh/TMP köşe rengi yeniden üretiliyor | Renk malzeme parametresi olursa mesh değişmez | SDF shader işiyle birlikte |
| Ekstrüde yazı | `UiExtrudedText`: derinlik kadar (7) TMP kopyası | Özel TMP SDF shader'ı çok örnekli ekstrüzyonu tek nesnede yapar | Öneri, yapılmadı (menü statik, maliyet küçük) |

## Uygulama kuralları ve tuzaklar

- **Unscaled zaman:** menü ve pause hareketi `Time.unscaledDeltaTime` kullanır (`timeScale = 0` iken çalışmalı). DOTween kullanılırsa `SetUpdate(true)` + her yeniden başlatmada `DOKill`. Yay bu sorunların ikisini de yaşatmaz; tercih yay.
- **Mesh yeniden üretme:** animasyon için `transform` (ölçek/konum/açı) oynat, `UiArc` alanlarını her kare değiştirme (`SetVerticesDirty` Canvas'ı kirletir). Sürekli animasyonlu öğeler gerekirse ayrı alt Canvas'a.
- **Tween süresi < gezinme tekrar hızı:** imleç geride kalmasın (`moveRepeatRate` ile birlikte ayarla).
- **İlk seçim:** `OnSelect` ilk seçimde tetiklenmeyebilir; başlangıç pozunu kodla kur (`GoTo(0, snap: true)`).
- **Boya rengi:** `UiConcreteSurface` eklenirken `OnValidate` rengi beton tonuna çeker. Boyalı yüzeyde rengi bileşenden SONRA ver.
- **Pozlar veridir:** miktarlar Inspector'da (`Pose[]`); sayıları kodun içine gömme.
- **Overlay canvas CRT dışındadır** (bkz. `../ui-research/crt-check.md`); piksel-keskin kalır.
- **Gamepad-only:** fare hover'ı için hareket yazma.

## Başlangıç değerleri (hepsi gamepad ile ayarlanır; kaynaklarda ölçü yok)

Seçim geçişi ~0,15 sn, hafif aşımlı (yay sertlik ~320, sönüm ~20). Giriş toplam ≤ 0,6 sn, öğe başına ~0,06 sn gecikme. Boşta nefes ~%3 ölçek, sürüklenme ~9 birim. Etiket büyüme 0,08, kayma 28, soluk 0,7.

## Doğrulama

Hareket gözle ve gamepad ile değerlendirilir; ajan yalnızca değerleri (hedef pozlara yerleşme) ve ekran görüntüsünü doğrular. `capture_game_view` eski kare verebilir (md5 karşılaştır). His kararı insanındır (bkz. CLAUDE.md kural 4).

## Ekran durumu

| Ekran | Hareket |
|---|---|
| Ana menü | Tamam (poz, imleç, etiket, delik, giriş). Tık sesi ve titreşim yok. |
| Mod seçim | `ModeSelectScreen` ("Kumanda", 19 Aralık; [`../mod-ekrani-kumanda-plani.md`](../mod-ekrani-kumanda-plani.md)): single player / multiplayer'dan önce, arayüz kodla kurulur, değerler `Resources/UI/ModeSelectSettings`. Solda iki eşit soru (`aim`, `swing`), sağda canlı sahne (`ModeDemoStage`: diskte ~6,7 sn döngü) ve kumanda (`ModeDemoPad`: oynayan stick'ler, tetikler, `swing` / `aim` / `free` etiketleri). Sarı yalnız odaktaki sorunun cevabı, ink öbür sorunun cevabı; saydamlık yok. Halka imleç sorular arasında yayla kayar ve döner, odaktaki soru 12 birim sağa kayar, seçilen levha 0,94 → 1 büyür ve eğilir, cevap değişince gölgesi teper (330), kiriş her odak + cevapta sabit açı alır, diskin iç halkası nefes alır. Yaylar 320/20, giriş 220/22: başlık ve sorular soldan, disk sağdan, kumanda alttan (gecikme 0–0,3 sn, kilit 0,5 sn). Onayda seçilen iki levha büyüyüp çakılır (0,3 sn), sonra parçalar geldiği yöne çıkar ve ekran söner (0,28 sn); üste binen damga kartı yok. `new here?` etiketi `assisted` ve `left stick` levhalarında; hiç onaylamamış oyuncuda ikisi seçili gelir. "X try": disk ve kumanda %6 büyür, sorular 40 birim sola çekilir, imleç gizlenir; üç node'da sallanılır ve boştaki kolun tetiğiyle atılır, boştaki kol hedefe yayla döner (220/26), B seçeneklere döner. Eksik: B ile çıkışta animasyon, tık sesi/titreşim. |
| Assisted hedef işareti | Dünya uzayı (`AssistedAimMarker`, bkz. `grapple.md`): 1,4 → 1 yayla kilitlenir, yeni node'a kayar ve teper, ~%3 nefes, halka sürekli döner, tutununca sıkışıp söner. Unscaled zaman. Eksik: gamepad ile değer ayarı. |
| Pause (radyal) | Dilimler: seçili dilim sarıya boyanır, dışarı çıkar, gölge çakılır; açılış (sıralı) ve kapanış (solma) var (`PauseMenuPanel`, bkz. `pause.md`). Arka plan (`PauseBackdrop`): daireler/üçgen dilime göre sabit pozda, boşta sürüklenir, girişte kayarak gelir. Merkez disk (oda numarası, 7 Aralık) dilimlerden önce yayla büyüyerek gelir, gölgesi çakılır, seçimde hafif teper. Eksik: tık sesi/titreşim, dilimlerin ve diskin kendi boşta hareketi. |
| HUD sayaç | `HudCounterPanel`: yıldız çeyrek dairesi yalnızca yıldız toplayınca köşeden büyüyerek gelir, 2,5 sn sonra çekilir; anahtar halkası (sayacı saran dış halka, ayrı kap) de olay güdümlü (14 Kasım): anahtarlı odaya girince eksik anahtar varsa köşeden yaylanarak açılır, 3 sn sonra çekilir ("bu odada anahtar toplanacak"); anahtar toplanınca 2,5 sn yeniden açılır ve çekilir; değişince sıçrar, anahtar çakılır. Boşta hareket bilerek yok. Karakter şeklin altına girince şekil %30'a soluklaşır (ekran noktası + pay). Eksik: tık sesi/titreşim. |
| HUD stamina | Arayüz yok (20 Kasım): kırılan halka tırmanma animasyonunu kapattığı için kaldırıldı. Son 1,5 sn karakterin gövdesi kırmızıya yanıp söner (`StaminaWarningFlash`, 7→12 Hz). Eksik: titreşim/ses uyarısı. Bkz. `wall-movement.md`. |
| Oda başlık kartı | `RoomTitleCard` (oyuna girişte bir kez): levha, kiriş, şerit soldan sırayla yaylanarak gelir, numara büyükten çakılır, ~1 sn sonra çekilir; oyunu durdurmaz. Overlay + `UiPixelScale`. Eksik: boşta hareket (1 sn'lik kart, bilerek yok), tık sesi/titreşim. Bkz. `room-title-card.md`. |
| NPC diyalog levhası | `NPCDialogueBubble` (12 Kasım): levha kenardan yaylanarak gelir, rozet ve gölge büyükten çakılır, rozet boşta ~%3 nefes alır, kapanışta kenara çekilir. Oyuncu levhanın yarısına girince karşı köşeye yaylanarak kayar (histerezis + bekleme), yine kapanırsa arka plan solar. Overlay + `UiPixelScale`, unscaled zaman. Eksik: tık sesi/titreşim, gamepad ile değer ayarı. Bkz. `npc-dialogue.md`. |
| Yarış HUD pist şeridi | `RaceTrackView` (13 Kasım): işaretçiler ve pencere yaylanarak kayar, ilk gösterimde şerit yukarıdan gelir, bölünmede zikzak açılır, bayrak alınca flama ölçek+dönüşle oturur, ceza bandı + sarsıntı, rakibin sıradaki flaması nabız atar, yerel işaretçi ~%3 nefes alır. Dash tuzağı işareti (7 Aralık) büyükten çakılarak gelir, harcanınca şişip çekilir, dururken nefes alır. Overlay + `UiPixelScale`, unscaled zaman. Eksik: tık sesi/titreşim, çıkış animasyonu, gamepad ile değer ayarı. Bkz. `../ui-research/race-hud-track.md`. |
| Çok oyunculu lobi | `LobbyScreen` (14 Kasım, düzen B): parçalar girişte kenarlardan yaylanarak gelir (gezinme ≤ 0,5 sn kilitli); seçimde kiriş seçilmeyen yana kayar, seçilmeyen yarı betona soluklaşır, seçili şekil yükselir; boşta şekiller yüzer; mod sekmesi sıçrar. Bekleme: sağ yarıda soluk sarı bantlar kayar (`UiHazard` shader: `_GapAlpha`, `_Scroll`), P2 kesik çizgili "?" küp. Rakip gelince bantlar solar, sağ yarı soldan sağa boyanır, küp düşer ve çakılır (gölge büyür). Overlay + `UiPixelScale`, unscaled zaman. Eksik: çıkış animasyonu (sahne değişir), tık sesi/titreşim, gamepad ile değer ayarı, kesik çizgilerin yürümesi. 3-2-1 lobide yok (oyun sahnesi `RaceHud`'da). Bkz. `multiplayer.md`. |
| Çok oyunculu sonuç | `RaceResultScreen` (12 Kasım): kiriş, zemin+şerit ve levha kenarlardan sırayla yaylanarak gelir; silindir/küp zeminden yükselir (kaybeden önce, kazanan son), oturunca gölge çakılır; boşta galip sütun ~8 birim yüzer (`bobAmount`). Rakip bitirmediyse yalnız "RAKİP …" plakası yükselir. Eksik: tık sesi/titreşim, çıkış animasyonu (lobiye dönünce sahne değişir), gamepad ile değer ayarı. Bkz. `multiplayer.md`. |
| Swing tutorial ipuçları | `SwingTutorialHints` (15 Kasım): iki dünya-uzayı ipucu grubu (kolu çevir + RS, ateşle + RT) adıma göre `UiSpring` ölçeğiyle (340/22) yaylanarak girer (ikon ve yazı ayrı ayrı, kendi merkezinden), çıkışta küçülüp kapanır; görünürken düz durur (nefes istenmedi); Animator `UnscaledTime`. Dünya uzayı (canvas yok), unscaled zaman. Eksik: tık sesi/titreşim, gamepad ile değer ayarı. Bkz. `swing-tutorial.md`. |
