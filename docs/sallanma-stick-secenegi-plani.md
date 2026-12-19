# Sallanma stick'i seçeneği: iki kolla da sol stick'le sallanma

*2026-12-19, plan. Durum: **onaylandı** (2026-12-19), kod yazılmadı; task'lar `TASKS.md`'de SS1–SS6. Kardeş plan: [`otomatik-nisan-plani.md`](otomatik-nisan-plani.md).*

## Amaç

Bugün sağ kolla (RT) tutununca salınım sağ stick'e geçiyor. İsteyen oyuncu hangi kolla tutunursa tutunsun **sol stick'le** sallanabilsin: sol stick hep karakteri yönetsin. İstemeyen için bugünkü kontrol aynen kalsın.

**Hedef değil:** salınımın hızı, kuvveti ya da fiziği değişmez; tetik kuralları (basılı tut, bırakınca kop) değişmez; klavye desteği eklenmez.

**Olursa başarısızlık sayılır:** varsayılan ayarda herhangi bir davranışın değişmesi; sol stick'le sallanırken çift kanca ya da sapanın yapılamaz hale gelmesi.

## Bugün kod nasıl

| Yer | Ne okuyor |
|---|---|
| `SwingingState.ApplyArcadePendulum` | Pompa: tutunan kolun stick'i, X |
| `SwingingState.DriveSpiral` | Spiral: tutunan kolun stick'i, 2D |
| `DualSwingingState.ApplyDualSpringPhysics` | İki stick'in X ortalaması |
| `SwingingState.CheckOppositeGrappleCast` | Boştaki kolun nişanı: o kolun kendi stick'i |
| `SwingingState.HandleArmRouting` | Boştaki kolun duruşu: o kolun kendi stick'i |
| `TargetVisualizer` | Nişangâhlar: her kolun kendi stick'i |

Ayar altyapısı hazır: `GameplaySettingsSO` (`PlayerPrefs`, `Changed`). Options ekranı henüz yok; oyuna girerken açılan mod seçim ekranı (`ModeSelectScreen`) var ve yukarı/aşağı girdisini kullanmıyor.

## Tasarım

### 1. Ayar

- Ekranda **swing stick**: `each arm` (bugünkü hal, **varsayılan**) / `left stick`.
- Kodda `SwingStickMode { EachArm, LeftStick }`, `GameplaySettingsSO.SwingStickMode`, anahtar `"Gameplay_SwingStickMode"`. Tanınmayan kayıt `EachArm` olur.
- Nişan modundan bağımsız: normal ve assisted'ın ikisiyle de seçilebilir.

### 2. Sallanma (`left stick` seçiliyken)

| Durum | `each arm` (bugün) | `left stick` |
|---|---|---|
| Tek kanca, sol kol | Sol stick | Sol stick |
| Tek kanca, sağ kol | Sağ stick | **Sol stick** |
| Spiral node | Tutunan kolun stick'i | **Sol stick** |
| Çift kanca | İki stick'in ortalaması | **Yalnız sol stick, tam güç** |

Çift kancada ortalama korunsaydı sol stick tek başına yarım güç verirdi. Bugünkü tam güç (iki stick aynı yönde) artık tek stick'le elde edilir; üst sınır değişmez.

### 3. Boştaki kolun nişanı

Çakışma yalnızca **normal nişanda, sağ kolla sallanırken** var: sol stick hem pompalar hem LT'nin nişanını verirdi. Kural: `left stick` seçiliyken ve tek kancayla sallanırken boştaki kol **sağ stick'le** nişan alır.

- Sağ stick ölü bölge (`DashDirection.DeadZone`) içindeyse sol kol için sol stick yönü geçerli kalır. Böylece bugünkü alışkanlık da çalışır.
- Sonuç: sağ stick'i node'da tutup RT, ardından LT → aynı node'a sapan. Sağ stick'i başka node'a çevirip LT → çift kanca.
- Nişangâh (`TargetVisualizer`) ve boştaki kolun duruşu aynı yönü gösterir; görünen hedefle tutunulan hedef farklı olmaz.
- **Assisted nişan değişmez:** sol kol hep otomatik hedefe gider, eğik sağ stick yalnızca sağ kolu yönlendirir.
- Sallanma dışında (havada, yerde) nişan kuralları değişmez.

### 4. Kod yapısı

- **`SwingInput`** (saf, statik, `Player/`): pompa stick'i, çift kanca X'i ve boştaki kolun nişan stick'i. Stick değerlerini ve modu alır, sonucu döner.
- **`PlayerController.AimStick(ActiveArm arm)`**: nişan için tek karar noktası. `SwingingState` içinde ve `LeftStick` modunda yukarıdaki kuralı uygular, diğer her durumda kolun kendi stick'ini döner. Atış, kol duruşu ve nişangâh bunu okur.
- `SwingStickLatch` aynen kalır, yalnızca yeni X değerini okur.
- Ayar her adımda okunur: options'tan sallanırken değişse de hemen geçerli olur.

