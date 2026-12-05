# Slice 466 — Dino: Sonos subscription follow-ups from Slice 439's review
**Product:** Dino

*Planned 2026-11-27 in the docs index pass, from [Slice 439](439-dino-sonos-owned-books.md)'s *Low follow-ups* list and its *From review* follow-ups.*

*Built 2026-12-05, merged as PR #1437 (4565cc1b1, 2026-12-05), merged, not yet released. Suite green (`reviews/s466-suite.md`: DinoReader.Tests 5320, Shared.Tests 1786, worker 674, typecheck). Not yet verified on a device (see below); the app and the Worker deploy together.*

**Depends on:** Slice 439 (merged as PR #1421). Its C3 clips are not part of this slice.

**Touches:** `worker/sonos.ts`, `worker/sonos.test.mjs`, `worker/sonos-link.ts`, `worker/sonos-link.test.mjs`,
`worker/sonos-labels.ts`, `worker/schema/sonos-homes.sql` (a previous-token column), `docs/DEPLOYING.md` (the column step),
`src/Dino/DinoReader.App/SonosLinkPage.xaml.cs`, `src/Dino/DinoReader.App/Purchases/**`,
`src/Dino/DinoReader.App/Platforms/Android/Purchases/**`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/**`,
`src/Dino/DinoReader.Core/SonosLink.cs`, `tests/Dino/DinoReader.Tests/**`, `PRIVACY.md` and `site/dino/privacy.html` (only if where the proof is kept changes), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs` (item 6's notice, widened by the coordinator), this file.

## Why

Slice 439 shipped with review findings it judged low (no crash, data loss, security, privacy, parity or loading-state fault) and left unbuilt. They are real rough edges for a grown-up using Sonos with a subscription, so each is written here once, with the review file that holds the finding.

## Work

- [x] 1. Link a proof to a home that was linked without one: when the grown-up subscribes later, the app's renew path finds the home without needing the old proof, so no relink is needed (439 *Built*, "Known"; today the renew needs the old proof to find the home).
- [x] 2. Accept the previous token on `/sonos/media` during a token refresh: keep the previous token hash and the time of the refresh (Slice 438's `refreshTokens` overwrites `token_hash` today), so a track queued before a refresh does not get 401 (439 *From review*, low follow-up #3, `reviews/s439/pr-1421-medium.md`).
- [x] 3. Move the app's stored proof from Preferences to SecureStorage (Keystore on Android, Keychain on iOS), both apps, with the existing stored value migrated (`src/Dino/DinoReader.App/Purchases/SonosLinkedProof.cs:21`, `reviews/s439/pr-1421-check3-medium.md` #3).
- [x] 4. Derive the catalogue poll token without per-home flags: `getLastUpdate` uses the per-isolate `subscriptionKnown` (false on a cold isolate) while browse asks the store, so the token can flip with nothing changed (`reviews/s439/pr-1421-medium.md` #6, repeated in `pr-1421-check-medium.md` #2).
- [x] 5. With the paid-books switch Off the poll token never moves when the switch flips (`worker/sonos-link.ts:119`, `reviews/s439/pr-1421-check3-medium.md`, low follow-up a).
- [x] 6. A 403 `subscription_inactive` on the first confirm retries with no proof silently and links the home free-only with no notice: tell the grown-up (`src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:121`, same file, low follow-up b).
- [x] 7. One 403 on renew settles the proof for 6 hours (`SettledFor`), so a lapsed-looking proof keeps a home on free books up to 6 hours after a brief store hiccup: shorten or retry (`reviews/s439/pr-1421-check4-medium.md`, low follow-up).
- [x] 8. `SonosLinkPage.xaml.cs:98` shows a misleading message: reword it (`reviews/s439/pr-1421-check2-medium.md` #3).
- [x] 9. `withHttpHeader` string-replaces `</getMediaURIResponse>` and does not check the replace matched: assert the match (`reviews/s439/pr-1421-check2-medium.md` #4).
- [x] 10. Confirm that iOS `owned.Subscription(now)` returns a non-null `None` rather than null when nothing is owned (Android returns `SubscriptionStatus.None`); fix the iOS side if it returns null (`reviews/s439/pr-1421-check4-medium.md` #1).
- [x] 11. An older overlapping store read can overwrite a newer proof until the next read: order the reads so the newest wins (`reviews/s439/pr-1421-check4-medium.md` #2).

#### Renew design (wave 2026-11-27)

One design for the proof swap, replacing the medium #4 "drop a superseded answer" rule (`reviews/pr-1437-check-1.md` #1-#5):

1. Worker: renew is idempotent. A renew (oldProof -> newProof) for a home that already holds newProof answers 200 `renewed: 0`. Only a home holding neither answers 404 `unknown_home`. Claim renews are unchanged.
2. App: one field, `_linked`, is the proof the Worker holds (`held`). Every successful renew answer updates `held`, even when a newer store read arrived meanwhile; an answer is never dropped (only a re-link, which changes `held` under the call, discards it). Supersession decides only follow-up: after applying, if the newest store proof differs from `held`, one renew held -> newest is queued.
3. "Renew needed" compares the newest store proof with `held`, never with the last proof sent.
4. A timeout or network failure keeps `held` and retries the same oldProof -> newProof later; point 1 makes that safe when the Worker had already committed.
5. HomeGone only when the Worker answers 404 to a renew whose oldProof equals `held` (or a claim renew); the log names the outcome, not "dropped".
The pure rules are `SonosProofRenewal.HeldAfter` and `SonosProofRenewal.FollowUp` (unit-tested); `SonosLinkedProof` only calls them.

Rules added by `reviews/pr-1437-check-2.md` #1-#4 (wave 2026-11-27, last fix round):

- R1 (#1): the "already renewed" answer (200 `renewed: 0`) is given only when the home holding `newProof` also recorded `oldProof` as its previous proof. Each swap (renew or attach) stores a hash of the replaced proof in a new nullable `sonos_homes.prev_proof_hash` column (ALTER line in `docs/DEPLOYING.md`; without the column the renew degrades to 404 `unknown_home` as before and the swap still works). The store call (its rate limit and the paid-books switch) runs before this check, so the answer is throttled and a switched-off Worker answers `paid_books_off` first. A caller must know both proofs; a different home never matches; a relink clears the column.
- R2 (#2): the app maps the Worker's answers one to one: 200 `renewed: 0` is Renewed (R1 makes it trustworthy), 200 `status: paid_books_off` is PaidBooksOff, 404 `unknown_home` is HomeGone, every other code keeps its own outcome.
- R3 (#3): a late renew answer is applied only when the link generation (a counter that changes at every link or re-link, kept in memory with the proof) is the one the call was sent under; the proof is no longer compared, since two links without a proof both hold null.
- R4 (#4): confirm stores the claim the app sends (no COALESCE); the app always sends its persisted claim for that code, so a retry is the same claim and a new code is a new claim.

#### Storage design (wave 2026-11-27)

One design for the stored Sonos proof and claim (`reviews/pr-1437-check-4.md` #1-#7, after `pr-1437-high.md` #1 and `pr-1437-check-3.md` #1 hit the same area). Code: `Purchases/SonosProofVault.cs` (vault, migration, pending claim) and `Purchases/SonosLinkedProof.cs` (memory and persist).

- S1: `SonosProofVault` is the only code that reads, writes or removes a stored secret. A read gives Value(v), Absent (no key or an empty string) or Unreadable (the read threw).
- S2: an Unreadable key is never written, removed or migrated in that run, except when the app writes a fresh value it just got from a newer source (a new link or a renew answer). `SonosLinkedProof` tracks which keys the app changed since the load (dirty) and persists only those, so a persist leaves unread keys alone.
- S3: a removal writes an empty string first (a tombstone, read back as Absent) and then removes; a failed remove leaves the tombstone, so a later load never brings back a stale value.
- S4: a pending claim is created only when its key reads Absent (or holds the claim of another code); Unreadable gives no claim this run (the link goes without a claim), never a second one. A save that fails still returns the one claim made.
- S5: the migration from Preferences runs only when the store reads Absent for that key: it copies a non-empty legacy value, reads it back, and only then clears the legacy copy. `Readable` is true only when the final read worked on the first try or after a fresh write. Changing the proof drops any legacy copy (never rewrites it).
- S6: a later load fills only the fields still unknown in memory (proof, claim, settled fingerprint and hold each have a known flag); a settled fingerprint or hold, or a link's value, is never overwritten by a load.
- S7: `SonosPendingClaim.Clear` is removed; `TryClear` is the only path (no tombstone there: a pending claim is bound to its code and replaced by the next one).
- Unit tests (`SonosProofVaultTests`) use a fake store with a throwing read, a throwing remove, a throwing write and empty values; the memory side (dirty and known flags) sits on MAUI statics and is covered by the vault tests plus the device check below.

#### Write-result design (wave 2026-12-05)

One design for what happens after a write, closing the three data-loss paths of `reviews/pr-1437-check-5.md` #1-#3 (the same area as the Storage design, third time): every write result has one owner, and nothing that drops another copy of a value runs before its owner says the write worked.

- W1: `SonosLinkedProof.PersistAsync` owns every write result of the proof and claim keys and returns `SonosPersistResult(ProofSaved, ClaimSaved)` (a key is saved when it is no longer dirty). The old Preferences proof is removed inside the proof persist, only when the SecureStorage write or removal worked (#1): until then it is the one copy that survives a kill, and an unlink whose tombstone and remove both failed no longer drops the legacy copy while the old SecureStorage proof stays.
- W2: the pending claim is cleared by `RememberAsync` only when `ClaimSaved` (#2); otherwise it stays as the one durable copy. `SonosPendingClaim.GetOrCreateAsync` reports its own write result to its caller (#4; trace line `sonos pending claim not saved`), and its comment no longer says the Worker keeps the first claim (confirm stores the latest, R4).
- W3: a renew answer destroys the app's claim and proof only when the call carried an old proof (`SonosProofRenewal.Interpret`, #3). A claim-only `404 unknown_home` is `ClaimUnknown`: settled for 6 hours, nothing forgotten, because the Worker answers that 404 also when it never stored the claim (a link made before the ALTERs ran). This replaces "or a claim renew" in renew design point 5.
- W4 (#5): the tombstone is best effort; `RemoveAsync` is true only when the tombstone or the remove worked. Whether an empty-string write works on the iOS Keychain is listed under *Not yet verified*.
- W5 (#6, style): `EnsureLoadedAsync`, `PersistAsync` and `ApplyLocked` are split to the 3-30 line rule; the poll token's `subscribed` bit is a named constant in `worker/sonos.ts`.

## Verification

- `node --test worker/*.test.mjs` and the Dino test project cover items 1, 2, 4 to 9 and 11; item 3 has a migration test.
- Items 3, 6 and 10 on a device (S21 and an iPhone) are listed under *Not yet verified* when the build run does not reach them.

## Not yet verified

- Item 6 (the `SonosLink_FreeOnly` alert before Sonos opens, 15 languages) on a device: link with a proof the Worker answers 403 for and see the alert (log `linked free-only, subscription not confirmed`). Owner: device-test.
- Items 3 and 1 on the S21 and an iPhone (device owner: device-test): link, subscribe later and see the proof attached; kill and restart the app and see the old Preferences proof moved (log `[SonosLink] proof loaded migrated=...`). Item 10 needs no device (checked by test: StoreKit2Answers never returns null).
- Write-result design W1-W4 on a device (device-test; the persist code sits on MAUI statics): on the S21 and an iPhone, the tombstone write (`SecureStorage.SetAsync(key, "")`) must not throw on the iOS Keychain (if it does, removal rests on Remove alone, which is still correct); no log line `sonos pending claim kept` after a normal link.
- Whole Sonos link flow on the S21 (link with and without a subscription, subscribe later, token refresh while a track is queued) [phone] (run by a device-test run).
- The same flow on an iPhone [owner] (iOS device check; no tool reaches it).
- The `sonos_homes` / `sonos_pending_links` ALTER lines in `docs/DEPLOYING.md` (five on `sonos_homes`) run by hand before the Worker deploy [owner]; the app and the Worker deploy together.
- Known: the iOS Keychain survives an uninstall, so a reinstalled app can find an old proof (the Worker then answers 404 `unknown_home` and the app forgets it); Android Auto Backup of SecureStorage is not excluded (MAUI removes an undecryptable key itself).

#### From review

review read: reviews/s466-high.md findings 6/6 "A renew that names an old proof no home holds still calls the store before answering 404"
review read: reviews/s466-medium.md findings 5/5 "_sentClaim is set on any 200"
review read: reviews/s466-check.md findings 4/4 "A malformed stored pending claim makes Connect fail on every retry"

- Applied from `reviews/s466-high.md`: #1, #2, #3, #5, #6 fixed (its Outcome section); #4 has its reason on the last line of this block.
- Applied from `reviews/s466-medium.md`: #1 (`claimStored` returned by the Worker, claim remembered only when true), #3 (untracked `tmp_d.txt`, `tmp_w.txt`) and #5 fixed (its Outcome section); #2 and #4 have their reasons in the lines below.
- s466 check pass (`reviews/s466-check.md`): 4 nits, none blocking, none fixed; they go to the follow-up list below.

*Follow-up list (s466 check pass):*

- `SonosLinkPage.xaml.cs:131`: `Decode` of the stored pending claim should validate the 32-hex shape and treat a malformed value as Absent (a bad claim now makes every Connect retry answer 400).
- `worker/sonos-link.ts:289`: `claimStored` is true while the homes table drops the claim when one of its ALTER columns is missing; report what was actually written.
- `SonosProofRenewal.cs:128`: a claim-only 404 is held 6 hours for every cause, including a home that is gone for good, so the app keeps the stale claim and retries every 6 hours; the Worker could answer a distinct reason (`unknown_claim`) so the app drops the claim.
- `worker/sonos-link.ts:696`: the D1 reads in `renewCall` run before the store-call limiter, so they are unthrottled (`purgeExpired` plus one or two reads per call, any claim-shaped string); consider a per-client limit before the lookups.
- Skipped #2 (`reviews/s466-medium.md`): "Free-only alert is awaited before Launcher.OpenAsync(callback); backgrounding leaves Sonos link stalled." - the free-only alert before the callback is the slice's chosen order; no data is lost.
- Skipped #4 (`reviews/s466-medium.md`): "Only the latest replaced token is kept (prev_token_hash); a second refresh within the hour drops T0, so a track queued under T0 gets 401." - one previous token is the slice's decided design; a second refresh inside one renew window is not a supported case.

- Skipped #5 (`reviews/pr-1437-check-2.md`): "Previous auth token accepted on /sonos/media for 60 minutes after refresh; consider a shorter window" - the 60-minute window on the media route only is this slice's item 2 as built, and the high pass reviewed it.
- Skipped #6 (`reviews/pr-1437-check-2.md`): "Partial ALTER (claim_hash present, prev_token_* missing) drops the claim and logs misleading" - a wrong log name on a half-run ALTER only; the deploy step says to run every ALTER line (now five). Follow-up line: log the real column.
- Skipped #7 (`reviews/pr-1437-check-2.md`): "renewHomeOf ignores oldProof when the claim matches, so a claimant can attach any store-confirmed proof not yet held by another home" - the claim is a 256-bit secret kept in SecureStorage, so only the app that linked the home can use it. Follow-up line: document it in the Worker comment.
- Skipped #2 (`reviews/pr-1437-check-3.md`): "A missing `proof` column is told from a missing `prev_token_*` column by testing the message for "prev_token"; if D1 puts the SQL text in the message, the media query (WHERE has prev_token_hash) matches too and the error is rethrown, so paid media requests fail before the ALTERs." - the SQLite "no such column" message names the column, so the match holds for D1's message today. Follow-up line: tell the columns apart by a code-based check.
- Skipped #3 (`reviews/pr-1437-check-3.md`): "The five ALTERs are all-or-nothing but the fallback ladder reasons only about claim vs proof." - DEPLOYING.md says to run all five ALTER lines before the deploy; a partial run is an operator error the deploy note covers.
- Skipped #4 (`reviews/pr-1437-check-3.md`): "Renew finds the home by claim before the store check, so unknown claims get a cheap unthrottled 404 while known claims reach the throttled call; the answers let a caller test claim existence." - an unknown claim is a 256-bit random value, so guessing one through the unthrottled 404 is not practical.
- Skipped #4 (`reviews/s466-high.md`): "The first tier writes `claim_hash` with `prev_token_hash`, `prev_token_at`, `prev_proof_hash` in one batch; if any of the five hand-run ALTERs is missing the batch fails on a missing column and drops to the proof-only tier, which stores no claim." - the missing ALTER is already a documented hand step in docs/DEPLOYING.md; the silent drop is the slice's chosen failure mode and a design change is out of scope (caller's call).
