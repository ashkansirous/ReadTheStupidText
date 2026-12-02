// Slice 496: the live preview page builder. Run: node --test "tools/dino/book-preview/*.test.mjs"
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { farsiFor, parseLog, splitStoryPages, buildPages, currentTry, groupTries } from './model.mjs';
import { buildPreview, markPublished } from './build-preview.mjs';

const SCRIPT = path.join(path.dirname(fileURLToPath(import.meta.url)), 'build-preview.mjs');
const logLine = (page, tryNo, event, extra = {}) => JSON.stringify({ time: '2026-12-02T10:00:00Z', stem: 'demo', page, try: tryNo, event, file: '', reason: '', ...extra });

function makeBook() {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'book-preview-'));
  const book = path.join(root, 'content', 'dino', 'demo');
  fs.mkdirSync(path.join(book, 'pictures'), { recursive: true });
  fs.mkdirSync(path.join(book, 'translations'));
  fs.writeFileSync(path.join(book, 'story.md'), 'A cat sat.\n---\nThe cat sang:\n"La la!"\n');
  fs.writeFileSync(path.join(book, 'translations', 'fa.json'), JSON.stringify({ 'A cat sat.': 'یه گربه بود.', 'The cat sang:': 'خوند:', 'La la!': 'لا لا!' }));
  fs.writeFileSync(path.join(book, 'cover.jpg'), 'cover-bytes');
  fs.writeFileSync(path.join(book, 'pictures', '1.jpg'), 'page1-bytes');
  const work = path.join(root, 'work');
  fs.mkdirSync(path.join(work, 'r1'), { recursive: true });
  return { root, book, work, log: path.join(root, 'picture-log.jsonl'), out: path.join(root, 'out') };
}

test('story pages split on --- and Farsi swaps known lines, dropping quotes', () => {
  const pages = splitStoryPages('One.\r\n---\r\nTwo:\r\n"Hey!"\r\n');
  assert.deepEqual(pages, ['One.', 'Two:\n"Hey!"']);
  assert.equal(farsiFor('Two:\n"Hey!"', { 'Two:': 'دو:', 'Hey!': 'هی!' }), 'دو: هی!');
  assert.equal(farsiFor('Nothing known.', { 'Other.': 'x' }), '');
});

test('an unreadable log line is skipped', () => {
  assert.equal(parseLog('garbage\n{"page":1}\n\n').length, 1);
});

test('the owner-accepted old try is the page picture, else the newest try', () => {
  const rows = [logLine(11, 1, 'saved'), logLine(11, 1, 'check-fail'), logLine(11, 2, 'saved'), logLine(11, 1, 'owner-accept', { by: 'owner' })].map(l => JSON.parse(l));
  assert.equal(currentTry(groupTries(rows, '11')).try, 1);
  assert.equal(currentTry(groupTries(rows.slice(0, 3), '11')).try, 2);
});

test('statuses come from the last event of the current try; no log means "In the book"', () => {
  const rows = [logLine(1, 1, 'saved'), logLine(1, 1, 'check-pass'), logLine('cover', 1, 'review-fail', { reason: 'shoes' })].map(l => JSON.parse(l));
  const pages = buildPages({ storyText: 'A.\n---\nB.', translations: {}, logRows: rows, pictureFor: (id) => (id === '2' ? { name: 'x' } : null) });
  const byId = Object.fromEntries(pages.map(p => [p.id, p]));
  assert.equal(byId['1'].status, 'check-pass');
  assert.equal(byId.cover.status, 'review-fail');
  assert.equal(byId.cover.note, 'shoes');
  assert.equal(byId['2'].status, 'installed');
  assert.equal(byId['back-cover'].status, 'undrawn');
});

