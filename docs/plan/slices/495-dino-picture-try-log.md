# Slice 495 — Dino: one log line for every picture try
**Product:** Dino

*Built 2026-12-02, merged as PR #1509 (c23d15a8f); the live illustrator run is not yet verified.* The owner, 2026-12-02 (Golbaghali Kitten, after many redraws): "do we have enough information to look at what went wrong and optimize the illustrator skill so that it changes it prompt so that gemini would not do the same mistake again? I assume we need to know the prompts, the model and what went wrong. anything else?" Approved the same day ("agree with all the suggestions. build it"): from now on each try gets one line in a log for its book.

**Touches:** `tools/dino/picture-log.ps1` (new), `.claude/skills/create-dino-story/gemini-take-download.ps1`, `.claude/skills/create-dino-story/gemini-step.ps1`, `.claude/skills/create-dino-story/SKILL.md` (a short *Picture log* section), `.claude/agents/dino-story-illustrator.md`, `.claude/agents/dino-story-reviewer.md` (findings returned in a loggable form), `tests/` only if a PowerShell test harness exists for these scripts, this file.

## Why

Today only a free-text "why earlier tries failed" note per page survives (art.md `## Check results`, 14 of 17 books). The prompt sent, the model, the account, the pictures attached, Gemini's refusals, the reviewer's findings and the owner's overrules are lost when the agent's chat ends, so nobody can tell which wording fixed a mistake. Slices 496 (live page) and 497 (lessons skill) both read this log.

## Work

