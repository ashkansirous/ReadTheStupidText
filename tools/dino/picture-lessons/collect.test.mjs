// Run: node --test "tools/dino/picture-lessons/*.test.mjs"
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { parseLastRun, parseLinesRead, sectionLines, collect, parseArgs } from './collect.mjs';

const SCRIPT = path.join(path.dirname(fileURLToPath(import.meta.url)), 'collect.mjs');
const LESSONS_FILE = '.claude/skills/create-dino-story/gemini-lessons.md';

const row = (over) => ({ time: '2026-12-10T10:00:00Z', stem: 'book-a', page: 1, try: 1, group: 'g1', account: 'a@x', model: 'Hydrogen', chat: 'new', attachments: [], prompt: '', event: 'saved', file: '', reason: '', by: 'illustrator', ...over });

function makeRepo(lines, lessons, art, finalNewline = true) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'lessons-'));
  fs.mkdirSync(path.join(root, 'docs/books/book-a'), { recursive: true });
  fs.writeFileSync(path.join(root, 'docs/books/book-a/picture-log.jsonl'), lines.map((l) => (typeof l === 'string' ? l : JSON.stringify(l))).join('\n') + (finalNewline ? '\n' : ''));
  fs.mkdirSync(path.join(root, '.claude/skills/create-dino-story'), { recursive: true });
  if (lessons !== undefined) fs.writeFileSync(path.join(root, LESSONS_FILE), lessons);
  if (art) {
    fs.mkdirSync(path.join(root, 'content/dino/book-a'), { recursive: true });
    fs.writeFileSync(path.join(root, 'content/dino/book-a/art.md'), art);
  }
  return root;
}

test('a try logged before the last run but merged after it is still collected, once', () => {
  const root = makeRepo([
    row({ time: '2026-11-01T00:00:00Z', try: 1 }),
    row({ time: '2026-11-01T00:01:00Z', try: 1, event: 'check-fail', reason: 'cat too big' }),
  ], 'Last run: 2026-12-01T00:00:00Z\n');
  // no Lines read line: the time rule says nothing is new
  assert.equal(collect({ root }).counts.tries, 0);
  // book-a was not read at the last run (another book was): all of it is new
  const lessons = path.join(root, LESSONS_FILE);
  fs.writeFileSync(lessons, 'Last run: 2026-12-01T00:00:00Z\nLines read: book-z=5\n');
  const first = collect({ root });
  assert.equal(first.counts.tries, 1);
  assert.deepEqual(first.linesRead, { 'book-a': 2 });
  // after writing the count back, the same lines are not read again; a line appended later is
  fs.writeFileSync(lessons, 'Last run: 2026-12-01T00:00:00Z\nLines read: book-a=2\n');
  assert.equal(collect({ root }).counts.tries, 0);
  fs.appendFileSync(path.join(root, 'docs/books/book-a/picture-log.jsonl'), JSON.stringify(row({ time: '2026-11-02T00:00:00Z', try: 2, event: 'check-pass' })) + '\n');
  assert.equal(collect({ root }).counts.tries, 1);
  assert.equal(collect({ root, since: '2026-12-05' }).counts.tries, 0);
});

test('Last run with a time that has spaces is read; one that cannot be read warns', () => {
  assert.equal(parseLastRun('Last run: 2026-12-02 13:50 UTC\n').time, Date.parse('2026-12-02 13:50 UTC'));
  const root = makeRepo([row()], 'Last run: next tuesday maybe\n');
  const warnings = [];
  const result = collect({ root, warn: (m) => warnings.push(m) });
  assert.equal(result.firstRun, true);
  assert.equal(warnings.length, 1);
  assert.match(warnings[0], /Last run/);
});

test('Last run line never reads the next line, empty means none', () => {
  assert.equal(parseLastRun('Last run:\n2026-12-01\n'), null);
  assert.equal(parseLastRun('Last run: \nword\n'), null);
  assert.equal(parseLastRun('Last run: nonsense\n'), null);
  assert.equal(parseLastRun('x\nLast run: 2026-12-01\n').time, Date.parse('2026-12-01'));
});

test('Lines read parses stem=count pairs, null when empty or missing', () => {
  assert.deepEqual(parseLinesRead('Lines read: a=1, b-c=20\n'), { a: 1, 'b-c': 20 });
  assert.equal(parseLinesRead('Lines read:\n'), null);
  assert.equal(parseLinesRead('nothing'), null);
});