test('build: pictures copied once under a hash name, only new ones listed, data.json polled copy matches the page', () => {
  const b = makeBook();
  fs.writeFileSync(path.join(b.work, 'r1', 'cand-1.small.jpg'), 'cand-small');
  fs.writeFileSync(path.join(b.work, 'r1', 'cand-1.jpg'), 'cand-full');
  fs.writeFileSync(b.log, [
    logLine(1, 1, 'saved', { file: path.join(b.work, 'r1', 'cand-1.jpg') }), logLine(1, 1, 'check-fail', { reason: 'six shoes' }),
    logLine(1, 2, 'saved'), logLine(1, 2, 'check-pass', { reason: 'ok' }),
  ].join('\n') + '\n');
  const args = { stem: 'demo', bookDir: b.book, workDir: b.work, logFile: b.log, outDir: b.out, title: 'Demo <Book>' };
  const first = buildPreview(args);
  const data = JSON.parse(fs.readFileSync(path.join(b.out, 'data.json'), 'utf8'));
  const page1 = data.pages.find(p => p.id === '1');
  assert.equal(page1.currentTry, 2);
  assert.equal(page1.tries.length, 2);
  assert.equal(page1.tries[0].reason, 'six shoes');
  assert.match(page1.tries[0].picture.source, /^[0-9a-f]{12}\.jpg$/);
  assert.equal(page1.fa, 'یه گربه بود.');
  assert.equal(first.changedPictures.length >= 2, true);
  const html = fs.readFileSync(path.join(b.out, 'index.html'), 'utf8');
  assert.match(html, /Demo &lt;Book&gt; preview/);
  assert.equal(html.includes('/*INITIAL_DATA*/'), false);
  assert.equal(html.includes(data.version), true);
  const second = buildPreview(args);
  assert.deepEqual(second.changedPictures, first.changedPictures);   // nothing was reported published yet
  assert.equal(second.version, first.version);
  markPublished(b.out, first.changedPictures);
  assert.deepEqual(buildPreview(args).changedPictures, []);
  fs.writeFileSync(path.join(b.work, 'r1', 'cand-1.small.jpg'), 'newer');
  assert.equal(buildPreview(args).changedPictures.length, 1);
});

test('Slice 496 #6: a failed publish (no mark) lists the pictures again; only a reported publish clears them', () => {
  const b = makeBook();
  const args = { stem: 'demo', bookDir: b.book, workDir: '', logFile: b.log, outDir: b.out };
  const first = buildPreview(args);
  assert.equal(first.changedPictures.length >= 2, true);
  assert.deepEqual(buildPreview(args).changedPictures, first.changedPictures);
  markPublished(b.out, first.changedPictures);
  assert.deepEqual(buildPreview(args).changedPictures, []);
  fs.writeFileSync(path.join(b.book, 'cover.jpg'), 'new-cover');
  const second = buildPreview(args);
  assert.equal(second.changedPictures.length, 1);
  const cli = spawnSync('node', [SCRIPT, '--mark-published', b.out, '--pictures', second.changedPictures.join(',')], { encoding: 'utf8' });
  assert.equal(cli.status, 0, cli.stderr);
  assert.deepEqual(buildPreview(args).changedPictures, []);
});

test('Slice 496 review #6: --mark-published marks only the pictures the publish sent; a build in between stays unpublished', () => {
  const b = makeBook();
  const args = { stem: 'demo', bookDir: b.book, workDir: '', logFile: b.log, outDir: b.out };
  const sent = buildPreview(args).changedPictures;
  fs.writeFileSync(path.join(b.book, 'cover.jpg'), 'cover-built-after-the-publish');
  const later = buildPreview(args).changedPictures.filter(name => !sent.includes(name));
  assert.equal(later.length, 1);
  markPublished(b.out, sent);
  assert.deepEqual(buildPreview(args).changedPictures, later);
  assert.throws(() => markPublished(b.out), /--pictures/);
  assert.throws(() => markPublished(b.out, ['pics/nope.jpg']), /not a picture/);
  assert.throws(() => markPublished(b.out, ['data.json']), /not a picture/);
  const bare = spawnSync('node', [SCRIPT, '--mark-published', b.out], { encoding: 'utf8' });
  assert.equal(bare.status, 1);
});

