# Saat görselleri: ChatGPT promptları

Her saat türü için promptlar tam ve tek başına kopyalanabilir. Bir türün promptlarını **aynı ChatGPT sohbetinde, sırayla** gönder: önce gövde, sonra rakamlar, varsa en son sarkaç. Böylece stil tutarlı kalır.

Ürettikten sonra kontrol et:
- Arka plan gerçekten şeffaf mı? (ChatGPT bazen dama desenini resmin içine çizer.)
- Gövdede kadranın içi boş mu?
- Rakamlar 1-12 sırasıyla, eksiksiz ve tekrarsız mı?
- Sarkaç dik mi, pivot noktası tam üst ortada mı?

| Tür | Gövde | Rakamlar | Sarkaç |
|---|---|---|---|
| A. Duvar sarkaçlı saat | A1 | A2 | A3 |
| B. Ayaklı (dede) saat | B1 | B2 | B3 |
| C. Raf / şömine saati | C1 | C2 | yok |
| D. Çift zilli çalar saat | D1 | D2 | yok |
| E. Guguklu saat | E1 | E2 | E3 |
| F. Okul / istasyon saati | F1 | F2 | yok |
| G. Kule tipi dev duvar saati | G1 | G2 | G3 |

---

## A. Duvar sarkaçlı saat

### A1: Gövde

```
Create a 2D game sprite of a tall wall-hanging pendulum clock: a carved scroll crest with a central finial on top, a thick projecting cornice, turned wooden columns on the left and right sides, a round dial in the upper part, a tall glazed pendulum window below the dial, a small shelf base and a turned finial hanging from the bottom.

This is ONLY the clock BODY, made as one layer of a game asset:
- The circular dial area must be completely EMPTY and transparent: draw only the round brass bezel ring, nothing inside it. No numbers, no hands, no face, no center pin. A different game object will be placed inside this circle later.
- The dial circle must be a perfect circle, horizontally centered on the clock.
- Do NOT draw the pendulum. Paint the pendulum window's interior as a flat dark color (#1E120A) with nothing inside it. Make the window wide enough for a pendulum to swing about ±20° inside it.

Technical and style requirements:
- Perfectly flat front orthographic view for a side-view platformer. No perspective, no 3/4 angle.
- Fully transparent background (PNG with alpha). No wall, no floor, no room, no cast shadow, no reflections, no text, no watermark, no signature.
- Smooth illustrated print style: bold dark ink outlines with thick, consistent weight, flat color fills, shading done only with coarse halftone dots like a risograph print. Not pixel art, not photorealistic, not a 3D render, no gradients, no glossy highlights.
- Big readable silhouette, chunky simplified shapes. Simplify the carving into a few bold shapes. No wood grain, no thin lines, no tiny details: the sprite is shown small on screen (about 90 pixels tall) through a CRT filter.
- Limited palette: ink #140C1C for outlines, dark warm wood browns (#2A170A, #4A2A16, #6B3E22), brass/gold #FCAE04 for the bezel and fittings, with tiny accents of red #FC1E00 and teal #289AA4. Keep orange out of large areas.
- The clock must read clearly against a light cream background (#FFF1D3): dark body, strong outline.
- Tall portrait canvas, the clock centered with even empty margin on all sides, nothing cropped.
```

### A2: Rakamlar

```
In exactly the same illustration style as the wall pendulum clock you just made, create ONLY the numerals of its dial as a separate 2D game sprite.

- The 12 hour numerals as Roman numerals I to XII (use IIII for four), arranged in a perfect circle, evenly spaced every 30 degrees, XII at the top. Each numeral stays upright; do not rotate them along the circle.
- A ring of minute tick marks just outside the numerals: one every 6 degrees, a thicker mark at each hour.
- Everything else fully transparent: no dial face, no background disc, no bezel, no hands, no center pin. The center of the circle must stay EMPTY (about 55% of the circle's diameter), because a game object goes there.
- Square canvas, the numeral circle centered exactly in the canvas, with a small even margin.
- Ink color #140C1C only. Thick, bold, chunky serif strokes, large enough to read when the whole image is shown 90 pixels wide through a CRT filter. No thin hairlines.
- Flat front view, fully transparent background (PNG with alpha), no shadow, no texture, no extra text, no watermark. Not pixel art, not 3D.
```

### A3: Sarkaç

