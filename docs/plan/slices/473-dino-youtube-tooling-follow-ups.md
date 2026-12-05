# Slice 473: Dino YouTube tooling follow-ups (from Slice 435 reviews)

**Product:** Dino

**Starts after:** Slice 498 (the new app icon everywhere, docs/plan/slices/498-dino-new-app-icon-everywhere.md).

*In progress (wave 2026-12-05), draft PR.*

**Touches:** `tools/dino/promo/youtube/**`, `.github/workflows/tools-selftests.yml` (one test step)

Why: low follow-ups left over from Slice 435's reviews; not its own work.

- [ ] 1. A CI step running `npm ci && node --test "*.test.mjs"` for `tools/dino/promo/youtube/**` (and the Python tests of `make_voice.py`).
- [ ] 2. `make_voice.py`: a per-minute 429 with no retry hint waits a default (about 30 s) inside the same RATE_WAITS budget; a retry_after above MAX_WAIT_SECONDS returns the 429 at once; optionally reject a path separator or '..' in `check_lines`.
- [ ] 3. `upload.mjs`: apply a changed title/description/tags/thumbnail to a live video (hash of meta.json and thumbnail.jpg, then videos.update / thumbnails.set); reset the retry counter on forward progress; `assertTokenOutsideRepo` refuses any path under a directory containing `.git`; detect page-text overflow; fix the quota-stop wording.
