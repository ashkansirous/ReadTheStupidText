// Slice 496 review #1: `gemini-lock.ps1 ... -Lock <name>` is its own lock file, apart from the Chrome/clipboard/Downloads lock.
// Only the named lock is taken here, never the default one (an illustrator may hold it). Run: node --test ".claude/skills/create-dino-story/*.test.mjs"
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const SCRIPT = path.join(path.dirname(fileURLToPath(import.meta.url)), 'gemini-lock.ps1');
const skip = spawnSync('pwsh', ['-NoProfile', '-Command', '1']).status === 0 ? false : 'pwsh not available';
const run = (action, owner, lock) => spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, action, owner, '-Lock', lock], { encoding: 'utf8' });
const lockFile = lock => path.join(os.tmpdir(), `.dino-lock-${lock}.lock`);

test('a named lock lives in the temp folder, is exclusive per owner, and leaves the Downloads lock alone', { skip }, () => {
  const lock = `test-${process.pid}-preview`;
  const downloads = path.join(os.homedir(), 'Downloads', '.gemini-illustrator.lock');
  const before = fs.existsSync(downloads);
  try {
    const taken = run('Take', 'owner-a', lock);
    assert.equal(taken.status, 0, taken.stdout + taken.stderr);
    assert.equal(fs.existsSync(lockFile(lock)), true);
    assert.equal(fs.existsSync(downloads), before);
    const wrong = run('Release', 'owner-b', lock);
    assert.notEqual(wrong.status, 0);
    assert.equal(fs.existsSync(lockFile(lock)), true);
    assert.equal(run('Touch', 'owner-a', lock).status, 0);
    assert.equal(run('Release', 'owner-a', lock).status, 0);
    assert.equal(fs.existsSync(lockFile(lock)), false);
    assert.equal(fs.existsSync(downloads), before);
  } finally { fs.rmSync(lockFile(lock), { force: true }); }
});
