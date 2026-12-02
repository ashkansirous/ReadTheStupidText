// Slice 498: makes every copy of the Dino app icon from the one source picture, src/Dino/Branding/dino-icon-full.png
// (1254 x 1254, no transparency), and the hand-traced outline tools/dino/icon/dino-mask.svg. Run from the repo root:
//   node tools/dino/icon/make-icons.mjs [--sheet <contact-sheet.png>]
// Every output is listed in tools/dino/icon/README.md and in the manifest tools/dino/icon/icon-files.json (written here, read by
// DinoIconFilesTests). A file is rewritten only when its bytes change, so a second run changes nothing.
// `sharp` is not a dependency of this repo: `npm ci` installs it because wrangler's miniflare depends on it and npm hoists it to
// node_modules/sharp (same note as tools/dino/sonos-art/make-art.mjs).
import { mkdir, readFile, writeFile } from "node:fs/promises";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import sharp from "sharp";

const ROOT = join(dirname(fileURLToPath(import.meta.url)), "..", "..", "..");
const SOURCE = "src/Dino/Branding/dino-icon-full.png";
const MASK = "tools/dino/icon/dino-mask.svg";
const MANIFEST = "tools/dino/icon/icon-files.json";
const APP = "src/Dino/DinoReader.App";
const SIDE = 1254;

const MASK_SOFTEN = 2.5; // blur, then threshold: shrinks the traced outline by about 3 px so no moon-coloured fringe is left
const MASK_THRESHOLD = 225;
const MASK_EDGE = 1;
const SPLASH_BACKGROUND = "#FFD9BF"; // Package.appxmanifest tile and splash BackgroundColor
const ROUND_CORNER = 0.2; // site and promo copies: corner radius as a fraction of the side

const ADAPTIVE_DP = 108;
const SAFE_RADIUS_DP = 32; // the safe zone is a 66 dp circle (radius 33); one dp of margin
const LEGACY_VISIBLE_DP = 72;
const LEGACY_CORNER = 0.18;
const MONO_LIGHT_FROM = 120;
const MONO_LIGHT_SPAN = 110;
const MONO_LIGHT_ALPHA = 0.4;
const IOS_SIDE = 1024;
const IOS_DARK_FILL = 0.8; // the cut-out's width as a fraction of the 1024 canvas
const UNPLATED_FILL = 0.92;
const WIDE_FILL = 0.8; // the cut-out's height as a fraction of the tile height
const SPLASH_FILL = 0.7;
const PROMO_SIDE = 384;
const SITE_SIDE = 192;

const ANDROID_DENSITIES = [["mdpi", 48, 108], ["hdpi", 72, 162], ["xhdpi", 96, 216], ["xxhdpi", 144, 324], ["xxxhdpi", 192, 432]];
const SQUARE_TILES = [["Square44x44Logo", 44], ["Square71x71Logo", 71], ["Square150x150Logo", 150], ["Square310x310Logo", 310], ["StoreLogo", 50]];
const WIDE_TILES = [["Wide310x150Logo", 310, 150, WIDE_FILL], ["SplashScreen", 620, 300, SPLASH_FILL]];
const WINDOWS_SCALES = [100, 125, 150, 200, 400];
const UNPLATED_SIZES = [16, 24, 32, 48, 256];
const PROMO_COPIES = [
  "tools/dino/promo/store/assets/images/dino-icon.png",
  "tools/dino/promo/linkedin/a-deleted-feature/assets/images/dino-icon.png",
  "tools/dino/promo/linkedin/b-bedtime/assets/images/dino-icon.png",
  "tools/dino/promo/linkedin/c-five-weeks/assets/images/dino-icon.png",
];

// Lossless and as small as sharp makes it. `effort` is left out on purpose: in sharp it switches on palette quantising, which is lossy.
const PNG = { compressionLevel: 9, adaptiveFiltering: true };
const WAIT_SIDE = 512; // dino_wait.png is drawn at 84 dp BaseSize = 336 px at xxxhdpi, so 512 stays sharp
const clear = { r: 0, g: 0, b: 0, alpha: 0 };
const scaled = (base, percent) => Math.round((base * percent) / 100);

