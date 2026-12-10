# Karakterin elleri: ChatGPT promptları

Promptları **aynı ChatGPT sohbetinde, sırayla** gönder: önce H0 (stil sayfası), sonra H1–H5. H0 eli bir kez tanımlar, diğerleri ona bakarak aynı eli farklı pozda çizer.

## Oyunda el nasıl kullanılıyor (promptlar buna göre yazıldı)

- Karakter 64×64 karelik pixel art (24 PPU): pembe şeker gövde, sarı taç, turuncu pelerin, **dış çizgisi yok**. Kollar turuncu (`#FF6736`), koyu dış çizgili (`#2B1410`) kalın bir tüp; omuzda ince (≈5 px), el ucunda ≈8 px.
- El sprite'ı **26×26 px**, filtre Point. Pivot `(0.115, 0.5)`: soldan 3 px, dikey ortada. Kol çizgisi tam burada biter, yani **bilek/manşet solda, parmaklar sağa** bakar.
- Kod eli nişan yönüne döndürür (`hand.right = yön`), sola bakarken **dikey aynalar** (`flipY`). Bu yüzden her sprite dikey aynalanınca da doğru görünmeli; tek bir el çizilir, sol el aynadan çıkar.
- Bugünkü 3 sprite (`Assets/Sprites/Arm/`):
  - `Glove_Open`: boşta, havada, yerde sürünürken, duvarda uzanırken.
  - `Glove_Closed`: node'u tutarken (yumruk).
  - `Glove_WallGrip`: duvara tırmanırken tutma anı. Duvarda el 90° döner, parmaklar yukarı bakar; **sprite içinde duvar alt kenardır**.
- H4 (avuç içi) ve H5 (duvara yaslanmış düz el) yeni. Kullanmak küçük bir kod değişikliği ister (`ArmVisualSettingsSO`'ya alan + `ArmVisual`'da seçim).

## Ürettikten sonra

ChatGPT gerçek 26×26 piksel ızgarası tutturamaz. Büyük üretir, sen küçültürsün:
1. Görseli 26×26'ya **Nearest Neighbor** ile küçült (Aseprite: Sprite > Sprite Size; Photoshop: Image Size > Nearest Neighbor). Bozuk pikselleri elle düzelt.
2. Kontrol et: arka plan gerçekten şeffaf mı (dama deseni resme çizilmiş olmasın)? Manşet sol kenarda, dikey ortada mı? Renk sayısı 3 mü (çizgi, beyaz, gölge)? Yarı saydam ya da yumuşatılmış kenar piksel kaldı mı?
3. Dikey aynala ve bak: hâlâ düzgün bir el mi?
4. Aynı adla `Assets/Sprites/Arm/` üstüne yaz; import ayarları (24 PPU, Point, pivot) `.meta`'da kalır.

---

## H0: Stil sayfası

```
I need hand sprites for the main character of my 2D pixel-art platformer. First, design the hand itself on a reference sheet so we can reuse it in the next images.

The character: a small round wrapped-candy creature (pink ball body, yellow crown, orange cape) with long stretchy orange rubber-hose arms. Each arm ends in a cartoon glove hand. The arms grapple onto ring-shaped nodes and swing, and the character climbs walls with them, so the hands must be expressive: reaching, gripping, clinging.

The hand:
- A chunky cartoon glove: thumb plus three thick fingers, rounded fingertips, a short rolled cuff at the wrist. Friendly, bouncy, rubber-hose cartoon feel, not a realistic human hand.
- The cuff opening is where the arm attaches: the arm is an orange tube (#FF6736) with a dark outline, and at the cuff it is about one third of the hand's height thick. Draw a short stub of that orange arm entering the cuff on every hand so the connection is visible.

Reference sheet content, in a neat row, all the same size and same hand (a RIGHT hand):
1. open hand, back of the hand facing the viewer, fingers pointing right
2. open hand, palm facing the viewer, fingers pointing right
3. side view of the open hand (thumb toward the viewer), fingers pointing right
4. closed fist gripping, knuckles pointing right
5. side view, fingers curled downward as if hooking onto a ledge below them

Style:
- True pixel art in the style of a 16-bit game sprite: each hand is drawn on a 26 by 26 pixel grid, every pixel rendered as a big crisp square block. Hard pixel edges, no anti-aliasing, no blur, no gradients, no dithering noise, no soft shading.
- Exactly three colors per hand: outline #2B1410 (one pixel thick, everywhere), glove fill white #FFFFFF, one shadow tone #CFC8E0 on the lower side of each shape. The arm stub uses #FF6736 with the same outline.
- Bold, simple silhouette that still reads when shown at 26 pixels through a CRT filter. Fingers must be clearly separated by outline pixels. Minimal interior lines: only what is needed to show fingers, knuckles and the cuff.
- Flat side view for a side-scrolling platformer, no perspective.
- Fully transparent background (PNG with alpha), no checkerboard drawn into the image, no shadow, no text, no labels, no watermark.
```

## H1: Açık el (`Glove_Open`)

```
Using exactly the same glove, pixel grid and three colors as the reference sheet, create ONE sprite: the relaxed open hand, back of the hand facing the viewer.

- Pose: loose and slightly spread, as if reaching out and searching for something to grab. Fingers point to the RIGHT, gently fanned. Thumb on the TOP side, angled up and forward.
- Wrist and cuff at the LEFT edge: the cuff opening starts 3 pixels from the left edge and is vertically centered. Do NOT draw the arm: the game draws it; leave the cuff opening open toward the left edge.
- The hand fills most of the canvas with a 1 pixel margin at top, bottom and right. Nothing cropped.
- It must still look like a correct hand when mirrored vertically (the game flips it for the other side).
- Square canvas, 26 by 26 pixel art grid rendered large with crisp square pixels, fully transparent background, no shadow, no text.
```

