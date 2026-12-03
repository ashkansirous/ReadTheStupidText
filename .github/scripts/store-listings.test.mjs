import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

import {
  APPS, DINO_WEBSITE_URL, LANGUAGES, languagesFor, buildListings, listingsFolder, findListingKey, mergeListings, parseDino, parseRtst, sectionBody, validateListing, labelValue, websiteFor,
} from './store-listings.mjs';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', '..');

const RTST_TEXT = `# Store listing: French (\`fr\`)

Search terms (Microsoft Store, 7, each <= 30 chars): lecture; tts; pdf
Short description (Play <= 80; first line of the Microsoft description): Courte.

## Long description (Microsoft Store <= 10,000 chars; Google Play <= 4,000)

Longue.

## Google Play only: download note (append to the full description)

Play note.

## Microsoft Store only: download note (append to the full description)

MS note.

## App Store description (<= 4,000)

App Store text.
`;

const DINO_TEXT = `# Store listing: French (\`fr\`), Dino: Kids Books & Stories

Title (<= 30): Dino: Kids Books & Stories
Play short description (<= 80): Courte.
Microsoft search terms (7): a b; c; d

## Description

Via Google Play, un adulte achete. Google Play.
`;

test('labelValue and sectionBody read one line and one section', () => {
  assert.equal(labelValue(RTST_TEXT, 'Short description'), 'Courte.');
  assert.equal(sectionBody(RTST_TEXT, 'Google Play only'), 'Play note.');
  assert.equal(sectionBody(RTST_TEXT, 'Nope'), undefined);
});

test('parseRtst joins short, long and the Microsoft note only', () => {
  const l = parseRtst(RTST_TEXT);
  assert.equal(l.title, 'Read The Stupid Text');
  assert.equal(l.description, 'Courte.\n\nLongue.\n\nMS note.');
  assert.deepEqual(l.keywords, ['lecture', 'tts', 'pdf']);
});

test('parseRtst handles CRLF files', () => {
  assert.equal(parseRtst(RTST_TEXT.replaceAll('\n', '\r\n')).description, 'Courte.\n\nLongue.\n\nMS note.');
});

test('parseDino swaps Google Play for Microsoft Store', () => {
  const l = parseDino(DINO_TEXT);
  assert.equal(l.title, 'Dino: Kids Books & Stories');
  assert.equal(l.shortDescription, 'Courte.');
  assert.equal(l.description, 'Via Microsoft Store, un adulte achete. Microsoft Store.');
  assert.deepEqual(l.keywords, ['a b', 'c', 'd']);
});

test('validateListing reports missing fields and limits', () => {
  assert.deepEqual(validateListing(parseDino('# nothing')), ['missing title', 'missing shortDescription', 'missing description', 'missing keywords']);
  const ok = parseDino(DINO_TEXT);
  assert.deepEqual(validateListing(ok), []);
  assert.match(validateListing({ ...ok, keywords: Array(8).fill('x') }).join(), /8 search terms/);
  assert.match(validateListing({ ...ok, keywords: ['x'.repeat(31)] }).join(), /31 chars/);
  assert.match(validateListing({ ...ok, description: 'x'.repeat(10001) }).join(), /description is 10001/);
});

test('buildListings maps each language to its Partner Center code and names every problem', () => {
  const { listings, errors } = buildListings(APPS.dino, (stem) => (stem === 'zh' ? DINO_TEXT : stem === 'fr' ? '# empty' : undefined));
  assert.deepEqual(Object.keys(listings), ['zh-cn']);
  assert.equal(listings['zh-cn'].baseListing.title, 'Dino: Kids Books & Stories');
  assert.ok(errors.includes('ar: file not found'));
  assert.ok(errors.includes('fr: missing title'));
});

const SUBMISSION = {
  Pricing: { PriceId: 'Free', Other: 1 },
  ApplicationPackages: [{ FileName: 'a.msixbundle' }],
  Listings: {
    'en-us': { BaseListing: { Title: 'Keep', Images: [{ A: 1 }], Features: ['f'] } },
    'fr': { BaseListing: { Title: 'old', ReleaseNotes: 'notes' } },
  },
};

