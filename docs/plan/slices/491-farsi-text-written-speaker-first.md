# Slice 491: Farsi text written speaker first in the book itself
**Product:** Dino

*Built 2026-11-29 (Three Little Pigs fa/ar converted; the other 15 books and Happy Birthday Seagull still open), not merged. Tests: Dino 5380 pass (2 skipped), Shared 1809, Rtst 628 (2 skipped); Android Debug build exit 0. Device PASS on the S21 (Three Little Pigs page 6, Farsi).* Planned 2026-11-29. From the user, after I printed Happy Birthday Seagull's Farsi lines quote first and then blamed only my display: "I did not tell you to fucking read it differently! I told you this is fucking wrong farsi! you write it in the text in the app! the printing apps also write it worng! it is not just fucking voice that you fucking generate using TTS!" Earlier the same day: "We always say "Kathryn said What a good day!" and "Kathryn said what a good day. Lets go somewhere!""

Today `translations/fa.json` stores each English piece's Farsi on its own key, so a line is kept as «اینجایی! دوست کوچولوی خوشگلم!» then «کاترین گفت.», in English order. Only the app's translator re-joins them speaker first while reading (Slice 280, `docs/plan/slices/280-dino-farsi-speaker-first-at-translation.md`). Anything else that reads the file (any page, print or tool that shows the text) gets the wrong Farsi, and the user reports the app page shows it wrong too.

**Touches:** `src/Dino/DinoReader.Core/{SpeakerFirst,TranslatedStory,StoryTranslation}.cs`, `tools/dino/DinoReader.BookBuilder/**`, every `content/dino/*/translations/fa.json` (and `ar.json`), their changed `audio/fa/**`, `.claude/agents/dino-story-writer.md`, `.claude/skills/dino-storytelling/SKILL.md`, this file.

## Work

- [ ] Reproduce first, three sources: the released app on the S21 showing a shipped book's dialogue page in Farsi (screenshot), the code paths that show Farsi text without the join, and whatever else reads `fa.json` (store site, print/export, BookBuilder dumps).
  - 2026-11-29 code check: every app path (reading page, highlight, listen mode, parent recording) shows the joined text; raw quote-first pieces reach only tools that read `fa.json` directly (`tools/dino/sound-words-test/*.py`) and anyone reading the file. Device try (S21, released app, Three Little Pigs in Farsi): pages 1-2 had no dialogue, 10-minute cap hit; next try opens the wolf scene or X Marks the Treasure directly. Screenshots `C:\Users\ashka\AppData\Local\Temp\hbs\f0.png`, `f2.png`. The phone still has Farsi ticked in Story languages.
- [ ] Design point: the tag and the quote are read by different voices (narrator, then the character), so the clips stay one per voice while the text is stored whole; changed text means re-rendered Farsi clips (keyed by text hash), so pick a storage shape that keeps each voice's clip text unchanged where possible.
- [x] The Farsi text is stored speaker first and whole: a dialogue line's Farsi is written once, in Farsi order («کاترین گفت: «اینجایی! دوست کوچولوی خوشگلم!»»), so every reader of the file shows correct Farsi with no reordering at read time. (Built as a whole-line entry: key = the source pieces joined with " ‖ ", value = the line speaker first; `WrittenLines.cs`. Done for Three Little Pigs fa/ar only; the other books are the last item.)
- [x] Retire the read-time join in the same change (code check 2026-11-29: `SpeakerFirst.Join`, the colon in `TranslatedStory.cs:188` and the « » of `Marked()` would double the marks on text already written whole). Until then the join leaves a line quote first when the tag is not plain, does not end the quote's sentence, the quote started earlier, or the table has a hole (`SpeakerFirst.cs:70-104`, `StoryTranslator.cs:53-58`): the conversion covers those shapes too. (Built: a converted book reads its whole-line entries via `SplitSegment.Shown`; the old join still serves the 15 unconverted books in the baseline.)
- [x] The writer agent and `dino-storytelling` write it that way; a BookBuilder `check` fails a Farsi (or Arabic) book whose dialogue is stored quote first. (`.claude/agents/dino-story-writer.md` step 4, `.claude/skills/dino-storytelling/SKILL.md` section 3; `check` is strict except for the books in `SpeakerFirstBaseline.txt`.)
- [ ] Convert every shipped book and Happy Birthday Seagull; re-render only changed Farsi clips; `check-audio` passes. Open: Three Little Pigs fa/ar is done (20 lines each, 0 piece changes, `book.json` v21, testbooks `.dino` rebuilt). The other 15 books and Happy Birthday Seagull remain (about 610 fa+ar lines, about 80 of them need a human tag split, e.g. gingerbread-man, tortoise-and-hare); re-render only the changed Farsi/Arabic clips, then `check-audio`. Each book converted comes off `SpeakerFirstBaseline.txt`.

