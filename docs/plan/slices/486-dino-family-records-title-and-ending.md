### Slice 486 — Dino: families record the title and the ending line too
**Product:** Dino

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started.*

**Touches:** `src/Dino/DinoReader.App/RecordPage.cs`, `src/Dino/DinoReader.App/RecordViews.cs`, `src/Dino/DinoReader.App/StoryVoicing.cs`, `src/Dino/DinoReader.Core/` (recording piece ids for title and ending), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/`.

**Starts after:** Slice 481 (same record page) and Slice 485 (the title and ending pieces exist).

## Why

A book read in a parent's voice that switches to the narrator for its title sounds odd.

## Decisions (owner, 2026-11-29)

1. Accepted in RefineScope: when the family records a book, the recording flow gets two short extra steps, the title and the ending line; if they skip them, the narrator's clips play.

## Work

- [ ] 1. Two record steps: the title before page 1, and the ending line ("And that was the story of …" in the book's language, shown as the line to read) after the last page. Same buttons and rules as a page (Slice 481 included).
- [ ] 2. Playback uses the family's title or ending clip when it exists, else the narrator's (Slice 485), else nothing.
- [ ] 3. Backup and restore carry the two new clips like page clips.
- [ ] 4. Android, iOS and the Windows head the same.
- [ ] 5. Tests: clip choice per case; flow script records the title step.

## Design

The two steps follow the owner's Claude Design mock; until it arrives they reuse the page record layout with the title or ending line as the text.

## Verification

- S21 and iPhone: record a book's title and ending, play it: both in the parent's voice; skip them on another book: the narrator says them.

#### Not yet verified

#### Follow-ups
