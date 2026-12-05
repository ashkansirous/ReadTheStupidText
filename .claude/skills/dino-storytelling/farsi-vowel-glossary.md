# Farsi words always written with their vowel mark

The Gemini voice reads Farsi from the text as written, with no hidden "how to read" table. A word it misreads is
written with its short-vowel mark in the Farsi text itself, every time, in every book (the user, 2026-11-29: "The
translator should keep the glossary and always write it with proper vowel, so that the audio translator does not get
it wrong"). Marks work: the voice read «شَلَپ» as "shalap" (Slice 334/335).

- Every Farsi translation uses the marked form below, also inside longer words (کَشتی‌ها, گُنده‌تر).
- Before handing back, this must print nothing:
  `grep -nE "کشتی|گنده" content/dino/<stem>/translations/fa.json` (add each new plain form to the pattern).
- When the user reports a misread word, add a row here in the same turn and fix the book they heard.

| Plain | Write | Finglish | Heard wrongly as | Added |
|---|---|---|---|---|
| کشتی | کَشتی | kashti (ship) | koshti | 2026-11-29 |
| گنده | گُنده | gonde (big) | gande | 2026-11-29 |
