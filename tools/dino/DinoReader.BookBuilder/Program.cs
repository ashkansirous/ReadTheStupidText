using DinoReader.BookBuilder;

// The Dino book builder (Slice 157, Decision 162): content/dino/<stem>/ in, .dino packages and artifacts/store/<id>/ out.
const string OutFlag = "--out";
const string KeepVersionFlag = "--keep-version";
const string ForceFlag = "--force";
const string LiveFlag = "--live";
const string LangFlag = "--lang";
const string ClipsFlag = "--clips";
const string VerdictFlag = "--verdict";
const string Usage = """
    usage: DinoReader.BookBuilder <command> [<stem>...]
      build [<stem>...] [--out <folder>] [--live <file>]   write artifacts/store/<id>/ for each book and rewrite committed starters whose content changed;
                                           --live (publish-store) is the live store's id to {version, contentHash}, so a changed store book is built as live + 1, and each store book is
                                           validated first: an invalid one is skipped and named, the valid ones are built, and the exit code is 2
      check                                fail when a starter changed without a version bump or is stale, or a store book does not build
      stamp [<stem>...] [--keep-version]   raise the version of changed starters and store their content hash (store books need none); --keep-version is for one-off seeding only
      dump-pieces [<stem>...]              write translations/pieces.json (the texts a book needs translated)
      dump-voices [--out <file>]           cast every book mechanically, as cast entries for the writers
      voice-listen --out <file>            write the English roster and the Ugly Duckling cast for tools/dino/voice-listen
      dump-sentences <stem> --lang <code> [--out <file>]   print every piece the app reads aloud for a store book or a bundled starter in a language (index, highlight sentence, spoken text, speaker, narrator) as JSON, for tools/dino/premade-audio
      build-audio <stem> --lang <code> [--clips <folder>] [--out <folder>]   pack the clips folder (default content/dino/<stem>/audio/<code>, Git LFS: git lfs pull --include it first; manifest.json v3 + its clips) into artifacts/store/<id>/audio-<code>-v<n>.zip and record
                                           the pack in the book's audio-cast.json (audioPacks); the version rises only when the content hash changes; the next build lists it in meta.json
      build-listen <stem> --lang <code>[,<code>...]   on the PC, after build-audio (Slice 281, 409): join the pack's clips in the app's read order, 150 ms between sentences and 900 ms at a page turn, into
                                           content/dino/<stem>/audio/<code>/listen-<code>-v<n>.m4a beside the clips (Git LFS, commit it; AAC mono 48 kb/s, ffmpeg from $FFMPEG or the PATH; a missing clip, or clips that no longer match the pack record, fails)
                                           and record its length in audio-cast.json; the next build lists it in meta.json. CI never builds a track: check-audio fails a missing one
      build-listen-all [<stem>...] [--force]   on the PC (Slice 409): build-audio then build-listen for every language of every book (or the named ones); the repeatable step before committing tracks. A language whose track is current is skipped (no new LFS object); --force rebuilds all
      stage-listen <stem> --lang <code>[,<code>...] [--clips <folder>] [--out <folder>]   CI (Slice 409): copy the committed, pulled track of each language into artifacts/store/<id>/ for the upload; no ffmpeg
      join-audio [<stem>...]             rewrite the Persian and Arabic audio manifests to the speaker-first join the app builds as it translates (Slice 280), from the clips already there (no recording, no
                                           translation); fails and writes nothing for a manifest if any piece the app reads would have no clip. Run build-audio for each book and language afterwards to raise the pack's version
      speaker-first-lines [<stem>...]    write, in each book's fa.json and ar.json, one whole speaker-first entry for every dialogue line (Slice 491: «X گفت: «...»», the key is the line's source pieces joined with " ‖ "), from the piece entries and the
                                           join; piece entries stay untouched (no clip text changes). Lists lines the join leaves quote first for a human (exit 1). Run it after writing or changing a Persian or Arabic table
      check-speaker-first [<stem>...]    fail a Persian or Arabic table (every book by default) with a dialogue line stored quote first, missing its whole-line entry or whose entry does not match its pieces; `check` holds every book to this except those listed in SpeakerFirstBaseline.txt (unconverted; the list may only shrink)
      check-audio [<stem>...] [--live] [--verdict <file>]   fail unless every book has a complete audio pack in every language the app offers (Slice 272, 277): a pack exists, every sentence the app reads has its clip, no clip
                                           is for text that is gone, every clip file is there and not empty; needs the manifests pulled from Git LFS. --live checks what the live store serves instead (downloads
                                           its packs; read only). --verdict writes a JSON verdict per book (stem, id, complete, gaps) for the publish job, which uploads only complete books
    """;

