### Slice 486 — Dino: families record the title and the ending line too
**Product:** Dino

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started. Reworked 2026-11-29 to the owner's Claude Design mock (RC2, RC3).*

**Touches:** `src/Dino/DinoReader.App/RecordPage.cs`, `src/Dino/DinoReader.App/RecordViews.cs`, `src/Dino/DinoReader.App/StoryVoicing.cs`, `src/Dino/DinoReader.Core/` (recording piece ids for title and ending), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/`.

**Starts after:** Slice 481 (same record page) and Slice 485 (the title and ending pieces exist).

## Why

A book read in a parent's voice that switches to the narrator for its title sounds odd.

## Decisions (owner, 2026-11-29)

1. Accepted in RefineScope: when the family records a book, the recording flow gets two short extra steps, the title and the ending line; if they skip them, the narrator's clips play.
2. Owner, 2026-11-29, Claude Design canvas (RC2): the book's name is a new first step before page 1: the cover, the title in big type, "Say the book's name:".
3. Owner, 2026-11-29, Claude Design canvas (RC3): the ending line is a new last step after the last page: the last page's picture, "Say the ending:", the line in the book's language, and a green "Recorded · m:ss" tag once recorded.
4. Owner, 2026-11-29, Claude Design canvas (note `rec`): the same button rule as Slice 481 on both steps (not recorded = Skip + Record; recorded = Record again + Next, Finish on the last step; recording = Stop only; Skip and Next never together; spaces kept). There is no Done button on the last step: Finish does that. The title step (RC2) keeps today's Done in the header, as the mock shows.

## Work

- [ ] 1. Two record steps: the book's name before page 1 (RC2) and the ending line ("And that was the story of …" in the book's language, shown as the line to read, RC3) after the last page. Same buttons and rules as a page, per Slice 481's `RecordStepRules` (Skip + Record, Record again + Next, Stop only while recording). The ending step is the last step, so its Next reads Finish and its header has no Done; the last page line is no longer the last step and keeps the buttons a page has today.
- [ ] 2. Playback uses the family's title or ending clip when it exists, else the narrator's (Slice 485), else nothing.
- [ ] 3. Backup and restore carry the two new clips like page clips.
- [ ] 4. Android, iOS and the Windows head the same.
- [ ] 5. Tests: clip choice per case; the buttons per step state on the title and ending steps (no Done on the ending step); flow script records the title step and the ending step.

## Design

Mock: Claude Design canvas "Dino Reader 2026-11-29 Music, Non-stop Reading and Recording", copy in `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/` (index in `docs/design/dino-reader/README.md`, last section), boards RC2 (`RecordTitle.dc.html`), RC3 (`RecordEnding.dc.html`) and the canvas note `rec` in `canvas.json`. Visual values (colours, sizes, copy) are read from those files, not repeated here. The canvas board titles say "Skip only" (RC2) and "Next only" (RC3); the frames and notes show Skip + Record and Record again + Finish, and the frames win.

- RC2 (1 frame): header "Record the book's name", sub-line "The book's name · before page 1", "Done" in the header; the cover picture with "The Three Little Pigs" in big type; prompt "Say the book's name:"; buttons Skip and Record (nothing recorded yet, no Next).
- RC3 (1 frame): header "Record the ending line", sub-line "The ending · after the last page"; the last page's picture; prompt "Say the ending:"; the green tag "Recorded · 0:03"; the line "And that was the story of The Three Little Pigs."; buttons "Record again" and "Finish". No Done in the header. Not recorded yet it looks like RC2 (Skip and Record).
- The pictures are stand-ins; the app shows the book's own cover and last page. The canvas captions under each board (what each state shows) are mock text, not UI.

New strings (all languages; language rule, `src/Dino/DinoReader.App/CLAUDE.md`; layout never mirrors): "Record the book's name", "The book's name · before page 1", "Say the book's name:", "Record the ending line", "The ending · after the last page", "Say the ending:", "Recorded · {m:ss}", "Record again" and "Finish" where not already present. The ending line's wording per language is Slice 485 item 1.

**Plan changed to match the mock (2026-11-29):**
- Old Design line ("until it arrives they reuse the page record layout") is replaced by RC2 and RC3 above: the title step shows the cover and the name in big type, the ending step shows the last page's picture with a "Recorded" tag.
- Old item 1's "same buttons and rules as a page" is made exact: the button table of Slice 481; no Done on the last step. Mock line: "No Done on the last step: Finish does that."

## Verification

- S21 and iPhone: record a book's title and ending, play it: both in the parent's voice; skip them on another book: the narrator says them. On the ending step: not recorded shows Skip + Record; after recording, Record again + Finish and no Done; while recording only Stop.

#### Not yet verified

#### Follow-ups
