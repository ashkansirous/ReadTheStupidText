// Slice 497: gathers the input of the picture-lessons agent and prints it as one JSON document. It does NOT classify: it never reads
// the free text of a note. The agent reads the notes and groups them into mistake kinds itself.
//   node tools/dino/picture-lessons/collect.mjs [--root <repo>] [--lessons <gemini-lessons.md>] [--since <ISO date or time>] [--first-run]
// Reads every docs/books/*/picture-log.jsonl line it has not read before. "Read before" is the `Lines read: <stem>=<n>, ...` line of
// gemini-lessons.md (a log is append-only, so lines after the n-th are new, and a book with no entry is all new, even when its PR merged
// after the last run). With no `Lines read:` line it falls back to the time of each line against `Last run:`. --since (time) wins over both.
// With neither line (a first run, or --first-run) it reads everything and also each content/dino/*/art.md `## Check results` and `## Accepted by the user`.
// Prints: sinceUsed, firstRun, noNewTries, linesRead (the line to write back), counts (tries, passed, failed, refused, from the
// verdict events only), byModel and byAccount (the same counts), tries (each try with a new row: page, try, model, account, status,
// prompt, the checker's notes, its owner rows and the prompt of the next passing try of the page), ownerRows (new owner rows),
// overrules (the owner against the checker, by verdict) and, on a first run, artNotes.
// A try is counted once, in the run that reads its verdict row (check/review pass or fail, or a refusal); a try that is only saved so far
// is listed with status `unchecked` and counted when its verdict arrives. A try whose status changes in a later run (check-pass, then
// review-fail) is counted again in that run with its latest status and listed under `changed` (the earlier counts are not rewritten).
// Read-only: it writes nothing. Exit 0 always on a readable repo, 1 on a bad argument.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const DEFAULT_ROOT = path.resolve(HERE, '..', '..', '..');
const LESSONS_REL = '.claude/skills/create-dino-story/gemini-lessons.md';
const LAST_RUN_PATTERN = /^Last run:[ \t]*(.*?)[ \t\r]*$/m;
const LINES_READ_PATTERN = /^Lines read:[ \t]*(.*?)[ \t\r]*$/m;
const PROMPT_LIMIT = 700;
const NOTE_LIMIT = 400;
const FAIL_EVENTS = ['check-fail', 'review-fail'];
const PASS_EVENTS = ['check-pass', 'review-pass'];
const REFUSED_EVENT = 'refused';
const OWNER_EVENTS = ['owner-accept', 'owner-reject'];
const STATUSES = ['passed', 'failed', 'refused'];

export function parseLastRun(lessonsText) {
  const match = LAST_RUN_PATTERN.exec(lessonsText ?? '');
  const value = match ? match[1].trim() : '';
  if (!value) return null;
  const time = Date.parse(value);
  return Number.isNaN(time) ? null : { text: value, time };
}

// "Lines read: book-a=12, book-b=30" -> { 'book-a': 12, 'book-b': 30 }; null when the line is missing or empty.
export function parseLinesRead(lessonsText) {
  const match = LINES_READ_PATTERN.exec(lessonsText ?? '');
  if (!match || !match[1]) return null;
  const counts = {};
  for (const part of match[1].split(',')) {
    const [stem, count] = part.split('=').map((s) => s.trim());
    if (stem && stem !== '__proto__' && /^\d+$/.test(count ?? '')) counts[stem] = Number(count);
  }
  return Object.keys(counts).length ? counts : null;
}

// Rows of one log. `lineCount` counts every complete non-empty line, also one that is not JSON, so it matches `Lines read:`.
// A last line with no newline is read (and counted) when it parses as JSON; one that does not parse may be half written, so it is
// neither read nor counted and the next run reads it once it is complete.
export function readLog(file, warn = () => {}) {
  if (!fs.existsSync(file)) return [];
  const rows = [];
  const text = fs.readFileSync(file, 'utf8');
  const pieces = text.split('\n');
  const tail = pieces.pop(); // the text after the last newline: '' for a finished file, a partial line otherwise
  if (tail.trim()) {
    try { JSON.parse(tail); pieces.push(tail); } catch { warn(`${file}:${pieces.length + 1} ends without a newline and is not JSON yet, left unread`); }
  }
  let lineNumber = 0;
  pieces.forEach((line, index) => {
    if (!line.trim()) return;
    lineNumber += 1;
    try { rows.push({ ...JSON.parse(line), _line: lineNumber }); } catch { warn(`${file}:${index + 1} is not JSON, skipped`); }
  });
  rows.lineCount = lineNumber;
  return rows;
}

