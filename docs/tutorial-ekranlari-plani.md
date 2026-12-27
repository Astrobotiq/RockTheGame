# Tutorial ekranları planı: oda 2, 4, 6, 8

*2026-12-26. Onaylanan taslak: [`ui-research/tutorial-ekranlari/index.html`](ui-research/tutorial-ekranlari/index.html). Sistem: [`systems/ghost-screen.md`](systems/ghost-screen.md), önceki plan: [`hayalet-ekran-plani.md`](hayalet-ekran-plani.md). Bu belgedeki "oda N" = `RoomNew-N-New`.*

**Amaç:** Dört öğretici odada, oda 10'daki hayalet ekranıyla 10 ekran: Jump 2, Climb 2, Dash 3, Swing 3. Görünüş, yerleşim ve
tuş sırası taslaktaki gibi. Taslaktaki hareketler hesap; oyunda gerçek kayıt olacak.

## Kararlar (kullanıcı)

- Oda 2 = Jump, 4 = Climb, 6 = Dash, 8 = Swing. 10 ekranın yerleşimi onaylandı.
- Panolar zeminden **taşmaz**: kenar duvar ve platform kenarıyla aynı hizada, zemine değen kenar zeminin 0,1–0,2 birim içinde.
- Tırmanma ve kancada tuşun altındaki çizgi "basılı tut" demek; bırakılınca tuş ve çizgi söner. Oda 10 değişmez.
- Bu dört odadaki eski öğretici yazılar kalkar.
- Oda 4'teki **siyah Bauhaus blok kırmızı olur**.

## Sınırlar

- `.unity` dosyası elle düzenlenmez, sahne kaydedilmez. Odalar **prefab** olarak düzenlenir (`unity command eval`).
- Editör kullanıcıyla ortak: Play Mode'a girip çıkmadan önce sohbette sor. Açık prefab ya da kaydedilmemiş sahne varsa dokunma, sor.
- Çalışma ağacındaki başka değişiklikler kullanıcının: onlara dokunma. Kullanıcı istemeden commit ve push yok.
- Kod ve görünüm değişikliği oda 10'un iki ekranını değiştirmemeli.

## TE1: Tırmanma, duvar zıplaması ve "basılı tut" kod desteği #code

Dosyalar: `Assets/Scripts/New-Scripts/GhostScreen/` (`GhostDemoSO`, `GhostCueExtractor`, `GhostPromptRules`, `GhostScreenPrompts`), testler `Assets/Tests/EditMode/GhostScreen/`.

