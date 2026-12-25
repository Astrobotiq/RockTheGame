# What Celeste's makers say about designing its levels

Research date: 2026-12-23. Everything is paraphrased unless in quotation marks.

## Source key and how each was read

Tags: **[primary, read]**, **[secondary, read]**, **[search snippet only]**, **[memory]**.

| ID | Source | How it was read |
|---|---|---|
| GDC | Thorson, "Level Design Workshop: Designing Celeste", GDC 2017 - https://www.youtube.com/watch?v=4RlpMhBKNr0 | [primary, read] Complete YouTube transcript (auto-caption quality), start to end including Q&A. Slides/video not watched, so on-screen examples are known only from the speech. |
| GMTK-I | Thorson + Berry, GMTK Dev Interviews, 2019 - https://www.youtube.com/watch?v=JVUIz-dGyK4 | [primary, read] Complete transcript |
| NPP | Thorson + Berry, Nintendo Power Podcast ep. 3, Feb 2018 (interview starts about 32:30) - https://www.youtube.com/watch?v=NKDrdaCT0XU | [primary, read] Complete interview transcript |
| CH9 | Thorson, Chapter 9 design post, EXOK, 25 Nov 2019 - https://exok.com/posts/2019-11-25-chapter-9-design/ | [primary, read*] |
| FORG | Thorson, "Celeste & Forgiveness" - https://maddymakesgames.com/articles/celeste_and_forgiveness/index.html | [primary, read*] |
| PHYS | Thorson, "Celeste & TowerFall Physics" - https://maddymakesgames.com/articles/celeste_and_towerfall_physics/index.html | [primary, read*] |
| SED | Berry, Software Engineering Daily transcript, 2024 - https://softwareengineeringdaily.com/wp-content/uploads/2024/06/SED1691-EXOK-Games.txt | [primary, read*] |
| VICE18 | Klepek, Thorson on Assist Mode - https://www.vice.com/en/article/celeste-difficulty-assist-mode | [secondary, read*] with direct quotes |
| VICE-A | Assist Mode wording change - https://www.vice.com/en/article/celeste-assist-mode-change-and-accessibility | [secondary, read*] with direct quotes |
| VICE21 | Speedrunning - https://www.vice.com/en/article/how-celeste-found-success-in-embracing-speedrunners-who-broke-the-game/ | [secondary, read*] with direct quotes |
| PSB | Thorson, PlayStation Blog, Dec 2016 - https://blog.playstation.com/2016/12/03/celeste-from-towerfall-creator-matt-thorson-hits-ps4-next-year/ | [primary, read*] |
| VDX | Vida Extra write-up of the GDC talk, 2026 - https://vidaextra.com/aventura-plataformas/creadores-celeste-pusieron-pinchos-mortales-a-mala-leche-niveles-para-enganarte-forma-brillante-posible | [secondary, read*] |
| WIKI | Wikipedia - https://en.wikipedia.org/wiki/Celeste_(video_game) | [secondary, read*] |
| GMTK-V | GMTK "Why Does Celeste Feel So Good to Play?" - https://huggingface.co/datasets/taesiri/GMTK-Transcripts/viewer/default/train?p=335 | [secondary, read*] only a partial transcript page |

`*` = read through a fetch tool that returns a model's extraction of the page, not the raw text. Wording and omissions are less certain than for GDC, GMTK-I and NPP, which I read verbatim.

"Level" in Thorson's vocabulary = one room/screen. "Area" = chapter.

## 1. The core model: stories inside stories
All [primary, read], GDC.

- The game is treated as a "fractal story": game > area > level. Each area has its own arc, pacing, and aesthetic and mechanical theme. (1:50-2:33)
- A level's story is tiny and physical: jump a spike pit, dash up to an overhang, climb to safety. (2:42)
- That story is the anchor for decisions. The team repeatedly zooms between the three scales to re-check work. (2:57-3:13)
- If a level's story is bad or does not suit its area, the level is scrapped or adapted. Layout details may change; the story stays the cornerstone. (9:50-10:03)

## 2. Starting and iterating a room
Worked example, GDC 6:41-10:03 [primary, read]:

1. Story: climb the side of a block that shakes and falls once grabbed, then jump off at the right time.
2. Draft 1 had all the pieces but no tension. Playtests showed the climb was dull.
3. Draft 2 added spikes at the top left, so jumping early kills. It also made the falling block taller, so more dash angles reach it.
   - Principle: be lenient on parts that are NOT the story, so attention lands on the part that is.
