# Golbaghali Kitten: art record

Store story (stem `gol-baghali-cat`, version 1, added 2026-12-01), ages 2-5 (the youngest readers: owner, 2026-12-01, "it is for little
ones"), author Ashkan Sirous, credit "A picture book from Dino: Kids Books & Stories" (not "free to share": the song's public-domain status
is not settled, see `docs/books/gol-baghali-cat/original.md`). `storyBy`: `"traditional"`, `retold: true`, settled (owner, 2026-12-02): Soudabeh
Salem gets a thanks line only (see *Back-cover thanks* below), not a `storyBy` credit.

**Status (2026-12-02): `transcribed` round 5 (refrains: the narrator's step sound, then her shoe line on pages 3, 5, 7, 9, 11, 13; page 13 picture matches; round 3 added Mama on page 1, the basket of greens on page 6 and the name Golbaghali; round 2 fixed pages 4, 6, 8, 10, 11, 13).** English and Farsi written; no other translation, no audio, no pictures. Every page, the cover
and the back cover need a new picture.

**14 pages**, one action each (`dino-storytelling` skill).

## The owner's request (2026-12-01)

The Persian children's song «یه گربه بود گل باقالی»: a patchy cat walks to the grocer's; her white shoes turn red, then green; after each
colour the step-sound line comes again. The owner added two verses: blueberries turn the shoes blue, then a jub (street water channel) makes
them wet and the step sound becomes «شَلَپ شَلَپ شَلَپ». For little ones: very simple words, lots of repetition, a song that **both the narrator
and the cat sing**, rhyming in every language, and the question-and-answer game ("What colour did her shoes turn? Blue!") kept for kids to
shout along. The Farsi is the source; the English is a rhyming translation of it.

## The song's shape: narrator, then the cat (why)

The reader plays **one voice per line**; it has no narrator-and-character unison. Evidence: every clip is one Gemini TTS voice
(`tools/dino/premade-audio/adapter_gemini.py`, "single speaker"); a chorus line ("everybody sang", "they said together") is attributed to
the narrator and can only be re-voiced as **one** character with an `as` line entry in `audio-cast.json`
(`tools/dino/premade-audio/README.md`, *`as`*; Happy Birthday Seagull's "everybody sang" is read by the narrator, its `voices.md`). "sang" is
an English speech verb (`src/Dino/DinoReader.Core/EnglishRules.cs`), and a tag on its own line before the quote is attributed to that
speaker (Love from Seagull Island's speaker-first format, PR #1493; this book's `dump-sentences` gives every quote to Golbaghali).

So the song goes **call and answer**: the narrator sings the verse and the sound of her feet («تَق تَق», on the wet pages «شَلَپ شَلَپ شَلَپ»);
then, on the refrain pages, the tag "Golbaghali sang:" stands on its own line and the cat sings her love line for her shoes (owner,
2026-12-02). The cat never sings the step sound. She also sings her own line on pages 1 and 12. Farsi
reads «گُل‌باقالی خوند: «...»» with no ‖ entries (no dialogue line needs a join: `speaker-first-lines` wrote 0, `check-speaker-first`
passes).

**For the voice pass:** the narrator's style and the cat's direction should ask for a gentle, sing-song nursery-rhyme delivery (sung, not
read), the same tune on every refrain.

## Refrains (the song line repeats with the colour; the shoe-sound line varies by page as listed below)

- The shoe sound (owner, 2026-12-02, after hearing the Farsi audio): the first time says "this is how it sounded", later times "it went"; the
  wet shoes change the sound, and the shoes are still wet after the wash. Each wording is its own English sentence, because translations are matched
  sentence by sentence.
  - Narrator, page 3: "And this was the sound of her feet on the street: tap, tap, tap!" / «صدای پاش این‌جوری بود: تَق تَق تَق!»
  - Narrator, pages 5, 7, 9: "And her feet on the street went: tap, tap, tap!" / «صدای پاش می‌اومد: تَق تَق تَق!»
  - Narrator, page 11 (just got wet): "And now her feet on the street went like this: squish, squish, squish!" / «صدای پاش این‌جوری شد: شَلَپ شَلَپ شَلَپ!»
  - Narrator, page 13 (still wet from the wash): "And her feet on the street went: squish, squish, squish!" / «صدای پاش می‌اومد: شَلَپ شَلَپ شَلَپ!»
- Farsi only (owner, 2026-12-02): after the colour on pages 4, 6, 8 (not 10) the narrator adds «ناراحت شد؟ نه! گریه کرد؟ نه!»; after "white
  again" on page 13 (the wash page) «خوشحال شد؟ بَـــله! خندید؟ بَـــله!»; the last purr is «خُرخُر، خُرخُر، خُرخُر.»
- Cat, every refrain page: "Golbaghali sang:" / «گُل‌باقالی خوند:», then the shoes of that moment: "My white shoes! I love them so!"
  «کفش سفیدم! دوسش دارم!» (pages 3 and 13), "My red shoes! ..." «کفش قرمزم! دوسش دارم!» (5), "My green shoes! ..." «کفش سبزم! دوسش دارم!»
  (7), "My blue shoes! ..." «کفشم آبیه! دوسش دارم!» (9, the owner's wording), "My wet shoes! ..." «کفش خیس من! دوسش دارم!» (11, the owner's wording «کفش خیس
  من», not «خیسم»). The owner's words (2026-12-02).
- Verse lead, pages 4, 6, 8, 10: "As she was walking along, her feet went into ..." / «همینطور که داش راه می‌رفت، پاش رفت تو ...»
  («داش» is the owner's spoken form of «داشت», kept as written).
- The game, pages 4, 6, 8: "What colour did her shoes turn?" / «کفشاش چه رنگی شد؟», answered "Red!" «قرمز!», "Green!" «سبز!», "Blue!"
  «آبی!». In English each cause rhymes with its colour (shed/Red, seen/Green, new/Blue) so little ones can guess; in Farsi the cause
  echoes it (ریز/قرمز and تمیز/سبز on a z, بلوبری/آبی).

Rhymes: English alley/Golbaghali, door/before (page 1), neat/feet, feet/street, street/no/toe, doo/new (page 13), row/slow; the cat's "I love them so!" answers "oh no!/toe" and "slow". Farsi: باقالی/بقالی (song), داد/شاد (page 1), بود/بود (song, and page 2's
«چه ناز بود»), آب/شَلَپ (owner's verse), صابون/اولشون (page 13), آفتاب/خواب (page 14). No ALL-CAPS anywhere.

## Gentle story (rule 1, Decision 130)

- Colour causes (nothing looks ruined; only her shoes change colour): tiny strawberries in a strawberry patch by a shed (song), a basket of fresh greens and herbs (song), a bowl of blueberries on a doorstep (owner), a shallow
  jub only paw-deep (owner). Nothing hot, sharp or harmful; the cat is surprised, never hurt or upset.
- The washing (page 13) is in a small tub of **cool** soapy water outdoors; no tap, kettle or stove, no steam.
- The milk is a cold bottle; nobody drinks or eats on any page.

## Speakers and animals

One speaker: **Golbaghali** (a cat), spelled the same in every tag. Her name says no animal, so `book.json` `animals` maps
`"Golbaghali": "Cat"`; the app may add a "meow" after her lines now and then (Slice 117). The grocer (a goat, page 12) and Mama (a cat, page 1)
never speak, so they are not in `characters` or `cast`.

## Voices (Slice 156; `book.json` `cast`)

- **Golbaghali = `kitten`** (Curious Kitten, "tiny and purry", bf_lily, Small): a little girl cat who sings; Female, Child, Bright +
  Bouncy. The only speaker, so no clash.
- **Clip voices (owner picks, 2026-12-02, `voices.md`):** narrator English Hali, narrator Farsi Sulafat; Golbaghali Zephyr in both languages.
  English cast `audio-cast.json`, Farsi cast `audio-cast.fa.json`.
- The grocer (silent), suggestion only if he ever gets a line: `bear` (Grandpa Bear, "deep and kind"; Male, Old, Warm + Soft).

## Names in the Farsi (glossary, `docs/books/fa-glossary.md`)

Golbaghali is «گُل‌باقالی» (Gol-bāghāli) on every page; the sound «تَق» carries its vowel mark (tagh), and so does «شَلَپ» (shalap). «بقالی»، «سفیدم» and «دوسش دارم» are plain, as
the owner wrote them. Titles (owner, 2026-12-01): English "Golbaghali Kitten" (`book.json` `title`); Farsi «یه گربه بود گُل‌باقالی» (the song's
first line), ages 2-5. `titles.json` is written with the other 13 translations, after `text-approved`; the Farsi title goes in it then.

## Style

Children's picture book illustration, soft watercolour and coloured pencil, warm gentle colours, simple rounded shapes, no text or letters
anywhere. Portrait 3:4. Every page: the bottom 32% is scene, every character whole above 68%.

## Characters

- **Golbaghali (the cat):** a small, round young cat, the main character. A calico ("gol baghali") coat: white with big soft patches of
  orange and black (a black patch over her left ear and eye, an orange patch on her back, an orange-and-black striped tail), pink nose, big
  round green eyes, white whiskers. She walks on **all four paws** and wears **four little round-toed lace-up canvas shoes** with white
  rubber soles and white laces, one on each paw. **The shoes' colour is the story:** white (cover, pages 1-3, 13 after washing, 14 and the
  back cover), red (pages 4-5), green (pages 6-7), blue (pages 8-9), blue and dripping wet (pages 10-12). All four shoes are always the same
  colour. Her prop: a small **yellow cloth shopping bag** on a strap across her chest, resting on her side (empty until the milk on page 12).
  No collar, no bell, no clothes besides the shoes and bag.
- **Mama (page 1 only, silent):** Golbaghali's mother, a grown cat about twice her size, standing upright in the blue front door. A plain
  soft grey coat with a white chest and white paws (no calico patches, so she never looks like Golbaghali), amber eyes, **nothing on her head** (no
  headscarf, hat or veil: owner, 2026-12-02, "why the fuck the mom has a fucking headscarf") and a lavender apron. Her prop: none; one paw raised, waving. No shoes.
- **The grocer (page 12 only, silent):** a kind old grey goat, standing upright behind his counter, about twice the cat's height. A short
  white beard, small curved horns, little round glasses, a long **green apron** over a white shirt. His prop: the small glass bottle of milk
  with a blue cap he hands her (plain, no label or writing).

Sizes: Golbaghali about knee-high to the goat; the goat a grown-up's height.

**Saved sheets (2026-12-02, awaiting the owner's approval; originals only, `characters/`):** `golbaghali.jpg` (all pages),
`mama.jpg` (page 1), `grocer.jpg` (page 12), `lineup.jpg` (the line-up to paste on every page; drawn as one row, not rescaled).
Place sheets: `place-home.jpg` (pages 1-2, 13-14, back cover), `place-alley.jpg` (cover, pages 3-11).

There are no other characters: no people, birds or other animals in any picture.

## Places (the same in every picture)

- **Home courtyard (pages 1-2, 13-14, back cover):** a small Persian courtyard house: warm yellow-brick walls, a bright **blue
  wooden front door** with a round knocker, two pots of red geraniums, three low steps, a little wooden gate to the alley. No pool or pond.
  Place sheet `characters/place-home.jpg`.
- **The alley (cover, pages 3-11):** a narrow, sunny Persian alley (kucheh) of warm yellow-brick walls with a few wooden doors, a green tree
  leaning over a wall. Along one side runs a **shallow jub**, a narrow open water channel lined with stones, a little clear water only
  paw-deep. Along the way, in this order: a **strawberry patch** of tiny red strawberries beside a little wooden shed (page 4), a **wide, low wicker
  basket of fresh green herbs and greens** (sabzi) set on the ground by a doorway (page 6), a **doorstep with a bowl of blueberries** set on it (page 8), the place where the jub's water spreads a
  little (page 10), and at the far end the **corner grocery** with fruit crates outside. Place sheet `characters/place-alley.jpg`.
- **Inside the grocery (page 12):** a small cosy shop: a wooden counter, shelves of plain jars and boxes (no labels, no writing), crates of
  apples and oranges, a scale on the counter. No signs or letters anywhere.

## Picture plan

| Page | The one action, who (count), where, time of day | Picture |
|---|---|---|
| Cover | Sunny morning, in the alley: Golbaghali (1) trots towards us on all fours in four **white** shoes, yellow bag on her side, mouth open singing happily; the corner grocery small at the far end. 1 character | new |
| 1 | Sunny morning, in the home courtyard: Golbaghali (1) skips happily out of the blue front door onto the top courtyard step, bag on her side, singing, while Mama (1) stands in the doorway behind her and waves. Her four little white shoes wait on the step beside her (she puts them on in page 2). 2 characters | new |
| 2 | Morning, on the courtyard steps: Golbaghali (1) sits and pulls the fourth little **white** shoe onto a back paw; the other three paws already wear white shoes. 1 character | new |
| 3 | Morning, in the alley near her gate: Golbaghali (1) walks on all fours in four **white** shoes, head up, singing, with a proud glance down at her shoes, two or three small musical notes in the air (no letters). 1 character | new |
| 4 | Morning, in the alley by the strawberry patch next to a little wooden shed: Golbaghali (1) stands with all four paws among tiny strawberries, all four shoes now red, looking down in surprise. Nothing looks ruined or sad: the strawberry patch stays neat and whole; only her shoes change colour. 1 character | new |
| 5 | Morning, further along the alley, the strawberry patch behind her: Golbaghali (1) walks happily in four **red** shoes, singing. 1 character | new |
| 6 | Late morning, in the alley by a doorway: Golbaghali (1) stands with all four paws in a wide, low wicker basket full of fresh green herbs and leafy greens set on the ground, a few leaves stuck to her shoes, her shoes now green, looking down, curious. Nothing looks ruined or sad: the basket stays neat and full; only her shoes change colour. 1 character | new |
| 7 | Late morning, further along the alley, the basket of greens behind her: Golbaghali (1) walks happily in four **green** shoes, singing. 1 character | new |
| 8 | Late morning, at a doorstep: Golbaghali (1) has stepped with all four paws into a big wide bowl of blueberries on the step, her shoes now blue, eyes wide. Nothing looks ruined or sad: the bowl stays neat and full, no berries spilled; only her shoes change colour. 1 character | new |
| 9 | Late morning, further along the alley, the doorstep behind her: Golbaghali (1) walks happily in four **blue** shoes, singing. 1 character | new |
| 10 | Late morning, by the jub: Golbaghali (1) stands with all four paws in the jub, the shallow clear stream by the street (paw-deep), a few droplets splashing up, her blue shoes wet, mouth in a little "oh no" O, surprised, not upset. 1 character | new |
| 11 | Late morning, in the alley near the corner grocery: Golbaghali (1) walks in dripping-wet **blue** shoes, little splashes under her paws and a trail of wet paw prints behind her, singing. 1 character | new |
| 12 | Midday, inside the grocery: the grocer (1, the goat) leans over the counter and hands Golbaghali (1) the small bottle of milk; she reaches up for it, smiling, wet blue shoes. 2 characters | new |
| 13 | Afternoon, in the home courtyard: Golbaghali (1), in four clean **white** shoes, happily trots and dances round the small tin tub of cool soapy water, singing, music notes and soap bubbles floating in the air (no letters). 1 character | new |
| 14 | Golden late afternoon, on the courtyard steps: four clean **white** shoes stand drying in a row in the sun; Golbaghali (1) is curled up asleep beside them on a soft cushion, the milk bottle by her. 1 character | new |
| Back cover | Bedtime style (`prompts.md`), the evening after. A full courtyard scene filling the whole picture edge to edge (owner, 2026-12-02: "the image should not be half"): the yellow-brick courtyard house with its blue door and window, a small tree or vine over the wall, geranium pots, the stone step and paving down to the bottom edge, a soft dusk sky with a few stars and a pale crescent moon above the roof. The middle is calm background (house wall, door, window), never a character and never empty sky or a blank wash. Golbaghali (1) small, asleep curled beside four white shoes in a row in a bottom corner (bottom-right after the 2026-12-02 mirror that put her face patches the line-up's way round). 1 character, no words, no lamps or flames | redraw (owner, 2026-12-02) |

### Picture-plan checklist (`dino-storytelling` section 4)

- [x] Every page's picture differs from its neighbours (place, action or who is there): stepping in pages show the cause close up, the
      walking pages the new shoe colour further along with the cause behind; home, alley, shop and home again.
- [x] No page needs two pictures.
- [x] Every character, whole (feet, tails and held things included), and the action fit in the top 68% of a 3:4 portrait picture (the
      bottom 32% is alley stones, courtyard tiles or shop floor).
- [x] Each character's look is fixed in the line-up, not invented per page (the shoe colour per page is listed above).

## Back-cover thanks (owner, 2026-12-02; moves into `book.json` `thanksByLanguage` when Slice 494 is built)

The owner asked for the text now and for Slice 494's code later ("if it is planned, it is good enough! you just add the fucking text"). It is kept here, not in `book.json`, because today's BookBuilder rejects the unknown field and every audio and check tool stops on it. Slice 494's build copies this block into `book.json` as is.

```json
{
  "en": "With thanks to Soudabeh Salem, who composed the music for this old rhyme and brought it to children's hearts. Listen to her song: search for \"Ye Gorbe Bud\".",
  "ar": "مع الشكر لسودابه سالم، التي لحّنت هذه الأنشودة القديمة وأوصلتها إلى قلوب الأطفال. استمعوا إلى أغنيتها: ابحثوا عن «Ye Gorbe Bud».",
  "da": "Tak til Soudabeh Salem, som komponerede musikken til dette gamle rim og bragte det ind i børnenes hjerter. Lyt til hendes sang: søg efter »Ye Gorbe Bud«.",
  "de": "Mit Dank an Soudabeh Salem, die die Musik zu diesem alten Kinderreim komponiert und ihn in die Herzen der Kinder gebracht hat. Hör dir ihr Lied an: Such nach „Ye Gorbe Bud“.",
  "es": "Gracias a Soudabeh Salem, que compuso la música de esta vieja rima y la llevó al corazón de los niños. Escucha su canción: busca «Ye Gorbe Bud».",
  "fa": "با سپاس از سودابه سالم که برای این ترانه‌ی قدیمی آهنگ ساخت و آن را به دل بچه‌ها رساند. آهنگش را گوش کنید: «یه گربه بود» را جستجو کنید.",
  "fi": "Kiitos Soudabeh Salemille, joka sävelsi tämän vanhan lorun ja toi sen lasten sydämiin. Kuuntele hänen laulunsa: hae nimellä ”Ye Gorbe Bud”.",
  "fr": "Merci à Soudabeh Salem, qui a composé la musique de cette vieille comptine et l'a portée jusqu'au cœur des enfants. Écoutez sa chanson : cherchez « Ye Gorbe Bud ».",
  "ja": "このふるいわらべうたにメロディーをつけ、こどもたちのこころにとどけてくれたソウダベ・サーレムさんに、かんしゃをこめて。うたをきいてみてね。「Ye Gorbe Bud」でけんさくしてね。",
  "nb": "Takk til Soudabeh Salem, som komponerte musikken til dette gamle rimet og brakte det inn i barnas hjerter. Hør sangen hennes: søk etter «Ye Gorbe Bud».",
  "nl": "Met dank aan Soudabeh Salem, die de muziek bij dit oude rijmpje componeerde en het in de harten van kinderen bracht. Luister naar haar lied: zoek op ‘Ye Gorbe Bud’.",
  "pt": "Com agradecimento a Soudabeh Salem, que compôs a música desta cantiga antiga e a levou ao coração das crianças. Ouça a música dela: procure por “Ye Gorbe Bud”.",
  "ru": "Спасибо Судабе Салем, которая сочинила музыку к этому старинному стишку и донесла его до детских сердец. Послушайте её песню: найдите «Ye Gorbe Bud».",
  "sv": "Tack till Soudabeh Salem, som komponerade musiken till den här gamla ramsan och förde den till barnens hjärtan. Lyssna på hennes sång: sök efter ”Ye Gorbe Bud”.",
  "zh": "感谢苏达贝·萨勒姆为这首古老的童谣谱曲，把它送进了孩子们的心里。听听她的歌吧：搜索“Ye Gorbe Bud”。"
}
```

## Characters accepted by the owner

2026-12-02, owner: "ok, this works start drawing" (after the Mama redraw). Accepted: `characters/golbaghali.jpg`,
`mama.jpg` (bare head, redrawn 2026-12-02), `grocer.jpg`, `lineup.jpg` (redrawn 2026-12-02), `place-home.jpg`,
`place-alley.jpg`. No character ever wears a scarf (owner, 2026-12-02).

## Check results

| Page | File | Result | Notes |
|---|---|---|---|
| sheets | golbaghali.jpg | accepted | Calico, four white shoes, yellow bag; front/side/back + 3 faces. |
| sheets | mama.jpg | accepted (redrawn 2026-12-02) | Owner rejected the headscarf. New sheet: bare head, nothing on it, grey, white chest and paws, lavender apron, amber eyes, upright, no shoes. Old sheet backed up to previous/mama-old.jpg. |
| sheets | grocer.jpg | accepted | Old grey goat, beard, horns, round glasses, green apron; the drawing added dark trousers. |
| line-up | lineup.jpg | accepted (redrawn 2026-12-02, try 1) | Three characters, Mama bare-headed, sizes right, nothing below the 73% line. Old line-up backed up to previous/lineup-old.jpg. |
| place | place-home.jpg | accepted | No characters, no text, no pool; blue door, geraniums, steps, gate. |
| place | place-alley.jpg | accepted | No characters, no text; jub, strawberries, basket, blueberry bowl, grocery at the end. |

### Picture checks (finish, 2026-12-02; page | attempt | result | notes)

**g1** (page 1 rows superseded by g3 cand-1; g1 page 3 candidate is page 3 as accepted in g3)
| cover | 1 | accepted | 1 cat, white shoes, yellow bag, alley with jub, grocery small at far end, no text, feet above line70 |
| 1 (superseded by g3) | 1 | rejected | Golbaghali's front paw and the shoes on the step cross the line70 (paw ~885 vs 876); only 3 shoes visible. Mama, blue door, geraniums, gate fine |
| 1 (superseded by g3) | 2 | rejected | six shoes instead of four, shoes straddle line70 on the lower step, Golbaghali upright on hind legs (should be on all fours); characters themselves above line |
| 1 (superseded by g3) | 3 | accepted | 2 characters (grey Mama in lavender scarf waving from blue door, Golbaghali on all fours, bare paws, yellow bag), four white shoes on the step; both characters end above line70 (paw ~862 vs 876); the shoes on the step straddle the line (props, not characters) |
| 2 | 1 | rejected | 1 cat, good scene, but her shoes (bottom ~897) cross the red line (876); only 2 shoes visible |
| 2 | 2 | accepted | 1 cat, sits on step pulling a white shoe on, one white shoe on the other visible paw, yellow strap across chest (bag tucked behind), courtyard matches place sheet; everything above line70 |

**g2**
| 5 | 1 | accept | cat whole above 73% line, 3 of 4 red shoes visible (4th hidden by body), singing, strawberry patch behind; note: a basket of greens sits by the right door (foreshadows p6) | line70 pass |
| 6 | 1 | accept | all 4 paws in full wicker basket of greens, 4 green shoes, looking down curious, cat above 73% line (basket rim only just under) | line70 pass |
| 7 | 1 | reject | cat tiny in far distance, basket of greens in front of her not behind; sizes inconsistent with p5/p6 | line70 pass |
| 7 | 2 | accept | 4 green shoes counted, singing, whole above 73% line, basket of greens beside/behind her at right | line70 pass |
| 8 | 1 | reject | feet and shoes below the 73% line (~77%); two bowls, berries spilled |
| 8 | 2 | candidate, not renamed (stopped by coordinator) | passes line70; one bowl, blue shoes; only front paws in bowl, one stray berry; saved as cand-8.jpg |

**g3**
| 3 | g1 cand-3 | accepted | 1 cat, 4 white shoes, yellow bag strap, alley with jub, grocery far end, two notes, no text/scarf; feet ~858 above line70 (876) |
| 8 | g2 cand-8 | rejected | only front paws in the blueberry bowl, hind paws on the stones; plan says all four paws in the bowl |
| 1 | g3 cand-1 | accepted | Mama bare-headed grey, lavender apron, waving from blue door, no scarf; Golbaghali barefoot with yellow bag; 4 white shoes on steps; characters above line70 (her paws ~870 vs 876) |
| 4,8,9 | - | not drawn | account 1 (ashkan.sirous) at Limit reached, resets 7:05 AM; account 2 (elinsoftuk) shows a first-use "Creating content from images and files" Agree/Cancel consent notice, not accepted without the owner |
| 4 | g3 cand-4 try1 | rejected | cat stands on the stones beside the patch, not among the strawberries; the page-6 basket of greens already in the picture |
| 4 | g3 cand-4 try2 | accepted | 1 cat, 4 red shoes, standing in the strawberry bed, shed, yellow bag, no text/scarf; feet ~780 above line70 (876) |
| 8 | 1 | accepted | 1 cat, all four paws in a wide bowl of blueberries, 4 blue shoes, no text/scarf; feet ~660 above line70 (876) |
| 9 | 1 | accepted | 1 cat walking and singing, 4 blue shoes, doorstep with blueberry bowl behind, no text/scarf; feet ~715 above line70 (876) |

**g4**
| 10 | 1 | rejected | line70: all four shoes and paws below the 73% line (feet at ~78-80%); otherwise fine (1 cat, blue wet shoes, no scarf, no text) |
| 10 | 2 | accepted | line70 pass (feet at ~62%), 1 cat, 4 blue wet shoes in the jub, bag on strap, no scarf, no text |
| 11 | - | not drawn | first account at Limit reached (resets 7:05 AM); other account (elinsoftuk, /u/2) shows a consent dialog "Creating content from images and files" (Agree/Cancel); not accepted by me, owner must accept |
| 11 | 1 | accepted | line70 pass (feet just above red line), 1 cat, blue wet shoes, wet prints, grocery at far end, no scarf, no text |
| 12 | 1 | accepted | line70 pass (feet ~67%), cat + grocer goat (2 characters), blue wet shoes, milk bottle blue cap no label, blank jar labels no text, no scarf |
| 13 | 1 | accepted | line70 pass (feet ~67%), 1 cat, 4 white shoes, tin tub with soap bubbles, notes, courtyard as sheet, no scarf, no text |
| 14 | 1 | accepted | line70 pass; 1 cat asleep on cushion, 4 white shoes, bag, milk bottle, no scarf, no text |

**back cover**
| back | 1 | accepted | 1 calico cat asleep, four white shoes in a row, blue door, geranium pot, crescent moon and stars, no scarf, no words, middle open; saved untouched as high-res/back-cover.jpg, app copy back-cover.jpg |

## Accepted by the user

| page | file | bytes | date |
|---|---|---|---|
| 11 | 11.jpg (from D:/dino-work/gol-baghali-cat/r5/cand-11.jpg) | 3458844 | 2026-12-02 ("11 is good! alley is right") |

**Review redraws (finish r2, 2026-12-02; accepted file per page; from r1, r2, r4, r5, r6 checks.md)**
| 1 | r1 try1 | rejected | only 3 white shoes visible (plan: 4) |
| 1 | r1 try2 | rejected | 4 shoes but two look blue, on the lower step across line70; Golbaghali far too small (~15%) |
| 1 | r1 try3 | accepted (installed as 1.jpg) | exactly 4 white shoes in one row on top step, above line70; Mama bare head, lavender apron, waving; no scarf; Golbaghali ~27% height |
| 2 | r1 tries 1-3 | rejected | only 2 white shoes visible |
| 2 | r4 tries 2-4 | rejected | 2-3 shoes visible, or paws below line70 |
| 2 | r6 try3 (tries 1-2: Gemini "can't edit images" refusal; try 3 words only) | accepted (installed as 2.jpg) | 1 cat, side view, 4 white shoes all visible, yellow bag, nothing on head, courtyard, everything above line70 |
| 5 | r2 try1 | accepted (installed as 5.jpg) | 1 small cat, 4 red shoes, singing, strawberry patch+shed+grocery, line70 pass; a tall basket of greens by the right door |
| 7 | r2 try1 | rejected | two baskets; feet ~72% borderline |
| 7 | r2 try2 | accepted (installed as 7.jpg) | small cat, one basket, green shoes, feet just above the line |
| 10 | r2 try1 | rejected | cat tiny, wet feet touch the 73% line |
| 10 | r2 try2 | accepted (installed as 10.jpg) | small cat in the jub, four wet blue shoes, feet ~66%, above line |
| 9 | r4 try1 | accepted (installed as 9.jpg) | 1 cat, 4 blue shoes, wide shallow bowl as page 8, singing notes, doorstep behind, above line, no scarf, no text |
| 11 | r5 tries 1-2 | refused ("can't edit images") | chat spoiled |
| 11 | r5 try3 (cand-11.jpg) | accepted by the owner by name (2026-12-02, "11 is good! alley is right"; installed as 11.jpg) | alley, shed and strawberries on right, wet trail, no scarf; checker noted the front shoe bottom crosses the 73% line and she is larger than on page 3, owner accepted it anyway |
| 14 | r5 tries 1-3 | not drawn (refused) | page 14 stays as it was (passed review) |
| 9 | r8 try 2 (try 1 refused with attachments; try 2 text-only) | accepted (installed as 9.jpg) | 1 cat, 4 blue shoes, yellow bag, notes, alley, brown door + stone step + blueberry bowl, jub, paws above 73% line, no scarf, no text |
| 9 | r9 try1 (elinsoftuk, text-only) | rejected | face markings flipped (black on viewer's right) |
| 9 | r9 try2 (text-only) | accepted (installed as 9.jpg) | black patch viewer's left, orange right; wide shallow brown bowl on beige step behind her; 1 cat, 3 blue shoes visible (4th hidden), yellow bag, notes, cobbles to bottom, paws above 73% line, no scarf, no text |
| Back cover | bc2 (owner redraw 2026-12-02) try 1 (text-only, new chat; the attached try was refused "can't edit images") | accepted by checker (installed as back-cover) | full courtyard edge to edge, sky only top ~20%, middle is wall/door/window, 1 cat asleep bottom-left beside 4 white shoes, no scarf, no lamp or flame, no text; thin white paper margin around the picture |
| Back cover | bc2 try 1, edited by the coordinator after review 4 (2026-12-02) | margin cropped off (4.5% each side, rescaled) and the picture mirrored; backups in `D:/dino-work/gol-baghali-cat/previous/finish-bc2b/` | review 4 failed it for the white margin and the face patches flipped (orange left); mirrored, black is on the viewer's left as in the line-up and the tail is striped orange and black; cat now bottom-right, middle third still wall, door and window |
| Back cover | bc2 try 1, second coordinator crop after review 5 (2026-12-02) | 14 px off each side and 19 px off top and bottom of the high-res, rescaled to 1792x2400, app copy remade; backups in `D:/dino-work/gol-baghali-cat/previous/finish-bc2c/` | review 5 passed the scene but found the old paper frame's pencil line at x≈3-9 and x≈1783-1789; edges now sky, wall and courtyard colour |
| 9 | r10 try1 (elinsoftuk, text-only) | PASS (installed as 9.jpg, finish r6; old files in `D:/dino-work/gol-baghali-cat/previous/finish-r5/`) | black patch viewer's left, orange right; tail striped orange/black with black tip; small shallow brown bowl level-full of tiny berries on doorstep beside door (beside her, not behind); 1 cat, 4 blue shoes, yellow bag, notes, jub, cobbles, paws above 73% line, no scarf, no text |
| 9 | r11 try1 (elinsoftuk /u/2, text-only after 'can't edit images' with attachments) | PASS (installed as 9.jpg, finish r7; old files in `D:/dino-work/gol-baghali-cat/previous/finish-r6/`) | yellow-brick alley, arched doors with ring knockers, fanlight, leaning tree, shed, grocery far end, jub middle-left, cobbles; black patch viewer's left, orange right, striped tail black tip; 1 cat, 4 blue shoes, bag, notes, small blueberry bowl on doorstep behind her; paws above line70; no scarf, no text |
