// Slice 354 item 7: the send check in gemini-grab.js, run against a hand-made page (no browser).
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const source = readFileSync(join(dirname(fileURLToPath(import.meta.url)), 'gemini-grab.js'), 'utf8');
const PROMPT = 'Draw the pigs by the brick house';

const picture = src => ({ src, naturalWidth: 200, closest: () => null });

// A page with a prompt box, `thumbnails` attached pictures and a Send button; `onSend(queries)` shows what a click does.
// `stopButton`: the only button.send-button is Gemini's Stop (no "Send message" label, class marked stop).
function page({ thumbnails, onSend, stopButton = false, earlier = true }) {
  const queries = earlier ? [{ text: 'earlier message' }] : [];
  const asQuery = q => ({ querySelector: () => null, innerText: q.text });
  const area = { parentElement: null };
  const send = {
    disabled: false, className: stopButton ? 'send-button stop' : 'send-button', classList: { contains: c => stopButton && c === 'stop' },
    getAttribute: () => null, click: () => onSend(queries),
  };
  area.querySelector = sel => (!stopButton && /Send message/.test(sel) ? send : null);
  area.querySelectorAll = sel => (sel === 'img' ? thumbnails.map(picture) : (/send-button/.test(sel) ? [send] : []));
  const box = { innerText: PROMPT, parentElement: area, querySelector: () => null, querySelectorAll: () => [] };
  const document = {
    addEventListener: () => { },
    querySelector: sel => (sel === 'rich-textarea' ? box : null),
    querySelectorAll: sel => (sel === 'user-query' ? queries.map(asQuery) : []),
  };
  return document;
}

async function sendChecked(document, pictures) {
  const window = {};
  const context = { window, document, setTimeout: fn => { fn(); return 0; }, Date, Promise, Set, console };
  vm.runInNewContext(source, context);
  return window.__sendChecked(PROMPT, pictures);
}

test('an extra thumbnail is refused, nothing is sent', async () => {
  let clicked = false;
  const result = await sendChecked(page({ thumbnails: ['a.png', 'b.png'], onSend: () => { clicked = true; } }), 1);
  assert.match(result, /^REFUSED: 2 picture\(s\) attached, expected exactly 1/);
  assert.equal(clicked, false);
});

test('exactly the expected picture and a new message with the prompt is SENT', async () => {
  const result = await sendChecked(page({ thumbnails: ['a.png'], onSend: q => q.push({ text: PROMPT }) }), 1);
  assert.equal(result, 'SENT');
});

test('a changed last text with the same message count is UNCONFIRMED, not SENT', async () => {
  const result = await sendChecked(page({ thumbnails: ['a.png'], onSend: q => { q[q.length - 1].text = PROMPT; } }), 1);
  assert.match(result, /^UNCONFIRMED: no new message/);
});

test('a text-only send with a thumbnail still attached is refused', async () => {
  const result = await sendChecked(page({ thumbnails: ['a.png'], onSend: () => { } }), 0);
  assert.match(result, /^REFUSED: 1 picture\(s\) attached, expected exactly 0/);
});

