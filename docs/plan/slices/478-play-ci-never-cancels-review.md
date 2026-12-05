### Slice 478 — CI uploads to Play's internal track never cancel a submission in review
**Product:** Shared

*Built 2026-12-05 (wave 2026-12-05), merged as PR #1540 (57f440a29, 2026-12-05), merged, not yet released; fast tests and actionlint green, not yet run against Play with a review in flight. The planning PR #1471 merged 2026-11-28.*

**Touches:** `.github/workflows/release-dino.yml` (Play step, about line 334), `.github/workflows/release-rtst.yml` (Play step, about line 336), `.github/CLAUDE.md`, a new `.github/scripts/play-upload.mjs` + test only if the action cannot do it

**Why.** On 2026-11-28 the owner lost a Dino Play submission that had waited 3 days in review: "they are never to publish the code to production automatically! it should only be allowed to do by my direct request!" The direct cause was a night agent's Play edit commit at 02:01 UTC; the agent rule is fixed in ClaudeSkills (`home/rules/store-publishing.md`), with a hook planned there as ClaudeSkills Slice 43.

Both release workflows have the same risk. Every app-code merge commits a Play edit through `r0adkll/upload-google-play@v1.1.5` (`tracks: internal`, `status: completed`); runs at 2026-11-27 22:08 and 2026-11-28 02:27 UTC did. Google's `edits.commit` docs (<https://developers.google.com/android-publisher/api-ref/rest/v3/edits/commit>, read 2026-11-28):
- The default `changesInReviewBehavior` is `CANCEL_IN_REVIEW_AND_SUBMIT`: "If there are changes already in review, then this will cancel that review first."
- `ERROR_IF_IN_REVIEW` returns 400 `CHANGES_ALREADY_IN_REVIEW` instead, and "won't invalidate the edit".

The docs do not say whether an internal-only edit counts as "changes". So treat every CI commit as able to cancel a review.

Managed publishing does not cover internal tracks: "Internal test tracks are not covered by Managed publishing" (<https://support.google.com/googleplay/android-developer/answer/9859654>). Turning it on would not stop this.

**Decisions.**
- Owner (2026-11-28): nothing cancels or replaces a store submission unless the owner asks for it.
- Decided by this plan:
  - The CI upload commits with `changesInReviewBehavior=ERROR_IF_IN_REVIEW`.
  - If a review is pending, the internal release is left out for that run, and the job writes a notice: "Play internal upload skipped: a submission is in review." It does not fail the release, and it never cancels the review.
  - The next release run after the review ends uploads the newest build as usual.
  - No retry loop, and no `changesNotSentForReview` (the docs tie it to a rejection only).

**Work.**
- [x] 1. Check through context7 or library-docs whether `r0adkll/upload-google-play` (the newest version) exposes `changesInReviewBehavior`. If it does, set it to `ERROR_IF_IN_REVIEW` in both workflows. If it doesn't, replace the step with a small `play-upload.mjs`: googleapis `edits.insert`, `bundles.upload`, `tracks.update` internal, then `edits.commit?changesInReviewBehavior=ERROR_IF_IN_REVIEW`. On `CHANGES_ALREADY_IN_REVIEW` it deletes the edit and writes the notice. Unit-test the error branch with a mocked client.
- [x] 2. Both apps (Dino and RTST) get the same step.
- [x] 3. `.github/CLAUDE.md`: one line on the rule and the skip notice.

**Not yet verified.** A live run while a submission is in review shows the notice and leaves the review in place (Publishing overview). The workflow is CI-only, so the check runs on the first release after a submission.

**Verification.** The unit test for the skip branch is green, and the next release run after merge uploads to internal as before.

*Changed while building:* the `r0adkll/upload-google-play` action has no `changesInReviewBehavior` input, so the script path was taken: `.github/scripts/play-upload.mjs` (with `play-upload.test.mjs`, mocked fetch) commits with `changesInReviewBehavior=ERROR_IF_IN_REVIEW`; on a 400 with reason `CHANGES_ALREADY_IN_REVIEW` it deletes the edit, writes the notice and exits 0. Both release workflows call it; the rule is in `.github/CLAUDE.md`. Suite: 12 node tests in the script's file, 576 across `.github/scripts/*.test.mjs`, actionlint clean (`reviews/s478-suite.md`).

#### From review

review read: reviews/s478-high.md findings 7/7 "Fix: bounded retry with backoff in `call` for 429/5xx; never retry the commit after a 400."
review read: reviews/s478-medium.md findings 4/4 "Failure: a second .aab in play/ is uploaded at random."
review read: reviews/s478-check.md findings 2/2 "only HTTP 400 with the reason counts as a skip"

- Applied: high #1, #5, #6, #7; medium #1, #4.
- Check pass (`reviews/s478-check.md`, no blocking findings), both to follow-ups: #1 `play-upload.mjs:82` a manual re-run of play-submit with the same release asset fails at `bundles.upload` on a duplicate versionCode (pre-existing, the old action did the same); #2 `play-upload.mjs:90` only HTTP 400 with the reason counts as in-review, any other status fails the job without touching the review (nit, safe direction).
- Skipped #2 (`reviews/s478-high.md`): "No Play or OAuth call is retried; one transient 5xx/429/network reset anywhere in edit-create, bundle upload, track PUT or commit fails play-submit." - the slice Decisions say no retry loop.
- Skipped #3 (`reviews/s478-high.md`): "Only the in-review branch deletes the edit." - an unfinished Play edit expires by itself and cannot cancel a review.
- Skipped #2 (`reviews/s478-medium.md`): "bundle upload, track PUT and commit have no retry and no edit cleanup on a non-review failure." - the slice Decisions say no retry loop.
- Skipped #3 (`reviews/s478-medium.md`): "findAab takes the first .aab and ignores the glob's file part." - the workflows pass one aab at play/*.aab.
- Skipped #4 (`reviews/s478-high.md`): "The in-review skip shows only as a `::notice` and a step-summary line; the job and release stay green and nothing retries." - the slice Decisions fix the notice wording.

#### For CLAUDE.md (lifted 2026-12-05)

- Play uploads in `release-rtst.yml` and `release-dino.yml` go through `.github/scripts/play-upload.mjs`, which commits with `changesInReviewBehavior=ERROR_IF_IN_REVIEW`; never put back an upload step whose commit uses the default `CANCEL_IN_REVIEW_AND_SUBMIT`. With a submission in review it deletes the edit, writes "Play internal upload skipped: a submission is in review." and passes; nothing retries, so re-run `play-submit` after the review ends. (Slice 478: docs/plan/slices/478-play-ci-never-cancels-review.md)

#### Not yet verified

- [owner] A real CI release run against Play with a submission in review shows the skip notice and leaves the review in place; CI-only, reads live on the next release after a submission.