```
In exactly the same illustration style as the wall pendulum clock you just made, create ONLY its pendulum as a separate 2D game sprite.

- A brass rod with a round brass bob (a disc) at the bottom, hanging perfectly straight down. The rod is about 5 times longer than the bob's diameter. Draw the rod bold enough to stay visible when small.
- At the very top: a small round pivot ring. The pivot point must sit exactly at the TOP CENTER of the canvas, because the game rotates the sprite around that point.
- Tall narrow portrait canvas. The pendulum is perfectly vertical, horizontally centered and symmetric left to right.
- Bob: brass #FCAE04 with a thick ink #140C1C outline, one simple engraved ring, and a crescent of coarse halftone-dot shading on one side. Rod: brass with ink outline.
- No motion blur, no motion lines, no clock body, nothing else in the image.
- Flat front orthographic view, fully transparent background (PNG with alpha), no cast shadow, no gradients, no glossy highlights, no text, no watermark. Smooth risograph-like print illustration, not pixel art, not 3D.
```

---

## B. Ayaklı (dede) saat

### B1: Gövde

```
Create a 2D game sprite of a tall, slim grandfather clock (longcase clock) standing on the floor: plain dark oak, a flat hood on top with a small stepped cornice, a square hood window holding a round dial, a long narrow trunk with a tall arched door that has a glass window, and a wider plinth base with short bracket feet. Simple country style, almost no decoration.

This is ONLY the clock BODY, made as one layer of a game asset:
- The circular dial area must be completely EMPTY and transparent: draw only the round brass bezel ring, nothing inside it. No numbers, no hands, no face, no spandrel ornaments, no center pin. A different game object will be placed inside this circle later.
- The dial circle must be a perfect circle, horizontally centered on the clock.
- Do NOT draw the pendulum. Paint the trunk door's glass window as a flat dark color (#1E120A) with nothing inside it. Make this window tall and wide enough for a long pendulum to swing about ±15° inside it.

Technical and style requirements:
- Perfectly flat front orthographic view for a side-view platformer. No perspective, no 3/4 angle.
- Fully transparent background (PNG with alpha). No wall, no floor, no room, no cast shadow, no reflections, no text, no watermark, no signature.
- Smooth illustrated print style: bold dark ink outlines with thick, consistent weight, flat color fills, shading done only with coarse halftone dots like a risograph print. Not pixel art, not photorealistic, not a 3D render, no gradients, no glossy highlights.
- Big readable silhouette, chunky simplified shapes. No wood grain, no thin lines, no tiny details: the sprite is shown small on screen (about 120 pixels tall) through a CRT filter.
- Limited palette: ink #140C1C for outlines, dark warm wood browns (#2A170A, #4A2A16, #6B3E22), brass/gold #FCAE04 for the bezel, keyhole and fittings, with tiny accents of red #FC1E00 and teal #289AA4. Keep orange out of large areas.
- The clock must read clearly against a light cream background (#FFF1D3): dark body, strong outline.
- Very tall portrait canvas, the clock centered with even empty margin on all sides, nothing cropped.
```

### B2: Rakamlar

```
In exactly the same illustration style as the grandfather clock you just made, create ONLY the numerals of its dial as a separate 2D game sprite.

- The 12 hour numerals as Roman numerals I to XII (use IIII for four), arranged in a perfect circle, evenly spaced every 30 degrees, XII at the top. Each numeral stays upright; do not rotate them along the circle.
- A ring of minute tick marks just outside the numerals: one every 6 degrees, a thicker mark at each hour.
- Everything else fully transparent: no dial face, no background disc, no bezel, no corner ornaments, no hands, no center pin. The center of the circle must stay EMPTY (about 55% of the circle's diameter), because a game object goes there.
- Square canvas, the numeral circle centered exactly in the canvas, with a small even margin.
- Ink color #140C1C only. Thick, bold, chunky serif strokes, large enough to read when the whole image is shown 90 pixels wide through a CRT filter. No thin hairlines.
- Flat front view, fully transparent background (PNG with alpha), no shadow, no texture, no extra text, no watermark. Not pixel art, not 3D.
```

### B3: Sarkaç

