# Slice 490: Farsi vowel glossary in every shipped book
**Product:** Dino

*Planned 2026-11-29.* From the user, listening to Happy Birthday Seagull in Farsi: "there are a few words that should be written with vowels in farsi. The translator should keep the glossary and always write it with proper vowel, so that the audio translator does not get it wrong. ... "Kashti" should always have the "A". I heard it be read as "Koshti". "Gonde" should always keep the "o". I heard it as "Gande"."

The glossary and the writer's rule are in `.claude/skills/dino-storytelling/farsi-vowel-glossary.md` (with Happy Birthday Seagull, same PR). New books follow it. This slice brings the books already in the store in line.

**Touches:** `content/dino/{billy-goats-gruff,freddy-and-the-slipper,gingerbread-man,goldilocks,jack-and-the-beanstalk,lion-and-mouse,little-red-hen,love-from-seagull-island,red-riding-hood,three-little-pigs,tortoise-and-hare,town-mouse-country-mouse,ugly-duckling,x-marks-the-treasure}/translations/fa.json`, their `audio/fa/**`, this file.

## Work

- [ ] For each book above (lines with کشتی or گنده on origin/main 2026-11-29: x-marks 17, love-from-seagull-island 7, red-riding-hood 7, billy-goats-gruff 6, jack 6, lion 5, little-red-hen 3, pigs 3, tortoise 3, ugly-duckling 3, goldilocks 2, town-mouse 2, freddy 1, gingerbread 1): write every glossary word with its mark in `fa.json`.
- [ ] Re-render only the changed Farsi clips (`tools/dino/premade-audio`, batch mode), `build-listen-all` for fa, `check-audio <stem>` passes.
- [ ] One PR; the merge uploads the books (store books need no stamp; a starter is stamped).
- [ ] A check that fails a Farsi book containing a plain glossary word (BookBuilder `check`), so the rule holds without anyone remembering it.
