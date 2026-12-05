# Slice 504 — Dino: for ages 1 to 9, in Apple's Kids category, and the iOS resubmission
**Product:** Dino

*Planned. **Priority: first** (owner, 2026-12-05: "plan it as priority but dont do it"). Take it before every other planned Dino slice.*

**Touches:** `src/Dino/DinoReader.Core/StoreFilter.cs`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/CLAUDE.md`, `tests/Dino/DinoReader.Tests/StoreFilterTests.cs`, `worker/sonos.ts`, `worker/sonos-labels.ts`, `worker/sonos.test.mjs`, `worker/sonos-shelves.test.mjs`, `worker/catalogue.test.mjs`, `worker/entitlements.test.mjs`, `site/dino/index.html`, `site/dino/privacy.html`, `docs/store-listings/dino/`, `docs/store-listings/screenshots/captions.json`, `docs/store-listings/screenshots/dino/`, `tools/emulator/test-store-captions.ps1`, `.maestro/dino/needs-file/store-shot-phone.yaml`, `.claude/agents/dino-story-writer.md`, `.claude/agents/dino-story-reviewer.md`, `.claude/skills/create-dino-story/SKILL.md`, `.claude/skills/create-dino-story/prompts.md`, `.claude/skills/dino-storytelling/SKILL.md`, `.claude/skills/store-listing/SKILL.md`, `tools/dino/promo/linkedin/b-bedtime/POST.md`, `docs/plan/slices/283-dino-sonos-music-service.md`, `docs/plan/slices/437-dino-sonos-browse-shelves.md`

## Why

Apple rejected Dino iOS 1.137.2 on 2026-12-04 (submission `86dc1e04-fbc5-4db2-b774-89ba0823f880`, reviewed on an iPad Air 11-inch M3) under **Guideline 2.3.8 Accurate Metadata**: the App Store name "Dino: Kids Books & Stories" says "Kids", but the app was not in the Kids category. Apple's fix: remove such terms from the name, subtitle, icon and screenshots, or select "Made for Kids". The same name was already live and approved with 1.136.0 and 1.136.5 (App Store Connect API read 2026-12-05: the READY_FOR_SALE app info has en-US name "Dino: Kids Books & Stories"), so a new reviewer applied the rule this time; 1.137.2 only changed the icon (owner, 2026-12-05).

The owner then decided Dino is for children aged **1 to 9** (was 3 to 9) and agreed to every recommended answer (owner, 2026-12-05, "agree to all"):

## Decisions (owner, 2026-12-05)

1. **Apple Kids category ON** ("Made for Kids"), age band **"5 and under"** (Apple offers one band only: 5 and under, 6-8, 9-11). The name "Dino: Kids Books & Stories" stays. This replaces the 2026-11-09 "Kids Category: off for now" (Slice 291, `docs/store-listings/dino/appstore.md:70`). Apple's guideline 1.3: the rules keep applying "in subsequent updates, even if you decide to deselect the category"; no links out or purchases outside a parental gate; no personal or device data to third parties; no third-party analytics or ads.
2. **Book shelves become "1-5" and "6-9"** (were 3-5 and 6-8). Every book stays on the shelf it is on now; book ranges in `book.json` are not changed. Sonos shows the same shelves.
3. **Story-writing rules unchanged.** Only the named age becomes 1 to 9 (writer, reviewer, storytelling and create-dino-story files, and the picture prompt). No board-book style.
4. **Store text and screenshots say 1 to 9** in every language on Google Play, the App Store and the Microsoft Store, and the screenshot caption "For ages 3 to 9" changes. iOS goes back to review together with the App Store changes. Before each store write, read whether something is already in review there and say if the write would replace it. The store writes themselves still go only on the owner's own message in that turn (`home/rules/store-publishing.md`): the slice prepares everything and stops at the push with the console links.

## Facts checked on origin/main (2026-12-05, ground-in-code)

- No in-app string states 3-9; the store shows each book's own range (`StorePage.xaml.cs:301`, `AgesOf`). Bands are `StoreAgeBand` `UpTo5`, `From6To8`, `From9To12` (`src/Dino/DinoReader.Core/StoreFilter.cs:4-10`); `EveryBookJsonRange_FitsExactlyOneBand` enforces 3-5 / 6-8 (`src/Dino/DinoReader.App/CLAUDE.md:122`).
- Sonos builds "Ages 3–5" from the per-book range (`worker/sonos.ts:264`, `worker/sonos-labels.ts:110`).
- Third-party SDKs: only Play App Update and Play Billing (`DinoReader.App.csproj:173,175`); crash reports and usage counts are our own Worker. Purchases sit behind `GrownUpGate` (Slice 346). Not traced call by call: the Launcher calls in `AndroidPurchases.cs:114,116`, `IosPurchases.cs:122,203`, `WindowsPurchases.cs:79,223`, `StorePage.xaml.cs:599,602`, and `SonosLinkPage.xaml.cs:165` (opened from a Sonos link code, `App.xaml.cs:110-116`).
- Places that say 3-9: 8 lines in `.claude` agents and skills, the Dino store listing files (App Store, Play, Microsoft, subscriptions, about 11 language files in digits; `ja` and `ar` need a by-hand read), `captions.json:89` (screenshot 6, asserted by `tools/emulator/test-store-captions.ps1:70`), `site/dino/index.html:8,119,121`, `site/dino/privacy.html:32`, Sonos service text (Slice 283:211) and shelves (Slice 437), the LinkedIn post draft.
- Google Play's target-audience age groups are not recorded in the repo: read them in Play Console before item 6.

## Work

- [ ] 1. **Kids-category gate audit (Android and iOS).** Trace every outbound link, purchase and store-review call a child can reach to a `GrownUpGate` check, on both platforms; the Sonos link page and the Launcher calls above first. Anything not gated gets gated in this slice (Android and iOS together). Record the list, call by call, here.
- [ ] 2. **Shelves 1-5 and 6-9 (Android, iOS and Windows share `DinoReader.Core`).** `StoreAgeBand` becomes up-to-5 (chip "1–5") and 6-to-9 (chip "6–9"); drop `From9To12` (no book uses it). `EveryBookJsonRange_FitsExactlyOneBand` and `StoreFilterTests` follow; the `src/Dino/DinoReader.App/CLAUDE.md:122` rule says `1-5` or `6-9`. Chip label strings in all languages.
- [ ] 3. **Sonos shelves** "Ages 1–5" and "Ages 6–9" in `worker/sonos.ts` / `sonos-labels.ts` and their tests; Slice 437's and 283's text updated; the Sonos service description says 1 to 9 (a portal edit goes to *Outstanding work* with its link if no API).
- [ ] 4. **Writing guidance and picture prompt**: 3-9 becomes 1-9 in the 8 `.claude` lines listed above; rules unchanged.
- [ ] 5. **Site**: `site/dino/index.html` (meta and the "For ages" line) and `site/dino/privacy.html:32`, plus a short Kids-category line in the privacy page if Apple's rules need one (no third-party data; check the wording against 5.1.4).
- [ ] 6. **Store text in the repo** through the `store-listing` agent (draft mode): every Dino listing file and language, subscriptions included, 3 to 9 becomes 1 to 9; `appstore.md` declarations: Kids Category ON, band 5 and under, `isOrEverWasMadeForKids` true. The `store-listing` skill's lines 66 and 128 follow.
- [ ] 7. **Screenshots**: caption 6 "For ages 1 to 9. No ads." in `captions.json` (all languages) and `test-store-captions.ps1`; re-render the captioned sets by the existing scripted flow and check them (media check).
- [ ] 8. **Prepare the store writes and stop**: read live state (App Store version 1.137.2 REJECTED and anything in review; Play's pending edit or review; Microsoft submission in certification), then tell the owner in one line per store what would be sent and what it would replace, with the deep links: App Store age rating with "Made for Kids" / "5 and under", App Store text in 14 locales, Play text and target audience, Microsoft text, screenshots. On the owner's go that turn: push through the `store-listing` agent, read back, then resubmit 1.137.2 for App Review (new `reviewSubmissions`, add the version, `submitted: true`) and reply on the rejection thread that the app is now in the Kids category. If 1.137.2's screenshots are locked, the new screenshots go with the next version (*Outstanding work* line).

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (StoreFilter and band tests), `node --test worker/` Sonos tests.
- Device: Store tab on Android (S21) and iOS (CI simulator flow) shows chips "1–5" and "6–9" and every book on its shelf; the gate audit's links each ask for the grown-up gate.
- Live read-back after the owner's go: App Store Connect age rating declaration shows Made for Kids, band 5 and under; listing text 1 to 9 in every locale on all three stores; the review submission is WAITING_FOR_REVIEW. Apple's answer is a *Watch* line, not part of this slice.
- `git grep -n -E "3 to 9|3-9|3–9" origin/main -- .claude site docs/store-listings worker src` finds only history.
