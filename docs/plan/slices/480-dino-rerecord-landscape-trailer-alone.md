### Slice 480 — Dino: record the landscape trailer again, alone on the machine, and make every video recording run alone
**Product:** Dino

*Planned 2026-11-29 from the owner's check of the YouTube trailer, not started.*

**Touches:** `tools/desktop-vm/checks/dino-store-shots.ps1` (`Save-Clip`), `tools/desktop-vm/Invoke-DesktopTest.ps1`, the recording lock in `tools/` (new or in `tools/emulator/common.ps1`), the phone and emulator video-recording scripts under `tools/phone/`, `tools/emulator/`, `tools/dino/promo/**` that record, `tools/dino/promo/store-landscape/README.md`, `tools/CLAUDE.md`, `docs/plan/slices/291-store-listings-and-screenshots.md` (its Dino Microsoft Store media and Play video block).

**Starts after:** none.

## Why

The owner watched the trailer on YouTube (unlisted `5-XsKgwvaA4`, the Play preview video; the same render is the Microsoft Store trailer in submission 1152921505702529774) on 2026-11-29: "the recording is very bad. it breaks from point to point probably because at the same time the other tasks were doing other work."

The footage came from Slice 434's VM run 13 (`dino-store-shots`), taken while other sessions were building and testing on the same PC. `Save-Clip` (`tools/desktop-vm/checks/dino-store-shots.ps1:190-209`) grabs a PNG every 1/10 s; when a grab is late it copies the previous frame and only counts it (`$slow`), so a loaded host turns into frozen frames and jumps, and the check still passes.

## Decisions (owner, 2026-11-29)

1. Record the trailer again.
2. Every video recording (VM, emulator, phone, any promo footage) runs alone on the machine and the VM: no builds, tests, emulators or other VM runs at the same time.

## Work

- [ ] 1. **A recording lock.** One machine-wide lock that a recording takes, which waits until no build lock, device lock, emulator or other VM run is held, and which every build, flow run and VM run waits on while a recording holds it. Every script that records video takes it (`dino-store-shots` footage, any `screenrecord`/ffmpeg capture under `tools/`). Self-test in the tools self-tests.
- [ ] 2. **A choppy recording fails.** `Save-Clip` fails the check (non-zero, naming the clip) when more than 2% of a clip's frames were repeated for speed, instead of only counting them; the count is printed per clip. Same check for any other footage recorder that pads late frames.
- [ ] 3. Re-record the landscape footage with `Invoke-DesktopTest.ps1 -App dino -Check dino-store-shots` alone on the machine (item 1's lock held), every clip at 0 repeated frames or within item 2's limit; then `media-review` checks the clips and the render for jumps across the whole recording.
- [ ] 4. Render the 1920 x 1080 trailer and thumbnail again from `tools/dino/promo/store-landscape/` and pass `store-size-check.ps1` (`windows-trailer`, `windows-thumbnail`).
- [ ] 5. Upload the new render to YouTube (unlisted, made for kids, through Slice 435's script). Prepare, but do not send, the Play preview-video change and the Microsoft Store trailer replacement: both are store writes that go only on the owner's own ask that turn (`home/rules/store-publishing.md`). Read first whether Microsoft Store submission 1152921505702529774 is still in certification and whether Play has a change in review, and tell the owner in one line what would be sent, where, and what it would replace, with the console links. After the owner's go, push through the `store-listing` agent and read back; take the old YouTube video `5-XsKgwvaA4` down (private) only once Play shows the new one.
- [ ] 6. Record the new video id, the Play edit and the Microsoft Store submission in Slice 291's file.

## Verification

- Item 1's self-test: a build or flow run started while the recording lock is held waits; a recording started while a build runs waits.
- `media-review` on the new clips and render finds no frozen or jumping stretch; the run log shows each clip's repeated-frame count within the limit.
- Play's video field and the Microsoft Store trailer read back as the new video (after the owner's go).

#### For CLAUDE.md

- `tools/CLAUDE.md`: the rule below is added in this plan PR; item 1 adds the lock's name and how to take it.

#### Not yet verified

#### Follow-ups
