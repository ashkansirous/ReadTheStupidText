# Slice 501 — Dino: dinoreader.sirous.uk pages move to elinsoft.co.uk/dino (301)
**Product:** Dino

*Planned 2026-12-02.* The owner: "update the marketing url to https://elinsoft.co.uk/dino for all of them instead of https://dinoreader.sirous.uk/ and put a permanent redirect in https://dinoreader.sirous.uk/ to redirect there".

**Touches:** `worker/index.ts`, `worker/legacy-host-redirect.mjs` (new), `worker/legacy-host-redirect.test.mjs` (new), `wrangler.jsonc`, `wrangler.workers-dev.jsonc`, `worker/legacy-host-redirect.d.mts` (new), `docs/store-listings/dino/appstore.md`, `docs/DEPLOYING.md`, `site/dino/index.html`, `worker/CLAUDE.md`, this file.

## Why only some paths

Installed apps, Alexa, Sonos, CI and printed books all call dinoreader.sirous.uk directly (ground-in-code, 2026-12-02): `StoreClient.cs:195` (stories, books, app-config, store, crash, events), `alexa/skill-package/skill.json:48-55` (endpoint `/alexa`, privacy), `SonosLink.cs:16,52` (`/dino/sonos-link.html`), `/sonos`, `/dino/alexa-clips/*`, `/dino/sonos*`, `/book/*` (printed-book links), `.github/scripts/publish-store-books.mjs:54-55`. Every store listing and the Alexa skill give `/privacy` or `/privacy.html` as the privacy policy. None of these can follow a page move, so they keep serving.

## Decisions (decided by this session)

- **Redirected with 301 to `https://elinsoft.co.uk/dino`:** on hostname `dinoreader.sirous.uk` only, the home page paths `/`, `/index.html`, `/dino`, `/dino/`, `/dino/index.html`, and `/download` plus anything under `/download/`. Query strings are dropped.
- **Everything else keeps serving as today**, including `/privacy`, `/privacy.html`, `/books`, `/stats`, every `/api/*`, `/sonos*`, `/alexa*`, `/book/*` and every `/dino/*` file. `dino.elinsoft.co.uk` is not redirected at all (it is the Sonos reporting host).
- Check order in `serveAsset`: after `isHiddenDinoPath`, before `canonicalRedirect`.

## Work

- [x] 1. `worker/legacy-host-redirect.mjs` (new): a pure `legacyHostRedirect(hostname, pathname)` returning the target URL or `null`, with the host, target and path list as named constants. `worker/index.ts` `serveAsset` returns `Response.redirect(target, 301)` when it is not null.
- [x] 2. `worker/legacy-host-redirect.test.mjs` (new, `node --test`): each redirected path gives 301 to the target; each kept path above gives null; `dino.elinsoft.co.uk/` and `readthestupidtext.sirous.uk/` give null; `/download/android` redirects.
- [x] 3. **Deploy gap:** Workers Builds runs plain `npx wrangler deploy`, so `worker/check-site-eol.mjs` (part of the `deploy` npm script) no longer runs. Add a `build.command` of `node worker/check-site-eol.mjs` to `wrangler.jsonc` (confirm the field with context7 first) and fix the deploy line in `worker/CLAUDE.md`.

## Verification

*Done 2026-12-02 (live results under *Built*).*

- [x] `node --test worker/*.test.mjs` passes, and `node worker/check-configs.mjs` still passes.
- [x] After the merge, the Workers Builds deploy succeeds, then live: `curl -sI https://dinoreader.sirous.uk/` shows `301` and `location: https://elinsoft.co.uk/dino`; `curl -s -o /dev/null -w '%{http_code}' https://dinoreader.sirous.uk/api/app-config` gives 200, `/privacy` gives 200, and `https://dino.elinsoft.co.uk/` gives 200.

## Built

*Built 2026-12-02, merged as PR #1522 (d280b5302), verified live 2026-12-02 21:26 GMT after the Workers Builds deploy: `https://dinoreader.sirous.uk/` gives 301 `Location: https://elinsoft.co.uk/dino`; `/download/android` gives 301 to the same; `/api/app-config` 200; `/privacy` 200; `https://dino.elinsoft.co.uk/` 200; `https://elinsoft.co.uk/dino` 200.*

- `worker/legacy-host-redirect.mjs` (+ `.d.mts`): pure `legacyHostRedirect`. `worker/index.ts` `serveAsset` returns `Response.redirect(target, 301)` after `isHiddenDinoPath` and before `canonicalRedirect`. Unit and source-pinning tests in `worker/legacy-host-redirect.test.mjs`. `build.command` `node worker/check-site-eol.mjs` in `wrangler.jsonc` and `wrangler.workers-dev.jsonc`. The deploy lines in `worker/CLAUDE.md` and `docs/DEPLOYING.md` are fixed.

*Changed while building (from review 1):*

- `BOOK_LINK_TARGET` in both wrangler configs is now `https://elinsoft.co.uk/dino`, so printed-book `/book/*` links forward in one hop (`/book/` itself is not redirected).
- `docs/store-listings/dino/appstore.md` Marketing URL is now `https://elinsoft.co.uk/dino`; the Support URL is unchanged on purpose.
- `site/dino/index.html` `og:url` is the new address.

*From review:*

- High pass (`D:/ReadTheStupidText-worktrees/review-501-high.md`): findings fixed. Left on purpose: `build.command` also runs before `wrangler dev` (harmless); the Support URL stays because it still works through the redirect-free `/privacy` and similar paths.
- Medium pass (`D:/ReadTheStupidText-worktrees/review-501-medium.md`): no blocking findings; 5 nits left: in-product links in `site/dino/sonos-link.html:34,41` and `site/index.html:206` still use the old host (one extra 301 hop); 301 applies to all methods and drops the query (only home and download paths, GET pages); the order test uses `indexOf` on the whole file; `worker-configuration.d.ts` and `worker/book-links.test.mjs` still carry the old `BOOK_LINK_TARGET` literal; `build.command` runs on every `wrangler dev` and deploy.

#### For CLAUDE.md (lifted 2026-12-02)

- (`worker/CLAUDE.md`) `dinoreader.sirous.uk` home and `/download` paths 301 to `https://elinsoft.co.uk/dino`; every API, privacy, sonos, alexa, book and `/dino/*` file path keeps serving on the old host because installed apps call it. (Slice 501: docs/plan/slices/501-dino-old-host-redirect.md)