test('Lines read works without a Last run line, and a count above the log warns (finding 7)', () => {
  const root = makeRepo([row(), row({ event: 'check-pass' })], 'Last run:\nLines read: book-a=1\n');
  const warnings = [];
  const result = collect({ root, warn: (m) => warnings.push(m) });
  assert.equal(result.firstRun, false);
  assert.equal(result.sinceUsed, null);
  assert.equal(result.counts.tries, 1); // only line 2 is new
  assert.equal(result.counts.passed, 1);
  assert.equal(result.artNotes, undefined);
  assert.equal(warnings.length, 0);
  fs.writeFileSync(path.join(root, LESSONS_FILE), 'Lines read: book-a=9\n');
  const shrunk = [];
  collect({ root, warn: (m) => shrunk.push(m) });
  assert.equal(shrunk.length, 1);
  assert.match(shrunk[0], /book-a=9/);
});

test('an unterminated last log line is not counted as read until it is complete (finding 5)', () => {
  const half = JSON.stringify(row({ try: 2, event: 'check-pass' })).slice(0, 30);
  const root = makeRepo([row(), JSON.stringify(row({ event: 'check-fail', reason: 'x' })), half], 'Last run: 2026-12-01\n', undefined, false);
  const result = collect({ root });
  assert.deepEqual(result.linesRead, { 'book-a': 2 });
  assert.equal(result.counts.tries, 1);
});

test('the collector counts verdicts from the event, never from the words of a note', () => {
  const root = makeRepo([
    row({ try: 1, model: 'Hydrogen', account: 'a@x' }),
    row({ try: 1, event: 'check-fail', reason: 'no scarf, but an extra tail and a huge cat' }),
    row({ try: 2, model: 'Neon', account: 'b@x' }),
    row({ try: 2, event: 'check-pass', reason: 'ok' }),
    row({ try: 3, event: 'refused', model: 'Hydrogen', account: 'a@x', reason: "can't edit images" }),
    row({ try: 4, model: 'Neon', account: 'b@x' }),
  ], 'Last run: 2026-12-01\n');
  const result = collect({ root });
  assert.deepEqual(result.counts, { tries: 3, passed: 1, failed: 1, refused: 1 });
  assert.equal(result.kinds, undefined);
  assert.deepEqual(result.byModel.Hydrogen, { tries: 2, passed: 0, failed: 1, refused: 1 });
  assert.deepEqual(result.byModel.Neon, { tries: 1, passed: 1, failed: 0, refused: 0 });
  assert.deepEqual(result.byAccount['a@x'], { tries: 2, passed: 0, failed: 1, refused: 1 });
  const failed = result.tries.find((t) => t.try === 1);
  assert.equal(failed.status, 'failed');
  assert.deepEqual(failed.notes.map((n) => n.note), ['no scarf, but an extra tail and a huge cat']);
  assert.equal(result.tries.find((t) => t.try === 4).status, 'unchecked'); // listed, not counted yet
});

test('a try saved in one run and checked in the next is counted once (finding 8)', () => {
  const root = makeRepo([row({ try: 1 })], 'Last run: 2026-12-01\n');
  const lessons = path.join(root, LESSONS_FILE);
  const first = collect({ root });
  assert.equal(first.counts.tries, 0);
  assert.equal(first.tries.length, 1);
  assert.equal(first.tries[0].status, 'unchecked');
  fs.writeFileSync(lessons, `Last run: 2026-12-11\nLines read: book-a=${first.linesRead['book-a']}\n`);
  fs.appendFileSync(path.join(root, 'docs/books/book-a/picture-log.jsonl'), JSON.stringify(row({ time: '2026-12-12T00:00:00Z', event: 'check-fail', reason: 'x' })) + '\n');
  const second = collect({ root });
  assert.equal(second.counts.tries, 1);
  assert.equal(second.byModel.Hydrogen.tries, 1);
  assert.equal(second.tries[0].model, 'Hydrogen'); // model comes from the old `saved` row
  fs.writeFileSync(lessons, `Last run: 2026-12-13\nLines read: book-a=2\n`);
  fs.appendFileSync(path.join(root, 'docs/books/book-a/picture-log.jsonl'), JSON.stringify(row({ time: '2026-12-14T00:00:00Z', event: 'review-fail', by: 'reviewer', reason: 'y' })) + '\n');
  assert.equal(collect({ root }).counts.tries, 0); // a later verdict row of a counted try is listed, not counted again
});

