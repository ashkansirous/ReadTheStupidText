// Run: node --test worker/legacy-host-redirect.test.mjs (Slice 501: old Dino host pages 301 to elinsoft.co.uk/dino).
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

import { LEGACY_DINO_HOST, LEGACY_REDIRECT_STATUS, LEGACY_REDIRECT_TARGET, legacyHostRedirect } from "./legacy-host-redirect.mjs";

const MOVED = ["/", "/index.html", "/dino", "/dino/", "/dino/index.html", "/download", "/download/", "/download/android", "/download/windows/x"];
const KEPT = [
  "/privacy", "/privacy.html", "/books", "/stats", "/api/app-config", "/api/stories", "/api/stories/x", "/api/events", "/api/crash",
  "/api/store/apple", "/sonos", "/sonos/v2.0/timePlayed", "/alexa", "/book/love-from-seagull-island", "/dino/sonos-link.html",
  "/dino/alexa-clips/a.mp3", "/dino/privacy.html", "/downloads", "/downloadx",
];

test("the status is a permanent redirect", () => {
  assert.equal(LEGACY_REDIRECT_STATUS, 301);
});

for (const path of MOVED) {
  test(`${path} on the old host goes to the Elinsoft page`, () => {
    assert.equal(legacyHostRedirect(LEGACY_DINO_HOST, path), LEGACY_REDIRECT_TARGET);
  });
}

for (const path of KEPT) {
  test(`${path} on the old host keeps serving`, () => {
    assert.equal(legacyHostRedirect(LEGACY_DINO_HOST, path), null);
  });
}

// worker/index.ts uses extensionless imports, so node cannot load serveAsset; its wiring is pinned by reading the source (as book-links.test.mjs does).
test("serveAsset answers the moved pages with a 301 to the Elinsoft page, before canonicalRedirect and the assets", () => {
  const source = readFileSync(new URL("./index.ts", import.meta.url), "utf8");
  const at = (needle) => {
    const index = source.indexOf(needle);
    assert.notEqual(index, -1, needle);
    return index;
  };
  const moved = at("legacyHostRedirect(url.hostname, url.pathname)");
  assert.ok(source.slice(moved).includes("Response.redirect(moved, LEGACY_REDIRECT_STATUS)"));
  assert.ok(at("isHiddenDinoPath(url.hostname") < moved, "after the hidden-path 404");
  assert.ok(moved < at("canonicalRedirect(url.hostname"), "before canonicalRedirect");
  assert.ok(moved < at("env.ASSETS.fetch("), "before the assets");
});

test("the 301 carries the Elinsoft location, and /privacy is not redirected", () => {
  const response = Response.redirect(legacyHostRedirect(LEGACY_DINO_HOST, "/"), LEGACY_REDIRECT_STATUS);
  assert.equal(response.status, 301);
  assert.equal(response.headers.get("location"), "https://elinsoft.co.uk/dino");
  assert.equal(legacyHostRedirect(LEGACY_DINO_HOST, "/privacy"), null);
});

test("printed-book links forward to the Elinsoft page in one hop in both wrangler configs", () => {
  for (const file of ["../wrangler.jsonc", "../wrangler.workers-dev.jsonc"]) {
    const text = readFileSync(new URL(file, import.meta.url), "utf8");
    assert.ok(text.includes(`"BOOK_LINK_TARGET": "${LEGACY_REDIRECT_TARGET}"`), file);
  }
});

test("other hosts are never redirected", () => {
  for (const host of ["dino.elinsoft.co.uk", "readthestupidtext.sirous.uk", "readthestupidtext.workers.dev"]) {
    for (const path of MOVED) assert.equal(legacyHostRedirect(host, path), null);
  }
});