```
In exactly the same illustration style as the grandfather clock you just made, create ONLY its pendulum as a separate 2D game sprite.

- A long brass rod with a large round brass bob (a disc) at the bottom, hanging perfectly straight down. The rod is about 9 times longer than the bob's diameter. Draw the rod bold enough to stay visible when small.
- At the very top: a small round pivot ring. The pivot point must sit exactly at the TOP CENTER of the canvas, because the game rotates the sprite around that point.
- Very tall narrow portrait canvas. The pendulum is perfectly vertical, horizontally centered and symmetric left to right.
- Bob: brass #FCAE04 with a thick ink #140C1C outline, one simple engraved ring, and a crescent of coarse halftone-dot shading on one side. Rod: brass with ink outline.
- No motion blur, no motion lines, no clock body, nothing else in the image.
- Flat front orthographic view, fully transparent background (PNG with alpha), no cast shadow, no gradients, no glossy highlights, no text, no watermark. Smooth risograph-like print illustration, not pixel art, not 3D.
```

---

## C. Raf / şömine saati

### C1: Gövde

```
Create a 2D game sprite of a short, chunky bracket clock (mantel clock): a squat square dark wooden case with a gently arched top, a brass carrying handle on top, a round dial filling most of the front, small brass side grilles, and four little brass bun feet.

This is ONLY the clock BODY, made as one layer of a game asset:
- The circular dial area must be completely EMPTY and transparent: draw only the round brass bezel ring, nothing inside it. No numbers, no hands, no face, no center pin. A different game object will be placed inside this circle later.
- The dial circle must be a perfect circle, horizontally centered on the clock.
- This clock has no pendulum and no pendulum window.

Technical and style requirements:
- Perfectly flat front orthographic view for a side-view platformer. No perspective, no 3/4 angle.
- Fully transparent background (PNG with alpha). No wall, no shelf, no floor, no room, no cast shadow, no reflections, no text, no watermark, no signature.
- Smooth illustrated print style: bold dark ink outlines with thick, consistent weight, flat color fills, shading done only with coarse halftone dots like a risograph print. Not pixel art, not photorealistic, not a 3D render, no gradients, no glossy highlights.
- Big readable silhouette, chunky simplified shapes. Simplify the grilles into a few bold shapes. No wood grain, no thin lines, no tiny details: the sprite is shown small on screen (about 60 pixels tall) through a CRT filter.
- Limited palette: ink #140C1C for outlines, dark warm wood browns (#2A170A, #4A2A16, #6B3E22), brass/gold #FCAE04 for the bezel, handle, grilles and feet, with tiny accents of red #FC1E00 and teal #289AA4. Keep orange out of large areas.
- The clock must read clearly against a light cream background (#FFF1D3): dark body, strong outline.
- Square canvas, the clock centered with even empty margin on all sides, nothing cropped.
```

### C2: Rakamlar

```
In exactly the same illustration style as the bracket clock you just made, create ONLY the numerals of its dial as a separate 2D game sprite.

- The 12 hour numerals as Roman numerals I to XII (use IIII for four), arranged in a perfect circle, evenly spaced every 30 degrees, XII at the top. Each numeral stays upright; do not rotate them along the circle.
- A ring of minute tick marks just outside the numerals: one every 6 degrees, a thicker mark at each hour.
- Everything else fully transparent: no dial face, no background disc, no bezel, no hands, no center pin. The center of the circle must stay EMPTY (about 55% of the circle's diameter), because a game object goes there.
- Square canvas, the numeral circle centered exactly in the canvas, with a small even margin.
- Ink color #140C1C only. Thick, bold, chunky serif strokes, large enough to read when the whole image is shown 90 pixels wide through a CRT filter. No thin hairlines.
- Flat front view, fully transparent background (PNG with alpha), no shadow, no texture, no extra text, no watermark. Not pixel art, not 3D.
```

---

## D. Çift zilli çalar saat

### D1: Gövde

