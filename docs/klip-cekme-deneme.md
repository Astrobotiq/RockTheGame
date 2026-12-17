# Klip çekme: KC1 deneme sonucu

*2026-12-17, otonom oturum (kullanıcı uyuyordu). Plan: `docs/superpowers/plans/2026-12-06-klip-cekme.md`, Task 1.*

## Ne denendi, ne denenemedi

| Adım | Sonuç | Kanıt |
|---|---|---|
| obs-websocket (v5) dahili mi | **Evet** | `C:\Program Files\obs-studio\obs-plugins\64bit\obs-websocket.dll` var |
| OBS çalışıyor mu / 4455 dinleniyor mu | Hayır | `tasklist` ve `netstat` çıktısında OBS ve 4455 yok |
| Aitum Vertical kurulu mu | **Hayır** | `obs-plugins\64bit` içinde yalnız `obs-websocket.dll` eşleşti; `%APPDATA%\obs-studio\plugins` ve `C:\ProgramData\obs-studio\plugins` yok |
| `CallVendorRequest` (`aitum-vertical-canvas`) | **Denenemedi** | Eklenti kurulu değil. Plan eklentiyi kullanıcının kurmasını söylüyor; kurmadım |
| `GetVersion` / canlı tetik | **Denenemedi** | WebSocket şifresi gerekir; kural gereği şifre okunmaz/girilmez, OBS kimlik doğrulaması kapatılmaz. Canlı deneme kullanıcıya kalır |
| Display 2 kare hızı (3 ölçüm) | **Denenemedi** | OBS yakalaması ve gamepad oynanışı gerektirir. Display 2'nin URP+CRT ile çizimi KC5'te ekran görüntüsüyle doğrulanır |

## Yol seçimi: **B**

Plan ölçütü: Aitum vendor isteği çalışıyorsa A, çalışmıyorsa B. Eklenti makinede olmadığı için vendor isteği çalışamaz, bu yüzden **B** seçildi:
yatay ve dikey **tek OBS kanvasında yan yana**, tek replay buffer / kayıt, sonra ffmpeg ile ikiye bölme.

Bu bir **varsayım**: kullanıcı Aitum'u kurup `CallVendorRequest` ile çalıştırırsa A yoluna geçilebilir (`ClipCaptureTrigger.HandleAsync` tek giriş noktası, ek istek eklemek küçük iş). B yolu kod değişikliği istemez: tek `SaveReplayBuffer` / `ToggleRecord` iki görüntüyü birlikte kaydeder, bu yüzden "iki dosya aynı an" garantisi otomatik gelir.

## Kullanıcıya kalan canlı doğrulamalar

1. OBS WebSocket Server açık, port 4455, şifre ayarlı; şifre `Rock The Game/Klip/Klip tetiği` penceresine girilir (EditorPrefs).
2. Replay Buffer 30 sn, Start Replay Buffer basılı.
3. Display 2 + OBS açıkken kare hızı (Display 2'siz / Display 2'li / Display 2 + OBS).
4. (İsteğe bağlı) Aitum Vertical kurulursa vendor isteğinin çalışıp çalışmadığı.
