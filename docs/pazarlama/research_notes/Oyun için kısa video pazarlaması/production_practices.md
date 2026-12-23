# Production best practices for short-form vertical game marketing videos (TikTok, Shorts, Reels, X, Bluesky, Threads), 2025–2026

Research date: 2026-12-21. Most numeric "best practice" figures online come from vendor and marketing blogs, not platform data. Official pages are marked **[official]**. Wherever sources disagree, that is noted.

## Platform specs: resolution, aspect ratio, length, file size, codec, safe zones

### Takeaway
A single master works on all six platforms: **1080×1920, 9:16, MP4 (H.264 + AAC), 30 or 60 fps, ≤60 s (ideally 15–40 s), ≤~250 MB**. Keep text inside a centre "safe box": roughly **top 14%, bottom 35%, sides 6%** are UI-covered on Reels, and TikTok's ad template has similar margins. If a cut runs over 2:20, X free accounts will reject it. Over 3:00, it stops being a YouTube Short.

### Cited Findings
- **TikTok:** 1080×1920 at 9:16 is the consensus recommendation. TikTok accepts very low resolutions, down to 144p. — [Shopify](https://www.shopify.com/blog/tiktok-video-size); [Kapwing](https://kapwing.com/resources/the-best-tiktok-video-size-guide-for-2022/)
- **TikTok length:** 10 min when recording in-app, up to 60 min when uploading. Ayrshare's API docs give a 600 s (10 min) maximum for API posts. — [postfa.st](https://postfa.st/sizes/tiktok/video); [Ayrshare media guidelines](https://ayrshare.com/docs/media-guidelines/tiktok)
- **TikTok file size:** up to 10 GB via TikTok Studio on desktop, about 287 MB on iOS and about 72 MB on Android (in-app). postfa.st notes these in-app numbers aren't on an official TikTok page. — [Hopper HQ](https://www.hopperhq.com/blog/tiktok-dimensions/); [postfa.st](https://postfa.st/sizes/tiktok/video)
- **TikTok safe zone:** TikTok publishes no official pixel safe zone for organic posts. Its In-Feed ad template (720×1280) uses margins of 160 px top, 440 px bottom and 80 px per side. Scaled to 1080×1920 that is about 240 px top, 660 px bottom and 120 px per side. A common creator rule is to keep text in the middle ~70% of the frame. — [postfa.st](https://postfa.st/sizes/tiktok/video); [Kapwing](https://kapwing.com/resources/the-best-tiktok-video-size-guide-for-2022/)
- **YouTube Shorts [official]:** Shorts can be up to 3 minutes when uploaded through the YouTube app or Studio. Since 15 Oct 2024, any square or vertical upload of 3 minutes or less is classified as a Short. — [YouTube Help: Understand three-minute Shorts](https://support.google.com/youtube/answer/15424877?hl=en)
- **Shorts minimum length:** one guide claims ≥15 s, another says there is no minimum. The official pages state no minimum. — [Descript](https://www.descript.com/blog/article/how-long-can-youtube-shorts-be); [Kapwing](https://kapwing.com/resources/youtube-shorts-is-making-a-huge-change-to-its-maximum-video-length-and-it-will-affect-creators)
- **Instagram Reels:** native size is 1080×1920 at 9:16. The profile grid moved to a 3:4 crop (1080×1440) in Jan 2025, and the feed shows a 4:5 crop. Reels are reported to accept up to 15–20 min, but Reels **over 3 min are reportedly not recommended to non-followers**. Sources conflict on these points. — [postfa.st Reels](https://postfa.st/sizes/instagram/reels/2025); [Influencer Marketing Hub](https://influencermarketinghub.com/instagram-video-size/); [Hootsuite](https://blog.hootsuite.com/instagram-reel-size)
- **Reels safe zone:** sources cite Meta's guidance as margins of 14% top, 35% bottom and 6% each side. An equivalent framing is a centred 1080×1420 safe area. — [postsyncer](https://postsyncer.com/tips/instagram-reels-size-and-safe-areas); [ContentStudio](https://contentstudio.io/blog/instagram-reel-size)
- **X:** free accounts can post videos up to **140 s (2:20)**. Buffer lists a 512 MB upload limit; its table also lists up to 1 GB. — [Buffer support](https://support.buffer.com/article/616-uploading-and-sharing-links-to-videos)
- **Bluesky:** a 3-min limit arrived in early 2025 ([MacRumors, 2025-03-11](https://www.macrumors.com/2025/03/11/bluesky-extends-video-limit-latest-app-update/)). It was later raised to **10 min and 300 MB**, reported Aug 2026 ([Engadget](https://engadget.com/2244638/bluesky-now-supports-10-minute-videos-larger-file-sizes/); [Android Headlines](https://www.androidheadlines.com/2026/08/blueskys-new-10-minute-video-limit-is-a-direct-shot-at-tiktok.html)). Buffer's older doc still says 100 MB.
- **Threads:** videos are capped at **5 minutes**. — [Kapwing Threads video guide](https://www.kapwing.com/resources/threads-video/)

### Inferences
- The common denominator is 1080×1920, H.264 High profile, AAC 48 kHz stereo, 30/60 fps, ≤60 s and ≤250 MB. That fits every platform, including Android in-app limits if the user posts from a phone, and scheduler and API paths.
- Recommended text safe box on a 1080×1920 canvas: **x 120–960, y 270–1250**. This satisfies both the TikTok ad template and Meta's 14/35/6% margins. Keep captions and CTA above y≈1250, because the bottom third is covered by caption, username and music bar.
- Keep each cut ≤2:20 if it also goes to X. In practice game shorts should be ≤60 s anyway (see next section).

### Gaps
- I found no official TikTok or YouTube codec/bitrate page this session. Bitrate guidance (e.g. ~8–15 Mbps for 1080p30 H.264) is general practice, not sourced here.
- The official YouTube Shorts safe-zone overlay and the TikTok Help Center length/file-size page were not fetched; TikTok's support URL redirected to an empty page.
- I did not verify official Shorts upload file-size limits. A single third-party "10 MB" claim is almost certainly wrong and should be ignored.

## Hook, length, looping, pacing, on-screen text and captions, muted viewing

### Takeaway
Every source agrees on the hook: **show the most striking gameplay moment within the first second**, with a short text hook on screen. Aim for **15–40 s**, a seamless loop, fast cuts, burned-in captions for any speech, and a big CTA held ~3 s at the end. Plan for a large share of viewers watching muted, but the much-cited 85% figure is old.

### Cited Findings
- Games have "1 second to hook people". Make the shortest version possible, because watch time and completed views matter. A "seamless satisfying loop" helps because loops count as extra views. — [How To Market A Game, Tsundere Studio case](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)
- Hook types that worked: a challenge or question ("can YOU beat this"), a joke with a quick punchline, or a strong aesthetic. Niche references beat broad appeal. — [How To Market A Game](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)
- CTA: make it "BIG" and clear and keep it on screen for ~3 s (e.g. "Wishlist on Steam"), plus "link in bio". Steam UTM links in the bio tracked only ~10% of traffic. — [How To Market A Game](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)
- A viewer decides within about a second whether to keep watching, and the footage must read without a caption. Menus, dialogue, tutorials and cutscenes underperform. Physics failures, emergent chaos and satisfying loops perform best. Suggested length is 15–40 s. — [bugnet.io](https://bugnet.io/blog/tiktok-marketing-for-indie-games); [presskit.gg](https://presskit.gg/field-guides/tiktok-indie-game-marketing)
- Pacing evidence: one indie dev re-edited a video that had 10k views using **faster, more dynamic clips** and it later reached **7M views**. Their structure is a catchy question or description at the top, then the video, then a CTA at the bottom, kept short. Their trailer video got about 1M views overnight and +1.5k/+3.5k/+2.5k wishlists over 3 days, for about 23k total. — [Game Developer, The Matriarch](https://www.gamedeveloper.com/game-platforms/from-400-to-20-000-wishlists-with-1-video-how-tiktok-can-make-your-game-go-viral)
- Watch time and completion rate are widely reported as the strongest TikTok ranking signals. A new video is first shown to a small test audience. TikTok does not publish its weights. — [Hootsuite](https://blog.hootsuite.com/tiktok-algorithm/); [Sendible](https://www.sendible.com/insights/how-does-tiktok-algorithm-work)
- Completion benchmarks from creator blogs, **unverified**: ≥80% for videos under 15 s and ≥60% for 15–30 s. The "71% decide within 3 s" stat could not be traced to a primary study. — [Opus/Hootsuite summaries](https://www.opus.pro/blog/tiktok-analytics-metrics-growth)
- Muted viewing: older studies report 85% of Facebook videos watched without sound (Meta) and 92% of mobile video viewed with sound off (Verizon/Publicis, pre-2024). More recent data: about 60% of 18–24-year-olds use captions always or often, and 42% of US viewers prefer captions even when the audio is fine (XR Extreme Reach). — [Digiday](https://digiday.com/sponsored/75-percent-of-people-watch-mobile-videos-on-mute/); [TV Tech](https://www.tvtechnology.com/insights/analysis/study-nearly-half-of-americans-always-or-often-watch-video-with-captions); [Kapwing subtitle stats](https://kapwing.com/resources/subtitle-statistics)

### Inferences
These are pipeline rules derived from the findings above, not measured values:
- **0–1 s:** the most dramatic gameplay frame, such as a big grapple swing, a near-death save or a chain of moves, with no logo, menu or fade-in. Put a 3–7 word hook text in the upper safe area.
- **Length:** 15–30 s by default, ≤45 s for "devlog/how it works" types.
- **Loop:** match the last frame to the first frame, or cut mid-motion so the restart looks continuous.
- **Pacing:** in the absence of source data, cut or visual change every ~1.5–3 s as a heuristic. Use speed ramps on big moves.
- **Captions:** burned-in, word-by-word or short phrases of 1–4 words. Use ~60–90 px bold sans with a thick stroke or box on 1080-wide video (heuristic, not sourced). Place them in the middle band, around y 900–1250.
- **CTA:** the final ~3 s, inside the safe box, e.g. "Wishlist on Steam" plus a pinned comment or bio link.
- **Silent test:** the video must work fully on mute, because the hook and payoff are carried visually and in text.

### Gaps
- I found no rigorous 2025–2026 platform study on sound-off rates for TikTok, Shorts or Reels specifically.
- I found no sourced data on optimal cut frequency or caption font size. The numbers above are heuristics and should be A/B tested from the user's own analytics.

## Voiceover vs no voiceover vs text-only; AI voice disclosure

### Takeaway
For indie game clips, the evidence is anecdotal but points to text and TTS-style or raw "homemade" voice over gameplay beating polished production. **YouTube** does not require disclosure for a generic AI narrator, and cloning your own voice is explicitly exempt. **TikTok** requires labels for *realistic* AI audio, video or images, especially anything depicting real people. A generic narrator over a stylised 2D game is low-risk, but turning on the label is cheap insurance.

### Cited Findings
- Tsundere Studio found TTS over screen recordings worked well, phone-filmed monitor footage was a preferred style, and higher production value reportedly performed worse. — [How To Market A Game](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)
- **YouTube [official]:** creators must disclose realistic AI-generated or altered content via the "AI use" setting during upload. No disclosure is needed for non-realistic content (e.g. animation or fantasy), production assistance (AI help with script, title or thumbnail), caption creation, voice/audio repair, or **cloning one's own voice for voice-overs or dubs**. Disclosure does not limit reach or monetisation. Repeat non-disclosure can lead to labels, removal or YPP suspension. — [YouTube Help: Disclosing altered or synthetic content](https://support.google.com/youtube/answer/14328491)
- **TikTok:** creators must label AI-generated content that contains realistic images, audio or video. TikTok can also auto-label content, for example via C2PA metadata, and creators can't remove an auto-label. A Hootsuite summary says generic TTS voiceovers don't require disclosure but voice cloning of a real person does; this is a third-party reading, not TikTok's wording. TikTok ads need the "This ad contains AI-generated content" toggle. — [TikTok newsroom](https://newsroom.tiktok.com/new-labels-for-disclosing-ai-generated-content?lang=en); [Hootsuite](https://blog.hootsuite.com/ai-disclosure-policy-for-tiktok/); [TikTok transparency](https://www.tiktok.com/transparency/en/supporting-responsible-transparent-ai-generated-content/)

### Inferences
- The pipeline should support three audio modes: (a) text-only plus music or game SFX as the default, which is mute-safe; (b) the dev's own voice for devlog-type videos, which adds authenticity; (c) AI TTS or ElevenLabs, with the AI-content label set on TikTok. On YouTube, set "AI use" only if the voice impersonates a real person.
- Game SFX and the game's own soundtrack should stay audible under text-only cuts, because grapple and impact sounds carry the "feel".

### Gaps
- I couldn't fetch TikTok's current help page on AI-generated content (it redirected to an empty page), so I could not quote exact 2026 wording on TTS.
- I found no controlled comparison of VO vs text-only performance for game clips.

## Music: trending sounds vs licensed/royalty-free; schedulers/APIs; safe sources

### Takeaway
A game studio posting promotional content counts as **commercial content**, which means only TikTok's **Commercial Music Library** is cleared. The general trending library is a copyright risk even on a personal account. The safest music for an indie dev is **the game's own soundtrack**, which they own outright. Next safest is a licence that whitelists channels, such as Epidemic Sound or Uppbeat, or the YouTube Audio Library. When posting through a scheduler or API, audio is usually baked into the file; adding a TikTok CML track via the API is possible only if the tool supports `music_sound_id`.

### Cited Findings
- Business accounts see only the Commercial Music Library (CML). TikTok says General Music Library songs are not pre-cleared for commercial content, defined as any content posted by a brand. Promoting a business with the general library from a personal account still risks infringement. Creative Center lets you filter trending songs as "Approved for business use". — [TikTok Ads blog: Commercial Music Library](https://ads.tiktok.com/business/en-US/blog/audio-library-royalty-free-music); [Soundstripe](https://www.soundstripe.com/blogs/tiktok-music-licensing-rules); [Uppbeat](https://uppbeat.io/blog/royalty-free-and-copyright-free-music/can-brands-use-trending-sounds-on-tiktok-and-instagram)
- Contrast: in Tsundere Studio's older 2022 advice, trending songs help reach even when muted in the editor. This predates or ignores the commercial rules and is risky for a brand account. — [How To Market A Game](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)
- **TikTok Content Posting API [official dev docs]** supports adding a CML track to a direct post via a song clip ID (music sound ID), with a "get popular tracks" endpoint that includes 30-day ranking. Bundle.social documents this for scheduled posts and warns that drafts don't preserve the audio mix. Publer's older help says direct posts can't add sounds, which is likely outdated. — [TikTok for Developers: add music](https://developers.tiktok.com/doc/content-posting-api-add-music); [popular tracks](https://developers.tiktok.com/doc/content-posting-api-reference-get-popular-tracks); [bundle.social](https://info.bundle.social/api-reference/platforms/tiktok-music.md); [Publer](https://help.publer.com/en/article/s29pnx)
- **YouTube Audio Library** is free with no rev share. Some tracks require attribution under CC terms, and the library is heavily reused. **Epidemic Sound** clears Content ID for videos uploaded during an active subscription, and those stay cleared forever. One reviewer says game use starts on a business plan from about $1,200/yr (single source). **Uppbeat** offers 10k+ tracks marketed as claim-safe. **Pixabay Music** is free for commercial use. Royalty-free licences are often written for video, not games, so check scope. Some "royalty-free" tracks still trigger Content ID. — [vidIQ](https://www.vidiq.com/blog/post/royalty-free-music-youtube-audio-library); [Epidemic Sound](https://www.epidemicsound.com/blog/music-licensing-for-youtube/); [Uppbeat](https://uppbeat.io/blog/music/gaming-music-for-creators); [photutorial](https://photutorial.com/royalty-free-game-music/); [Buffer](https://buffer.com/resources/background-music-video)

### Inferences
- Pipeline default: use the game's own music and SFX, baked into the exported MP4. This is mute-safe, claim-free and consistent across all six platforms. If the soundtrack was composed by a third party, confirm the licence covers marketing use and keep the composer's Content ID registration in mind.
- Optional: in-app, the user can add a trending CML sound at low volume on TikTok, or a Meta sound on Reels, just before posting. A scheduler can't do this unless it supports TikTok's music API.

### Gaps
- I did not fetch Meta's Sound Collection or Instagram's licensing rules for business accounts.
- I could not confirm Epidemic's current price.

## Framing gameplay for 9:16 from a 16:9 game

### Takeaway
Cropping a 16:9 capture to 9:16 keeps only ~32% of the width, and letterboxing uses only ~56% of the height. The best option for a game you own is to **render natively in vertical**: a portrait camera or capture resolution, ideally with HUD re-layout. Otherwise, use a keyframed crop that follows the player, since AI auto-reframe tracks faces, not game characters. Use a stacked split (gameplay ~60% / secondary ~40%) only when needed.

### Cited Findings
- A 9:16 crop keeps only the matching width and cuts the sides. Full-frame crops suit phones better than a blurred background. With black bars, a letterboxed 16:9 uses only ~56% of the phone's height. — [clip.dor.gg](https://clip.dor.gg/en/blog/record-game-vertical-shorts)
- AI auto-reframe tracks faces and people and fails on non-face subjects, so faceless gameplay needs manual keyframing or a centre crop. Manual keyframing takes ~15–30 min per 60 s clip. Auto-trackers can lag on fast pans. — [ClipSpeed](https://www.clipspeed.ai/blog/vertical-video-editing-guide.html); [CapCut](https://www.capcut.com/create/capcut-auto-reframing-16-9-to-9-16-video)
- A common split is gameplay on top (~60%) and facecam or secondary content below (~40%). Splitting shrinks each part, so use it sparingly. Set the canvas to 1080×1920 first, and check that the HUD and key UI stay inside the crop over the whole clip. — [ClipSpeed](https://www.clipspeed.ai/blog/vertical-video-editing-guide.html); [shortgenius](https://shortgenius.com/blog/how-to-convert-horizontal-video-to-vertical)

### Inferences
These apply to Rock The Game:
- Because the developer controls the engine, the strongest option is a **dedicated vertical capture mode**: a portrait render target (e.g. 1080×1920), with the camera following the player and an adjusted ortho size so vertical swings stay in frame. This avoids crop loss and gives native-resolution pixels.
- If capture stays at 16:9, follow the player position (known from the game) for the crop instead of using AI auto-reframe. A recorded player-position track could drive the crop keyframes automatically.
- Vertical traversal such as grapple swings and wall climbs suits 9:16 naturally. Fast horizontal dashes will need a looser crop or a brief zoom-out.

### Gaps
- I found no source specific to 2D platformers or vertical camera modes in Unity. This is an engineering inference.

## Thumbnails/cover frames; originality and watermark rules

### Takeaway
On Shorts and TikTok the feed autoplays, so covers matter mainly on the profile grid and in search. Pick a **readable in-video frame** with the character centred and short text inside the **3:4 centre crop** used by the Instagram grid. Never cross-post with another platform's watermark, and post original content.

### Cited Findings
- **YouTube [official]:** creators can choose a frame from their Short as its thumbnail before and after upload, by tapping Edit on the thumbnail. Custom image upload for Shorts is reported for some creators (YouTube blog, YPP), but older help pages say it's not supported, so treat it as uncertain. — [YouTube Help: Create Shorts](https://support.google.com/youtube/answer/10343433?hl=en); [YouTube blog](https://blog.youtube/news-and-events/youtube-studio-custom-thumbnail-updates/); [vidIQ](https://vidiq.com/blog/post/youtube-shorts-custom-thumbnails/)
- The Instagram grid now crops covers to 3:4 (1080×1440) from the centre. — [Influencer Marketing Hub](https://influencermarketinghub.com/instagram-video-size/)
- Tsundere Studio found titles and thumbnails matter little on TikTok because users don't browse. — [How To Market A Game](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)
- **Instagram [official]:** originality rules have applied to Reels since 2024 and were extended to photos and carousels on 30 Apr 2026. Accounts that mostly repost others' content become ineligible for recommendations to non-followers. Mosseri says your own logo is fine, but Reels with other apps' logos or watermarks are not recommended. — [Instagram creators blog](https://creators.instagram.com/blog/rewarding-original-creators-on-instagram); [Tubefilter 2026-04-30](https://tubefilter.com/2026/04/30/instagram-removes-algorithm-recommendations-repost-content-aggregator); [Social Media Today](https://www.socialmediatoday.com/news/instagram-clarifies-including-your-own-logo-on-a-reel-is-ok/730852/)
- Cross-posting the same vertical cut to TikTok, Reels and Shorts is standard indie advice, since each algorithm evaluates the video separately. Remove TikTok watermarks first (the reach claim is unverified for TikTok, but Instagram confirms it). — [findclout](https://findclout.com/blog/how-to-market-an-indie-game-on-tiktok); [Tubefilter 2021](https://www.tubefilter.com/2021/02/10/instagram-reels-with-tiktok-watermark-less-discoverable/amp/)

### Inferences
- Export the clean master from the editor, never downloaded from TikTok, and post that same file everywhere. This is compatible with a multi-platform scheduler.
- Cover frame rule: pick a frame inside 1080×1440 centred at y 240–1680, with the player visible and a ≤4-word title. Keep text away from the bottom 35%.
- A small game logo or wordmark is allowed (it's "your own logo") and helps brand recall.

### Gaps
- I found no official TikTok cover-frame spec, and no data showing that cover choice affects short-form reach.