test('an owner row logged after the last run does not make an old try new; it is reported and is not "no new tries" (finding 3)', () => {
  const root = makeRepo([
    row({ time: '2026-11-01T00:00:00Z' }),
    row({ time: '2026-11-01T00:01:00Z', event: 'check-fail', reason: 'cat too big' }),
    row({ time: '2026-12-05T00:00:00Z', event: 'owner-accept', by: 'owner', reason: 'fine' }),
  ], 'Last run: 2026-12-01\n');
  const result = collect({ root });
  assert.equal(result.counts.tries, 0);
  assert.equal(result.tries.length, 0);
  assert.deepEqual(result.byModel, {});
  assert.equal(result.ownerRows.length, 1);
  assert.equal(result.overrules.length, 1);
  assert.equal(result.noNewTries, false);
  assert.equal(collect({ root, since: '2026-12-06' }).overrules.length, 0);
  assert.equal(collect({ root, since: '2026-12-06' }).noNewTries, true);
});

test('only an owner accept of a passed try is still a new owner row, not "no new tries"', () => {
  const root = makeRepo([
    row({ time: '2026-11-01T00:00:00Z' }), row({ time: '2026-11-01T00:01:00Z', event: 'check-pass' }),
    row({ time: '2026-12-05T00:00:00Z', event: 'owner-accept', by: 'owner' }),
  ], 'Last run: 2026-12-01\n');
  const result = collect({ root });
  assert.equal(result.overrules.length, 0);
  assert.equal(result.noNewTries, false);
});

test('sectionLines reads table rows and bullets, not the header or rule', () => {
  const md = '# T\n## Check results\n\n| Page | Attempts |\n| --- | --- |\n| 1 | 2 failed |\n- bullet\n## Next\n| 9 | no |\n';
  assert.deepEqual(sectionLines(md, 'Check results'), ['| 1 | 2 failed |', '- bullet']);
  assert.deepEqual(sectionLines(md, 'Accepted by the user'), []);
});

test('only tries newer than the last run count; no new tries is flagged', () => {
  const root = makeRepo([row({ time: '2026-11-01T00:00:00Z' }), row({ time: '2026-11-01T00:00:01Z', event: 'check-fail', reason: 'scarf' })], 'Last run: 2026-12-01\n');
  const result = collect({ root });
  assert.equal(result.firstRun, false);
  assert.equal(result.counts.tries, 0);
  assert.equal(result.noNewTries, true);
});

test('a failed try carries the prompt of the next passing try of the same page', () => {
  const root = makeRepo([
    row({ try: 1, prompt: 'old wording', time: '2026-12-10T10:00:00Z' }),
    row({ try: 1, event: 'check-fail', reason: 'paw crosses the line70', time: '2026-12-10T10:01:00Z' }),
    row({ try: 2, prompt: 'every paw ends above the 68% line', time: '2026-12-10T10:05:00Z' }),
    row({ try: 2, event: 'check-pass', time: '2026-12-10T10:06:00Z' }),
  ], 'Last run: 2026-12-01\n');
  const [failed, passed] = collect({ root }).tries;
  assert.equal(failed.prompt, 'old wording');
  assert.equal(failed.nextPass.prompt, 'every paw ends above the 68% line');
  assert.equal(failed.nextPass.try, 2);
  assert.equal(passed.nextPass, undefined);
});

test('owner overrules: accept of a failed try and reject of a passed try', () => {
  const root = makeRepo([
    row({ page: 1, try: 1 }), row({ page: 1, try: 1, event: 'check-fail', reason: 'cat too big' }),
    row({ page: 1, try: 1, event: 'owner-accept', by: 'owner', reason: 'fine by me' }),
    row({ page: 2, try: 1 }), row({ page: 2, try: 1, event: 'review-pass', by: 'reviewer' }),
    row({ page: 2, try: 1, event: 'owner-reject', by: 'owner', reason: 'cat is wrong' }),
    row({ page: 3, try: 1 }), row({ page: 3, try: 1, event: 'check-pass' }), row({ page: 3, try: 1, event: 'owner-accept', by: 'owner' }),
  ], 'Last run: 2026-12-01\n');
  const overrules = collect({ root }).overrules;
  assert.deepEqual(overrules.map((o) => `${o.page}:${o.ownerEvent}`), ['1:owner-accept', '2:owner-reject']);
});

test('first run (no date) also returns the art.md notes; later runs do not', () => {
  const art = '# Art\n## Check results\n| Page | Attempts |\n| --- | --- |\n| 1 | 2 failed, scarf |\n## Accepted by the user\n| 1 | high-res/1.jpg |\n';
  const root = makeRepo([row()], '# Lessons\n\nLast run:\n', art);
  const first = collect({ root });
  assert.equal(first.firstRun, true);
  assert.equal(first.sinceUsed, null);
  assert.deepEqual(first.artNotes, [{ stem: 'book-a', checkResults: ['| 1 | 2 failed, scarf |'], accepted: ['| 1 | high-res/1.jpg |'] }]);
  fs.writeFileSync(path.join(root, LESSONS_FILE), 'Last run: 2026-12-01\n');
  assert.equal(collect({ root }).artNotes, undefined);
});