test('mergeListings changes only the four fields of built languages', () => {
  const built = { fr: { baseListing: { title: 'T', shortDescription: 'S', description: 'D', keywords: ['k'] } }, da: { baseListing: { title: 'T2', shortDescription: 'S2', description: 'D2', keywords: ['k2'] } } };
  const { submission: out, warnings } = mergeListings(SUBMISSION, built);
  assert.deepEqual(warnings, []);
  assert.deepEqual(out.Pricing, SUBMISSION.Pricing);
  assert.deepEqual(out.ApplicationPackages, SUBMISSION.ApplicationPackages);
  assert.deepEqual(out.Listings['en-us'], SUBMISSION.Listings['en-us']);
  assert.deepEqual(out.Listings.fr.BaseListing, { Title: 'T', ReleaseNotes: 'notes', ShortDescription: 'S', Description: 'D', Keywords: ['k'] });
  assert.equal(out.Listings.da.BaseListing.Title, 'T2');
  assert.equal(SUBMISSION.Listings.fr.BaseListing.Title, 'old');
  assert.deepEqual(out.Listings.da.BaseListing.Images, [{ A: 1 }]);
});

test('mergeListings sets the website on every listing when one is given, and never otherwise', () => {
  const built = { fr: { baseListing: { title: 'T', shortDescription: 'S', description: 'D', keywords: ['k'] } } };
  const { submission: out } = mergeListings(SUBMISSION, built, DINO_WEBSITE_URL);
  assert.equal(out.Listings['en-us'].BaseListing.WebsiteUrl, 'https://elinsoft.co.uk/dino');
  assert.equal(out.Listings.fr.BaseListing.WebsiteUrl, 'https://elinsoft.co.uk/dino');
  assert.equal(out.Listings['en-us'].BaseListing.Title, 'Keep');
  const { submission: none } = mergeListings(SUBMISSION, built);
  assert.equal(none.Listings.fr.BaseListing.WebsiteUrl, undefined);
});

test('mergeListings skips null listings and listings without a BaseListing when setting the website', () => {
  const sub = { Pricing: { PriceId: 'Free' }, Listings: { ar: null, de: { Other: 1 }, 'en-us': { BaseListing: { Title: 'Keep' } } } };
  const { submission: out } = mergeListings(sub, {}, DINO_WEBSITE_URL);
  assert.equal(out.Listings.ar, null);
  assert.deepEqual(out.Listings.de, { Other: 1 });
  assert.equal(out.Listings['en-us'].BaseListing.WebsiteUrl, DINO_WEBSITE_URL);
});

test('mergeListings sets the website with camelCase keys', () => {
  const sub = { pricing: { priceId: 'Free' }, listings: { 'en-us': { baseListing: { title: 'Keep', websiteUrl: 'old' } } } };
  const { submission: out } = mergeListings(sub, {}, DINO_WEBSITE_URL);
  assert.equal(out.listings['en-us'].baseListing.websiteUrl, DINO_WEBSITE_URL);
  assert.equal(out.listings['en-us'].baseListing.WebsiteUrl, undefined);
});

test('only Dino gets a website; RTST gets none', () => {
  assert.equal(websiteFor(APPS.dino), DINO_WEBSITE_URL);
  assert.equal(websiteFor(APPS.rtst), undefined);
  const { submission: out } = mergeListings(SUBMISSION, {}, websiteFor(APPS.rtst));
  assert.deepEqual(out.Listings, SUBMISSION.Listings);
});

test('Brazilian Portuguese goes to pt-br', () => {
  assert.equal(LANGUAGES.pt, 'pt-br');
});

test('findListingKey matches case-insensitively and by language', () => {
  assert.equal(findListingKey(['en-us', 'fr-FR'], 'fr'), 'fr-FR');
  assert.equal(findListingKey(['FR'], 'fr'), 'FR');
  assert.equal(findListingKey(['fr-ca', 'fr-fr'], 'fr'), 'fr-fr');
  assert.equal(findListingKey(['pt-br', 'pt-pt'], 'pt-br'), 'pt-br');
  assert.equal(findListingKey(['en-us', 'pt-pt'], 'pt-br'), undefined);
  assert.equal(findListingKey(['en-us'], 'pt-br'), undefined);
  assert.equal(findListingKey(['fr-ca', 'fr-be'], 'fr'), undefined);
  assert.equal(findListingKey(['pt'], 'pt-br'), 'pt');
  assert.equal(findListingKey(['zh-Hans'], 'zh-cn'), 'zh-Hans');
});

test('mergeListings updates an existing regional key instead of adding a bare one', () => {
  const sub = { Pricing: { PriceId: 'Free' }, Listings: { 'en-us': { BaseListing: { Images: [1] } }, 'fr-fr': { BaseListing: { Title: 'old', Images: [2] } } } };
  const built = { fr: { baseListing: { title: 'T', shortDescription: 'S', description: 'D', keywords: ['k'] } } };
  const { submission: out } = mergeListings(sub, built);
  assert.deepEqual(Object.keys(out.Listings), ['en-us', 'fr-fr']);
  assert.equal(out.Listings['fr-fr'].BaseListing.Title, 'T');
  assert.deepEqual(out.Listings['fr-fr'].BaseListing.Images, [2]);
});

