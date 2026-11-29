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
| `transcribed` | The writer wrote the revised English. The owner has the **original** and the **revised** text side by side to read. The book stays here through every round of corrections. | Owner: "text approved" |
| `text-approved` | The owner approved the English. Translations start. | Coordinator, when all 14 translations pass |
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
- **What the owner reads in `transcribed`.** `docs/books/<stem>/original.md` holds the source text with where it
  came from and why it is free to use. `content/dino/<stem>/story.md` holds the revised text. The coordinator
  publishes both side by side on one private page and sends the link, with the voice picks (`voice-pick`) in the
  same message.
- **Free to use everywhere.** A retold tale must be public domain in every country Dino sells in. Retell from the old
  original text, never from a film or a modern picture book. No trademarked character names or pictures (Beatrix
  Potter's are trademarked). No Winnie-the-Pooh before 2027-01-01.
- **Where the work lives.** Each book has its own branch and worktree from `transcribed` on
  (`feat/dino-book-<stem>`, `../ReadTheStupidText-worktrees/book-<stem>`), with a draft PR opened at once, so
  nothing is lost between rounds. A state change is a small docs PR to `main` that edits only that book's row.
- **Owner words only.** A move the owner makes (`text-approved`, final approval) is written only from the owner's
  own words, in the same turn, with the date.

## Books

Queue order (owner, 2026-11-29): stories well known internationally, and above all in English, German, French,
Danish and Arabic, come first.

| # | Book | Stem | State | Source to retell from | Agreed retelling | Branch / PR | Updated |
|---|---|---|---|---|---|---|---|
| 1 | Happy Birthday, Seagull | `happy-birthday-seagull` | `illustrating` | The owner's own story (a sequel to Love from Seagull Island) | As written by the owner | `feat/dino-happy-birthday-seagull` (worktree `hbseagull`, another session) | 2026-11-29 |
| 2 | Cinderella | `cinderella` | `planned` | Charles Perrault, *Cendrillon*, 1697 (gentler than Grimm's) | The kind girl, the fairy godmother, the pumpkin coach and the glass slipper; the stepsisters say sorry and are forgiven, as in Perrault. No Disney looks (no blue ball gown, no named mice) | | 2026-11-29 |
| 3 | The Princess and the Pea | `princess-and-pea` | `planned` | Hans Christian Andersen, 1835 | The rainy-night princess, the pile of mattresses, the tiny pea; a funny, gentle telling | | 2026-11-29 |
| 4 | The Bremen Town Musicians | `bremen-town-musicians` | `planned` | Brothers Grimm, tale 27 | The donkey, dog, cat and rooster set off to be musicians; their loud song frightens some robbers away, and they make the house their home | | 2026-11-29 |
| 5 | The Fox and the Crow | `fox-and-crow` | `planned` | Aesop; Jean de La Fontaine, *Le Corbeau et le Renard*, 1668 | The fox flatters the crow into singing, the cheese drops, the crow learns not to trust flattery; nobody is hurt | | 2026-11-29 |
| 6 | The Boy Who Cried Wolf | `boy-who-cried-wolf` | `planned` | Aesop (Townsend's 1867 English translation) | The wolf only frightens the sheep, which run off into the woods; the villagers help find every one; the boy says sorry and learns to tell the truth | | 2026-11-29 |
| 7 | The Ant and the Grasshopper | `ant-and-grasshopper` | `planned` | Aesop (Townsend's 1867 English translation); La Fontaine, *La Cigale et la Fourmi* | The ants work all summer while the grasshopper sings; in winter they share their food and he plays music for them; next summer he helps | | 2026-11-29 |
| 8 | The Frog Prince | `frog-prince` | `planned` | Brothers Grimm, tale 1 | The princess drops her golden ball in the well, the frog fetches it, she learns to keep her promise; he becomes a prince when she is kind to him (no throwing against the wall) | | 2026-11-29 |
| 9 | Thumbelina | `thumbelina` | `planned` | Hans Christian Andersen, 1835 | A tiny girl born in a flower; a toad, a beetle and a mole each want to keep her; she warms a cold swallow (cold, never dead), who flies her to the flower prince | | 2026-11-29 |
| 10 | Juha, His Son and the Donkey | `juha-and-donkey` | `planned` | Arabic Juha tales; La Fontaine, *Le Meunier, son Fils et l'Âne*, 1668; Aesop | Juha and his son try to please every passer-by (ride, walk, both ride, carry the donkey) and end up laughing: you can't please everyone | | 2026-11-29 |
| 11 | The Monkey and the Turtle | `monkey-and-turtle` | `planned` | *Kalila wa Dimna* (Ibn al-Muqaffa', c. 750, from the Panchatantra) | Replaces The Monkey and the Crocodile. The monkey shares figs with the turtle; when asked to come away, the clever monkey says he left his heart in the tree; they stay friends from a safe distance; no eating | | 2026-11-29 |
| 12 | The Enormous Turnip | `enormous-turnip` | `planned` | Russian folk tale (Afanasyev's collection; Tolstoy's retelling) | Grandpa, Grandma, the girl, the dog, the cat and a little mouse pull the turnip together; everyone shares the turnip at a feast (no cooking pot shown) | | 2026-11-29 |
| 13 | The Mitten | `the-mitten` | `planned` | Ukrainian folk tale (*Rukavychka*), not the modern picture books | A lost mitten in the snow; one animal after another squeezes in to keep warm until a tiny mouse makes it pop; everyone laughs | | 2026-11-29 |
| 14 | Henny Penny | `henny-penny` | `planned` | English folk tale (Joseph Jacobs, *English Fairy Tales*, 1890) | An acorn falls on Henny Penny's head and the friends run to tell the king; the fox's "short cut" is a trick, and they run home laughing | | 2026-11-29 |
| 15 | The Emperor's New Clothes | `emperors-new-clothes` | `planned` | Hans Christian Andersen, 1837 | Two tricksters "weave" invisible cloth; a child says what everyone sees; the emperor is shown in his underwear and laughs at himself | | 2026-11-29 |
| 16 | Stone Soup | `stone-soup` | `planned` | European folk tale (the old French and Portuguese tellings, not the 1947 picture book) | A hungry traveller makes "stone soup" and each villager adds one thing until the whole village eats together. Open: the story centres on a boiling pot, which the "no fire or hot water near a character" rule forbids; needs a retelling without one before it starts | | 2026-11-29 |

The writer checks each source text and its public-domain status before a book moves to `transcribed`, and writes
both into `docs/books/<stem>/original.md`.
