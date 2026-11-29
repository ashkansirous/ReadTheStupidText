### Slice 484 — Dino: background music while a book plays, with parents' settings
**Product:** Dino

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started.*

**Touches:** `src/Dino/DinoReader.App/BackgroundMusic.cs` (new), `src/Dino/DinoReader.App/MusicSettingsPage.cs` (new), `src/Dino/DinoReader.App/MusicPackStore.cs` (new), `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.App/SettingsPage.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.App/AboutPage.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Platforms/Android/MusicPlayer.android.cs` (new), `src/Dino/DinoReader.App/Platforms/iOS/MusicPlayer.ios.cs` (new), `src/Dino/DinoReader.App/Platforms/Windows/MusicPlayer.windows.cs` (new), `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/IosAudioSession.cs`, `src/Dino/DinoReader.Core/MusicPlaylist.cs` (new), `tests/Dino/DinoReader.Tests/`, the Dino flow scripts under `tools/`.

**Starts after:** Slice 483 (the music pack, its default order and loudness).

## Why

Parents asked for soothing background music while the app reads.

## Decisions (owner, 2026-11-29)

1. "parents can decide to enable/disable the background music, and to decide if it should go on a loop over the same track or over the whole playlist. they can for sure change the order of the playlist and the can click on reset if they want, where it should reset the order of the list to my defaults."
2. "I want it to be on by default, but it will start with book starting. I will set the default loudness myself, but then they can change it."
3. Accepted in RefineScope: music plays quietly under the voice; a loudness slider in the parents' settings behind the grown-up check; pausing the book pauses the music; leaving the book stops it; a book ending, the wait and the next book never touch it (Slice 487). No sleep timer.

## Work

- [ ] 1. Core playlist rules (pure, tested, `MusicPlaylist`): the order (the owner's default from the pack manifest, or the parents' saved order), Reset to the owner's order, mode Loop one track / Loop whole playlist (default whole playlist), the next track after one ends.
- [ ] 2. A `BackgroundMusic` app-level singleton (registered in `MauiProgram.cs`) owns the one music player, so a page change or a new book never recreates it: `StartWithBook`, `Pause`, `Resume`, `Stop`, `SetLoudness`. Native players as the app already uses (AVAudioPlayer, Android `MediaPlayer`, WinRT `MediaPlayer`); finished/failed handlers go through `PlayerHandOff` (App CLAUDE.md, Slice 270).
- [ ] 3. Mixing: music plays at the same time as the book's clips, family recordings and animal sounds. iOS: the shared session (`IosAudioSession.cs:30`) stays Playback; confirm two players in the app play together; recording (PlayAndRecord) pauses the music and the switch back resumes it only if a book is reading. Android: both players play without one taking audio focus from the other. Query context7 for each before code.
- [ ] 4. Reading hooks: a book's start plays the music (when on); book Pause pauses it, Resume resumes it; leaving the reading page stops it; a lock or background keeps it going exactly as long as the read goes on (Slice 383), and an interruption (a call) pauses and resumes it with the read.
- [ ] 5. Music pack download, fetched like an audio pack (one at a time through the pack queue; an error never fails a book; retried by repair). Without the pack yet, the book reads with no music, and the music starts at the next book start once it is there.
- [ ] 6. Parents' settings behind the grown-up check: Music on/off (default on), loudness slider (default the owner's level from the pack), Loop one track / whole playlist, the playlist in order with drag to reorder, and Reset order. `Preferences` keys as named constants (`dino.music.*`); every word from `AppResources` in all languages.
- [ ] 7. About page lists any credits Slice 483's licences require.
- [ ] 8. Android, iOS and the Windows head the same.
- [ ] 9. Tests for item 1; flow scripts: music starts with a book, pauses with it, stops on leaving; reorder and Reset in settings.

## Design

The music settings page (and anything on the reading page) follows the owner's Claude Design mock exactly. Build the behaviour first; the layout follows the mock when it arrives.

## Verification

- Core tests pass.
- S21 and iPhone: open a book, the music and the voice play together at the owner's loudness; pause pauses both; leaving stops the music; change order and loop mode, restart the app, both kept; Reset brings back the owner's order; music off means only the voice.

#### Not yet verified

#### Follow-ups
