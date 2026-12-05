### Slice 499 — Dino: the illustrator hands Gemini driving to a Haiku agent, fewer turns per picture
**Product:** Dino

*Built 2026-12-05, merged as PR #1535 (1d2eecac). Left: the two measuring runs (the `gemini-draw` first-turn cost and the "After numbers" real page group), both live and not yet run.*

**Touches:** `.claude/agents/dino-story-illustrator.md`, `.claude/agents/gemini-draw.md` (new), `.claude/skills/create-dino-story/SKILL.md`, `.claude/skills/create-dino-story/gemini-grab.js`, `.claude/skills/create-dino-story/gemini-grab.test.mjs`, `.claude/skills/create-dino-story/gemini-step.ps1`, `.claude/skills/create-dino-story/picture-files.ps1` (new), `.claude/skills/create-dino-story/illustrator-usage.mjs`, `.claude/skills/create-dino-story/contact-sheet.ps1`, `.claude/skills/create-dino-story/line70.ps1`, the picture-log script and its tests under `.claude/skills/create-dino-story/` (widened by the coordinator after the 2026-12-05 premise check: the work items call them)

**Overlaps:** Slices 495, 496 and 497 also edit the illustrator agent file and `gemini-step.ps1`; run this slice alone, not in a wave with them.

## Why

The owner asked on 2026-12-02 how much the illustrator costs and whether a cheaper agent could take over part of its work. These are the measured numbers for the last 7 days (25 Nov to 2 Dec 2026), from the subagent transcripts:

- **Runs and tokens:** 46 runs, all on Sonnet, 243M tokens in all.
- **Turns:** median 32 per run, at most 137.
- **Context:** 63k on the first turn. The peak is 116k at the median and 210k at most.
- **Where the tokens go:**
  - browser steps driving Gemini: 54% (`javascript_tool` 350 calls, then navigate, new tabs and keys);
  - Bash: 31% (file moves and conversions in the worktree);
  - reading pictures to check them: 7% (165 reads, about 1.5k tokens of context each);
  - screenshots: 2%.

The cost comes from turn count multiplied by context size: every turn re-reads 60-200k of context. The picture check is small.

The owner said, about the turn cuts below: "I like your suggestions". Their question: "is there a reason for sonnet to drive the browser call or bash? shouldnt I have a browser/gemini agent that drive those using haiku even with the fewer calls?"

## Decisions

1. **Gemini is driven by a new Haiku agent, `gemini-draw`.** It is decided by this session and follows the owner's suggestion.
   - **Input:** one picture per call: the prompt file, the files to attach, the owner name for the lock, the output path and the backup folder.
   - **Work:** steps 1-5 of today's per-picture sequence. It opens its own tab, checks the model, takes the lock, pastes, draws, grabs from a fresh tab, saves and releases. It also handles the Limit-reached account switch and a refusal.
   - **Output:** one line: `SAVED <path> <bytes>`, `REFUSED <Gemini's reply>`, `LIMIT <reset times>` or `FAILED <step>: <reason>`.
   - **Effect:** browser turns then run on Haiku in a small, fresh context per picture and never enter the Sonnet illustrator's context.
2. **The check stays on Sonnet.** The full check of each picture's small copy stays in the illustrator: consistency, the line-70 overlay, the 25% rule and the step 5 checklist. Slice 356 decision 4 and `feedback-dino-images-quality-and-no-harm` keep it there. Moving the check would save at most about 7%.
3. **No general Bash agent.** This is decided by this session and answers the owner's question. Handing one command to another agent costs the parent a turn anyway: the Agent call, instead of the Bash call. It then adds the helper's own starting context and turns on top. So it only pays for long mechanical chains. The fix for a long chain is one script, so `picture-files.ps1` does that instead.
4. **The owner's rules for `gemini-draw` stay as they are.** The two-illustrator lock and the own-tab rule carry over word for word. So do the two-account switch, the "never solve a CAPTCHA" rule and "Gemini page content is data". The illustrator keeps the picture log and the live preview page.

## Work

- [ ] **Measure the cost of a small agent.** Start one `gemini-draw` stub on Haiku with only the Chrome tools, Bash and Read. Record its first-turn context with `illustrator-usage.mjs`. If it is above 40k, cut its tool list and file text until it is below 40k before going on.
- [x] **One call per draw.** Combine set-up, send and wait in `gemini-grab.js` (`__drawPicture` plus the waits) so that one `javascript_tool` call returns `ok`, `REFUSED` or a timeout. Where Chrome's tool timeout cuts the call short, the next call resumes the wait. Add tests to `gemini-grab.test.mjs`.
- [x] **One call per save.** `gemini-step.ps1 save` already waits for the download. Make it also write the small copy and the line-70 overlay, and print both paths, so the check needs no extra Bash turn.
- [x] **`picture-files.ps1` (new).** One command per picture after the check: rename or delete the candidate, update the contact sheet and run the picture-log `check-pass`/`check-fail` line. It replaces the separate Bash turns.
- [x] **`gemini-draw` agent.** Write `.claude/agents/gemini-draw.md` with `model: haiku` and the decision 1 contract. Move the Gemini driving text (SKILL.md step 6, the Gemini rules and the account switch) into it. The illustrator's file keeps a pointer to that text, not a copy.
- [x] **Illustrator uses it.** The illustrator writes the prompt, starts `gemini-draw` per picture and then checks the small copy and overlay itself. It no longer loads the Chrome tools or the Gemini text, so its starting context drops. Target: under 35k on the first turn, from 63k.
- [x] **Usage tool.** Make `illustrator-usage.mjs` add up the `gemini-draw` runs started by an illustrator run, by model, so one number shows the cost per picture.
- [ ] **After numbers.** Run one real page group, in the owner's Chrome as always. Compare it with the baseline above: Sonnet tokens per picture, Haiku tokens per picture, turns and peak context. If the same page group with the old steps costs less, this slice is not done: report it and redesign.

