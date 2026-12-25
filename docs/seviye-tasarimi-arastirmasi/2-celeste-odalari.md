# Celeste levels: chapter and room analysis

## 0. How to read the evidence
- **[read]** = page opened. Most pages were read through a fetch tool that returns a paraphrase, not raw text; PDFs marked "full text" were read directly.
- **[read: image]** = I looked at the actual room picture or GIF. Layout is observed. What the player *does* there is my interpretation, marked **[inference]**, unless another source says it.
- **[search snippet only]** = page not opened; claim comes from a search summary. This covers ALL Fandom wiki claims (site returned 402).
- **[memory]** = own knowledge, unsourced.
- Best source found: Berry Camp (berrycamp.github.io), a fan catalogue with every room's name, checkpoint and full picture. 1 tile = 8x8 px [read, full text: https://theses.liacs.nl/pdf/2024-2025-RobinetLDLouis.pdf]. Room sizes below are image size / 8.
  - Room URL pattern: https://berrycamp.github.io/celeste/{chapter}/{side}/{room}
  - Picture pattern: https://berrycamp.github.io/img/celeste/rooms/{chapter}/{side}/{room}.png

## 1. Hard numbers

### Movement budget in tiles
| Source | Jump | Dash | Jump + dash | Other |
|---|---|---|---|---|
| Ch.1 CCST analysis, https://marckitus.github.io/generic.html [read] | 3 high, 8 wide | 6 high | 9 high, 16 wide | climb about 16 before stamina ends |
| Castle Walls doc, https://liammib.github.io/assets/files/CastleWalls.pdf [read, full text] | 4 | 7 | - | wavedash about 16 on flat ground; hitbox about 1.5 tall |

The two disagree by about 1 tile; neither is official.

### Actual required gaps in Ch.1 (annotated on the GIFs, marckitus) [read: image]
| Challenge | Gap | Share of 16-wide / 9-high budget [calculated] |
|---|---|---|
| C1 (first pit) | 5 wide, 2 high | 31% / 22% (jump only: 5 of 8) |
| C4 (spring over spike pillar) | 12 wide, 6 high | 75% / 67% |
| C7 (open gap) | 11 wide, 6 high | 69% / 67% |
| C31 (up to falling blocks) | 8 wide, 7 high | 50% / 78% |
| C35 (last hop) | 4 wide | 25% |

- In this sample, required Ch.1 gaps use at most about 75-80% of maximum reach. Only 5 of 35 were viewed.
- The author splits the Ch.1 critical path into 35 "challenges", each a short task between relatively safe spots [read].
- Six GIFs run 0.9 to 1.8 s each [read: image; playback speed may not be real time]. So the unit between safe spots is roughly 1-2 s. No source gave seconds per room.

### Room counts (https://berrycamp.github.io/celeste/... ) [read]
| Chapter | A | B | C | A-side checkpoints |
|---|---|---|---|---|
| Prologue | 6 | | | |
| 1 Forsaken City | 38 | 16 | 3 | 8 / 18 / 12 |
| 2 Old Site | 45 | 17 | 3 | 17 / 16 / 12 |
| 3 Celestial Resort | 65 | 24 | 3 | 23 / 23 / 9 / 10 |
| 4 Golden Ridge | 48 | 20 | 3 | 13 / 12 / 11 / 12 |
| 5 Mirror Temple | 85 | 25 | 3 | 20 / 26 / 12 / 15 / 12 |
| 6 Reflection | 64 | 28 | 3 | 1 / 5 / 27 / 7 / 21 / 3 |
| 7 Summit | 95 | 28* | 3 | 9 / 14 / 14 / 18 / 18 / 17 / 5 |
| 8 Core | 39 | 23 | 4 (incl. intro) | 4 / 13 / 7 / 15 |
| 9 Farewell | 109 | - | - | 4 / 14 / 15 / 13 / 18 / 15 / 7 / 18 / 5 |

