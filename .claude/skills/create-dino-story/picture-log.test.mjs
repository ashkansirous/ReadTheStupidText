// Slice 495: tools/dino/picture-log.ps1 run for real (pwsh) against a temp book root.
// Run: node --test ".claude/skills/create-dino-story/*.test.mjs"
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawn, spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const SCRIPT = path.join(HERE, '..', '..', '..', 'tools', 'dino', 'picture-log.ps1');
const PWSH = spawnSync('pwsh', ['-NoProfile', '-Command', '$PSVersionTable.PSVersion.Major'], { encoding: 'utf8' }).status === 0;
const skip = !PWSH && 'pwsh not installed';

const newRoot = () => fs.mkdtempSync(path.join(os.tmpdir(), 'picture-log-'));
const logPath = root => path.join(root, 'docs', 'books', 'demo', 'picture-log.jsonl');
const argsFor = (root, verb, extra) => ['-NoProfile', '-File', SCRIPT, verb, '-Stem', 'demo', '-Root', root, ...extra];
const run = (root, verb, extra) => spawnSync('pwsh', argsFor(root, verb, extra), { encoding: 'utf8' });
const add = (root, page, event) => run(root, 'add', ['-Page', page, '-Event', event]);
const rows = root => fs.readFileSync(logPath(root), 'utf8').split('\n').filter(Boolean).map(line => JSON.parse(line));

test('append: a log with no final LF gets the next record on its own line', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(path.dirname(logPath(root)), { recursive: true });
  fs.writeFileSync(logPath(root), '{"page":9,"try":1}');
  assert.equal(add(root, '9', 'saved').status, 0);
  const text = fs.readFileSync(logPath(root), 'utf8');
  assert.match(text, /^\{"page":9,"try":1\}\n\{/);
  assert.equal(text.endsWith('\n'), true);
});

test('append: a log with a final LF is not given an extra blank line', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(path.dirname(logPath(root)), { recursive: true });
  fs.writeFileSync(logPath(root), '{"page":9,"try":1}\n');
  assert.equal(add(root, '9', 'saved').status, 0);
  assert.equal(fs.readFileSync(logPath(root), 'utf8').includes('\n\n'), false);
  assert.equal(rows(root).length, 2);
});

test('page "01" and "1" are one page, so try numbering continues', { skip }, () => {
  const root = newRoot();
  assert.equal(add(root, '01', 'saved').status, 0);
  assert.equal(add(root, '1', 'saved').status, 0);
  assert.equal(add(root, '01', 'check-pass').status, 0);
  assert.deepEqual(rows(root).map(row => [row.page, row.try]), [[1, 1], [1, 2], [1, 2]]);
});

test('a bad line is skipped with a warning and logging goes on', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(path.dirname(logPath(root)), { recursive: true });
  fs.writeFileSync(logPath(root), 'garbage\n{"page":2,"try":3}\n');
  const added = add(root, '2', 'saved');
  assert.equal(added.status, 0, added.stdout + added.stderr);
  assert.match(added.stdout, /skipped unreadable line 1/);
  assert.equal(JSON.parse(fs.readFileSync(logPath(root), 'utf8').split('\n')[2]).try, 4);
  const shown = run(root, 'show', ['-Page', '2']);
  assert.equal(shown.status, 0);
  assert.match(shown.stdout, /page 2 try 4/);
});

test('an unreadable -PromptFile still logs the line, with an empty prompt and a warning', { skip }, () => {
  const root = newRoot();
  const added = run(root, 'add', ['-Page', '3', '-Event', 'saved', '-Reason', 'r', '-PromptFile', path.join(root, 'missing.txt')]);
  assert.equal(added.status, 0, added.stdout + added.stderr);
  assert.match(added.stdout, /WARNING could not read -PromptFile/);
  const [row] = rows(root);
  assert.equal(row.prompt, '');
  assert.equal(row.event, 'saved');
  assert.equal(row.reason, 'r; prompt-unreadable');
});

test('an unreadable -PromptFile keeps the -Prompt that was given', { skip }, () => {
  const root = newRoot();
  const added = run(root, 'add', ['-Page', '3', '-Event', 'saved', '-Prompt', 'given text', '-PromptFile', path.join(root, 'missing.txt')]);
  assert.equal(added.status, 0, added.stdout + added.stderr);
  const [row] = rows(root);
  assert.equal(row.prompt, 'given text');
  assert.equal(row.reason, 'prompt-unreadable');
});

