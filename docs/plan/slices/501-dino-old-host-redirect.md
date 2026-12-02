# Slice 501 — Dino: dinoreader.sirous.uk pages move to elinsoft.co.uk/dino (301)
**Product:** Dino

*Planned 2026-12-02.* The owner: "update the marketing url to https://elinsoft.co.uk/dino for all of them instead of https://dinoreader.sirous.uk/ and put a permanent redirect in https://dinoreader.sirous.uk/ to redirect there".

**Touches:** `worker/index.ts`, `worker/legacy-host-redirect.mjs` (new), `worker/legacy-host-redirect.test.mjs` (new), `wrangler.jsonc`, `worker/CLAUDE.md`, this file.

## Why only some paths

Installed apps, Alexa, Sonos, CI and printed books all call dinoreader.sirous.uk directly (ground-in-code, 2026-12-02): `StoreClient.cs:195` (stories, books, app-config, store, crash, events), `alexa/skill-package/skill.json:48-55` (endpoint `/alexa`, privacy), `SonosLink.cs:16,52` (`/dino/sonos-link.html`), `/sonos`, `/dino/alexa-clips/*`, `/dino/sonos*`, `/book/*` (printed-book links), `.github/scripts/publish-store-books.mjs:54-55`. Every store listing and the Alexa skill give `/privacy` or `/privacy.html` as the privacy policy. None of these can follow a page move, so they keep serving.

## Decisions (decided by this session)

- **Redirected with 301 to `https://elinsoft.co.uk/dino`:** on hostname `dinoreader.sirous.uk` only, the home page paths `/`, `/index.html`, `/dino`, `/dino/`, `/dino/index.html`, and `/download` plus anything under `/download/`. Query strings are dropped.
- **Everything else keeps serving as today**, including `/privacy`, `/privacy.html`, `/books`, `/stats`, every `/api/*`, `/sonos*`, `/alexa*`, `/book/*` and every `/dino/*` file. `dino.elinsoft.co.uk` is not redirected at all (it is the Sonos reporting host).
- Check order in `serveAsset`: after `isHiddenDinoPath`, before `canonicalRedirect`.

## Work

- [ ] 1. `worker/legacy-host-redirect.mjs` (new): a pure `legacyHostRedirect(hostname, pathname)` returning the target URL or `null`, with the host, target and path list as named constants. `worker/index.ts` `serveAsset` returns `Response.redirect(target, 301)` when it is not null.
- [ ] 2. `worker/legacy-host-redirect.test.mjs` (new, `node --test`): each redirected path gives 301 to the target; each kept path above gives null; `dino.elinsoft.co.uk/` and `readthestupidtext.sirous.uk/` give null; `/download/android` redirects.
- [ ] 3. **Deploy gap:** Workers Builds runs plain `npx wrangler deploy`, so `worker/check-site-eol.mjs` (part of the `deploy` npm script) no longer runs. Add a `build.command` of `node worker/check-site-eol.mjs` to `wrangler.jsonc` (confirm the field with context7 first) and fix the deploy line in `worker/CLAUDE.md`.

## Verification

- `node --test worker/*.test.mjs` passes, and `node worker/check-configs.mjs` still passes.
- After the merge, the Workers Builds deploy succeeds, then live: `curl -sI https://dinoreader.sirous.uk/` shows `301` and `location: https://elinsoft.co.uk/dino`; `curl -s -o /dev/null -w '%{http_code}' https://dinoreader.sirous.uk/api/app-config` gives 200, `/privacy` gives 200, and `https://dino.elinsoft.co.uk/` gives 200.
