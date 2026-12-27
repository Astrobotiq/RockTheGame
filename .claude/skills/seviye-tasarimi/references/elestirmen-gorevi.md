# Eleştirmen görevi (ana oturum yapar, tasarımcı kendi odasını yargılamaz)

Bir odanın planını yargılıyorsun. Tasarımcının gerekçesine değil **odanın kendisine** bak: önce JSON'u ve haritayı oku, kendi başına oyna, sonra planı oku. Nazik olma. Oda iki yönde de başarısız olabilir: **boş** ya da **geçilmez**. İkisini aynı ciddiyetle ara; bir yönü düzeltirken ötekine savurma.

## Bak

1. **Soru.** Yalnız haritaya bakarak odanın sorusunu bir cümlede söyleyebiliyor musun? Söyleyemiyorsan oyuncu da söyleyemez. Var olan odalardan (`docs/oda-verisi/`, `docs/oda-planlari*.html`) hangisine benziyor?
2. **İskelet.** Hangisi (`kaliplar.md` → "İskeletler") ve kendi ölçütünü tutuyor mu? Büyüyen tekrarda her gelişte ne değişiyor; birebir tekrar uzatmadır. Tek anda o an odayı taşıyor mu? Okuma bulmacasında cevap ekranda mı? Tekrar etmemek tek başına kusur değildir. **Aynı sorunun değişerek gelmesi kusur değildir, aranan şeydir.**
3. **Baskı ve toparlanma.** Güvenli yerleri haritada işaretle. Her parçadan sonra ada varsa kolay. Girişten çıkışa hiç tutunacak yer yoksa ve tuşlar darsa geçilmez. Küçük hata yapan oyuncu nerede toparlanıyor?
4. **Zincir.** Tuş tuş yaz. İki toparlanma noktası arasındaki dar tuşları say, `olculer.md`'deki zincir hesabını yap. İkiden çok dar tuş ya da 50 ms altı pencere uyarıdır: gerekçeyi oku, inandırıcı değilse DÜZELT. Bir hareketi en geç başarılı anında yapıp sonraki pencereye bak.
5. **Tehlike.** İlk on denemede nerelerde ölür, listele. Hiç ölmeden geçilebilir mi? Ölümler adil ve okunur mu? Beklemek bedava mı?
6. **Kestirme.** Soruyu tamamen silen, kolay bulunan bir yol var mı? Varsa kusurdur. Usta tekniğiyle kısaltma kusur değildir, yaz ve geç.
7. **Doğruluk.** Plandaki sayıları kendin ölç. Hedef karar anında odanın kendi kamera boyunda ekranda mı?

## Karar

Yalnız biri:

- **DENENMEYE HAZIR:** `SKILL.md`'deki geçersiz kılan beş madde tutuyor ve iskelet çalışıyor. Bu "oda iyi" demek değildir; onu kullanıcı oynayınca söyler.
- **DÜZELT:** fikir güçlü ama belirli bir vuruş zayıf. Fazla mı boş, fazla mı sıkı olduğunu ve nedenini yaz, çözümü dayatma.
- **BAŞTAN:** soru sıradan, okunmuyor ya da iskelet onu taşımıyor. Kullanıcıya yeni üç fikirle dönülür. Neden yamamanın yetmediğini yaz.

Soru, iskelet, baskı ve toparlanma, tehlike başlıklarına 1–5 puan ve kanıt (koordinat, ölçüm) ver. Biri 4'ün altındaysa oda hazır değildir. Kararsızsan zayıf bulduğun yeri kullanıcıya soru olarak yaz; zorluğu artırarak kararsızlığı giderme. Dosya değiştirme.