async function loadCutout() {
  const rgb = await sharp(join(ROOT, SOURCE)).removeAlpha().toBuffer();
  const mask = await sharp(join(ROOT, MASK)).resize(SIDE, SIDE).removeAlpha().extractChannel(0)
    .blur(MASK_SOFTEN).threshold(MASK_THRESHOLD).blur(MASK_EDGE).toBuffer();
  const cut = await sharp(rgb).joinChannel(mask).png(PNG).toBuffer();
  const box = await measure(mask);
  const trimmed = await sharp(cut).extract(box.region).png(PNG).toBuffer();
  return { rgb, trimmed, width: box.region.width, height: box.region.height, circle: { x: box.circle.x - box.region.left, y: box.circle.y - box.region.top, r: box.circle.r } };
}

// The bounding box of the cut-out and its smallest enclosing circle (Badoiu-Clarkson, a fixed number of steps, so it is repeatable).
async function measure(maskPng) {
  const { data, info } = await sharp(maskPng).raw().toBuffer({ resolveWithObject: true });
  const points = [];
  let left = SIDE, top = SIDE, right = 0, bottom = 0;
  for (let y = 0; y < info.height; y++) {
    for (let x = 0; x < info.width; x++) {
      if (data[y * info.width * info.channels + x * info.channels] <= 127) continue;
      left = Math.min(left, x); right = Math.max(right, x); top = Math.min(top, y); bottom = Math.max(bottom, y);
      if (x % 4 === 0 && y % 4 === 0) points.push([x, y]);
    }
  }
  let cx = (left + right) / 2, cy = (top + bottom) / 2;
  for (let i = 1; i <= 3000; i++) {
    let far = points[0], best = -1;
    for (const p of points) { const d = (p[0] - cx) ** 2 + (p[1] - cy) ** 2; if (d > best) { best = d; far = p; } }
    cx += (far[0] - cx) / (i + 1); cy += (far[1] - cy) / (i + 1);
  }
  const r = Math.sqrt(Math.max(...points.map((p) => (p[0] - cx) ** 2 + (p[1] - cy) ** 2)));
  return { region: { left, top, width: right - left + 1, height: bottom - top + 1 }, circle: { x: cx, y: cy, r } };
}

// The cut-out scaled by `scale`, with the point (ax, ay) of the cut-out put at (px, py) of a transparent w x h canvas.
async function place(art, w, h, scale, ax, ay, px, py) {
  const piece = await sharp(art.trimmed).resize(Math.round(art.width * scale), Math.round(art.height * scale)).png(PNG).toBuffer();
  return sharp({ create: { width: w, height: h, channels: 4, background: clear } })
    .composite([{ input: piece, left: Math.round(px - ax * scale), top: Math.round(py - ay * scale) }]).png(PNG).toBuffer();
}

const centred = (art, w, h, scale) => place(art, w, h, scale, art.width / 2, art.height / 2, w / 2, h / 2);

async function fitted(art, w, h, boxW, boxH) {
  return centred(art, w, h, Math.min(boxW / art.width, boxH / art.height));
}

function starPoints(cx, cy, r) {
  const pts = [];
  for (let i = 0; i < 10; i++) {
    const a = (Math.PI / 5) * i - Math.PI / 2, d = i % 2 === 0 ? r : r * 0.45;
    pts.push(`${(cx + d * Math.cos(a)).toFixed(2)},${(cy + d * Math.sin(a)).toFixed(2)}`);
  }
  return pts.join(" ");
}