string[] arguments = args;
string command = arguments.FirstOrDefault() ?? string.Empty;
string? Option(string name) => Array.IndexOf(arguments, name) is var at and >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : null;
string? outPath = Option(OutFlag);
string? livePath = Option(LiveFlag);
string? language = Option(LangFlag);
string? clipsPath = Option(ClipsFlag);
string? verdictPath = Option(VerdictFlag);
bool liveCheck = command == "check-audio" && Array.IndexOf(arguments, LiveFlag) >= 0; // for check-audio --live is a switch, not a file
List<string> stems = arguments.Skip(1).Where(a => !a.StartsWith("--") && a != outPath && (liveCheck || a != livePath) && a != language && a != clipsPath && a != verdictPath).ToList();

try
{
    switch (command)
    {
        case "build":
            if (Array.IndexOf(arguments, LiveFlag) >= 0 && livePath is null)
            {
                return Fail("build --live needs the path of the live store state file; refusing to build without validation");
            }

            StoreBuilder.OutputFolder = outPath;
            return await BookCommands.BuildAsync(stems, livePath);
        case "check":
            return await BookCommands.CheckAsync();
        case "stamp":
            return BookCommands.Stamp(stems, arguments.Contains(KeepVersionFlag));
        case "dump-pieces":
            return await BookCommands.DumpPiecesAsync(stems);
        case "dump-voices":
            return await VoiceDump.RunAsync(outPath);
        case "voice-listen":
            return outPath is null ? Fail("voice-listen needs --out <file>") : VoiceListenExport.Run(outPath);
        case "dump-sentences":
            return SentenceDump.Run(stems.FirstOrDefault(), language, outPath);
        case "join-audio":
            return JoinAudio.Run(stems);
        case "speaker-first-lines":
            return SpeakerFirstLines.Run(stems);
        case "check-speaker-first":
            return SpeakerFirstLines.CheckRun(stems);
        case "check-audio":
            return AudioAlignment.Run(stems, liveCheck, verdictPath);
        case "build-audio":
            StoreBuilder.OutputFolder = outPath;
            return stems.Count != 1 || language is null ? Fail("build-audio needs one book and --lang <code>") : BookCommands.BuildAudio(stems[0], language, clipsPath);
        case "build-listen":
            if (clipsPath is not null || outPath is not null)
            {
                return Fail("build-listen takes no --clips or --out: the track is written beside the clips in content/dino/<stem>/audio/<code>, where check-audio and stage-listen read it");
            }

            return stems.Count != 1 || language is null ? Fail("build-listen needs one book and --lang <code>[,<code>...]") : ListenTrack.Run(stems[0], language, clipsPath);
        case "build-listen-all":
            return ListenTrackFiles.BuildAll(stems, arguments.Contains(ForceFlag));
        case "stage-listen":
            StoreBuilder.OutputFolder = outPath;
            return stems.Count != 1 || language is null ? Fail("stage-listen needs one book and --lang <code>[,<code>...]") : ListenTrackFiles.Stage(stems[0], language, clipsPath);
        default:
            return Fail(Usage);
    }
}
catch (Exception e) when (e is InvalidOperationException or System.Text.Json.JsonException or IOException or HttpRequestException or TaskCanceledException)
{
    return Fail(e is InvalidOperationException ? e.Message : $"{e.GetType().Name}: {e.Message}");
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}
