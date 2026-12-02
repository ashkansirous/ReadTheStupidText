# Book plan: Dino Reader books

This is the plan for **making books**, kept apart from the build plan (`plan.md`). A book is content, not code. No
build agent ever reads or changes this file (`run-wave`, `run-all-waves`, `implement-slice`, `plan-cleanup`,
`parallel-check`), and a book never gets a `plan.md` slice. Only the book coordinator (the session running the
`create-dino-story` skill) and its book agents use it. (Owner, 2026-11-29.)

## States

Each book is one row. It moves through these states, in this order:

| State | What it means | Who moves it on |
|---|---|---|
| `planned` | We agree on what to make: the source tale and how it will be retold. | Coordinator, when it starts the text |
| `transcribed` | The writer wrote the revised English and the Farsi; the Farsi voice is rendered. The owner reads the English and the Farsi and listens to the Farsi on one page. The book stays here through every round of corrections. | Owner: "text approved" |
| `text-approved` | The owner approved the English and the Farsi. The other 13 translations start. | Coordinator, when all 14 translations pass |
| `translated` | All 15 languages are written. The book waits for the illustration slot. | Coordinator, when the slot is free |
| `illustrating` | Pictures are being drawn. **Only one book is ever in this state.** | Coordinator, when the full picture review passes |
| `illustration-paused` | The owner put a high-priority book first. This one waits until that book is drawn. | Coordinator, when the priority book leaves `illustrating` |
| `waiting-for-final-approval` | Text, translations, pictures and audio are done. The owner looks at the whole book. | Owner: "approved" |

When the owner gives final approval, the book is packed and shipped (create-dino-story step 7 and the 7b store
product), and **its row is removed from this file** in the same docs change. Git history keeps the record.

## Rules

- **Order.** The table is in queue order, top first. The next `translated` book to enter `illustrating` is the
  highest one in the table.
- **One book in illustration.** Two illustrators may still draw that one book at once, in page groups.
- **High priority.** When the owner names a book as high priority, it moves to the top of the table and its text and
  translation go first. When it is ready for pictures, the book in `illustrating` becomes `illustration-paused`:
  illustrators already running finish the page group they are on, no new group starts for it, and the priority book
  takes the slot. When the priority book reaches `waiting-for-final-approval`, the paused book goes back to
  `illustrating` before any other book.
- **What the owner reads in `transcribed` (owner, 2026-11-30).** `docs/books/<stem>/original.md` keeps the source
  text with where it came from and why it is free to use. The writer writes the English (`story.md`) and only the
  Farsi translation, and the coordinator renders only the Farsi voice. The owner gets one private page with, per page,
  the English text, the Farsi text and the Farsi audio, and the voice picks (`voice-pick`) in the same message. The
  Farsi uses `docs/books/fa-glossary.md`: plain Farsi words (sailor is «ملوان», not «بحری») and every name with its
  vowel marks; each book's names are added to it.
- **What the owner hears and sees later (owner, 2026-11-30).** Once the English and Farsi audio is rendered, the
  coordinator sends a private listening page with both (nothing waits on it). In `illustrating`, the character
  sheets, line-up and place sheets go to the owner on a private page, and no page is drawn until the owner OKs them.