test('Slice 496 #3: $-patterns in the story, a reason or the title stay literal; every title marker is filled', () => {
  const b = makeBook();
  fs.writeFileSync(path.join(b.book, 'story.md'), "Cost $& and $' and $` and $$ done.\n");
  fs.writeFileSync(b.log, logLine(1, 1, 'check-fail', { reason: "cost $& x $'" }) + '\n');
  buildPreview({ stem: 'demo', bookDir: b.book, workDir: '', logFile: b.log, outDir: b.out, title: "Tom & $' Jerry" });
  const html = fs.readFileSync(path.join(b.out, 'index.html'), 'utf8');
  const inline = JSON.parse(/var INITIAL = (.*);\n/.exec(html)[1]);
  assert.equal(inline.pages.find(p => p.id === '1').en, "Cost $& and $' and $` and $$ done.");
  assert.equal(inline.pages.find(p => p.id === '1').note, "cost $& x $'");
  assert.match(html, /<title>Tom &amp; \$&#39; Jerry preview<\/title>/);
  assert.match(html, /<h1 id="title">Tom &amp; \$&#39; Jerry<\/h1>/);
  assert.equal(html.includes('<!--TITLE-->'), false);
});

test('Slice 496 #4: a reject of the accepted try makes the redraw current; an accept after a redraw wins; a redraw after an accept wins', () => {
  const rows = items => items.map(([t, e]) => JSON.parse(logLine(11, t, e)));
  const current = items => currentTry(groupTries(rows(items), '11')).try;
  assert.equal(current([[1, 'saved'], [1, 'owner-accept'], [1, 'owner-reject'], [2, 'saved'], [2, 'check-pass']]), 2);
  assert.equal(current([[1, 'saved'], [1, 'owner-accept'], [1, 'owner-reject']]), 1);
  assert.equal(current([[1, 'saved'], [1, 'owner-accept'], [1, 'owner-reject'], [2, 'saved'], [1, 'owner-accept']]), 1);
  assert.equal(current([[1, 'saved'], [1, 'owner-accept'], [2, 'saved']]), 2);
});

test('Slice 496 #7: two tries at one saved path each show their own picture; an old try with no copy shows none', () => {
  const b = makeBook();
  const shared = path.join(b.work, 'r1', 'cand-1.jpg');
  const copyOf = (name, text) => { const file = path.join(b.work, 'r1', 'tries', name); fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file.replace('.jpg', '.small.jpg'), text); fs.writeFileSync(file, text); return file; };
  fs.writeFileSync(shared.replace('.jpg', '.small.jpg'), 'newest-picture');
  fs.writeFileSync(b.log, [
    logLine(1, 1, 'saved', { file: shared, kept: copyOf('1-try1.jpg', 'first-picture') }), logLine(1, 1, 'check-fail', { reason: 'six shoes' }),
    logLine(1, 2, 'saved', { file: shared, kept: copyOf('1-try2.jpg', 'second-picture') }),
    logLine(1, 3, 'saved', { file: shared }),
  ].join('\n') + '\n');
  const args = { stem: 'demo', bookDir: b.book, workDir: b.work, logFile: b.log, outDir: b.out };
  buildPreview(args);
  const page = JSON.parse(fs.readFileSync(path.join(b.out, 'data.json'), 'utf8')).pages.find(p => p.id === '1');
  const bytesOf = picture => fs.readFileSync(path.join(b.out, picture.name), 'utf8');
  assert.equal(bytesOf(page.tries[0].picture), 'first-picture');
  assert.equal(bytesOf(page.tries[1].picture), 'second-picture');
  assert.equal(bytesOf(page.tries[2].picture), 'newest-picture');
  assert.equal(bytesOf(page.picture), 'newest-picture');
  // Without per-try copies, the older tries must not borrow the newest picture.
  fs.writeFileSync(b.log, [logLine(1, 1, 'saved', { file: shared }), logLine(1, 2, 'saved', { file: shared })].join('\n') + '\n');
  buildPreview(args);
  const bare = JSON.parse(fs.readFileSync(path.join(b.out, 'data.json'), 'utf8')).pages.find(p => p.id === '1');
  assert.equal(bare.tries[0].picture, null);
  assert.equal(bytesOf(bare.tries[1].picture), 'newest-picture');
});

test('Slice 496 review #2: a .png high-res try shows its .small.jpg, never the full-size original', () => {
  const b = makeBook();
  const kept = path.join(b.work, 'r1', 'tries', '1-try1.png');
  fs.mkdirSync(path.dirname(kept), { recursive: true });
  fs.writeFileSync(kept, 'FULL-SIZE-PNG-BYTES');
  fs.writeFileSync(path.join(path.dirname(kept), '1-try1.small.jpg'), 'small-copy');
  fs.writeFileSync(b.log, logLine(1, 1, 'saved', { kept }) + '\n');
  buildPreview({ stem: 'demo', bookDir: b.book, workDir: b.work, logFile: b.log, outDir: b.out });
  const page = JSON.parse(fs.readFileSync(path.join(b.out, 'data.json'), 'utf8')).pages.find(p => p.id === '1');
  assert.equal(fs.readFileSync(path.join(b.out, page.picture.name), 'utf8'), 'small-copy');
});

test('Slice 496 review #4: accept 2 then a stale reject of try 1 keeps try 2; accept then redraw moves on; rows with no try fold into try 1', () => {
  const rows = items => items.map(([t, e]) => JSON.parse(logLine(11, t, e)));
  const current = items => currentTry(groupTries(rows(items), '11')).try;
  const base = [[1, 'saved'], [2, 'saved'], [3, 'saved']];
  assert.equal(current([...base, [2, 'owner-accept'], [1, 'owner-reject']]), 2);
  assert.equal(current([...base, [2, 'owner-accept'], [2, 'owner-reject']]), 3);
  assert.equal(current([...base, [2, 'owner-accept'], [4, 'saved']]), 4);
  assert.equal(current([...base, [1, 'owner-accept'], [2, 'owner-accept'], [1, 'owner-reject']]), 2);
  const noTry = [JSON.parse(logLine(11, 0, 'saved')), JSON.parse(logLine(11, '', 'owner-accept'))];
  assert.equal(groupTries(noTry, '11').length, 1);
});

test('Slice 496 review #6: an earlier try whose recorded copy is gone shows no picture, not the working folder\'s newest', () => {
  const b = makeBook();
  fs.writeFileSync(path.join(b.work, 'r1', 'cand-1.small.jpg'), 'other-try-picture');
  const gone = path.join(b.work, 'r1', 'tries', '1-try1.jpg');
  fs.writeFileSync(b.log, [logLine(1, 1, 'saved', { kept: gone }), logLine(1, 2, 'saved')].join('\n') + '\n');
  buildPreview({ stem: 'demo', bookDir: b.book, workDir: b.work, logFile: b.log, outDir: b.out });
  const page = JSON.parse(fs.readFileSync(path.join(b.out, 'data.json'), 'utf8')).pages.find(p => p.id === '1');
  assert.equal(page.tries[0].picture, null);
});

test('Slice 496 check #1: the current picture whose own file is gone falls back to the working folder, then the installed picture', () => {
  const b = makeBook();
  const gone = path.join(b.work, 'r1', 'tries', '1-try1.jpg');
  fs.writeFileSync(b.log, logLine(1, 1, 'saved', { kept: gone, file: path.join(b.work, 'r1', 'cand-1.jpg') }) + '\n');
  const args = { stem: 'demo', bookDir: b.book, workDir: b.work, logFile: b.log, outDir: b.out };
  const shown = () => {
    buildPreview(args);
    const page = JSON.parse(fs.readFileSync(path.join(b.out, 'data.json'), 'utf8')).pages.find(p => p.id === '1');
    return page.picture ? fs.readFileSync(path.join(b.out, page.picture.name), 'utf8') : null;
  };
  assert.equal(shown(), 'page1-bytes');
  fs.writeFileSync(path.join(b.work, 'r1', 'cand-1.small.jpg'), 'working-copy');
  assert.equal(shown(), 'working-copy');
});

test('Slice 496 check #3: a relative `kept` (tries/<name>) is found beside the saved file, and in the working folder after a move', () => {
  const b = makeBook();
  const tries = path.join(b.work, 'r1', 'tries');
  fs.mkdirSync(tries, { recursive: true });
  fs.writeFileSync(path.join(tries, '1-try1.small.jpg'), 'relative-copy');
  const args = { stem: 'demo', bookDir: b.book, workDir: b.work, logFile: b.log, outDir: b.out };
  const shown = () => {
    buildPreview(args);
    const page = JSON.parse(fs.readFileSync(path.join(b.out, 'data.json'), 'utf8')).pages.find(p => p.id === '1');
    return fs.readFileSync(path.join(b.out, page.tries[0].picture.name), 'utf8');
  };
  fs.writeFileSync(b.log, logLine(1, 1, 'saved', { kept: 'tries/1-try1.jpg', file: path.join(b.work, 'r1', 'cand-1.jpg') }) + '\n');
  assert.equal(shown(), 'relative-copy');
  fs.writeFileSync(b.log, logLine(1, 1, 'saved', { kept: 'tries/1-try1.jpg', file: 'C:/old-machine/work/r1/cand-1.jpg' }) + '\n');
  assert.equal(shown(), 'relative-copy');
});

test('a script tag in the story text cannot close the inline data', () => {
  const b = makeBook();
  fs.writeFileSync(path.join(b.book, 'story.md'), 'Hi </script><b>x</b>.\n');
  buildPreview({ stem: 'demo', bookDir: b.book, workDir: '', logFile: b.log, outDir: b.out });
  const html = fs.readFileSync(path.join(b.out, 'index.html'), 'utf8');
  assert.equal(html.includes('</script><b>'), false);
});

test('CLI: prints one JSON line; a book with no story exits 1', () => {
  const b = makeBook();
  const ok = spawnSync('node', [SCRIPT, '--stem', 'demo', '--book', b.book, '--log', b.log, '--out', b.out], { encoding: 'utf8' });
  assert.equal(ok.status, 0, ok.stderr);
  assert.equal(JSON.parse(ok.stdout).summary.total, 4);
  const bad = spawnSync('node', [SCRIPT, '--stem', 'demo', '--book', path.join(b.root, 'nope'), '--out', b.out], { encoding: 'utf8' });
  assert.equal(bad.status, 1);
});