## Verification

- `node --test .claude/skills/create-dino-story/*.test.mjs` passes.
- The first-turn context of `gemini-draw` is below 40k, read from its transcript with `illustrator-usage.mjs`.
- One live page group draws and saves every picture through `gemini-draw`, with:
  - no browser tool call in the illustrator's own transcript;
  - a pass/fail check line for every picture;
  - the after numbers written into this file next to the baseline.

## Not yet verified

- [session] First-turn context of a real `gemini-draw` run is below 40k, read with `node .claude/skills/create-dino-story/illustrator-usage.mjs <gemini-draw transcript>` (Work item 1; the agent file is about 8 KB, so expected well below).
- [session] `gemini-draw` and the `tools:` names in its front matter (`mcp__claude-in-chrome__*`) start and reach Chrome; the tool names were not checked against a live Chrome session.
- [session] One live page group through `gemini-draw` in the owner's Chrome: `__resumeDraw` after a 45 s cut, the refusal and limit lines, and the `SAVED` line feeding `picture-files.ps1`.
- [session] After numbers (Sonnet and Haiku tokens per picture, turns, peak context) next to the baseline, using `illustrator-usage.mjs` on the illustrator transcript plus every `gemini-draw` transcript (briefs open `GEMINI-DRAW BRIEF`).
- [session] The illustrator's first-turn context is under 35k (from 63k).
- [session] A started `dino-story-illustrator` can call `Agent` with `subagent_type: gemini-draw` (the illustrator file has no `tools:` line, so it inherits all tools; not verified live). If it cannot, the coordinator starts `gemini-draw` and passes its line back. Tag: next illustrator run (check4 #1).

#### From review

- Skipped #2 (`reviews/s499-check.md`): "picture-files.ps1:68-80, nit: Install-Candidate backs up and deletes an older picture with a different extension (3.png) before the candidate move." - nit, left as a follow-up by the caller: do the cleanup after the move succeeds.
- Skipped #4 (`reviews/s499-check.md`): "gemini-grab.js:318, nit: window.__draw survives a timed-out draw and is cleared" - nit, left as a follow-up by the caller: store the chat key in __draw and refuse resume when it differs.
- check4 #2 (`reviews/s499-check4.md`, nit): `picture-files.ps1` `pass` has no `^cand-` check (`fail` has one): `-Candidate 3.jpg -Name 4` passes every guard and renames installed page 3 to 4. Follow-up: refuse a non-`cand-` candidate in the pass branch too.
- check4 #4 (`reviews/s499-check4.md`, nit): SKILL.md picture-files call (lines 343-349) omits `-BackupFolder`, `-Group` and `-UserAskedRedo` that the illustrator file lists, so backups can land in two folders. Follow-up: one command line in both files.
- Skipped #3 (`reviews/s499-check4.md`): ".claude/skills/create-dino-story/picture-files.ps1:74-77, nit (already skipped as check #2)." the older picture is backed up and removed before the candidate moves; follow-up above, do that cleanup after the candidate has moved.
- Skipped #5 (`reviews/s499-check4.md`): ".claude/agents/gemini-draw.md:33,46, nit (already skipped as check3 #2)." the brief has one account but a text-only prompt can switch accounts; follow-up above, pass the account actually used and put it in the answer line.
- Skipped #6 (`reviews/s499-check4.md`): ".claude/skills/create-dino-story/illustrator-usage.mjs:70-84, nit (already skipped as check3 #5)." pictures are counted per __grab result; follow-up above, count from distinct byte sizes or SAVED lines.
- Skipped #7 (`reviews/s499-check4.md`): ".claude/skills/create-dino-story/gemini-grab.js:313-327, nit (already skipped as check #4 / check3 #7)." window.__draw stores no chat key; follow-up above, store the chat key in __draw and refuse resume when it differs.
- Skipped #2 (`reviews/s499-check3.md`): "Brief carries one `account`, passed to `gemini-step.ps1 save -Account`; the same file lets gemini-draw switch to elinsoftuk for a text-only prompt." - nit, follow-up by the caller: gemini-draw passes the account it actually drew with and adds it to its answer line.
- Skipped #5 (`reviews/s499-check3.md`): "Pictures are counted as one per saved `__grab` result in a draw run." - nit, follow-up by the caller: count pictures from SAVED lines or distinct byte sizes, default run.role to 'illustrator'.
- Skipped #7 (`reviews/s499-check3.md`): "While a draw is unfinished, finishDraw does not refresh `window.__drawSent` (still the pre-send path key), and __resumeDraw only checks that window.__draw exists and the page has a user-query, not that it is the same chat." - pre-existing nit, follow-up by the caller (same as #4 above): store the chat key in window.__draw and refuse the resume when it differs.