*The site shows 28 on one page and 29 on another; its checkpoint lists sum to 28. Counts include optional, secret and story rooms.
B-side checkpoints usually hold 4-7 rooms (7B: 4 in each).

### Room sizes (from image dimensions) [read: image; calculated]
| Side | Rooms measured | At most one screen (40x23) | Median size | Largest |
|---|---|---|---|---|
| 1A | 38 | 18 | 40x23 | s1, 92x23 |
| 1B | 16 | 3 | 43x23.5 | 11, 40x90 |
| 2A | 45 | 15 | 40x23 | 10, 40x120 |
| 4A | 48 | 5 | 49.5x24 | d-10, 170x116 |
| 5A | 85 | 24 | 44x23 | void, 151x46 |
| 7A | 95 | 17 | 46x25 | g-01, 320x407 |
| 9 | 108 | 11 | 92x23 | j-16, 768x340 |

- Ch.1 rooms are mostly exactly one screen wide (40) and grow vertically (up to 43 tall) before they grow sideways.
- The step up in length is large only in late content (Farewell median is 2.3 screens wide).

C-side rooms, width x height in tiles:
| | Room 1 | Room 2 | Room 3 |
|---|---|---|---|
| 1C | 86x23 | 118x23 | 143x23 |
| 2C | 40x23 | 52x23 | 249x23 |
| 4C | 87x23 | 40x69 | 321x23 |
| 5C | 61x23 | 40x23 | 203x23 |
| 7C | 101x103 | 95x31 | 451x25 |
| 8C | 79x23 | 140x23 | 659x23 |