- **Free to use everywhere.** A retold tale must be public domain in every country Dino sells in. Retell from the old
  original text, never from a film or a modern picture book. No trademarked character names or pictures (Beatrix
  Potter's are trademarked). No Winnie-the-Pooh before 2027-01-01.
- **Where the work lives.** Each book has its own branch and worktree from `transcribed` on
  (`feat/dino-book-<stem>`, `../ReadTheStupidText-worktrees/book-<stem>`), with a draft PR opened at once, so
  nothing is lost between rounds. A state change is a small docs PR to `main` that edits only that book's row.
- **Owner words only.** A move the owner makes (`text-approved`, final approval) is written only from the owner's
  own words, in the same turn, with the date.

## Books

| # | Book | Stem | State | Ages | Source to retell from | Agreed retelling | Branch / PR | Updated |
|---|---|---|---|---|---|---|---|---|
| 1 | The Cat with the White Shoes (یه گربه بود گل باقالی) | `gol-baghali-cat` | `waiting-for-final-approval` (all 16 pictures passed the full review, review 6, 2026-12-02; check-audio prints no gap; page 11 accepted by the owner; 14 translations done 2026-12-02; text approved by the owner 2026-12-02: "accepted the text"; high priority, top of the queue: owner, 2026-12-01, "add this story on top") | little ones (owner, 2026-12-01) | The Persian children's song «یه گربه بود گل باقالی», with the owner's own text and two new verses (2026-12-01) | A sung story: the cat in white shoes walks to the corner shop; the shoes turn red, then green (the original song), then blue in a bowl of blueberries, then wet in a stream so the step sound becomes «شالاپ شالاپ» (the owner's verses). The narrator and the cat both sing the song; it rhymes in every language (similar words allowed, e.g. boots for shoes, never far off like slippers) | `feat/dino-book-gol-baghali-cat` (worktree `book-gol-baghali-cat`), draft PR #1497 | 2026-12-02 |
| 2 | Sinbad and the Giant Bird | `sinbad-and-the-roc` | `translated` (text approved by the owner, 2026-11-29: "the text is ok") | 9-12 (owner, 2026-11-29) | *One Thousand and One Nights* (*Hezar-o-Yek Shab*, *Alf Layla wa-Layla*), Sinbad's second voyage (Lane's 1840 or Burton's 1885 English) | Left behind on an island, Sinbad ties himself to a giant roc's leg, lands in a valley of diamonds and gets out holding on to a piece of meat a bird carries off; no snakes | `feat/dino-book-sinbad-and-the-roc` (worktree `book-sinbad-and-the-roc`), draft PR #1484 | 2026-11-29 |
| 3 | Ali Baba and the Forty Thieves | `ali-baba` | `planned` | 8-10 | *One Thousand and One Nights*, Galland's French (1709-1717) | "Open sesame!" opens the robbers' cave; clever Morgiana fools the thieves, who end up stuck in their jars and are sent away; no boiling oil, nobody cut or killed | | 2026-11-29 |
| 4 | The Fisherman and the Jinni | `fisherman-and-jinni` | `planned` | 8-10 | *One Thousand and One Nights* (Lane's 1840 or Burton's 1885 English) | A poor fisherman frees a grumpy jinni from a brass jar; "you never fitted in that small jar!", and the jinni climbs back in to prove it; the jinni grumbles but never threatens | | 2026-11-29 |
| 5 | Ali Cogia and the Jar of Olives | `ali-cogia` | `planned` | 6-8 | *One Thousand and One Nights*, Galland's French (1709-1717) | A merchant hides gold under the olives in a jar; a greedy neighbour takes it; a boy playing judge in the street sees the olives are fresh, so they can't be seven years old | | 2026-11-29 |
| 6 | The Bremen Town Musicians | `bremen-town-musicians` | `planned` | 8+ | Brothers Grimm, tale 27 | The donkey, dog, cat and rooster set off to be musicians; their loud song frightens some robbers away, and they make the house their home | | 2026-11-29 |
| 7 | The Ant and the Grasshopper | `ant-and-grasshopper` | `planned` | young | Aesop (Townsend's 1867 English); La Fontaine's *La Cigale et la Fourmi* (1668) | The ants work all summer while the grasshopper sings; in winter they share their food and he plays music for them; next summer he helps | | 2026-11-29 |
| 8 | The Fox and the Crow | `fox-and-crow` | `planned` | young | Aesop (Townsend's 1867 English); La Fontaine's *Le Corbeau et le Renard* (1668) | The fox praises the crow's singing, she opens her beak and the cheese drops; a short tale, so the writer stretches it to at least 10 pages | | 2026-11-29 |
| 9 | The North Wind and the Sun | `north-wind-and-sun` | `planned` | young | Aesop (Townsend's 1867 English); La Fontaine's *Phébus et Borée* (1668) | The wind and the sun bet who can get a traveller's coat off; the wind blows and he holds it tighter, the sun shines and he takes it off | | 2026-11-29 |
| 10 | The Man, the Boy and the Donkey | `man-boy-and-donkey` | `planned` | young | The Juha folk tale; Aesop; La Fontaine's *Le Meunier, son fils et l'âne* (1668) | A father and son take their donkey to market; whoever rides, someone on the road complains, so they keep swapping; you can't please everyone | | 2026-11-29 |
| 11 | The Emperor's New Clothes | `emperors-new-clothes` | `planned` | young | Hans Christian Andersen, 1837 | Two tricksters "weave" invisible cloth; a child says what everyone sees; the emperor is shown in his long underwear and laughs at himself | | 2026-11-29 |
| 12 | The Crow and the Pitcher | `crow-and-pitcher` | `planned` | young | Aesop (Townsend's 1867 English) | A thirsty crow drops pebbles into a jug one by one until the water rises high enough to drink; a short tale, so the writer stretches it to at least 10 pages | | 2026-11-29 |
| 13 | The Monkey and the Turtle | `monkey-and-turtle` | `planned` | young | *Kalila wa Dimna*, Ibn al-Muqaffa's Arabic (8th century), the monkey and the turtle | A monkey shares figs with a turtle friend; the turtle's wife wants the monkey brought home for his figs, and the clever monkey talks his way back up his tree; they stay friends | | 2026-11-29 |
| 14 | The Boy Who Cried Wolf | `boy-who-cried-wolf` | `planned` | young | Aesop (Townsend's 1867 English translation) | The wolf only frightens the sheep, which run off into the woods; the villagers help find every one; the boy says sorry and learns to tell the truth | | 2026-11-29 |
| 15 | The Fisherman and His Wife | `fisherman-and-his-wife` | `planned` | 6-8 | Brothers Grimm, tale 19 (written down from Philipp Otto Runge's Low German telling, 1812) | A fisherman lets a magic fish go; his wife sends him back to wish for a bigger house, then a castle, then more, until it all vanishes and they are happy again in their little hut; nobody hurt, no storm danger | | 2026-11-29 |

The writer checks each source text and its public-domain status before a book moves to `transcribed`, and writes
both into `docs/books/<stem>/original.md`.