// The adaptive icon's background: a night sky that is purple on the left and teal on the right, the moon, a few stars, a cloud bank.
function skySvg(size) {
  const stars = [[20, 28, 4.5], [89, 22, 4], [13, 62, 3.2], [95, 66, 3.6], [74, 12, 2.6]]
    .map(([x, y, r]) => `<polygon points="${starPoints(x, y, r)}" fill="#FFE9A8"/>`).join("");
  const clouds = [[10, 98, 12], [32, 101, 13], [56, 99, 12], [80, 101, 13], [102, 98, 12]]
    .map(([x, y, r]) => `<circle cx="${x}" cy="${y}" r="${r}" fill="#CFC8F4"/>`).join("")
    + [[22, 106, 12], [48, 107, 13], [72, 106, 12], [96, 107, 13]].map(([x, y, r]) => `<circle cx="${x}" cy="${y}" r="${r}" fill="#EEEAFB"/>`).join("");
  return Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 ${ADAPTIVE_DP} ${ADAPTIVE_DP}">
<defs><linearGradient id="sky" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#4A3E9E"/><stop offset="1" stop-color="#2A9AA8"/></linearGradient>
<radialGradient id="moon" cx="0.4" cy="0.38" r="0.7"><stop offset="0" stop-color="#FFF8D8"/><stop offset="1" stop-color="#F5E1A0"/></radialGradient></defs>
<rect width="108" height="108" fill="url(#sky)"/>${stars}<circle cx="54" cy="50" r="36" fill="#FFF1B8" fill-opacity="0.12"/><circle cx="54" cy="50" r="28" fill="url(#moon)"/>${clouds}</svg>`);
}

async function monochrome(layerPng) {
  const { data, info } = await sharp(layerPng).raw().toBuffer({ resolveWithObject: true });
  const out = Buffer.alloc(data.length);
  for (let i = 0; i < data.length; i += 4) {
    const luma = 0.299 * data[i] + 0.587 * data[i + 1] + 0.114 * data[i + 2];
    const light = Math.min(1, Math.max(0, (luma - MONO_LIGHT_FROM) / MONO_LIGHT_SPAN));
    out[i + 3] = Math.round(data[i + 3] * (1 - (1 - MONO_LIGHT_ALPHA) * light));
  }
  return sharp(out, { raw: { width: info.width, height: info.height, channels: 4 } }).png(PNG).toBuffer();
}

function roundedMask(size, fraction) {
  const r = size * fraction;
  return Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}"><rect width="${size}" height="${size}" rx="${r}" ry="${r}" fill="#fff"/></svg>`);
}

const clip = (input, mask) => sharp(input).ensureAlpha().composite([{ input: mask, blend: "dest-in" }]).png(PNG).toBuffer();

async function androidLayers(art, out) {
  const base = `${APP}/Platforms/Android/Resources`;
  for (const [density, legacy, canvas] of ANDROID_DENSITIES) {
    const scale = (canvas / ADAPTIVE_DP) * SAFE_RADIUS_DP / art.circle.r;
    const fg = await place(art, canvas, canvas, scale, art.circle.x, art.circle.y, canvas / 2, canvas / 2);
    out.set(`${base}/mipmap-${density}/ic_launcher_foreground.png`, fg);
    out.set(`${base}/mipmap-${density}/ic_launcher_background.png`, await sharp(skySvg(canvas)).png(PNG).toBuffer());
    out.set(`${base}/mipmap-${density}/ic_launcher_monochrome.png`, await monochrome(fg));
    const wide = Math.round(legacy * ADAPTIVE_DP / LEGACY_VISIBLE_DP);
    const wideFg = await place(art, wide, wide, (wide / ADAPTIVE_DP) * SAFE_RADIUS_DP / art.circle.r, art.circle.x, art.circle.y, wide / 2, wide / 2);
    const full = await sharp(await sharp(skySvg(wide)).png(PNG).toBuffer()).composite([{ input: wideFg }]).png(PNG).toBuffer();
    const flat = await sharp(full).extract({ left: (wide - legacy) / 2, top: (wide - legacy) / 2, width: legacy, height: legacy }).png(PNG).toBuffer();
    out.set(`${base}/mipmap-${density}/ic_launcher.png`, await clip(flat, roundedMask(legacy, LEGACY_CORNER)));
    out.set(`${base}/mipmap-${density}/ic_launcher_round.png`, await clip(flat, roundedMask(legacy, 0.5)));
  }
}

