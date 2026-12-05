# Slice 500 — Dino: see how long children stay, how often they listen, and what trial users do
**Product:** Dino

*Built 2026-12-05, merged as PR #1539 (a8dbaec75, 2026-12-05), merged, not yet released. Not yet run on a device or against real data; the D1 schema must be applied before the Worker deploys (see Not yet verified).*

**Touches:** `worker/ninjalog.ts`, `worker/ninjalog*.test.mjs`, `docs/DEPLOYING.md`, `src/Dino/DinoReader.App/UsageLaunch.cs`, `src/Dino/DinoReader.App/UsageLaunchStore.cs`,
`src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/UsageSession.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`,
`src/Dino/DinoReader.App/Purchases/SubscriptionStore.cs`, `src/Dino/DinoReader.Core/SubscriptionAccess.cs`,
`tests/Dino/DinoReader.Tests/UsageContextTests.cs`, `tests/Dino/DinoReader.Tests/UsageEventTests.cs`,
`tests/Dino/DinoReader.Tests/UsagePlanStateTests.cs` (new),
`worker/events.ts`, `worker/events*.test.mjs`, `worker/stats-rollup.ts`, `worker/stats.ts`, `worker/schema/stats.sql`,
`worker/stats*.test.mjs`, `worker/CLAUDE.md`, `site/dino/privacy.html`, `site/dino/stats.html`, `STORE.md`,
`docs/analytics/dino-retention-queries.md` (new), `docs/analytics/dino-session-queries.md`, `worker/alexa.test.mjs`, `worker/speaker-usage.test.mjs`, `.maestro/dino/usage-context.yaml`, `docs/plan/slices/500-dino-retention-buckets.md`

## Why

The owner, 2026-12-02: "I probably dont have any analytics about user behavor over time. Like if it is the first time the
user has opened the app and is listeneing to a book, the second time, or the 100s time. Also, for how long where they a
user ... ball park, like 1 day, 1 week, 1 month, 3, 6, 9 months. then 1,2,3,4... year. lastly, what language is the app
openend in and what language are they playing the audio in ... I dont know anything more about the users like how many are
staying with me for more than a week now. are they on trial or not. if they leave after the trial ended and etc"

What `origin/main` already does (checked 2026-12-02 by `ground-in-code`):

- Every `dino_usage` row carries the app language (`blob17` uiLang), install age (`blob18`: `first|d0|d1_7|d8_30|d31_plus`)
  and launch number (`blob19`: `1|2_5|6_20|21_plus`) since Slice 351 (`worker/CLAUDE.md:13-26`, `UsageLaunch.cs`).
  Playback language travels in the event's `Language` field (`UsageEvent.cs:336`, checked against `READING_LANGUAGES`
  in `worker/events.ts`).
- Trial, subscription, cancel and expiry counts come from Apple and Google server notifications as `store` rows (Slice 458).
- **Missing:** age ranges past a month, a per-phone listen number, the phone's plan state (trial, paid, expired, never),
  and any history older than the ~3 months Analytics Engine keeps (`site/dino/privacy.html:111`).
- All 20 blobs of `dino_usage` are in use (`blob20` = screen); doubles 7-20 are free.

**Decisions (user, 2026-12-05):** asked whether the Kids category (Slice 504) blocks Firebase push / analytics, the owner answered: "firebase push is irrelevant to tracking! shut up and implement it". This slice, including any Play Data safety form change it needs, proceeds as planned, and nothing here waits on Slice 504's audit. Never re-ask this.

## Decisions (owner, 2026-12-02: "agree with all")

1. **Install age uses the owner's ranges:** first day, 2–7 days, 8–30 days, 1–3 months, 3–6 months, 6–9 months,
   9–12 months, then whole years 1, 2, 3, 4, and "5+ years". Replaces the values in `blob18`; the Worker still accepts the
   old values from old builds.
2. **Listen number, as a range per phone:** every `book_listened` row carries which listen this is on this phone:
   1st, 2nd, 3rd–5th, 6th–20th, 21st–100th, over 100. Launch number (`blob19`) moves to the same ranges
   (1, 2, 3–5, 6–20, 21–100, 100+). Never an exact count.
3. **Plan state on every row:** `never` (no trial started), `trial_d1_2`, `trial_d3_5`, `trial_d6_7`, `paid`, `expired`
   (trial or subscription ended, not renewed). Read from `SubscriptionStore`; no store call just for the count.
4. **Long-term totals:** the nightly stats rollup saves a daily total per (day, event, install-age range, launch range,
   listen range, plan state, UI language, playback language) into the existing D1 stats store, and the stats page gets a
   "Staying with you" view: active phones by install age, listens by listen range, and app use by plan state, over any span.
5. **Dino only.** RTST's `rtst_usage` has no free columns and is unchanged.
6. **Still no id of any kind** (Decision 140). Churn after a trial is read across all phones (store `expired` rows plus
   rows with plan state `expired`), never by following one phone.

Desk notes (decided by this planning session, not the owner): listen number and plan state go in free doubles
(`double7`, `double8`) as small numeric codes the Worker maps back, because no blob is free; the listen counter lives in
the same local preferences as the launch counter and is never sent raw.

## Work

