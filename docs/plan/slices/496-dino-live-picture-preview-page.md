# Slice 496 — Dino: a live preview page while a book is drawn, with Accept and Reject
**Product:** Dino

*Planned.* The owner, 2026-12-02 (Golbaghali Kitten): "while we are in generating and regenerating images, I should have a preview page that keep getting updated and I should see it to follow the progress, potentially accepting something or rejecting it even thought the reviewer accepted it." Approved the same day ("agree with all the suggestions. build it"): Accept and Reject buttons with a note box, and a strip of the earlier failed tries under each page.

**Touches:** `tools/dino/book-preview/` (new: page builder and page template), `.claude/skills/create-dino-story/SKILL.md` (a *Live preview page* section and the coordinator's read of decisions), `.claude/agents/dino-story-illustrator.md` (republish after each save), `.claude/skills/create-dino-story/accepted-pages.ps1` only if the owner-accept path needs a helper, this file. Needs Slice 495's log.

## Why

On 2026-12-02 the owner had to say in chat that page 11 (failed by the checker) was good, that page 14 (a reviewer suggestion being redrawn) was fine, and that the back cover (passed) was wrong. A one-off preview page was built by hand and went out of date within the hour.

## Work

- [ ] One private page per book (Artifact), created when drawing starts (setup or the first page group) and kept at the same address for the whole book; its link goes on the book's board card and in the first message to the owner.
- [ ] For every page, cover and back cover: the newest picture's small copy, the page's English and Farsi text, and its status: drawing, passed check, failed check, passed review, failed review, accepted by you, rejected by you. Built from `story.md`, `translations/fa.json`, the working folders and Slice 495's `picture-log.jsonl`.
- [ ] Under each page, a strip of every earlier try with its one-line reason (from the log), each with its own Accept button, so a failed try can be picked (page 11's case).
- [ ] Accept and Reject on each picture, Reject with a note box. The page stores the click (page, try file, accept or reject, note, time) in its own data store, the way the voice-pick page stores answers.
- [ ] Updated after every saved candidate, check, review and install: the illustrator (and the coordinator after a review) runs the builder and republishes only the changed pictures. The open page shows the new state without the owner pressing reload (check with the `artifact-capabilities` skill how the page learns of a new version or reads fresh data; poll its own data at most every 30 s if that is the way).
- [ ] The coordinator reads the clicks at every agent report and every watcher wake. An Accept is the owner's own word: write it in `art.md`'s `## Accepted by the user` (page, file, bytes, date, "accepted on the preview page"), install that picture if it is not the current one, log `owner-accept`, and leave the page alone in every later redraw. A Reject sends that page to a redraw with the owner's note as the first line of the brief, even when the reviewer passed it, and logs `owner-reject`.
- [ ] SKILL.md *Live preview page*: when it is created, who republishes it, how clicks are read and acted on.
- [ ] Try it on the next book that is drawn (or a redraw of an existing one): one Accept and one Reject clicked by a test run are read and acted on, then cleared from the store.

## Decisions

- Both buttons, not look-only (owner-approved recommendation): an Accept or Reject on the page is as good as saying it in chat.
- Every earlier try is shown, not only the best failed one (owner-approved).
- The page lives as an Artifact, like voice-pick's page, not a site on the Worker: it is private to the owner and needs no deploy.
