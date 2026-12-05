# Slice 472: Dino and shared: route the two unrouted response-body reads through OpenBodyAsync

**Product:** Shared

*Built 2026-12-05, merged as PR #1538 (c409c52d2, 2026-12-05), merged, not yet released. The two client paths (WinUI/Android) were not run on a device.*

Moved out of Slice 400 (plan-cleanup 2026-11-28). Slice 400's stream-close fix (PR #1240, e5ac6c92) routes download bodies through `OpenBodyAsync`; two small direct reads were left (review `reviews/s400-check3-medium.md` #5), still on origin/main 2026-11-28:

- `src/Shared/Sirous.Reading.Mobile.Shared/Usage/RemoteConfigClient.cs:287` (`response.Content.ReadAsStreamAsync(timeout.Token)`)
- `src/Dino/DinoReader.App/Purchases/SubscriptionEndClient.cs:48` (`response.Content.ReadAsStreamAsync(cancel)`)

## Work
- [x] 1. Route both through `OpenBodyAsync` (same hazard class: closing an unread okhttp body on the UI thread). Small bodies, so low risk; no crash report names either (crash store 2026-11-28: no `FixedLengthSource` report since 1.123.1/1.131.1).
- [x] 2. A unit test per call site where pure logic allows; fast checks only. (Done as `CappedBodyReaderTests` in `tests/Shared/Shared.Tests/`: it covers the shared `CappedBodyReader`, not the two call sites, whose client classes live in MAUI projects the test projects cannot reference.)

**Touches:** `src/Shared/Sirous.Reading.Mobile.Shared/Usage/RemoteConfigClient.cs`, `src/Dino/DinoReader.App/Purchases/SubscriptionEndClient.cs`, a small guard wrapper next to them if needed, tests under `tests/Shared/Shared.Tests/` and `tests/Dino/DinoReader.Tests/`.

*Changed while building:* the new `src/Shared/Sirous.Reading.Mobile.Shared/Usage/CappedBodyReader.cs` reads a capped body through `GuardedResponse.OpenBodyAsync`; `RemoteConfigClient` and `SubscriptionEndClient` both call it. Shared.Tests 1812 and DinoReader.Tests 5462 pass (`reviews/s472-suite.md`).

#### From review
- review read: reviews/s472-high.md findings 4/4 "Both calls pass the same value (Timeout, 15 s and 10 s) as the per-read stall timeout"
- review read: reviews/s472-medium.md findings 4/4 "No boundary test (exactly maxBytes ok, maxBytes+1 throws) and no stalled-read test."
- Fixed #1 and #4 of `reviews/s472-high.md` (the `TimeoutException` catch in `SubscriptionEndClient.AskAsync`; work items ticked).
- Skipped #2 (`reviews/s472-high.md`): "Both calls pass the same value (Timeout, 15 s and 10 s) as the per-read stall timeout and as the overall CancelAfter." - both timeouts are the pre-existing values; changing them alters request deadlines beyond this slice.
- Skipped #3 (`reviews/s472-high.md`): "The tests cover only an in-memory StringContent: full read, over-cap IOException, second open refused." - the client classes live in MAUI projects the test projects cannot reference; the slice asks for tests only where pure logic allows.
- Skipped #1 (`reviews/s472-medium.md`): "Suggest a test that an over-cap overflow does not drain inline." - the helper is tested for the over-cap IOException; the off-thread drain is the existing Slice 400 guard's job, not this helper's.
- Skipped #2 (`reviews/s472-medium.md`): "Stall timeout equals the overall timeout, so a stall ends as TimeoutException or OperationCanceledException nondeterministically" - both timeouts equal the pre-existing values and both callers catch both exceptions.
- Skipped #3 (`reviews/s472-medium.md`): "No boundary test (exactly maxBytes ok, maxBytes+1 throws) and no stalled-read test." - the cap is one comparison, covered by the over-cap test.
- Skipped #4 (`reviews/s472-medium.md`): "Long trailing Slice 472 comment on a ~150-char line; move to its own line." - cosmetic only, no behaviour change.

#### Not yet verified
- [phone] RemoteConfigClient: the config fetch through `CappedBodyReader` was not run on a device or the WinUI app.
- [phone] SubscriptionEndClient: the subscription-end read through `CappedBodyReader` was not run on a device or the WinUI app.
