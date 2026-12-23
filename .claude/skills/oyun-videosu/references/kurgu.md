# Kurgu tarifleri (ffmpeg, Windows / Git Bash)

Komutlar repo kökünden çalıştırılır (font ve göreli yollar buna göre). Değişkenler: `V=$USERPROFILE/Videos/RockTheGame-Videolar/<slug>`, `FONT=Assets/UI/Fonts/Jost-800-Heavy.ttf`.

**Encoder:** Önce NVENC (`h264_nvenc`) denenir. Hata verirse `libx264 -preset slow -crf 18` kullanılır.

İşaretli (✓) tarifler 2026-12-21'de bu makinede denendi. İşaretsiz olanlar ilk kullanımda kısa bir klipte denenir. Doğru çalışırsa ✓ eklenir.

## ffmpeg'i bulmak

winget kurulumundan sonra yeni açılan terminallerde `ffmpeg` PATH'te olur. Bash açıkken kurulduysa şu komutla bulunur:

```bash
FF=$(ls -d "$(cygpath -u "$LOCALAPPDATA")"/Microsoft/WinGet/Packages/Gyan.FFmpeg*/ffmpeg-*/bin 2>/dev/null | head -1); export PATH="$FF:$PATH"
```

## İnceleme

```bash
# Boyut, fps, süre ✓
ffprobe -v error -select_streams v:0 -show_entries stream=width,height,r_frame_rate:format=duration -of default=nw=1 "$IN"

# Temas sayfası: her N saniyede bir kare, 5x4 ızgara, zaman damgalı ✓
# (dosyanın süresine göre fps=1/N seç: 30 sn → N=1.5, 2 dk → N=6)
ffmpeg -v error -i "$IN" -vf "fps=1/$N,scale=384:-1,drawtext=fontfile='$FONT':text='%{pts\:hms}':x=8:y=8:fontsize=28:fontcolor=white:box=1:boxcolor=black@0.6,tile=5x4" -frames:v 1 -y "$V/ara/temas.png"
```

Temas sayfası `Read` ile okunur. Kare damgası `pts`'dir; `fps` filtresinden sonra damgalar N'nin katları olur.

## Kesme

```bash
# Hızlı ve kare-doğru kesme: yeniden kodlar ✓
ffmpeg -v error -ss 12.4 -to 19.8 -i "$IN" -c:v h264_nvenc -preset p5 -cq 18 -c:a aac -b:a 192k -y "$V/ara/p1.mp4"

# Parçaları birleştir (aynı boyut, fps ve kodek) ✓
printf "file '%s'\n" "$V/ara/p1.mp4" "$V/ara/p2.mp4" > "$V/ara/liste.txt"
ffmpeg -v error -f concat -safe 0 -i "$V/ara/liste.txt" -c copy -y "$V/ara/kaba.mp4"
```

## 16:9 → 9:16

Yaklaşık sırayla en iyiden en zayıfa:

1. **Dikey kayıt:** Unity'nin dikey kamerası (`VerticalClipCamera`, Display 2) ve OBS'te yan yana tuval. Bkz. "Yan yana kayıt".
2. **Kırpma:** 1080 yükseklikte 608×1080 alınır, 1080×1920'ye büyütülür. Pixel/CRT görüntüde büyütme yumuşatır; `flags=lanczos` kullan.
   ```bash
   # Ortadan ✓
   ffmpeg -v error -i "$IN" -vf "crop=ih*9/16:ih:(iw-ih*9/16)/2:0,scale=1080:1920:flags=lanczos,setsar=1" -c:v h264_nvenc -cq 18 -c:a copy -y "$OUT"
   # Oyuncu ortada değilse x'i elle ver (temas sayfasından oku); zamana göre kaydırmak için:
   # crop=608:1080:'clip(X0+(X1-X0)*t/T,0,iw-608)':0
   ```
3. **Bulanık arka plan:** Kare bütün görünür, üstte ve altta oyunun bulanık bir kopyası durur. Kanca yazısı üst boşluğa sığar. ✓
   ```bash
   ffmpeg -v error -i "$IN" -filter_complex "[0:v]split[a][b];[a]scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,boxblur=30:2,eq=brightness=-0.15[bg];[b]scale=1080:-2:flags=lanczos[fg];[bg][fg]overlay=(W-w)/2:(H-h)/2,setsar=1" -c:v h264_nvenc -cq 18 -c:a copy -y "$OUT"
   ```
