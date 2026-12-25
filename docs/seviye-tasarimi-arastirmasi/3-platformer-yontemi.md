# Level design method for precision / momentum platformers (beyond Celeste)

Date: 2026-12-23. Web research, read-only.

## 0. How to read the marks

- **[primary, read]**: written by, or a direct interview with, the people who made the game or ran the study.
- **[secondary, read]**: someone else's analysis, summary or talk report.
- **[search snippet only]**: seen only in a search result. Treat as a lead.
- **[memory]**: my own knowledge or my own inference, no source opened. Inferences are written as "Inference".
- **Depth of reading.** `(full text)` = I extracted the PDF and read the relevant sections directly. Web pages without that note were read through a fetch tool that returns a *model-made extraction* of the page, not the raw page. Check exact wording at the URL before quoting it.

Source keys:

| Key | Source | Mark |
|---|---|---|
| HAY | Hayashida interview, "The Structure of Fun" https://www.gamedeveloper.com/design/the-structure-of-fun-learning-from-i-super-mario-3d-land-i-s-director | primary, read |
| HOL1 | Holleman, Super Mario World method, part 1 https://code.tutsplus.com/how-to-design-levels-with-the-super-mario-world-method--cms-25177a | secondary, read |
| HOL2 | Holleman, evolutions and expansions https://code.tutsplus.com/the-super-mario-world-method-using-evolutions-and-expansions--cms-25295a | secondary, read |
| HOL3 | Holleman, skill themes https://code.tutsplus.com/the-super-mario-world-method-understanding-skill-themes--cms-25722a | secondary, read |
| HOL4 | Holleman, skill themes part 2 https://code.tutsplus.com/making-levels-with-the-super-mario-world-method-skill-themes-part-2--cms-26110a | secondary, read |
| SMB-W | McMillen, "Why So Hard?" https://www.gamedeveloper.com/game-platforms/-i-super-meat-boy-i-s-mcmillen-explains-why-so-hard- | primary, read |
| SMB-P | Team Meat postmortem https://gamedeveloper.com/audio/postmortem-team-meat-s-i-super-meat-boy-i- | primary, read |
| SMB-C | Critical-Gaming critique https://critical-gaming.squarespace.com/blog/2011/1/6/super-meat-boy-pt3.html | secondary, read |
| SMB-53 | Hamish Todd on level 5-3 https://gamedeveloper.com/design/untold-riches-super-meat-boy-level-5-3 | secondary, read |
| TEIN | McMillen and Glaiel on The End Is Nigh https://www.gamedeveloper.com/design/punishing-difficulty-conveys-a-personal-story-in-i-the-end-is-nigh-i- | primary, read |
| TEIN-PC | PC Gamer preview https://www.pcgamer.com/the-end-is-nigh-is-a-stranger-and-more-surprising-super-meat-boy | secondary, read (page truncated) |
| NPP-B | Metanet, PlayStation Blog https://blog.playstation.com/?p=145712 | primary, read |
| NPP-T | Report of the N++ GDC 2016 talk https://www.thumbsticks.com/gdc-2016-the-secret-to-nplusplus-level-design/ | secondary, read |
| YCG1–5 | Yacht Club Games, Specter of Torment deep dives https://www.yachtclubgames.com/blog/specter-of-torment-level-design-deep-dive-1-5 (…-2-5, …-3-5, …-4-5, …-5-of-5) | primary, read |
| HK-K | Kotaku on White Palace / Path of Pain https://kotaku.com/actually-hollow-knights-tough-platforming-is-fantastic-1828083302 | secondary, read |
| SMI08 | Smith, Cha, Whitehead 2008 https://expressiveintelligence.github.io/papers/smith-sandbox-08.pdf | primary, read (full text) |
| SMI09 | Smith et al. 2009, rhythm-based generation https://expressiveintelligence.github.io/papers/smith-fdg-09.pdf | primary, read (relevant passages of the text) |
| ARA18 | Aramini, Lanzi, Loiacono 2018, jump success https://arxiv.org/pdf/1804.09153 | primary, read (method and results text) |
| BRA25 | Brändle, Wu, Schulz 2025 https://charleywu.github.io/downloads/braendle2025leveling.pdf | primary, read (abstract and Mario Maker results) |
| LOM13 | Lomas et al. 2013 https://www.stat.cmu.edu/~brian/463-663/project-part-one/Optimizing%20Challenge.pdf | primary, read (abstract, results, conclusion) |
| CUE22 | Cuerdo thesis, fail and retry in platformers https://escholarship.org/content/qt58z477g6/qt58z477g6.pdf?t=rkavv3 | primary, read (taxonomy and study passages) |
| ROPE | Richtr & Kyselová, rope mechanics in 2D games, DiGRA 2026 https://dl.digra.org/index.php/dl/article/download/2861/2845/2904 | primary, read (design discussion in full) |
| FLOW24 | Brandner et al. 2024 https://downloads.hci.informatik.uni-wuerzburg.de/2024-CoG-JumpAndRunFlow.pdf | primary, read (full text) |
| VAL09 | Ambinder, Valve GDC 2009 slides https://cdn.fastly.steamstatic.com/apps/valve/2009/GDC2009_ValvesApproachToPlaytesting.pdf | primary, read (full slide text) |
| VAL-G | GMTK article on Valve https://gmtk.substack.com/p/valves-secret-weapon | secondary, read |
| VAL-F | Faliszek https://www.gamedeveloper.com/game-platforms/valve-s-faliszek-playtesters-aren-t-idiots-it-s-you | secondary, read |
| SHB | Shadow Blade telemetry https://gamedeveloper.com/design/closing-the-loop-validating-design-decisions-using-player-data-for-a-platformer | primary, read |
| HOT | "Hot Failure" telemetry https://www.gamedeveloper.com/design/hot-failure-tuning-gameplay-with-simple-player-metrics | primary, read |
| LDD | Level design compendium ("Alex K") https://docs.google.com/document/d/1fAlf2MwEFTwePwzbP3try1H0aYa9kpVBHPBkyIq-caY/mobilebasic | secondary, read (in part) |
| BLE | Blendo Games on readability https://blendogames.com/news/post/2026-06-xx-leveldesign_readability/ | primary, read |
| AMZ | Amazon developer blog tips https://developer.amazon.com/blogs/appstore/post/a08b3316-4fdc-400b-884d-1ada24b485c1/designing-fun-platforming-levels-tips-and-best-practices | secondary, read |
| ART | "The art of the platformer" https://www.gamedeveloper.com/design/the-art-of-the-platformer | secondary, read |
| DUST | Hitbox Team interview https://hookedgamers.com/features/2012/03/18/hitbox_team_on_dustforce.html | primary, read |
| DUST-A | Dustforce analysis https://gamedeveloper.com/design/speed-cleaning-an-analysis-of-dustforce | secondary, read |
| SYL | Sylvie Lime interview https://www.gamedeveloper.com/business/designing-world-spanning-momentum-based-platforming-in-sylvie-lime | primary, read |
| FLH | Flinthook interview https://gamedeveloper.com/design/designer-interview-crafting-i-flinthook-i-s-hookshot-wasn-t-easy | primary, read |

