### Slice 481 — Dino: Next while recording stops, keeps the take and turns the page; Skip hides while recording
**Product:** Dino

*Planned 2026-11-29 from parents' reports, settled with the owner in RefineScope; not started.*

**Touches:** `src/Dino/DinoReader.App/RecordPage.cs`, `src/Dino/DinoReader.App/RecordViews.cs`, `src/Dino/DinoReader.Core/RecordStepRules.cs` (new), `tests/Dino/DinoReader.Tests/`, the Dino record flow scripts under `tools/`.

**Starts after:** none.

## Why

Parents recording their voice tap Next while still recording and expect the page to turn as if they had tapped Stop, kept the take and tapped Next. Today Next and Skip do nothing until the recorder is Idle (`RecordPage.cs:87, 532, 541-544`), and Skip stays drawn but waits (`RecordViews.cs:269`).

## Decisions (owner, 2026-11-29)

1. "they want to click on next and expecting that it goes to the next page as if they clicked stop and accepted the recording and then clicked next."
2. "instead of disabling the skip button, we should simply hid it, but lets keep the next button for now."

## Work

- [ ] 1. Next while Recording: stop the recorder, wait for Stopping to end, keep the take (the same commit a later Next does today, replacing the kept clip), then go to the next page. On the last page the same tap does what Finish does. A take that ends up empty or too short follows today's rule for a stopped empty take.
- [ ] 2. Next during Starting or Stopping waits for the recorder to settle, then does item 1; a second tap while that runs does nothing (one page turn per tap).
- [ ] 3. Skip is not shown whenever the recorder is not Idle (its space kept, so Record and Next do not jump); it comes back at Idle. Onboarding stays as today (no Skip button, `NoSkip`).
- [ ] 4. Windows keys follow the buttons: Right while recording = item 1; S does nothing while Skip is hidden.
- [ ] 5. Android and iOS the same (shared page code); check the iOS PlayAndRecord to Playback switch (`RecordingAudio.ios.cs:19, 52`) is done before the next page plays anything.
- [ ] 6. Tests: Core rule tests for which buttons show per recorder state and what Next does per state; the Dino record flow script gains a "Next while recording" step.

## Design

If the button row changes, it follows the owner's Claude Design mock; until then the row stays as it is, with Skip hidden while recording.

## Verification

- Unit tests above pass.
- S21 and iPhone (or iOS simulator) scripted flow: record on page 1, tap Next while recording, page 2 shows; go back to page 1, Play plays the take. Skip is absent while recording and present at Idle.

#### Not yet verified

#### Follow-ups
