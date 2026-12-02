# Slice 494 — Dino: a book's back cover can thank someone, in the reading language
**Product:** Dino

*Planned.* The owner asked for it on 2026-12-02 for the book «یه گربه بود گُل‌باقالی» (Golbaghali Kitten, `gol-baghali-cat`): "in the credits page, add a line for soudabeh salem for bringing this folk song to children's heart or something like that, basically thanking her." Then: "and do more than this. refer to her composing the song and say to listen to her album search "Ye Gorbe Bud" so something like that".

**Touches:** `src/Dino/DinoReader.Core/BackCover.cs`, `src/Dino/DinoReader.App/BackCoverText.cs`, the BookBuilder code that reads `book.json` into `BackCover` (`tools/dino/DinoReader.BookBuilder/`), `tests/Dino/DinoReader.Tests/` (back-cover tests), `content/dino/gol-baghali-cat/book.json` (new), this file.

## Why

The back cover (Slice 237) can show only six kinds of line: StoryBy, OriginalStoryBy, TraditionalTale, RetoldBy, Illustration and Date. `book.json` feeds them only through `storyBy`, `retold`, `illustration`, `added` and `namesByLanguage`. There is no way to thank someone who neither wrote nor drew the book. Putting Soudabeh Salem in `storyBy` would name her as the writer. The song is a traditional rhyme (Golpooneh: the album «برگرفته از ترانه‌های نوازش فرهنگ شفاهی کودکان است»).

## Work

- [ ] `book.json` gets an optional `thanksByLanguage`: one whole sentence per language code (all 15 languages), written by the book's writer like any translation. When it's absent, nothing changes for any existing book.
- [ ] `BackCover` carries it. A new line kind, `Thanks`, is shown last before the date, and only when the book has a sentence for the reading language. When a language is missing it falls back to English, never an empty line.
- [ ] `BackCoverEnglish` (the credits-page text an older app reads as a last page) adds the English sentence, so an older app also shows it.
- [ ] The app's back cover (`BackCoverText.cs`) draws the line in the reading language, right to left for fa and ar.
- [ ] Tests: a book with thanks shows the line in en, fa and one more language; a book without it shows exactly the six lines as today; a missing language falls back to English; the hash and equality include the new field.
- [ ] `gol-baghali-cat`'s `book.json` gets the thanks in all 15 languages. The owner, 2026-12-02, added: "refer to her composing the song and say to listen to her album search "Ye Gorbe Bud"". English: "With thanks to Soudabeh Salem, who composed the music for this old rhyme and brought it to children's hearts. Listen to her song: search for "Ye Gorbe Bud"." Farsi: «با سپاس از سودابه سالم که برای این ترانه‌ی قدیمی آهنگ ساخت و آن را به دل بچه‌ها رساند. آهنگش را گوش کنید: «یه گربه بود» را جستجو کنید.» The search words stay "Ye Gorbe Bud" (Latin) or «یه گربه بود» in every language, since that is what finds the song. It never says she wrote the words: the rhyme is traditional; she composed the music (Golpooneh, album «ترانه‌های مادر و کودک», Dey 1399).
- [ ] The thanks may be two sentences: the back cover wraps the line rather than cutting it.

## Decisions

- One free sentence per language rather than "Thanks to {name}" with a template: the owner's wording ("for bringing this folk song to children's heart") does not fit a fixed template, and every book's writer already writes 15 translations.
- No print-app change (`D:\print-the-damn-book`, owner rule): the printed back cover comes from the English credits page in `story.json`, which this slice extends.
