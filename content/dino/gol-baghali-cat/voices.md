# Voices, Decisions (user, 2026-12-02)

Listening page: https://claude.ai/artifact/PSywjLBf5rkDZeq7tqTKs2 (owner pressed Done 2026-12-02 01:07 UTC, no notes).

- Narrator, English: **Hali** (the current default).
- Narrator, Farsi: **Sulafat**.
- Golbaghali (the cat), English: **Zephyr**.
- Golbaghali (the cat), Farsi: **Zephyr**.

Where they live: `audio-cast.json` is the English cast (Hali, Zephyr); `audio-cast.fa.json` is the Farsi cast (Sulafat, Zephyr), passed to
`tools/dino/premade-audio/generate.py --cast`. The cast format has one narrator per book, so a different Farsi narrator is a second file;
`book.json` `cast` keeps the on-device roster voice `kitten` (Slice 156), which is a different thing from the Gemini clip voice.