function clip(text, limit) {
  const value = String(text ?? '').replace(/\s+/g, ' ').trim();
  return value.length > limit ? `${value.slice(0, limit)}...` : value;
}

// The book is the log's folder (`_stem`), never the row's own `stem` field, which may be missing or copied from another book.
const stemOf = (row) => row._stem ?? row.stem;
const tryKey = (row) => `${stemOf(row)}|${row.page}|${row.try}`;
const rowTime = (row) => Date.parse(row.time ?? '') || 0;
const isVerdict = (row) => FAIL_EVENTS.includes(row.event) || PASS_EVENTS.includes(row.event) || row.event === REFUSED_EVENT;

// The verdict of a try from its event names only (never from words): a refusal, else any failure, else a pass, else none yet.
function statusOf(rows) {
  if (rows.some((r) => r.event === REFUSED_EVENT)) return 'refused';
  if (rows.some((r) => FAIL_EVENTS.includes(r.event))) return 'failed';
  if (rows.some((r) => PASS_EVENTS.includes(r.event))) return 'passed';
  return 'unchecked';
}

// Every try's rows together, so a check row can be matched to what the same try's `saved` line says (model, account, prompt).
function indexTries(allRows) {
  const tries = new Map();
  for (const row of allRows) {
    const key = tryKey(row);
    if (!tries.has(key)) tries.set(key, { stem: stemOf(row), page: row.page, try: row.try, rows: [] });
    tries.get(key).rows.push(row);
  }
  for (const entry of tries.values()) {
    const saved = entry.rows.find((r) => r.event === 'saved' || r.event === REFUSED_EVENT) ?? entry.rows[0];
    entry.model = saved.model || entry.rows.find((r) => r.model)?.model || '';
    entry.account = saved.account || entry.rows.find((r) => r.account)?.account || '';
    entry.prompt = saved.prompt || entry.rows.find((r) => r.prompt)?.prompt || '';
    const own = entry.rows.filter((r) => !OWNER_EVENTS.includes(r.event));
    entry.time = Math.max(-Infinity, ...own.map(rowTime));
    entry.status = statusOf(entry.rows);
    entry.touched = own.some((r) => r._new);        // listed for the agent
    // counted once, in the run that reads its first verdict row; a later verdict row that leaves the status as it was is listed, not
    // counted again. One that changes the status (check-pass, then review-fail) is counted again with the latest status and the try is
    // marked `changed` (the earlier run's counts are not rewritten).
    const before = statusOf(entry.rows.filter((r) => !r._new));
    entry.counted = own.some((r) => r._new && isVerdict(r)) && before !== entry.status;
    entry.changed = entry.counted && before !== 'unchecked';
    entry.previousStatus = before;
  }
  return tries;
}

const newCounts = () => ({ tries: 0, passed: 0, failed: 0, refused: 0 });

function add(map, name, status) {
  const label = name || '(unknown)';
  if (!map[label]) map[label] = newCounts();
  map[label].tries += 1;
  if (STATUSES.includes(status)) map[label][status] += 1;
}

// The prompt of the next passing try of the same page, for a failed or refused try (only tries that logged a prompt).
function nextPass(entry, tries) {
  const later = [...tries.values()]
    .filter((t) => t.stem === entry.stem && String(t.page) === String(entry.page) && t.status === 'passed' && t.prompt && t.time > entry.time)
    .sort((a, b) => a.time - b.time)[0];
  return later ? { try: later.try, prompt: clip(later.prompt, PROMPT_LIMIT), model: later.model, account: later.account } : undefined;
}

