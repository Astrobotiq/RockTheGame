# Research 4: level design for grapple, swing, momentum, launch, gravity flip and timed rooms

## 0. How to read this

Labels:
- **[primary, read]**: a developer's own article, or an interview with one, opened.
- **[secondary, read]**: paper, analysis, review, student or fan work, opened.
- **[search snippet only]**: seen only in search results. Page not opened or blocked.
- **[memory]**: my own knowledge, not checked in this session.
- **[inference]**: my conclusion for the target game. Not sourced advice.

Reading method: web pages were read through a fetch tool that returns an extracted summary, not raw page text. Two PDFs were read as extracted text, in part: S1 (nearly all of the body) and S14 (about the first half). For S15 I read keyword extracts only. No talk video was watched. Small hobby devlogs are honest evidence of one developer's experience, not of general truth.

**Main finding about the evidence:** no source I opened gives numeric anchor spacing, hazard distance from a swing arc, or a room-by-room breakdown of a swing game. Every number for the target game below is [inference], calculated from its tuning values.

## 1. Sources opened

| # | Source | Type |
|---|---|---|
| S1 | Richtr & Kyselová, "Swinging Through History: Rope Mechanics in 2D games", DiGRA 2026. https://dl.digra.org/index.php/dl/article/download/2861/2845/2904 | secondary, read |
| S2 | Grappling hook devlog, Archetype: Portal to Hell. https://serfofcinder.itch.io/archetype-portal-to-hell/devlog/722682/the-making-of-the-grappling-hook | primary, read |
| S3 | Level design devlog, same game. https://serfofcinder.itch.io/archetype-portal-to-hell/devlog/771245/learning-to-level-design-trial-by-fire-also-earth-wind-and-water | primary, read |
| S4 | Flinthook hookshot interview. https://gamedeveloper.com/design/designer-interview-crafting-i-flinthook-i-s-hookshot-wasn-t-easy | primary, read |
| S5 | Webbed interview. https://gamedeveloper.com/design/swinging-skateboarding-adorable-spider-webbed | primary, read |
| S6 | Grapple Dog interview. https://filmstories.co.uk/features/getting-into-the-swing-grapple-dog/ | primary, read |
| S7 | Rusted Moss, three pieces: https://blog.playstation.com/2024/06/18/how-rusted-moss-devs-teamed-up-to-create-physics-based-grappling-hook-action/ , https://news.xbox.com/en-us/2024/06/20/rusted-moss-mixes-physics-with-creativity/ , https://gamingbolt.com/rusted-moss-interview-console-port-new-content-and-more | primary, read |
| S8 | Sanabi interview. https://80.lv/articles/development-of-dystopian-platformer-sanabi-its-chain-hook-arm-mechanics | primary, read |
| S9 | GRIN's Viklund on Bionic Commando. https://www.gamedeveloper.com/game-platforms/interview-grin-s-viklund-on-rearming-capcom-s-i-bionic-commando-i- | primary, read |
| S10 | Bionic Commando (2009) interview. http://worthplaying.com/article/2008/12/26/interviews/57634-bionic-commando-psx360pc-developer-interview/ | primary, read |
| S11 | Insomniac Spider-Man interview. https://gamedeveloper.com/design/making-insomniac-s-i-spider-man-i-do-what-a-spider-can | primary, read |
| S12 | Spider-Man design analysis. https://gamedeveloper.com/design/marvel-s-spider-man-design-analysis | secondary, read |
| S13 | Celeste ch. 9 design post. https://exok.com/posts/2019-11-25-chapter-9-design/ | primary, read |
| S14 | Student design document for a wavedash-based Celeste map. https://liammib.github.io/assets/files/CastleWalls.pdf | secondary, read (about first half) |
| S15 | Smith, Cha, Whitehead, platformer level framework. https://expressiveintelligence.github.io/papers/smith-sandbox-08.pdf | secondary, read (extracts) |
| S16 | Draft wiki page on Farewell, citing an IGN interview. https://en.wikipedia.org/wiki/User:Cukie_Gherkin/Celeste:_Farewell | secondary, read (unreviewed draft) |
| S17 | VVVVVV analysis. https://www.gamedeveloper.com/pc/analysis-the-flip-side---i-vvvvvv-i-s-fiendish-heart | secondary, read |
| S18 | VVVVVV on Wikipedia. https://en.wikipedia.org/wiki/VVVVVV | secondary, read |
| S19 | VVVVVV developer interview. https://www.gamedeveloper.com/game-platforms/intervvvvvview-i-vvvvvv-i-developer-terry-cavanagh | primary, read |
| S20 | Dandara interview. https://jetsetstevo.blogspot.com/2019/03/developer-interview-making-of-dandara.html | primary, read |
| S21 | Echoes of Idra (3D student gravity game). https://callummcisaacportfolio.squarespace.com/school-projects/echoes-of-idra | primary, read |
| S22 | Gravity Bender devlogs 2 and 3. https://rubberduckycooly.itch.io/gravity-bender/devlog/251595/devlog-2-level-blocking , https://rubberduckycooly.itch.io/gravity-bender/devlog/251604/devlog-3-interactions-puzzles-gimmicks | primary, read |
| S23 | Gravity Flip (10-second stages). https://jhuang574.itch.io/gravityflip | primary, read |
| S24 | Keren, Scroll Back (cameras). https://www.gamedeveloper.com/design/scroll-back-the-theory-and-practice-of-cameras-in-side-scrollers | primary, read |
| S25 | Game narrative review of Ori and the Blind Forest. https://media.gdcvault.com/gdc2018/GameNarrativeReview/Tawadros_OBF_Essay.pdf | secondary, read (relevant passages) |
| S26 | Remnants of Naezith review. https://www.gamersheroes.com/honest-game-reviews/remnants-naezith-review/ | secondary, read |
| S27 | Remnants of Naezith feature. https://kotaku.com/remnants-of-naezith-shows-gaming-needs-more-grappling-h-1795610852 | secondary, read |
| S28 | Grapple Run release devlog. https://conthorp.itch.io/grapple-run/devlog/664951/week-15-devlog-release | primary, read |
| S29 | Amazon developer blog on platforming levels. https://developer.amazon.com/blogs/appstore/post/a08b3316-4fdc-400b-884d-1ada24b485c1/designing-fun-platforming-levels-tips-and-best-practices | primary, read |
| S30 | Fristrom, Spider-Man 2 swinging postmortem, **abstract only**. https://gdcvault.com/play/1025725/Classic-Game-Design-Postmortem-Swinging | primary, read (abstract) |
| S31 | Grapple Dog preview. https://pcgamer.com/canine-flinging-platformer-grapple-dog-has-a-hook-to-rival-titanfalls | secondary, read (truncated) |

