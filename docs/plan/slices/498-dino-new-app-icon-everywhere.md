# Slice 498 — Dino: the new app icon everywhere (app, stores, site, promo media)
**Product:** Dino

*Built 2026-12-02: items 1-8 merged as PR #1515 (bf5f9cb79); the preview videos were re-run 2026-12-02 (Watch done); item 9 (stores) done for what this slice owns (below). Remaining store steps are Watch lines in plan.md, not this slice's work.* The owner: "I want to change all the places I used the old logo. in the app store, google play, windows partners, my own website, the apps logo, the pages in the app that has the logo and basically anything else that used the old one. this should be top priority cause if I dont update it firts, when I run all waves later, it would build my teasars and youtube videos with the old icon and all work will go to shit".

**Top priority:** the next wave builds this before any promo or YouTube slice. Slices 435 and 473 carry `**Starts after:** Slice 498`.

**Touches:** `docs/store-listings/screenshots/dino/play-feature-graphic.png`, `src/Dino/Branding/dino-icon-full.png` (new), `tools/dino/icon/` (new), `src/Dino/DinoReader.App/Platforms/Android/Resources/mipmap-*/ic_launcher*`, `src/Dino/DinoReader.App/Platforms/iOS/Resources/Assets.xcassets/AppIcon.appiconset/*`, `src/Dino/DinoReader.App/Platforms/Windows/Assets/*.png`, `src/Dino/DinoReader.App/Resources/Images/dino_icon.png`, `src/Dino/DinoReader.App/Resources/Images/dino_wait.png`, `site/dino/icon.png`, `docs/DEPLOYING.md`, `tools/dino/promo/store/assets/images/dino-icon.png`, `tools/dino/promo/linkedin/*/assets/images/dino-icon.png`, `tools/dino/promo/store/variants/*`, `tests/Dino/DinoReader.Tests/` (an icon check), `src/Dino/DinoReader.App/CLAUDE.md`, `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md`, `src/Dino/DinoReader.App/DinoReader.App.csproj` (comments only), `src/Dino/DinoReader.App/Platforms/Windows/Package.appxmanifest` (comment only), `.github/workflows/dinoreader.yml` (path filter), this file.

## The new icon

`src/Dino/Branding/dino-icon-full.png`: 1254x1254, RGB with no transparency. The owner made it in ChatGPT on 2026-12-02 from the old "Book hug" dino, with the legs and tail back inside the frame. It becomes the one source for every copy below; `docs/design/dino-reader/icons/` stays as history. The art fills the frame almost to the edges (the hat near the top, the tail touching the right edge low down), so a circle or rounded-corner crop cuts parts off.

The picture is not in git yet: the plan PR stays docs-only, so item 1 adds it, copied byte for byte from the owner's file in the primary checkout (`D:\ReadTheStupidText\src\Dino\Branding\dino-icon-full.png`, untracked, 1,785,333 bytes), and the reviewed slice PR carries it.

## Decisions

- **Android adaptive icon: cut-out dino** (owner, 2026-12-02, RefineScope answer "Cut-out dino"). The dino is cut out of the picture and placed whole inside the 66dp safe zone of the adaptive icon, over a simpler night sky with the moon as the background layer. The same cut-out makes the monochrome (themed) icon.
- **YouTube channel picture: the dino** (owner, 2026-12-02, RefineScope answer "Use the dino"). The channel "Dino: Kids Books & Stories" changes from the Elinsoft "E" to the new icon; the "E" stays only in the video credits. This is done in Slice 435 item 7, which uses this slice's output.
- Decided by this session: one script makes every copy from the source, so the next change is one command. iOS dark = the cut-out on transparent; tinted = a grayscale version of the cut-out. Windows wide tile and splash screen = the cut-out centred on the #FFD9BF background (the manifest's splash colour). The posted LinkedIn films stay as they are; only their source copies change. Store pages are prepared, never pushed, by this slice (store-publishing rule).
- The csproj keeps leaving out `MauiIcon` and `MauiSplashScreen` (`DinoReader.App.csproj:67-82,138-141`): the script writes the hand-made sets in place.

