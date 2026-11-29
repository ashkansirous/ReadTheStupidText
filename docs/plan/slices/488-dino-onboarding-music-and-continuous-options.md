### Slice 488 — Dino: the onboarding's listening page offers the music and non-stop reading options
**Product:** Dino

*Planned 2026-11-29 from the owner's addition in RefineScope; not started. Reworked 2026-11-29 to the owner's Claude Design mock (ON1): the page offers the music switch and tells about non-stop reading; non-stop reading is not a choice here.*

**Touches:** `src/Dino/DinoReader.App/OnboardingListenPage.cs`, `src/Dino/DinoReader.App/OnboardingSteps.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/`, the Dino onboarding flow script under `tools/`.

**Starts after:** Slice 484 (music settings). (Slice 487 is dropped: the card only points to Settings and writes no non-stop setting.)

## Why

New parents should find the music and non-stop reading during setup.

## Decisions (owner, 2026-11-29)

1. "we need to add them in the on boarding! the loop and music should be options we show on the 1 page we read from the books." (Changed by decision 2: only the music is an option.)
2. Owner, 2026-11-29, Claude Design canvas (ON1): the onboarding Listen page shows only the music switch as a choice (heard at once under the page). Non-stop reading is not a choice in onboarding.
3. Owner, 2026-11-29, Claude Design canvas (ON1): a bright yellow card under the switch tells about non-stop reading ("Dino can keep reading: book after book, or the same one again, with the music never stopping. Turn it on any time in Settings."), with a slowly turning, glowing loop badge and a soft light sweep, both off under reduce motion.

## Work

- [ ] 1. On the onboarding page where Dino reads a book page (`OnboardingListenKind.Listen`, step 4), show the music switch ("Soft music while Dino reads", default on), writing the same setting as Slice 484's music page (MU2). Under it show the non-stop info card (no switch, no choice; it points to Settings). ~~The non-stop reading option (Off / Same book / Next book)~~ (the mock supersedes this: it is a card, not a choice, so this page writes no `dino.continuous.*` setting).
- [ ] 2. Turning music on there plays it under that page's read at the owner's loudness, so the parent hears it at once; turning it off stops it.
- [ ] 3. The info card's loop badge turns slowly and glows and a soft light sweeps across the card; both stop when the device's reduce-motion setting is on (the card then shows still).
- [ ] 4. The demo read is still not counted (`DemoReadCounting`). Continue still wakes when the page ends.
- [ ] 5. Android, iOS and the Windows head the same.
- [ ] 6. The onboarding flow script covers the music switch (on by default, off stops it, the pick shows in Settings afterwards) and that the info card shows.

## Design

Mock: Claude Design canvas "Dino Reader 2026-11-29 Music, Non-stop Reading and Recording", copy in `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/` (index in `docs/design/dino-reader/README.md`, last section), board ON1 (`Onboarding.dc.html`, interactive: the switch works). Visual values (colours, sizes, the animation timings, copy) are read from that file, not repeated here. The canvas note `onb` ("the two options ... What is picked here") predates the owner's change and is superseded by ON1's caption.

- ON1 (1 frame): step 4 as today ("Step 4 of 5 · Listen", "Listen to Dino read", "Every character has its own voice, and Dino reads with feeling.", the demo page text) with one small block above Continue: the music switch row "Soft music while Dino reads" (on by default) and under it the bright yellow card "Dino can keep reading" / "Book after book, or the same one again, with the music never stopping. Turn it on any time in Settings." with the coral loop badge (slow turn and glow) and the light sweep. "Continue" stays where it was.
- The demo page text and the picture are stand-ins for the real demo page.

New strings (all languages; language rule, `src/Dino/DinoReader.App/CLAUDE.md`; layout never mirrors): "Soft music while Dino reads", "Dino can keep reading", "Book after book, or the same one again, with the music never stopping. Turn it on any time in Settings."

**Plan changed to match the mock (2026-11-29):**
- Item 1 no longer offers the non-stop option (Off / Same book / Next book); it shows the info card. Mock line: "It is not a choice here, since the demo is one page and no book ends; it points to Settings".
- Starts after: Slice 487 is dropped, 484 is kept (the card writes no non-stop setting).
- Old Design line ("follows the mock exactly") is replaced by the section above.

## Verification

- S21 and iPhone: fresh install, onboarding step 4 shows the music switch (on, music heard under the page) and the info card; turning the switch off stops the music and shows Off in Settings afterwards; with reduce motion on, the card is still.

#### Not yet verified

#### Follow-ups