```
Create a 2D game sprite of a vintage twin-bell alarm clock: a round metal body, two big brass bells on top, a small hammer between the bells, a round carrying loop on top, and two short splayed legs at the bottom. Retro, slightly cartoonish and chunky.

This is ONLY the clock BODY, made as one layer of a game asset:
- The circular dial area must be completely EMPTY and transparent: draw only the thick round bezel ring of the body, nothing inside it. No numbers, no hands, no face, no center pin. A different game object will be placed inside this circle later.
- The dial circle must be a perfect circle, horizontally centered on the clock.
- No pendulum. The bells and hammer are drawn at rest, not ringing: no motion lines, no vibration marks.

Technical and style requirements:
- Perfectly flat front orthographic view for a side-view platformer. No perspective, no 3/4 angle.
- Fully transparent background (PNG with alpha). No table, no floor, no room, no cast shadow, no reflections, no text, no watermark, no signature.
- Smooth illustrated print style: bold dark ink outlines with thick, consistent weight, flat color fills, shading done only with coarse halftone dots like a risograph print. Not pixel art, not photorealistic, not a 3D render, no gradients, no glossy highlights.
- Big readable silhouette, chunky simplified shapes. No thin lines, no tiny details: the sprite is shown small on screen (about 60 pixels tall) through a CRT filter.
- Limited palette: ink #140C1C for outlines, body in red #FC1E00 with dark red shading (#8A1200), bells, legs and hammer in brass/gold #FCAE04, small accents of teal #289AA4 and paper #F1E6C7. Keep orange out of large areas.
- The clock must read clearly against a light cream background (#FFF1D3): strong outline, saturated body.
- Square canvas, the clock centered with even empty margin on all sides, nothing cropped.
```

### D2: Rakamlar

```
In exactly the same illustration style as the twin-bell alarm clock you just made, create ONLY the numerals of its dial as a separate 2D game sprite.

- The 12 hour numerals as Arabic numerals 1 to 12, arranged in a perfect circle, evenly spaced every 30 degrees, 12 at the top. Each numeral stays upright; do not rotate them along the circle. Use a chunky, rounded retro typeface.
- A ring of short tick marks just outside the numerals: one every 6 degrees, a thicker mark at each hour.
- Everything else fully transparent: no dial face, no background disc, no bezel, no hands, no center pin. The center of the circle must stay EMPTY (about 55% of the circle's diameter), because a game object goes there.
- Square canvas, the numeral circle centered exactly in the canvas, with a small even margin.
- Ink color #140C1C only. Thick, bold strokes, large enough to read when the whole image is shown 90 pixels wide through a CRT filter. No thin hairlines.
- Flat front view, fully transparent background (PNG with alpha), no shadow, no texture, no extra text, no watermark. Not pixel art, not 3D.
```

---

## E. Guguklu saat

### E1: Gövde

```
Create a 2D game sprite of a cuckoo clock shaped like a small chalet house: a steep pointed roof with big simple leaf shapes along the edges, a small closed bird door near the top under the roof, a round dial in the middle of the house front, a small carved bird on the roof peak, and a short open space below the house where a pendulum will hang.

This is ONLY the clock BODY, made as one layer of a game asset:
- The circular dial area must be completely EMPTY and transparent: draw only the round brass bezel ring, nothing inside it. No numbers, no hands, no face, no center pin. A different game object will be placed inside this circle later.
- The dial circle must be a perfect circle, horizontally centered on the clock.
- Do NOT draw the pendulum, pine-cone weights or chains. Leave the space below the house empty and transparent.

Technical and style requirements:
- Perfectly flat front orthographic view for a side-view platformer. No perspective, no 3/4 angle.
- Fully transparent background (PNG with alpha). No wall, no floor, no room, no cast shadow, no reflections, no text, no watermark, no signature.
- Smooth illustrated print style: bold dark ink outlines with thick, consistent weight, flat color fills, shading done only with coarse halftone dots like a risograph print. Not pixel art, not photorealistic, not a 3D render, no gradients, no glossy highlights.
- Big readable silhouette, chunky simplified shapes. Simplify the carving into a few big leaves. No wood grain, no thin lines, no tiny details: the sprite is shown small on screen (about 80 pixels tall) through a CRT filter.
- Limited palette: ink #140C1C for outlines, dark warm wood browns (#2A170A, #4A2A16, #6B3E22), brass/gold #FCAE04 for the bezel, small accents of red #FC1E00, teal #289AA4 and paper #F1E6C7 on the door and bird. Keep orange out of large areas.
- The clock must read clearly against a light cream background (#FFF1D3): dark body, strong outline.
- Portrait canvas, the clock centered with even empty margin on all sides, nothing cropped.
```

### E2: Rakamlar

