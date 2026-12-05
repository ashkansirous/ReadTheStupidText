// Gemini picture grabber for create-dino-story step 6. Inject this whole file with javascript_tool once per page load
// (again after a reload or a new chat). `await window.__grab(1)` clicks the newest picture's download button (1 = newest,
// 2 = the one before); then save it with gemini-take-download.ps1. The clipboard is NOT touched by default. Fallback only:
// call `await window.__grab(1, { clipboard: true })`, then one real `computer` click on the picture copies it to the clipboard;
// poll `window.__clipResult` for "WxH" and run `pwsh -STA gemini-clipboard.ps1 Save <file>`.
// Slice 356 adds `__attachmentCount()` (confirms the line-up paste) and `await __setupPicture(prompt, pictures[, {dryRun}])`
// (Create image, 3:4, the prompt and Send in one call).
// Slice 350 tooling: `await __drawPicture(prompt, pictures)` does attachment wait + __setupPicture + __waitForPicture in one call (no grab: Slice 489) and
// returns one line with the chat URL; grab with `__grab(1)` in a fresh own tab opened on that URL; `await __recoverChat()` downloads every picture of the open chat about 20 s apart. This whole file stores itself in
// localStorage ('grabsrc' + 'grabver') on its first injection per browser profile; later tabs and new chats re-inject with the one-line loader
// in SKILL.md (step 6), never by pasting this file again.
(function grabMain() {
// The version is a hash of this function's own source (CR removed), so a changed file can never keep an old version. SKILL.md's loader
// line names the hash; gemini-grab.test.mjs fails when it differs. After editing this file, copy the new hash from that test's message.
const hashOf = text => { let h = 0x811c9dc5; for (let i = 0; i < text.length; i++) { h ^= text.charCodeAt(i); h = Math.imul(h, 0x01000193) >>> 0; } return h.toString(16).padStart(8, '0'); };
const GRAB_VERSION = hashOf(grabMain.toString().replace(/\r/g, ''));
if (!window.__grabReady) {
  window.__grabReady = true;
  window.__blobs = [];
  const pictureUrl = /googleusercontent\.com\/rd-gg|lh3\.google\.com\/rd-gg/;
  const originalFetch = window.fetch;
  window.fetch = async function (...args) {
    const response = await originalFetch.apply(this, args);
    try {
      const url = ((args[0] && args[0].url) || args[0]).toString();
      if (pictureUrl.test(url)) {
        response.clone().blob().then(blob => { if (blob.type.startsWith('image/')) window.__blobs.push(blob); });
      }
    } catch (e) { }
    return response;
  };
  window.__toClipboard = async () => {
    const largest = window.__blobs.reduce((best, blob) => (blob.size > best.size ? blob : best));
    const bitmap = await createImageBitmap(largest);
    const canvas = document.createElement('canvas');
    canvas.width = bitmap.width;
    canvas.height = bitmap.height;
    canvas.getContext('2d').drawImage(bitmap, 0, 0);
    const png = await new Promise(resolve => canvas.toBlob(resolve, 'image/png'));
    await navigator.clipboard.write([new ClipboardItem({ 'image/png': png })]);
    return bitmap.width + 'x' + bitmap.height;
  };
  document.addEventListener('click', async () => {
    if (!window.__wantClip) return;
    window.__wantClip = false;
    try { window.__clipResult = await window.__toClipboard(); } catch (e) { window.__clipResult = 'ERR ' + e.message; }
  }, true);
  // Page health: a Gemini tab can hang silently (the sidebar chat list never loads, no error shown) and turn out to be
  // Google's CAPTCHA (google.com/sorry) on reload. Returns 'OK', 'CAPTCHA' or 'HUNG: <what is missing>'.
  window.__geminiHealth = () => {
    if (/google\.com\/sorry/.test(location.href)) return 'CAPTCHA';
    const missing = [];
    if (document.readyState !== 'complete') missing.push('page still loading');
    if (!document.querySelector('rich-textarea, div[contenteditable="true"]')) missing.push('no prompt box');
    if (!document.querySelector('a[href*="/app/"]')) missing.push('no chat list in the sidebar');
    return missing.length ? 'HUNG: ' + missing.join(', ') : 'OK';
  };
  const pictureCount = () => [...document.querySelectorAll('button')]
    .filter(b => (b.getAttribute('aria-label') || '') === 'Download full size image').length;
  // Call before sending a prompt: remembers how many pictures the chat already has.
  window.__markPictures = () => { window.__picturesBefore = pictureCount(); return window.__picturesBefore; };
  // Call right after sending: returns 'READY <n>' the moment a new picture exists, or 'WAITING <n>' after
  // maxMs (call it again). Never use fixed sleeps while Gemini draws; they waste up to a minute per picture.
  window.__waitForPicture = async (maxMs = 40000) => {
    const before = window.__picturesBefore ?? 0;
    const start = Date.now();
    let count = pictureCount();
    while (count <= before && Date.now() - start < maxMs) {
      await new Promise(resolve => setTimeout(resolve, 1500));
      count = pictureCount();
    }
    return (count > before ? 'READY ' : 'WAITING ') + count;
  };
  window.__grab = async (indexFromEnd, options) => {
    window.__blobs = [];
    window.__wantClip = false;
    window.__clipResult = null;
    const buttons = [...document.querySelectorAll('button')]
      .filter(b => (b.getAttribute('aria-label') || '') === 'Download full size image');
    if (buttons.length < indexFromEnd) return 'no such picture: ' + buttons.length + ' on the page';
    buttons[buttons.length - indexFromEnd].click();
    for (let i = 0; i < 40 && !window.__blobs.length; i++) await new Promise(resolve => setTimeout(resolve, 500));
    if (window.__blobs.length) await new Promise(resolve => setTimeout(resolve, 1500));
    window.__clipResult = null;
    window.__wantClip = !!(options && options.clipboard) && window.__blobs.length > 0;
    return window.__blobs.length ? window.__blobs.map(b => b.type + ' ' + b.size).join(',') : 'no blob';
  };
}
// The only way to send a picture prompt (2026-11-12: a chat got the line-up with an empty prompt box and drew a
// picnic). Defined outside the guard above, so a tab injected before this existed gets it on the next injection.
// `await window.__sendChecked(prompt, pictures)`: `pictures` is required (1 after pasting the line-up, 0 for a
// text-only patch). Refuses unless the prompt box holds exactly `prompt` and `pictures` pictures are attached, then
// clicks Send and reads the sent message back. Returns:
//   'SENT'                     the sent message shows the whole prompt;
//   'REFUSED: <why>'           nothing was sent; fix what it names and call again;
//   'SENT WITHOUT TEXT: <why>' a message went out without the prompt: the chat is spoiled, start a new chat;
//   'UNCONFIRMED: <why>'       Send was clicked but no new message showed within 30 s, or no labelled Send button was found
//                              (nothing clicked): read the chat before
//                              doing anything else, and never send the prompt again into the same chat.
(() => {
  const squash = s => (s || '').replace(/[\s​-‍﻿]+/g, ' ').trim();
  // Slice 354: only the labelled Send button counts. Never click a button picked by the `send-button` class: while Gemini draws that
  // element turns into Stop (possibly with a translated label), and a click would abort the generation. No labelled button
  // means no click: __sendChecked answers UNCONFIRMED and the caller reads the chat.
  const sendButton = root => root?.querySelector('button[aria-label="Send message"]');
  const plain = s => squash(s).replace(/["'*_`“”‘’]/g, '');
  const lastQuery = () => {
    const queries = [...document.querySelectorAll('user-query')];
    const last = queries[queries.length - 1];
    return { count: queries.length, text: last ? squash((last.querySelector('.query-text') ?? last).innerText) : '' };
  };
  const composer = () => {
    const box = document.querySelector('rich-textarea');
    let area = box;
    for (let i = 0; i < 8 && area && !sendButton(area); i++) area = area.parentElement;
    return { box, area: area && sendButton(area) ? area : null };
  };
  const inChat = img => img.closest('user-query, model-response, message-content, infinite-scroller');
  // Counts distinct picture sources (one thumbnail drawn twice counts once), only inside the prompt/composer area, so a
  // stray page image can never count as an attachment. Returns null (UNKNOWN) when the composer area can't be found:
  // never treat that as 0 or as the expected count (a page-wide count once gave a false pass).
  const distinct = imgs => new Set(imgs.map(img => img.src)).size;
  const attachedPictures = area => (area ? distinct([...area.querySelectorAll('img')]
    .filter(img => !inChat(img) && (/^(blob:|data:)/.test(img.src) || img.naturalWidth > 48))) : null);
  const UNKNOWN_AREA = 'composer area';
  const firstDifference = (a, b) => {
    let i = 0;
    while (i < a.length && a[i] === b[i]) i++;
    return i;
  };
  // Slice 356. How many pictures are attached in the prompt box right now (the line-up paste is confirmed by this, never by
  // a screenshot). Same counting as __sendChecked, so a thumbnail drawn twice counts once. Returns the string
  // 'UNKNOWN' (not a number) when the composer area can't be found: screenshot once and carry on click by click.
  window.__attachmentCount = () => { const n = attachedPictures(composer().area); return n === null ? 'UNKNOWN' : n; };
  const pause = ms => new Promise(r => setTimeout(r, ms));
  const MIN_RECOVER_GAP_MS = 20000;
  // Sizes out of a __grab answer ("image/jpeg 123,image/png 456"). An error answer ("no such picture: 0 on the page", "no blob") has none.
  const blobSizes = text => [...String(text).matchAll(/image\/[\w.+-]+ (\d+)/g)].map(m => Number(m[1]));
  // The model check: the label of the mode picker button (aria-label "Open mode picker, currently Hydrogen" gives "Hydrogen"; the image model is 4 Hydrogen).
  // Returns 'NO PICKER' when the button is missing. It must be 'Hydrogen' before any prompt (__setupPicture refuses otherwise).
  window.__modelLabel = () => {
    const label = [...document.querySelectorAll('button')].map(b => b.getAttribute('aria-label') || '')
      .map(l => /^Open mode picker, currently (.+)$/.exec(l)).find(Boolean);
    return label ? label[1].trim() : 'NO PICKER';
  };
  const waitFor = async (test, maxMs = 5000) => {
    for (let waited = 0; waited < maxMs; waited += 250) {
      const found = test();
      if (found) return found;
      await pause(250);
    }
    return null;
  };
  // On a cold page the Send button (which marks the composer area) can appear only after the prompt fill: wait for it
  // before reporting UNKNOWN (live check 2026-11-13: the first dry run on a cold page returned MISSING: composer area).
  const composerAreaReady = () => waitFor(() => composer().area, 3000);
  const composerArea = () => composer().area || document;
  // New UI (2026-11-29, Hydrogen): "Create image" is a [role=menuitemcheckbox] in the "Upload & tools" menu and the "Aspect ratio"
  // button (toolbar, shown only while Create image is on) opens [role=menuitemradio] items such as "3:4". The old chip
  // ("Deselect Images") and <toolbox-drawer-item> are kept as a fallback.
  const labelOf = e => squash(e.getAttribute('aria-label') || e.textContent || '');
  const findByLabel = (selector, text) => [...document.querySelectorAll(selector)].find(e => labelOf(e).startsWith(text));
  const aspectButton = () => findByLabel('button', 'Aspect ratio');
  const createImageChip = () => composerArea().querySelector('button[aria-label="Deselect Images"]');
  // The on-state is the menu item's own aria-checked when the item is on the page; the chip/Aspect ratio button is only the second signal (menu closed).
  const createImageOn = () => {
    const checked = createImageItem()?.getAttribute?.('aria-checked');
    if (checked === 'true') return true;
    if (checked === 'false') return false;
    return !!(createImageChip() || aspectButton());
  };
  const ratioIs34 = () => /3:4/.test(aspectButton() ? labelOf(aspectButton()) : '');
  const openToolsMenu = () => findByLabel('button', 'Upload & tools')?.click();
  const createImageItem = () => findByLabel('[role="menuitemcheckbox"]', 'Create image')
    || [...document.querySelectorAll('toolbox-drawer-item')].find(e => squash(e.innerText) === 'Create image');
  // The Upload & tools button is a toggle, so the menu is opened only when the Create image item is not already on the page.
  // The item's own aria-checked decides: 'true' is left alone, otherwise the item itself is clicked and must read 'true' (or,
  // once the menu closes, the Aspect ratio button must show).
  const chooseCreateImage = async () => {
    if (!createImageItem()) openToolsMenu();
    const item = await waitFor(createImageItem);
    if (!item) return createImageOn();
    if (item.getAttribute('aria-checked') !== 'true') item.click();
    const on = item.getAttribute('aria-checked') === 'true' || !!(await waitFor(createImageOn));
    closeToolsMenu();
    return on;
  };
  // The menu stays open after a choice: Escape closes it so the ratio, fill and Send clicks never meet the popup.
  const closeToolsMenu = () => {
    const key = { key: 'Escape', code: 'Escape', keyCode: 27, bubbles: true };
    if (typeof KeyboardEvent === 'undefined') return;
    for (const target of [document.activeElement, document.body, document]) target?.dispatchEvent?.(new KeyboardEvent('keydown', key));
  };
  // Right before sending: both modes still on (a composer re-render after the prompt fill can reset them).
  const modesStillOn = () => createImageOn() && ratioIs34();
  const chooseRatio34 = async () => {
    if (ratioIs34()) return true;
    const opener = await waitFor(aspectButton);
    if (!opener) return false;
    opener.click();
    const option = await waitFor(() => findByLabel('[role="menuitemradio"]', '3:4'));
    if (!option) return false;
    option.click();
    return !!(await waitFor(ratioIs34));
  };
  const fillPrompt = async prompt => {
    const { box } = composer();
    const editor = box?.querySelector('[contenteditable="true"]') || box;
    if (!editor) return false;
    const typeOnce = async () => {
      editor.focus();
      if (!editor.contains(document.activeElement) && document.activeElement !== editor) return false;
      document.execCommand('selectAll');
      document.execCommand('delete');
      document.execCommand('insertText', false, prompt);
      return !!(await waitFor(() => squash(editor.innerText) === squash(prompt), 3000));
    };
    return (await typeOnce()) || (await typeOnce());
  };
  // One call per picture set-up (Slice 356): Create image, 3:4, the prompt, then Send through __sendChecked. Items are found
  // by label, never by position. Returns one line, e.g. 'ok: create-image, 3:4, 1 attachment, prompt 812 chars, sent'.
  // `MISSING: <item>` means that step's control was not found (do that picture click by click); anything else after
  // `REFUSED`/`SENT WITHOUT TEXT`/`UNCONFIRMED` is __sendChecked's own answer, so follow its rules. Paste the line-up first
  // and wait for its thumbnail; `pictures` is how many are attached (0 for none). options.dryRun: do everything except
  // Send and mark nothing, returning 'dry-run ok: ...' (a check without drawing a picture); it leaves the chat in Create image + 3:4
  // with the prompt filled (clear the box with selectAll + delete and untick Create image in Upload & tools, the menuitemcheckbox, before any
  // text-only message). Refused (nothing sent) unless __geminiHealth() is OK and __modelLabel() is Hydrogen.
  window.__setupPicture = async (prompt, pictures, options) => {
    const dryRun = !!(options && options.dryRun);
    if (!Number.isInteger(pictures) || pictures < 0) return 'REFUSED: say how many pictures are attached (0 or more)';
    const health = await window.__geminiHealth();
    if (health !== 'OK') return `REFUSED: page health is ${health}, need OK (nothing sent)`;
    const label = window.__modelLabel();
    if (label !== 'Hydrogen') return `REFUSED: model is ${label}, need Hydrogen (nothing sent)`;
    if (!(await chooseCreateImage())) return 'MISSING: Create image (Upload & tools menu or its item)';
    if (!(await chooseRatio34())) return 'MISSING: Aspect ratio 3:4';
    if (!(await fillPrompt(prompt))) return 'MISSING: prompt box did not take the whole prompt';
    const attached = attachedPictures(await composerAreaReady());
    if (attached === null) return `MISSING: ${UNKNOWN_AREA} (could not count attached pictures; screenshot and go click by click)`;
    if (attached !== pictures) return `REFUSED: ${attached} picture(s) attached, expected exactly ${pictures}`; // Slice 354: an extra thumbnail is a wrong picture, never a pass
    if (!modesStillOn()) return 'MISSING: Create image or 3:4 was reset after the prompt was filled (set them again, then call again)';
    const line = `create-image, 3:4, ${attached} attachment, prompt ${squash(prompt).length} chars`;
    if (dryRun) return `dry-run ok: ${line}, not sent`;
    const previousMark = window.__picturesBefore;
    window.__markPictures(); // only now: every check above passed
    const sent = await window.__sendChecked(prompt, pictures);
    if (/^(REFUSED|MISSING)/.test(sent)) window.__picturesBefore = previousMark; // nothing was sent: keep the old mark
    return sent === 'SENT' ? `ok: ${line}, sent` : sent;
  };
  window.__sendChecked = async (expected, pictures) => {
    if (!Number.isInteger(pictures) || pictures < 0) return 'REFUSED: say how many pictures are attached (0 or more)';
    const { box } = composer();
    if (!box) return 'REFUSED: no prompt box';
    const area = await composerAreaReady();
    const typed = squash(box.innerText);
    const want = squash(expected);
    if (!want) return 'REFUSED: empty expected prompt';
    if (typed !== want) {
      const at = firstDifference(typed, want);
      return `REFUSED: prompt box differs at char ${at} of ${want.length} (box has ${typed.length}): "${typed.slice(at, at + 30)}" vs "${want.slice(at, at + 30)}"`;
    }
    if (!area) return 'UNCONFIRMED: no Send button found by its "Send message" label; nothing was clicked (read the chat and the prompt box before doing anything else)';
    const attached = attachedPictures(area);
    if (attached === null) return `MISSING: ${UNKNOWN_AREA} (could not count attached pictures; screenshot and go click by click)`;
    if (attached !== pictures) return `REFUSED: ${attached} picture(s) attached, expected exactly ${pictures}`; // Slice 354: an extra thumbnail is a wrong picture, never a pass
    const send = sendButton(area);
    if (!send || send.disabled || send.getAttribute('aria-disabled') === 'true') return 'REFUSED: no enabled Send button';
    const before = lastQuery();
    send.click();
    const isNew = now => now.count > before.count; // Slice 354: a changed last text with the same message count is not a sent message
    const head = plain(want).slice(0, 60);
    let now = lastQuery();
    for (let i = 0; i < 60 && !(isNew(now) && plain(now.text).includes(head)); i++) {
      await new Promise(r => setTimeout(r, 500));
      now = lastQuery();
    }
    if (!isNew(now)) return 'UNCONFIRMED: no new message within 30 s';
    if (plain(now.text).includes(head)) return 'SENT';
    if (plain(now.text).length < 20) return `SENT WITHOUT TEXT: the sent message shows "${now.text.slice(0, 60)}"`;
    return `UNCONFIRMED: the sent message starts "${now.text.slice(0, 60)}"`;
  };
  // Slice 350 tooling. Waits until exactly `pictures` pictures are attached (the paste check, no screenshot); returns the count
  // as a number, or a string ('UNKNOWN' / 'n attached') on failure. Release the lock only after this returns a number.
  window.__waitAttached = async (pictures, maxMs = 15000) => {
    const ok = await waitFor(() => window.__attachmentCount() === pictures, maxMs);
    return ok ? pictures : `FAILED: ${window.__attachmentCount()} attached after ${maxMs / 1000} s, expected ${pictures}`;
  };
  const downloadButtons = () => [...document.querySelectorAll('button')]
    .filter(b => (b.getAttribute('aria-label') || '') === 'Download full size image');
  // One call per picture: wait for the pasted attachment(s), __setupPicture (Create image, 3:4, prompt, checked Send),
  // __waitForPicture until the picture exists, then stop. Sends exactly what __setupPicture sends; nothing new.
  // Returns one line: '<setup line> | READY <n> | chat=<url> ...' (grab in a fresh own tab on that URL), or the
  // first problem (a __setupPicture answer, 'WAITING <n>: not drawn within ...'). Never send again into the same chat.
  // The send mark is keyed to the chat (its URL path), so a new chat is not refused; a second send in the same chat still is.
  const DRAW_CALL_MS = 35000; // from the call's start: leaves about 5 s for the chat-URL wait below, so a call stays under Chrome's 45 s cut
  const chatKey = () => `chat:${(window.location && window.location.pathname) || ''}`;
  window.__drawPicture = async (prompt, pictures, options) => {
    const maxMs = (options && options.maxMs) || 150000;
    const sentKey = chatKey(); // read before the send: the SPA may change the URL only later (refreshed below once drawn)
    if (window.__drawSent === chatKey() || document.querySelectorAll('user-query').length > 0 || downloadButtons().length > 0) return 'REFUSED: this chat already has a sent message or a picture (one prompt per chat: start a new chat, or read this one with __recoverChat)';
    const callStart = Date.now(); // the call budget covers the attachment wait and the set-up too (Chrome cuts the call at about 45 s)
    // Nothing is pasted for a text-only picture: the empty box has no Send button to count in, so __setupPicture checks 0 after the fill.
    const attached = pictures === 0 ? 0 : await window.__waitAttached(pictures);
    if (attached !== pictures) return `REFUSED: ${attached}`;
    const sent = await window.__setupPicture(prompt, pictures);
    if (!/^ok:/.test(sent)) { if (/^(SENT|UNCONFIRMED)/.test(sent)) window.__drawSent = sentKey; return sent; }
    window.__drawSent = sentKey;
    window.__draw = { sent, start: Date.now(), maxMs };
    return finishDraw(options, callStart);
  };
  // Slice 499: Chrome cuts one javascript_tool call at about 45 s, so one call waits at most `callMs` (default DRAW_CALL_MS, 35 s, which leaves about 5 s for the chat-URL wait inside the same 45 s cut) and then answers
  // 'WAITING <n> ... resume with __resumeDraw()'; the draw's whole budget (maxMs, default 150 s) runs from the send. Sends nothing.
  window.__resumeDraw = async options => {
    if (!window.__draw || document.querySelectorAll('user-query').length === 0) return 'REFUSED: no draw was started in this chat (use __drawPicture; never send from here)';
    return finishDraw(options);
  };
  const finishDraw = async (options, callStart = Date.now()) => {
    const { sent, start, maxMs } = window.__draw;
    const callMs = (options && options.callMs) || DRAW_CALL_MS;
    let state;
    do { // at least one look, so a picture that finished after the whole budget is still found
      state = await window.__waitForPicture(Math.max(1, Math.min(40000, callMs - (Date.now() - callStart), maxMs - (Date.now() - start))));
    } while (!state.startsWith('READY') && Date.now() - callStart < callMs && Date.now() - start < maxMs);
    if (!state.startsWith('READY') && Date.now() - start < maxMs) return `${sent} | ${state}: still drawing (call __resumeDraw() again; never send the prompt again in this chat)`;
    window.__drawSent = chatKey(); // the chat's own URL by now, so a later new chat at the old path is not refused
    if (!state.startsWith('READY')) return `${sent} | ${state}: not drawn within ${maxMs / 1000} s (read the chat; never send the prompt again in this chat)`; // kept: __resumeDraw may still find a late picture (review #7)
    window.__draw = null; // READY: a later __resumeDraw must not replay this draw
    // No grab here (Slice 489): a tab writes only its first download, so bytes grabbed in the drawing tab are never confirmed.
    // Grab in a fresh own tab opened on this chat URL (`__grab(1)` there gives the bytes for `gemini-step.ps1 save`).
    const chatUrl = () => { const href = (window.location && (window.location.href || window.location.pathname)) || ''; return /\/app\/[^/?#]+/.test(href) ? href : ''; };
    const href = (await waitFor(chatUrl, 5000)) || '';
    if (!href) return `${sent} | ${state} | NO CHAT URL (the tab is still on /app: read the chat URL from the tab, then grab in a fresh tab on it; never send again)`;
    return `${sent} | ${state} | chat=${href} (grab in a fresh tab on this URL)`;
  };
  // Recovery, one call per chat: loads the chat's older pictures (scrolls up until the count stops growing), then downloads every
  // "Download full size image" button, oldest first, `gapMs` (default 20000) apart, waiting inside the script. Returns
  // 'RECOVER <n> pictures | 1: <size> | 2: <size> ...' (one size per picture, the largest blob, 0 = no blob; the list feeds `gemini-step.ps1 collect -Bytes`). The gap is never under 20 s.
  // Chrome may drop every download after the first from a tab (Freddy recover, 2026-11-14): the sizes here are what Gemini
  // served, `collect` reports which files really arrived.
  window.__recoverChat = async options => {
    const gap = Math.max(Number(options && options.gapMs) || 0, MIN_RECOVER_GAP_MS); // never faster than 20 s: Chrome drops quick repeat downloads
    let last = -1;
    for (let round = 0; round < 8 && downloadButtons().length !== last; round++) {
      last = downloadButtons().length;
      const scroller = document.querySelector('infinite-scroller') || document.scrollingElement;
      if (scroller) scroller.scrollTop = 0;
      await pause(1500);
    }
    const total = downloadButtons().length;
    const lines = [];
    for (let n = total; n >= 1; n--) {
      const grabbed = await window.__grab(n);
      lines.push(`${total - n + 1}: ${Math.max(0, ...blobSizes(grabbed))}`); // one size per picture (the largest blob); 0 = no blob
      if (n > 1) await pause(gap);
    }
    return `RECOVER ${total} pictures | ${lines.join(' | ')}`;
  };
})();
try {
  localStorage.setItem('grabsrc', `(${grabMain.toString()})()`);
  localStorage.setItem('grabver', GRAB_VERSION);
} catch (e) { }
return 'ready ' + GRAB_VERSION;
})();
