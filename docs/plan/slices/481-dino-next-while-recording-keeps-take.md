### Slice 481 — Dino: Next while recording stops, keeps the take and turns the page; Skip hides while recording
**Product:** Dino

*Planned 2026-11-29 from parents' reports, settled with the owner in RefineScope; not started. Reworked 2026-11-29 to the owner's Claude Design mock (RC1): the buttons depend on the step's state, and while recording only Stop shows.*

**Touches:** `src/Dino/DinoReader.App/RecordPage.cs`, `src/Dino/DinoReader.App/RecordViews.cs`, `src/Dino/DinoReader.Core/RecordStepRules.cs` (new), `tests/Dino/DinoReader.Tests/`, `src/Dino/DinoReader.App/GrownUpHeader.cs` (Back and Done per state: `BackVisible`, `ButtonVisible`), `src/Dino/DinoReader.App/Platforms/Windows/RecordFocus.cs`, `src/Dino/DinoReader.App/Platforms/iOS/RecordingAudio.ios.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.Record.cs`, `tools/desktop-vm/checks/dino-record.ps1`, `.maestro/dino/*record*.yaml`.

**Code facts (premise check from origin/main 82038463, 2026-11-29):** the button row is `RecordViews.Controls` (`RecordViews.cs:270-300`, left/middle/right slots; the `NoSkip` transparent `BoxView` is the keep-the-space pattern); Skip is drawn but disabled at `RecordViews.cs:287`. Back and Done live in `GrownUpHeader` (`RecordPage.cs:158` sets Done). Hiding Back while recording also means `OnBackButtonPressed` (`RecordPage.cs:263`) and the swipe-back (`:582`) ignore input then. The Windows keys are `HandleRecordKey` (`RecordPage.cs:1242`): Esc leaves even while recording today (`:1249`) and must do nothing while recording.

**Starts after:** none.

## Why

Parents recording their voice tap Next while still recording and expect the page to turn as if they had tapped Stop, kept the take and tapped Next. Today Next and Skip do nothing until the recorder is Idle (`RecordPage.cs:87, 532, 541-544`), and Skip stays drawn but waits (`RecordViews.cs:269`). The mock fixes this by making the buttons follow the state, so there is no Next to tap while recording.

## Decisions (owner, 2026-11-29)

1. ~~"they want to click on next and expecting that it goes to the next page as if they clicked stop and accepted the recording and then clicked next."~~ (replaced by the mock: no Next shows while recording; Stop is the only button, then Next appears. Kept as the parents' report.)
2. "instead of disabling the skip button, we should simply hid it, but lets keep the next button for now." (Skip is hidden, as before; the "keep Next" part is replaced by decision 3.)
3. Owner, 2026-11-29, Claude Design canvas (note `rec`): record buttons per state, on every line and step. Not recorded: Skip + Record. Recorded: Record again + Next (Finish on the last step). Recording: Stop only (Skip, Next, Back and Done all hidden).
4. Owner, 2026-11-29, Claude Design canvas: Skip and Next are never shown together. Hidden buttons keep their space, so nothing jumps.
5. Owner, 2026-11-29, Claude Design canvas: the Windows keys follow the visible buttons only; nothing but Stop works while recording.

## Work

- [ ] 1. ~~Next while Recording stops, keeps the take and turns the page~~ (the mock supersedes this: Next is hidden while recording). Core `RecordStepRules` (pure, tested): per step state (not recorded, recorded, recording) which buttons show and are active: not recorded = Skip + Record; recorded = Record again + Next (Finish on the last step); recording = Stop only, with Back and Done hidden too. Starting and Stopping count as recording (Stop only); when Stopping ends the row becomes the recorded row, or the not-recorded row if the take ended up empty or too short (today's rule for a stopped empty take).
- [ ] 2. ~~Next during Starting or Stopping waits~~ (the mock supersedes this: nothing but Stop shows then, so there is no Next to tap). Next on a recorded step commits the kept clip as it does today (replacing the kept clip) and goes to the next page; on the last step the same button reads Finish and does what Finish does.
- [ ] 3. Hidden buttons keep their space (Back, Done, Skip, Next, Record again each keep their slot), so Record, Stop and Next do not jump between states. Onboarding stays as today (no Skip button, `NoSkip`; its not-recorded row shows Record only, the Skip slot kept).
- [ ] 4. Windows keys follow the visible buttons: a key whose button is hidden does nothing (S while Skip is hidden, Right while Next is hidden, every key but Stop while recording).
- [ ] 5. Android and iOS the same (shared page code); check the iOS PlayAndRecord to Playback switch (`RecordingAudio.ios.cs:19, 52`) is done before the next page plays anything.
- [ ] 6. Tests: Core rule tests for the buttons shown per step state (including the last step and onboarding); the Dino record flow script follows the rule (RC1): Stop is the only control while recording, then Next shows, and Skip and Next are never on screen together.

## Design

Mock: Claude Design canvas "Dino Reader 2026-11-29 Music, Non-stop Reading and Recording", copy in `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/` (index in `docs/design/dino-reader/README.md`, last section). Board RC1 (`Main.dc.html`, caption "Recording, only Stop") and the canvas note `rec` in `canvas.json`. Visual values (colours, sizes, copy) are read from those files, not repeated here.

- RC1 (1 frame): the record page of "Line 4 of 44" while recording: the red ring and the running time ("0:04") say it is recording; Stop is the only button; no Skip, Next, Back or Done, their spaces kept. Tap Stop to finish the take; then Next shows (the recorded row, drawn on RC3 of Slice 486).
- The other two states (not recorded, recorded) are drawn on RC2 and RC3 (Slice 486) and follow the same note.
- No new strings.

**Plan changed to match the mock (2026-11-29):**
- Old Decision 1 (Next while recording turns the page) is marked replaced; the parents' report stays in Why. Mock line: "While recording, only Stop shows: no Skip, no Next, no Back, no Done".
- Old Work items 1, 2 and 4 (Next while Recording or Starting/Stopping, Right key = Next) are superseded by the per-state button rule and the keys-follow-buttons rule. Old item 3 (hide Skip when not Idle) is widened to the full table and the kept spaces. Items 5 and 6 are kept; tests and the flow script now follow RC1.

## Verification

- Unit tests above pass.
- S21 and iPhone (or iOS simulator) scripted flow: on a line not yet recorded, Skip and Record show; tap Record, only Stop shows (no Back, Done, Skip, Next); tap Stop, Record again and Next show (Finish on the last step) and Skip is gone; Next turns the page; go back, Play plays the take. Windows: while recording only the Stop key works.

#### Not yet verified

#### Follow-ups