async function iosIcons(art, out) {
  const base = `${APP}/Platforms/iOS/Resources/Assets.xcassets/AppIcon.appiconset`;
  out.set(`${base}/AppIcon-1024-light.png`, await sharp(art.rgb).resize(IOS_SIDE, IOS_SIDE).removeAlpha().png(PNG).toBuffer());
  const dark = await fitted(art, IOS_SIDE, IOS_SIDE, IOS_SIDE * IOS_DARK_FILL, IOS_SIDE * IOS_DARK_FILL);
  out.set(`${base}/AppIcon-1024-dark.png`, dark);
  out.set(`${base}/AppIcon-1024-tinted.png`, await sharp(dark).flatten({ background: "#000000" }).greyscale().removeAlpha().png(PNG).toBuffer());
}

async function windowsAssets(art, out) {
  const base = `${APP}/Platforms/Windows/Assets`;
  for (const percent of WINDOWS_SCALES) {
    for (const [name, size] of SQUARE_TILES) {
      const side = scaled(size, percent);
      out.set(`${base}/${name}.scale-${percent}.png`, await sharp(art.rgb).resize(side, side).removeAlpha().png(PNG).toBuffer());
    }
    for (const [name, w, h, fill] of WIDE_TILES) {
      const [tw, th] = [scaled(w, percent), scaled(h, percent)];
      const piece = await fitted(art, tw, th, tw, th * fill);
      out.set(`${base}/${name}.scale-${percent}.png`, await sharp({ create: { width: tw, height: th, channels: 3, background: SPLASH_BACKGROUND } }).composite([{ input: piece }]).png(PNG).toBuffer());
    }
  }
  for (const size of UNPLATED_SIZES) {
    out.set(`${base}/Square44x44Logo.targetsize-${size}_altform-unplated.png`, await fitted(art, size, size, size * UNPLATED_FILL, size * UNPLATED_FILL));
  }
}

async function pictures(art, out) {
  out.set(`${APP}/Resources/Images/dino_icon.png`, await sharp(art.rgb).resize(512, 512).removeAlpha().png(PNG).toBuffer());
  out.set(`${APP}/Resources/Images/dino_wait.png`, await sharp(art.rgb).resize(WAIT_SIDE, WAIT_SIDE).removeAlpha().png(PNG).toBuffer());
  const rounded = (side) => sharp(art.rgb).resize(side, side).png(PNG).toBuffer().then((b) => clip(b, roundedMask(side, ROUND_CORNER)));
  out.set("site/dino/icon.png", await rounded(SITE_SIDE));
  const promo = await rounded(PROMO_SIDE);
  for (const path of PROMO_COPIES) out.set(path, promo);
}

async function buildAll() {
  const art = await loadCutout();
  const out = new Map();
  await androidLayers(art, out);
  await iosIcons(art, out);
  await windowsAssets(art, out);
  await pictures(art, out);
  return { out, art };
}

async function describe(out) {
  const files = [];
  for (const path of [...out.keys()].sort()) {
    const meta = await sharp(out.get(path)).metadata();
    files.push({ path, width: meta.width, height: meta.height, alpha: meta.hasAlpha });
  }
  return `${JSON.stringify({ source: SOURCE, files }, null, 2)}\n`;
}

async function writeIfChanged(path, bytes) {
  const full = join(ROOT, path);
  const before = await readFile(full).catch(() => null);
  if (before && Buffer.compare(before, bytes) === 0) return false;
  await mkdir(dirname(full), { recursive: true });
  await writeFile(full, bytes);
  return true;
}

