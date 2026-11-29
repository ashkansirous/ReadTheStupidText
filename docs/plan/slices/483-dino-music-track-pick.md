### Slice 483 — Dino: pick the background music (20 free tracks, the owner keeps 10 and sets the order and loudness), hosted as a music pack
**Product:** Dino

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started.*

**Touches:** `content/dino/music/` (new), `tools/dino/music/` (new: fetch, licence record, encode and pack scripts), the packs release workflow under `.github/workflows/` (only to add the music pack).

**Starts after:** none. Its work starts with the owner's listening choice (`voice-pick` agent).

## Why

Parents asked for soothing background music while books play (Slice 484 plays it). This slice chooses the tracks and makes them downloadable.

## Decisions (owner, 2026-11-29)

1. "we should have a list of soothing music that is free and we should have an ordered playlist that would play one after each other."
2. "pick 20, so I can take 10 out of." The owner keeps 10 and sets the default order.
3. Accepted in RefineScope: the tracks are downloaded once, like audio packs, not built into the app.
4. "I will set the default loudness myself."
5. Owner, 2026-11-29, Claude Design canvas (note `noscreen`): this slice has no app screen; the owner's listening page is made by the `voice-pick` agent.

## Work

- [ ] 1. Find 20 calm instrumental tracks (lullaby, soft piano, ambient; no words, no sudden loud parts; 2-6 minutes) whose licence allows use in a paid app: CC0 or equivalent first, a licence asking only for a credit second. No GPL/LGPL, CC-BY-SA, NC or ND licences (repo licence rules). Record each track's source URL, author, licence text and date in `tools/dino/music/licences.json`.
- [ ] 2. Encode all to AAC `.m4a` (like the animal sounds) at the same loudness, with a short fade at start and end so a track change is smooth.
- [ ] 3. Listening page through the `voice-pick` agent: each of the 20 tracks, and one track under a page read in the narrator voice at several music loudness levels. The owner picks 10, sets their order and picks the default loudness. Write the answers under *Owner's picks*.
- [ ] 4. Build the music pack from the 10 picks in the owner's order (manifest: track id, title, length, hash, default order, default loudness), publish it as a `packs-<n>` release (no ask needed), and record the URL here. Track ids and titles are what Slice 484's music page lists (MU2).
- [ ] 5. Any credit a licence asks for is recorded here for Slice 484's About page item.

## Design

No screen change in the app (canvas note `noscreen`): "483 music pick: the owner's listening page, made by the voice-pick agent." The track names shown on the music page board (MU2, `Music.dc.html`, `[Track n name]` and `[m:ss]`) are placeholders until this slice's picks; the real titles and lengths come from the pack manifest. Mock: `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/`.

## Owner's picks

_(filled by item 3)_

## Verification

- `licences.json` lists all 20 candidates with licence text; the published pack manifest holds the 10 picks in the owner's order with the owner's loudness; every file's hash matches.

#### Not yet verified

#### Follow-ups
