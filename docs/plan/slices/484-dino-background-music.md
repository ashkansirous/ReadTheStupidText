### Slice 484 — Dino: background music while a book plays, with parents' settings
**Product:** Dino

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started. Reworked 2026-11-29 to the owner's Claude Design mock (MU1, MU2).*

**Touches:** `src/Dino/DinoReader.App/BackgroundMusic.cs` (new), `src/Dino/DinoReader.App/MusicSettingsPage.cs` (new), `src/Dino/DinoReader.App/MusicPackStore.cs` (new), `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.App/SettingsPage.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.App/AboutPage.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Platforms/Android/MusicPlayer.android.cs` (new), `src/Dino/DinoReader.App/Platforms/iOS/MusicPlayer.ios.cs` (new), `src/Dino/DinoReader.App/Platforms/Windows/MusicPlayer.windows.cs` (new), `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/IosAudioSession.cs`, `src/Dino/DinoReader.Core/MusicPlaylist.cs` (new), `tests/Dino/DinoReader.Tests/`, the Dino flow scripts under `tools/`.

**Starts after:** Slice 483 (the music pack, its default order and loudness).

## Why

Parents asked for soothing background music while the app reads.

## Decisions (owner, 2026-11-29)

1. "parents can decide to enable/disable the background music, and to decide if it should go on a loop over the same track or over the whole playlist. they can for sure change the order of the playlist and the can click on reset if they want, where it should reset the order of the list to my defaults." (The loop choice is now worded "When a track ends: Play the next one / Repeat the same" by decision 4; the mock supersedes the old "Loop one track / Loop whole playlist" words.)
2. "I want it to be on by default, but it will start with book starting. I will set the default loudness myself, but then they can change it."
3. Accepted in RefineScope: music plays quietly under the voice; a loudness slider in the parents' settings behind the grown-up check; pausing the book pauses the music; leaving the book stops it; a book ending, the wait and the next book never touch it (Slice 487). No sleep timer.
4. Owner, 2026-11-29, Claude Design canvas (MU1, MU2): Settings gets a "Listening" group under Reading with two rows, Background music and Non-stop reading, each showing its state. This slice adds the group and the music row; Slice 487 adds its own row to the same group (neither builds the other's row, and the one that lands second only adds its row).
5. Owner, 2026-11-29, Claude Design canvas (MU2): the music page has music on/off (default on), a loudness slider that starts at the owner's level, and "When a track ends: Play the next one / Repeat the same". Off dims the rest.
6. Owner, 2026-11-29, Claude Design canvas (MU2): with "Play the next one" (default) the page shows the playlist: each track has a tick box to leave it out (at least one stays ticked), a drag handle to reorder, and "Reset to Dino's list" (the owner's order, every track ticked).
7. Owner, 2026-11-29, Claude Design canvas (MU2): with "Repeat the same" the list becomes "Track to repeat", a single choice of one track (no tick boxes, no reordering, no Reset). Switching back restores the playlist as it was.

## Work

- [ ] 1. Core playlist rules (pure, tested, `MusicPlaylist`): the order (the owner's default from the pack manifest, or the parents' saved order), per-track on/off (at least one stays on; the last one on cannot be switched off), the chosen repeat track, Reset to the owner's order with every track on, mode Play the next one / Repeat the same (default Play the next one), the next track after one ends (skipping tracks that are off, wrapping to the first; with Repeat the same, the chosen track again). Switching mode keeps the order and the on/off marks, so switching back restores the playlist as it was.
- [ ] 2. A `BackgroundMusic` app-level singleton (registered in `MauiProgram.cs`) owns the one music player, so a page change or a new book never recreates it: `StartWithBook`, `Pause`, `Resume`, `Stop`, `SetLoudness`. Native players as the app already uses (AVAudioPlayer, Android `MediaPlayer`, WinRT `MediaPlayer`); finished/failed handlers go through `PlayerHandOff` (App CLAUDE.md, Slice 270).
- [ ] 3. Mixing: music plays at the same time as the book's clips, family recordings and animal sounds. iOS: the shared session (`IosAudioSession.cs:30`) stays Playback; confirm two players in the app play together; recording (PlayAndRecord) pauses the music and the switch back resumes it only if a book is reading. Android: both players play without one taking audio focus from the other. Query context7 for each before code.
- [ ] 4. Reading hooks: a book's start plays the music (when on); book Pause pauses it, Resume resumes it; leaving the reading page stops it; a lock or background keeps it going exactly as long as the read goes on (Slice 383), and an interruption (a call) pauses and resumes it with the read.
- [ ] 5. Music pack download, fetched like an audio pack (one at a time through the pack queue; an error never fails a book; retried by repair). Without the pack yet, the book reads with no music, and the music starts at the next book start once it is there.
- [ ] 6. Settings behind the grown-up check (MU1): add the "Listening" group right under Reading with the Background music row (title "Background music"; state line "Whole playlist · 10 tracks" or the repeat track's name, and "On" or "Off" on the right; it opens the music page). Slice 487 adds the Non-stop reading row to this group.
- [ ] 7. The music page (MU2, `MusicSettingsPage`), its own page from Settings with the tab bar hidden: the "Music while a book plays" switch (default on; text "Soft music under the voice. It starts with the book."), the Loudness slider (starts at the owner's level from the pack, marked in the middle; text "Dino's level is the middle mark. The voice always stays on top."), the "When a track ends" two-way choice, and the playlist or "Track to repeat" list per decisions 6 and 7 (each row: name, length; Reset to Dino's list above the playlist). Off dims the rest (the mock dims to .45 and the controls stop working). `Preferences` keys as named constants (`dino.music.*`: on, loudness, mode, order, off-tracks, repeat track); every word from `AppResources` in all languages (language rule, `src/Dino/DinoReader.App/CLAUDE.md`); layout never mirrors.
- [ ] 8. About page lists any credits Slice 483's licences require.
- [ ] 9. Android, iOS and the Windows head the same.
- [ ] 10. Tests for item 1 (including per-track on/off, the last track staying on, the repeat track, mode switch keeping the playlist, Reset); flow scripts: music starts with a book, pauses with it, stops on leaving; reorder, untick, repeat choice and Reset in settings.

## Design

Mock: Claude Design canvas "Dino Reader 2026-11-29 Music, Non-stop Reading and Recording", copy in `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/` (index in `docs/design/dino-reader/README.md`, last section). Boards MU1 (`Settings.dc.html`, "Settings with a Listening group") and MU2 (`Music.dc.html`, "Background music settings", interactive: switch, slider, the two-way choice, tick boxes and track pick all work). Visual values (colours, sizes, copy) are read from those files, not repeated here. The purple edge round the Listening group on MU1 is only to point it out in the mock, not UI.

- MU1 (1 frame): Settings, unlocked ("Unlocked · 9s"), Reading rows then the new "Listening" group, then "Books and buying". Row "Background music", state "Whole playlist · 10 tracks", "On". The second row, "Non-stop reading" ("One book, then stop", "Off"), is Slice 487's.
- MU2 (1 frame, with its states): title "Background music"; "Music while a book plays" switch; "Loudness" slider; "When a track ends" with "Play the next one" / "Repeat the same"; "Playlist" with tick boxes, drag handles, "Reset to Dino's list"; with Repeat the same, "Track to repeat" with a single choice. Track rows read `[Track n name]` and `[m:ss]` in the mock: placeholders until Slice 483's picks. The mock's seeded state (track 4 unticked, 10 tracks) is demo data.

New strings (all languages): "Listening", "Background music", "Music while a book plays", "Soft music under the voice. It starts with the book.", "Loudness", "Dino's level is the middle mark. The voice always stays on top.", "When a track ends", "Play the next one", "Repeat the same", "Track to repeat", "Playlist", "Reset to Dino's list", the row state texts ("Whole playlist · {n} tracks", "On", "Off"), and the Settings row labels as drawn.

**Plan changed to match the mock (2026-11-29):**
- Old Work item 1's "Loop one track / Loop whole playlist" becomes "Play the next one / Repeat the same", and gains per-track on/off and the repeat track (mock: tick boxes, "Track to repeat").
- Old item 6 (settings list) is split into the Settings row (MU1) and the music page (MU2); Loop one track / whole playlist is replaced by the two-way choice.
- Old Design line ("layout follows the mock when it arrives") is replaced by the section above. Old items 7-9 are renumbered 8-10.

## Verification

- Core tests pass.
- S21 and iPhone: open a book, the music and the voice play together at the owner's loudness; pause pauses both; leaving stops the music; untick a track, reorder, pick Repeat the same and a track, restart the app, all kept; switching back to Play the next one brings the playlist back as it was; Reset brings back the owner's order with every track ticked; music off means only the voice and the page dims.

#### Not yet verified

#### Follow-ups