// A look at the pieces: one tile per kind, on the colour they sit on, so a cut-off edge shows. Written only with --sheet.
async function contactSheet(out, art, target) {
  const tile = 260, cols = 6;
  const android = `${APP}/Platforms/Android/Resources/mipmap-xxxhdpi`;
  const layer = (path, background) => sharp(out.get(path)).resize(tile, tile, { fit: "contain", background }).flatten({ background }).png(PNG).toBuffer();
  const over = async (bg, fg, mask) => clip(await sharp(out.get(bg)).composite([{ input: out.get(fg) }]).png(PNG).toBuffer(), mask);
  const cell = [];
  cell.push(await layer(`${android}/ic_launcher_foreground.png`, "#7F7F7F"));
  cell.push(await layer(`${android}/ic_launcher_monochrome.png`, "#FFFFFF"));
  const circle = roundedMask(432, 0.5);
  const squircle = roundedMask(432, 0.3);
  for (const mask of [circle, squircle]) {
    const both = await over(`${android}/ic_launcher_background.png`, `${android}/ic_launcher_foreground.png`, mask);
    cell.push(await sharp(both).resize(tile, tile).flatten({ background: "#7F7F7F" }).png(PNG).toBuffer());
  }
  cell.push(await layer(`${android}/ic_launcher.png`, "#7F7F7F"));
  cell.push(await layer(`${android}/ic_launcher_round.png`, "#7F7F7F"));
  const ios = `${APP}/Platforms/iOS/Resources/Assets.xcassets/AppIcon.appiconset`;
  cell.push(await layer(`${ios}/AppIcon-1024-light.png`, "#000"));
  cell.push(await layer(`${ios}/AppIcon-1024-dark.png`, "#1B1B3A"));
  cell.push(await layer(`${ios}/AppIcon-1024-tinted.png`, "#000"));
  const win = `${APP}/Platforms/Windows/Assets`;
  cell.push(await sharp(out.get(`${win}/Wide310x150Logo.scale-400.png`)).resize(tile, Math.round(tile * 150 / 310)).extend({ top: 60, bottom: 60, background: "#7F7F7F" }).png(PNG).toBuffer());
  cell.push(await sharp(out.get(`${win}/SplashScreen.scale-400.png`)).resize(tile, Math.round(tile * 300 / 620)).extend({ top: 60, bottom: 60, background: "#7F7F7F" }).png(PNG).toBuffer());
  const small = UNPLATED_SIZES.slice(0, 4).map((s, i) => ({ input: out.get(`${win}/Square44x44Logo.targetsize-${s}_altform-unplated.png`), left: 8 + i * 60, top: 20 }));
  cell.push(await sharp({ create: { width: tile, height: tile, channels: 3, background: "#202020" } }).composite(small).png(PNG).toBuffer());
  const picture = `${APP}/Resources/Images/dino_icon.png`;
  for (const mask of [roundedMask(tile, 0.5), roundedMask(tile, 0.3), roundedMask(tile, ROUND_CORNER)]) {
    cell.push(await clip(await sharp(out.get(picture)).resize(tile, tile).png(PNG).toBuffer(), mask).then((b) => sharp(b).flatten({ background: "#7F7F7F" }).png(PNG).toBuffer()));
  }
  const rows = Math.ceil(cell.length / cols);
  await sharp({ create: { width: cols * tile, height: rows * tile, channels: 3, background: "#7F7F7F" } })
    .composite(cell.map((input, i) => ({ input, left: (i % cols) * tile, top: Math.floor(i / cols) * tile }))).png(PNG).toFile(target);
  return art;
}

async function main() {
  const { out, art } = await buildAll();
  let changed = 0;
  for (const [path, bytes] of out) if (await writeIfChanged(path, bytes)) changed++;
  if (await writeIfChanged(MANIFEST, Buffer.from(await describe(out)))) changed++;
  console.log(`make-icons: ${out.size} pictures, ${changed} written`);
  const sheet = process.argv.indexOf("--sheet");
  if (sheet > 0) {
    await contactSheet(out, art, process.argv[sheet + 1]);
    console.log(`make-icons: contact sheet ${process.argv[sheet + 1]}`);
  }
}

await main();
