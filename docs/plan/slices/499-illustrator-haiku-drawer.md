### Slice 499 — Dino: the illustrator hands Gemini driving to a Haiku agent, fewer turns per picture
**Product:** Dino

*In progress (wave 2026-12-05), draft PR.*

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
- [ ] **One call per draw.** Combine set-up, send and wait in `gemini-grab.js` (`__drawPicture` plus the waits) so that one `javascript_tool` call returns `ok`, `REFUSED` or a timeout. Where Chrome's tool timeout cuts the call short, the next call resumes the wait. Add tests to `gemini-grab.test.mjs`.
- [ ] **One call per save.** `gemini-step.ps1 save` already waits for the download. Make it also write the small copy and the line-70 overlay, and print both paths, so the check needs no extra Bash turn.
- [ ] **`picture-files.ps1` (new).** One command per picture after the check: rename or delete the candidate, update the contact sheet and run the picture-log `check-pass`/`check-fail` line. It replaces the separate Bash turns.
- [ ] **`gemini-draw` agent.** Write `.claude/agents/gemini-draw.md` with `model: haiku` and the decision 1 contract. Move the Gemini driving text (SKILL.md step 6, the Gemini rules and the account switch) into it. The illustrator's file keeps a pointer to that text, not a copy.
- [ ] **Illustrator uses it.** The illustrator writes the prompt, starts `gemini-draw` per picture and then checks the small copy and overlay itself. It no longer loads the Chrome tools or the Gemini text, so its starting context drops. Target: under 35k on the first turn, from 63k.
- [ ] **Usage tool.** Make `illustrator-usage.mjs` add up the `gemini-draw` runs started by an illustrator run, by model, so one number shows the cost per picture.
- [ ] **After numbers.** Run one real page group, in the owner's Chrome as always. Compare it with the baseline above: Sonnet tokens per picture, Haiku tokens per picture, turns and peak context. If the same page group with the old steps costs less, this slice is not done: report it and redesign.

## Verification

- `node --test .claude/skills/create-dino-story/*.test.mjs` passes.
- The first-turn context of `gemini-draw` is below 40k, read from its transcript with `illustrator-usage.mjs`.
- One live page group draws and saves every picture through `gemini-draw`, with:
  - no browser tool call in the illustrator's own transcript;
  - a pass/fail check line for every picture;
  - the after numbers written into this file next to the baseline.