4. Playtest: people tried to skip straight to the second block. It could be reached but led to certain death.
   - Being impossible was not enough. It must be "obviously impossible", or players tunnel-vision and get frustrated.
   - Fix: raise the spikes so nobody gets near. Players then gave up after one or two tries.
5. Other experiments (spikes on the second block) were removed as annoying and restrictive.

VDX [secondary, read] independently summarises the same example.

- Berry: in tests, planned sequences sometimes failed and players found something more interesting, which the team considered keeping. Unintended friction was removed like a bug; deliberate, fun challenge stayed. SED 0:18:15 [primary, read*]
- The character and the levels were tuned back and forth. A character change could mean changing twenty levels. GMTK-I 12:30-13:12 [primary, read]

## 3. Multiple approaches versus challenge
- Thorson first designed rooms around one exact solution; playtesters never did it. Finding and enabling other solutions became a large part of testing. GDC 5:19-5:51 [primary, read]
- Opposite danger: sanding corners after every test until levels become shapeless and easy. The level's story decides where to stop. GDC 5:59-6:41 [primary, read]
- Jump, dash and climb all give height but spend different resources, so routes differ naturally. GDC 5:05-5:19 [primary, read]
- Dash is meant as the chaotic option and climb as the methodical one. GMTK-I 1:30-2:00 [primary, read]
- Expert skips are added on purpose, using techniques never taught or required. They must never look like the intended route to a first-time player. GDC 10:28-11:53 [primary, read]
- Thorson: speedrunning was always considered part of the design. VICE21 [secondary, read]

## 4. Safety: the main pacing tool
All GDC 12:18-14:33 [primary, read].

- Thorson calls safety probably the biggest way they control level pacing.
- Safe ground: refills dash and grip. Wall cling: safe until grip runs out. Crumbling/falling block: refills, but briefly.
- Hard moves + safe holds + long = slow, tense.
- Easy moves + no safety + short = one fluid motion. Example: surfaces that grow spikes after being touched.
- Optional safety can be placed off the main line.
- Another example lets players hit switches in any order, mixing several kinds of safety.
- New objects are prototyped by asking how they interact with multiple approaches and with safety. (14:40)

## 5. Room length, checkpoints and stakes
- Most levels are short, many a single screen. There are essentially no checkpoints: death returns you to the level start. GDC 14:48-15:15 [primary, read]
- Whenever the player reaches complete safety, ask why the level does not end there. The only stated reason to continue is to raise the stakes. GDC 15:15-15:39 [primary, read]
- Longer = more progress lost = more stress, which makes everything harder. GDC 15:31-15:48 [primary, read]
- Levels generally get longer through the game. Very long ones are rare and placed at intense story moments. GDC 15:48-16:05 [primary, read]
- Long levels must survive repetition, especially at the start: GDC Q&A 30:07-31:09 [primary, read]
  - do not make players wait on a cycle at the start;
  - give more collectibles, so a grind still yields permanent progress;
  - offer an obvious early route plus a faster one to discover later.
- Farewell's last screen is the game's longest stretch without a checkpoint. It starts at its hardest and ends at its easiest, so the finish works as an emotional release. CH9 [primary, read*]

## 6. Chapter structure and pacing
- Areas are connected, Metroid-like maps; they may branch, hide secrets and allow backtracking. GDC 16:13-16:37 [primary, read]
- The player's emotion should match the protagonist's. In the resort, difficulty climbs so the player gets fed up with the NPC just before the heroine snaps. GDC 16:44-17:46 [primary, read]
- Start: a vague structure, what must happen in the wider story, and prototypes of new elements. Thorson tried both paper maps first and three days of free editor doodling; neither matched the final result. GDC 17:46-19:11 [primary, read]
- Arranging an area is likened to arranging a song. Non-linear maps need bottlenecks for cutscenes and teaching. GDC 20:28-21:02 [primary, read]
- Worked example, the dream area, GDC 21:02-23:33 [primary, read]:
  1. The chase alone "felt very flat"; most of the finished area is framing for it.
  2. Slow, free, easy exploration that tests perception, not execution.
  3. A story beat transforms blocks; exhilarating movement and optional side challenges open.
  4. Chase: the game's first continuous time pressure, peaking in a long brutal level.
  5. Cool-down. Thorson eventually deleted ALL spikes here and it became much better.
  6. A quiet epilogue through altered versions of the same rooms.
