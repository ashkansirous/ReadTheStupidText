# Dino app icon (Slice 498)

One source, one command. `src/Dino/Branding/dino-icon-full.png` (1254 x 1254, no transparency) is the only copy of the icon art to edit;
every other copy is made from it:

```
npm ci                                  # once per worktree: installs sharp (hoisted from wrangler's miniflare)
node tools/dino/icon/make-icons.mjs     # writes every file below; a second run changes nothing
node tools/dino/icon/make-icons.mjs --sheet <file.png>   # also writes a contact sheet to look at (cut-offs, tiny sizes)
```

`dino-mask.svg` is the hand-traced outline of the dino (the moon, sky and clouds touch it in colours a key cannot separate, so it was
traced once from zoomed crops). The script shrinks it by about 3 px and softens the edge, then uses it for the cut-out. Change the art:
replace the source picture, check the outline against it (the contact sheet), run the script, commit the pictures.

`icon-files.json` is the manifest the script writes: every output with its pixel size and whether it has alpha. `DinoIconFilesTests`
(`tests/Dino/DinoReader.Tests`) reads the checked-in `expected-sizes.txt` (sizes pinned from `origin/main`, not written by the script; exactly 75 files), checks the manifest agrees with it, and fails on a missing file, a wrong size or a picture whose hash is in `old-icon-hashes.txt`
(the old "Book hug" icon, hashed before this slice replaced it).

## Outputs

| Output | What it is |
| --- | --- |
| `src/Dino/DinoReader.App/Platforms/Android/Resources/mipmap-{m,h,xh,xxh,xxxh}dpi/ic_launcher_foreground.png` | The cut-out dino whole inside the 66 dp safe zone of the 108 dp canvas (108, 162, 216, 324, 432 px). |
| `.../ic_launcher_background.png` | A night sky (purple to teal), the moon, five stars and a cloud bank. |
| `.../ic_launcher_monochrome.png` | The cut-out as a stencil for the themed icon: dark parts opaque, light parts (belly, hat, lenses) 40 % opaque. |
| `.../ic_launcher.png`, `ic_launcher_round.png` | Pre-masked legacy icons (48 to 192 px): background and foreground layers, the middle 72 dp, rounded square or circle. `mipmap-anydpi-v26/*.xml` is unchanged. |
| `src/Dino/DinoReader.App/Platforms/iOS/Resources/Assets.xcassets/AppIcon.appiconset/AppIcon-1024-light.png` | The full picture, 1024 px, no alpha. |
| `.../AppIcon-1024-dark.png` | The cut-out on transparent, 80 % of the width. |
| `.../AppIcon-1024-tinted.png` | The cut-out in grey on black. |
| `src/Dino/DinoReader.App/Platforms/Windows/Assets/Square44x44Logo`, `Square71x71Logo`, `Square150x150Logo`, `Square310x310Logo`, `StoreLogo` `.scale-100/125/150/200/400.png` | The full picture, square. |
| `.../Wide310x150Logo.scale-*.png`, `SplashScreen.scale-*.png` | The cut-out centred on the manifest's `#FFD9BF`. |
| `.../Square44x44Logo.targetsize-16/24/32/48/256_altform-unplated.png` | The cut-out on transparent. |
| `src/Dino/DinoReader.App/Resources/Images/dino_icon.png` (512), `dino_wait.png` (512) | The full picture (the pages draw it with `AspectFill` in a rounded frame; the wait overlay's hopping picture is the same art). |
| `site/dino/icon.png` (192) | The full picture, corners rounded (favicon and header brandmark). |
| `tools/dino/promo/store/assets/images/dino-icon.png`, `tools/dino/promo/linkedin/{a-deleted-feature,b-bedtime,c-five-weeks}/assets/images/dino-icon.png` (384) | The same rounded picture, the sources the promo films and the Play feature graphic draw. |

The csproj keeps leaving out `MauiIcon` and `MauiSplashScreen` (the script writes the hand-made sets in place).