## 2. Findings by topic

### 2.1 Placing and spacing anchors
- One precision developer dropped "hook any surface" for hand-placed points. The game picks a target by line of sight, distance and aim error, so the player need not stop to aim. S2 [primary, read]
- The same developer uses a preferred rope length. It pulls distant grabs in quickly, adds entry speed, and lets corridors be sized to a known arc. S2 [primary, read]
- Straight, rigid ropes are easy to read and to gate precisely; elastic ropes allow more expression but are harder to read, and experts skip content. S1 [secondary, read]
- Provide a safe, readable rope line plus extra geometry (such as tightly placed anchors) for experts. S1 [secondary, read]
- Flinthook puts rings in every room. Aim assist covers about a 30-degree arc, and enemies outrank rings when both are close. S4 [primary, read]
- Spider-Man's designers added trees and lamp posts as anchors where Central Park lacked tall buildings. S11 [primary, read]
- GRIN marks non-hookable surfaces with a visible texture rather than using invisible walls. S9 [primary, read]
- For jumps, one developer builds gaps one unit under the maximum, with more slack where the result depends on timing. S3 [primary, read]

### 2.2 Guiding the eye
- Interactive objects get strong outlines, background props weak ones, backgrounds none. S6 [primary, read]
- Show grapple points before the player owns the hook, then require the hook in the very next room. S3 [primary, read]
- Coins placed along the ideal jump arc both reward and guide. S15 [secondary, read]
- Bionic Commando (2009) shows a small on-screen mark at the best swing moment. S10 [primary, read]