test('a line that is not JSON is skipped with a warning, the rest is read', () => {
  const root = makeRepo(['{broken', row({ event: 'check-pass' })], 'Last run: 2026-12-01\n');
  const warnings = [];
  const result = collect({ root, warn: (m) => warnings.push(m) });
  assert.equal(result.counts.tries, 1);
  assert.equal(warnings.length, 1);
});

test('arguments: unknown flag throws, the script prints JSON and exits 0', () => {
  assert.throws(() => parseArgs(['--nope']));
  assert.deepEqual(parseArgs(['--since', '2026-12-01', '--first-run']), { since: '2026-12-01', firstRun: true });
  const root = makeRepo([row({ event: 'check-pass' })], 'Last run:\n');
  const out = execFileSync(process.execPath, [SCRIPT, '--root', root], { encoding: 'utf8' });
  assert.equal(JSON.parse(out).counts.tries, 1);
});

test('a try whose verdict changes in a later run is counted again with its latest status and listed under changed (check2 #1)', () => {
  const log = path.join('docs/books/book-a/picture-log.jsonl');
  const root = makeRepo([row(), row({ time: '2026-12-10T11:00:00Z', event: 'check-pass' })], 'Last run: 2026-12-01\n');
  const first = collect({ root });
  assert.deepEqual(first.counts, { tries: 1, passed: 1, failed: 0, refused: 0 });
  assert.deepEqual(first.changed, []);
  fs.writeFileSync(path.join(root, LESSONS_FILE), `Last run: 2026-12-11\nLines read: book-a=${first.linesRead['book-a']}\n`);
  fs.appendFileSync(path.join(root, log), JSON.stringify(row({ time: '2026-12-12T00:00:00Z', event: 'review-fail', by: 'reviewer', reason: 'y' })) + '\n');
  const second = collect({ root });
  assert.deepEqual(second.counts, { tries: 1, passed: 0, failed: 1, refused: 0 });
  assert.deepEqual(second.changed, [{ stem: 'book-a', page: 1, try: 1, from: 'passed', to: 'failed' }]);
  assert.equal(second.tries[0].changedFrom, 'passed');
});

test('a final complete JSON line with no newline is read; an unparsable one is left unread with a warning (check2 #4)', () => {
  const whole = collect({ root: makeRepo([row(), JSON.stringify(row({ event: 'check-fail', reason: 'x' }))], 'Last run: 2026-12-01\n', undefined, false) });
  assert.deepEqual(whole.linesRead, { 'book-a': 2 });
  assert.equal(whole.counts.failed, 1);
  const warnings = [];
  const half = collect({ root: makeRepo([row(), '{"time":"2026-12-10T1'], 'Last run: 2026-12-01\n', undefined, false), warn: (m) => warnings.push(m) });
  assert.deepEqual(half.linesRead, { 'book-a': 1 });
  assert.equal(warnings.length, 1);
});

test('a row stamped in the same second as Last run is new, and is not counted twice (check2 #6)', () => {
  const root = makeRepo([row({ time: '2026-12-01T00:00:00Z' }), row({ time: '2026-12-01T00:00:00Z', event: 'check-pass' })], 'Last run: 2026-12-01T00:00:00Z\n');
  assert.equal(collect({ root }).counts.tries, 1);
  const later = makeRepo([row({ time: '2026-11-30T00:00:00Z' }), row({ time: '2026-11-30T00:00:01Z', event: 'check-pass' }), row({ time: '2026-12-01T00:00:00Z', event: 'review-pass', by: 'reviewer' })], 'Last run: 2026-12-01T00:00:00Z\n');
  assert.equal(collect({ root: later }).counts.tries, 0); // the status did not change, so it is listed, not counted again
});

test('rows are keyed by the log folder, and names like constructor are not inherited as books (check2 #2, #3)', () => {
  const root = makeRepo([row({ stem: 'other-book', event: 'check-pass' })], 'Lines read: constructor=5, book-a=0\n');
  const result = collect({ root });
  assert.equal(result.tries[0].stem, 'book-a');
  assert.equal(result.counts.tries, 1);
  assert.equal(collect({ root: makeRepo([row({ event: 'check-pass' })], 'Lines read: toString=1\n') }).counts.tries, 1);
});