### 5. Seçim ekranı

> **2026-12-19:** buradaki satır düzeninin yerini "Kumanda" düzeni aldı: [`mod-ekrani-kumanda-plani.md`](mod-ekrani-kumanda-plani.md). Aşağısı tarihçe.

```
   [ normal ]        [ assisted ]
   swing stick   ‹ each arm ›
   each stick swings its own arm.
```

- Mod ekranında iki levhanın altına bir satır. Aşağı satıra iner, yukarı levhalara döner; sol/sağ odaktakini değiştirir. A nereden basılırsa basılsın **iki seçimi birden** kaydeder ve devam eder; B kaydetmeden döner. Odak levhalarda başlar, A'ya basıp geçen için adım sayısı artmaz.
- Alttaki açıklama odağa göre değişir. Öneri metinler: `each stick swings its own arm.` / `the left stick always swings. aim with the right one.`
- Başlık yalnız nişanı soruyor ("how do you want to aim?"). Öneri: `how do you want to play?`
- Hareket: [`systems/ui-motion.md`](systems/ui-motion.md) listesi. Satır girişte levhalardan sonra gelir, imleç satıra kayar, değer değişince yazı yandan girer ve seçilen yöndeki ok teper. `UiSpring` ve ekranın mevcut yay ayarları (320/20) kullanılır. Satır için yeni klip yok.
- Options gelince aynı satır gameplay sekmesinde, aim satırının altında olur (**ON8**).
- Steam davetiyle giren oyuncu ekranı görmez; kayıtlı ayar geçerlidir.

### 6. Çok oyunculu ve öğretici

- Herkes kendi ayarını kullanır. Ceza yok, rakibe gönderilmez, yarış kaydına yazılmaz.
- Öğreticiler tutunmayı, sapanı ve dash'i öğretiyor; hiçbirinde "şu stick'le sallan" ipucu yok. Metin değişmez.

## Elenen yollar

- **Assisted'a bağlamak:** arayüz gerektirmez, ama nişanını kendi alıp sol stick'le sallanmak isteyen seçemez. Geliştirici ayrı ayarı seçti (2026-12-19).
- **İki stick'i birden kabul etmek:** ayar gerektirmez, ama sağ stick'le nişan alırken salınım bozulur.

## Testler

- **EditMode `SwingInputTests`:** iki mod × iki kol pompa stick'i; çift kancada ortalama / tam sol; boştaki sol kol sağ stick eğikken sağı, boşken solu okur.
- **EditMode `GameplaySettingsTests`:** varsayılan `EachArm`, kaydet/yükle, tanınmayan değer, `Changed` yalnız gerçek değişimde.
- **PlayMode `SwingStickRulesTests`:**
  - Sağ kolla sallanırken sol stick pompalar, sağ stick pompalamaz.
  - Spiral ve çift kanca yalnız sol stick'i dinler.
  - Normal nişan, sağ kol bağlı: sağ stick aynı node'a + LT → sapan; başka node'a + LT → çift kanca; sağ stick boş, sol stick başka node'a + LT → çift kanca.
  - `EachArm`: sağ kolla sallanırken sol stick pompalamaz.
- **PlayMode `ModeSelectScreenTests`:** satır seçimi A ile kaydedilir, B ile kaydedilmez.
- Test tabanı (`PlayerRuleTestBase`) ayarı `EachArm`'a kurar ve geliştiricinin kayıtlı seçimini geri yazar. Mevcut PlayMode testleri değişmeden geçmeli.

## Task'lar (`TASKS.md` Active)

| Kod | Başlık | Etiket | Bekler |
|---|---|---|---|
| SS1 | `SwingStickMode` ayarı, kaydı ve EditMode testleri | #code | |
| SS2 | `SwingInput`: tek kanca, spiral ve çift kanca; testler | #code | SS1 |
| SS3 | Boştaki kolun nişanı: `AimStick`, atış, kol duruşu, nişangâh; PlayMode testleri | #code | SS2 |
| SS4 | Mod ekranında swing stick satırı | #code | SS1 |
| SS5 | Belgeler: `grapple.md`, `ui-motion.md`, GDD §5.1, `bozulmamali-davranislar.md` | #code | SS3, SS4 |
| SS6 | Sol stick'le sallanma gamepad testi | #test | SS3, SS4 |

## Gamepad testinde bakılacaklar (SS6)

1. Koşarken RT ile tutununca sol stick zaten basılı olduğundan pompa hemen başlıyor. Doğal mı, fazla mı itiyor?
2. Sağ stick node'da unutulunca LT istemeden sapan yapıyor mu?
3. Sağ stick'le nişan alırken sol stick'le salınımı sürdürmek rahat mı?
4. Çift kancada tek stick'le tam güç fazla mı?
5. Spiralde ve ters yerçekiminde yönler beklendiği gibi mi?
6. `each arm` seçiliyken her şey eskisi gibi mi?
7. Mod ekranındaki satır okunuyor ve fark ediliyor mu?