Pattern: two short rooms state the idea, the third is an exam of 3.5 to 16 screens. Some width is the ending area (7C's right end is a calm landing).

## 2. Teaching sequences by chapter

### Ch.1 Forsaken City: springs, traffic (zip) blocks, crumble platforms, dash crystals, falling blocks
Order by Berry Camp room names [read] and the case study https://caseyjarmes.wordpress.com/2020/09/15/celeste-level-design-case-study/ [read]:
1. Room 1: two pits passable normally, third needs a dash.
2. Room 2: spring (optional berry teaches spring then dash; main path then requires it).
3. Room 3: drop and air-dash back (optional berry).
4. Room 4 "Zipper intro": one block, one track.
5. Room 3b: crumble platforms, winged berry.
6. Rooms 5/5a: jump at end of block travel = launch.
7. Room 6: dash crystal. 8. Room 6b "Zippers & Spikes": combine.
9. Room 7 "Falling ice". 10. Room 9b "Mind the gap": launch is now mandatory.
- Wiki agrees: Start introduces spikes, springs, crumble, zip blocks; Crossing adds falling platforms and crystals; Chasm tests block momentum. https://celestegame.fandom.com/wiki/Crossing , https://celestegame.fandom.com/wiki/Chasm [search snippet only]

### Ch.2 Old Site: dream blocks, then the chaser
- Dream blocks are visible but inactive before the mirror breaks; then activated. https://celestegame.fandom.com/wiki/Start_(Old_Site) [search snippet only]; mirror event in https://media.gdcvault.com/gdc2023/GNR/Will+Farhat+Game+Narrative+Review.pdf [read, full text]
- Order: d2 "Dream blocks intro" > d1 seed puzzle > 3x "Dream puzzle" > 3 "Part of you" > rooms 4-10 chase + key/switch/spring/ice/downwards > 11-12 "Dreaming of awake" > Awake section without dream blocks [read, Berry Camp site/a].
- Subversion: learned mechanic stays, pressure is added by a chaser that copies your path. One, then three, then five chasers. https://celestegame.fandom.com/wiki/Intervention [search snippet only]
- Then removal: the last section has no dream blocks [read, Farhat PDF].
- Layout goes from top left down to the mirror, then back up through changed space. https://gamesdesign260285628.wordpress.com/p10-context/ [read]

### Ch.3 Celestial Resort: dust, pressure platforms, clutter gates
- Order: "Dust bunny intro" > "Dust bunnies and key" > "Three falling shelves" > "Pressure platforms intro" > "Circling dust platforms" > "Spiked moss walls" > Huge Mess > Elevator Shaft > rooftop chase [read, Berry Camp resort/a].
- Huge Mess: hub with three branches (crates, books, towels), each 4-6 rooms ending at a button that clears that clutter [read, room names]; https://celestegame.fandom.com/wiki/Huge_Mess [search snippet only].
- The Farhat review calls this probably the game's largest difficulty spike [read].

### Ch.4 Golden Ridge: one idea per room, then pairs
- a-00 "Cloud intro" > a-01 "Green bubble intro" > a-02 "Wind intro" > a-03 "Bubbles and pillars" > a-04 "Quad clouds" > a-05 "Windy platforms" > Shrine: steerable blocks ("Low scroller", "Autoscroller") > Old Trail: "Windy bubbles", "Narrow windy platforms", "Autoscroller puzzle" > Cliff Face: "Windy crumble blocks", "Scroller switch", "Snowball intro" then "Snowballs are jerks" > d-09 "Tailwind" [read, Berry Camp ridge/a].
- Subversion: wind is an opponent, then a helper (tailwind) in the last playable room [inference from names].

### Ch.5 Mirror Temple: swap blocks, red bubbles, switches, seekers, carried ally
- "Dash platform" (a-00c) > "Red bubble" (a-00) > "Central bubble diamond" hub > keys and locked doors > Depths maze > "First seeker" > "Seeker switches I-V" > Search > Rescue: "Theogate" > "Seekers & Theo I-IV" > "Theo Helps" > "Seeker killer" [read, Berry Camp temple/a].
- Seekers go from threat to tool: rooms where a seeker helps collect tokens. https://celestegame.fandom.com/wiki/Unravelling [search snippet only]
- Structure flips from maze to linear in the Theo part [read, Farhat PDF].

### Ch.6 Reflection: feathers, Kevin blocks, bumpers
- Aurora room: feather flight with no hazard [read, Farhat PDF] > "Feather maze I, II + III" > "Kevin ascent" > "Solid Kevin" > "Kevin's taller brother" > five or six paired top/bottom routes > "Open bumpers" > "Narrow bumpers" > "Bumper rows" > "Feathers & bumpers" > boss (21 rooms) > 3 hazard-free rooms with the new double dash [read, Berry Camp reflection/a; no obstacles: https://celestegame.fandom.com/wiki/Resolution search snippet only].

### Ch.7 Summit: review exam
- Each 500 m block reuses one earlier chapter with double dash [read, Farhat PDF; snippet https://celestegame.fandom.com/wiki/500_M]. No new mechanic; starts with short rooms and ends in one large scroller [read, p10-context].

### Ch.8 Core: loss, then two states
- "Dash loss" (dash no longer refills on ground) [name read; explanation memory] > "Fireballs and spring" > "Core block" > "Ice skip" > "Ice switch" > "Ice Snake" [read, Berry Camp core/a].
- Hot and Cold adds nothing new; most rooms switch state midway. https://celestegame.fandom.com/wiki/Hot_and_Cold [search snippet only]

### Ch.9 Farewell
- Order: double-dash crystals > "Fish intro" > "Fish bounce I, II" > "Dream fish" > "Fish spring" > jellyfish > fish + jelly > heart gate > "Wavedash Tutorial I + II, III" > wavedash with blocks, conveyor, Kevin, zippers, bubbles > remix rooms > cassette blocks > finale [read, Berry Camp farewell/a].
- Developer post https://exok.com/posts/2019-11-25-chapter-9-design/ [read]: began as 30-50 very hard remix screens; easier jellyfish/pufferfish stages were put first; a heart gate splits the difficulty spike. The final screen is the longest without a checkpoint, more forgiving than 7C's finale, hardest at the start and easiest at the end.
- One dash was kept because double dash made wavedash rooms hard to design and teach. https://wikipedia.com/wiki/User:Cukie_Gherkin/Celeste:_Farewell [search snippet only; user draft]

## 3. Rooms described concretely
Layouts observed in the Berry Camp pictures [read: image] unless stated. Sizes in tiles.

1. **1A-2 "Berry and spring" (40x23).** Floor left, spring on a small pillar mid-room, spike-topped pillar and hanging ceiling to its right, exit ledge right, berry high on the left with an up sign. Spring, then dash through the slot over the spikes. Works because the berry on the safe side invites practice of the same spring-dash the exit needs [Jarmes, read].
2. **1A-4 "Zipper intro" (40x23).** One ledge, one block on a short, slightly rising track, empty space beyond, spikes on the far wall. Ride and jump. The track draws the full motion before you touch it.
3. **1A-3b "Crumbling winged berry" (40x23).** Winged berry above a left area with signs; four crumble platforms in a staggered column on the right. Dashing scares the berry off; the bump below it leads to a dashless jump [Jarmes, read].
4. **1A-6 (40x23) then 6z "Over spike pit" (40x23).** Room 6: crystal over a spike-topped column. 6z: wide spike pit, a single crystal low in the middle, nothing else. Isolates "touch crystal, dash again".
5. **1A-6b "Zippers & Spikes" (40x36).** One horizontal block whose path passes a floating spike clump, then a vertical block up to the exit. Player must time leaving the block [inference]. First clear block + obstacle mix.
6. **1A-9b "Mind the gap" (40x23).** Spike-topped block on a short horizontal track, then about half a screen of nothing, exit upper right. Jump at the end of travel. The empty gap itself says "you need the launch"; Jarmes notes players without the earlier lesson would not think of it [read].
7. **1A-12 "Snow blocks" (52x29).** Spike floor, climb the left wall, two stacked falling blocks in mid-air, spiked right wall, exit right. GIF C31 shows the 8x7 dash up to the blocks.
8. **2A-d2 "Dream blocks intro" (80x23).** Three stages in one room: a small block over a spike pit; a wider block under a berry nook; a tall block as a wall in the way. Same verb, three directions/uses: across, up, through [inference].
9. **4A-a-00/01/02 intros.** a-00: two clouds, one pillar, bottomless drop, exit high right, no spikes. a-01: two green bubbles, one under and one above a rock. a-02: wind, spikes on tops, flags showing wind direction.
10. **5A-a-00 "Red bubble" (60x23).** One bubble by the entry, straight line across a pit to the exit, pillars hanging from the ceiling. A switch target sits by the exit. Then a-01 is a 62x78 hub with nine or so bubbles around a central mass.
11. **5A-e-01 "Theogate" / e-05 "Theo Helps" (40x23 each).** e-01: crystal, floor switch, gate, one wall between, no spikes. e-05: a vertical swap block in the centre, token up in a spiked niche. Wiki: launch Theo with the swap block so he takes the token, https://celestegame.fandom.com/wiki/Rescue [search snippet only]. Ally goes from burden to key.
12. **6A-05 > 06 > 08a/08b.** 05: one Kevin block, few crystals, wide flight line. 06: a tall Kevin and a feather, then a corridor with crystals on floor and ceiling. Then two parallel rooms with different tools (bottom: two Kevins + refill; top: Kevin + feather).
13. **8A-b-04 "Ice switch" (105x23).** Two halves split by a lava curtain; a state switch in a safe middle cell between hazard rows. Left half in state one, right half in state two [inference].
14. **9-f-00/01/04 wavedash.** f-00 (122x24): a cafe holding the lesson, then terrain with low-risk use. f-01: long flat floor, one gap. f-04 "Wavedash blocks" (78x23): three tiny platforms over a void, nothing else. Lesson, safe use, pure test. Tutorial at the cafe: https://celestegame.fandom.com/wiki/Event_Horizon [search snippet only]
15. **9-j-16 final screen (768x340).** Hard start, slow updraft with jellyfish, throw the jelly at a switch, fast dive, near-automatic ending [exok, read].

## 4. A to B to C
- **General:** B reuses the A mechanics harder; C is shorter and harder still. https://en.wikipedia.org/wiki/Celeste_(video_game) [read]
- **Zip block, Ch.1** [read: image]
  - A (room 4): bare block, no hazard touching it, one track.
  - B (01 "Dual zippers", 04 "Contraption"): spikes on top of or around the block, spring attached, so you must hold the side or choose where to stand. Wiki: 04 has no obvious solution, https://celestegame.fandom.com/wiki/Contraption [search snippet only]. B also demands grabbing blocks in particular ways, https://celestegame.fandom.com/wiki/Golden_Strawberries_Guide [search snippet only].
  - C (00): five or so blocks in tight spiked corridors, a crystal above each exit slot. The room is a chain: block, crystal, block. C (01): falling blocks and three spiked blocks with no floor. C (02): 143 wide, key tokens and gate, mixed orientations.
- **Dream block, Ch.2** [read: image + names]
  - A: big blocks, clean edges. B: "One way dreams", "Dream jump tutorial" (new technique: jump out of the block), spikes. C: spikes along block edges, tokens, chasers (two in room 2, https://celestegame.fandom.com/wiki/Old_Site_C-Side [search snippet only]), then a 249-wide room.
- **Wind/bubble/cloud, Ch.4:** B "Crumbling headwind", "Tailwind bubbles", "Alternating wind" pair or flip. C (02): clouds between low ceilings, bubbles through crystal pillars, a steered block, then tiny platforms [read].
- **Advanced technique is taught late, inside harder content:** wall bounce taught by the bird in 7B's 3000 M, https://celestegame.fandom.com/wiki/3000_M_(B-Side) [search snippet only]; 7C room 1 then asks for four in a row, but a miss drops you to a safe lower part, https://celestegame.fandom.com/wiki/The_Summit_C-Side [search snippet only].
- **Counter-example:** critics complain that a technique first appears at the very end (8C hyper) with no safe practice [search snippet only, unnamed Medium article].

**What actually changes:** (1) safe surface shrinks (spikes on the block), (2) refills replace floor, (3) mechanics are chained, (4) room length grows, (5) a technique is added. The object itself does not change.

## 5. Roles of elements
| Element | Teaching | Gating | Rhythm |
|---|---|---|---|
| Spikes | Mark the wrong answer: floor spikes under 6z say "refill needed" | Spikes on walls remove climbing; spikes on a block remove standing | Force leaving a surface soon |
| Springs | Next to a bait berry (1A-2) | Reach a height nothing else reaches | Fixed launch, then one free decision |
| Crystals | Single crystal in an empty pit (6z) | A gap beyond 16 tiles needs one | Beat markers; also stamina rest at a wall [Castle Walls, read] |
| Moving blocks | Visible track shows the move | Launch gap (9b) | You wait, then act at end of travel |
| Crumble | Column in 3b | Stops waiting | Signals "go now"; used as a wavedash hint [Castle Walls, read] |

Table cells without a tag are my reading of the pictures [inference].

Safety scale: ground > wall (drains stamina, no refill) > crumble > no-grip ledge. Longer room = more loss, so it needs more rest points or easier moves. https://primedpixel.co.uk/blog/essays/lessons-ive-learnt-from-celestes-level-design/ [read]; p10-context [read]

## 6. Room structure ideas
- Start to look around, first tension, harder climax, release. The author says this four-part model is their own [primedpixel, read].
- Levels should be stories, not one-answer puzzles; reported from Thorson's GDC talk, https://itch.io/post/678000 [read, forum comment].
- Talk summary: teach through room composition; difficulty from combining known elements, not surprise; cheap failure; many short screens. https://gamedesign.gg/watch/designing-celeste/ [read, third-party summary]
- Optional hard additions only once the main route is final, so nobody takes them for the main path [primedpixel, read].
- Simple room = 1-2 tricks in a row; complex room = 3 or more [Castle Walls, read].
- Target for a 5-minute intermediate map: 100-200 deaths, under an hour [Castle Walls, read; student's own target].
- Undergrowth (Strawberry Jam map): second-to-last room has almost no danger, last is calm. https://nicgib.github.io/project-celeste.html [read]
- Strawberry Jam: 5 difficulty lobbies, each with a gym teaching the needed techniques; colour marks position inside a tier [search snippet only, https://celeste-strawberry-jam.itch.io and TV Tropes].

## 7. Mapper mistakes
| Mistake | Evidence |
|---|---|
| Too long, checkpoints removed | Bee-sides post-mortem (a Celeste **64** mod): levels far too hard, long, inconsistent; author removed test checkpoints and regretted it. https://wiedo.itch.io/celeste-64-the-bee-sides/devlog/887174/bee-sides-one-year-later [read] |
| Tested in pieces, never whole | Same [read] |
| Intended route not visible | Same: no streamer followed it [read]; Undergrowth room 2's way up is unclear at first, though the author likes it [read] |
| "Maybe possible" fake route | Make impossible routes clearly impossible [primedpixel, read] |
| Blind movement | Everest wiki: show about two thirds of the screen in the direction of travel; per-room camera offsets. https://github.com/EverestAPI/Resources/wiki/Camera [read] |
| Slow death | A mapper adjusted kill barriers so falls end sooner. https://hacktic.itch.io/celeste-64-custom-level/devlog [read] |
| Technique needed without reminder | Castle Walls puts a bird, NPC line or crumble cue before the first required use [read] |
| Input spam, no breathing room, precision for its own sake | Recurring player requests in a map-exchange sheet, https://docs.google.com/document/d/1d_ganmBU9ZTMM1EQPGbWQHeYCBrPUJfuh5dVB95GQGg [read; preferences, not rules] |
| Visual noise, cut-off spinners/decals | Same sheet [read]; interactive objects should be more saturated than background [p10-context, read] |
| Built only for yourself | Undergrowth author's main lesson [read] |
| Unintended skips | No mapper guide found. Official practice was often to keep unplanned routes [p10-context, read]; Undergrowth keeps a wall-bounce shortcut on purpose [read]; a "Search skip" exists in 5A [snippet] |
| Hard by length only | Critic says rooms get harder by getting longer. https://game-wisdom.com/analysis/celeste [search snippet only] |

## 8. Academic
- Robinet (Leiden) [read, sections 1, 5, 6]: difficulty = holes per path length + hazard density near the path + scarcity of helpful objects. The author found it inconsistent and says it misses technique and precision. Interest = density + variety of objects: 4 beginners roughly agreed with it, 8 advanced players did not (12 players in total, too few for statistics).
- Use: object variety interests beginners; experienced players judge the movement itself.
- "Celeste is PSPACE-hard" https://arxiv.org/pdf/2211.11839 is about computation, not design [search snippet only].

## 9. Not opened / gaps
- Refused or down: celestegame.fandom.com (402); celeste.ink (certificate error, domain seems lapsed); web.archive.org; Medium (all), TV Tropes, StrategyWiki, TrueAchievements, GameSpot, game-wisdom, december.nekoweb.org (403); Steam guide (429); escapistmagazine (timeout).
- Thorson's GDC talk (https://www.youtube.com/watch?v=4RlpMhBKNr0): page opened, no transcript. **Watch it**; everything here about it is second-hand.
- No official Spring Collab / Strawberry Jam judging guide found. The mistake list rests on a few individual authors.
- Search summary of Everest's FAQ says the Fandom wiki is unreliable. Treat Fandom claims as weak.
- No documented seconds or input counts per room.
- Room pictures are static: timing, wind strength, chaser delay are not visible.
- Ch.3 was not checked in pictures, only names and snippets.
