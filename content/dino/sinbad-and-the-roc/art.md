# Sinbad and the Giant Bird: art record

Store story (stem `sinbad-and-the-roc`, `"version": 1`, added 2026-11-29), ages **9-12** in `book.json` (the owner's answer, 2026-11-29: "9-12"; it fits the store's 9-12 chip exactly, `StoreFilterTests`,
Slice 394 Decision 1; the first draft's 9-10 and book-plan's 8-10 are history). Author
"Traditional", credit "Retold traditional tale · free to share". `storyBy`: `"traditional"`, `retold: true` (a tale of *One Thousand and One
Nights*, no known author). Retold from Richard F. Burton's 1885 English translation, the Second Voyage of Sindbad the Seaman; the source text,
where it came from and why it is public domain everywhere are in `docs/books/sinbad-and-the-roc/original.md`.

**Status (2026-11-29): English approved by the owner (`text-approved`); translated into all 14 languages** (`translations/<lang>.json`,
`titles.json`, fa/ar speaker-first line entries written by `speaker-first-lines`). No pictures or character sheets yet. Every page, the cover
and the back cover need a new picture.

Names per language (kept the same in every piece of that language): Sinbad is Sindbad (de, sv, da, nb), Simbad (es, pt), Sinbad (fr, nl, fi),
Синдбад, سندباد, シンドバッド, 辛巴达; Hasan is Hasán (es), Hassan (pt), Хасан, حسن, ハサン, 哈桑, Hasan elsewhere. The Roc is Roch (de), Roc
(fr, es, nl), Roca (pt), Rok (sv, da, fi), Rokk (nb), птица Рух, الرُّخّ, رُخ, ロック鳥, 大鹏鸟.

**18 pages** (one action each, `dino-storytelling` skill; `StoreStoryTests.MaxPages` is 18).

## Gentle story (rule 1, Decision 130)

The agreed retelling (owner, 2026-11-29, `book-plan.md` row 2): left behind on an island, Sinbad ties himself to a giant Roc's leg, lands in a
valley of diamonds and gets out holding on to a piece of meat a bird carries off. **No snakes.** Nobody gets hurt, no eating, no falling danger
shown as peril; the merchants throwing meat is fine, with no blood. Sinbad is never in real danger on the page: it is wonder and cleverness.