**Changed while building:** whole-line entries (key = source pieces joined with " ‖ ", value speaker first); `SplitSegment.Shown` and `WrittenLines.cs`; `QuoteMarks.For(language)` gives « » for fa/ar; new `FallbackReason.WrittenLineMissing` (`written_line_missing`, also in `FallbackKind.cs` and `worker/events.ts`); BookBuilder commands `speaker-first-lines` and `check-speaker-first`; `check` strict with `SpeakerFirstBaseline.txt` (15 unconverted books, may only shrink).

#### From review

review read: `D:/ReadTheStupidText-worktrees/reviews/fa491-high.md` findings 5/5 read; `fa491-medium.md` 8/8 read; `fa491-check.md` read (PASS).

- Fixed #1-#4 (`reviews/fa491-high.md`): stray closing mark after a written line, quote pieces inside « » without touching the last piece's punctuation, `check` strict in CI, and the key built from piece texts (#4); see the Baseline line below for #3.
- Fixed #1, #2, #3, #5, #6 (`reviews/fa491-medium.md`): quote marks per language, blank-sentence highlight, silent miss, baseline stems and empty entry (details below).
- Check pass (`reviews/fa491-check.md`): PASS. One nit not fixed: a line split across two pages would alias across pages; it is in no book.
- Skipped #5 (`reviews/fa491-high.md`): "Rewrite is about 35 lines and does four things; Runs grew past 30 lines with the Shown branch." - style nit, skipped on the caller's instruction.
- Baseline (#3): `tools/dino/DinoReader.BookBuilder/SpeakerFirstBaseline.txt` lists the 15 books still stored quote first; `check` skips only those and holds every other book strict; the list may only shrink, and a listed book that already has whole-line entries fails `check`.
- Skipped #4 (`reviews/fa491-medium.md`): "Rewrite re-serialises the table via JsonNode with CommentHandling.Skip: comments are dropped, layout and escaping change, so "piece entries untouched" can be false." - the book tables are plain JSON with no comments, and the conversion test shows indentation, escaping and line endings kept; skipped on the caller's instruction.
- Skipped #7 (`reviews/fa491-medium.md`): "Over the 3-30 line rule." - style nit, skipped on the caller's instruction.
- Skipped #8 (`reviews/fa491-medium.md`): "SpeakerFirstLines.cs:40 (and Convert, Baseline()), nit (style)." - inline string literals for the table file name and the baseline path; style nit, skipped on the caller's instruction.
- Fixed #2 differently (`reviews/fa491-medium.md`): the whole line stays on the first piece in join order (the tag), and a quote piece of the same line that lies in a later sentence now highlights that line's span, so the highlight never lands on a blank sentence.
- Fixed #3 (`reviews/fa491-medium.md`): Core cannot report, so `TranslateJoinedAsync` takes `writtenLineMissed`; the app's `StoryTranslator` counts one `written_line_missing` fallback per read when a converted book has no (or an empty) entry for a regrouped line.

#### For CLAUDE.md

- Farsi and Arabic dialogue in a Dino book's `translations/fa.json` and `ar.json` is stored speaker first as a whole-line entry (key = the source pieces joined with " ‖ ", value = the line in the target order, quote marks « »). `check-speaker-first` (also run by `check`) must pass for every book not listed in `tools/dino/DinoReader.BookBuilder/SpeakerFirstBaseline.txt`; the baseline may only shrink. (Slice 491: docs/plan/slices/491-farsi-text-written-speaker-first.md)

#### Not yet verified

- Device check covered only Three Little Pigs page 6 in Farsi; other books, other dialogue shapes and listening to the audio of the converted lines are not checked.