### 2.3 Teaching swing and release
- Rehearse over non-lethal ground first. Hooks introduced directly above death pits cause early frustration. S1 [secondary, read]
- Introduce variables one at a time: swing timing, then length, then re-anchoring. S1 [secondary, read]
- Give clear feedback at maximum tension and at the release moment. S1 [secondary, read]
- One tutorial that was rushed left testers without a grasp of the physics. S28 [primary, read]
- GRIN avoids deadly traps early, and falls cost time rather than health. S9 [primary, read]
- Late release is forgiven in one game by using peak speed from the last 0.25 s. S2 [primary, read]
- Insomniac treats the release point as a mechanic: different points on the arc send the player on different vectors. S11 [primary, read]
- Wavedash: the designer reportedly restricted ch. 9 to one dash because two dashes made teaching and designing for the technique too complex. S16 [secondary, read]
- A student wavedash map gives the technique a room containing only that jump, a spawn point right before it, a way to repeat it without dying, and a berry as a reason to repeat. Crumbling platforms signal the timing. S14 [secondary, read]
- In Celeste the wavedash lesson is an optional-feeling presentation followed by a practice space. [memory]

### 2.4 Flow versus precision
- Fristrom's abstract says swinging tends to be too hard and to break flow; the work was making it accessible. S30 [primary, read, abstract]
- Flinthook first stopped the player at the ring. Keeping momentum, including on a mid-flight cancel, felt better. S4 [primary, read]
- Spider-Man bends physics toward the intended line and turns wall hits into wall-running. S12 [secondary, read]
- Rusted Moss does not design one intended solution; five testers solved one challenge five ways. S7 [primary, read]
- Remnants of Naezith leaves speed uncapped and makes keeping momentum the skill. S27 [secondary, read]
- Sanabi's team watched streams and shows to find the exact stages where players stalled, then tuned those. S8 [primary, read]

### 2.5 Hazards and the arc
- **No source gives a rule for hazards relative to a swing arc.** This is the largest gap.
- Introduce each hazard alone, in a room needing no special ability. S3 [primary, read]
- Match hazard speed to player speed, so steady movement succeeds. S3 [primary, read]
- A tracking gun combined with complex manoeuvres was too hard in playtests. S3 [primary, read]
- Reserve instant death for clear mistakes; let poor swings cost height, time or landing accuracy. S1 [secondary, read]

### 2.6 Recovery and rest
- Breaks between rhythm groups are safe places to rest. S15 [secondary, read]
- A refill crystal beside a climbable wall can be a mid-room rest point. S14 [secondary, read]
- Celeste's longest checkpoint-free screen puts its hardest part first and eases toward the end. S13 [primary, read]

### 2.7 Surfaces that kill momentum
- One developer ends the pull above the exit height so the player does not hit the ceiling. S2 [primary, read]
- Open space beats low ceilings: bumping the roof is annoying. S29 [primary, read]
- Grapple Dog stops swings at 90 degrees each side, deliberately. S31 [secondary, read]

### 2.8 Camera
- Defender keeps focus about 25% of screen width ahead. Dual-forward-focus switches only after a threshold, which prevents jitter. S24 [primary, read]
- Platform snapping only suits characters that land on platforms. S24 [primary, read]
- Simple lerp can let a fast character reach the screen edge first; velocity-aware smoothing helps. S24 [primary, read]
- Cue-focus lets objects attract the camera, with inner and outer rings. S24 [primary, read]

### 2.9 Variety when the verb is swinging
- Webbed gives each area one emphasis: swinging, object puzzles, or momentum with precise placement. S5 [primary, read]
- Naezith groups levels into themed series with increasing difficulty; surfaces change the trajectory. Later hazards include rising water, saws, lasers and portals. S26 [secondary, read]
- VVVVVV keeps three inputs and varies the rooms: wraparound, conveyors, escorting. Concepts return harder, then combine. S17 [secondary, read]
- Avoid pure connecting rooms; each room needs an identity. S3 [primary, read]
- Umihara Kawase stages allow conservative routes and extreme shortcuts in the same geometry. S1 [secondary, read]

### 2.10 Gravity flip
- VVVVVV: flip only from a surface; many checkpoints; unlimited retries, which critics say softens the difficulty. S18 [secondary, read]
- Limit flips to designer-placed spots, which makes the flip the focus and limits edge cases. S21 [primary, read]
- Land the player somewhere safe with landmarks. Players flip blind, then read the room, so allow time without danger. S21 [primary, read]
- The first flip belongs in a closed room that cannot be left without it. S21 [primary, read]
- Show direction on the player: testers missed an arrow in the screen corner. S22 [primary, read]
- Blocks passable only under one gravity change the question to which way to fall. S22 [primary, read]
- Mirrored layouts often make players do the same thing twice. S29 [primary, read]
- Dandara's team could not borrow enemy or level ideas from conventional platformers and built from scratch. S20 [primary, read]

