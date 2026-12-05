### Slice 493 — Desktop test VM: the monthly refresh cleans update leftovers and shrinks the disk file
**Product:** Shared

*Planned.* Owner asked for it 2026-12-01 ("yes" to: write a planned slice that adds cleanup and shrinking to the VM's monthly refresh).

**Touches:** `tools/desktop-vm/New-TestVm.ps1`, `tools/desktop-vm/README.md`, `tools/desktop-vm/CLAUDE.md`

## Why

D: filled up on 2026-12-01 (0.8 GB free on a ~98 GB drive). The desktop test VM's base disk
`D:\ReadTheStupidText-worktrees\_desktop-vm\vm\disk.vhdx` is 25.0 GB (dynamic, 64 GB max), last written 2026-10-28,
the day of the first online rebuild that installed Windows updates into the image
(docs/plan/notes/2026-10-28-desktop-vm-updated-image.md). Before that the image never went online and was smaller. The
`clean` checkpoint's child disk is 0 GB, so nothing has grown since; the size is the update install itself.

Neither the full build nor `-UpdateOnly` removes what Windows Update leaves behind (superseded component-store copies
under `C:\Windows\WinSxS`, the `SoftwareDistribution\Download` cache, Delivery Optimization cache, CBS/DISM logs, temp
files), and nothing ever compacts the dynamic VHDX, so freed space inside the guest is never given back to D:.
`Remove-GuestUpdateLeftovers` (New-TestVm.ps1) only removes the script's own update task and folder.

How much the cleanup frees was **not measured**: mounting the VHDX to look inside needs an elevated shell, which the
planning session did not have. Item 1 measures it.

## Decisions

- The owner's rule stands: the VM is the test VM and is never deleted or rebuilt to save space (owner, 2026-12-01).
- Existing rule kept (`tools/desktop-vm/CLAUDE.md`): `-UpdateOnly` never leaves the VM without a usable `clean`.
- Decided by this session: a dynamic VHDX that is the parent of a checkpoint chain cannot be compacted, so shrinking the
  file means merging every checkpoint into `disk.vhdx`, compacting it, and taking `clean` again. To keep the rule above,
  the base disk is copied aside first when D: has room (file size + 5 GB free); without room the run says so and skips
  only the shrink step (cleanup inside the guest still runs and still helps the next compaction).
- Decided by this session: cleanup and shrink run as part of `-UpdateOnly` (every monthly refresh) and at the end of a
  full build, with a `-SkipCompact` switch to leave the disk file alone. No separate script.

## Work

- [ ] 1. **Measure first (elevated).** Mount `disk.vhdx` read-only, list the big guest folders (`Windows\WinSxS`,
  `Windows\SoftwareDistribution`, `Windows\Logs`, `Windows\Temp`, `ProgramData`, `Users`, `hiberfil.sys`,
  `pagefile.sys`), and write the numbers into this file. Dismount before anything else runs.
- [ ] 2. **Guest cleanup before the checkpoint** (new function, called after `Disable-GuestWindowsUpdate` and before
  `Complete-Build` in both the full build and `Update-CleanImage`): `DISM /Online /Cleanup-Image /StartComponentCleanup
  /ResetBase`, empty `C:\Windows\SoftwareDistribution\Download`, `Delete-DeliveryOptimizationCache -Force`, clear
  `C:\Windows\Temp`, the user temp folder and `C:\Windows\Logs\CBS`, `powercfg /h off`, then `Optimize-Volume
  -DriveLetter C -ReTrim` so the freed blocks reach the VHDX. Each step best effort with a warning
  (`Add-UpdateWarning`), with a progress line per step and a stall limit like every other wait in the script. The
  guest's used space is printed before and after.
- [ ] 3. **Shrink the disk file after the new `clean` is published** (new function at the end of `Update-CleanImage`
  and of a full build): VM off; copy `disk.vhdx` aside when D: has room (else warn and skip the shrink); merge every
  checkpoint (`Remove-VMCheckpoint`, wait for the merge to finish); `Optimize-VHD` on `disk.vhdx` (mode chosen from the
  docs: Full needs the disk mounted read-only, so check with context7 / Microsoft Learn which mode works on an unmounted
  dynamic VHDX); take `clean` again; boot once and run the existing `Assert-WindowsUpdateOff` read-back; delete the copy
  only after that passes. Any failure restores the copy and takes `clean` from it. Print the file size before and after.
- [ ] 4. Fail early with a plain message when the shell is not elevated (Mount-VHD / Optimize-VHD return 0x80070522
  "A required privilege is not held by the client" otherwise).
- [ ] 5. README "Monthly refresh" paragraph and `tools/desktop-vm/CLAUDE.md`: one line each on the cleanup, the shrink,
  `-SkipCompact`, the elevated shell, and the room it needs on D:.

## Verification

- Run `tools/desktop-vm/New-TestVm.ps1 -UpdateOnly` in an elevated shell on the real VM: it ends with `clean` present,
  the VM stopped, Windows Update off, and prints the guest's used space and the `disk.vhdx` size before and after.
  Record both numbers here (before: 25.0 GB file).
- `tools/desktop-vm/Invoke-DesktopTest.ps1` passes one existing desktop flow against the new `clean`.
- `tools/desktop-vm/test-check-dryrun.ps1` still passes.
- Interrupt test: stop the run during the shrink step; the next `-UpdateOnly` (or `Reset-TestVm.ps1`) finds a usable `clean`.
