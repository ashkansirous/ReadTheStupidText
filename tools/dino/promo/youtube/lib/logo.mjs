// The Elinsoft mark (the purple "E", copied from the elinsoft-site repo's public/favicon.svg) as inline SVG for the opening and closing cards.
// Slice 435 item 8. The Dino icon is the channel picture; the "E" stays only in the video credits (owner, 2026-12-02).

import { readFileSync } from 'node:fs';

export const LOGO_FILE = new URL('../elinsoft-logo.svg', import.meta.url);

/** The logo's markup without any XML prolog, ready to inline in the card HTML. */
export function readLogoSvg(file = LOGO_FILE) {
  const svg = readFileSync(file, 'utf8').replace(/^﻿/, '').replace(/<\?xml[^>]*\?>/, '').trim();
  if (!svg.startsWith('<svg')) throw new Error(`${file} is not an SVG`);
  return svg;
}