```
In exactly the same illustration style as the cuckoo clock you just made, create ONLY the numerals of its dial as a separate 2D game sprite.

- The 12 hour numerals as Arabic numerals 1 to 12, arranged in a perfect circle, evenly spaced every 30 degrees, 12 at the top. Each numeral stays upright; do not rotate them along the circle. Use a chunky, old-fashioned serif typeface.
- A ring of short tick marks just outside the numerals: one every 6 degrees, a thicker mark at each hour.
- Everything else fully transparent: no dial face, no background disc, no bezel, no hands, no center pin. The center of the circle must stay EMPTY (about 55% of the circle's diameter), because a game object goes there.
- Square canvas, the numeral circle centered exactly in the canvas, with a small even margin.
- Ink color #140C1C only. Thick, bold strokes, large enough to read when the whole image is shown 90 pixels wide through a CRT filter. No thin hairlines.
- Flat front view, fully transparent background (PNG with alpha), no shadow, no texture, no extra text, no watermark. Not pixel art, not 3D.
```

### E3: Sarkaç

```
In exactly the same illustration style as the cuckoo clock you just made, create ONLY its pendulum as a separate 2D game sprite.

- A short wooden rod with a leaf-shaped carved wooden bob at the bottom, hanging perfectly straight down. The rod is about 3 times longer than the bob's height. Draw the rod bold enough to stay visible when small.
- At the very top: a small round brass pivot ring. The pivot point must sit exactly at the TOP CENTER of the canvas, because the game rotates the sprite around that point.
- Tall narrow portrait canvas. The pendulum is perfectly vertical, horizontally centered and symmetric left to right.
- Rod and bob in dark wood browns (#4A2A16, #6B3E22) with a thick ink #140C1C outline, a small brass #FCAE04 detail in the middle of the bob, and coarse halftone-dot shading on one side.
- No motion blur, no motion lines, no clock body, no weights, no chains, nothing else in the image.
- Flat front orthographic view, fully transparent background (PNG with alpha), no cast shadow, no gradients, no glossy highlights, no text, no watermark. Smooth risograph-like print illustration, not pixel art, not 3D.
```

---

## F. Okul / istasyon saati

### F1: Gövde

```
Create a 2D game sprite of a simple round school / railway station wall clock: just a very thick round case ring with a small mounting tab on top. Plain, bold and graphic, almost like a Bauhaus poster shape.

This is ONLY the clock BODY, made as one layer of a game asset:
- The circular dial area must be completely EMPTY and transparent: draw only the thick round case ring, nothing inside it. No numbers, no hands, no face, no center pin, no glass. A different game object will be placed inside this circle later.
- The ring must be a perfect circle, centered on the canvas.
- No pendulum.

Technical and style requirements:
- Perfectly flat front orthographic view for a side-view platformer. No perspective, no 3/4 angle.
- Fully transparent background (PNG with alpha). No wall, no room, no cast shadow, no reflections, no text, no watermark, no signature.
- Smooth illustrated print style: bold dark ink outlines with thick, consistent weight, flat color fills, shading done only with coarse halftone dots like a risograph print. Not pixel art, not photorealistic, not a 3D render, no gradients, no glossy highlights.
- Big readable silhouette, chunky simplified shapes. No thin lines, no tiny details: the sprite is shown small on screen (about 60 pixels wide) through a CRT filter.
- Limited palette: ink #140C1C for outlines, the case ring in teal #289AA4 with a darker teal shading (#1A5F66), the mounting tab in brass/gold #FCAE04, a tiny accent of red #FC1E00. Keep orange out of large areas.
- The clock must read clearly against a light cream background (#FFF1D3): strong outline, solid ring.
- Square canvas, the clock centered with even empty margin on all sides, nothing cropped.
```

### F2: Rakamlar

```
In exactly the same illustration style as the round station clock you just made, create ONLY the numerals of its dial as a separate 2D game sprite.

- The 12 hour numerals as Arabic numerals 1 to 12, arranged in a perfect circle, evenly spaced every 30 degrees, 12 at the top. Each numeral stays upright; do not rotate them along the circle. Use a bold, geometric sans-serif typeface (Bauhaus / station clock feel).
- A ring of bar-shaped tick marks just outside the numerals: one every 6 degrees, a thick long bar at each hour.
- Everything else fully transparent: no dial face, no background disc, no case ring, no hands, no center pin. The center of the circle must stay EMPTY (about 55% of the circle's diameter), because a game object goes there.
- Square canvas, the numeral circle centered exactly in the canvas, with a small even margin.
- Ink color #140C1C only. Thick, bold strokes, large enough to read when the whole image is shown 90 pixels wide through a CRT filter. No thin hairlines.
- Flat front view, fully transparent background (PNG with alpha), no shadow, no texture, no extra text, no watermark. Not pixel art, not 3D.
```