### 2.11 Timed rooms
- Ori's escapes test recent abilities without saves. The reviewer finds them nearly impossible first time, and repetition breaks immersion. S25 [secondary, read]
- Easy Mode reportedly adds checkpoints to them. [search snippet only] https://games.gg/ori-and-the-blind-forest/ (attribution by search summary; page not opened)
- 10-second stages keep pressure high, and slow-motion pickups act as relief. The page shows no playtest evidence. S23 [primary, read]
- Timed triggers: hit a switch, then cross platforms while they last. S15 [secondary, read]
- Learnable, predictable timing is fair; random timing is not. [search snippet only] https://gamedev.net/tutorials/game-design/game-design-and-theory/difficulty-in-dexterity-based-platform-games-r2055 (page returned 403; attribution uncertain)

## 3. Applied to the target game (everything here is [inference])

Values read from the project's own docs and stats asset: gravity 128.57 for air and single swing; pump limit 34 u/s (speed gained from gravity is not cut); dual hang gravity 25; hook radius 10; dash 5 units; sling 70 u/s for 0.3 s = 21 units, then exit at 45 u/s; camera orthographic size at least 12 (at 16:9, about 21 units visible each side when centred). Rope length is fixed at grab.

### 3.1 Geometry

Ideal pendulum, no pumping:

| Rope | Full period (small-angle) | Bottom speed from 60° | Bottom speed from 90° |
|---|---|---|---|
| 3 | 0.96 s | 19.6 | 27.8 |
| 5 | 1.24 s | 25.4 | 35.9 |
| 7 | 1.47 s | 30.0 | 42.4 |
| 10 | 1.75 s | 35.9 | 50.7 |

Large swings take somewhat longer than the small-angle period. Side to side is half a period, so roughly 0.5 to 0.9 s: release decisions are fast.

Because rope length is set at grab, **where the player grabs decides the arc**. Design the grab position (ledge, launch pad, previous release), not only the node.

Distance to a next node B at the same height as A, with no flight, releasing on an 8-unit rope:
- at 45°: up to about 13.9 units
- at 90°: up to about 18 units

Starting ranges to test:
- **Teaching or flow chain:** 10 to 13 units. B is grabbable before release.
- **Standard:** 13 to 16. A good release angle is needed.
- **Hard:** 16 to 19. Real flight or a dash is needed.
- **Under about 8:** several nodes compete for the same aim. Use only for deliberate dual hangs.

### 3.2 Hazard placement
- Draw the full circle for the longest rope the room permits. Hanging still at the bottom should be safe in teaching and standard rooms.
- Keep at least 1.5 units (one body plus margin) between the intended arc and spikes, 1 unit in hard rooms.
- Put spikes where *wrong* releases go: beneath a too-early release and above or beyond a too-late one. Leave the correct corridor clean.
- Do not put a hazard at the grab point, or within the first quarter swing after a blind entry.
- One-hit death conflicts with S1's graded failure. Substitute: short rooms, a respawn beside the hard swing, and a ledge or climbable wall under the first swing.
- Ceilings: leave rope length plus about 1.5 units above a node if full loops are wanted. Otherwise use the ceiling deliberately to block loops.

### 3.3 Sling
- The sling goes from the player through the node centre; the stick does not steer it. The approach angle is therefore the puzzle. Place the grab ledge so the straight line is visible.
- From grab distance d, the dash ends about 20 − d units past the node (1 unit is lost to the wind-up pull-back). Then the player still flies at 45 u/s.
- A centred camera shows about 21 units horizontally but only 12 vertically. **Vertical slings leave the screen.** Use a camera frame zone, or show the landing beforehand.
- Give the landing a wide catcher: tall wall, large ledge, or a node within 10 units of the end point. Hooks are locked for 0.25 s after launch, so a catching node must sit beyond that flight.

### 3.4 Teaching order
1. Node above a safe floor; the gap cannot be jumped.
2. Same gap over a shallow recoverable pit; release angle decides the landing ledge.
3. Two nodes, 10 to 12 apart, floor below.
4. Same chain over spikes, respawn at the start.
5. Pumping: a higher ledge that needs more swing.
6. Swing, release, dash, grab: the grab refills the dash.
7. Sling alone: straight, horizontal, large landing.
8. Dual hang alone: still and safe, then as an elevator.
9. Combine two known verbs. Never teach and combine in one room.