function describe(entry, tries) {
  const notes = entry.rows
    .filter((r) => !OWNER_EVENTS.includes(r.event) && (r.event !== 'saved' || r.reason))
    .map((r) => ({ event: r.event, by: r.by, time: r.time, note: clip(r.reason, NOTE_LIMIT) }));
  const owner = entry.rows.filter((r) => OWNER_EVENTS.includes(r.event)).map((r) => ({ event: r.event, time: r.time, note: clip(r.reason, NOTE_LIMIT) }));
  const out = {
    stem: entry.stem, page: entry.page, try: entry.try, model: entry.model, account: entry.account, status: entry.status,
    counted: entry.counted, ...(entry.changed ? { changedFrom: entry.previousStatus } : {}), prompt: clip(entry.prompt, PROMPT_LIMIT), notes, owner,
  };
  const fix = entry.status === 'passed' || entry.status === 'unchecked' ? undefined : nextPass(entry, tries);
  if (fix) out.nextPass = fix;
  return out;
}

// Rows must carry `_new` (set by collect). Counts are of tries, never of words.
export function summarise(allRows) {
  const tries = indexTries(allRows);
  const listed = [...tries.values()].filter((t) => t.touched);
  const counts = newCounts();
  const byModel = {};
  const byAccount = {};
  for (const entry of listed.filter((t) => t.counted)) {
    counts.tries += 1;
    if (STATUSES.includes(entry.status)) counts[entry.status] += 1;
    add(byModel, entry.model, entry.status);
    add(byAccount, entry.account, entry.status);
  }
  const ownerRows = allRows.filter((r) => OWNER_EVENTS.includes(r.event) && r._new)
    .map((r) => ({ stem: stemOf(r), page: r.page, try: r.try, event: r.event, note: clip(r.reason, NOTE_LIMIT) }));
  const changed = listed.filter((t) => t.changed).map((t) => ({ stem: t.stem, page: t.page, try: t.try, from: t.previousStatus, to: t.status }));
  return { counts, byModel, byAccount, changed, tries: listed.map((t) => describe(t, tries)), ownerRows, overrules: findOverrules(allRows) };
}

// The owner against the checker, by verdict: owner-accept of a try the checker or reviewer failed, owner-reject of one they passed.
// Counted by the owner row's own newness, so an overrule is reported once, in the run after it was logged.
function findOverrules(allRows) {
  const found = [];
  for (const row of allRows.filter((r) => OWNER_EVENTS.includes(r.event) && r._new)) {
    const checks = allRows.filter((r) => tryKey(r) === tryKey(row) && r.by !== 'owner' && !OWNER_EVENTS.includes(r.event));
    const failed = checks.some((r) => FAIL_EVENTS.includes(r.event));
    const passed = checks.some((r) => PASS_EVENTS.includes(r.event));
    const accept = row.event === 'owner-accept';
    if ((accept && failed) || (!accept && passed && !failed)) {
      found.push({
        stem: stemOf(row), page: row.page, try: row.try, ownerEvent: row.event, ownerWords: clip(row.reason, NOTE_LIMIT),
        checkerSaid: clip(checks.filter(isVerdict).map((r) => `${r.event}: ${r.reason}`).join(' | '), NOTE_LIMIT),
      });
    }
  }
  return found;
}

// A markdown section's table rows or bullet lines, from `## <prefix>` to the next `## `.
export function sectionLines(markdown, headingPrefix) {
  const lines = markdown.split('\n');
  const start = lines.findIndex((l) => l.toLowerCase().startsWith(`## ${headingPrefix.toLowerCase()}`));
  if (start < 0) return [];
  const body = [];
  for (const line of lines.slice(start + 1)) {
    if (line.startsWith('## ')) break;
    if (line.trim() && !/^\|\s*-{2,}/.test(line) && !/^\|\s*Page\s*\|/i.test(line)) body.push(clip(line, NOTE_LIMIT));
  }
  return body;
}

export function readArtNotes(root) {
  const base = path.join(root, 'content', 'dino');
  if (!fs.existsSync(base)) return [];
  const notes = [];
  for (const stem of fs.readdirSync(base).sort()) {
    const file = path.join(base, stem, 'art.md');
    if (!fs.existsSync(file)) continue;
    const text = fs.readFileSync(file, 'utf8');
    const checkResults = sectionLines(text, 'Check results');
    const accepted = sectionLines(text, 'Accepted by the user');
    if (checkResults.length || accepted.length) notes.push({ stem, checkResults, accepted });
  }
  return notes;
}

