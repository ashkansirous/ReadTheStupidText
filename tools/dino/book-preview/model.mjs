// Slice 496: pure logic of the live preview page (no file access): the story's pages, the Farsi lines and each page's status from
// docs/books/<stem>/picture-log.jsonl (Slice 495). build-preview.mjs does the file work around it.

export const COVER = 'cover';
export const BACK_COVER = 'back-cover';
export const NO_LOG_STATUS = 'installed';
export const UNDRAWN_STATUS = 'undrawn';

// Event -> badge text and colour tone (ok green, work amber, fail red).
export const STATUS = {
  refused: { label: 'Gemini refused', tone: 'fail' },
  saved: { label: 'Drawn, not checked yet', tone: 'work' },
  'check-pass': { label: 'Passed check', tone: 'work' },
  'check-fail': { label: 'Failed check', tone: 'fail' },
  'review-pass': { label: 'Passed review', tone: 'ok' },
  'review-fail': { label: 'Failed review', tone: 'fail' },
  'owner-accept': { label: 'Accepted by you', tone: 'ok' },
  'owner-reject': { label: 'Rejected by you', tone: 'work' },
  installed: { label: 'In the book', tone: 'ok' },
  [UNDRAWN_STATUS]: { label: 'Not drawn yet', tone: 'work' },
};

export function splitStoryPages(storyText) {
  return storyText.replace(/\r\n/g, '\n').split(/\n---\n/).map(page => page.trim()).filter(Boolean);
}

const stripQuotes = text => text.replace(/["“”]/g, '');

// A line the translation file knows is swapped whole; the rest of the page keeps its English (never a half-translated sentence).
export function farsiFor(pageText, translations) {
  const keys = Object.keys(translations).sort((a, b) => b.length - a.length);
  const flat = pageText.replace(/\n+/g, ' ');
  let out = flat;
  let hits = 0;
  for (const key of keys) {
    if (out.includes(key)) { out = out.split(key).join(translations[key]); hits++; }
  }
  if (!hits) return '';
  return stripQuotes(out).replace(/\s+/g, ' ').trim();
}

// A line that cannot be read is skipped (the log writer does the same), never a stop.
export function parseLog(text) {
  const rows = [];
  for (const line of text.split('\n')) {
    if (!line.trim()) continue;
    try { const row = JSON.parse(line); if (row && typeof row === 'object') rows.push(row); } catch { /* skipped */ }
  }
  return rows;
}

export const pageKey = value => `${value}`.trim().toLowerCase();

// Each try keeps its own picture: `kept` is the per-try copy picture-log.ps1 made when the try was saved; `file` is the shared
// path the picture was saved at (every try of a page saves to the same name), so it is trusted only for the newest try that used it.
export function groupTries(rows, key) {
  const tries = new Map();
  let seq = 0;
  for (const row of rows) {
    if (pageKey(row.page) !== key) continue;
    const number = Number(row.try) || 1;
    if (!tries.has(number)) tries.set(number, { try: number, events: [], file: '', kept: '', fileReused: false, prompt: '' });
    const entry = tries.get(number);
    entry.events.push({ ...row, seq: seq++ });
    if (row.file) entry.file = row.file;
    if (row.kept) entry.kept = row.kept;
  }
  const sorted = [...tries.values()].sort((a, b) => a.try - b.try);
  sorted.forEach((entry, i) => { entry.fileReused = !!entry.file && sorted.slice(i + 1).some(later => later.file === entry.file); });
  return sorted;
}

export function triedStatus(entry) {
  return entry.events[entry.events.length - 1].event;
}

export function triedReason(entry) {
  for (let i = entry.events.length - 1; i >= 0; i--) {
    if (entry.events[i].reason) return entry.events[i].reason;
  }
  return '';
}

// The picture the page shows: the try of the owner's newest decision when that is an accept (even an old try) and nothing was
// drawn after it; after a reject, or a redraw, the newest try.
// The decision is tracked per try: the newest owner-accept stands unless that same try was rejected after it, or any try was saved
// after it. A reject of another (older) try never moves the card.
export function currentTry(tries) {
  if (!tries.length) return null;
  const events = tries.flatMap(entry => entry.events.map(row => ({ entry, row })));
  const accept = events.filter(item => item.row.event === 'owner-accept').sort((a, b) => a.row.seq - b.row.seq).pop();
  if (!accept) return tries[tries.length - 1];
  const undone = events.some(item => item.row.seq > accept.row.seq
    && ((item.row.event === 'owner-reject' && item.entry === accept.entry) || item.row.event === 'saved'));
  return undone ? tries[tries.length - 1] : accept.entry;
}

export function pageIds(count) {
  return [COVER, ...Array.from({ length: count }, (_, i) => `${i + 1}`), BACK_COVER];
}

export function pageLabel(id) {
  if (id === COVER) return 'Cover';
  if (id === BACK_COVER) return 'Back cover';
  return `Page ${id}`;
}

// pictureFor(pageId, tryOrNull) is the caller's file lookup: it returns { name, small } or null.
export function buildPages({ storyText, translations, logRows, pictureFor }) {
  const texts = splitStoryPages(storyText);
  return pageIds(texts.length).map(id => {
    const tries = groupTries(logRows, id);
    const current = currentTry(tries);
    const text = /^\d+$/.test(id) ? texts[Number(id) - 1] : '';
    const picture = pictureFor(id, current);
    const status = current ? triedStatus(current) : (picture ? NO_LOG_STATUS : UNDRAWN_STATUS);
    return {
      id, label: pageLabel(id), status, statusLabel: STATUS[status]?.label ?? status, tone: STATUS[status]?.tone ?? 'work',
      note: current ? triedReason(current) : (picture ? 'In the book; no picture log for this page.' : ''),
      en: text, fa: text ? farsiFor(text, translations) : '',
      currentTry: current ? current.try : 0, picture,
      tries: tries.map(entry => ({
        try: entry.try, status: triedStatus(entry), statusLabel: STATUS[triedStatus(entry)]?.label ?? triedStatus(entry),
        tone: STATUS[triedStatus(entry)]?.tone ?? 'work', reason: triedReason(entry), picture: pictureFor(id, entry, true),
        time: entry.events[entry.events.length - 1].time ?? '',
      })),
    };
  });
}

export function summarize(pages) {
  const done = pages.filter(page => page.tone === 'ok').length;
  return { done, total: pages.length };
}