- [x] `docs/books/<stem>/picture-log.jsonl`: one JSON object per line, committed with the book's PR (never inside `content/dino/<stem>/`, so the store upload never sees it). Fields: `time` (UTC ISO), `stem`, `page` (`cover`, `back-cover`, a page number, or a sheet name such as `lineup`), `try` (1, 2, ... per page across the whole book), `group` (lock owner, e.g. `r8`), `account` (the Gemini email), `model` (the picker's name, e.g. `Hydrogen`), `chat` (`new` / `same`), `attachments` (file names pasted), `prompt` (the exact text sent), `event` (`refused`, `saved`, `check-pass`, `check-fail`, `review-pass`, `review-fail`, `owner-accept`, `owner-reject`, `installed`), `file` (candidate path), `reason` (why it failed, or Gemini's refusal text), `by` (`illustrator`, `reviewer`, `owner`, `coordinator`).
- [x] `tools/dino/picture-log.ps1 add -Stem <stem> -Page <p> -Event <e> [...]`: appends one line (UTF-8, LF, append-only, a lock so two illustrators never interleave half lines); `show -Stem <stem> [-Page <p>]` prints a page's history. Refuses an unknown `event`.
- [x] `gemini-step.ps1` logs `saved` (with `prompt`, `attachments`, `account`, `model` and `chat`, when the illustrator passes them) at save and per recovered picture at `collect`, and `refused` with the same fields; nothing is logged at send, so a prompt sent in a chat that dies before `save` or `refused` leaves no trace; `gemini-take-download.ps1` logs `saved` when called alone. A refusal ("can't edit images", a policy refusal, 1095) is logged as `refused` with Gemini's reply in `reason`.
- [x] The illustrator logs `check-pass` / `check-fail` with its reason after each step-5 check, and `installed` in finish mode. The coordinator logs the reviewer's per-page findings (`review-pass` / `review-fail`) from its report and the owner's chat decisions (`owner-accept` / `owner-reject` with the owner's words); Slice 496's page logs its own clicks.
- [x] SKILL.md *Picture log*: what is logged, by whom, and that a book PR commits the log. The illustrator and reviewer agent files point to it.
- [x] Backfill this book: `gol-baghali-cat`'s log starts from its `r*/checks.md` rows and today's owner decisions (page 11 accepted, back cover rejected), with `prompt` empty where it is not known.

## Decisions

- A log per book in `docs/books/<stem>/`, not one global file: book PRs run in parallel and each edits only its own book (CLAUDE.md, *Parallel work*).
- JSON lines, not Markdown: Slice 497 reads thousands of tries, and a script, not a person, writes them.
- No old prompts are dug out of Gemini's chat history (owner's approved answer: "the log plus the old notes"); Slice 497's first run reads the 14 books' existing check notes instead.

*Changed while building:* `gemini-step.ps1` also got a `refused` verb (a refusal is logged with Gemini's reply in `reason`). Nothing is logged at send: a prompt sent in a chat that dies before `save` or `refused` leaves no trace. The reviewer agent ends its report with a `passed:` line, counted inside its 15-line cap. `.claude/skills/create-dino-story/picture-log.test.mjs` holds 9 node tests for `picture-log.ps1`. The `gol-baghali-cat` backfill is 57 lines from its `r*/checks.md` rows plus today's owner decisions.

*From review:* high pass (picture-try-log-high.md, 10 findings read 10/10): 9 fixed, one left as is (below). Medium pass (picture-try-log-medium.md, 8 findings read 8/8): 6 fixed (#1 in the check round), two left as is (below). Check pass (picture-try-log-check.md, 7 findings read 7/7): 5 fixed, two left as is (below).

#### From review

- Skipped #9 (`reviews/picture-try-log-high.md`): "The backfill gives all 57 lines the same invented time" - reconstructed: the old check notes carry only a date, so the backfill is date-only (same reason as medium #3).
- Skipped #3 (`reviews/picture-try-log-medium.md`): "docs/books/gol-baghali-cat/picture-log.jsonl:1, low. All 57 backfilled lines share the fake time 2026-12-02T00:00:00Z and there are no `saved` lines." - the old check notes carry only a date, no times, so the backfill is date-only.
- Skipped #6 (`reviews/picture-try-log-check.md`): "gemini-step.ps1:82 and gemini-take-download.ps1, nit. Write-PictureLog is duplicated; Invoke-Collect is over 30 lines." - style only, no behaviour fault.
- Skipped #7 (`reviews/picture-try-log-check.md`): "docs/books/gol-baghali-cat/picture-log.jsonl, nit. All 57 backfilled lines share one invented time 2026-12-02T00:00:00Z, so ordering by time ties." - the high review settled "no times in the old notes" (same as high #9).
- Medium #1 was fixed in the check round (check pass #3, `reviews/picture-try-log-check.md`): `refused` only writes the log, so it exits 1 when that write failed; `save` and `collect` still fail open.
- Check pass 2 (`reviews/picture-try-log-check2.md`, 6 findings read 6/6): #1 fixed (a save with only one of -Stem/-Page prints a LOG WARNING), #3 fixed (SKILL.md documents `refused` exit 1); the rest left as is (below).
- Skipped #2 (`reviews/picture-try-log-check2.md`): "gemini-step.ps1:91, nit. Write-PictureLog shows captured output only on non-zero exit" - the line is still written with the reason `prompt-unreadable`, which the live page and lessons read.
- Skipped #4 (`reviews/picture-try-log-check2.md`): "tools/dino/picture-log.ps1:85, nit. A readable but empty -PromptFile overwrites a given -Prompt with ''" - the illustrator passes one or the other, never both.
- Skipped #5 (`reviews/picture-try-log-check2.md`): "picture-log.test.mjs:83, nit. The new relative-path test covers only direct `add`" - test coverage of the step scripts is out of scope for this slice (as medium #6).
- Skipped #6 (`reviews/picture-try-log-check2.md`): "picture-log.test.mjs:87, nit. Command string single-quotes interpolated paths" - test-only, the temp folder on this PC and CI has none.
- Skipped #6 (`reviews/picture-try-log-medium.md`): "Tests cover only picture-log.ps1." - test coverage of the step scripts is out of scope for this slice.

#### For CLAUDE.md (lifted 2026-12-02)

- `create-dino-story` illustrators log every picture try through `tools/dino/picture-log.ps1` (via `gemini-step.ps1 save/collect/refused`, `gemini-take-download.ps1`, and `add` for check and installed events) into `docs/books/<stem>/picture-log.jsonl`, committed with the book's PR; never inside `content/dino/<stem>/`. (Slice 495: docs/plan/slices/495-dino-picture-try-log.md)

#### Not yet verified

- [session] A live illustrator run writes real log lines (`saved`, `check-pass`/`check-fail`, `installed`); the next book's illustrator run proves it, and the coordinator checks the book's `picture-log.jsonl`.
