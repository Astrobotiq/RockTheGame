# Command-line tooling for automatically editing short gameplay marketing videos (Windows, Claude Code)

Scope: raw OBS gameplay recordings (16:9 and an existing 9:16 vertical capture) → trimmed, cut, captioned, music-mixed 9:16 MP4 for TikTok, Shorts and Reels, driven by an AI agent from Git Bash or PowerShell on Windows 10 with an NVIDIA GPU. Researched 2026-12-21.

Note on verification: option names and defaults for `loudnorm`, `sidechaincompress`, `afftdn`, `arnndn`, `silencedetect` and `speechnorm` were checked against the official filter docs in this session. Recipes for `crop`, `scale`, `pad`, `setpts`, `zoompan`, `subtitles`, `select`/scene, `tpad` and `concat` follow standard documented ffmpeg usage, but their doc sections were not quoted verbatim here: the doc page is about 590k characters and the fetch did not reach those sections. Do a dry run on a sample clip before relying on them.

## 1. ffmpeg: installation and recipes

### Takeaway
Install ffmpeg on Windows with winget or Scoop (gyan.dev builds). Every gyan build includes NVENC, libass (styled ASS subtitles) and librubberband; the "full" build also includes the new `whisper` filter. ffmpeg alone covers the whole edit (trim, crop to 9:16, speed ramps, freeze, punch-in, burned captions, ducking, loudnorm, NVENC encode), so it should be the pipeline's backbone.

