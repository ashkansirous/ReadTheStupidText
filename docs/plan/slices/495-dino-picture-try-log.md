# Slice 495 — Dino: one log line for every picture try
**Product:** Dino

*Planned.* The owner, 2026-12-02 (Golbaghali Kitten, after many redraws): "do we have enough information to look at what went wrong and optimize the illustrator skill so that it changes it prompt so that gemini would not do the same mistake again? I assume we need to know the prompts, the model and what went wrong. anything else?" Approved the same day ("agree with all the suggestions. build it"): from now on each try gets one line in a log for its book.

**Touches:** `tools/dino/picture-log.ps1` (new), `.claude/skills/create-dino-story/gemini-take-download.ps1`, `.claude/skills/create-dino-story/gemini-step.ps1`, `.claude/skills/create-dino-story/SKILL.md` (a short *Picture log* section), `.claude/agents/dino-story-illustrator.md`, `.claude/agents/dino-story-reviewer.md` (findings returned in a loggable form), `tests/` only if a PowerShell test harness exists for these scripts, this file.

## Why

Today only a free-text "why earlier tries failed" note per page survives (art.md `## Check results`, 14 of 17 books). The prompt sent, the model, the account, the pictures attached, Gemini's refusals, the reviewer's findings and the owner's overrules are lost when the agent's chat ends, so nobody can tell which wording fixed a mistake. Slices 496 (live page) and 497 (lessons skill) both read this log.

## Work

- [ ] `docs/books/<stem>/picture-log.jsonl`: one JSON object per line, committed with the book's PR (never inside `content/dino/<stem>/`, so the store upload never sees it). Fields: `time` (UTC ISO), `stem`, `page` (`cover`, `back-cover`, a page number, or a sheet name such as `lineup`), `try` (1, 2, ... per page across the whole book), `group` (lock owner, e.g. `r8`), `account` (the Gemini email), `model` (the picker's name, e.g. `Hydrogen`), `chat` (`new` / `same`), `attachments` (file names pasted), `prompt` (the exact text sent), `event` (`refused`, `saved`, `check-pass`, `check-fail`, `review-pass`, `review-fail`, `owner-accept`, `owner-reject`, `installed`), `file` (candidate path), `reason` (why it failed, or Gemini's refusal text), `by` (`illustrator`, `reviewer`, `owner`, `coordinator`).
- [ ] `tools/dino/picture-log.ps1 add -Stem <stem> -Page <p> -Event <e> [...]`: appends one line (UTF-8, LF, append-only, a lock so two illustrators never interleave half lines); `show -Stem <stem> [-Page <p>]` prints a page's history. Refuses an unknown `event`.
- [ ] `gemini-step.ps1` logs `prompt`, `attachments`, `account`, `model` and `chat` at Send (it already has the prompt and the tab), and `saved` at save; `gemini-take-download.ps1` logs `saved` when called alone. A refusal ("can't edit images", a policy refusal, 1095) is logged as `refused` with Gemini's reply in `reason`.
- [ ] The illustrator logs `check-pass` / `check-fail` with its reason after each step-5 check, and `installed` in finish mode. The coordinator logs the reviewer's per-page findings (`review-pass` / `review-fail`) from its report and the owner's chat decisions (`owner-accept` / `owner-reject` with the owner's words); Slice 496's page logs its own clicks.
- [ ] SKILL.md *Picture log*: what is logged, by whom, and that a book PR commits the log. The illustrator and reviewer agent files point to it.
- [ ] Backfill this book: `gol-baghali-cat`'s log starts from its `r*/checks.md` rows and today's owner decisions (page 11 accepted, back cover rejected), with `prompt` empty where it is not known.

## Decisions

- A log per book in `docs/books/<stem>/`, not one global file: book PRs run in parallel and each edits only its own book (CLAUDE.md, *Parallel work*).
- JSON lines, not Markdown: Slice 497 reads thousands of tries, and a script, not a person, writes them.
- No old prompts are dug out of Gemini's chat history (owner's approved answer: "the log plus the old notes"); Slice 497's first run reads the 14 books' existing check notes instead.
