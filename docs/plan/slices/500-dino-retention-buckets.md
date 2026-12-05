# Slice 500 — Dino: see how long children stay, how often they listen, and what trial users do
**Product:** Dino

*In progress (wave 2026-12-05), draft PR.*

**Touches:** `worker/ninjalog.ts`, `worker/ninjalog*.test.mjs`, `docs/DEPLOYING.md`, `src/Dino/DinoReader.App/UsageLaunch.cs`, `src/Dino/DinoReader.App/UsageLaunchStore.cs`,
`src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/UsageSession.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`,
`src/Dino/DinoReader.App/Purchases/SubscriptionStore.cs`, `src/Dino/DinoReader.Core/SubscriptionAccess.cs`,
`tests/Dino/DinoReader.Tests/UsageContextTests.cs`, `tests/Dino/DinoReader.Tests/UsageEventTests.cs`,
`tests/Dino/DinoReader.Tests/UsagePlanStateTests.cs` (new),
`worker/events.ts`, `worker/events*.test.mjs`, `worker/stats-rollup.ts`, `worker/stats.ts`, `worker/schema/stats.sql`,
`worker/stats*.test.mjs`, `worker/CLAUDE.md`, `site/dino/privacy.html`, `site/dino/stats.html`, `STORE.md`,
`docs/analytics/dino-retention-queries.md` (new), `docs/plan/slices/500-dino-retention-buckets.md`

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

- [ ] 1. App (Android, iOS and Windows heads; shared code in `DinoReader.App`): new install-age ranges, new launch ranges,
      a local listen counter incremented on `book_listened`, its range and the plan state stamped on every count.
      Unit tests for every range edge (day 1/2, 7/8, 30/31, 90/91, 180/181, 270/271, 365/366, 730, 1825) and each plan state.
- [ ] 2. Worker: accept and validate the new values (old values still accepted), write listen range and plan state to
      `double7`/`double8`, update the column map in `worker/CLAUDE.md`. Tests in `worker/events*.test.mjs`.
- [ ] 3. Rollup: add the columns to `worker/schema/stats.sql` and the daily rollup in `worker/stats-rollup.ts`; the stats
      page view "Staying with you". Tests for the rollup grouping.
- [ ] 4. `docs/analytics/dino-retention-queries.md`: ready SQL for "phones still active after a week / month", "listens by
      plan state", "what expired-trial phones do".
- [ ] 5. Privacy: `site/dino/privacy.html` lists the new ranges and plan state. `STORE.md` records whether Play Data
      safety and the App Store privacy label need a change (they already declare app interactions; check). Any store-form
      write waits for the owner's own go that turn (`home/rules/store-publishing.md`).

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and the Worker tests green.
- Android (S21, Release build with telemetry on) and iOS (TestFlight or simulator, Release): open the app, listen to a book
  past 30 s; the Worker's beta dataset (`/api/events/beta`, `dino_usage_beta`) shows the row with install age, launch
  range, listen range and plan state filled.
- After one nightly rollup, the D1 stats table has rows grouped by the new columns and the stats page view renders them.
