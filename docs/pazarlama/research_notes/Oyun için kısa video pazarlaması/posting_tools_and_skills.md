# Multi-platform posting tools for agents + agent skills for game/video marketing

Research date: 2026-12-21. Prices come from official pricing pages fetched on that date unless noted. Nothing was signed up for.

## A1. Which posting tool lets an agent (Claude Code) post a vertical video and caption to IG, X, Bluesky, TikTok, YT Shorts, Threads and Reddit?

### Takeaway
Postiz and Buffer are the two realistic picks. Both have an official MCP server plus a public API that Claude Code can use.
- **Postiz:** $29/mo for 5 channels or $39/mo for 10. It is the only cheap option that also lists Reddit. It has an official agent CLI/skill and can be self-hosted.
- **Buffer:** $5/channel/mo, about $35 for 7 channels. It has a free tier of 3 channels with 10 queued posts each, and its MCP works on the free plan too. Its platform list does not include Reddit.
- **Ayrshare:** strong API, but $149+/mo, which is overkill for a solo developer.
- **Metricool:** its free plan includes MCP, but the plan has no X and only 20 posts/mo. Its API needs the Advanced plan.

### Comparison table

| Tool | Platforms listed (relevant) | Reddit | Price for ~7 channels | Free tier | Agent access |
|---|---|---|---|---|---|
| Postiz (cloud) | X, IG, FB, TikTok, YouTube, Threads, Reddit, Bluesky, Mastodon, LinkedIn, Pinterest, Discord… | Yes (listed) | Team $39/mo, 10 channels ($31/mo annual). Standard $29 covers only 5 | No; 7-day trial | Every plan includes the hosted MCP, the Postiz CLI, the public API and webhooks |
| Postiz (self-hosted) | Same codebase | Yes, but needs your own developer apps | Free (your server) | n/a | Same API/MCP on your instance. You must register your own TikTok/Meta/Google/Reddit apps (see gotchas) |
| Buffer | Bluesky, FB, IG, LinkedIn, Mastodon, Pinterest, Threads, TikTok, X, YouTube, GBP, Substack | No | Essentials $5/channel/mo → about $35/mo | Yes: 3 channels, 10 scheduled posts/channel | Public API on all tiers, free included. MCP at `https://mcp.buffer.com/mcp` on all plans. Claude Code listed as a client |
| Metricool | TikTok, YouTube, Threads, Bluesky, IG, FB, Pinterest, LinkedIn, Twitch…; X is a paid add-on | Not on the page | Starter ~$20–25/mo per brand tier | Yes: 1 brand, no LinkedIn/X, 20 posts/mo | MCP on Free. API (Zapier/Make) only on Advanced (~$53–67/mo) |
| Ayrshare | LinkedIn, IG, FB, TikTok, X, Pinterest, Bluesky, YouTube, Reddit (Threads not named on pricing page) | Yes | Premium $149/mo (1 profile, up to 14 accounts) | No; 28-day trial only on the $299 Launch plan | API on all plans. MCP server listed as new |
| Publer | (pricing page could not be fetched) | Unknown | Professional reportedly $5/account/mo; Business ~$10/account/mo (secondary sources) | Yes, but excludes X | API reportedly Business-only (secondary) |
| Typefully | Text-first (X, LinkedIn, Threads, Bluesky, Mastodon) | No | Business ~$18–20 per social set/mo (secondary) | Yes (1 set, 10 posts/mo, secondary) | API/MCP exists; sources conflict on whether Free includes it |

