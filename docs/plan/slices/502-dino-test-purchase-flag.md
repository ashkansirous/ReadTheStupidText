# Slice 502 — Dino: mark store test purchases so they never count as sales
**Product:** Dino

*Planned.*

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `worker/entitlements/google.ts`, `worker/entitlements/types.ts`, `worker/index.ts`, `worker/events.ts`, `worker/events.test.mjs`, `tests/**/*Purchase*` (new tests)

**Why:** on 2026-12-03 the owner asked how many paying users Dino has. `dino_usage` held 3 Android `purchase` rows (`sub_yearly.bought.paid`, Dec 1 13:10, Dec 2 17:12, Dec 3 14:07 UTC, v1.136.13 and v1.137.0, GB, sampled x2 so they read as 6). Play showed nothing. The owner's words: "it was me buying test" and "add to the plan to separate the test ones by passing a test flag so you can exclude those". The app emits `bought` when Play Billing answers OK, with no test check (`AndroidPurchases.cs:437-452`, `BookPurchases.cs:162-167`, `RecordBuy` at `:218`), so a license-tester buy is counted as a sale in production analytics. That breaks the rule in `~/.claude/CLAUDE.md` *Analytics count only real production users*.

**Decisions (decided by this planning session, 2026-12-03; the "test flag" is the owner's):**
- Every purchase count (`started`, `bought`, `pending`, `failed`, `restore.*`, `code.*`) carries a test flag when the store says the purchase is a test one. A flagged count is written to `dino_usage_beta`, never `dino_usage`, the same way TestFlight counts already are (Slice 251, `worker/events.ts:479-487`). Production queries then need no filter.
- **iOS:** StoreKit 2 `Transaction.environment` is `.sandbox` or `.xcode` for a test buy (iOS 16+; TestFlight always runs in sandbox). Checked with context7 `/websites/developer_apple_storekit`.
- **Android:** the Play Billing client has no documented test marker (context7 `/websites/developer_android_google_play_billing`; a missing orderId means *pending*, not test). The Worker's Play check knows: `purchases.subscriptionsv2` `testPurchase` (present only for a test purchase) and `purchases.products` `purchaseType` 0 = Test (context7 `/websites/developers_google_android-publisher`). After a buy, the app asks the Worker about the purchase token. The Worker answers with the store's verdict and a `test` flag, and the app records `bought` with that flag. A check that fails or times out records the count as `unverified` (also to `dino_usage_beta`), so an unknown never inflates sales. Waiting on the answer happens after the purchase sheet closes and never blocks the unlock.
- Windows (Microsoft Store) is unchanged: it has no test-purchase concept the app can read. Note this in the slice when built.

**Work:**
- [ ] 1. Worker: `google.ts` returns `test: true` when `testPurchase` is present or `purchaseType` is 0. Expose it on the existing purchase-check answer (`types.ts`). Unit tests for both shapes and a real purchase.
- [ ] 2. Worker `events.ts`: a purchase count with `test` or `unverified` set goes to `DINO_USAGE_BETA` from either route. Tests in `events.test.mjs` prove a flagged count never reaches `DINO_USAGE`.
- [ ] 3. Core `UsageEvent.cs`: `PurchaseCount` gets the flag, sent in the batch body.
- [ ] 4. Android task: `AndroidPurchases.cs` / `BookPurchases.cs` ask the Worker after a buy and pass the flag into `RecordBuy`.
- [ ] 5. iOS task: `IosPurchases.cs` reads `Transaction.environment` and passes the flag the same way.
- [ ] 6. Move the 3 known Dec 1-3 rows out of answers: `analytics-query` notes them as owner test buys (they cannot be deleted from Analytics Engine; they age out about 2027-03).

**Verification:**
- Worker tests: a `testPurchase` subscription and a `purchaseType: 0` product give `test: true`. A flagged count lands only in the beta dataset.
- Android (S21, Play license tester, production-track build): one test buy of `sub_yearly`. Then `analytics-query` finds a new `bought` row in `dino_usage_beta` and none in `dino_usage` for that time.
- iOS (TestFlight sandbox buy): same check.