---

## G. Kule tipi dev duvar saati

### G1: Gövde

```
Create a 2D game sprite of a huge, imposing tower-clock style wall clock: a tall gothic pointed-arch case like a church window, a big round dial in the upper part, heavy stepped buttresses on both sides, a pointed spire on top, and a very tall, narrow arched pendulum window in the lower part. Monumental and a little ominous.

This is ONLY the clock BODY, made as one layer of a game asset:
- The circular dial area must be completely EMPTY and transparent: draw only the thick round brass bezel ring, nothing inside it. No numbers, no hands, no face, no center pin. A different game object will be placed inside this circle later.
- The dial circle must be a perfect circle, horizontally centered on the clock.
- Do NOT draw the pendulum. Paint the pendulum window's interior as a flat dark color (#1E120A) with nothing inside it. Make the window tall and wide enough for a very long pendulum to swing about ±15° inside it.

Technical and style requirements:
- Perfectly flat front orthographic view for a side-view platformer. No perspective, no 3/4 angle.
- Fully transparent background (PNG with alpha). No wall, no floor, no room, no sky, no cast shadow, no reflections, no text, no watermark, no signature.
- Smooth illustrated print style: bold dark ink outlines with thick, consistent weight, flat color fills, shading done only with coarse halftone dots like a risograph print. Not pixel art, not photorealistic, not a 3D render, no gradients, no glossy highlights.
- Big readable silhouette, chunky simplified shapes. Simplify the gothic tracery into a few bold shapes. No stone or wood texture, no thin lines, no tiny details: the sprite is shown on screen about 200 pixels tall through a CRT filter.
- Limited palette: ink #140C1C for outlines, very dark warm browns (#2A170A, #4A2A16, #6B3E22), brass/gold #FCAE04 for the bezel, spire tip and fittings, with tiny accents of red #FC1E00 and teal #289AA4. Keep orange out of large areas.
- The clock must read clearly against a light cream background (#FFF1D3): dark body, strong outline.
- Very tall portrait canvas, the clock centered with even empty margin on all sides, nothing cropped.
```

### G2: Rakamlar

```
In exactly the same illustration style as the gothic tower wall clock you just made, create ONLY the numerals of its dial as a separate 2D game sprite.

- The 12 hour numerals as Roman numerals I to XII (use IIII for four), arranged in a perfect circle, evenly spaced every 30 degrees, XII at the top. Each numeral stays upright; do not rotate them along the circle. Use a heavy, blackletter-inspired but still clearly readable serif style.
- A ring of minute tick marks just outside the numerals: one every 6 degrees, a thick diamond-shaped mark at each hour.
- Everything else fully transparent: no dial face, no background disc, no bezel, no hands, no center pin. The center of the circle must stay EMPTY (about 55% of the circle's diameter), because a game object goes there.
- Square canvas, the numeral circle centered exactly in the canvas, with a small even margin.
- Ink color #140C1C only. Thick, bold strokes, large enough to read when the whole image is shown 120 pixels wide through a CRT filter. No thin hairlines.
- Flat front view, fully transparent background (PNG with alpha), no shadow, no texture, no extra text, no watermark. Not pixel art, not 3D.
```

### G3: Sarkaç

```
In exactly the same illustration style as the gothic tower wall clock you just made, create ONLY its pendulum as a separate 2D game sprite.

- A very long, heavy brass rod with a huge round brass bob (a disc) at the bottom, hanging perfectly straight down. The rod is about 10 times longer than the bob's diameter. Draw the rod thick and bold.
- At the very top: a round pivot ring. The pivot point must sit exactly at the TOP CENTER of the canvas, because the game rotates the sprite around that point.
- Very tall narrow portrait canvas. The pendulum is perfectly vertical, horizontally centered and symmetric left to right.
- Bob: brass #FCAE04 with a thick ink #140C1C outline, two simple engraved concentric rings, and a crescent of coarse halftone-dot shading on one side. Rod: brass with ink outline.
- No motion blur, no motion lines, no clock body, nothing else in the image.
- Flat front orthographic view, fully transparent background (PNG with alpha), no cast shadow, no gradients, no glossy highlights, no text, no watermark. Smooth risograph-like print illustration, not pixel art, not 3D.
```
