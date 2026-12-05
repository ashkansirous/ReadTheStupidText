### Slice 487 — Dino: non-stop reading (the same book again or the next book on the shelf), with the music carrying on
**Product:** Dino

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started. Reworked 2026-11-29 to the owner's Claude Design mock (MU1, MU3, MU4).*

**Touches:** `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.App/BackCoverPages.cs`, `src/Dino/DinoReader.App/SettingsPage.cs`, `src/Dino/DinoReader.App/ContinuousReadingPage.cs` (new), `src/Dino/DinoReader.Core/ContinuousReading.cs` (new), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/`, the Dino flow scripts under `tools/`.

**Starts after:** Slice 482 (auto-play) and Slice 484 (the music service, for item 5; and the Settings "Listening" group, item 4).

## Why

Parents want books to keep reading one after another, with the background music as one unbroken flow.

## Decisions (owner, 2026-11-29)

1. "parents select books to continuesly read. it can be loop over the same book, or going to the next book in the order of their shelf. it should wait 3 seconds to start a new book by default, but hey can change it between 1 to 5 seconds."
2. "when the book ended and the app is about to jump to the next book, or to read the same one again, the music should not stop and it should not jump a track or restart. its a continues flow."
3. Accepted in RefineScope: off by default; after the last book on the shelf it goes back to the first; the back cover shows during the wait; it runs until someone pauses or leaves; no sleep timer.
4. Owner, 2026-11-29, Claude Design canvas (MU1): the Settings "Listening" group holds two rows. Slice 484 adds the group and the Background music row; this slice adds its Non-stop reading row ("Non-stop reading", state line such as "One book, then stop", "Off") to that group and does not build the group.
5. Owner, 2026-11-29, Claude Design canvas (MU3): the settings page has Off (default) / Same book again / Next book on the shelf, and the wait 1-5 s with − and + (default 3), dimmed while Off. Copy as in `NonStop.dc.html`.
6. Owner, 2026-11-29, Claude Design canvas (MU4): during the wait the screen is the back cover as today plus a card with the next book's cover and title and a 3-2-1 countdown, and a "Music keeps playing" line. Pause cancels the wait and stays on this book; the Next arrow starts the next book now; Back leaves. Same book again shows this book's own cover in the card.

## Work

- [ ] 1. Core rule (pure, tested, `ContinuousReading`): mode Off / Same book again / Next book on the shelf; the next book is the next in the saved shelf order (`FileStoryLibrary`) that can be read now (owned or free, on the device, not locked), wrapping to the first; wait 1-5 s in whole seconds, default 3; the countdown (3, 2, 1) the wait shows.
- [ ] 2. At a book's end (after Slice 485's ending line when present) the back cover shows with the next-book card (MU4); after the wait the next book opens and auto-plays (Slice 482) from its first page. Pausing or leaving during the wait cancels it (Pause stays on this book); the Next arrow ends the wait at once and starts the next book (in Same book again, this book from its first page).
- [ ] 3. A next book whose audio is not ready shows the normal loading state, then starts; one that fails is skipped to the one after; after one full round with nothing playable, it stops.
- [ ] 4. Settings behind the grown-up check: add the Non-stop reading row to the "Listening" group (MU1; Slice 484 builds the group) and the settings page (MU3, `ContinuousReadingPage`): three choices and the wait stepper. `Preferences` keys as named constants (`dino.continuous.*`); words from `AppResources` in all languages; layout never mirrors.
- [ ] 5. Music carries on: changing book never calls `Stop` or `StartWithBook` on `BackgroundMusic`; the same track keeps playing through the end, the wait and the next book. The "Music keeps playing" line in the card shows only while music is on and playing.
- [ ] 6. Lock and background: non-stop reading carries on while locked the same way a single read does (Slice 383; Slice 477's long-lock work applies).
- [ ] 7. Android, iOS and the Windows head the same.
- [ ] 8. Tests for item 1; flow script: two short books in a row with a 1 s wait, and the music position keeps rising across the change.

## Design

Mock: Claude Design canvas "Dino Reader 2026-11-29 Music, Non-stop Reading and Recording", copy in `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/` (index in `docs/design/dino-reader/README.md`, last section). Boards MU1 (`Settings.dc.html`), MU3 (`NonStop.dc.html`, interactive) and MU4 (`Wait.dc.html`). Visual values (colours, sizes, copy) are read from those files, not repeated here. Book names, covers and the countdown number in the mock are demo data.

- MU3 (1 frame, tab bar shown: Books, Store, Settings): title "Non-stop reading"; "When a book ends, keep reading. The music carries on without a break."; three radio rows: "Off" / "Read one book, then stop", "Same book again" / "Start the same book from the beginning", "Next book on the shelf" / "In your shelf's order, back to the first after the last"; "Wait before the next book" / "The back cover shows while it waits" with − , "{n} s", + (1 to 5, 3 at the start; dimmed while Off); footnote "Only books you can read now are played: free, bought or in your subscription, and already on this phone. Pause or leave the book to stop."
- MU4 (1 frame): the back cover as today ("Original story by Aesop", the retold-by and illustration credits, the month) plus a small card: "Next book", the next book's cover and title, a big countdown number, and the line "Music keeps playing"; the reading controls (Back, Pause, Next arrow) as on the reading page.
- MU1 is drawn under Slice 484; the Non-stop reading row shows its state ("One book, then stop" / "Off").

New strings (all languages): "Non-stop reading", the intro line, the three choice titles and their sub-lines, "Wait before the next book", "The back cover shows while it waits", "{n} s", the footnote, "Next book", "Music keeps playing", and the Settings row state lines.

**Plan changed to match the mock (2026-11-29):**
- Item 2 gains the next-book card with the countdown and the Next-arrow-starts-now behaviour (mock line: "Pause stays on this book and cancels the wait; Next starts it now; Back leaves").
- Item 4 is now the Settings row plus the MU3 page; the group itself is Slice 484's.
- Old Design line ("follow the owner's mock exactly") is replaced by the section above.

## Verification

- S21 and iPhone: Next book mode, 3 s: book A ends, back cover with the next-book card counting 3, 2, 1, then book B starts, the music does not restart. Same book mode repeats A and the card shows A's cover. Pause during the wait stays on A with no new book; the Next arrow starts now. The last book wraps to the first. Wait stepper stops at 1 and 5; dimmed while Off.

#### Not yet verified

#### Follow-ups