---

## 1. Core models

### 1.1 Nintendo's four steps
- Hayashida: the player learns a mechanic, meets a slightly harder use, meets a surprising twist that needs a different application, then shows mastery. He likens it to kishotenketsu and credits Miyamoto's stress on the surprising third step. HAY [primary, read]
- He only recently connected the pattern with his own practice, so it describes a habit; it was not a formula the team started from. HAY [primary, read]
- Each stage has one core concept, introduced at the start and carried through. He was stricter about this on 3D Land than on Galaxy 1. HAY [primary, read]
- Rough mock-ups come early. Weak ideas are thrown out, promising ones polished. HAY [primary, read]

### 1.2 Challenge, cadence, evolution, expansion (Holleman on Super Mario World)
- **Challenge**: a short task done in one go, bounded by relative safety. HOL1 [secondary, read]
- **Cadence**: how all the challenges in a level relate to each other. HOL1 [secondary, read]
- **Evolution**: a qualitative change to an earlier challenge. **Expansion**: a measurable increase (distance, count). HOL1, HOL2 [secondary, read]
- Doubling an element does not double difficulty. Expansions have a hard ceiling, so you can design backwards from the maximum. HOL2 [secondary, read]
- "Expansion by contraction" shrinks the safe space instead of adding objects. HOL2 [secondary, read]
- When three evolutions are stacked, re-check that the section is not too hard or too slow. HOL2 [secondary, read]
- Six obstacle types were enough for the author's whole example level. HOL2 [secondary, read]
- **Skill theme**: a group of levels needing the same player skill, from genre (platforming/action) x skill (timing/speed). Levels often cross into another theme but usually return to the first. HOL3 [secondary, read]
- **Preservation of momentum** = platforming x speed. Its seed is the falling platform. Challenges are more widely spaced because the avatar crosses them fast, and the wider spacing is not in itself harder. HOL4 [secondary, read]
- When one part of a momentum challenge evolves, consider softening another part. HOL4 [secondary, read]
- **Intercept**: something that interferes with a jump already being made. HOL4 [secondary, read]
- "Standard challenge" is a term from Holleman's book. I saw it only in search results and did not read its definition. [search snippet only] https://www.taylorfrancis.com/books/9781138323254