// Every log row with its book folder (`_stem`), plus how many complete lines each log holds (`linesRead`, the line to write back).
export function readAllLogs(root, warn) {
  const base = path.join(root, 'docs', 'books');
  const rows = [];
  const linesRead = {};
  if (!fs.existsSync(base)) return { rows, linesRead };
  for (const stem of fs.readdirSync(base).sort()) {
    const logRows = readLog(path.join(base, stem, 'picture-log.jsonl'), warn);
    if (!logRows.lineCount) continue;
    linesRead[stem] = logRows.lineCount;
    for (const row of logRows) rows.push({ ...row, _stem: stem });
  }
  return { rows, linesRead };
}

// A row is new: on a first run, always; with --since, by its time; else, when the `Lines read:` line exists, when it lies past the
// line count recorded for its book (a book with no entry is all new); with no such line, by its time against `Last run:`.
// The time test uses `>=` (a row stamped in the same second as `Last run:` is not lost); the count-once rule stops a double count.
function newnessTest({ isFirst, since, last, recorded }) {
  if (isFirst) return () => true;
  if (!since && recorded) return (row) => !Object.hasOwn(recorded, row._stem) || row._line > recorded[row._stem];
  return (row) => rowTime(row) >= last.time;
}

function warnShrunk(recorded, linesRead, warn) {
  for (const [stem, count] of Object.entries(recorded ?? {})) {
    if ((linesRead[stem] ?? 0) < count) warn(`'Lines read:' says ${stem}=${count} but the log has ${linesRead[stem] ?? 0} complete lines; new lines may be missed`);
  }
}

export function collect({ root = DEFAULT_ROOT, lessons, since, firstRun = false, warn = () => {} } = {}) {
  const lessonsFile = lessons ?? path.join(root, LESSONS_REL);
  const lessonsText = fs.existsSync(lessonsFile) ? fs.readFileSync(lessonsFile, 'utf8') : '';
  const last = since ? { text: since, time: Date.parse(since) } : parseLastRun(lessonsText);
  if (since && Number.isNaN(last.time)) throw new Error(`bad --since '${since}'`);
  if (!since && !last && /^Last run:[ \t]*\S/m.test(lessonsText)) warn("the 'Last run:' line cannot be read as a time");
  const recorded = parseLinesRead(lessonsText);
  const isFirst = firstRun || (!last && !recorded);
  const { rows, linesRead } = readAllLogs(root, warn);
  warnShrunk(isFirst ? null : recorded, linesRead, warn);
  const isNew = newnessTest({ isFirst, since, last, recorded });
  for (const row of rows) row._new = isNew(row);
  const timeless = rows.filter((r) => !isFirst && (since || !recorded) && !rowTime(r)).length;
  if (timeless) warn(`${timeless} log row(s) have no readable time and are never new by time`);
  const result = { sinceUsed: isFirst || !last ? null : last.text, firstRun: isFirst, ...summarise(rows), linesRead };
  result.noNewTries = result.tries.length === 0 && result.ownerRows.length === 0 && !isFirst;
  if (isFirst) result.artNotes = readArtNotes(root);
  return result;
}

export function parseArgs(argv) {
  const options = {};
  for (let i = 0; i < argv.length; i += 1) {
    const flag = argv[i];
    if (flag === '--first-run') options.firstRun = true;
    else if (['--root', '--lessons', '--since'].includes(flag) && argv[i + 1] !== undefined) options[flag.slice(2)] = argv[++i];
    else throw new Error(`unknown or incomplete argument '${flag}'`);
  }
  return options;
}

function main() {
  try {
    const result = collect({ ...parseArgs(process.argv.slice(2)), warn: (m) => process.stderr.write(`picture-lessons: ${m}\n`) });
    process.stdout.write(`${JSON.stringify(result, null, 2)}\n`);
  } catch (error) {
    process.stderr.write(`picture-lessons: ${error.message}\n`);
    process.exit(1);
  }
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main();