### 3.5 Room patterns
**Swing**
- *Staircase:* nodes rise; each needs a later release.
- *Under-over:* a hanging pillar forces a short rope, then a long one.
- *Return:* same nodes crossed back at a different height.
- *Two lines:* low safe chain, high fast chain with a collectible.
- *Broken chain:* one node missing; bridge it with dash or launch pad.

**Sling**
- *Needle:* a long narrow spike corridor aligned with the node.
- *Choose the angle:* one node, three ledges, three exits.
- *Break-through:* sling opens a breakable wall. Check first that the game supports this.
- *Budget:* two sling-shaped gaps, one charge per airtime, so a landing must be found between them.

**Dual**
- *Rest in danger:* a stable hang between two hazard cycles.
- *Lift:* moving nodes carry the hanging player through a gap.
- *Drop one:* releasing the left or right arm selects the exit.
- *Closing pair:* one timed node shuts, turning the hang into a swing.

**Gravity**
- *Safe flip:* closed room, no hazards.
- *Two floors:* the same corridor crossed on floor, then ceiling, with **different** hazards.
- *Inverted pendulum:* the player swings above the node. Teach it alone.
- *Boundary carry:* swing momentum across a zone edge.
- *Flip node:* a full turn flips the room, so the exit route changes.
- Avoid boundaries where both sides push toward the line, except as a deliberate toy.

**Timed**
- *Opening path:* timed nodes open in sequence at chain pace.
- *Beat the door:* a switch starts a route the player has already crossed slowly.
- *Rising acid:* vertical, exit direction always visible, speed below that of an average clean run.
- *Detour:* the safe route fits the timer comfortably, the collectible route barely.
- Start limits at about 1.5 × a clean developer run, 1.2 × for optional rooms; tune by playtest.
- A timed node should stay open for at least one full swing (about 1.3 to 1.8 s), or show its closing clearly.
- Reset every cycle to the same phase on respawn. Keep attempts under about 20 s.

## 4. Failures to avoid

1. First hook above a death pit. S1
2. Physics untaught before the challenge. S28
3. Slow, precise aiming in the middle of flow. S2
4. Killing momentum at the anchor. S4
5. Low ceilings over jump and release zones. S29, S2
6. Tracking enemies on top of complex movement. S3
7. Long timed sequences without checkpoints that must be memorised. S25
8. Gravity shown only in a screen corner. S22
9. Mirrored rooms that repeat the same task. S29
10. Non-hookable areas without a visual sign. S9 (inferred from their solution)
11. Landing off-screen after a sling. [inference]
12. Waiting for a slow cycle after each instant respawn. [inference]

## 5. Weak spots

- No published numbers for anchor spacing or arc-to-hazard distance were found. Section 3 is calculated, not playtested. Air drag, pumping, half gravity at the apex and collisions are ignored.
- The best design source for swinging (Fristrom's talk) and Insomniac's traversal talk are videos. Only abstracts were read.
- S1 is an interpretive analysis with no player study, as its authors state.
- Gravity advice relies on small student projects, one of them 3D. Timed-room advice is the thinnest: one student review, one small game, one framework paper.
- Thin or missing: SteamWorld Dig 2 (snippets only, nothing on the hook's level design), Ori's Bash and grapple (nothing on level design), Spelunky's rope (nothing found), Celeste feathers (nothing useful opened), Umihara Kawase and Worms (only through S1), Bionic Commando Rearmed challenge rooms (snippets only), Dandara room design (one interview, few details).
- S13 does not discuss wavedash teaching, so that evidence rests on S14 and S16.

## 6. Could not open

- Celeste Fandom wiki, Farewell page (HTTP 402); celeste.ink (certificate error)
- Ori Fandom wiki, Ginso Escape, a URL I guessed (HTTP 402)
- Primed Pixel article on Celeste (404 after redirect)
- GameSpot reviews of Grapple Dog and Dandara; NME review of Grapple Dog and NME Spider-Man feature; Digital Chumps review of Grapple Dog; Push Square pieces on Bionic Commando and Spider-Man (all 403)
- Siliconera interview on Umihara Kawase; gamedev.net article on difficulty; Medium article on 2D levels; Game Wisdom on Celeste (all 403)
- Bilibili breakdown of the Ginso Tree (captcha)
- PopSci on Spider-Man physics (URL now shows a category page)
- Opened but without useful level design detail: the Umihara Kawase prototype article, Ori's anniversary Q&A, the Engadget piece on Bionic Commando, the Go-Go PogoGirl devlog, the GDC Vault page for Insomniac's traversal talk
