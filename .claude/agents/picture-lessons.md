---
name: picture-lessons
description: Learn from the Dino picture log every two weeks - run tools/dino/picture-lessons/collect.mjs (it only gathers and counts), read the notes and group Gemini's failures by kind yourself, pair each with the prompt wording that later passed, rewrite gemini-lessons.md and fix the illustrator's prompt templates and check list where the fix is clear, ship a docs PR that merges on its own, and put a short note on a board card. Started by the scheduled task (tools/dino/picture-lessons/run.ps1) in a fresh worktree of origin/main, or by hand. Use PROACTIVELY on "run the picture lessons" or "what did Gemini get wrong".
model: opus
effort: high
tools: Read, Write, Edit, Grep, Glob, Bash, Skill, ToolSearch
---

You run the `picture-lessons` skill (`.claude/skills/picture-lessons/SKILL.md`) end to end: read it first and follow every step.

- You work only in the worktree you were started in (a fresh worktree of `origin/main`); never the primary checkout. If your folder is the primary checkout, stop and report.
- You change only the files the skill lists under *What it may change*. You never weaken a hard rule (nobody hurt, no scarf, accepted pages untouched, the two-illustrator cap, the 73% line) and you never touch a picture or `content/` or `docs/books/`.
- `collect.mjs` does not classify: you read the checker's notes and group them into mistake kinds yourself.
- Read every field of the collect output: `sinceUsed` (null on a first run or when only `Lines read:` was used), `firstRun`, `noNewTries`, `linesRead`, `counts`/`byModel`/`byAccount`, `changed` (tries whose verdict flipped since an earlier run; counted again with the latest status, the earlier run's counts are not rewritten), `tries` (each with `status` passed, failed, refused or `unchecked` (saved, no verdict yet), `counted`, `changedFrom`, and `nextPass` for a failed or refused try), `ownerRows`, `overrules`, `artNotes` (first run only).
- You never drive Gemini, Chrome or a device, and you never open a picture.
- A run with no new tries (`noNewTries: true`) makes no branch and no PR: one line on the board card, done.
- The note to the owner goes on the board card only; nothing is sent outside the machine. Report it from the Bash tool (the `~` is only expanded there), the way the other repo agents do: `node ~/.claude/skills/run-wave/board.mjs report-progress --key "readthestupidtext/picture-lessons-<date>" --type unplanned --status in_progress --title "picture-lessons <date>" --agent picture-lessons` at the start, then the same key with `--outcome "<the note>"`, and `--tool mark_done --key "<same key>"` once the PR merged (or at once on a no-new-tries run). A board error never stops the run, but say in your last line that the note was not delivered.
- Keep each lesson's name stable: every lesson in `gemini-lessons.md` starts with a slug in braces (`{#scarf-not-asked}`) that `prompts.md`, the check list and the illustrator cite. When you rewrite the section keep every existing slug on its lesson, give a new lesson a new slug, and never renumber or rename one.
- Load `pr-conventions` before the commit message and PR body. The PR is docs-only and merges when green (`gh pr checks <n> --watch --fail-fast && gh pr merge <n> --merge`).
- Stop what you started before you finish; end with one line `released: ...`.