### 1.3 Rhythm groups (Smith, Cha, Whitehead)
- Components: platforms, obstacles, movement aids, collectibles, triggers. Gaps count as obstacles. SMI08 [primary, read]
- Hierarchy: level > cells (linear stretches) linked by portals (choice points) > rhythm groups. SMI08 [primary, read]
- A rhythm group is a short non-overlapping area of challenge that ends in a change of rhythm or a safe rest. SMI08 [primary, read]
- Long action without pauses makes errors more likely, so rests matter most in hard levels. SMI08, citing Nicollet 2004 [primary, read; Nicollet not opened]
- Proposed, not tested: short arrhythmic sections may be hard to master; long rhythmic ones are easier per beat but cost concentration. SMI08 (future work) [primary, read]
- In fast games groups are physically large but contain few actions: at most two required jumps in each of the two large Sonic 2 groups analysed. SMI08 [primary, read]
- The Sonic example also gives a second chance: too little speed drops the player to another route with compensation, not to death. SMI08 [primary, read]
- The generator used rhythm lengths of 5, 10, 15 or 20 s; density low/medium/high; beat regular/random/swing. **These are generator settings, not measured best values.** SMI09 [primary, read]
- Compton and Mateas 2006 came earlier and inspired this work. SMI08 [primary, read]; the 2006 paper itself was not found as an open PDF.

### 1.4 Fast-retry precision (Super Meat Boy, The End Is Nigh, N++)
- McMillen models difficulty as chance of death multiplied by penalty for death. He lowers the penalty so the chance can stay high. SMB-W [primary, read]
- The recipe: no lives, short respawn, short levels, goal always in sight. SMB-P [primary, read]
- Levels small enough to see the goal reduce stress and repeated ground. SMB-W [primary, read]
- The replay of all attempts turns failures into a reward. SMB-W, SMB-P [primary, read]
- Expert versions are optional and unlocked by beating a par time. SMB-W [primary, read]
- The End Is Nigh: no randomness, tight and lenient input (jumps count a few frames early or late), control back about half a second after death. TEIN [primary, read]
- An early limited-lives system was judged too punishing and removed from the first part; it returns in the second half. TEIN [primary, read]
- McMillen starts from a list of mechanics, grouped in chapters that introduce and then combine them. TEIN [primary, read]
- N++: single-screen levels avoid blind leaps and let the player plan the route. NPP-B [primary, read]
- N++ inertia means the player steers a future state; it is closer to driving than to reflex play. NPP-T [secondary, read]