- [x] 1. App (Android, iOS and Windows heads; shared code in `DinoReader.App`): new install-age ranges, new launch ranges,
      a local listen counter incremented on `book_listened`, its range and the plan state stamped on every count.
      Unit tests for every range edge (day 1/2, 7/8, 30/31, 90/91, 180/181, 270/271, 365/366, 730, 1825) and each plan state.
- [x] 2. Worker: accept and validate the new values (old values still accepted), write listen range and plan state to
      `double7`/`double8`, update the column map in `worker/CLAUDE.md`. Tests in `worker/events*.test.mjs`.
- [x] 3. Rollup: add the columns to `worker/schema/stats.sql` and the daily rollup in `worker/stats-rollup.ts`; the stats
      page view "Staying with you". Tests for the rollup grouping.
- [x] 4. `docs/analytics/dino-retention-queries.md`: ready SQL for "phones still active after a week / month", "listens by
      plan state", "what expired-trial phones do".
- [x] 5. Privacy: `site/dino/privacy.html` lists the new ranges and plan state. `STORE.md` records whether Play Data
      safety and the App Store privacy label need a change (they already declare app interactions; check). Any store-form
      write waits for the owner's own go that turn (`home/rules/store-publishing.md`).

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and the Worker tests green.
- Android (S21, Release build with telemetry on) and iOS (TestFlight or simulator, Release): open the app, listen to a book
  past 30 s; the Worker's beta dataset (`/api/events/beta`, `dino_usage_beta`) shows the row with install age, launch
  range, listen range and plan state filled.
- After one nightly rollup, the D1 stats table has rows grouped by the new columns and the stats page view renders them.

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/s500-high.md findings 9/9 "worker/stats.ts:197-207 (also 244) - important". Applied: #1, #2, #3, #5, #7, #9 (per its Outcome). The findings not applied have their own Skip lines below.
- review read: D:/ReadTheStupidText-worktrees/reviews/s500-medium.md findings 6/6 "worker/stats-rollup.ts:127-134 and 272 - important". Applied: #1 (retention now covers every target day, already-done days are not backfilled and DEPLOYING.md says so), #2, #3, #6. The findings not applied have their own Skip lines below.
- review read: D:/ReadTheStupidText-worktrees/reviews/s500-check.md findings 6/6 "worker/stats-rollup.ts:272 and 371 - important". Applied: #1, #2 (comment only), #6. The findings not applied have their own Skip lines below.
- Suite: `reviews/s500-suite.md` (written when the suite finishes; expected green). The fix pass measured DinoReader.Tests 5516 and worker 750 tests.
- Skipped #4 (`reviews/s500-high.md`): "A phone already in a trial at update time has no end date on Android and no trial-seen value; the first `Merge` after the update stamps today as first-seen, so a user on trial day 5 is counted as day 1." - counting a trial from first sight is the slice's documented rule; there is no stored start date to use.
- Skipped #6 (`reviews/s500-high.md`): "`Stamp` runs for every count (taps, screens, settings) and now calls `SubscriptionStore.Shared.PlanState`, which takes the store lock, reads a preference and parses a date each time." - MAUI caches the Preferences read; not a measured cost.
- Skipped #4 (`reviews/s500-medium.md`): "`NoteTrialSeen` runs only inside `Merge`." - follow-up: also note the trial day in the `PlanState` getter or at app start when a Trial record has no `trialseen` key.
- Skipped #5 (`reviews/s500-medium.md`): "`SubscriptionStore.Shared.PlanState` reads Preferences and parses the record for every stamped count, including frequent `screen` and `tap` rows." - follow-up: cache the plan state and refresh when the record changes.
- Skipped #3 (`reviews/s500-check.md`): "`CountListen` reads `_store.Listens`, adds 1, saves, and sets `ListenNo` with no lock, while `Stamp` reads `ListenNo` from other threads." - follow-up: guard `CountListen` and the `ListenNo` read with a lock; one reading session plays at a time, so a lost count is unlikely.
- Skipped #4 (`reviews/s500-check.md`): "The trial-seen date is written once and never cleared or replaced." - follow-up: clear the key when the record moves to Active or Expired, or overwrite it when a new Trial starts.
- Skipped #5 (`reviews/s500-check.md`): "`staying` ignores the platform and book filters (the table has no such column), but the API returns it for `/api/stats?platform=android` next to filtered series." - follow-up: return `staying: null` when a platform or book filter is set, or say it in the API header comment.
- Skipped #8 (`reviews/s500-high.md`): "The Slice 500 entry sends the subscription state with every count but leaves the Google Play Data safety "Purchase history" question as "the owner's call at the next Data safety edit"." - the Data safety form is a store write for the owner; this slice needs no store-form change tonight.

#### Not yet verified

- **You:** run the stats.sql D1 schema | `npx wrangler d1 execute dino-stats --remote --file worker/schema/stats.sql` (do this before the Worker deploys; direct link: https://dash.cloudflare.com/?to=/:account/workers/d1)
- [phone] S21 Release build with telemetry on: open the app, listen past 30 s; `/api/events/beta` shows install age, launch range, listen range and plan state filled.
- [owner] iOS (TestFlight or simulator, Release): the same check as the S21 for the new events.
- [owner] After the Worker deploy and one nightly rollup: the D1 `retention_stats` table has rows with the new columns and the "Staying with you" view on the stats page shows real data.