- [ ] `GhostInputStep` **sonuna** `Climb` ve `WallJump` ekle (sıra seri veride, eski değerler kaymasın).
- [ ] `GhostCue.EndTime` (0 = bitiş yok). Kancada kolun bırakıldığı, tırmanmada `IsWallClimbing`'in bittiği an; kırpılmamış kayıt zamanı. Kırpmada `Time` gibi `trimStart` çıkarılır.
- [ ] `GhostCueExtractor`: `IsWallClimbing` false → true = `Climb` (yön 90°). Tırmanma biterken yukarı hız > 1 ve hareket duvardan **uzağa** ise `WallJump` (yön: uzaklaşılan taraf, 0° ya da 180°). Climb hop duvara **doğru** gider, tuş sayılmaz. Bumper'ı bırakıp düşmek de sayılmaz.
- [ ] `GhostDemoSO.showHolds` (varsayılan **false**, oda 10 aynı kalsın) ve `climbButton` (`Both` / `Left` / `Right`).
- [ ] `GhostPromptRules`: `Climb` → LB `/` RB (ya da tek bumper), ardından LS yukarı; `WallJump` → LS yön + A. Bu ikisinde stick **iki nişan modunda da** görünür. Dash ve kancanın stick kuralı aynen kalır (`Auto`'da gizli).
- [ ] `GhostScreenPrompts`: `leftBumperIcon` / `rightBumperIcon` (`Reset`: LB `FullGamepadInputs_Tileset` rect (432, 48), RB (464, 48)); prefab'a da ata. `/` ayracı. `showHolds` açıkken basılı tutulan tuşun (bumper, tetik; stick değil) 0,88 birim altında 1,1 × 0,13 birim çizgi: sönük `#62ff9a` alfa 0,35, basılıyken `#ffdf3a`. `EndTime`'da tuş, stick ve çizgi söner.
- [ ] Çizginin materyali ikonlarla **ortak olmasın** (bkz. `ghost-screen.md`, ikon/ok materyali notu). Oynatma sırasında yeni nesne yaratma.
- [ ] Önce başarısız test: çıkarıcı (tırmanma başı/sonu, hop sayılmaz, duvar zıplaması yönü, düşme sayılmaz, kanca bitişi), kurallar (iki mod, tek/çift bumper), tuş sırası (bitince söner, `showHolds` kapalıyken eskisiyle aynı). Var olan `GhostScreen` testleri geçmeli.

## TE2: Eski yazıları kaldır, siyah bloğu kırmızı yap #level

- [ ] Oda 2 `Jump-Tutorial-Animation-TextEffect (1) Variant`; oda 4 ve 6 `Tutorial-Animation-TextEffect`; oda 8 `Tutorial-Animation-TextEffect`, `(1)`, `(2)`, `(3)` nesnelerini prefab'dan kaldır. Önce bunlara referans veren bileşen var mı bak. Tabandan gelen nesne silinemiyorsa kapat. Oda 8'deki `Jump-sign` tabelası **kalır**.
- [ ] Oda 4 `DynamicContent/Bauhaus_Kare_Ink` yerine `Assets/Prefab/New/Bauhaus/Platform/Bauhaus_Kare_Red.prefab` örneği: aynı ebeveyn, konum (−0,5; −7; 0), ölçek (2,5; 2; 1). Çarpışma kutusu dünyada 216…221 × 5,2…9,2 kalmalı, katman `Ground`. Yalnız oda 4; diğer odalardaki siyah bloklar değişmez.
- [ ] `OyunSirasi` ve `NewScene`'deki oda örneklerinde bu nesneleri geri getiren sahne override'ı var mı bak (yalnız oku); varsa rapor et.

## TE3: 10 panoyu yerleştir #level

`Assets/Prefab/New/GhostScreen/GhostScreen.prefab` örnekleri, odanın `DynamicContent`'i altında. Değerler **oda yerelinde**.

**Oda 2** (`RoomNew-2-New Variant.prefab`, kök (75; 0,2))

| Ekran (`GhostScreen-…`) | Demo | `rects` (x min; y min → x max; y max) | `promptRows` | `nodes` | `activeArea` x |
|---|---|---|---|---|---|
| Jump-1 | `GhostDemo-Jump1` | -29; -13,2 → -14,1; -4<br>-17; -8 → -2,1; -1 | -27,6; -5,2 | - | -38 … -1 |
| Jump-2 | `GhostDemo-Jump2` | 5; -14,2 → 13,9; -6,4<br>13,9; -12,6 → 20,2; -4,4<br>20,2; -10,6 → 22,9; -4,4 | 6,4; -7,6 | - | -1 … 39,3 |

**Oda 4** (`RoomNew-4-New Variant.prefab`, kök (219; 14,2))

| Ekran (`GhostScreen-…`) | Demo | `rects` (x min; y min → x max; y max) | `promptRows` | `nodes` | `activeArea` x |
|---|---|---|---|---|---|
| Climb-1 | `GhostDemo-Climb1` | -28; -12,2 → -16,9; 6,6<br>-16,9; 0,6 → -12,1; 6,6 | -26,6; 5,3 | - | -35 … -11 |
| Climb-2 | `GhostDemo-Climb2` | -2,9; -12,2 → 1,9; -8,8<br>1,9; -12,2 → 9,1; 6,9<br>9,1; -0,2 → 13,9; 6,9 | 3,2; 5,7 | - | -11 … 49,3 |

**Oda 6** (`RoomNew-6-New Variant.prefab`, kök (369; 14))

| Ekran (`GhostScreen-…`) | Demo | `rects` (x min; y min → x max; y max) | `promptRows` | `nodes` | `activeArea` x |
|---|---|---|---|---|---|
| Dash-1 | `GhostDemo-Dash1` | -23; -12,2 → -4,9; -3,6<br>-4,9; -11,2 → -2,1; -3,6 | -21,6; -4,8 | - | -35 … -2 |
| Dash-2 | `GhostDemo-Dash2` | 0,1; -8,2 → 4,9; 4,6<br>4,9; -4,8 → 9,1; 4,6 | 1,2; 3,4 | - | -5 … 17 |
| Dash-3 | `GhostDemo-Dash3` | 18; 0 → 30,4; 8,2 | 19,4; 7 | - | 8 … 41,3 |

**Oda 8** (`RoomNew-8-New Variant.prefab`, kök (514; 61))

| Ekran (`GhostScreen-…`) | Demo | `rects` (x min; y min → x max; y max) | `promptRows` | `nodes` | `activeArea` x |
|---|---|---|---|---|---|
| Swing-1 | `GhostDemo-Swing1` | -35,9; -6,2 → -31,1; 6<br>-31,1; -9,8 → -11,9; 6 | -34,5; 4,7 | Circle (1) | -46 … -12 |
| Swing-2 | `GhostDemo-Swing2` | -7,1; -9,8 → 7; 5<br>7; -9,8 → 12; 0,4 | -5,8; 3,8 | Circle | -12 … 45,1 |
| Swing-3 | `GhostDemo-Swing3` | 17; -9,8 → 27,4; 5<br>27,4; -9,8 → 36,1; -0,8 | 18,3; 3,8 | Circle (3) | -12 … 45,1 |

`activeArea` y bütün oda boyu (oda 2: -16,8 … 15,8, oda 4: -15,8 … 15,8, oda 6: -15,8 … 15,8, oda 8: -20 … 16,9). Alanlar bilerek örtüşür: oda 8'de 2. ve 3. ekran orta platformdan birlikte izlenir.

- [ ] Panoların taslakla aynı yerde olduğunu ve taşmadığını, zeminin/dikenin panonun önünde kaldığını kamera çekimiyle doğrula. Oda 4'te yatan adam ve oda 8'de duştaki iskelet `Background` katmanında: pano üstlerini örtmemeli.
- [ ] `showHolds`: Climb ve Swing demolarında açık. `climbButton`: Climb-1 `Both`, Climb-2 `Left` (satır sığsın).

## TE4: 10 hareketi kaydet ve kırp #level

Demolar `Assets/Scripts/New-Scripts/Tutorial/SO/`. Yöntem HE7/HE11 ile aynı: `OyunSirasi`'nde Play Mode, sanal gamepad, gerçek
girdi yolu, nişan modu yalnız çalışan örnekte `Classic`; ayarları sonunda geri al. **Play Mode'dan önce kullanıcıya sor.** x değerleri dünya koordinatı ve başlangıç noktası, gerçek fizikte ayarla.

- **Jump-1:** x≈47,5'ten sağa koş, x≈51,6'da zıpla, mavi bloğa in (x≈59,3), zıpla, havadaki platforma in ve dur.
- **Jump-2:** x≈78,5'ten koş, x≈81,2'de zıpla, sarı bloğa in (x≈87,3), zıpla, ince platformun üstünden x≈96'ya in.
- **Climb-1:** x≈193,5'ten koş, x≈198,9'da zıpla, sarı duvara tutun, yukarı tırman, climb hop ile üstüne çık.
- **Climb-2:** x≈214,5'ten asılı bloğun altından koş, x≈222,3'te sola dönüp zıpla, x=221 yüzüne tutun, y≈12'ye tırman, sağa duvar zıplaması, x≈230'a in.
- **Dash-1:** x≈343'ten koş, x≈350,4'te zıpla, tepede sağa dash, karşı basamağa in.
- **Dash-2:** (369,8; 6) üstünde dur, zıpla, tepede sağ-yukarı çapraz dash, platforma doğru (panonun sağından çıkınca kırp).
- **Dash-3:** platformdan koş, x≈383,6'da zıpla, tepede sağa dash, yeşil tehlikenin üstünden geç (zıplama trimStart ile kesilir).
- **Swing-1:** x≈478,6'dan koş, x≈482'de zıpla, tepede sağ kolla N1, x≈498'de yükselirken bırak.
- **Swing-2:** orta platformdan koş, x≈506'da zıpla, tepede sol kolla N2, x≈522,5'te yükselirken bırak.
- **Swing-3:** Swing-2 ile aynı koşunun devamı: bırakınca uçarken x≈530'da sağ kolla N3, x≈543'te bırak, sağ platforma (trimStart N2 bırakışından ≈0,16 sn sonra).

- [ ] Başlangıçta ≈0,3 sn koşu, sonda inişten ≈0,35 sn sonra kes (pano kenarından çıkanlarda çıkınca).
- [ ] `slowWindow` (0,25 hız): Dash ekranlarında dash başı −0,03…+0,17 sn; Swing'de tutunma −0,05…+0,16 sn; Jump ve Climb'da yok.
- [ ] Hareket gerçek fizikte olmuyorsa uydurma: hangi ekran ve neden, kullanıcıya söyle.
- [ ] Oda denetimi (`Rock The Game > Oda bağlantılarını denetle`) dört oda için `HayaletEkranı` uyarısı vermemeli. Hayalet panodan bilerek çıkan ekranlarda (Dash-2, Dash-3, Swing) kırpmayı kenarda bitir.

## TE5: Doğrulama ve belge #code

- [ ] Derleme temiz; EditMode `GhostScreen` testleri; commit'ten önce tam PlayMode paketi, gerçek çıktıyla rapor.
- [ ] Play Mode çekimleri `docs/ui-research/tutorial-ekranlari/oyun/`: her ekran için kritik an, oda 10'un iki ekranı (değişmediği görülsün), assisted modda bir Climb ve bir Swing.
- [ ] Oda 6 ve 8'de üç ekranla kare süresi: ekranlar kapalı/açık ölç.
- [ ] `docs/systems/ghost-screen.md`: "Odadaki ekranlar", tuş sırası, doğrulama tarihi. `docs/systems/swing-tutorial.md`'ye oda 8'in artık ekranla öğrettiğini not et.

## TE6: Gözle ve gamepad testi #test (kullanıcı)

Hareketler yazısız anlaşılıyor mu; "basılı tut" çizgisi okunuyor mu; kenarlar taşıyor mu; oda 6 ve 8'de üç ekran kalabalık mı
(fazlaysa ilk aday Dash-3); kırmızı blok yerinde mi.

Sıra: TE1 → TE2 → TE3 → TE4 → TE5 → TE6. Commit, kullanıcı isteyince.
