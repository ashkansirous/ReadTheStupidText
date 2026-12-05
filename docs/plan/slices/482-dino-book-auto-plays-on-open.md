### Slice 482 — Dino: every book starts reading by itself when opened
**Product:** Dino

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started.*

**Touches:** `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.Core/AutoPlayRules.cs` (new), `tests/Dino/DinoReader.Tests/`, `.maestro/dino/` reading flows (for example `first-book-opens-first.yaml`), `tools/desktop-vm/checks/dino-open-book.ps1`.

**Code facts (premise check from origin/main 82038463, 2026-11-29):** a plain open does not auto-play today; the only auto-start is the intro's `PlayForIntro` (`ReadingPage.xaml.cs:128`) through `PlayWhenShownAsync` (`:142-150`) and `StartFromPlayAsync` (`:1724`), the same path a Play tap takes (`:1694`). `OnAppearing` runs on every return, so the once-per-open flag is a per-`Load` field (reset in `Load`), hooked on the existing `_appeared` signal (`:998`), never in `OnAppearing`. Intro, demo and onboarding reads (`_introRead`, `_demoRead`, `_onboarding`; `OnboardingListenPage.cs:446, 539`) keep their own start and are excluded, so nothing starts twice.

**Starts after:** none.

## Why

Opening a book should read it straight away. Today `OnAppearing` (`ReadingPage.xaml.cs:994-1018`) has no play call; only the onboarding read auto-plays once its pack is ready (Slice 228). The first step is to confirm on the S21 what a plain open does today.

## Decisions (owner, 2026-11-29)

1. "when we open any book, it should auto play. it should not wait for the user to click play."
2. Accepted in RefineScope: no setting to turn auto-play off.
3. Owner, 2026-11-29, Claude Design canvas (note `noscreen`): this slice has no new screen; the book opens and reads by itself and the reading page looks as today.

## Work

- [ ] 1. Opening a book (from the shelf or any other entry that opens the reading page on a book) starts the read from the page it opens on, as if Play were tapped once the page and its audio are ready. While audio is still loading, the existing loading state shows.
- [ ] 2. Coming back to a page kept alive between visits (`ReadingPage.xaml.cs:1000`), closing a sheet, a lock or the app returning from the background never restarts or double-starts: auto-play fires once per book open.
- [ ] 3. A book whose audio pack is missing or failed behaves as Play does today in that state (no new error path).
- [ ] 4. Android, iOS and the Windows head the same.
- [ ] 5. Tests for item 2's once-per-open rule; flow script: open a book, the first clip starts with no tap.

## Design

No screen change (canvas note `noscreen`): "482 auto-play: the book opens and reads by itself; the reading page looks as today (the Play button simply shows Pause)." Mock: `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/canvas.json`.

## Verification

- S21 and iPhone: open a free book, reading starts without a tap and the button shows Pause; open the book sheet and close it, no second start; lock and unlock, reading carries on as today.

#### Not yet verified

#### Follow-ups
