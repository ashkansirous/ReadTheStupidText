import test from 'node:test';
import assert from 'node:assert/strict';
import { generateKeyPairSync } from 'node:crypto';
import { mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { uploadInternal, isInReviewError, PlayApiError, signJwt, getToken, findAab, writeNotice, SKIP_NOTICE } from './play-upload.mjs';

// Slice 478: the Play commit never cancels a submission in review.
function fakePlay({ commitStatus = 200, commitBody = {} } = {}) {
    const calls = [];
    const fetchFn = async (url, init) => {
        calls.push({ url, method: init.method });
        let status = 200;
        let body = {};
        if (url.endsWith('/edits') && init.method === 'POST') body = { id: 'e1' };
        else if (url.includes('/bundles')) body = { versionCode: 42 };
        else if (url.includes(':commit')) { status = commitStatus; body = commitBody; }
        return { ok: status < 300, status, text: async () => JSON.stringify(body) };
    };
    return { calls, fetchFn };
}

// The body Google documents for edits.commit with ERROR_IF_IN_REVIEW (developers.google.com/android-publisher/api-ref/rest/v3/edits/commit).
const inReview = {
    error: {
        code: 400,
        message: 'You already have changes in review. Cancel this review or wait for it to complete before you try again.',
        status: 'FAILED_PRECONDITION',
        details: [{
            '@type': 'type.googleapis.com/google.rpc.ErrorInfo',
            reason: 'CHANGES_ALREADY_IN_REVIEW',
            domain: 'googleapis.com',
            metadata: { editId: '123456790', method: 'edits.commit', service: 'androidpublisher.googleapis.com' },
        }],
    },
};

test('the documented in-review body is recognised only on HTTP 400', () => {
    assert.equal(isInReviewError(new PlayApiError(400, inReview)), true);
    assert.equal(isInReviewError(new PlayApiError(409, inReview)), false);
});

test('commit always asks for ERROR_IF_IN_REVIEW', async () => {
    const { calls, fetchFn } = fakePlay();
    const result = await uploadInternal({ packageName: 'p', aab: Buffer.from('x'), token: 't', fetchFn });
    assert.deepEqual(result, { uploaded: true, versionCode: 42 });
    const commit = calls.find((c) => c.url.includes(':commit'));
    assert.match(commit.url, /changesInReviewBehavior=ERROR_IF_IN_REVIEW$/);
    assert.ok(!calls.some((c) => c.method === 'DELETE'));
});

test('CHANGES_ALREADY_IN_REVIEW deletes the edit and skips without throwing', async () => {
    const { calls, fetchFn } = fakePlay({ commitStatus: 400, commitBody: inReview });
    const result = await uploadInternal({ packageName: 'p', aab: Buffer.from('x'), token: 't', fetchFn });
    assert.deepEqual(result, { uploaded: false, reason: 'in-review' });
    assert.ok(calls.some((c) => c.method === 'DELETE' && c.url.endsWith('/edits/e1')));
});

test('any other commit error is thrown', async () => {
    const { fetchFn } = fakePlay({ commitStatus: 403, commitBody: { error: { code: 403 } } });
    await assert.rejects(uploadInternal({ packageName: 'p', aab: Buffer.from('x'), token: 't', fetchFn }), PlayApiError);
});

test('a 400 without the in-review reason is not an in-review error', () => {
    assert.equal(isInReviewError(new PlayApiError(400, { error: { details: [{ reason: 'OTHER' }] } })), false);
    assert.equal(isInReviewError(new PlayApiError(400, 'raw text')), false);
    assert.equal(isInReviewError(new Error('x')), false);
});

test('signJwt makes a three-part RS256 token', () => {
    const { privateKey } = generateKeyPairSync('rsa', { modulusLength: 2048 });
    const pem = privateKey.export({ type: 'pkcs8', format: 'pem' });
    const jwt = signJwt({ client_email: 'a@b', private_key: pem }, 1000);
    assert.equal(jwt.split('.').length, 3);
});

test('a failing edit DELETE after an in-review refusal still skips', async () => {
    const calls = [];
    const logs = [];
    const fetchFn = async (url, init) => {
        calls.push(init.method);
        if (init.method === 'DELETE') return { ok: false, status: 503, text: async () => 'unavailable' };
        if (url.includes(':commit')) return { ok: false, status: 400, text: async () => JSON.stringify(inReview) };
        const body = url.includes('/bundles') ? { versionCode: 42 } : { id: 'e1' };
        return { ok: true, status: 200, text: async () => JSON.stringify(body) };
    };
    const result = await uploadInternal({ packageName: 'p', aab: Buffer.from('x'), token: 't', fetchFn, log: (m) => logs.push(m) });
    assert.deepEqual(result, { uploaded: false, reason: 'in-review' });
    assert.ok(calls.includes('DELETE'));
    assert.ok(logs.some((m) => m.includes('warning')));
});

test('getToken returns the access token', async () => {
    const { privateKey } = generateKeyPairSync('rsa', { modulusLength: 2048 });
    const account = { client_email: 'a@b', private_key: privateKey.export({ type: 'pkcs8', format: 'pem' }) };
    const fetchFn = async () => ({ ok: true, status: 200, text: async () => JSON.stringify({ access_token: 'tok' }) });
    assert.equal(await getToken(account, fetchFn), 'tok');
});

test('getToken reports the HTTP status for a non-JSON error body', async () => {
    const { privateKey } = generateKeyPairSync('rsa', { modulusLength: 2048 });
    const account = { client_email: 'a@b', private_key: privateKey.export({ type: 'pkcs8', format: 'pem' }) };
    const fetchFn = async () => ({ ok: false, status: 502, text: async () => '<html>Bad Gateway</html>' });
    await assert.rejects(getToken(account, fetchFn), (err) => err instanceof PlayApiError && err.status === 502);
});

test('findAab returns a plain path and resolves a glob to the .aab', () => {
    const dir = mkdtempSync(join(tmpdir(), 'aab-'));
    writeFileSync(join(dir, 'notes.txt'), 'x');
    writeFileSync(join(dir, 'app.aab'), 'x');
    assert.equal(findAab('some/file.aab'), 'some/file.aab');
    assert.equal(findAab(join(dir, '*.aab')), join(dir, 'app.aab'));
    const empty = mkdtempSync(join(tmpdir(), 'aab-'));
    assert.throws(() => findAab(join(empty, '*.aab')), /no \.aab/);
});

test('both release workflows run play-upload.mjs with their package and never use the r0adkll action', () => {
    const here = dirname(fileURLToPath(import.meta.url));
    const cases = [['release-rtst.yml', 'uk.sirous.readthestupidtext'], ['release-dino.yml', 'uk.sirous.dinoreader']];
    for (const [file, pkg] of cases) {
        const yml = readFileSync(join(here, '..', 'workflows', file), 'utf8');
        assert.ok(yml.includes(`node .github/scripts/play-upload.mjs ${pkg} `), `${file} must call play-upload.mjs for ${pkg}`);
        assert.ok(!/uses:\s*r0adkll\/upload-google-play/.test(yml), `${file} must not use r0adkll/upload-google-play`);
    }
});

test('the skip notice goes to the step summary', () => {
    const file = join(mkdtempSync(join(tmpdir(), 'play-')), 'summary.md');
    writeNotice(SKIP_NOTICE, file);
    assert.match(readFileSync(file, 'utf8'), /Play internal upload skipped: a submission is in review\./);
});
