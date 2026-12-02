// Slice 501: the old Dino host's home and download pages moved to the Elinsoft site. Pure, so node can test it
// (worker/legacy-host-redirect.test.mjs). Everything else on the old host (apps, Alexa, Sonos, privacy, printed-book links)
// keeps serving, because installed apps and printed books cannot follow a move.

export const LEGACY_DINO_HOST = "dinoreader.sirous.uk";
export const LEGACY_REDIRECT_TARGET = "https://elinsoft.co.uk/dino";
export const LEGACY_REDIRECT_STATUS = 301;

const REDIRECTED_PATHS = ["/", "/index.html", "/dino", "/dino/", "/dino/index.html", "/download"];
const REDIRECTED_PREFIXES = ["/download/"];

// The target URL for a page that moved, or null when the request is served as before. Query strings are dropped by design.
export function legacyHostRedirect(hostname, pathname) {
  if (hostname !== LEGACY_DINO_HOST) return null;
  const moved = REDIRECTED_PATHS.includes(pathname) || REDIRECTED_PREFIXES.some((prefix) => pathname.startsWith(prefix));
  return moved ? LEGACY_REDIRECT_TARGET : null;
}
