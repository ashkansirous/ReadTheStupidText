### Slice 489 — Dino: the illustrator draws with Gemini 4 Hydrogen and the new Gemini screen
**Product:** Dino

*Built 2026-11-29, merged as PR #1476 (8d460f90).*

**Touches:** `.claude/skills/create-dino-story/gemini-grab.js`, `.claude/skills/create-dino-story/SKILL.md`, `.claude/agents/dino-story-illustrator.md`, `docs/plan/slices/489-gemini-hydrogen-new-ui.md`.

## Why

On 2026-11-29 Gemini changed. The model picker now offers Auto, 4 Hydrogen, 4 Neon and 4 Carbon (locked); 3.1 Pro and 3.5 Flash-Lite are gone. "Create image" is now a `[role=menuitemcheckbox]` in the "Upload & tools" menu, and the aspect ratio is a separate "Aspect ratio" button with `[role=menuitemradio]` items such as "3:4", so `__setupPicture` answered `MISSING: Create image`. A tab also writes only its first download, so the grab must come from a fresh tab.

## Decision (owner, 2026-11-29)

"we agreed on Hydrogen before! update the illustration agent to use the new model and the new script from now on!"

## What changed

- `gemini-grab.js`: `__setupPicture` (and so `__drawPicture`) finds Create image as a menu checkbox and the 3:4 radio by label, anywhere on the page; Create image counts as on by the menu checkbox's `aria-checked` (the "Aspect ratio" button or the old "Deselect Images" chip is only the second signal). The old selectors stay as a fallback. Answers, `dryRun`, `modesStillOn` and `__sendChecked` are unchanged. The loader hash in SKILL.md is now `d365b5f0`. `__setupPicture` refuses unless `__geminiHealth()` is OK and `__modelLabel()` is `Hydrogen`; `__drawPicture` no longer grabs (it returns `READY <n> | chat=<url>`; the grab is always in a fresh own tab).
- `SKILL.md` and `dino-story-illustrator.md`: the image model is 4 Hydrogen (label `Hydrogen`) for every picture; the Flash-Lite default, the 3.1 Pro fallback and the Slice 350 A4 model are gone (Hydrogen replaces 3.1 Pro there; the Slice 350 file is not edited); no fallback model, Neon only if the owner says so. Added the fresh-tab grab rule: draw in your own tab, grab in a new own tab on the chat URL, close spent tabs.

## Verification

- `node --check` on `gemini-grab.js`; `node --test gemini-grab.test.mjs` (hash line matches).
- Live dry-run: NOT RUN on 2026-11-29: the page said "Limit reached, resets 7:05 PM" and greyed out Create image, so `__setupPicture` could not be tried live. Not yet verified: run `await window.__setupPicture('test', 0, {dryRun:true})` on a fresh `/app` tab once the limit resets; it must answer `dry-run ok: ...`. The new-UI behaviour of the Create-image-on signal (Aspect ratio button appearing) comes from the owner's working script, not seen live by this slice.

## Review

Findings file `review-1.md` (level high; 4 important, 3 nit).

- 1 fixed: `__setupPicture` (so `__drawPicture` and dryRun) refuses unless `__geminiHealth()` is OK and `__modelLabel()` is `Hydrogen`; test added.
- 2 fixed: Create image state is the menuitemcheckbox's `aria-checked`; Upload & tools is opened only when the item is not already on the page; the item itself is clicked; the Aspect ratio button/chip is the second signal only.
- 3 fixed: "deselect the Create image chip" now says untick Create image (the menu checkbox) in SKILL.md, the illustrator agent and the script comment.
- 4 fixed: one rule, always grab in a fresh own tab on the chat URL; `__drawPicture` stops after `__waitForPicture` and returns `chat=<url>`, never `bytes=`. SKILL.md and the agent say the same.
- 5 fixed: Pro-era wording removed from SKILL.md; the Slice 350 file stays unedited.
- 6 applied in part: the `__modelLabel` comment and the test fixture label now say Hydrogen; no new test of the Create image / Aspect ratio menu path (needs a live page; the dry run in Verification covers it).
- 7 not applied: scoping lookups to the composer area (the Aspect ratio button and menu may sit outside it on the new page, which is unseen live).

Findings file `review-2.md` (level medium; 2 important, 5 nit). Loader hash in SKILL.md is now `f8be35bb`.

- 1 fixed: SKILL.md snags (b) and (c), the `__drawPicture(prompt, 0)` fallback and the Save section now say read the chat URL, open a fresh own tab and grab there, never in the drawing tab.
- 2 fixed: `__drawPicture` answers `... | READY <n> | NO CHAT URL (...)` instead of `chat=` when the location has no `/app/<id>` (it waits up to 5 s for the URL first); test added.
- 3 fixed: the `gemini-grab.js` header and the `gemini-step.ps1` `-Bytes` help name `__grab(1)` in the fresh tab, not `__drawPicture`.
- 4 fixed: `chooseCreateImage` sends Escape after choosing (also on the already-on path) so the Upload & tools menu is closed; confirmation is the live dry run below.

#### From review

- Skipped #5 (`review-2.md`): "`createImageOn` falls back to the Aspect ratio button/chip as proof Create image is on; unproven live." - needs a live page; not yet verified.
- Skipped #6 (`review-2.md`): "lookups still document-wide with `textContent startsWith` (review-1 #7 not addressed); scope aspectButton and the Upload & tools button to composerArea()." - needs a live page (the buttons may sit outside the composer area); not yet verified.
- Skipped #7 (`review-2.md`): "no test for the Create image / Aspect ratio path (aria-checked, toggle, menuitemradio 3:4, stale-on, already-on)." - needs a live page to know the real markup; not yet verified.

## Not yet verified

- Live dry run: DONE 2026-11-29 by Happy Birthday Seagull's g3 illustrator: `dry-run ok: create-image, 3:4, 0 attachment, prompt 4 chars, not sent`, then 5 pictures drawn with Hydrogen through the merged script, no fallback. Snags: the stored loader copy was stale (8531151f), so the file was injected once; `eval` hit Trusted Types in later tabs and the `trustedTypes.createPolicy` workaround was used.