test('mergeListings skips a new language with a warning when there are no English images to copy', () => {
  const sub = { Pricing: { PriceId: 'Free' }, Listings: { 'en-us': { BaseListing: { Title: 'x' } } } };
  const built = { fr: { baseListing: { title: 'T', shortDescription: 'S', description: 'D', keywords: ['k'] } } };
  const { submission: out, warnings } = mergeListings(sub, built);
  assert.equal(out.Listings.fr, undefined);
  assert.equal(warnings.length, 1);
});

test('validateListing rejects an over-limit text so the pre-publish check can fail the job', () => {
  const ok = { title: 't', shortDescription: 's', description: 'd', keywords: ['k'] };
  assert.deepEqual(validateListing(ok), []);
  assert.equal(validateListing({ ...ok, keywords: Array(8).fill('k') }).length, 1);
});

test('mergeListings matches existing casing and refuses a submission without a price', () => {
  const built = { fr: { baseListing: { title: 'T', shortDescription: 'S', description: 'D', keywords: ['k'] } } };
  const camel = { pricing: { priceId: 'Tier2' }, listings: { fr: { baseListing: { title: 'old' } } } };
  const out = mergeListings(camel, built).submission;
  assert.equal(out.listings.fr.baseListing.title, 'T');
  assert.equal(out.listings.fr.baseListing.keywords[0], 'k');
  assert.throws(() => mergeListings({ Listings: {} }, built), /PriceId/);
  assert.throws(() => mergeListings({ Pricing: { PriceId: '' } }, built), /PriceId/);
});

for (const app of Object.values(APPS)) {
  test(`the committed ${app} listing files build all ${Object.keys(languagesFor(app)).length} languages within the limits`, () => {
    const folder = listingsFolder(ROOT, app);
    const { listings, errors } = buildListings(app, (stem) => readFileSync(join(folder, `${stem}.md`), 'utf8'));
    assert.deepEqual(errors, []);
    assert.equal(Object.keys(listings).length, Object.keys(languagesFor(app)).length);
  });
}

test('German is built for RTST only, never for Dino (Slice 193)', () => {
  assert.equal(languagesFor(APPS.rtst).de, 'de');
  assert.equal(languagesFor(APPS.dino).de, undefined);
});

test('English is built for RTST only, never for Dino (Slice 291 item 3)', () => {
  assert.equal(languagesFor(APPS.rtst).en, 'en');
  assert.equal(languagesFor(APPS.dino).en, undefined);
});

test('the committed RTST English listing parses from its sectioned layout within the limits (Slice 291 item 3)', () => {
  const l = parseRtst(readFileSync(join(listingsFolder(ROOT, APPS.rtst), 'en.md'), 'utf8'));
  assert.deepEqual(validateListing(l), []);
  assert.equal(l.keywords.length, 7);
  assert.equal(l.shortDescription, 'Natural voices read any text aloud, offline, in 15 languages, at 0.5x to 2x.');
  assert.ok(l.description.startsWith(`${l.shortDescription}\n\n`));
  assert.ok(l.description.includes('usage counts'), 'carries the corrected usage-counts bullet');
  assert.ok(!l.description.includes('No account and no analytics'));
  assert.ok(l.description.includes('built-in Windows voice') && !l.description.includes('Google Play'));
});

test('an RTST en build replaces en-us, and the only en-us among several English listings (Slice 291 item 3)', () => {
  const sub = { Pricing: { PriceId: 'Free' }, Listings: { 'en-us': { BaseListing: { Title: 'old', Images: [1] } }, 'en-gb': { BaseListing: { Title: 'brit' } } } };
  const built = { en: { baseListing: { title: 'T', shortDescription: 'S', description: 'D', keywords: ['k'] } } };
  const { submission: out, warnings } = mergeListings(sub, built);
  assert.equal(out.Listings['en-us'].BaseListing.Title, 'T');
  assert.equal(out.Listings['en-gb'].BaseListing.Title, 'brit');
  assert.deepEqual(warnings, ['en: written to en-us; left as is: en-gb']);
  assert.equal(findListingKey(['en-gb', 'en'], 'en'), 'en');
});

