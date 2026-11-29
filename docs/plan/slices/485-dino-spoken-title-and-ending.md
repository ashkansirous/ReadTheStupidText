### Slice 485 — Dino: the narrator says the book's name at the start and "And that was the story of …" at the end
**Product:** Dino

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started.*

**Touches:** `tools/dino/premade-audio/` (title and ending clips), `content/dino/*/audio/**` (new clips per book and language), `content/dino/*/book.json` (version bump per book), `src/Dino/DinoReader.Core/StoryEndingLine.cs` (new, the ending sentence per language), `src/Dino/DinoReader.App/StoryVoicing.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `tests/Dino/DinoReader.Tests/`, `src/Dino/DinoReader.App/AudioPackStore.cs`, `src/Dino/DinoReader.App/StoryTranslator.cs` (read only), `tools/dino/DinoReader.BookBuilder/` (`AudioPacks.cs`, `AudioCoverage.cs`, `ListenTrack*.cs`), `content/dino/*/audio-cast.json`.

**Starts after:** open PR #1477 (Farsi and Arabic speaker-first text; plan-not-needed: 491) merges: it changes `StoryVoicing.cs` and the Pigs fa/ar text, so Pigs' clips are rendered only after it.

**Code facts (premise check from origin/main 82038463, 2026-11-29):** the clip manifest is index-keyed, one entry per spoken sentence (`tools/dino/premade-audio/clip_manifest.py:1-8`); the app finds clips with `Pack.Find(index, text)` (`AudioPackStore.cs:221`, from `StoryVoicing.cs:141`), and `check-audio` compares entries position by position. So the title and ending clips need their own manifest section (a manifest version bump read by the pack reader, `AudioPacks.cs` and `check-audio`), not extra sentence entries. Scale: 16 books x 15 languages = 240 manifests, 480 new clips, narrator voice "Hali" on `gemini-3.8-flash-tts` (`adapter_gemini.py:13`), rendered on this PC with `generate.py --batch` (the normal route is capped at 100 requests a day), then `build-listen-all <book>` per book; `dino-store.yml` builds the packs on merge.

## Why

Parents want the book's name read out when it starts and a closing line when it ends. Dino never makes speech on the phone; every line is a pre-made clip (`StoryVoicing`, App CLAUDE.md), so both lines are new clips for every book and language.

## Decisions (owner, 2026-11-29)

1. "it should say the name of the book out loud. At the end of the book it should say "And that was the story of xxx" for example "and that was the story of the ugly little duck" for sure these are in the same language as the book is being read."
2. Accepted in RefineScope: pre-made clips in the book's narrator voice for every book and every language, one audio update per book.
3. Owner, 2026-11-29, Claude Design canvas (note `noscreen`): this slice is sound only. The title is said over the cover page, the ending line over the last page before the back cover.

## Work

- [ ] 1. The ending line per language: "And that was the story of {title}" written naturally in each of Dino's languages, with the per-language title (`StoryTranslator.ShelfTitle`). Farsi goes through the usual pronunciation table. The same sentence is the line families read in Slice 486's ending step (RC3 shows "And that was the story of The Three Little Pigs.").
- [ ] 2. The premade-audio pipeline renders two more clips per book per language in the narrator's voice: the title and the ending line, same encoding and manifest as page clips.
- [ ] 3. Render, run the existing clip checks, bump every book and ship through the normal book update and audio packs.
- [ ] 4. Playback: the title clip plays before the first page when a read starts from the first page; the ending clip plays after the last story page, before the back cover. Starting mid-book plays no title. A book or language without the clips yet reads as today.
- [ ] 5. Android, iOS and the Windows head the same (shared code).
- [ ] 6. Tests: piece order for a read from page 1 and from a middle page; a missing clip is skipped.

## Design

No screen change (canvas note `noscreen`): "485 spoken title and ending: sound only. The title is said over the cover page, the ending line over the last page before the back cover." Mock: `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/canvas.json`.

## Verification

- Tests pass. S21 and iPhone: open a book in English and in one other language; the title is said first, over the cover page, and the ending line last, over the last page, in that language.

#### Not yet verified

#### Follow-ups
