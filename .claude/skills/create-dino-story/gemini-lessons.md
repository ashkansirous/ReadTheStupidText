# Gemini lessons for Dino pictures (Slice 497)

The known Gemini mistakes and the prompt wording that fixes each. `create-dino-story` step 3 and 4 point here; the `picture-lessons`
agent (`.claude/skills/picture-lessons/SKILL.md`) rewrites the *Lessons from the logs* section every two weeks from
`docs/books/*/picture-log.jsonl`. The *Moved lessons* section is the older hand-written notes, moved here unchanged in meaning from
SKILL.md; the agent may fold them into the logs section once the data backs them, never drop one without data against it.

Hard rules no lesson weakens: nobody is hurt; no character wears a scarf; a picture the owner accepted is never touched; at most two
illustrators run at once.

Last run: 2026-12-02T13:50:36Z
Lines read: gol-baghali-cat=57

## Lessons from the logs

First run, 2026-12-02: 54 logged tries, all from one book (`gol-baghali-cat`, 16 pictures; 25 passed, 20 failed the check, 9 refused),
plus the `## Check results` and `## Accepted by the user` notes of 15 books' `art.md` (2026-10-26 to 2026-12-02). The log's lines were
written after the fact: every time is `2026-12-02T00:00:00Z` and no line has a prompt or a model, so the log counts how often, and the
wording below comes from the `art.md` notes (each names the try that passed). Entries are ordered by how often they happen. Each starts with a stable slug in braces that other files cite; keep it when a run rewrites or reorders the entries.

**Counts.** By model: all 54 log tries `(unknown)`; the `art.md` notes say 3.5 Flash-Lite for the October books and 4 Hydrogen from
Happy Birthday Seagull on. By account: `(unknown)` (no account written) 43 tries, 20 failed (2 refusals); `elinsoftuk` 11 tries,
9 failed (7 refusals). Owner overrules: 2 (one accept of a failed try, one reject of a passed try; see the last two entries).

1. {#below-line} **A character below the 73% line.** Log: 10 tries on 5 pages (gol-baghali-cat page 1 tries 1, 2, 6; page 2 tries 1, 3, 7; page 8
   try 1; page 10 tries 1, 3; page 11 try 4). Notes: the most common fail in both Hydrogen seagull books (happy-birthday-seagull cover
   try 1, pages 5, 9, 12, 13, 14; love-from-seagull-island cover, pages 3, 6, 14, 15, 16). Since the 73% line exists (2026-11-15). Who:
   standing adults and kneeling poses (Kathryn full-length or kneeling, Mama in the doorway), and a small cat walking toward the viewer.
   What passed after it: the tall character further back or behind something (happy-birthday-seagull page 14 try 3, "Kathryn leaning
   behind the table"), and the main character about a quarter of the picture's height (gol-baghali-cat page 1 try 7 ~27%, page 10 try 4
   ~22%, page 7 try 4 ~35%). Too small fails too (page 1 try 6 ~15%, page 10 try 3 ~14%). No exact wording is logged yet: a rule, not a
   template change.
