### Slice 492 — Dino: a new book's sale product reaches Apple and Microsoft again
**Product:** Dino

**Touches:** `.github/scripts/store-products.mjs`, `tools/dino/iap-review-screenshot.png`, tests of `store-products.mjs`, `.claude/skills/create-dino-story/SKILL.md` (step 7b), `docs/plan/slices/492-dino-book-sale-product-apple-screenshot-and-microsoft-addons.md`.

## Why

On 2026-12-01 Happy Birthday Seagull shipped (PR #1494) and `node .github/scripts/store-products-local.mjs --apply --book happy-birthday-seagull` ran twice. Google Play created the product. The other two stores did not:

- **Apple:** the in-app purchase (id 6841706939) stays `MISSING_METADATA`. `GET /v2/inAppPurchases/6841706939/appStoreReviewScreenshot` answers `assetDeliveryState.state FAILED, errors [IMAGE_INCORRECT_DIMENSIONS]`. The script uploads `tools/dino/iap-review-screenshot.png` (`REVIEW_SCREENSHOT_PATH`, `store-products.mjs:101`), which is 1080x2400; Apple refuses that size. The approved `love_from_seagull_island` purchase has a 1242x2688 screenshot (Slice 346's note of 2026-11-13: padded to 1242x2688). Each run deletes the failed screenshot and uploads the same file again (`appleScreenshotNeed`, `appleEnsureScreenshot`, `store-products.mjs:534-570`), so it can never pass.
- **Microsoft:** `GET https://manage.devcenter.microsoft.com/v1.0/my/inappproducts` answers HTTP 400 `{"code":"NotAllowed","message":"API does not support in-app-product type: Subscription"}`. The two subscription add-ons made by hand on 2026-11-28 (Slice 454: `uk.sirous.dinoreader.sub.monthly`, `.yearly`) make the submission API refuse to list any add-on. Both list calls (`microsoftExistingIds`, `store-products.mjs:741-748`; `microsoftAddOnMap`, `:860-870`) fail the same way for every future book.

Diagnosis by GET calls only, 2026-12-01.

## Work items

1. [x] Replace `tools/dino/iap-review-screenshot.png` with a 1242x2688 image of the in-app Buy screen (Slice 416's rule for what it shows), and make `readReviewScreenshot` refuse a size Apple does not accept, with a test.
2. [x] Microsoft: make book add-ons work without the list call: create the add-on and treat "already exists" as found, and find the add-on id for the price step another way than the list (or, if the API allows none, make the step print the exact Partner Center link and settings for a hand-made add-on, tier 1012, the same as the other books). Context7 / Microsoft Store submission API docs first. Test with recorded responses.
3. [x] Rerun `--apply --book happy-birthday-seagull` for Apple and Microsoft, only on the owner's ask that turn (it submits the purchase for review and commits a Partner Center submission: `home/rules/store-publishing.md`), then `--check-prices` the next day.
4. [x] `.claude/skills/create-dino-story/SKILL.md` step 7b names what the run cannot do for Microsoft, if item 2 ends with a hand step.

## Built (2026-12-02)

- Item 1: the screenshot is 1242x2688; `reviewScreenshotSizeProblem` refuses other sizes. Apple accepted it: IAP 6841706939 WAITING_FOR_REVIEW, screenshot COMPLETE (2026-12-01).
- Item 2: no-list mode. A refused list (400 NotAllowed) gives an empty map flagged `listUnavailable` (earlier pages kept); create takes the Store id from its answer; a 409 counts as "exists" only for InvalidState / already exists (the live duplicate answer was InvalidState with no id); the template comes from `MICROSOFT_TEMPLATE_ADDON_ID` (default `9P7HG6S98TVG`, Goldilocks, published, read live 2026-12-02) and is checked before any create; `MICROSOFT_ADDON_IDS` (productId -> Store id JSON) finishes an existing add-on and feeds `--check-prices`, which prints one NOT CHECKED line for books with no known id.
- Item 3: on the owner's ask (2026-12-01/02), Happy Birthday Seagull's add-on (Store id `9P5GD121FLXG`, read from Partner Center in the owner's Chrome) was finished with this code: price Tier1012, en-us listing, committed, status Certification on 2026-12-02.
- Item 4: SKILL.md step 7b names the no-list flow and the `MICROSOFT_ADDON_IDS` rerun.
- Reviews: `D:/ReadTheStupidText-worktrees/reviews/s492-high.md` (1, 2, 3, 5, 6, 7 fixed; 4 skipped: the screenshot shows Android chrome, Apple accepted it), `s492-medium.md` (1, 2 fixed; 3-6 skipped as nits).

## Not yet verified

- That a fresh create's answer carries the Store id in `id` (no new add-on was created since the change). Who: the next book's 7b run reads it.
- `--check-prices` for Happy Birthday Seagull after certification: `MICROSOFT_ADDON_IDS='{"uk.sirous.dinoreader.book.happy_birthday_seagull":"9P5GD121FLXG"}' node .github/scripts/store-products-local.mjs --check-prices`. Who: coordinator, 2026-12-03.