### 1.5 Rope and grapple games
This is the most relevant source for a grapple-driven game. It is a historical analysis with design suggestions, **not a controlled experiment**.
- Treat the rope as a core verb: same controls everywhere, room for several viable rope paths, failure states that allow recovery and not only instant death. ROPE [primary, read]
- Straight/rigid rope: readable and easy to gate, but tends to binary success/fail. Elastic rope: expressive, but harder to read and easy to use for skipping content. ROPE [primary, read]
- Teach over non-fatal ground first; grappling introduced right above instant-death pits causes early frustration. ROPE [primary, read]
- Isolate swing timing, length control and re-anchoring; introduce them one after another. ROPE [primary, read]
- Graded failure: a poorly timed swing should cost height, time or landing precision before it costs a life. ROPE [primary, read]
- Provide a safe readable rope path and extra anchor geometry for experts. ROPE [primary, read]
- Flinthook: a ring in every room, auto-aim over roughly a 30-degree arc, momentum kept on cancel. The aim was that players focus on dodging and combat, not aiming. FLH [primary, read]
- Multi-screen launches in Sylvie Lime are learned in obvious spots first. SYL [primary, read]

---

## 2. A repeatable process: idea to finished room

The order is my synthesis. Each step names its support.

1. **Lock movement and measure it.** Build a gym room; record jump height, distance, speeds and special combinations before production. LDD [secondary, read]
2. **Write the room's one sentence.** One core concept per stage (HAY [primary, read]); name the skill it tests (HOL3 [secondary, read]).
3. **Pick few ingredients.** Every element should interact with others in several ways; no single-purpose elements. YCG1 [primary, read]
4. **Sketch the beats**, not the art: teach, develop, twist, prove (HAY), with a rest between groups (SMI08). [primary, read]
5. **Block out roughly and play at once.** Discard weak ideas early. HAY [primary, read]. Yacht Club estimates spacing work at about 90% of level design; that is their estimate, not a measurement. YCG2 [primary, read]
6. **Mark the main line and the alternatives**: expected route, safer route, expert route. NPP-T [secondary, read]; ROPE [primary, read]
7. **Room review**: clarity, density, difficulty spikes, flexibility. YCG3 [primary, read]
8. **Silent playtest, then change, then retest.** Section 9.
9. **Rate and place the room** in the set. N++ rates each level on 8 difficulty steps plus a quality score of 0–2, re-rates after big changes, and plays columns repeatedly to remove spikes. NPP-B [primary, read]; NPP-T [secondary, read]
10. **Single-topic passes** over the whole set: health/resources, collectibles, out-of-bounds, speedrunner timing, background readability. YCG3, YCG4 [primary, read]
11. **Know when to stop.** Metanet found late tweaking had eroded the simplicity and restored older versions. NPP-T [secondary, read]. Keep old versions.

---

## 3. Ways to raise difficulty: distinct axes

Raise one or two axes at a time. The *list* is my synthesis; the sources support the items marked.

| # | Axis | How | Support |
|---|---|---|---|
| 1 | Execution margin | Smaller landing, wider gap, less safe space | HOL2 [secondary, read] |
| 2 | Timing window | Cycles, vanishing platforms, overlapping periods | HOL3 [secondary, read] |
| 3 | Chain length | More actions between rests | SMI08 [primary, read] |
| 4 | Rhythm | Irregular beat, changed density | SMI08 (hypothesis), SMI09 [primary, read] |
| 5 | Combination | Two known mechanics at once | HOL2 [secondary, read]; YCG2 [primary, read] |
| 6 | Interference | Something crosses a move already begun | HOL4 [secondary, read] |
| 7 | State carried in | Next move needs speed/height from the last | HOL4 [secondary, read] |
| 8 | Commitment | Cannot stop: ice, conveyor, chaser, short-lived safety | HOL4 [secondary, read]; TEIN [primary, read] |
| 9 | Route reading | Working out the path or anchor order | NPP-T [secondary, read]; ROPE [primary, read] |
| 10 | Resource limits | One dash per air time, scarce refills | YCG3 [primary, read]; DUST-A [secondary, read] |
| 11 | Penalty / checkpoint distance | Longer replay after death | SMB-W, CUE22 [primary, read] |
| 12 | Failure type | Loss of time/height versus death | ROPE [primary, read] |
| 13 | Direction | Upward jumps are harder than falling ones | ARA18 [primary, read] |
| 14 | Optional standard | Par time, no-reset collectible, perfect combo | SMB-W [primary, read]; DUST-A [secondary, read] |