2. {#counted-props} **A fixed number of worn or loose items comes out wrong** (four shoes on four paws, one basket, one bowl). Log: 13 tries
   (gol-baghali-cat shoes: page 1 tries 1, 2, 5, 6, page 2 tries 1, 3, 4, 5, 7, 8, 9; a second basket page 7 try 3; a second bowl
   page 8 try 1). Notes: two baskets (jack-and-the-beanstalk page 9, red-riding-hood cover and page 8), four spades for three
   (little-red-hen page 14). A sitting or side-on pose hides paws, so the shoe count fails while the scene is right (page 2: seven
   tries). What passed: the count said and the pose that shows them ("exactly 4 white shoes in one row on the top step", page 1 try 7;
   "side view standing, 4 white shoes all visible", page 2 try 12), "one basket only" (page 7 try 4), "one basket on her right elbow"
   (red-riding-hood page 8). Template change: the Page template now names each counted prop with its number.
3. {#refusal-attached} **"Can't edit images" refusals with a picture attached.** Log: 9 refusals on 4 pages (gol-baghali-cat page 2 tries 6, 10, 11;
   page 9 try 3; page 11 tries 2, 3; page 14 tries 2, 3, 4), 7 of them on `elinsoftuk`; 2 with no account written (page 2 try 6,
   page 9 try 3), so it may not be only one account. A refused chat stays refused ("chat spoiled", page 11). What passed: a new chat
   with nothing attached and every look written out in words, five times (page 2 try 12, page 9 tries 4 and 6, page 9 r10 try 1, back
   cover bc2 try 1). Template change: a *Words-only page* template in `prompts.md`.
4. {#extra-copy} **An extra copy of a character.** Notes only (none in the log): two dogs (little-red-hen pages 6, 8), two Jacks (jack page 11),
   two puffins or an extra puffin (happy-birthday-seagull cover try 2, page 11 try 2), six gulls for five (love-from-seagull-island back
   cover), extra elves (elves-and-shoemaker page 15), an extra swan or cygnet (ugly-duckling pages 8, 13, 14), a second red-caped woman
   (red-riding-hood page 10), two Freddies (freddy page 13). Since 2026-10-26, both models. What passed: each character in its own
   named place (little-red-hen page 6 try 5, "friends listed on the right, Hen alone left"; ugly-duckling cover try 3 "one line, each
   separate", page 8 try 5 "one row", page 13 "two rows: 4 swans back, Mother Duck and 3 ducklings front"). Template change: the Page
   template now places each character left to right.
5. {#full-bleed} **A seam, band, frame, vignette or white margin instead of one full picture.** Notes: elves-and-shoemaker pages 1, 3; freddy pages
   2, 6, 7 (seam), 8, 9, 12 (postcard inset with white margins); little-red-hen pages 5, 6; ugly-duckling pages 2, 4, 5, 6 (vignette);
   x-marks-the-treasure pages 6, 7, 8 (seam); town-mouse pages 11, 15 (framed panel); gol-baghali-cat back cover bc2 (thin white paper
   margin, cropped off by hand). What passed: "one continuous full-bleed picture with the foreground of the same scene filling the
   lower part" (elves pages 1, 3), "full-width" (freddy pages 8, 9, 12), "no border, no vignette, no blank paper, no signature"
   (ugly-duckling pages 2, 4, 5, 6, 12). Template change: Cover, Page and Back cover templates now say it.
6. {#written-words} **Written words on things.** Notes: shop signs ("HANS Shoemakers", elves page 15; "Baker", jack page 2), "Honey" on a jar
   (red-riding-hood page 2), "FLOUR" on a sack (little-red-hen page 8), a letter-like scribble on a jar (freddy page 14), the prompt's
   own "no X" list printed on the picture (red-riding-hood page 11), name labels on a line-up (x-marks). What passed: "jars with blank
   labels" (freddy page 14 redo 2; gol-baghali-cat page 12 try 1), "no sign" (elves). Template change: the Page template says labels
   and signs are blank.
7. {#marking-side} **Markings on the wrong side of the face.** Log: gol-baghali-cat page 9 try 5 (black patch on the viewer's right). Notes: the
   back cover bc2 had the same flip and was mirrored by hand after review 4. What passed: the side named from the viewer, "black patch
   on the viewer's left, orange on the right" (page 9 try 6, page 9 r10 try 1). Template change: the Page and Words-only templates
   name the side of any one-sided marking; check list line added.
8. {#character-size} **A character too small or too big next to the pages around it.** Log: gol-baghali-cat page 7 try 1 (tiny in the distance), page 1
   try 6 (~15%), page 10 try 3 (~14%), page 11 try 4 (larger than on page 3; the owner accepted it). Rule: say the main character's
   height as a share of the picture, the same as on the page before. Seen in one book: a note, not a check line.
9. {#wrong-place} **The wrong place or a prop from another page.** Log: gol-baghali-cat page 4 try 1 (beside the patch instead of in it, and page 6's
   basket already there), page 8 try 2 (two paws in the bowl, not four). Notes: candles lit though "not lit" was asked, three tries
   (happy-birthday-seagull cover; fixed only by leaving the cake out). Rule: name what is NOT in the scene yet, and leave out an object
   Gemini keeps drawing wrongly (a candle always gets a flame). Seen once each: a note.
10. {#scarf-not-asked} **A scarf the plan did not ask for.** Notes: elves-and-shoemaker cover try 1 (Nob in a scarf), happy-birthday-seagull page 12
    (Mr Puffin), page 13 (Muffin in Mrs Puffin's scarf), and gol-baghali-cat page 1 try 3, which the checker **passed** with "Mama in
    lavender scarf" (the owner then rejected the headscarf and the sheet was redrawn bare-headed). The check list named "scarf" as an
    outfit item to match; it now has its own fail line.
11. {#overrule-accept} **Owner overrule, accept:** gol-baghali-cat page 11 try 4, which the checker failed (front shoe crosses the 73% line; larger than on
    page 3): "11 is good! alley is right". The scene and place were right after two refusals. The 73% line stays (hard rule); this is
    the one case where the owner took a picture that misses it by a shoe tip.
12. {#overrule-reject} **Owner overrule, reject:** gol-baghali-cat back cover try 1, which the checker passed ("middle open"): "the image should not be
    half!". Fixed the same day in `prompts.md` *Back cover* (a full scene edge to edge, no empty sky or wash over about a quarter) and in
    the illustrator's back-cover check; the redraw (bc2) passed that check and review 5.

## Moved lessons (from SKILL.md steps 3 and 4)

- **Gemini refuses some well-known character names** ("third-party content providers"; Gingerbread Man, 2026-10-26): describe the character instead of naming it ("the biscuit boy, a small boy-shaped biscuit figure ..."). The filter is also flaky: a scene that passed once was refused three times in a row afterwards; wait and retry later rather than rewording the plan.
- **Refusal tips (Gingerbread Man, 2026-10-26):** scenes with only one or two characters were refused far more than scenes with three or more, so add small background characters to a one- or two-character scene (pages 7-10 gained the four chasers); call water "a calm stretch of water", never "river"; on a refusal use "Try again" from the Redo menu under the answer (up to twice) before rewording; pasting no line-up and describing every look in words also got through when pasted-line-up chats were refused.
- **Sound effects and written words (16-page pigs, Slice 123):** Gemini writes sound effects into a scene ("tink tink" on a knocked door), so say "no text, letters, words, sound effects or writing anywhere".
- **Windows and faces (Slice 123):** a window with crossbars multiplies the faces behind it (four pigs in four panes), so ask for "one wide window with a single pane" and name who stands where, left to right.
- **Clothes on a character who wears none (Billy Goats Gruff, Slice 121):** Gemini dresses a character it thinks should be clothed once they move (ragged trousers on a Troll who wears only a waistcoat, whenever he stamped or sat), so every prompt with that character names what they do NOT wear ("no trousers, no shorts, nothing below the waistcoat").
- **Teeth on a "villain" (Billy Goats Gruff, Slice 121):** it gives the villain teeth or fangs, so say "mouth closed or smiling, no teeth showing".
- **A wrong picture repeats:** a chat that drew a wrong picture tends to repeat it when asked again: redo it in a fresh chat.
