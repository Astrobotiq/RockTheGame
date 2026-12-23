#!/usr/bin/env bash
# Kullanım: bash .claude/skills/oyun-videosu/scripts/dogrula.sh <video.mp4>
# Ana dosyanın paylaşım kurallarına uyduğunu denetler, yanına <ad>_temas.png koyar.
# Çıkış kodu: 0 = geçti, 1 = en az bir HATA.
set -u
IN="${1:?video yolu ver}"
[ -f "$IN" ] || { echo "HATA: dosya yok: $IN"; exit 1; }

if ! command -v ffmpeg >/dev/null 2>&1; then
  FF=$(ls -d "$(cygpath -u "${LOCALAPPDATA:-C:/}")"/Microsoft/WinGet/Packages/Gyan.FFmpeg*/ffmpeg-*/bin 2>/dev/null | head -1)
  [ -n "$FF" ] && export PATH="$FF:$PATH"
fi
command -v ffprobe >/dev/null 2>&1 || { echo "HATA: ffprobe bulunamadı (winget install Gyan.FFmpeg)"; exit 1; }

FAIL=0
hata() { echo "HATA: $*"; FAIL=1; }
uyari() { echo "UYARI: $*"; }
ok() { echo "tamam: $*"; }

val() { ffprobe -v error -select_streams "$1" -show_entries "$2" -of default=nw=1:nk=1 "$IN" | head -1 | tr -d '\r'; }

W=$(val v:0 stream=width); H=$(val v:0 stream=height)
VC=$(val v:0 stream=codec_name); PF=$(val v:0 stream=pix_fmt)
FR=$(val v:0 stream=r_frame_rate)
AC=$(val a:0 stream=codec_name); AR=$(val a:0 stream=sample_rate)
DUR=$(ffprobe -v error -show_entries format=duration -of default=nw=1:nk=1 "$IN" | tr -d '\r')
SIZE=$(stat -c %s "$IN")
FPS=$(awk -F/ '{ if ($2>0) printf "%.2f", $1/$2; else print $1 }' <<<"$FR")

[ "$W" = 1080 ] && [ "$H" = 1920 ] && ok "1080x1920" || hata "çözünürlük ${W}x${H}, 1080x1920 olmalı"
[ "$VC" = h264 ] && ok "H.264" || hata "görüntü kodeği $VC, h264 olmalı"
[ "$PF" = yuv420p ] && ok "yuv420p" || hata "piksel biçimi $PF, yuv420p olmalı"
awk -v f="$FPS" 'BEGIN{exit !((f>29.9&&f<30.1)||(f>59.9&&f<60.1))}' && ok "fps $FPS" || uyari "fps $FPS (30 ya da 60 bekleniyor)"
if [ -z "$AC" ]; then uyari "ses yok (kasıtlı mı?)"; else
  [ "$AC" = aac ] && ok "AAC" || hata "ses kodeği $AC, aac olmalı"
  [ "$AR" = 48000 ] && ok "48 kHz" || uyari "ses örnekleme $AR"
fi
awk -v d="$DUR" 'BEGIN{exit !(d<=60)}' && ok "süre ${DUR}s" || hata "süre ${DUR}s, en fazla 60 sn"
awk -v d="$DUR" 'BEGIN{exit !(d>=8 && d<=35)}' || uyari "süre ${DUR}s, hedef 10–30 sn"
[ "$SIZE" -lt 250000000 ] && ok "boyut $((SIZE/1000000)) MB" || hata "boyut $((SIZE/1000000)) MB, 250 MB altı olmalı"

# faststart: moov atomu mdat'tan önce mi
if head -c 200000 "$IN" | grep -a -q moov; then ok "faststart"; else uyari "moov başta değil (-movflags +faststart)"; fi

# Ses seviyesi
if [ -n "$AC" ]; then
  LN=$(ffmpeg -hide_banner -nostats -i "$IN" -af loudnorm=I=-14:TP=-1:print_format=json -f null - 2>&1 | tr -d '\r')
  I=$(grep -o '"input_i" : "[^"]*"' <<<"$LN" | grep -o '[-0-9.]*' | tail -1)
  TP=$(grep -o '"input_tp" : "[^"]*"' <<<"$LN" | grep -o '[-0-9.]*' | tail -1)
  awk -v i="$I" 'BEGIN{exit !(i>=-16 && i<=-12)}' && ok "ses ${I} LUFS" || uyari "ses ${I} LUFS, hedef -14"
  awk -v t="$TP" 'BEGIN{exit !(t<=-0.5)}' && ok "tepe ${TP} dBTP" || uyari "tepe ${TP} dBTP, en fazla -1"
fi

# Siyah ve donuk kareler
BL=$(ffmpeg -hide_banner -nostats -i "$IN" -vf blackdetect=d=0.3:pix_th=0.08 -an -f null - 2>&1 | grep -c black_start)
[ "$BL" = 0 ] && ok "siyah bölüm yok" || uyari "$BL siyah bölüm (0,3 sn+) — kasıtlı mı?"
FZ=$(ffmpeg -hide_banner -nostats -i "$IN" -vf freezedetect=n=0.003:d=1.5 -an -f null - 2>&1 | grep -c freeze_start)
[ "$FZ" = 0 ] && ok "donuk bölüm yok" || uyari "$FZ donuk bölüm (1,5 sn+) — kasıtlı mı?"

# İlk kare + temas sayfası (20 kare, eşit aralık)
BASE="${IN%.*}"
ffmpeg -v error -i "$IN" -frames:v 1 -vf scale=540:-1 -y "${BASE}_ilk.png"
N=$(awk -v d="$DUR" 'BEGIN{printf "%.3f", d/20}')
ffmpeg -v error -i "$IN" -vf "fps=1/$N,scale=216:-1,tile=10x2" -frames:v 1 -y "${BASE}_temas.png"
echo "ilk kare: ${BASE}_ilk.png"
echo "temas sayfası: ${BASE}_temas.png (soldan sağa, her kare ~${N}s)"

[ $FAIL = 0 ] && echo "SONUÇ: geçti" || echo "SONUÇ: HATA var"
exit $FAIL
