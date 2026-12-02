# Golbaghali Kitten: art record

Store story (stem `gol-baghali-cat`, version 1, added 2026-12-01), ages 2-5 (the youngest readers: owner, 2026-12-01, "it is for little
ones"), author Ashkan Sirous, credit "A picture book from Dino: Kids Books & Stories" (not "free to share": the song's public-domain status
is not settled, see `docs/books/gol-baghali-cat/original.md`). `storyBy`: `"traditional"`, `retold: true`, **provisional** until the owner
says whether the song has a known writer (a 2021 recording "Ye Gorbe bud" by Soudabeh Salem may be it; see original.md).

**Status (2026-12-02): `transcribed` round 5 (refrains: the narrator's step sound, then her shoe line on pages 3, 5, 7, 9, 11, 13; page 13 picture matches; round 3 added Mama on page 1, the basket of greens on page 6 and the name Golbaghali; round 2 fixed pages 4, 6, 8, 10, 11, 13).** English and Farsi written; no other translation, no audio, no pictures. Every page, the cover
and the back cover need a new picture.

**14 pages**, one action each (`dino-storytelling` skill).

## The owner's request (2026-12-01)

The Persian children's song «یه گربه بود گل باقالی»: a patchy cat walks to the grocer's; her white shoes turn red, then green; after each
colour the step-sound line comes again. The owner added two verses: blueberries turn the shoes blue, then a jub (street water channel) makes
them wet and the step sound becomes «شالاپ شالاپ». For little ones: very simple words, lots of repetition, a song that **both the narrator
and the cat sing**, rhyming in every language, and the question-and-answer game ("What colour did her shoes turn? Blue!") kept for kids to
shout along. The Farsi is the source; the English is a rhyming translation of it.

## The song's shape: narrator, then the cat (why)

The reader plays **one voice per line**; it has no narrator-and-character unison. Evidence: every clip is one Gemini TTS voice
(`tools/dino/premade-audio/adapter_gemini.py`, "single speaker"); a chorus line ("everybody sang", "they said together") is attributed to
the narrator and can only be re-voiced as **one** character with an `as` line entry in `audio-cast.json`
(`tools/dino/premade-audio/README.md`, *`as`*; Happy Birthday Seagull's "everybody sang" is read by the narrator, its `voices.md`). "sang" is
an English speech verb (`src/Dino/DinoReader.Core/EnglishRules.cs`), and a tag on its own line before the quote is attributed to that
speaker (Love from Seagull Island's speaker-first format, PR #1493; this book's `dump-sentences` gives every quote to Golbaghali).

So the song goes **call and answer**: the narrator sings the verse and the sound of her feet («تَق تَق», on the wet page «شالاپ شالاپ»);
then, on the refrain pages, the tag "Golbaghali sang:" stands on its own line and the cat sings her love line for her shoes (owner,
2026-12-02). The cat never sings the step sound. She also sings her own line on pages 1 and 12. Farsi
reads «گُل‌باقالی خوند: «...»» with no ‖ entries (no dialogue line needs a join: `speaker-first-lines` wrote 0, `check-speaker-first`
passes).

**For the voice pass:** the narrator's style and the cat's direction should ask for a gentle, sing-song nursery-rhyme delivery (sung, not
read), the same tune on every refrain.

## Refrains (identical every time, only the colour changes)

- Narrator, pages 3, 5, 7, 9, 13: "And this was the sound of her feet on the street: tap-tap, tap-tap!" / «صدای پاش اینجوری بود: تَق تَق، تَق تَق!»
- Narrator, page 11 (wet shoes, the owner's line): "And this was the sound of her feet on the street: splish-splash!" / «صدای پاش اینجوری
  بود: شالاپ شالاپ!»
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
«چه ناز بود»), آب/شالاپ (owner's verse), صابون/اولشون (page 13), آفتاب/خواب (page 14). No ALL-CAPS anywhere.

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

Golbaghali is «گُل‌باقالی» (Gol-bāghāli) on every page; the sound «تَق» carries its vowel mark (tagh). «شالاپ»، «بقالی»، «سفیدم» and «دوسش دارم» are plain, as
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
  soft grey coat with a white chest and white paws (no calico patches, so she never looks like Golbaghali), amber eyes, a **lavender
  headscarf** and a lavender apron. Her prop: none; one paw raised, waving. No shoes.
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
| Back cover | Bedtime style (`prompts.md`), the evening after: the top two thirds a calm, soft dusk sky with a few small stars and a pale crescent moon, the whole middle open for the credit lines; at the bottom edge, on the courtyard step by the blue door, four white shoes in a row and Golbaghali (1) asleep curled beside them, a geranium pot at one side. 1 character, no words, no lamps or flames | new |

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

## Check results

| Page | File | Result | Notes |
|---|---|---|---|
| sheets | golbaghali.jpg | accepted | Calico, four white shoes, yellow bag; front/side/back + 3 faces. |
| sheets | mama.jpg | accepted | Grey, white chest and paws, lavender scarf and apron, upright, no shoes. |
| sheets | grocer.jpg | accepted | Old grey goat, beard, horns, round glasses, green apron; the drawing added dark trousers. |
| line-up | lineup.jpg | accepted on try 2 | Try 1 had two ghost goat heads at the top; try 2 clean, three characters, sizes right. |
| place | place-home.jpg | accepted | No characters, no text, no pool; blue door, geraniums, steps, gate. |
| place | place-alley.jpg | accepted | No characters, no text; jub, strawberries, basket, blueberry bowl, grocery at the end. |