test('the file stores itself in localStorage, and SKILL.md names the same version in its loader line', () => {
  const stored = {};
  const window = {};
  const localStorage = { setItem: (k, v) => { stored[k] = v; } };
  const document = { addEventListener: () => { }, querySelector: () => null, querySelectorAll: () => [] };
  const result = vm.runInNewContext(source, { window, document, localStorage, setTimeout, Date, Promise, Set, console });
  const version = stored.grabver;
  assert.match(version, /^[0-9a-f]{8}$/);
  assert.equal(result, 'ready ' + version);
  assert.match(stored.grabsrc, /^\(function grabMain\(\)/);
  // Slice 499: the loader line lives in the gemini-draw agent file (the one that drives Gemini), not in SKILL.md.
  const skill = readFileSync(join(dirname(fileURLToPath(import.meta.url)), '..', '..', 'agents', 'gemini-draw.md'), 'utf8');
  assert.ok(skill.includes(`localStorage.grabver==='${version}'`), `gemini-draw.md loader line must name the hash of gemini-grab.js: ${version} (and its "ready ${version}" text)`);
  assert.ok(skill.includes(`\`ready ${version}\``), `gemini-draw.md must say the injection answers \`ready ${version}\``);
});

test('the version changes whenever the source changes', () => {
  const versionOf = text => {
    const stored = {};
    vm.runInNewContext(text, { window: {}, document: { addEventListener: () => { }, querySelector: () => null, querySelectorAll: () => [] }, localStorage: { setItem: (k, v) => { stored[k] = v; } }, setTimeout, Date, Promise, Set, console });
    return stored.grabver;
  };
  assert.notEqual(versionOf(source), versionOf(source.replace("'Create image'", "'Create images'")));
  assert.equal(versionOf(source), versionOf(source.replace(/\r?\n/g, '\r\n')));
});

function drawPage(extra = {}) {
  const window = {};
  const delays = [];
  const doc = page({ thumbnails: ['a.png'], onSend: () => { }, ...extra });
  const buttons = extra.downloadButtons ?? [];
  const original = doc.querySelectorAll;
  doc.querySelectorAll = sel => (sel === 'button' ? buttons : original(sel));
  vm.runInNewContext(source, { window, document: doc, setTimeout: (fn, ms) => { delays.push(ms); fn(); return 0; }, Date, Promise, Set, console });
  return { window, delays, doc };
}

const button = { getAttribute: () => 'Download full size image' };

test('__drawPicture refuses when the chat already has a sent message or a picture', async () => {
  const { window } = drawPage();
  assert.match(await window.__drawPicture(PROMPT, 1), /^REFUSED: this chat already has a sent message/);
  const noMessages = drawPage({ earlier: false, downloadButtons: [button] });
  assert.match(await noMessages.window.__drawPicture(PROMPT, 1), /^REFUSED: this chat already has/);
});

test('__drawPicture stops after the picture exists: it never grabs and never claims bytes (Slice 489, grab in a fresh tab)', async () => {
  const { window } = drawPage({ earlier: false });
  window.location = { href: 'https://gemini.google.com/app/abc', pathname: '/app/abc' };
  window.__waitAttached = async () => 1;
  window.__setupPicture = async () => 'ok: create-image';
  window.__waitForPicture = async () => 'READY 1';
  window.__grab = async () => { throw new Error('__drawPicture must not grab'); };
  const result = await window.__drawPicture(PROMPT, 1);
  assert.doesNotMatch(result, /bytes=/);
  assert.match(result, /\| READY 1 \| chat=https:\/\/gemini\.google\.com\/app\/abc/);
});

test('__setupPicture refuses, touching nothing, unless the page is healthy and the model is Hydrogen', async () => {
  const { window } = drawPage({ earlier: false });
  window.__geminiHealth = () => 'HUNG: no prompt box';
  window.__modelLabel = () => 'Hydrogen';
  assert.match(await window.__setupPicture(PROMPT, 0), /^REFUSED: page health is HUNG/);
  window.__geminiHealth = () => 'OK';
  window.__modelLabel = () => 'Auto';
  assert.match(await window.__setupPicture(PROMPT, 0, { dryRun: true }), /^REFUSED: model is Auto, need Hydrogen/);
  window.__modelLabel = () => 'NO PICKER';
  assert.match(await window.__setupPicture(PROMPT, 0), /^REFUSED: model is NO PICKER/);
});

test('__drawPicture sends only once per chat even when called again', async () => {
  const { window } = drawPage({ earlier: false });
  let setups = 0;
  window.__waitAttached = async () => 1;
  window.__setupPicture = async () => { setups++; return 'ok: create-image'; };
  window.__waitForPicture = async () => 'READY 1';
  window.__grab = async () => 'image/jpeg 5';
  await window.__drawPicture(PROMPT, 1);
  assert.match(await window.__drawPicture(PROMPT, 1), /^REFUSED/);
  assert.equal(setups, 1);
});

test('__drawPicture refuses a second send in the same chat but not in a new chat (the mark is keyed to the chat path)', async () => {
  const { window } = drawPage({ earlier: false });
  window.location = { pathname: '/app/abc' };
  window.__waitAttached = async () => 1;
  window.__setupPicture = async () => 'ok: create-image';
  window.__waitForPicture = async () => 'READY 1';
  window.__grab = async () => 'image/jpeg 5';
  await window.__drawPicture(PROMPT, 1);
  assert.match(await window.__drawPicture(PROMPT, 1), /^REFUSED/);
  window.location = { pathname: '/app' };
  assert.match(await window.__drawPicture(PROMPT, 1), /\| READY 1 \| NO CHAT URL/);
});

test('__drawPicture answers NO CHAT URL, never chat=, when the tab is still on /app (Slice 489)', async () => {
  const { window } = drawPage({ earlier: false });
  window.location = { href: 'https://gemini.google.com/app', pathname: '/app' };
  window.__waitAttached = async () => 1;
  window.__setupPicture = async () => 'ok: create-image';
  window.__waitForPicture = async () => 'READY 1';
  const result = await window.__drawPicture(PROMPT, 1);
  assert.match(result, /\| READY 1 \| NO CHAT URL/);
  assert.doesNotMatch(result, /chat=/);
});

test('__drawPicture: a URL that updates after the send still refuses that chat and lets a new chat at the old path through', async () => {
  const { window } = drawPage({ earlier: false });
  window.location = { pathname: '/app' };
  window.__waitAttached = async () => 1;
  window.__setupPicture = async () => 'ok: create-image';
  window.__waitForPicture = async () => { window.location = { pathname: '/app/late' }; return 'READY 1'; };
  window.__grab = async () => 'image/jpeg 5';
  await window.__drawPicture(PROMPT, 1);
  assert.match(await window.__drawPicture(PROMPT, 1), /^REFUSED/);
  window.location = { pathname: '/app' };
  assert.match(await window.__drawPicture(PROMPT, 1), /\| READY 1 \| chat=/);
});

// Slice 499: one call per draw, resumed when Chrome's tool timeout would cut it.
test('__drawPicture answers still drawing within one call budget, and __resumeDraw finishes the wait without sending again', async () => {
  const { window, doc } = drawPage({ earlier: false });
  window.location = { href: 'https://gemini.google.com/app/abc', pathname: '/app/abc' };
  let setups = 0;
  let drawn = false;
  window.__waitAttached = async () => 1;
  window.__setupPicture = async () => {
    setups++;
    const original = doc.querySelectorAll;
    doc.querySelectorAll = sel => (sel === 'user-query' ? [{ querySelector: () => null, innerText: PROMPT }] : original(sel)); // the sent message now shows
    return 'ok: create-image';
  };
  window.__waitForPicture = async () => (drawn ? 'READY 1' : 'WAITING 0');
  const first = await window.__drawPicture(PROMPT, 1, { callMs: 5, maxMs: 60000 });
  assert.match(first, /^ok: create-image \| WAITING 0: still drawing \(call __resumeDraw\(\) again; never send the prompt again/);
  drawn = true;
  assert.match(await window.__resumeDraw({ callMs: 5 }), /^ok: create-image \| READY 1 \| chat=https:\/\/gemini\.google\.com\/app\/abc/);
  assert.equal(setups, 1);
  assert.match(await window.__resumeDraw({ callMs: 5 }), /^REFUSED: no draw was started in this chat/); // READY cleared it (medium #5)
});

test('__drawPicture says not drawn once the whole budget is spent, and __resumeDraw refuses when no draw was started', async () => {
  const { window } = drawPage({ earlier: false });
  window.location = { href: 'https://gemini.google.com/app/abc', pathname: '/app/abc' };
  window.__waitAttached = async () => 1;
  window.__setupPicture = async () => 'ok: create-image';
  window.__waitForPicture = async () => 'WAITING 0';
  assert.match(await window.__drawPicture(PROMPT, 1, { callMs: 50, maxMs: 5 }), /: not drawn within 0\.005 s/);
  const fresh = drawPage({ earlier: false });
  assert.match(await fresh.window.__resumeDraw(), /^REFUSED: no draw was started in this chat/);
});

test('__drawPicture counts the attachment wait and the set-up inside the one call budget (review #4)', async () => {
  const { window } = drawPage({ earlier: false });
  window.location = { href: 'https://gemini.google.com/app/abc', pathname: '/app/abc' };
  window.__waitAttached = async () => 1;
  window.__setupPicture = async () => { await new Promise(r => setTimeout(r, 300)); return 'ok: create-image'; };
  const asked = [];
  window.__waitForPicture = async ms => { asked.push(ms); return 'WAITING 0'; };
  await window.__drawPicture(PROMPT, 1, { callMs: 400, maxMs: 60000 });
  assert.ok(asked[0] <= 110, `the wait for the picture was ${asked[0]} ms; the 300 ms set-up is part of the 400 ms call budget`);
});

test('__drawPicture with no attachment skips the attachment wait (review #5)', async () => {
  const { window } = drawPage({ earlier: false });
  window.location = { href: 'https://gemini.google.com/app/abc', pathname: '/app/abc' };
  window.__waitAttached = async () => 'FAILED: UNKNOWN attached after 15 s, expected 0';
  window.__setupPicture = async (prompt, pictures) => `ok: create-image, ${pictures} attachment`;
  window.__waitForPicture = async () => 'READY 1';
  assert.match(await window.__drawPicture(PROMPT, 0), /^ok: create-image, 0 attachment \| READY 1/);
});

test('__resumeDraw looks once more after the whole budget has passed (review #7)', async () => {
  const { window, doc } = drawPage({ earlier: false });
  window.location = { href: 'https://gemini.google.com/app/abc', pathname: '/app/abc' };
  window.__waitAttached = async () => 1;
  window.__setupPicture = async () => {
    const original = doc.querySelectorAll;
    doc.querySelectorAll = sel => (sel === 'user-query' ? [{ querySelector: () => null, innerText: PROMPT }] : original(sel)); // the sent message now shows
    return 'ok: create-image';
  };
  let drawn = false;
  window.__waitForPicture = async () => (drawn ? 'READY 1' : 'WAITING 0');
  assert.match(await window.__drawPicture(PROMPT, 1, { callMs: 50, maxMs: 5 }), /: not drawn within/);
  drawn = true;
  assert.match(await window.__resumeDraw({ callMs: 50 }), /\| READY 1 \| chat=/);
});

test('__recoverChat never waits less than 20 s between downloads and answers one size per picture', async () => {
  const { window, delays } = drawPage({ downloadButtons: [button, button] });
  window.__grab = async n => (n === 2 ? 'image/jpeg 10,image/jpeg 700' : 'no blob');
  const result = await window.__recoverChat({ gapMs: 1000 });
  assert.equal(result, 'RECOVER 2 pictures | 1: 700 | 2: 0');
  assert.ok(delays.includes(20000));
  assert.ok(!delays.includes(1000));
  const slower = drawPage({ downloadButtons: [button, button] });
  slower.window.__grab = async () => 'no blob';
  await slower.window.__recoverChat({ gapMs: 45000 });
  assert.ok(slower.delays.includes(45000));
});

test('__modelLabel reads the mode picker button', () => {
  const { window } = drawPage({ downloadButtons: [{ getAttribute: () => 'Open mode picker, currently Hydrogen' }] });
  assert.equal(window.__modelLabel(), 'Hydrogen');
  assert.equal(drawPage().window.__modelLabel(), 'NO PICKER');
});

test('__drawPicture refuses, sending nothing, when the attachment count is wrong', async () => {
  let clicked = false;
  const doc = page({ thumbnails: [], earlier: false, onSend: () => { clicked = true; } });
  const window = {};
  vm.runInNewContext(source, { window, document: doc, setTimeout: fn => { fn(); return 0; }, Date, Promise, Set, console });
  const result = await window.__drawPicture(PROMPT, 1, { maxMs: 10 });
  assert.match(result, /^REFUSED: FAILED: 0 attached/);
  assert.equal(clicked, false);
});

test('a Stop button wearing the send-button class is never clicked, and the answer is UNCONFIRMED', async () => {
  let clicked = false;
  const result = await sendChecked(page({ thumbnails: ['a.png'], stopButton: true, onSend: () => { clicked = true; } }), 1);
  assert.match(result, /^UNCONFIRMED: no Send button/);
  assert.equal(clicked, false);
});