4. **Kare kırpma ve bulanık arka plan.** Yatay kayıt için **varsayılan** budur. 1080×1080'lik bir kare oyuncunun etrafından kırpılır ve bulanık arka planın üstüne konur. Oyuncu 3. yöntemden yaklaşık 1,8 kat büyük çıkar, oda da görünür. Kanca yazısı üstteki boşluğa sığar. ✓
   ```bash
   # OX = karenin oyuncuya göre yatay kayması (px, 0 = orta); temas sayfasından oku
   ffmpeg -v error -i "$IN" -filter_complex "[0:v]split[a][b];[a]scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,boxblur=30:2,eq=brightness=-0.15[bg];[b]crop=ih:ih:clip((iw-ih)/2+OX\,0\,iw-ih):0,scale=1080:1080:flags=lanczos[fg];[bg][fg]overlay=(W-w)/2:(H-h)/2+80,setsar=1" -c:v h264_nvenc -cq 18 -c:a copy -y "$OUT"
   ```
   Kare ortanın 80 px altına konur. Böylece üstteki 420 px'lik boşluk kanca yazısına kalır.

   **OX her parça için ayrı seçilir; kırpma parça kesildikten sonra yapılır.**
   - Test: iki parçaya tek bir OX=200 verildi. İkinci parçada oyuncu kareden sola çıktı. Son 2 sn boş kaldı ve `dogrula.sh` bunu "donuk bölüm" uyarısıyla yakaladı.
   - Oyuncu parça içinde yer değiştiriyorsa takip eden kırpma kullan. Önce parçanın temas sayfasından oyuncunun 1920 ölçeğindeki x'ini birkaç anda oku. Sonra doğrusal bir ifade yaz: ✓
     ```bash
     # oyuncu x: t=0'da 1300, t=2.4'te 170 → x(t)=1300-470*t
     [b]crop=1080:1080:'clip(1300-470*t-540,0,iw-1080)':0[fg]
     ```
   - Parçada oda geçişi varsa (kamera sıçrar) parçayı geçişten önce bitir.

   Test: 2 Aralık kaydında oyuncu 1920×1080 karede çok küçük kalıyor (oyun kamerası ortho ≥12). Bulanık arka planda bile zor seçiliyor. Ortadan kırpınca oyuncu bazen kadrajdan çıkıyor. Kırpma yapmadan önce temas sayfasında oyuncunun x konumuna bak.

   Odanın tamamı görünmeli mi (F3, F5), yoksa oyuncu büyük mü olmalı (F1, F2)? Formata göre 2, 3 ve 4 arasından seç; yatay kayıtta varsayılan 4.

## Yan yana kayıt

Bu, KC1'de seçilen B yolu. OBS tuvalinde yatay ve dikey görüntü yan yana durur. Henüz kurulmadı: KC6 ve KC7 bekliyor. Şu an OBS tuvali 1920×1080 ve yalnızca yatay kaydediyor.

Kurulduğunda tuval düzenini (dikey bölgenin x, y, w ve h değerlerini) buraya yaz. Dikey kesim şöyle olur:

```bash
ffmpeg -i "$IN" -vf "crop=W:H:X:Y,scale=1080:1920:flags=lanczos" ...
```

## Hız

```bash
# Ağır çekim %50 (görüntü + ses): setpts ve atempo ✓
ffmpeg -v error -i "$IN" -filter_complex "[0:v]setpts=2*PTS[v];[0:a]atempo=0.5[a]" -map "[v]" -map "[a]" -c:v h264_nvenc -cq 18 -y "$OUT"
# Ani hızlanma için parçayı üçe böl (normal / yavaş / normal) ve birleştir. Sürekli rampa ffmpeg'de zahmetli.
```

## Dondurma ve yakınlaşma

```bash
# Son kareyi 1 sn dondur
-vf "tpad=stop_mode=clone:stop_duration=1"
# Ani yakınlaşma (1.0 → 1.3, 0,2 sn içinde, t0'dan başlayarak), 1080×1920 üstünde
-vf "scale=iw*2:-1,zoompan=z='if(between(it,T0,T0+0.2),1+1.5*(it-T0),if(gt(it,T0+0.2),1.3,1))':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=1:s=1080x1920:fps=60"
```

`zoompan` yavaş çalışır ve karenin içeriğini kaydırabilir. Kısa bir parçada dene.

## Yazı

```bash
# Kanca yazısı: iki satır, ortalı, ilk kareden 3,5 sn'ye kadar, güvenli kutunun üstünde ✓
printf 'TWO HANDS.\nTWO HOOKS.' > kanca.txt    # repo kökünde geçici; iş bitince sil
-vf "drawtext=fontfile='$FONT':textfile=kanca.txt:text_align=C:line_spacing=10:fontsize=96:fontcolor=white:borderw=8:bordercolor=0x101030:x=(w-text_w)/2:y=300:enable='lt(t,3.5)'"
```

- **Genişlik:** Jost Heavy'de bir harf yaklaşık 0,65 × yazı boyutu genişliğindedir. Satır 840 px'i geçmemeli.
  - 96 px'te satır başına en fazla yaklaşık **13 karakter** sığar. 72 px'te bu yaklaşık 18 karaktere çıkar.
  - Uzun cümleyi iki satıra böl. Test: tek satır "TWO HANDS. TWO HOOKS." 88 px'te kenarlardan taştı.