## Work

- [x] 1. `tools/dino/icon/make-icons.*` (new; match the repo's existing image tooling, e.g. PowerShell + ImageMagick or Node + sharp, whichever `tools/dino/promo` already uses): reads `src/Dino/Branding/dino-icon-full.png`, makes the cut-out (dino on transparent, by background-key and manual mask check), and writes every file in items 2-6. Re-running it changes nothing (same bytes). A README in the folder lists every output. *Built: `make-icons.mjs` (Node + sharp, as `sonos-art/make-art.mjs`) plus the hand-traced `dino-mask.svg`: a colour key cannot tell the cream belly, white hat and pale page edges from the cream moon, so the outline was traced once from zoomed crops and checked on a contact sheet (`--sheet <png>`); the script shrinks it about 3 px. It also writes `icon-files.json` (the manifest the test reads) and `old-icon-hashes.txt` (SHA-256 of the replaced Book hug pictures, from `origin/main`). Second run: 0 files written.*
- [x] 2. **Android** (`mipmap-{m,h,xh,xxh,xxxh}dpi`): `ic_launcher_foreground` (cut-out inside the 66dp safe zone of the 108dp canvas), `ic_launcher_background` (simple night sky with moon), `ic_launcher_monochrome` (cut-out silhouette), and the pre-masked legacy `ic_launcher` and `ic_launcher_round` regenerated from the same layers (not resized from the old ones). `mipmap-anydpi-v26/*.xml` unchanged unless a layer name changes.
- [x] 3. **iOS** `AppIcon.appiconset`: `AppIcon-1024-light` (the full picture, no transparency, as Apple requires), `-dark` (cut-out on transparent), `-tinted` (grayscale cut-out on black); `Contents.json` unchanged.
- [x] 4. **Windows** `Platforms/Windows/Assets`: every Square44/71/150/310, StoreLogo, Wide310x150, SplashScreen at scale 100-400, and the Square44 targetsize 16/24/32/48/256 unplated set, at their exact current pixel sizes. Square ones from the full picture; wide and splash from the cut-out on #FFD9BF; the small unplated targetsizes from the cut-out on transparent.
- [x] 5. **In the app:** `Resources/Images/dino_icon.png` from the new icon (it shows in the close question, first books, first run, shelf header, store and update pages, mostly AspectFill in a rounded frame, so check the rounded crop on each page shows the head and book). `dino_wait.png` (the waiting dino, `DinoWait.cs`) only if it is the old icon art: if it is, redraw it from the cut-out; if it is its own picture, leave it and say so here. *Decision (opened at small size next to `dino_icon.png`): `dino_wait.png` IS the old icon art (the same 1024 Book hug tile, same gradient corner pixels), drawn by `HoppingImage` as an 84 dp picture clipped to radius 22. So it is replaced by the new full picture, not a cut-out: the old file was a whole tile and the hop needs one. Checked on the contact sheet: the circle crop (the harshest frame) and the 30 % and 20 % rounded crops all keep the hat, head, book, feet and tail; the hat pompom and tail tip are the closest to an edge.*
- [x] 6. **Website:** `site/dino/icon.png` (favicon of five pages and the header brandmark on three) from the new icon; `docs/DEPLOYING.md:30` says where it now comes from. `worker/check-site-eol.mjs` and `tools/dino/stats-page-check/check.mjs` still pass. The site goes live through the normal Worker pipeline on merge.
- [x] 7. *(Done for what was built; the iPhone/iPad preview videos are no longer this slice's work, see Outstanding / Watch below. Built: the four `dino-icon.png` copies are replaced and the feature graphic re-renders with the new icon through `npm run render:feature` + `flatten-still.ps1` (size check ok). The tracked `docs/store-listings/screenshots/dino/play-feature-graphic.png` is overwritten with the new render (the old file's SHA-256 is in `tools/dino/icon/old-icon-hashes.txt`, and `DinoIconFilesTests` checks it). `docs/store-listings/creative/dino/` (`header-3840x1646.png`, `search-3840x2560.jpg`) are covers only, no icon, and need no change. The iPhone/iPad preview videos (`store/index.html`, `variants/ipad.html` end card) need the CI footage of `store-screenshots.yml -f media=clips`, which cannot run locally: moved to the Watch line.)* **Promo sources:** all four `tools/dino/promo/**/assets/images/dino-icon.png` copies replaced from the script. Re-render the Play feature graphic (`tools/dino/promo/store/variants/feature-graphic.html`) and every store still or video frame that shows the icon (`store/index.html`, `store/variants/ipad.html`) through the existing `store-screenshots.yml` / `flatten-still.ps1` route, so the repo's store media show the new icon. The posted LinkedIn films are not re-posted.
- [x] 8. **Test:** one check in `tests/Dino/DinoReader.Tests/` that every icon file named in item 1's README exists at its expected size and that none matches the old icon's hash, so an old copy cannot creep back.
- [x] 9. *(Done 2026-12-02, state read live: **Google Play** the new icon, the 17-language feature graphic and the website https://elinsoft.co.uk/dino were committed on the owner's ask "do the google play one" and are in Google's review; **App Store** version 1.137.0 (build from tag dino-v1.137.0) is prepared with the new icon and Marketing URL https://elinsoft.co.uk/dino in all 16 locales, state PREPARE_FOR_SUBMISSION, and goes to Apple only on the owner's own "submit the App Store version"; **Microsoft Store** (2026-12-03): the website was set to https://elinsoft.co.uk/dino in the repo listing (#1525); its merge ran the repo pipeline (`release-dino`, then `store-submit-dino`), which committed submission 1152921505702582975 with msixbundle 1.137.1.0 (new icon) and the listing in 15 languages, now in Certification. The 14 book add-on drafts hold the new privacy URL and are PendingCommit, not committed. The app privacy URL sits on the Partner Center Properties page, which has no API. **App Store** 1.137.0 also has the Support URL, the editable privacy URL and all 16 descriptions moved to elinsoft.co.uk/dino; the live app-info privacy URL answers 409 and changes on release. Every privacy URL in the repo moved to https://elinsoft.co.uk/dino/privacy in PR fix/dino-privacy-url.)* **Stores, prepared only:** for Google Play (512 icon and feature graphic, listing edit), App Store (1024 icon, ships inside the next build) and Microsoft Store (logo from the package, next submission), read the live state (is something in review), and give the owner one line per store: what would be sent, whether a review is waiting, and the deep link to that console page. Nothing is pushed without the owner's own ask that turn.

## Verification

- Script run twice: second run leaves `git status` clean.
- Android emulator and the S21: launcher icon (round, squircle and themed monochrome) shows the whole dino, nothing cut off; screenshot each.
- iOS: the Release build's asset catalog compiles (CI iOS job green); the 1024 light icon has no alpha.
- Windows: packaged build shows the new Start tile, taskbar icon and splash (desktop VM).
- In-app pages from item 5 show the new icon (device screenshots, Android and iOS).
- `site/dino/` served locally shows the new favicon and brandmark; site checks pass.
- `git grep` and the item 8 test find no file with the old icon's hash.

## Changed while building

- `dino_wait.png` is drawn at 512 px (`make-icons.mjs` `WAIT_SIDE`; `icon-files.json`, `expected-sizes.txt` and the README agree), not the old 1024, because `HoppingImage` draws it at 84 dp (336 px at xxxhdpi) and 256 px would blur.
- The `Package.appxmanifest` comment names the `SPLASH_BACKGROUND` constant in `make-icons.mjs`.
- Test added: `ThePlayFeatureGraphic_Is1024By500` in `DinoIconFilesTests`.

## From review

High pass (`review-high.md`) and medium pass (`review-medium.md`), both at the worktree root and not committed. Both read to the last finding.

- High: findings 1 to 7 applied or checked as listed in its *Fixes* block (lossless PNG options; `dino_wait` smaller; feature graphic hash and size; `expected-sizes.txt` with an exact count of 75; CLAUDE.md, csproj and manifest comments; `dinoreader.yml` path filter; `creative/dino` has no icon).
- Medium: findings 1 (`dino_wait` 512), 2 (README), 4 (manifest comment) and 5 (feature graphic size test) applied; finding 6 (keep the videos tracked) is the Watch line below.
- Skipped #3 (`reviews/498-icon-medium.md`): "Accept and note, or palette-quantise flat-colour art." - accepted, not fixed: the 75 outputs total about 12 MB because every PNG is kept lossless on purpose (palette quantising is lossy, and sharp's `effort` option switches it on).

## Device results

- Emulator: launcher icon PASS, in-app `dino_icon` PASS.
- S21: in-app `dino_icon` PASS. Launcher icon (dev build `uk.sirous.dinoreader.dbg`) PASS: the whole dino shows and nothing is cut off. In Samsung's squircle the book's left tip and the tail tip sit at the mask edge.
- Windows: the MSIX build and its packaged assets PASS, checked on the asset contact sheet.
- `site/dino` served locally: brandmark and favicon PASS.
- Tests: Dino 5460, Shared 1809, RTST 630, all pass.
- Logs: `D:\ReadTheStupidText-worktrees\reviews\498-vm\`.

## Outstanding / Watch

- **Watch (iPhone/iPad preview videos): done 2026-12-02.** The clips were re-run with the new icon and both previews rendered (`iphone-preview.mp4` 886x1920, 20 s, 27.9 MB; `ipad-preview.mp4` 1600x1200, 20 s, 27.9 MB). media-review passed both: the new icon shows in the header (about 6.7 s and 13-16 s) and on the end card (16-20 s), no old "Book hug" tile, 0 black frames. The renders are local and gitignored (`tools/dino/promo/store/out/`); nothing was committed.
- **Side finding (not this slice's work):** On the VM, the Dino run against the Slice 498 branch MSIX failed `dino-onboarding-keys` ("Dino Reader window did not open (waited 30 s)") and the 10 checks after it; `dino-window` passed. Cause not known: check whether origin/main's MSIX fails the same way (Slice 391 fixed this check once before). Log: `D:\ReadTheStupidText-worktrees\reviews\498-vm\vm.log`.
- Item 9 (stores) is done for this slice's work; the store follow-ups are Watch lines in plan.md *Outstanding work* (Play review result and the Play privacy URL after it, App Store 1.137.0 waiting for the owner's submit, Microsoft 1.137.1 in Certification and draft Submission 120 holding the new privacy URL and website (saved, not submitted), the store screenshot re-shoot).

#### For CLAUDE.md (lifted 2026-12-02)

- Every Dino icon copy is made by `tools/dino/icon/make-icons.mjs` from `src/Dino/Branding/dino-icon-full.png`: never hand-edit one; re-run the script after replacing the source. (Slice 498: docs/plan/slices/498-dino-new-app-icon-everywhere.md) Already in `src/Dino/DinoReader.App/CLAUDE.md:24` in this worktree, so nothing to add.

#### Not yet verified

- [phone] The Android themed (monochrome) icon on the S21: device-test. There is no adb route to turn on themed icons.
- [phone] The `dino_wait` hop overlay (BackupPage / FirstBooksPage): device-test. No test hook shows it.
- [cloud] The in-app pages on iOS, and the iOS 1024 icon having no alpha: the CI iOS job on the PR.