### Cited Findings
- **Postiz pricing:** Standard $29 (5 channels), Team $39 (10), Pro $49 (30), Ultimate $99 (100); annual $23/$31/$39/$79. No permanent free plan, 7-day trial. Plans are unlimited posts. — [Postiz pricing](https://postiz.com/pricing)
- **Postiz agent access:** The pricing page says "Every Postiz plan includes the hosted MCP server, the Postiz CLI, the public API and webhooks". Listed platforms include TikTok, YouTube, Threads, Reddit, Bluesky. — [Postiz pricing](https://postiz.com/pricing)
- **Postiz public API:**
  - Base URL `https://api.postiz.com/public/v1`, API key sent in the `Authorization` header.
  - `POST /upload` (multipart media) and `POST /posts` (type `now`/`schedule`, per-platform `settings`).
  - The doc covers 32 platforms.
  - Rate limit is 100 create-post requests/hour on cloud and 90 self-hosted (changeable via `API_LIMIT`). `/posts` bodies are capped at 50 MB, so upload media first.
  - SDK `@postiz/node` and an n8n node. — [Postiz public API docs](https://docs.postiz.com/public-api)
- **Postiz MCP:** Runs inside the Postiz backend at `/mcp` (Bearer), `/mcp/:apiKey`, or `/mcp-oauth`. The setup page covers Claude Code. The API key is under Settings > Developers > Public API. — [Postiz MCP docs](https://docs.postiz.com/mcp/introduction) (via search snippet)
- **Postiz agent CLI/skill:** The official `gitroomhq/postiz-agent` CLI is installed as a skill with `npx skills add gitroomhq/postiz-agent`, configured with `POSTIZ_API_KEY`, and returns JSON. — [postiz.com/agent](https://postiz.com/agent), [GitHub postiz-agent](https://github.com/gitroomhq/postiz-agent)
- **Lookalikes to avoid:** A PyPI `postiz-agent` package by a different author and a community `antoniolg/postiz-mcp` both exist. Don't mix them up with the official tools. — [PyPI](https://pypi.org/project/postiz-agent/), [lobehub](https://lobehub.com/mcp/antoniolg-postiz-mcp)
- **Buffer pricing:**
  - Free: 3 channels, 10 scheduled posts/channel, 1 user.
  - Essentials: $5/channel/mo ($60/yr).
  - Team: $10/channel/mo.
  - 14-day trial.
  - Platforms: Bluesky, FB, GBP, IG, LinkedIn, Mastodon, Pinterest, Substack, Threads, TikTok, X, YouTube. No Reddit.
  - Public API on all tiers including Free (5 API keys). — [Buffer pricing](https://buffer.com/pricing)
- **Buffer MCP:**
  - Included on every plan including Free; it shares rate limits with the API.
  - It can save drafts, schedule, queue or publish immediately.
  - It can upload images and video from chat.
  - Claude Code is a listed client. Endpoint `https://mcp.buffer.com/mcp`.
  - The page does not explicitly confirm TikTok/Shorts video via the API. — [Buffer MCP](https://buffer.com/mcp)
- **Metricool:**
  - Free: 1 brand, no LinkedIn/X, 20 posts/mo, includes the Metricool MCP.
  - Starter from $20 (annual) / $25 (monthly).
  - Advanced from $53 / $67 includes the "Metricool API (Zapier, Make)".
  - Reddit not found on the page. — [Metricool pricing](https://metricool.com/pricing/)
- **Ayrshare:** Premium $149/mo, Launch $299, Business $599. API on all plans, plus an MCP server. Names TikTok, YouTube, Bluesky, Reddit; Threads not named on the pricing page. — [Ayrshare pricing](https://www.ayrshare.com/pricing/)
- **Publer and Typefully (secondary sources only):**
  - Publer requires the Business plan for API.
  - Typefully's free API access is disputed between sources.
  - One outlet reports Stan acquired Typefully on 2026-11-10 (single source). — [publora](https://publora.com/buffer-alternatives), [justpricing](https://justpricing.com/typefully-pricing), [futuretweets](https://futuretweets.com/typefully-stan-acquisition-x-link-fee-2026/)

### Inferences
- **Recommendation for a solo developer with ~7 channels including Reddit:** Postiz Team cloud at $39/mo, using the official postiz-agent skill or the MCP.
  - Cloud matters because Postiz's own TikTok/Google/Meta apps are presumably already approved/audited. That beats self-hosting, where you must get your own apps audited.
  - This is inferred: I did not confirm Postiz's TikTok audit status.
- **If Reddit is dropped:** Buffer is cheaper (about $35/mo for 7 channels) and has a free tier to test MCP posting first. Reddit posting is better done manually anyway (see gotchas).
- **Typefully:** text-first, not suited to video.

### Gaps
- **Posty, Postemi, Chime, So-me Studio:** not researched (ran out of the tool-call budget). No data.
- **Publer:** official pricing page failed (redirect loop), so its figures are unverified.
- **Per-tool video size/length limits:** not found on the fetched pages. Buffer says platform limits apply.
- **Postiz cloud TikTok mode:** whether it posts publicly (audited app) or SELF_ONLY is unverified.

## A2. Platform gotchas (TikTok, Reddit, Instagram, YouTube)

### Takeaway
- **TikTok:** unaudited API apps can post only SELF_ONLY (private). This mainly hurts self-hosted Postiz.
- **Reddit:** closed self-service API access in Nov 2025, so new apps need manual approval.
- **YouTube:** an upload costs 1,600 quota units out of the default 10,000/day per Google Cloud project, about 6 uploads/day. That is fine for one creator.

### Cited Findings
- **TikTok, two modes in Postiz:**
  - "Post directly" publishes the video.
  - "Upload without posting" sends it to the TikTok app inbox, and the owner must finish within 24h or it is discarded.
- **TikTok, unaudited apps:**
  - Posts are forced to SELF_ONLY privacy.
  - At most 5 users can post per 24h, and those accounts must be private.
  - All privacy levels become available after TikTok's audit. — [Postiz TikTok docs](https://docs.postiz.com/providers/tiktok)
- **YouTube:** `videos.insert` costs 1,600 units. Default quota is 10,000 units/day per project, reset at midnight PT. More quota needs a compliance audit. — [Google quota calculator](https://developers.google.com/youtube/v3/determine_quota_cost), [Quota and Compliance Audits](https://developers.google.com/youtube/data/guides/quota_and_compliance_audits)
- **Reddit:** The Responsible Builder Policy (r/redditdev, Nov 2025) requires approval for new OAuth tokens. The target turnaround is about 7 days, and approval is not guaranteed; rejections have been reported. — [r/redditdev thread mirror](https://r.datuan.dev/r/redditdev/s/gquSJqMgrM), [redditapis.com](https://www.redditapis.com/reddit-responsible-builder-policy), [Postpone blog (competitor, treat cautiously)](https://www.postpone.app/blog/reddit-automation-crackdown)
- **X API cost:** Publer excludes X from its free plan, citing X API cost. — [publora](https://publora.com/buffer-alternatives)

### Inferences
- **Reddit:** posting via a hosted tool (Postiz/Ayrshare) avoids needing your own Reddit app approval. Subreddit self-promotion rules still apply, so drafting with an agent and posting by hand is safer.
- **Self-hosted Postiz:** needs your own TikTok developer app audit before public posts. Before the audit, use inbox/draft mode and publish from the phone.

### Gaps
- **Instagram:** not verified that the Graph API needs a Business/Creator account linked to a Facebook Page. Buffer notes Instagram personal profiles get reminder-style publishing only ([Buffer pricing](https://buffer.com/pricing)).
- **Reddit:** the exact self-promotion "10% rule" text was not fetched.

## B. Existing agent skills for game marketing and video creation

### Takeaway
Game-specific skills exist; the best match is **manalens/game-marketing-skills**, MIT licensed with 21 skills including `short-video`, `reddit-post`, `social-post`, `trailer-plan` and `devlog-from-git`. All of them only draft and never post. Combine it with an ffmpeg skill (e.g. kajisho5/ffmpeg-skill) or the Remotion skills for editing, and Postiz/Buffer MCP for publishing. Anthropic's Marketing plugin is generic B2B, with nothing on video or games.

### Cited Findings
- **manalens/game-marketing-skills (21 skills):**
  - Notable skills:
    - `short-video`: writes Shorts/TikTok scripts and cuts vertical, square, widescreen and GIF files.
    - `devlog-from-git`: finds story ideas in commits.
    - `reddit-post`: rule-aware subreddit calendar.
    - `social-post`: X, Bluesky and Threads posts with alt text.
    - `trailer-plan`: from hook and shot list to export check.
    - `wishlist-analysis` and `marketing-retro`: wishlist lift.
    - `tracking-plan`: covers Unity.
    - Also `steam-page-review`, `steam-capsules`, `creator-outreach`, `press-outreach` and `launch-timeline`.
  - Per the README they "only draft: they never post, upload or email for you".
  - MIT license, 6 stars, 40 commits (young project).
  - Install: `npx skills add manalens/game-marketing-skills` or `/plugin marketplace add manalens/game-marketing-skills` → `/plugin install game-marketing@game-marketing-skills`. — [GitHub](https://github.com/manalens/game-marketing-skills)
- **Other game skills:**
  - **Vinyxsoftware/steam-release-skill:** Steamworks deadlines, store page, wishlists, Next Fest; Godot-oriented export. — [GitHub](https://github.com/Vinyxsoftware/steam-release-skill)
  - **m4bwav/marketwright:** Claude Code plugin with launch plans, Steam page lint, trailer cut lists, "where to post" with sourced numbers, and an ethics check. — [GitHub](https://github.com/m4bwav/marketwright)
  - **rhino-ty/indie-game-design:** includes an indie marketing reference. — [GitHub](https://github.com/rhino-ty/indie-game-design)
  - These descriptions come from search snippets; I did not open the repos.
- **Video editing skills:**
  - **kajisho5/ffmpeg-skill:**
    - A local FFmpeg skill: probe, cut, fit, export, check.
    - The README shows a 1080x1920, 30fps, ~60s output with karaoke-style animated captions.
    - `caption.py --transcribe` needs a separate speech engine.
    - A third-party listing says ~1,967 stars, unverified. — [README](https://raw.githubusercontent.com/kajisho5/ffmpeg-skill/main/README.md)
  - **Ghost Editor (kurbaitaev/ghost-editor):** transcribe, then Claude scores clips, the human approves, and Remotion renders vertical video with captions.
  - **affaan-m/ecc `video-editing`:** FFmpeg + Remotion pipeline.
  - **Kapwing shorts-editor:** uses Whisper.
  - Sources for these three: [Kapwing article](https://www.kapwing.com/resources/how-to-edit-videos-with-claude-code-free-ai-video-editing-skill/), [claudeskills.info ecc video-editing](https://claudeskills.info/skills/affaan-m/ecc/video-editing/) (via search summary)
- **Anthropic knowledge-work-plugins / marketing:**
  - Commands: `/draft-content`, `/campaign-plan`, `/brand-review`, `/competitive-brief`, `/performance-report`, `/seo-audit`, `/email-sequence`.
  - Skills: content-creation, campaign-planning, brand-voice, competitive-analysis, performance-analytics.
  - No video or game content. — [GitHub](https://github.com/anthropics/knowledge-work-plugins/tree/main/marketing)
- **"Social Media Skills" (106 skills by Frank Heijdenrijk):** No source found. Search instead surfaced "Social Media Skills" by Charlie Hills: 17 skills, MIT, `/plugin marketplace add charlie947/social-media-skills`. — [postfa.st](https://postfa.st/blog/claude-skills-for-social-media), [everydev](https://www.everydev.ai/tools/social-media-skills)
- **Already installed in this environment:** Remotion skills (`remotion:*`), `motion-reel`, `tweenkit:kinetic-cut-video` and `skill-creator`. These are from the session's skill list, not the web.

### Inferences
- **Proposed pipeline:**
  1. Idea and script: manalens `short-video` and `devlog-from-git`.
  2. Capture: Unity `capture_game_view` / Recorder, done by the project itself.
  3. Voice-over request to the human.
  4. Edit: an ffmpeg skill, or Remotion for captions and motion.
  5. Publish: Postiz or Buffer MCP.
- **Custom skill:** a custom orchestrating skill (via `skill-creator`) mainly needs to glue these steps and add the human hand-off points. No found skill does the end-to-end flow.

### Gaps
- **Heijdenrijk 106-skill plugin:** could not be found or verified.
- **Quality of the game skills:** not hands-on tested. The manalens repo is very new (6 stars).
- **Skill marketplaces:** skillsmp and the official Anthropic plugin directory were not searched directly.