## H2: Yumruk, node'u tutarken (`Glove_Closed`)

```
Same glove, same grid, same three colors. Create ONE sprite: the hand closed in a tight fist, firmly gripping a bar that runs straight into the screen.

- The fist points to the RIGHT: knuckles form the right edge, the curled fingers are visible as three stacked rounded rows, the thumb wraps over the fingers on the top side.
- It should feel strong and locked on: squeezed, slightly squashed, a clear "grab" moment. Do NOT draw the bar or ring itself.
- Cuff at the LEFT edge, opening 3 pixels from the left edge and vertically centered. Do NOT draw the arm, leave the cuff opening open toward the left edge.
- Must look correct when mirrored vertically.
- Square canvas, 26 by 26 pixel art grid rendered large with crisp square pixels, fully transparent background, no shadow, no text.
```

## H3: Duvara tutunma (`Glove_WallGrip`)

```
Same glove, same grid, same three colors. Create ONE sprite: the hand clinging to a wall while climbing.

IMPORTANT orientation: in this sprite the wall surface is the BOTTOM edge of the canvas. (The game rotates the sprite 90 degrees so the wall ends up beside the character.)
- Side view of the hand, fingers pointing RIGHT along the wall, palm facing DOWN toward the bottom edge.
- The fingertips curl down and dig into the bottom edge like hooking onto a crack or ledge; the knuckles bulge up. The thumb is mostly hidden behind the hand, only a small part visible.
- It should read as effort: gripping hard, pulling the body up.
- Cuff at the LEFT edge, opening 3 pixels from the left edge and vertically centered. Do NOT draw the arm, leave the cuff opening open toward the left edge.
- Square canvas, 26 by 26 pixel art grid rendered large with crisp square pixels, fully transparent background, no wall drawn, no shadow, no text.
```

## H4: Avuç içi açık el (yeni, isteğe bağlı)

```
Same glove, same grid, same three colors. Create ONE sprite: the same relaxed open hand as the open-hand sprite, but turned so the PALM faces the viewer.

- Fingers point RIGHT, gently fanned. Thumb on the TOP side. Show the palm with a simple rounded pad shape and short finger crease lines, nothing more.
- Same outline thickness, same size and same cuff position as the open hand so the two can be swapped without the hand jumping: cuff opening 3 pixels from the left edge, vertically centered. Do NOT draw the arm.
- Square canvas, 26 by 26 pixel art grid rendered large with crisp square pixels, fully transparent background, no shadow, no text.
```

## H5: Duvara yaslanmış düz el (yeni, isteğe bağlı)

İlk sürüm tutmadı. "Duvar alt kenarda, parmaklar sağa" gibi döndürülmüş bir poz ChatGPT için fazla soyut kalıyor. Bu sürüm eli doğal duruşunda istiyor: parmaklar yukarıda, duvar sağda ve görünür. Döndürme işini sen yapıyorsun.

Göndermeden önce H3 sonucunu (ya da H0 sayfasını) sohbete **resim olarak ekle**.

Ürettikten sonra:
1. Yeşil duvarı sil.
2. Görseli **90° saat yönünde** döndür. Parmaklar sağa bakar, avuç alt kenara gelir; bu hâli H3 ile aynı.
3. Manşeti sol kenarda, dikey ortada olacak şekilde 26×26'ya yerleştir ve Nearest Neighbor ile küçült.

```
Use the attached glove as the exact reference: same glove design, same size, same one-pixel outline #2B1410, same white #FFFFFF and shadow #CFC8E0, same pixel-art grid.

Create ONE sprite: the character's RIGHT hand pressed flat against a vertical wall, in a side-scrolling platformer. It is the "resting" frame between two climbing grabs.

Composition, exactly like this:
- A vertical wall on the RIGHT side of the canvas, drawn as a flat solid bright green strip (#00FF00), no texture, no outline. I will delete it later; it is only there to show contact.
- The cuff (wrist) at the BOTTOM of the canvas, horizontally near the wall. Fingers point straight UP, running along the wall.
- We see the hand from the side, as a profile. The palm side is flat and pressed fully against the green wall: one long straight vertical edge touching the wall from the wrist up to the fingertips, with no gap.
- The side facing away from the wall (left) shows the back of the hand: a smooth rounded bulge over the knuckles. The fingers are held together, so they read as one thick mitten-like shape with only one or two short outline pixels hinting at the finger separation near the tips.
- The thumb is a small rounded bump on the LEFT side, low, near the cuff, lying against the hand. It does not stick out far.
- The fingertips at the top are slightly squashed against the wall and bend a tiny bit toward it, showing pressure. The pose is calm and flat, NOT curled and NOT gripping.
- The short rolled cuff at the bottom, its open end at the bottom edge of the canvas. Do NOT draw the arm.

Style:
- True 16-bit pixel art. Every pixel is a big crisp square block, hard edges, no anti-aliasing, no blur, no gradients, no dithering.
- Only the three glove colors plus the green wall. The shadow tone goes on the left (outer) side of the hand.
- Simple, bold silhouette that reads at 26 pixels tall.
- Fully transparent background around the hand and wall, no checkerboard drawn into the image, no shadow, no text, no watermark.
- Tall canvas, the hand centered vertically with a small margin at the top; nothing cropped.
```