What the original has and this book does not (full list in `original.md`): Sinbad weeping, raging and giving himself up for lost; the Roc
feeding its young on elephants and carrying off a serpent; the valley swarming with snakes big as palm trees, the night in a cave beside a
serpent on her eggs; the sheep slaughtered and skinned, the meat "sticky with blood"; the eagle tearing at the meat; the merchant shaking with
fear; the rhinoceros and the camphor island. Sinbad is always tied on "safely" when he flies and is laughing ("What a ride!", "Here we go
again!"); the valley walls are a puzzle to solve, not a trap; the meat is "a big piece of meat" with diamonds stuck to it, and the eagle only
lets go of it and flies away. Nobody eats anything on any page.

## Why everyone does what they do

- **Sinbad** loves the sea and sets off to see the world. He falls asleep by the spring because the breeze is warm, and the ship sails without
  him because nobody noticed (as in the original: "nor had one of the merchants or sailors bethought himself of me"). He is surprised, takes a
  deep breath and thinks: every problem is met with "Think, Sinbad, think!" and a plan. He ties himself to the Roc because a bird that big can
  carry him "somewhere with people". In the valley he remembers the diamond merchants' trick and uses it as his way out. He shares his
  diamonds because he has more than he needs and Hasan's meat, without Hasan knowing, carried him out of the valley.
- **The Roc** (never speaks) is a gentle, enormous mother bird who comes home to sit on her egg. She never notices Sinbad.
- **The eagle** (never speaks) only wants the meat; the merchants' noise makes it let go and fly away.
- **Hasan** is the diamond merchant whose meat Sinbad rode up on (unnamed in the original; named so he has his own voice). He is surprised,
  not frightened, and becomes Sinbad's friend; he travels home with him.

## Refrains and sound words

- `"Think, Sinbad, think!" said Sinbad.` identical on pages 3 (left behind), 7 (the sleeping Roc) and 12 (the valley); each time a plan follows.
- The two rides answer each other: `"What a ride!" said Sinbad.` (page 9, the Roc) and `"Here we go again!" said Sinbad.` (page 15, the eagle).
- `Up, up, up` on pages 9 and 15.
- Sound words, each once: `Whoosh!` (page 9, the Roc's wings), `Plop!` (page 12, the meat), `Swoosh!` (page 15, the eagle), `Clatter, clatter!`
  (page 16, the merchants' sticks). No ALL-CAPS anywhere.

## Speakers and animals

Speakers (each a bare capitalised name in every tag, spelled the same everywhere): **Sinbad** and **Hasan** (`book.json` `characters`;
`dump-voices` finds exactly these two). Both are people and are listed in `notAnimals`, so no language guesses an animal from their names and no
animal sound is ever added. The Roc, the eagle, the other merchants and Sinbad's friends never speak, so they are not characters to the
builder and have no cast entry (the Roc and the eagle would be `Bird` if they ever got a line).

## Voices (Slice 156; `book.json` `cast`)

- **Sinbad = `knight`** (Brave Knight, "bold and clear", am_liam in English): a grown man on an adventure, cheerful and brave, never gruff.
  Male, Adult, Person; Bold, Bright, Warm. `dump-voices` suggested the same id (with being `Knight`; changed to `Person`: he is a sailor, not a
  knight).
- **Hasan = `bear`** (Grandpa Bear, "deep and kind", bm_daniel): an older, kind merchant; a different base voice from Sinbad's. Male, Old,
  Person; Warm, Soft. `dump-voices` suggested `troll` (Grumpy Troll), which is wrong for a kind man who says "Thank you, my friend!".

No two characters share a roster id. The narrator is left to the app's narrator choice. Not listened to yet (no audio exists); the coordinator's
`voice-pick` page settles both by ear.

### Decisions (user, 2026-11-29)

- page: https://claude.ai/artifact/FMZNjyZWwSgJiCeXJDn3MT (Gemini voices for audio-cast.json; narrator: Hali / Vindemiatrix / Leda; Sinbad: Fenrir / Puck / Achird; Hasan: Sadaltager / Orus / Umbriel).
- Picked on that page: **narrator Hali, Sinbad Achird, Hasan Sadaltager** (Gemini voices; `audio-cast.json` is written by the audio agent, not here).
- **Text approved:** "the text is ok" (the English as it stands; book-plan state `text-approved`).
- **Age band 9-12** ("9-12"); `book.json` `ageMin` 9, `ageMax` 12.

## Style

Children's picture book illustration, soft watercolour and coloured pencil, warm gentle colours, simple rounded shapes, no text or letters
anywhere. Portrait 3:4.

## Characters (canonical until a line-up is accepted; then rewrite from the line-up)

Original looks for this book: none may echo a film or cartoon (no Disney *Aladdin* or *Sinbad* looks: no purple vest over a bare chest, no fez,
no curly-toed slippers, no genie, no flying carpet, no monkey; no DreamWorks *Sinbad: Legend of the Seven Seas*; no Ray Harryhausen
stop-motion monsters or skeletons; no Roc drawn as a two-headed or monstrous bird; no phoenix flames).

- **Sinbad:** a grown man of about thirty, the main character and the tallest person; warm brown skin, a short neat **black beard**, dark kind
  eyes, a wide smile. A big **white turban** wound from one long cloth (his prop: he unwinds it on pages 8 and 14; bareheaded on the cover and
  pages 8-9 and 14-16 he has short black hair). A **sky-blue knee-length tunic** with long sleeves over loose **white trousers**, a wide **red sash** round his middle (from
  page 11 its folds bulge with diamonds), brown leather sandals. Always the same outfit; never a sword, knife or dagger in the sash.
- **Hasan:** an older merchant, a head shorter than Sinbad and round; a **white beard** and bushy white eyebrows, rosy cheeks, round spectacles.
  A **long green robe with thin gold stripes**, a small **orange turban**, brown slippers. His prop: a plain **wooden walking stick** (he bangs
  it on page 16). He tells apart from the other merchants by the green robe, the spectacles and the white beard.
- **Two diamond merchants (not speakers), pages 12 (tiny), 16 and 17:** a tall thin man in a **brown robe** with a **yellow cap**, and a short
  plump woman in a **purple robe** with a **rose headscarf**; each holds a plain wooden stick (page 16). No weapons.
- **Ship merchants (not speakers), pages 1 and 2:** two men, one in a **grey robe**, one in a **mustard-yellow robe**, both with brown turbans;
  never the same as the diamond merchants.
- **Sinbad's friends at home (not speakers), page 18, with Hasan:** a grandmotherly neighbour with a **lilac shawl**, and a girl of
  about eight with two black plaits and a **green dress**. (They have no names in the text; the art names are only for the line-up.)
- **The Roc (not a speaker):** an enormous, gentle mother bird, so big that Sinbad reaches only her ankle and her open wings are as wide as a
  ship's sails. Soft **snow-white feathers** with **golden tips** on the long wing feathers, a small crest, calm **amber eyes**, a curved
  **golden beak, always closed**, sturdy **orange legs** and feet. Never angry, never screeching; claws hold nothing on any page. One head, two
  wings, two legs. No flames, no rainbow tail.
- **The Roc's egg:** a huge, smooth, **white dome**, taller than a house and fifty big steps round, half sunk in long grass. It is the same egg
  on pages 4-8.
- **The eagle (not a speaker):** a great **golden-brown eagle** with a **cream chest**, a yellow beak (closed) and yellow feet, bigger than
  Sinbad with its wings spread, much smaller than the Roc. Calm eyes. Its claws hold only the meat, never Sinbad.
- **The meat:** one big plain joint of meat as from a butcher's shop, pinkish-brown, **no blood, no drips, no raw red**, glittering all over with
  stuck-on diamonds. Pages 12-16 (the same piece each time).
- **Diamonds:** clear, sparkling gems the size of a walnut or smaller, with rainbow glints; pages 11-18.

## Places (the same in every picture)

- **The ship:** a wooden sailing ship with one big **white triangular sail**, a curved bow and a low rail; no flags or writing. Page 1 (close),
  page 3 (a tiny sail far out on the sea).
- **Baghdad by the river:** a city of soft sand-coloured houses, round domes and tall palm trees along a wide blue river. Page 1 (behind the
  ship) and, as a garden, page 18.
- **The green island:** fruit trees with orange and yellow fruit, flowers, a clear little spring bubbling up between rocks under a shady tree,
  a white sand beach. Pages 2-8; the egg sits in a grassy clearing in the middle of the island.
- **The diamond valley:** a deep, wide valley between tall steep cliffs of soft grey-violet stone that rise out of the picture; the valley floor
  is smooth pale pebbles glittering with diamonds, with little tufts of grass. Bright and sunny, never dark. **No snakes, no caves, no bones,
  no skulls, nothing hiding.** Pages 10-14 (and below on page 15). The Roc sets Sinbad down on its floor, so there is no way back up (in
  Burton it lands on a hill above the valley; see `original.md`).
- **The mountaintop:** a grassy ledge at the top of the cliffs, the valley far below behind a rounded edge, blue sky. Pages 16-17.
- **Sinbad's garden in Baghdad:** a courtyard with a woven red rug and soft cushions, a palm tree, potted flowers, a small stone fountain with
  calm water, under a starry sky with a crescent moon. **No lamps, lanterns, candles or flames.** Page 18 and the back cover.

## Picture plan

Every page: **the bottom 32% is scene, every character whole above 68%** (the scene there is sea, sand, grass, cloud, sparkling pebbles or the
garden rug, never a plain empty strip). No text, letters, words, sound effects or writing anywhere ("Whoosh", "Plop", "Swoosh", "Clatter" are
never drawn in). No weapons, no fire or flames, no snakes, no blood. Every picture is new.

| Page | One action (who, count, where, when) | Picture |
| --- | --- | --- |
| Cover | Sunny morning over the sea: the Roc (1) flies with her wings spread wide; Sinbad (1), bareheaded (short black hair); the white turban cloth is the rope; is tied safely below her leg by it, smiling and waving; the green island small on the sea far below. 2 characters | new |
| 1 | Morning, the river at Baghdad: Sinbad (1) waves from the rail of the ship as it sets sail; the two ship merchants (2) stand on deck behind him; domes and palm trees on the bank behind. 3 characters | new |
| 2 | Midday, the green island: Sinbad (1) sleeps sitting against a shady tree beside the little spring, eyes closed, smiling; the two ship merchants (2) stroll away between the fruit trees in the background. 3 characters | new |
| 3 | Afternoon, the white beach: Sinbad (1) stands at the water's edge, one hand shading his eyes, looking out at a tiny white sail far away on the sea; a surprised, thinking face, not sad. 1 character | new |
| 4 | Late afternoon, the top of the tallest tree: Sinbad (1) holds the trunk with one arm and points far away with the other at a big round white dome above the treetops. 1 character | new |
| 5 | Sunset, the grassy clearing: Sinbad (1) walks around the huge white egg, one hand on its smooth side, looking up at it puzzled; he is tiny beside it. 1 character | new |
| 6 | Dusk, the clearing: the Roc (1) flies in overhead with her wings spread so wide that they hide the sun (a golden glow round her edges); Sinbad (1) stands beside the egg looking up in wonder, mouth open. 2 characters | new |
| 7 | Night, moonlight, the clearing: the Roc (1) sits asleep on her egg, wings spread over it, eyes closed, legs stretched out behind her on the grass; Sinbad (1) stands beside her foot tapping his chin, an idea in his smile. 2 characters | new |
| 8 | Night, moonlight, the same spot: Sinbad (1), bareheaded, ties one end of his long white turban cloth round the Roc's (1) leg; the other end is already round his middle; the Roc sleeps on. 2 characters | new |
| 9 | Sunrise, high over the sea: the Roc (1) flies with wings spread; Sinbad (1), bareheaded (short black hair); the white turban cloth is the rope; is tied safely below her leg by it, laughing, one arm out; the sea below like a soft blue blanket, fluffy clouds like sheep. The Roc high in the picture so Sinbad is whole above the 68% line; clouds and sea below. 2 characters | new |
| 10 | Morning, the floor of the diamond valley: the Roc (1) lifts off with her wings spread, looking away up at the cliffs; Sinbad (1), turban back on his head, a few steps away on the glittering pebbles, stretches his arms and turns in surprise to see her go. 2 characters | new |
| 11 | Late morning, the diamond valley: Sinbad (1) kneels on the glittering ground and fills the folds of his red sash with diamonds, beaming; steep grey-violet cliffs all round. 1 character | new |
| 12 | Midday, the valley: a big, sticky piece of meat with diamonds stuck all over it lies on the pebbles beside Sinbad (1), who looks up; far above, at the cliff edge, three tiny faces peek over (Hasan and the two diamond merchants, small and far away). 1 character plus 3 tiny faces | new |
| 13 | Midday, the valley: Sinbad (1) stands beside the meat and points up at the great eagle (1) circling high in the sky, grinning with his idea. 2 characters | new |
| 14 | Midday, the valley: Sinbad (1), bareheaded, lies on his back on the sparkling pebbles, the piece of meat tied onto his tummy with his white turban cloth, hugging it, eyes peeking up, a little smile. 1 character | new |
| 15 | Afternoon, rising out of the valley: the great eagle (1) flies up, its claws holding only the meat; Sinbad (1), bareheaded, is tied on safely underneath by his turban cloth, laughing; the cliffs on each side, the sparkling valley soft and far below. 2 characters | new |
| 16 | Afternoon, the grassy mountaintop: the eagle (1) flies away into the blue sky; the two diamond merchants (2) clap and bang their wooden sticks together; Hasan (1) hurries up with his stick, eyebrows high in surprise; Sinbad (1), bareheaded and untied, sits up beside the meat waving, the loose white turban cloth in his other hand. 5 characters | new |
| 17 | Afternoon, the mountaintop: Sinbad (1), turban back on, pours a handful of sparkling diamonds into Hasan's (1) cupped hands; Hasan beams; the two diamond merchants (2) smile behind them. 4 characters | new |
| 18 | Night, Sinbad's garden in Baghdad, stars and a crescent moon: Sinbad (1) sits on the cushions on the red rug, stretching and yawning a big sleepy yawn; Hasan (1), the grandmotherly neighbour (1) and the girl (1) sit with him, each holding a sparkling diamond, smiling. No lamps or flames. 4 characters | new |
| Back cover | Bedtime style (`prompts.md`), an epilogue in Sinbad's garden: the top two thirds a calm deep-blue night sky with a few small soft stars and a pale crescent moon near the top corner, and the Roc (1), small and far away, gliding past the moon; at the bottom edge Sinbad (1) is asleep on the cushions on the red rug, eyes closed, a peaceful smile, his white turban resting beside him with one diamond glinting on it. Both inside the bottom fifth (Sinbad) and the top corner (the Roc); the whole middle stays quiet and open for the credit lines. 2 characters, no words | new |

Check (dino-storytelling section 4):

- [x] Every page's picture differs from its neighbours (place, action or who is there).
- [x] No page needs two pictures.
- [x] Every character, whole (feet, tails and held things included), and the action fit in the top 68% of a 3:4 portrait picture (the prompt asks for 32% free at the bottom; the picture check passes at 27%).
- [x] Each character's look is fixed in the line-up, not invented per page.

The last item is ticked for the plan: every look is fixed in the character lines above, and the illustrator draws one line-up from them
(Sinbad, Hasan, the two diamond merchants, the two ship merchants, the neighbour and the girl, the Roc, the eagle) before any page.

Notes for the illustrator:

- Scale is the hard part: the Roc is enormous (Sinbad reaches her ankle) but soft and gentle; the eagle is big but far smaller than the Roc;
  the egg is taller than a house. Say "a kind, gentle giant bird, beak closed, nobody is scared".
- Flying pages (cover, 9, 15): Sinbad is tied on with the white turban cloth and is laughing; never let him look as if he is slipping or
  falling; keep the drop soft (clouds, sea, a far sunny valley), never a sheer view straight down. The eagle's claws hold only the meat.
- Cover and pages 8, 9, 14, 15 and 16: Sinbad is bareheaded (short black hair) because the turban cloth is in use (page 16: loose in his hand); on every other page it is on his head.
- Many pages have one or two characters (Sinbad alone on the island and in the valley). If Gemini refuses a small scene, add birds in the sky
  or butterflies by the spring (island) as scenery, never another person.
- Place sheets: the green island clearing with the egg (pages 5-8), the diamond valley (pages 10-14), the mountaintop (pages 16-17).
- Page 12: the three faces at the cliff edge are tiny and far up; ask for "small and far away", so they do not count as large figures.
- Ask in every prompt for "no weapons, no swords, no knives, no snakes, no blood, no fire or flames, no skulls or bones" and "no text, letters,
  words, sound effects or writing anywhere".

## Check results

(none yet: no pictures drawn)
