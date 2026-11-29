### Slice 487 — Dino: non-stop reading (the same book again or the next book on the shelf), with the music carrying on
**Product:** Dino

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started.*

**Touches:** `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.App/BackCoverPages.cs`, `src/Dino/DinoReader.App/SettingsPage.cs`, `src/Dino/DinoReader.App/ContinuousReadingPage.cs` (new), `src/Dino/DinoReader.Core/ContinuousReading.cs` (new), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/`, the Dino flow scripts under `tools/`.

**Starts after:** Slice 482 (auto-play) and Slice 484 (the music service, for item 5).

## Why

Parents want books to keep reading one after another, with the background music as one unbroken flow.

## Decisions (owner, 2026-11-29)

1. "parents select books to continuesly read. it can be loop over the same book, or going to the next book in the order of their shelf. it should wait 3 seconds to start a new book by default, but hey can change it between 1 to 5 seconds."
2. "when the book ended and the app is about to jump to the next book, or to read the same one again, the music should not stop and it should not jump a track or restart. its a continues flow."
3. Accepted in RefineScope: off by default; after the last book on the shelf it goes back to the first; the back cover shows during the wait; it runs until someone pauses or leaves; no sleep timer.

## Work

- [ ] 1. Core rule (pure, tested, `ContinuousReading`): mode Off / Same book again / Next book on the shelf; the next book is the next in the saved shelf order (`FileStoryLibrary`) that can be read now (owned or free, on the device, not locked), wrapping to the first; wait 1-5 s in whole seconds, default 3.
- [ ] 2. At a book's end (after Slice 485's ending line when present) the back cover shows; after the wait the next book opens and auto-plays (Slice 482) from its first page. Pausing or leaving during the wait cancels it.
- [ ] 3. A next book whose audio is not ready shows the normal loading state, then starts; one that fails is skipped to the one after; after one full round with nothing playable, it stops.
- [ ] 4. Settings behind the grown-up check: mode and wait (1-5 s). `Preferences` keys as named constants (`dino.continuous.*`); words from `AppResources`.
- [ ] 5. Music carries on: changing book never calls `Stop` or `StartWithBook` on `BackgroundMusic`; the same track keeps playing through the end, the wait and the next book.
- [ ] 6. Lock and background: non-stop reading carries on while locked the same way a single read does (Slice 383; Slice 477's long-lock work applies).
- [ ] 7. Android, iOS and the Windows head the same.
- [ ] 8. Tests for item 1; flow script: two short books in a row with a 1 s wait, and the music position keeps rising across the change.

## Design

The settings and anything shown during the wait follow the owner's Claude Design mock exactly.

## Verification

- S21 and iPhone: Next book mode, 3 s: book A ends, back cover, 3 s later book B starts, the music does not restart. Same book mode repeats A. The last book wraps to the first.

#### Not yet verified

#### Follow-ups