- Music sometimes arrived while levels were still white boxes, and it steered the level design. NPP 46:51-47:12 [primary, read]
- Earlier chapters were reworked once the story had solidified. NPP 39:46-40:18 [primary, read]
- Farewell: a heart gate splits the difficulty spike, and new mechanics (jellyfish, puffer fish) support easier early stages. CH9 [primary, read*]

## 7. Teaching
All GDC 23:33-26:49 [primary, read].

- Teach silently through layout. The only teaching text is the controls at the start. (As of 2017.)
- Prime: at first sight of a moving block, the obvious action flings the player into spikes. Death teaches well because it costs little and is jarring.
- Expose: several rooms where the momentum is present but not an obstacle.
- Demand: a room that requires consciously using it in a new way.
- Most testers got stuck there. The fix was an optional left branch of two short rooms. The second locks the player in so that only the needed move works, then returns them to the original problem.
- Players who solve it unaided never notice the help.
- Being stuck is acceptable in a hard game, but not for nearly everyone in the first area. The game should be easier than it looks.
- The ending calls back to learned skills so players see how far they have come.

### On "introduce / develop / twist / conclude" and "one idea per room"
I found NO maker statement using either formula. The nearest are prime > expose > demand > optional remedial branch, and "one story per level". Attributing the four-step structure to Thorson would be unsupported.

## 8. Raising difficulty: levers they actually name
- Remove or shorten safety (GDC 13:20-14:16); lengthen the room (15:31); add continuous time pressure (22:29); require taught mechanics in new ways (25:00). [primary, read]
- Precision rises in later levels, but the focus is intention over frame-perfect execution. GMTK-I 4:32-5:04 [primary, read]
- Wikipedia adds that harder challenges were given clearer solutions. WIKI [secondary, read*]; I did not trace its underlying source.

## 9. Strawberries, optional paths, B-sides, C-sides
- Strawberries let players raise the difficulty for themselves. NPP 41:40-41:54 [primary, read]
- They should be taken only if they look fun; an early in-game message says so. NPP 45:28-46:01 [primary, read]
- At GDC, Thorson said a collected berry is kept without finishing the level. GDC 30:31-30:53 [primary, read]
- The "hard mode" grew from surplus levels: cool mechanical ideas that did not fit the main story, usually made harder. GDC 20:06-20:28 [primary, read]. Thorson does not say "B-side" there; identifying the two is my inference.
- Strawberries, B-sides and Assist Mode are all ways to find a suitable challenge. VICE18 [secondary, read]
- C-sides: only passing mentions. Farewell was first imagined as a B-side to follow the C-sides, and its final screen is compared with 7-C. CH9 [primary, read*]. No C-side design method found.

## 10. Playtesting
- Thorson called it central. At the time, all testing was in person; analytics alone were felt to miss too much. Favourite setup: friends on a couch talking while they play. GDC 27:48-28:56 [primary, read]
- Watching someone else changes how the designer sees the level. GDC 27:58-28:14 [primary, read]
- Levels could be live-updated mid-session. Caveat: a tester who saw the old version is biased, so use a fresh tester. GMTK-I 9:17-9:51 [primary, read]
- Thorson needed to watch less skilled players to understand them. NPP 42:58-43:14 [primary, read]

## 11. What was cut or moved, and why
- 20 levels from the latest area, because they did not fit the mood. GDC 19:43-19:50 [primary, read]
- All spikes in the dream area's cool-down. GDC 22:52-23:06 [primary, read]
- Planned counts per mechanic changed when it produced fewer or more good levels than expected. GDC 19:11-19:35 [primary, read]
- Farewell began as 30-50 very hard remix screens without explicit story; cassette rooms moved from the end to the middle. CH9 [primary, read*]
- Throwing work away is seen as progress in understanding the game. GMTK-I 13:21-14:03 [primary, read]
- Levels or mechanics that were hard in the "wrong" way were cut or modified (Berry, Nintendo Life). [search snippet only]; page returned 403.

## 12. Camera and framing
- Berry: leaving PICO-8's fixed 128x128 screen for larger spaces and a scrolling camera made many things easier to build. SED 0:04:58 [primary, read*]
- GMTK: the camera is zoomed out and sometimes fixed on the whole room, which helps precise play. GMTK-V [secondary, read*]
- Clear hitboxes were one reason blocky pixel art suited the game. NPP 37:02-37:18 [primary, read]
- No maker statement found on camera rules, look-ahead or room-entry framing.