- **Yol:** `textfile`, `subtitles` ve `fontsdir` için Windows'ta mutlak yol `C\:/...` kaçışı ister. Dosyayı repo köküne kopyalayıp göreli yol vermek en kolayı; iş bitince sil.
- **Tek satırlık kısa metin:** `text='...'` de olur. `:` yerine `\:` yaz.

## Altyazı (seslendirme varsa)

1. Seslendirmeden kelime zamanlarını çıkar. Hazır araç yok. İlk seslendirmeli videoda kullanıcıya sor, sonra `faster-whisper` kur:
   ```powershell
   pip install faster-whisper
   ```
   GPU için CUDA 12 ve cuDNN 9 gerekir. Yoksa `device="cpu", compute_type="int8"` ile çalıştır; kısa bir ses için yeterince hızlıdır.
   Bilinen metin elimizde olduğu için çıkan sözcükleri metinle düzelt. Zaman damgası whisper'dan gelir, yazım metinden.
2. Kelime zamanlarından bir `.ass` dosyası üret. Kurallar:
   - Stil: `Jost* 800 Heavy`, 68 px, beyaz, kontur 6, `Alignment=2`, `MarginV=760`. Bu, alttan 760 px demek; yazı y≈1160'a düşer.
     - Font adı birebir böyle yazılmalı. Yalnızca `Jost` yazılırsa libass Arial'e düşüyor.
   - Satır başına 2–4 kelime.
   - Söylenen kelime `{\c&H00D7FF&}` ile vurgulanır.
   - `PlayResX: 1080`, `PlayResY: 1920` yazılır.
   - Örnek satır:
     ```
     Style: Ana,Jost* 800 Heavy,68,&H00FFFFFF,&H00FFFFFF,&H00301010,&H00000000,-1,0,0,0,100,100,0,0,1,6,0,2,120,120,760,1
     Dialogue: 0,0:00:00.00,0:00:02.00,Ana,,0,0,0,,{\c&H00D7FF&}SWING{\c&HFFFFFF&} LIKE YOU MEAN IT
     ```
3. Videoya göm (göreli yollarla, repo kökünden): ✓
   ```bash
   -vf "subtitles=altyazi.ass:fontsdir=Assets/UI/Fonts"
   ```

## Ses

```bash
# Seslendirme temizliği: gürültü azaltma, konuşma normalizasyonu (✓ sentetik sesle; gerçek seste kulakla dinlet)
ffmpeg -v error -i "$V/ham/ses.wav" -af "highpass=f=80,afftdn=nf=-25,speechnorm=e=6:r=0.0001:l=1" -ar 48000 -y "$V/ara/ses_temiz.wav"

# Müzik + oyun sesi + seslendirme: seslendirme gelince müzik kısılır (sidechain) (✓ çalışıyor; seviyeleri kulakla ayarla)
ffmpeg -v error -i video.mp4 -i muzik.wav -i ses_temiz.wav -filter_complex \
 "[1:a]volume=0.6[m];[2:a]asplit[vo][sc];[m][sc]sidechaincompress=threshold=0.03:ratio=8:attack=20:release=300[md];[0:a]volume=0.5[g];[g][md][vo]amix=inputs=3:normalize=0:duration=first[mix]" \
 -map 0:v -map "[mix]" -c:v copy -c:a aac -b:a 192k -y "$OUT"

# Son adım: -14 LUFS, tepe -1 dBTP (tek geçiş; çoğu iş için yeterli) ✓
-af "loudnorm=I=-14:TP=-1:LRA=11"
```

Oyunun geçici sesleri kötüyse `[0:a]` karışımdan çıkarılır. Hangi seslerin geçici olduğunu kullanıcıya sor.

## Son çıktı ✓

```bash
ffmpeg -v error -i "$IN" -c:v h264_nvenc -preset p7 -rc vbr -cq 19 -b:v 12M -maxrate 16M -bufsize 24M -profile:v high -pix_fmt yuv420p -r 60 \
  -c:a aac -b:a 192k -ar 48000 -movflags +faststart -y "$V/cikti/<slug>.mp4"
```

Sonra `scripts/dogrula.sh` çalıştırılır.

## Remotion

Hareketli grafikler gerekebilir: sayaç animasyonu, karaoke altyazı, önce/sonra perdesi. ffmpeg bunları zor yapar. Böyle durumlarda kurulu `remotion:*` skill'leri kullanılabilir. Remotion, en fazla 3 kişilik ekiplere ücretsiz. İlk kullanımda kullanıcıya sor; kurulum ve npm projesi gerektirir. Kesim ve ses yine ffmpeg'de yapılır. Remotion yalnızca grafik katmanını çizer.
