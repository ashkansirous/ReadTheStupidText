### Slice 488 — Dino: the onboarding's listening page offers the music and non-stop reading options
**Product:** Dino

*Planned 2026-11-29 from the owner's addition in RefineScope; not started.*

**Touches:** `src/Dino/DinoReader.App/OnboardingListenPage.cs`, `src/Dino/DinoReader.App/OnboardingSteps.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/`, the Dino onboarding flow script under `tools/`.

**Starts after:** Slice 484 (music settings) and Slice 487 (non-stop reading settings).

## Why

New parents should find the music and non-stop reading during setup.

## Decisions (owner, 2026-11-29)

1. "we need to add them in the on boarding! the loop and music should be options we show on the 1 page we read from the books."

## Work

- [ ] 1. On the onboarding page where Dino reads a book page (`OnboardingListenKind.Listen`, step 4), show the music on/off option (default on) and the non-stop reading option (Off / Same book / Next book), writing the same settings Slices 484 and 487 use.
- [ ] 2. Turning music on there plays it under that page's read at the owner's loudness, so the parent hears it; turning it off stops it.
- [ ] 3. The demo read is still not counted (`DemoReadCounting`).
- [ ] 4. Android, iOS and the Windows head the same.
- [ ] 5. The onboarding flow script covers both options.

## Design

That page with the two options follows the owner's Claude Design mock exactly.

## Verification

- S21 and iPhone: fresh install, onboarding step 4 shows both options; what is picked there shows in Settings afterwards.

#### Not yet verified

#### Follow-ups
