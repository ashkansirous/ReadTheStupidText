# Slice 497 — Dino: a lessons skill that improves the illustrator's prompts every two weeks
**Product:** Dino

*Claimed 2026-12-02, branch feat/dino-picture-lessons.*

*Planned.* The owner, 2026-12-02: "have generated images for at least 17 books ... do we have enough information to look at what went wrong and optimize the illustrator skill so that it changes it prompt so that gemini would not do the same mistake again? ... can we make a skill out of it and run it once a week/2 weeks". Approved the same day ("agree with all the suggestions. build it"): every two weeks on this PC, changes merged directly, a short note of what changed and why.

**Touches:** `.claude/skills/picture-lessons/SKILL.md` (new), `.claude/agents/picture-lessons.md` (new repo agent, Opus: the judgment is the point), `.claude/skills/create-dino-story/gemini-lessons.md` (new: the known Gemini mistakes and the wording that fixes each), `.claude/skills/create-dino-story/prompts.md`, `.claude/skills/create-dino-story/SKILL.md` (points to `gemini-lessons.md`; moves the Gemini lessons now scattered through it there), `tools/dino/picture-lessons/` (new: the run script and the scheduled-task setup), `CLAUDE.md` (*Where the rules live* line), this file. Needs Slice 495's log.

## Why

Gemini repeats the same mistakes book after book (a cat too big, paws hidden or below the 73% line, a faded or blank bottom, flipped markings, a scarf no one asked for, "can't edit images" refusals). The lessons sit as scattered notes in a 475-line SKILL.md and in each book's `art.md`, and the prompts in `prompts.md` change only when someone remembers.

## Work

- [ ] The skill reads every `docs/books/*/picture-log.jsonl` line since the last run (the last run's date is kept in `gemini-lessons.md`), and on its first run also every book's `art.md` `## Check results` and `## Accepted by the user` (14 of 17 books have them).
- [ ] It groups failures by kind and counts them per model and account, and pairs each kind with the prompt wording on the tries that passed after it failed. The owner's overrules (`owner-accept` of a failed try, `owner-reject` of a passed one) count most: they show where the checker and the owner disagree.
- [ ] It rewrites `gemini-lessons.md` (each mistake: how often, since when, the wording that fixes it, the source tries) and changes `prompts.md`'s templates and the illustrator's check list where a fix is clear. It never weakens a hard rule (nobody hurt, no scarf, accepted pages untouched, the two-illustrator cap).
- [ ] It ships as a normal docs PR that merges on its own (`ship-branch`, `+semver: none`), and the owner gets a short note: what changed and why, with the counts. The note goes on a board card; nothing is sent outside.
- [ ] Runs every two weeks on this PC: a Windows scheduled task, created by `tools/dino/picture-lessons/install-task.ps1`, starts `claude -p` headless in a fresh worktree of `origin/main` (the detached start used by `run-all-waves`). A run that finds no new tries makes no PR and says so on its card.
- [ ] First run done by this slice, on the 14 books' notes and Golbaghali Kitten's log; its PR is the first `gemini-lessons.md`.
- [ ] `CLAUDE.md` *Where the rules live* names the skill and agent.

## Decisions

- Every two weeks with direct changes, not suggestions for a yes (owner-approved recommendation: no approval rounds, and a timer runs even when no book finishes).
- A Windows scheduled task, not a GitHub Actions cron: the logs and the `claude` CLI are on this PC, and Actions minutes are capped (`.github/CLAUDE.md`).
- Opus for the agent: deciding which wording fixed a mistake is judgment, not mechanics.
