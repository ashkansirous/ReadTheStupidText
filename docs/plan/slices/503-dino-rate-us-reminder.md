# Slice 503 — Dino: ask parents for a store rating after grown-up unlock
**Product:** Dino

*Planned.*

**Starts after:** the owner's Claude Design mock for the rating popup is copied into `docs/design/` (`import-claude-design`); its layout and words then replace the draft wording below (the mock trumps the plan; see the *Watch* line in `plan.md` *Outstanding work*).

**Touches:** `src/Dino/DinoReader.App/RateReminder/` (new), `src/Dino/DinoReader.App/GrownUpGate.cs`, `src/Dino/DinoReader.App/GrownUpMode.cs`, `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.App/Platforms/Android/StoreUpdater.android.cs`, `src/Dino/DinoReader.App/Platforms/iOS/StoreUpdater.ios.cs`, `src/Dino/DinoReader.App/Platforms/Windows/StoreUpdater.windows.cs`, `src/Dino/DinoReader.App/Platforms/Android/RateOpener.android.cs` (new), `src/Dino/DinoReader.App/Platforms/iOS/RateOpener.ios.cs` (new), `src/Dino/DinoReader.App/Platforms/Windows/RateOpener.windows.cs` (new), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, `tests/Dino/DinoReader.Tests/RateReminder/` (new)

**Why:** the owner wants more store ratings for Dino, asked of parents only, never of children and never every time (owner, 2026-12-04: "I dont want to do it every time and definitly not to children ... it should only hapen when the app is unlocked (parents involved). the design will come from claude desing"). The owner asked whether the app can know if the user already rated. Checked 2026-12-04:
- **Google Play:** no API says whether a user reviewed, nor whether the in-app review dialog showed; its quota is undocumented. Play's policy forbids asking a question ("Do you like the app?") before the rating button, and says a button should open the Play Store listing rather than start the in-app review flow.
- **Apple:** `requestReview` shows at most 3 times in 365 days, must not be called from a button tap, and never reports whether the user rated. A button may open `https://apps.apple.com/app/id6825053435?action=write-review`. Guideline 5.6.1 forbids custom review prompts that replace Apple's; a link to the store's own review page is allowed. Dino is not in the Kids Category (Slice 291), so guideline 1.3's parental gate is not required, but the popup sits behind the grown-up gate anyway.
- **Microsoft Store:** `StoreContext.RequestRateAndReviewAppAsync` shows the Store's own rating dialog; its result's `WasUpdated` is true when the user saved a rating or review. So only Windows can tell; there the app can stop asking.

**Decisions (owner, 2026-12-04: "agree with all your suggestions"):**
1. **Wording:** a plain request with no question, e.g. "Dino is made by a tiny team. A rating on Google Play / the App Store / the Microsoft Store helps other parents find it." Buttons **Rate Dino**, **Not now**, **Don't ask again**. The same wording on every store; only the store name changes. The Claude Design mock may change layout and words but never adds a "do you love Dino?" question (store policy).
2. **When it stops:** for good after **Rate Dino** or **Don't ask again**. **Not now** restarts the wait.
3. **Timing:** it waits until both are true: at least 14 days since install (or since the last time it showed), and at least 10 opens since then. An open is an app start, or a return after being away long enough that grown-up mode re-locked (`AwayTracker.DefaultThreshold`, `App.xaml.cs:68`). It shows only right after a parent passes the grown-up gate (`GrownUpGate.RequestAsync`), never in child mode, and the grown-up lock timer pauses while it is on screen (`LockHolds.WhileAsync`).
4. **Form:** a popup right after unlock, over the page the parent unlocked.
- **Rate Dino per platform** (decided by this planning session): Android opens the Play listing (`market://details?id=` then the web listing, as `StoreUpdater.android.cs` does). iOS opens the `action=write-review` App Store link. Windows calls `RequestRateAndReviewAppAsync`; the reminder stops for good in all cases once Rate Dino is tapped (decision 2), and `WasUpdated` is logged only.
- Android and iOS in this slice with the same behaviour; the Windows head too.

**Work:**
- [ ] 1. `RateReminder/RateReminderSchedule.cs` (new, no MAUI types, linked into `DinoReader.Tests` like `BusyGuard.cs`): state = first-day, last-shown day, opens since then, stopped flag; `ShouldShow(now)`, `CountOpen()`, `OnRate()`, `OnNotNow(now)`, `OnNeverAsk()`. Stored through `Preferences` under named key constants (`dino.rate.*`). Tests: 14 days with 9 opens, 13 days with 10 opens, and 14 days with 10 opens (the only one that shows); Not now restarts both counts; Rate and Don't ask stop for good; a missing first-day is set at the first open, never backdated.
- [ ] 2. Count opens: the app start in `App.xaml.cs` (beside `CountLaunchAsync`) and the re-lock return (where `GrownUpMode.Leave()` runs after `AwayTracker.DefaultThreshold`). One count per start or return, not per resume.
- [ ] 3. `RateReminder/RatePopup.cs` (new): the popup from the design mock (or, until then, the draft wording in `DisplayAlertAsync`-style form). Every word from `AppResources` (new keys, all languages Dino ships; `NoHardCodedUiTextTests`), the store name chosen per platform. Shown from `GrownUpGate` right after a pass when `ShouldShow` is true, inside `LockHolds.WhileAsync`. Never shown from child mode or before the gate.
- [ ] 4. Android task: `RateOpener.android.cs` opens `market://details?id=<AndroidPackageId>`, falling back to the web listing; reuse the constants in `StoreUpdater.android.cs`.
- [ ] 5. iOS task: `RateOpener.ios.cs` opens `https://apps.apple.com/app/id6825053435?action=write-review` through `Launcher.Default.OpenAsync`; reuse the App Store id already in `StoreUpdater.ios.cs`.
- [ ] 6. Windows task: `RateOpener.windows.cs` calls `StoreContext.GetDefault().RequestRateAndReviewAppAsync()` (check its shape with context7 first); falls back to `ms-windows-store://review/?ProductId=9N9VHRLCZXN5` on an error status.
- [ ] 7. Test hook (Debug only, `Testing/`): a way to force `ShouldShow` true so device flows reach the popup without waiting 14 days.

**Verification:**
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`: the schedule tests above, and `NoHardCodedUiTextTests` passes with the new strings.
- Android (S21): with the test hook, unlock grown-up mode; the popup shows. Rate Dino opens the Play listing for Dino. A second unlock shows nothing. Child mode never shows it.
- iOS: the same flow; Rate Dino opens the App Store write-review page for Dino.
- Windows head: the same flow; Rate Dino shows the Microsoft Store rating dialog.
- Not now: the popup does not return on the next unlock (the counts restarted).