## 13. Forgiveness that affects layout
FORG [primary, read*] unless noted. Resolution 320x180; 2 px is described as a quarter tile, so a tile is 8 px.

- Coyote time, jump buffering, half gravity at the jump peak while jump is held.
- Corner correction: jumping into a corner nudges you around it; a sideways dash clipping a corner pops you onto the ledge; dashing through a semi-solid pops you on top.
- Lift momentum lasts a few frames after a platform stops.
- Wall jump works from 2 px away; the more demanding super wall jump from about 5 px (Thorson hedges the number).
- Stamina is refunded if a vertical climb jump is quickly turned into a wall jump away.
- The article gives no frame counts for coyote time, buffering or lift storage.
- Stamina allows exactly four climb jumps, a number chosen because it worked with the levels; it became more forgiving over time. GMTK-I 3:26-4:07 [primary, read]
- The same grace frames become precision tools for experts. GMTK-I 6:12-6:52 [primary, read]
- Room transitions refill the dash. This is untaught. GDC 11:05-11:14 [primary, read]
- Geometry is axis-aligned rectangles on whole pixels (PHYS); no slopes (GMTK-I 10:31-11:03). A pushed actor trapped between solids is squished; a carried one is not at risk (PHYS). [primary, read*/read]

## 14. Assist Mode
- Added late. Strawberries only let players go harder; there was a blind spot below the minimum difficulty. NPP 41:31-42:54 [primary, read]
- Originally "Cheat Mode", dropped as judgmental. VICE18 [secondary, read]
- After criticism, the text changed from reducing difficulty to fitting specific needs, and the advice to try without it first was removed. VICE-A [secondary, read]

## 15. Contradictions and weak spots
1. The key source is pre-release (early 2017, about 300 of an expected 400 levels). Details may differ from the shipped game.
2. Strawberries: the talk says permanent on collection. In the shipped game a berry must be banked by reaching safe ground [memory]. Verify before copying.
3. "Teach only through layout" is a 2017 claim. The released game has later explicit teaching, e.g. the bird tutorials [memory].
4. "End the level at full safety" sits beside praise for a long level with safe rests. Resolution offered by Thorson: longer only to raise stakes.
5. "Long levels must be kind at the start" versus Farewell's final screen, hardest at the start. The latter is a deliberate late-game exception.
6. "Obviously impossible" versus intentional hidden skips: the rule is about what a first-time player perceives.
7. Level counts vary by date: more than 250 (PSB, Dec 2016), about 300 made with about 400 expected (GDC, 2017). Not a real conflict.
8. Area iteration is described as brute-force stubbornness, not a repeatable method. Thorson says there was no solution to the area/level chicken-and-egg problem.
9. Little or no maker evidence on: camera rules, C-side method, numeric difficulty targets, breather ratios, death-count targets.
10. The makers describe their own practice; nothing here is a controlled comparison.

## 16. Could not open or not read
- Nintendo Life interview (403): https://www.nintendolife.com/news/2018/01/feature_conquering_the_indie_mountain_with_celeste_creator_matt_makes_games
- Destructoid interview (403): https://www.destructoid.com/?p=226737
- Medium article on the talk (403): https://medium.com/swlh/how-to-design-breathtaking-2d-platformer-levels-e8a261cdac93
- Primed Pixel blog (redirect host did not resolve): https://primedpixel.github.io/posts/lessons-ive-learnt-from-celestes-level-design/
- USgamer, two articles (503): https://www.usgamer.net/articles/how-celeste-was-designed-with-speedrunning-in-mind and https://www.usgamer.net/articles/celeste-difficulty-design-super-smart
- Eurogamer (tool cannot fetch): https://www.eurogamer.net/celeste-creator-self-reflects-on-games-fourth-anniversary
- EXOK post index (403), so other EXOK posts may exist unseen: https://exok.com/posts/
- GDC Vault page opened, but it has only the abstract; no slides: https://gdcvault.com/play/1024307/Level-Design-Workshop-Designing-Celeste
- GMTK main video: transcript panel did not load; only the partial page above was read. GMTK's Assist Mode video was not read.
- Audio only, no transcript: Spelunky Showlike ep. 62 (https://thespelunkyshowlike.libsyn.com/62-rethinking-difficulty-with-maddy-thorson) and the Big Shiny Robot interview (https://bigshinyrobot.com/video-games/interview-matt-makes-games/)