test('a relative -PromptFile is resolved against the PowerShell location after Set-Location', { skip }, () => {
  const root = newRoot();
  const folder = path.join(root, 'work');
  fs.mkdirSync(folder);
  fs.writeFileSync(path.join(folder, 'p.txt'), 'from the file');
  const command = `Set-Location -LiteralPath '${folder}'; & '${SCRIPT}' add -Stem demo -Root '${root}' -Page 3 -Event saved -PromptFile p.txt`;
  const added = spawnSync('pwsh', ['-NoProfile', '-Command', command], { encoding: 'utf8' });
  assert.equal(added.status, 0, added.stdout + added.stderr);
  const [row] = rows(root);
  assert.equal(row.prompt, 'from the file');
  assert.equal(row.reason, '');
});

test('a non-numeric or missing try on an old line is skipped for numbering with a warning', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(path.dirname(logPath(root)), { recursive: true });
  fs.writeFileSync(logPath(root), '{"page":4,"try":"x"}\n{"page":4,"try":null}\n{"page":4}\n{"page":4,"try":2}\n');
  const added = add(root, '4', 'saved');
  assert.equal(added.status, 0, added.stdout + added.stderr);
  assert.match(added.stdout, /ignored a non-numeric try/);
  assert.equal(rows(root).at(-1).try, 3);
});

test('concurrent adds give consecutive tries and whole lines', { skip }, async () => {
  const root = newRoot();
  const count = 6;
  const codes = await Promise.all(Array.from({ length: count }, () => new Promise(resolve => {
    const child = spawn('pwsh', argsFor(root, 'add', ['-Page', '5', '-Event', 'saved']), { stdio: 'ignore' });
    child.on('close', resolve);
  })));
  assert.deepEqual(codes, Array(count).fill(0));
  assert.deepEqual(rows(root).map(row => row.try).sort((a, b) => a - b), [1, 2, 3, 4, 5, 6]);
});

test('Slice 496: a saved line keeps this try\'s own copy (and small copy) as `kept`, so a later try at the same path cannot replace it', { skip }, () => {
  const root = newRoot();
  const work = fs.mkdtempSync(path.join(os.tmpdir(), 'picture-work-'));
  const file = path.join(work, 'cand-7.jpg');
  for (const [tryNo, text] of [[1, 'FIRST'], [2, 'SECOND']]) {
    fs.writeFileSync(file, text);
    fs.writeFileSync(path.join(work, 'cand-7.small.jpg'), `${text}-small`);
    const added = run(root, 'add', ['-Page', '7', '-Event', 'saved', '-File', file]);
    assert.equal(added.status, 0, added.stdout + added.stderr);
    assert.equal(rows(root).at(-1).try, tryNo);
  }
  const [one, two] = rows(root);
  // Check #3: `kept` is relative to the saved picture's folder, never a machine path.
  assert.equal(one.kept, 'tries/7-try1.jpg');
  assert.equal(two.kept, 'tries/7-try2.jpg');
  const at = row => path.join(work, row.kept);
  assert.equal(fs.readFileSync(at(one), 'utf8'), 'FIRST');
  assert.equal(fs.readFileSync(at(one).replace(/\.jpg$/, '.small.jpg'), 'utf8'), 'FIRST-small');
  assert.equal(fs.readFileSync(at(two), 'utf8'), 'SECOND');
  // Review #5: the copy is made before the log lock to a temp name and renamed inside it; no temp copy is left behind.
  assert.deepEqual(fs.readdirSync(path.dirname(at(one))).filter(name => name.includes('pending')), []);
});

test('Slice 496 check #2: when the log line cannot be written, the pending copy in tries/ is removed', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(logPath(root), { recursive: true });   // a folder where the log file should be: the write fails
  const work = fs.mkdtempSync(path.join(os.tmpdir(), 'picture-work-'));
  const file = path.join(work, 'cand-8.jpg');
  fs.writeFileSync(file, 'PICTURE');
  fs.writeFileSync(path.join(work, 'cand-8.small.jpg'), 'small');
  run(root, 'add', ['-Page', '8', '-Event', 'saved', '-File', file]);
  assert.deepEqual(fs.readdirSync(path.join(work, 'tries')), []);
});

test('Slice 496: a saved line for a file that is gone is still logged, without `kept`', { skip }, () => {
  const root = newRoot();
  const added = run(root, 'add', ['-Page', '7', '-Event', 'saved', '-File', path.join(os.tmpdir(), 'no-such-picture-496.jpg')]);
  assert.equal(added.status, 0, added.stdout + added.stderr);
  assert.equal('kept' in rows(root)[0], false);
});
