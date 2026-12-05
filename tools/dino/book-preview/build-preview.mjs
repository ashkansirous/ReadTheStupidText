// Slice 496: builds the live preview page folder of one Dino book (index.html + data.json + pics/), ready for the Artifact tool.
//   node tools/dino/book-preview/build-preview.mjs --stem <stem> --out <folder> [--work <working folder>] [--book <content/dino/stem>]
//        [--log <picture-log.jsonl>] [--title <text>]
// Defaults: the book and log of the checkout this script lives in; --work is the book's drawing folder (small copies live there).
// Pictures are copied under a content-hash name, so a rebuild leaves unchanged ones alone and prints only the new ones
// (`changedPictures`): the republish uploads index.html, data.json and those. Prints one JSON line. Exit 1 when the book has no story.md.
// changedPictures = pictures the page names that published.json does not list yet. published.json is written only by
//   node tools/dino/book-preview/build-preview.mjs --mark-published <folder> --pictures <changedPictures joined by commas>
// (exactly the list the build printed and the publish sent; nothing else is marked) which the caller runs AFTER the Artifact publish succeeded; a failed publish leaves it alone, so the next build lists them again.
// One writer at a time per book: build, publish and --mark-published run under `gemini-lock.ps1 Take <owner> -Lock <stem>-preview` (its own lock, not the Chrome/clipboard/Downloads one).
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { buildPages, parseLog, summarize, COVER, BACK_COVER } from './model.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const REPO = path.resolve(HERE, '..', '..', '..');
const DATA_FILE = 'data.json';
const PAGE_FILE = 'index.html';
const PUBLISHED_FILE = 'published.json';
const INITIAL_MARK = '/*INITIAL_DATA*/null';
const TITLE_MARK = '<!--TITLE-->';
const PICS_DIR = 'pics';
const SMALL_SUFFIX = '.small.jpg';
const HASH_LENGTH = 12;

const hashOf = bytes => crypto.createHash('sha1').update(bytes).digest('hex').slice(0, HASH_LENGTH);
const exists = file => { try { return fs.statSync(file).isFile(); } catch { return false; } };
const smallOf = file => file.replace(/\.(jpe?g|png)$/i, SMALL_SUFFIX);

function readJson(file, fallback) {
  try { return JSON.parse(fs.readFileSync(file, 'utf8')); } catch { return fallback; }
}

function newestOf(files) {
  const found = files.filter(exists).map(file => ({ file, time: fs.statSync(file).mtimeMs }));
  return found.length ? found.sort((a, b) => b.time - a.time)[0].file : '';
}

function workFolders(workDir) {
  if (!workDir || !fs.existsSync(workDir)) return [];
  return [workDir, ...fs.readdirSync(workDir, { withFileTypes: true }).filter(e => e.isDirectory() && e.name !== 'previous').map(e => path.join(workDir, e.name))];
}

function workCandidates(workDir, name) {
  return workFolders(workDir).flatMap(folder => [`${name}${SMALL_SUFFIX}`, `cand-${name}${SMALL_SUFFIX}`].map(file => path.join(folder, file)));
}

// `kept` is logged relative to the saved picture's folder (`tries/<page>-try<n>.jpg`; an older log holds an absolute path), so it is
// looked up beside the recorded `file`, then in the working folder and its sub-folders; the first one that exists wins.
function keptPaths(entry, workDir) {
  const kept = entry.kept;
  if (!kept) return [];
  if (path.isAbsolute(kept)) return [kept];
  const folders = [entry.file ? path.dirname(entry.file) : '', ...workFolders(workDir)].filter(Boolean);
  return [folders.map(folder => path.join(folder, kept)).find(file => exists(file) || exists(smallOf(file))) || path.join(workDir || '.', kept)];
}

function bookPicture(bookDir, id) {
  const file = id === COVER || id === BACK_COVER ? `${id}.jpg` : path.join('pictures', `${id}.jpg`);
  return path.join(bookDir, file);
}

// A try's own copy (`kept`, made by picture-log.ps1 when the try was saved) first; then the shared saved path, but only for the
// newest try that used it (an older try's `file` now holds a later try's picture). A try with a picture of its own never falls back
// to another try's; the page's current picture, when its own file is gone (a passed picture is renamed to <page>.jpg), falls back
// to the newest small copy in the working folder, then the book's installed picture.
export function findPictureFile({ id, entry, strict, workDir, bookDir }) {
  const recorded = entry ? [...keptPaths(entry, workDir), entry.fileReused ? '' : entry.file].filter(Boolean) : [];
  const own = recorded.flatMap(file => [smallOf(file), file]).find(exists);
  if (own) return own;
  // An earlier try (strict) whose own copy is gone shows no picture: never another try's copy under this try's status.
  // The page's current picture falls through to the working folder and the book when its own file is gone.
  if (strict) return '';
  return newestOf(workCandidates(workDir, id)) || (exists(bookPicture(bookDir, id)) ? bookPicture(bookDir, id) : '');
}