Notes:
- **Chains multiply.** ARA18 models path success as the product of the single-jump probabilities, assuming independence. [primary, read] Arithmetic from that: five moves at 90% each give about 59%; ten give about 35%. Adding beats is a strong lever even when no beat gets harder.
- **Direction evidence.** Across 58 users and 2361 jumps, falling jumps were easiest (66–94% success) and jumps up to a higher platform hardest (22–55%). ARA18 [primary, read]. Its text defines the types inconsistently in one passage, and the result belongs to that game's controls. I read the types from the paper's own conclusion about which were hardest.
- **Bad ways to add difficulty**: hidden information. The hard part should be the jump, not finding the edge. YCG2 [primary, read]
- N++ levels are rarely made harder during tuning. NPP-B [primary, read]. Yacht Club also tends to start too hard and ease later. YCG3 [primary, read]

---

## 4. Teaching without text

1. First contact in a controlled, safe setting, then varied combinations. YCG2 [primary, read]
2. Make the first contact unavoidable: use geometry to block the unintended bypass. YCG2 [primary, read]
3. Let the new object dominate visually and show its behaviour before it matters. YCG2 [primary, read]
4. One new thing at a time; for ropes separate timing, length and re-anchoring. ROPE [primary, read]
5. An easy mirrored version of the final task at the spawn point works as a practice ground, with cheap retries. SMB-53 [secondary, read]. This is the critic's reading of the level, not a statement by the developers.
6. Do not use a mechanic only once, and do not let it overstay. YCG1 [primary, read]
7. Bring it back after a break in a new context. YCG2 [primary, read]
8. Use a weaker relative to foreshadow a later threat. YCG2 [primary, read]
9. Collectible trails can show the ideal arc or a hidden route. SMI08 [primary, read]. Reduce them later; Yacht Club removed nearly half of its gems late because they cluttered every screen. YCG3 [primary, read]
10. Advanced techniques belong on optional routes until the basics are known. ART [secondary, read]
11. Players bring habits from other games, so test for wrong expectations. FLH [primary, read]

**Teach test** [memory]: if the player clears the introduction by luck without using the idea, the room has not taught it. Make the first gate need the idea once, at low cost.

---

## 5. Optional collectibles and risk/reward

