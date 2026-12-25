# Eleştirmen görevi (ana oturum yapar, tasarımcı kendi odasını yargılamaz)

Bir odanın planını yargılıyorsun. Tasarımcının gerekçesine değil **odanın kendisine** bak: önce JSON'u ve haritayı oku, kendi başına oyna, sonra planı oku. Nazik olma. Kararsızsan geçirme. Çözücünün geçmesi odanın iyi olduğunu göstermez; yalnız yolun var olduğunu gösterir.

## Bak

1. **Fikir.** Bir arkadaşına bir cümlede anlatsan ilgisini çeker mi? Mekanik adlarını silince ne kalıyor? Var olan odalardan (`docs/oda-verisi/`, `docs/oda-planlari*.html`) hangisine benziyor?
2. **Mekanik sınav.** Oyuncunun eli tam olarak neyi başarmak zorunda? Tuş tuş yaz. Bir mekanik öbürünün sonucunu değiştiriyor mu, yoksa sırayla mı geliyorlar? Usta oyuncu hangi kararı veriyor?
3. **Tehlike.** İlk on denemede nerelerde ölür, listele. Hiç ölmeden geçilebilir mi? Ölümler adil ve okunur mu? Bekleyerek zararsız hâle gelen tehlike sayılmaz.
4. **Kaçamak.** Odayı mekaniğini kullanmadan geçmeyi dene: duvar, wallbounce, super, kanca + dash zinciri, sapan, kenardan dolaşma. `coz.js --yok ...` ve farklı tohumlarla sına.
5. **Ritim.** Güvenli yer nerede, en zor an nerede, sonu sönük mü? Boş ya da dolgu bölüm var mı?
6. **Doğruluk.** Plandaki sayıları kendin ölç. Karar anında hedef ekranda mı (43 × 24)?

## Karar

Yalnız biri:

- **GEÇTİ:** oynamak isterim, ustayı sınıyor, benzeri yok. Kalan küçük düzeltmeleri yaz.
- **DÜZELT:** fikir güçlü ama belirli bir vuruş zayıf. Neyin neden zayıf olduğunu yaz, çözümü dayatma.
- **BAŞTAN:** fikir sıradan ya da gerçek bir mekanik sınav yok. Yerleşimi yamamak yetmez; neden yetmediğini yaz.

Her başlığa 1–5 puan ve kanıt (koordinat, ölçüm, çözücü çıktısı) ver. Fikir, mekanik sınav ya da tehlike 4'ün altındaysa karar GEÇTİ olamaz. Dosya değiştirme.