function writeAtomic(file, content) {
  const temp = `${file}.${process.pid}.tmp`;
  fs.writeFileSync(temp, content);
  fs.renameSync(temp, file);
}

function publishPicture(file, outDir, used) {
  const bytes = fs.readFileSync(file);
  const hashed = `${hashOf(bytes)}.jpg`;
  const target = path.join(outDir, PICS_DIR, hashed);
  if (!exists(target)) { fs.mkdirSync(path.dirname(target), { recursive: true }); writeAtomic(target, bytes); }
  used.add(`${PICS_DIR}/${hashed}`);
  return { name: `${PICS_DIR}/${hashed}`, source: hashed };
}

// What the Artifact already holds: written only by markPublished, after the caller's publish succeeded.
const publishedPictures = outDir => new Set(readJson(path.join(outDir, PUBLISHED_FILE), { pictures: [] }).pictures);

// Records exactly the pictures the publish sent (the `changedPictures` the build printed). Call it only after the Artifact publish
// returned success. A name that is not a picture file of this folder is refused, so a typo or another folder's list marks nothing.
export function markPublished(outDir, pictures) {
  if (!Array.isArray(pictures)) throw new Error('pass the pictures the publish sent (--pictures <name>,<name>)');
  const names = new Set(publishedPictures(outDir));
  for (const name of pictures) {
    if (!exists(path.join(outDir, name)) || path.posix.dirname(name) !== PICS_DIR) throw new Error(`${name} is not a picture of ${outDir}`);
    names.add(name);
  }
  writeAtomic(path.join(outDir, PUBLISHED_FILE), JSON.stringify({ pictures: [...names].sort() }));
  return { published: names.size };
}

export function buildPreview({ stem, bookDir, workDir, logFile, outDir, title }) {
  const storyFile = path.join(bookDir, 'story.md');
  if (!exists(storyFile)) throw new Error(`no story.md in ${bookDir}`);
  const translations = readJson(path.join(bookDir, 'translations', 'fa.json'), {});
  const logRows = exists(logFile) ? parseLog(fs.readFileSync(logFile, 'utf8')) : [];
  const used = new Set();
  const pictureFor = (id, entry, strict = false) => {
    const file = findPictureFile({ id, entry, strict, workDir, bookDir });
    return file ? publishPicture(file, outDir, used) : null;
  };
  const pages = buildPages({ storyText: fs.readFileSync(storyFile, 'utf8'), translations, logRows, pictureFor });
  const version = hashOf(Buffer.from(JSON.stringify(pages)));
  const data = { stem, title: title || stem, version, built: new Date().toISOString(), summary: summarize(pages), pages };
  fs.mkdirSync(outDir, { recursive: true });
  const template = fs.readFileSync(path.join(HERE, 'template.html'), 'utf8');
  const inline = JSON.stringify(data).replace(/</g, '\\u003c');
  // Function replacers: a string replacement would read $&, $' and $` in the story text or a reason as patterns.
  const page = template.replaceAll(INITIAL_MARK, () => inline).replaceAll(TITLE_MARK, () => escapeHtml(data.title));
  writeAtomic(path.join(outDir, DATA_FILE), JSON.stringify(data));
  writeAtomic(path.join(outDir, PAGE_FILE), page);
  const published = publishedPictures(outDir);
  const changed = [...used].filter(name => !published.has(name)).sort();
  return { out: outDir, version, summary: data.summary, changedPictures: changed, files: [PAGE_FILE, DATA_FILE, ...changed] };
}

const escapeHtml = text => text.replace(/[&<>"']/g, ch => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[ch]);

function parseArgs(argv) {
  const args = {};
  for (let i = 0; i < argv.length; i += 2) args[argv[i].replace(/^--/, '')] = argv[i + 1];
  return args;
}

function runMarkPublished(out, pictures) {
  try { console.log(JSON.stringify(markPublished(path.resolve(out), pictures === undefined ? undefined : pictures.split(',').filter(Boolean)))); } catch (error) { console.error(`build-preview: ${error.message}`); process.exit(1); }
}

function main() {
  const args = parseArgs(process.argv.slice(2));
  if (args['mark-published']) return runMarkPublished(args['mark-published'], args.pictures);
  if (!args.stem || !args.out) { console.error('usage: build-preview.mjs --stem <stem> --out <folder> [--work <folder>] [--book <folder>] [--log <file>] [--title <text>]'); process.exit(1); }
  const bookDir = path.resolve(args.book || path.join(REPO, 'content', 'dino', args.stem));
  const logFile = path.resolve(args.log || path.join(REPO, 'docs', 'books', args.stem, 'picture-log.jsonl'));
  try {
    const result = buildPreview({ stem: args.stem, bookDir, workDir: args.work ? path.resolve(args.work) : '', logFile, outDir: path.resolve(args.out), title: args.title });
    console.log(JSON.stringify(result));
  } catch (error) { console.error(`build-preview: ${error.message}`); process.exit(1); }
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main();