test('an RTST en build with only en-gb writes nothing English and warns once naming it (Slice 291 item 3)', () => {
  const sub = { Pricing: { PriceId: 'Free' }, Listings: { 'en-gb': { BaseListing: { Title: 'brit', Images: [1] } } } };
  const built = { en: { baseListing: { title: 'T', shortDescription: 'S', description: 'D', keywords: ['k'] } } };
  const { submission: out, warnings } = mergeListings(sub, built);
  assert.deepEqual(out.Listings, sub.Listings);
  assert.deepEqual(warnings, ['en: no en-us or en listing; skipped (English listings found: en-gb)']);
  assert.equal(findListingKey(['en-au', 'en-gb'], 'en'), undefined);
});

test('a new ja listing still gets the images of en-gb when it is the only English listing (Slice 291 review)', () => {
  const sub = { Pricing: { PriceId: 'Free' }, Listings: { 'en-gb': { BaseListing: { Title: 'brit', Images: [1] } } } };
  const built = { ja: { baseListing: { title: 'T', shortDescription: 'S', description: 'D', keywords: ['k'] } } };
  const { submission: out } = mergeListings(sub, built);
  assert.deepEqual(out.Listings.ja.BaseListing.Images, [1]);
  assert.equal(out.Listings.ja.BaseListing.Title, 'T');
});

test('an RTST en build with no English listing writes nothing and warns (Slice 291 item 3)', () => {
  const sub = { Pricing: { PriceId: 'Free' }, Listings: { 'fr-fr': { BaseListing: { Title: 'x' } } } };
  const built = { en: { baseListing: { title: 'T', shortDescription: 'S', description: 'D', keywords: ['k'] } } };
  const { submission: out, warnings } = mergeListings(sub, built);
  assert.deepEqual(Object.keys(out.Listings), ['fr-fr']);
  assert.deepEqual(warnings, ['en: no en-us or en listing; skipped (English listings found: none)']);
});

test('the committed RTST German listing parses from its sectioned layout within the limits (Slice 193)', () => {
  const l = parseRtst(readFileSync(join(listingsFolder(ROOT, APPS.rtst), 'de.md'), 'utf8'));
  assert.deepEqual(validateListing(l), []);
  assert.equal(l.title, 'Read The Stupid Text');
  assert.equal(l.keywords.length, 7);
  assert.ok(l.keywords.every((k) => k.length > 0 && !k.includes('(')), 'keywords are plain terms');
  assert.ok(l.shortDescription.length > 0 && !l.shortDescription.includes('\n'));
  assert.ok(l.description.startsWith(`${l.shortDescription}\n\n`), 'description starts with the short text');
  assert.ok(l.description.includes('Microsoft Store') || l.description.includes('Windows'), 'has the Microsoft download note');
  assert.ok(!l.description.includes('Google Play'));
});

test('sectioned search terms accept numbered, parenthesis and bullet lists and drop a trailing note', () => {
  const doc = (terms) => `## Search terms\n\n${terms}\n`;
  assert.deepEqual(parseRtst(doc('1) a\n2) b')).keywords, ['a', 'b']);
  assert.deepEqual(parseRtst(doc('- a\n* b')).keywords, ['a', 'b']);
  assert.deepEqual(parseRtst(doc('1. a (main term)')).keywords, ['a']);
});

test('the sectioned layout reports missing search terms', () => {
  const l = parseRtst('## Short description (x)\n\nKurz\n\n## Long description\n\nL\n\n## Microsoft Store only: n\n\nN\n');
  assert.deepEqual(validateListing(l), ['missing keywords']);
});

test('no committed Dino Microsoft Store description still names Google Play, in any language (Slice 377 item 2)', () => {
  const folder = listingsFolder(ROOT, APPS.dino);
  const { listings } = buildListings(APPS.dino, (stem) => readFileSync(join(folder, `${stem}.md`), 'utf8'));
  for (const [code, entry] of Object.entries(listings)) {
    assert.ok(!entry.baseListing.description.includes('Google Play'), `${code} still names Google Play`);
    assert.ok(entry.baseListing.description.includes('Microsoft Store'), `${code} never names the Microsoft Store`);
  }
});

test('a pt-br build does not overwrite an existing pt-pt listing', () => {
  const sub = { Pricing: { PriceId: 'Free' }, Listings: { 'en-us': { BaseListing: { Images: [1] } }, 'pt-pt': { BaseListing: { Title: 'europeu' } } } };
  const built = { 'pt-br': { baseListing: { title: 'T', shortDescription: 'S', description: 'D', keywords: ['k'] } } };
  const out = mergeListings(sub, built).submission;
  assert.equal(out.Listings['pt-pt'].BaseListing.Title, 'europeu');
  assert.equal(out.Listings['pt-br'].BaseListing.Title, 'T');
});