- N++ often puts less gold on the safer route and more on the harder one, so players set their own difficulty. NPP-T [secondary, read]
- Out-of-the-way gems act as difficulty modifiers. YCG3 [primary, read]
- Secret paths go a different direction from the main path and are harder to reach. Secret rooms are mostly one screen, so the dead end is obvious. YCG5 [primary, read]
- Decide what happens on death. In Specter, skulls persisted after death, which invited deliberate suicide grabs. The fix was layout (loop rooms with the skull at the end). A version where the skull returned on death was dropped as ambiguous. YCG3 [primary, read]
- The End Is Nigh made secret areas distinct from the main path to make replay rewarding. TEIN [primary, read]
- Fewer, more valuable items: 10 skulls per level, against 30 coins per level in the earlier campaign. YCG3 [primary, read]
- Warning: if only a perfect run pays out, finishing can feel hollow. DUST-A [secondary, read, one critic's view]
- Path of Pain is separate from the required route and has frequent checkpoints, so about 20–30 s is replayed. HK-K [secondary, read; journalist's estimate]

**Checklist** [memory]: visible from the main route; the price is visible before committing; uses the room's own idea one step further; the way back is defined; skipping it never blocks progress.

---

## 6. Pacing across a set of rooms

- Ramp then cool down, cyclically, at every scale: room, group of rooms, level. The end of a room is usually harder than its start. YCG2 [primary, read]
- Saw-tooth across chapters: rise to the chapter's end, dip at the start of the next. SHB [primary, read]
- N++ episodes are 5 levels, for example 3 easy, 1 easy-medium, 1 medium. NPP-B [primary, read]
- Special levels lose their effect if they are frequent; plain levels provide contrast. NPP-B [primary, read]; NPP-T [secondary, read]
- Vary the type of difficulty (patience, reflex, reading) as well as the amount. NPP-T [secondary, read]
- Keep the skill set and change the genre for freshness. HOL3 [secondary, read]
- Difficulty should not rise in a straight line. HOL2 [secondary, read]
- Give choice when players get stuck: N++ opens about 20 episodes at once. NPP-B [primary, read]
- A closing room should contain the set's mechanics together, usually just before the boss. YCG2 [primary, read]
- White Palace shows the cost of a jump in demand: the critic praises it but calls it jarring and poorly prepared by the rest of the game. HK-K [secondary, read]
- Specter reference size: about 26 regular rooms and 6 secret rooms per level, based on Mega Man's 25-room stages. YCG1 [primary, read]. One team's choice, not a rule.

---

## 7. Readability and fairness

- If a gap cannot be crossed it should not look crossable. YCG5 [primary, read]. LDD gives the same rule with a 3 m jump and a 3.15 m gap as the bad case. [secondary, read]
- No blind jumps: single-screen play is Metanet's answer. NPP-B [primary, read]
- Fast movement plus a camera that cannot keep up made parts of Dustforce frustrating. DUST-A [secondary, read]
- Pits that kill look different from safe drops: fade to black for death, gems for a safe fall. YCG3, YCG4 [primary, read]
- Contrast: an important red object was moved off a red background. YCG4 [primary, read]
- Nothing important cut off by the screen edge at entry; keep buffer at entrances, exits and checkpoints. YCG5, YCG2 [primary, read]
- Moving things: even spacing and steady frequency, so an opening always exists. YCG5 [primary, read]
- Consistent spacing inside a room lets the player stop measuring and look at the hazards. YCG5 [primary, read]
- Limit simultaneous choices; use a squint test (greyscale plus blur). BLE [primary, read]
- Avoid very low ceilings over jumps unless that is the challenge. AMZ [secondary, read]
- Thick collision lets the player recover from a mistimed jump. YCG5 [primary, read]
- Deterministic hazards: the same input gives the same result. TEIN [primary, read]

---

## 8. Metrics and safety margins

### What sources really say
- Specter Knight can clear up to 5 tiles. Normal challenge jumps ask for 3–4. Gaps of 5–6 are avoided as ambiguous. Impossible gaps are 7–8. YCG5 [primary, read]
- The same article gives Super Mario Bros. as roughly 4–10 tiles possible and 2–3 usually asked. YCG5 [their figures; not checked against the game]
- Challenge should come from enemies and hazards, not from jump-distance precision. YCG5 [primary, read]. This is a design choice for an action platformer; precision games choose otherwise.
- Avoid pixel-perfect jumps unless the game is built on them. AMZ [secondary, read]
- In momentum games the maximum depends on entry speed. N++ jump height depends on vertical velocity. NPP-T [secondary, read]

### Derived working bands
3–4 of 5 tiles is **60–80% of maximum**; 7–8 of 5 is **140–160%**. This is my arithmetic from **one** game.

| Gap as share of measured maximum *for the entry speed the room gives* | Use | Status |
|---|---|---|
| up to ~60% | teaching, travel | [memory], extends YCG5 |
| ~60–80% | normal challenge | derived from YCG5 |
| ~80–95% | deliberate precision, only after teaching, cheap retry | [memory] |
| ~95–135% | avoid: looks possible, may not be | derived from YCG5 |
| ~140% and up | clearly impossible | derived from YCG5 |

### Numbers with no real source
- **"Gaps should be 70/80/90% of the maximum jump."** Two searches found no authoritative source stating such a percentage. Present any figure as a house rule.
- **"The ideal success rate is X%."** No platformer source found. BRA25 mentions roughly 85% for *machine-learning models trained by gradient descent*. That is not a player target. [primary, read]
- **"Levels should last N seconds" / "N deaths per room is right."** None found. The 5–20 s rhythm lengths are generator settings (SMI09).

### Momentum and grapple rules [memory, inference]
- Measure reach per entry state: standing, running, after dash, after a swing released at the intended angle. One maximum is not enough.
- Specify each beat as *entry speed, exit speed, position window*. A beat that needs speed must be preceded by geometry that reliably gives it.
- Test the slow case. Give the under-speed player a recovery ledge or a second route (supported in spirit by SMI08's Sonic example and ROPE's graded failure).
- Check the over-speed case too: experts arrive faster than intended.
- For anchors, measure the range of release angles that still lands. That angular or time window is the real margin, not the distance.

---

## 9. Playtesting

### Running a session
- Design = hypothesis, playtest = experiment. Test early and often, iterate constantly. VAL09 [primary, read]
- Have a design goal for the session. What people do counts for more than what they say. VAL09 [primary, read]
- Observers stay silent: no hints or answers. VAL-G [secondary, read]. AMZ also says to give no hints. [secondary, read]
- An observer's presence can bias the player. VAL09, HOT [primary, read]. Record or watch from a distance.
- Ask questions **after** play. Think-aloud helps with "why" but disturbs play. VAL09 [primary, read]. Inference: avoid think-aloud in timing-heavy rooms.
- Nintendo's team distrusts questionnaires and watches faces. HAY [primary, read]
- Testers' problems are data; their proposed fixes usually are not instructions. VAL-G [secondary, read]
- Metanet warns that long experience destroys your sense of difficulty. [search snippet only] https://blog.playstation.com/?p=197623. Use fresh testers.

### Signals
| Signal | Likely meaning | First thing to try | Support |
|---|---|---|---|
| Deaths clustered on one spot, far above the rest | Spike or unfair element | Look at that spot, not the whole room | SHB [primary, read] |
| Long time, few deaths | Lost, not challenged | Route readability | HOT [primary, read] |
| Many deaths, falling over attempts | Learning works | Leave it | [memory] |
| Many deaths, same cause, no change | Rule not understood | Teach earlier, clearer cue | [memory] |
| No deaths, no progress | Stuck on understanding; telemetry misses it | Watch a person | HOT [primary, read] |
| Drop in unique players at a room | Quit point | Ease or move the room | SHB [primary, read] |
| Deaths at first contact | Introduction faulty | Check space around it (a low ceiling was the cause in one case) | HOT [primary, read] |
| Player blames the game | Fairness or readability | Check camera, contrast, hitbox | NPP-B supports the goal; diagnosis [memory] |
| Everyone skips the intended idea | Bypass exists | Block it, or accept it as an expert route | YCG2, YCG3 [primary, read] |

### What to log
- Deaths per start of the level gives a relative comparison between levels. SHB [primary, read]
- Death position, completion time, percentage of players who died, average deaths per player. HOT [primary, read]
- Averages hide extremes and lack context. VAL09 [primary, read]. Log median and worst case. [memory]
- For a momentum game also log entry speed at each death. [memory]

### Questions after the session [memory]
1. What was this room asking you to do?
2. What killed you most, and whose fault was it?
3. Where did you think you could go but could not?
4. When did you first see the exit and the collectible?
5. Did you feel fast or careful? Where did you lose your flow?
6. Which moment would you show a friend?

---

## 10. Common mistakes

1. Building before movement is fixed, then reworking. LDD [secondary, read]
2. Several ideas in one room. HAY [primary, read]
3. Raising several axes at once. HOL2 [secondary, read]
4. Almost-possible gaps. YCG5 [primary, read]
5. Difficulty from hidden information or camera. YCG2 [primary, read]; DUST-A [secondary, read]
6. Hard puzzle-like step at the end of a long gauntlet: retries are too expensive to experiment. SMB-53 [secondary, read]
7. New rope mechanic directly above a death pit. ROPE [primary, read]
8. Straight-line difficulty with no rest. HOL2 [secondary, read]; SMI08 [primary, read]
9. Too many special rooms or too many collectibles. NPP-B, YCG3 [primary, read]
10. Judging difficulty by yourself. VAL-F [secondary, read]
11. Explaining to the tester. VAL-G [secondary, read]
12. Relying only on telemetry. HOT [primary, read]
13. Mirrored sections that repeat the same action. AMZ [secondary, read]; YCG5 agrees on fully mirrored play. [primary, read]
14. Polishing until the idea disappears. NPP-T [secondary, read]
15. Moving elements that make a fast player wait. YCG4 [primary, read]

---

## 11. Where sources disagree

1. **Is penalty part of difficulty?** McMillen: yes, it multiplies. Critical-Gaming: no, the penalty does not change how hard the challenge is. SMB-W [primary, read] / SMB-C [secondary, read]. Practical answer: track them separately.
2. **Instant respawn.** Team Meat: essential. Critical-Gaming: it removes the pause needed to reflect and invites mindless repetition. SMB-P [primary, read] / SMB-C [secondary, read]. Cuerdo's experiment (N=72, one simple game, up to 15 minutes) found checkpoint respawn rated *lower* than permadeath for autonomy and curiosity, with no significant group difference in mastery or immersion. CUE22 [primary, read]. It is small and tested respawn **location**, not respawn **speed**, so it does not refute quick retries.
3. **Is medium difficulty best?** Brändle et al.: people preferred intermediate difficulty in all three games, including 115,032 Mario Maker levels, though very easy levels were liked too, and matching the expected difficulty mattered. Lomas et al.: easier was nearly always more engaging, in an educational number-line game. BRA25, LOM13 [primary, read]. Practical answer: signal difficulty honestly.
4. **Precise distance as challenge.** Yacht Club avoids it; fast-retry precision games build on it. YCG5, SMB-W [primary, read]
5. **Symmetry.** Amazon's writer says avoid; Yacht Club uses it to lower visual load but not for fully mirrored play; Todd sees it as a teaching clue. AMZ, SMB-53 [secondary, read]; YCG5 [primary, read]
6. **Escalation.** Ramp up is the default (YCG2 [primary, read]), but SMB-53 shows a case for breaking it, and HOL2 wants waves. [secondary, read]
7. **One idea or many?** Four-step rooms carry one concept (HAY). N++ relies on repetition across thousands of levels (NPP-T). They differ in scale more than in principle.
8. **Flow versus difficulty.** A 14-person preliminary study of 3D platformers saw flow ratings fall as difficulty rose in three of four setups; the authors call it very preliminary. FLOW24 [primary, read]. Do not cite it as proof.

---

## 12. Not opened, or limits

- White Palace wiki https://hollowknight.wiki/w/White_Palace?oldid=194321 : 403. Fandom https://hollowknight.fandom.com/wiki/White_Palace : 402. Twinfinite guide https://twinfinite.net/guides/white-palace-hollow-knight-guide-walkthrough/ : 403. White Palace evidence here is therefore **one Kotaku article**. No Team Cherry statement about its design was found. A page on ava.ead.domalberto.edu.br claims some; it looked unreliable and was not used.
- Destructoid Dustforce interview https://www.destructoid.com/?p=118792 : 403.
- GameDev.net Super Mario Bros. 3 lessons https://gamedev.net/tutorials/game-design/game-design-and-theory/super-mario-bros-3-level-design-lessons-part-1-r4682 : 403.
- Holleman's full book and the original Game Design Forum chapters: not read, only his four tutorials. His per-level statistics are not covered.
- N++ GDC talk video: not watched. Only a report, plus the overview at https://gdcvault.com/play/1023282/Empowering-the-Player-Level-Design [primary, read, overview only].
- Compton and Mateas 2006; Nicollet 2004: not opened.
- Wehbe et al. 2017, "Testing Incremental Difficulty Design in Platformer Games": seen only as a citation inside FLOW24. Directly relevant, worth finding.
- Flow theory (Csikszentmihalyi, Jenova Chen's thesis): not opened, search results only. No claim here rests on it.
- The compendium LDD was read only in part, and its blockout and playtest chapters were not reached.
- bugnet.io article on unjumpable gaps returned only an index page; not used.
- No video was watched.