### Cited Findings
- The gyan.dev builds come as release "essentials", "full" and "full-shared", plus git-master essentials and full. The latest release is 9.1 (2026-11-20); git master was 2026-12-21. — [gyan.dev builds](https://www.gyan.dev/ffmpeg/builds/)
- NVENC is among the "hardware-support libraries in all builds". libass and librubberband are in the essentials list, and full extends essentials. — [gyan.dev builds](https://www.gyan.dev/ffmpeg/builds/)
- The `whisper` audio filter (transcription through whisper.cpp) is listed only under "additional libraries in full build". — [gyan.dev builds](https://www.gyan.dev/ffmpeg/builds/)
- winget packages: `FFmpeg (Essentials Build)`, `ffmpeg` (release full), `FFmpeg (Shared)`. The nightly is on Scoop as `ffmpeg-gyan-nightly`. — [gyan.dev builds](https://www.gyan.dev/ffmpeg/builds/)
- **loudnorm** options and defaults: `I`=-24 (range -70 to -5), `LRA`=7, `TP`=-2, `measured_I/LRA/TP/thresh`, `offset`, `linear`=true, `print_format` (summary|json|none). Linear mode needs all four `measured_*` values; without them the filter falls back to dynamic mode. — [FFmpeg filters: loudnorm](https://ffmpeg.org/ffmpeg-filters.html#loudnorm)
- **sidechaincompress** options and defaults: `threshold`=0.125, `ratio`=2 (1–20), `attack`=20 ms, `release`=250 ms, `level_sc`=1. The official example is `ffmpeg -i main.flac -i sidechain.flac -filter_complex "[1:a]asplit=2[sc][mix];[0:a][sc]sidechaincompress[compr];[compr][mix]amerge"`. — [FFmpeg filters: sidechaincompress](https://ffmpeg.org/ffmpeg-filters.html#sidechaincompress)
- **silencedetect**: `noise`=-60dB, `duration`=2 s. Example: `silencedetect=n=-50dB:d=5`. — [FFmpeg filters](https://ffmpeg.org/ffmpeg-filters.html#silencedetect)
- **speechnorm** (evens out voice level) presets from the doc: "moderate and slow" `speechnorm=e=6.25:r=0.00001:l=1`, "strong and fast" `speechnorm=e=12.5:r=0.0001:l=1`. — [FFmpeg filters](https://ffmpeg.org/ffmpeg-filters.html#speechnorm)
- **afftdn**: `nr` noise reduction in dB (default 12), `nf` noise floor (default -50 dB), `tn` noise tracking. Doc example: `afftdn=nr=10:nf=-40`. — [FFmpeg filters: afftdn](https://ffmpeg.org/ffmpeg-filters.html#afftdn)
- **arnndn**: the `model` option is "always required" (an RNNoise model file); `mix` runs from -1 to 1 (default 1). — [FFmpeg filters: arnndn](https://ffmpeg.org/ffmpeg-filters.html#arnndn)
- Timeline editing: many filters take `enable='between(t,10,20)'`, which lets you apply zoom, text or overlay to only part of a clip. — [FFmpeg filters: timeline editing](https://ffmpeg.org/ffmpeg-filters.html)
- NVENC presets run from P1 (fastest) to P7 (slowest, highest quality). — [NVIDIA: Video Codec SDK 10 presets](https://developer.nvidia.com/blog/introducing-video-codec-sdk-10-presets); FFmpeg's `cq` is a constant-quality target from 0 to 51, where lower is better. — [ffmpeg nvenc_hevc source](https://ffmpeg.org/doxygen/trunk/nvenc__hevc_8c_source.html)
- An OBS forum user notes that NVENC quality settings may be GPU-specific and should be tested per machine. — [OBS forum](https://obsproject.com/forum/threads/nvenc-hevc-vbr-settings.151747/post-556286)

### Recipe set (standard usage; test before relying on it)
Install (PowerShell): `winget install Gyan.FFmpeg` installs the full build, which includes whisper. Check with `ffmpeg -hide_banner -encoders | findstr nvenc` and `ffmpeg -filters | findstr "whisper subtitles loudnorm"`.

Recipes, given as commands to adapt:
- **Trim (frame-accurate, re-encode):** `ffmpeg -ss 00:01:12.4 -to 00:01:19.0 -i rec.mkv -c:v h264_nvenc -preset p5 -cq 18 -c:a aac clip01.mp4`. With `-ss` before `-i`, seeking is fast and, when re-encoding, accurate. Avoid `-c copy` for short cuts because it snaps to keyframes.
- **Concat (same codec and params):** write a `list.txt` with `file 'clip01.mp4'` lines, then `ffmpeg -f concat -safe 0 -i list.txt -c copy joined.mp4`. For clips with different parameters, use the `concat` filter: `[0:v][0:a][1:v][1:a]concat=n=2:v=1:a=1[v][a]`.
- **16:9 → 9:16, centre crop:** `-vf "crop=ih*9/16:ih,scale=1080:1920:flags=lanczos,setsar=1"`.
- **Tracking crop (follow the player):** `crop` takes expressions for `x` (for example `x='clip(PX-ow/2,0,iw-ow)'`). An agent can generate a per-segment x from Unity-logged player screen positions, or use `sendcmd` to change crop x over time. A cheaper alternative suits a grapple platformer: a centre crop, plus a blurred full-frame background with the 16:9 frame letterboxed on top.
- **Blurred-background letterbox:** `-filter_complex "[0:v]scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,boxblur=20:2[bg];[0:v]scale=1080:-2[fg];[bg][fg]overlay=(W-w)/2:(H-h)/2"`.
- **Already-vertical OBS capture:** just `scale=1080:1920` (or `pad=1080:1920:(ow-iw)/2:(oh-ih)/2` if the aspect is off).
- **Slow-mo / speed ramp:** video `setpts=2.0*PTS` (half speed) with audio `atempo=0.5`. For a ramp, split the clip into segments, apply a different `setpts` to each, then concat. Smooth slow-mo from 60 fps footage: `minterpolate=fps=60:mi_mode=mci` (slow).
- **Freeze frame:** `tpad=stop_mode=clone:stop_duration=1.5` freezes the last frame of a segment; cut at the hit moment and concat.
- **Zoom punch-in (1.3× for 0.4 s):** `zoompan=z='if(between(it,3.0,3.4),1.3,1)':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=1:s=1080x1920:fps=60`. Alternatively, `scale` up and `crop` with `enable='between(t,3,3.4)'` on a split stream, overlaid back.
- **Burn ASS subtitles:** `-vf "subtitles=caps.ass"` (needs libass; all gyan builds have it). To restyle an SRT: `subtitles=caps.srt:force_style='FontName=Tiny5,FontSize=18,Outline=3,Alignment=2,MarginV=380'`. On Windows, escape the drive colon in filter paths (`C\:/path/caps.ass`) or run from the file's folder with a relative path.
- **Text / PNG overlay:** `drawtext=fontfile=font.ttf:text='WISHLIST NOW':fontsize=80:x=(w-tw)/2:y=h*0.12:enable='gte(t,12)'`, or a logo PNG via `[0:v][1:v]overlay=W-w-40:40`.
- **Duck music under voiceover:** `-filter_complex "[1:a]asplit=2[vo][sc];[2:a][sc]sidechaincompress=threshold=0.03:ratio=8:attack=20:release=400[ducked];[ducked][vo]amix=inputs=2:duration=first:normalize=0[a]"` (input 1 = VO, input 2 = music; the threshold and ratio values are starting points to tune by ear). Use `amix` rather than the doc example's `amerge` so the output stays stereo instead of 4 channels.
- **Loudness to -14 LUFS:** pass 1: `-af loudnorm=I=-14:TP=-1.5:LRA=11:print_format=json -f null -`. Pass 2: feed `measured_I/LRA/TP/thresh` plus `linear=true` back in. -14 LUFS is a common streaming target; I found no official TikTok or Reels LUFS spec this session (see Gaps).
- **NVENC encode for upload:** `-c:v h264_nvenc -preset p7 -tune hq -rc vbr -cq 19 -b:v 0 -maxrate 20M -bufsize 40M -profile:v high -pix_fmt yuv420p -r 60 -g 120 -c:a aac -b:a 192k -ar 48000 -movflags +faststart`. H.264 is the safest for all three platforms. These exact values are a common starting point, not a platform-verified spec.
- **Scene-change / highlight candidates:** `ffmpeg -i rec.mkv -vf "select='gt(scene,0.35)',showinfo" -f null - 2> scenes.txt`, then parse `pts_time`. For game footage, audio peaks are often a better highlight signal than cuts: `astats` / `ebur128` meter output or `silencedetect` inverted. Combine both with Unity-side event logging (deaths, grapples) if possible.

### Inferences
- The full gyan build (via winget) is the right single install: NVENC + libass + whisper in one binary.
- For an agent, a pipeline built from discrete ffmpeg steps (per-clip render → concat → caption burn → audio mix → loudnorm → final encode) with intermediate files is easier to debug than one giant `filter_complex`.

### Gaps
- Exact doc wording for `select` scene, `zoompan`, `subtitles`, `tpad`, `crop` and the `whisper` filter options was not retrieved (the fetch did not reach those parts of the page). The `whisper` filter's options (model path, language, destination/format, use_gpu, VAD model) should be checked locally with `ffmpeg -h filter=whisper`.
- I found no authoritative platform-published loudness target or upload bitrate for TikTok, Shorts or Reels in this session.

## 2. Automatic captions (faster-whisper / whisper.cpp / openai-whisper)

### Takeaway
faster-whisper (Python, CTranslate2) is the most convenient choice on Windows with an NVIDIA GPU: it gives word-level timestamps via `word_timestamps=True` and Silero VAD, and the README claims up to 4× the speed of openai-whisper. whisper.cpp (`whisper-cli`) is the dependency-light alternative, with CUDA/Vulkan builds, `-ml 1` word timing and `-owts` karaoke output. Whisper large-v3 is good on Turkish (roughly 6–7.5 % WER on FLEURS).

### Cited Findings
- faster-whisper: `pip install faster-whisper`. GPU needs cuBLAS for CUDA 12 and cuDNN 9. On Windows, put the NVIDIA DLLs from Purfview's archive on PATH; the pip-installed NVIDIA libraries work on Linux only. — [faster-whisper README](https://github.com/SYSTRAN/faster-whisper)
- faster-whisper does not need a system ffmpeg (it decodes with PyAV, which bundles FFmpeg). — [faster-whisper README](https://github.com/SYSTRAN/faster-whisper)
- With `word_timestamps=True`, each segment's `words` carry `start`, `end` and `word`. `vad_filter=True` uses Silero VAD (by default it removes silence over 2 s; tune with `vad_parameters`). — [faster-whisper README](https://github.com/SYSTRAN/faster-whisper)
- Benchmarks: large-v2 on GPU took 2m23s with openai-whisper vs 1m03s with faster-whisper; small on CPU took 6m58s vs 2m37s. Models include `large-v3`, `turbo` and `distil-large-v3` (the last is English-oriented). — [faster-whisper README](https://github.com/SYSTRAN/faster-whisper)
- whisper.cpp: the CLI is `whisper-cli`. CUDA via `-DGGML_CUDA=1`, Vulkan via `-DGGML_VULKAN=1`. Builds with MSVC/MinGW on Windows. `-ml 1` gives word-level timestamps and `-owts` gives karaoke-style output (needs ffmpeg). `large-v3-turbo` is a download target. — [whisper.cpp README](https://github.com/ggml-org/whisper.cpp)
- Turkish accuracy: one independent 2026 paper reports Whisper large-v3 (greedy) at 6.04 % WER on FLEURS test and 7.67 % on Common Voice 27 test — [arXiv 2611.03605](https://arxiv.org/pdf/2611.03605). A model card gives zero-shot large-v3 CER of 2.42 % on FLEURS and 5.15 % on CV25 — [BuzzASR/turkish](https://huggingface.co/BuzzASR/turkish). ElevenLabs' marketing page claims 7.5 % WER on FLEURS for large-v3, with unstated method — [ElevenLabs](https://elevenlabs.io/speech-to-text/turkish).
- Alternative path: the gyan full build's ffmpeg `whisper` filter transcribes inside ffmpeg itself. — [gyan.dev](https://www.gyan.dev/ffmpeg/builds/)

### Inferences
- Recommended: faster-whisper `large-v3` (or `turbo` for speed), `word_timestamps=True`, `vad_filter=True`, language forced (`language="tr"` or `"en"`). A ~40-line Python script can then write an ASS file where each caption line shows 2–4 words, with the active word highlighted. Use ASS `\k` karaoke tags, or emit one Dialogue event per word with an override colour (`{\c&H00FFFF&}`). Burn it with ffmpeg `subtitles=`.
- The voiceover script is written before recording, so you can align the known text rather than trust raw ASR: compare the transcript to the script and correct words, which matters most for game-specific terms in Turkish.
- Gameplay with music and SFX: transcribe the clean VO track (before mixing), not the final mix.

### Gaps
- I found no direct Turkish benchmark comparing faster-whisper, whisper.cpp and openai-whisper. All three run the same Whisper weights, so accuracy should be similar, but this is unconfirmed.
- The quality of word-level timestamps for Turkish (an agglutinative language) was not measured in any source found.

## 3. Remotion (React programmatic video)

### Takeaway
Remotion is free for individuals and companies of up to 3 people, so a solo dev qualifies. It has official agent skills (`/remotion-captions`, `/remotion-render`, etc.), which are already installed in this Claude environment. It is well suited to animated titles, kinetic captions and end-cards layered over gameplay, but it is a heavier stack (Node + Chromium) than ffmpeg. Use it for the "graphics layer", not for basic cutting.

### Cited Findings
- Free License: "For individuals and companies of up to 3 people." Company licenses: "Remotion for Creators" $25/month/seat; "Automators" $0.01/render, billed per 1,000 renders, $100/month minimum; Enterprise from $500/month. — [Remotion pricing](https://www.remotion.dev/docs/license/pricing.md)
- Agent Skills: install with `npx remotion skills add` / `npx skills add remotion-dev/skills`. The set covers create, markup (animation, typography, audio, fonts), studio, render (including OpenTimelineIO export), captions, elements, docs, license, upgrade and multimedia (Mediabunny), and is aimed at Claude Code, Codex and OpenCode. — [Remotion AI skills](https://www.remotion.dev/docs/ai/skills)
- Performance: use `<Video>` from `@remotion/media` (`<OffthreadVideo>` is "not optimized"). Tune `--concurrency` with `npx remotion benchmark`. Lower resolution renders faster. PNG frames are slower than JPEG. GPU-heavy CSS effects (blur, shadows) may bottleneck. — [Remotion performance](https://www.remotion.dev/docs/performance)

### Inferences
- A good hybrid: ffmpeg does the cuts and 9:16 crop and outputs a clean edited gameplay MP4; Remotion composites the captions (from the faster-whisper JSON), title cards and CTA end-card on top. Alternatively, Remotion renders only a transparent overlay (ProRes 4444 or WebM VP9 with alpha; slower) that ffmpeg overlays.
- Render speed for a 30–60 s 1080×1920 clip on a desktop should be minutes, not hours, but I found no benchmark. Render a short sample to measure.

### Gaps
- The docs fetched say nothing about Windows-specific issues. Remotion is generally cross-platform, but I did not confirm this from a source this session.
- I found no render-speed numbers for 1080×1920 gameplay compositions.

## 4. MoviePy v2, auto-editor, PySceneDetect

### Takeaway
Python helpers are optional. auto-editor is useful for cutting silence or dead time from long voiceover takes or idle gameplay (Unlicense, and it can export to Resolve, Premiere or Kdenlive timelines). PySceneDetect finds cuts but suits recordings with camera cuts better than continuous gameplay. MoviePy v2 is convenient for scripting but had breaking API changes from v1, so agent code written from older examples will fail.

### Cited Findings
- auto-editor cuts "dead space" by loudness and motion: `--edit audio:threshold=0.04` (default) or `audio:-19dB`, `--edit motion:threshold=0.02`, and `--margin 0.2s` (default) padding. Exports: `--export premiere|resolve|final-cut-pro|shotcut|kdenlive|edl|clip-sequence`. License: Unlicense (public domain). It also offers `npx skills add WyattBlue/auto-editor` as an agent skill. — [auto-editor README](https://github.com/WyattBlue/auto-editor)
- PySceneDetect v0.7.4 (2026-12-05): `pip install scenedetect --upgrade`. CLI examples `scenedetect -i video.mp4 detect-content list-scenes`, `split-video`, `save-images`. Detectors: Content, Adaptive (better with fast camera movement), Threshold (fades). License BSD-3. — [PySceneDetect README](https://github.com/Breakthrough/PySceneDetect)
- MoviePy v2: `set_*` methods became `with_*` (outplace), effects are classes applied with `with_effects()`, `resize/crop/rotate` became `resized/cropped/rotated`, `moviepy.editor` was removed, `TextClip` needs a font file path, and ImageMagick is no longer used (Pillow is). — [MoviePy v2 migration](https://zulko.github.io/moviepy/getting_started/updating_to_v2.html)

### Inferences
- For a fast-moving platformer, PySceneDetect's content detector will mostly trigger on room transitions and deaths or respawns, which is arguably useful as automatic "segment boundaries".
- auto-editor's `--export resolve`/`kdenlive` lets the human fine-tune an agent's rough cut in a real NLE: a good escape hatch.
- MoviePy renders frame by frame in Python and is likely slower than ffmpeg filters for long clips (inference; I found no benchmark).

### Gaps
- I found no MoviePy v2 performance data.

## 5. Voiceover: recording yourself vs TTS

### Takeaway
Recording your own voice is cheapest and most authentic: record in Audacity, then clean it in ffmpeg (`afftdn` or `arnndn` + `speechnorm` + loudnorm). For TTS, ElevenLabs paid plans (from $6/month) include a commercial licence. Piper is free, local and supports Turkish, but it is GPL-3.0 and each voice's licence must be checked.

### Cited Findings
- ElevenLabs plans: Free $0 / 10k credits (no commercial licence listed); Starter $6 / 30k (commercial licence included); Creator $22 / 121k; Pro $99 / 600k; higher tiers above. — [ElevenLabs pricing](https://elevenlabs.io/pricing)
- Piper (`pip install piper-tts`) is a fast local neural TTS under GPL-3.0. Its voice list includes Turkish (tr_TR) and English (en_GB, en_US). Each voice has a MODEL_CARD with its licence, and the project warns that "some voices may have restrictive licenses". The project is looking for maintainers. — [piper1-gpl](https://github.com/OHF-Voice/piper1-gpl), [VOICES.md](https://github.com/OHF-Voice/piper1-gpl/blob/main/docs/VOICES.md)
- ffmpeg cleanup: `afftdn=nr=10:nf=-40` (doc example); `arnndn=m=<model.rnnn>` (model required); `speechnorm` presets. — [FFmpeg filters](https://ffmpeg.org/ffmpeg-filters.html)

### Inferences
- Suggested VO chain: `highpass=f=80,afftdn=nr=12:nf=-45,speechnorm=e=6.25:r=0.00001:l=1,loudnorm=I=-16:TP=-1.5` on the VO stem, then duck the music under it and loudnorm the final mix to about -14. RNNoise `.rnnn` models are downloaded separately (for example from the GregorR/rnnoise-models repo, not verified this session).
- For a Turkish solo dev, the developer's own voice likely builds more audience connection than TTS (an opinion, not sourced).

### Gaps
- The Piper Windows install experience and Turkish voice quality were not verified. Audacity specifics were not researched.

## 6. Verifying output automatically

### Takeaway
The agent can check every render with `ffprobe` JSON (resolution, fps, codec, duration, audio presence), a second loudnorm/ebur128 measurement pass, and frame contact sheets that it reads as images, so it can catch a wrong crop, missing captions or black frames without a human.

### Cited Findings
- `loudnorm` with `print_format=json` reports measured integrated loudness, LRA and true peak, which a verification pass can reuse. — [FFmpeg filters: loudnorm](https://ffmpeg.org/ffmpeg-filters.html#loudnorm)
- PySceneDetect `save-images` saves frames per detected scene, which is useful for visual review. — [PySceneDetect](https://github.com/Breakthrough/PySceneDetect)

### Recipe set (standard usage)
- Spec check: `ffprobe -v error -show_entries stream=codec_name,width,height,r_frame_rate,pix_fmt,sample_rate,channels:format=duration,bit_rate -of json out.mp4`. Assert 1080×1920, h264, yuv420p, aac 48 kHz, duration within 15–60 s.
- Loudness check: `ffmpeg -i out.mp4 -af loudnorm=I=-14:print_format=json -f null -` (or `ebur128=peak=true`). Assert integrated loudness within -14 ± 1 and true peak at or below -1.
- Contact sheet (one image an agent can Read): `ffmpeg -i out.mp4 -vf "fps=1,scale=270:480,tile=6x5" -frames:v 1 sheet.png`. For specific moments: `-ss 00:00:03 -frames:v 1 f03.png`.
- Black or frozen frames: `blackdetect=d=0.3` and `freezedetect=n=-60dB:d=1` in a `-f null -` pass, then parse stderr.
- Caption sanity: check that the ASS or SRT has events, that the last event ends before the video duration, and that the safe zone is respected (captions above roughly the bottom 20 % of the frame, where TikTok and Reels UI covers it; this is a commonly cited guideline that was not verified this session).

### Inferences
- A good loop: render → ffprobe assert → loudness assert → contact sheet → the agent views the sheet and checks captions inside the safe area, no letterbox mistakes, and the hook visible in the first second → only then hand off for publishing.

### Gaps
- No official platform safe-zone pixel specs for TikTok, Shorts or Reels were sourced this session.
