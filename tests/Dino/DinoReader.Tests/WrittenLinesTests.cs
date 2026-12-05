using System.Text.Json;
using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Dialogue lines a Persian or Arabic table writes whole, speaker first (Slice 491): shown as written, one check that holds a book to it, one command that writes the entries.</summary>
public class WrittenLinesTests
{
    private const string Who = "Pim";
    private const string Hello = "Hello!";
    private const string SaidPim = "said Pim.";
    private const string Tag = "پیم گفت.";
    private const string Quote = "سلام!";
    private const string Whole = "پیم گفت: «سلام!»";
    private static readonly string LineKey = Hello + WrittenLines.KeySeparator + SaidPim;

    private sealed class Layout
    {
        private readonly System.Text.StringBuilder _text = new();
        public List<SplitSegment> Pieces { get; } = [];

        public string Text => _text.ToString();

        public Layout Quoted(string source)
        {
            int start = _text.Length;
            _text.Append('“').Append(source).Append('”');
            Pieces.Add(new SplitSegment(new Segment(SegmentKind.Quote, source, start, _text.Length, Who), start + 1));
            return this;
        }

        public Layout Narrated(string source)
        {
            _text.Append(' ');
            int start = _text.Length;
            _text.Append(source);
            Pieces.Add(new SplitSegment(new Segment(SegmentKind.Narration, source, start, _text.Length), start));
            return this;
        }

        public IReadOnlyList<SentenceSpan> OneSentence() => [new SentenceSpan(0, Text.Length)];
    }

    private static Layout Plain() => new Layout().Quoted(Hello).Narrated(SaidPim);

    private static readonly Dictionary<string, string> Pieces = new() { [Hello] = Quote, [SaidPim] = Tag };

    private static string Translate(string text) => Pieces[text];

    private static async Task<IReadOnlyList<SplitSegment>> JoinAsync(Layout layout, IReadOnlyDictionary<string, string>? written) =>
        await StoryTranslation.TranslateJoinedAsync(
            layout.Pieces, (t, _) => Task.FromResult(Translate(t)), "fa", "en", layout.Text, layout.OneSentence(), CancellationToken.None, writtenLines: written);

    [Fact]
    public void A_line_is_found_with_its_tag_and_quote_and_a_line_with_an_action_tag_is_regrouped_too()
    {
        Layout plain = Plain();
        Layout action = new Layout().Quoted(Hello).Narrated("said Pim, and he ran home.");

        SpeakerFirst.DialogueLine line = Assert.Single(SpeakerFirst.Lines(plain.Pieces, "fa", plain.Text, plain.OneSentence()));
        SpeakerFirst.DialogueLine left = Assert.Single(SpeakerFirst.Lines(action.Pieces, "fa", action.Text, action.OneSentence()));

        Assert.True(line.Regrouped);
        Assert.Equal([1], line.Tags);
        Assert.Equal([0], line.Quotes);
        Assert.True(left.Regrouped);
        Assert.Empty(SpeakerFirst.Lines(plain.Pieces, "en", plain.Text, plain.OneSentence()));
    }

    [Fact]
    public async Task A_written_line_is_shown_as_written_with_no_colon_or_quote_marks_added_and_the_clips_keep_their_texts()
    {
        Layout layout = Plain();
        var written = new Dictionary<string, string> { [LineKey] = Whole };

        IReadOnlyList<SplitSegment> joined = await JoinAsync(layout, written);
        TranslatedStory shown = TranslatedStoryBuilder.Build([new StoryPage(layout.Text, null)], layout.OneSentence(), joined);

        Assert.Equal(Whole, shown.Text);
        Assert.Equal([Tag, Quote], joined.Select(p => p.Segment.Text));
        Assert.DoesNotContain(joined, p => p.IntroducesQuote);
    }

    [Fact]
    public async Task A_line_with_no_entry_keeps_the_joins_own_colon_and_marks()
    {
        Layout layout = Plain();

        IReadOnlyList<SplitSegment> joined = await JoinAsync(layout, new Dictionary<string, string>());
        TranslatedStory shown = TranslatedStoryBuilder.Build([new StoryPage(layout.Text, null)], layout.OneSentence(), joined);

        Assert.Equal("پیم گفت: “سلام!”", shown.Text);
    }

    [Fact]
    public void The_line_the_pieces_make_is_the_tag_with_a_colon_then_the_quote_in_guillemets()
    {
        Assert.Equal(Whole, WrittenLines.Compose([Tag], [Quote]));
        Assert.Equal("A. B: «C D»", WrittenLines.Compose(["A.", "B."], ["C", "D"]));
        Assert.True(WrittenLines.IsLineKey(LineKey));
        Assert.False(WrittenLines.IsLineKey(Hello));
    }

    private static BookLines Book(Layout layout, params (string Key, string Value)[] table)
    {
        var all = new Dictionary<string, string>(Pieces);
        foreach ((string key, string value) in table)
        {
            all[key] = value;
        }

        return new BookLines("t", "fa", layout.Pieces, SpeakerFirst.Lines(layout.Pieces, "fa", layout.Text, layout.OneSentence()), all);
    }

    [Fact]
    public void A_book_with_no_line_entry_is_not_held_to_the_rule_until_it_is_strict()
    {
        BookLines book = Book(Plain());

        Assert.Empty(SpeakerFirstLines.Problems(book, strict: false));
        Assert.Contains("no whole speaker-first line entry", Assert.Single(SpeakerFirstLines.Problems(book, strict: true)));
    }

    [Fact]
    public void A_converted_book_with_a_line_missing_or_not_matching_its_pieces_fails()
    {
        BookLines wrong = Book(Plain(), (LineKey, "«سلام!» پیم گفت."));
        BookLines stale = Book(Plain(), (LineKey, Whole), ("Gone" + WrittenLines.KeySeparator + "said Pim.", Whole));

        Assert.Contains("does not match its pieces", Assert.Single(SpeakerFirstLines.Problems(wrong, strict: false)));
        Assert.Contains("matches no dialogue line", Assert.Single(SpeakerFirstLines.Problems(stale, strict: false)));
        Assert.Empty(SpeakerFirstLines.Problems(Book(Plain(), (LineKey, Whole)), strict: true));
    }

    [Fact]
    public void A_line_with_an_action_tag_needs_its_whole_line_entry_like_any_other()
    {
        Layout action = new Layout().Quoted(Hello).Narrated("said Pim, and he ran home.");
        BookLines book = Book(action, ("Other" + WrittenLines.KeySeparator + "Piece", Whole));

        IReadOnlyList<string> problems = SpeakerFirstLines.Problems(book, strict: false);

        Assert.Contains(problems, p => p.Contains("no whole speaker-first line entry"));
    }

    private const string Original = "{\r\n  \"Hello!\": \"سلام!\",\r\n  \"said Pim.\": \"پیم گفت.\",\r\n  \"Bye.\": \"خداحافظ.\"\r\n}\r\n";

    [Fact]
    public void Writing_the_entries_adds_each_after_its_last_piece_keeps_the_pieces_and_the_line_endings_and_can_run_again()
    {
        (string json, int added, int changed) = SpeakerFirstLines.Rewrite(Original, [(LineKey, Whole)]);

        Assert.Equal((1, 0), (added, changed));
        Assert.Equal("{\r\n  \"Hello!\": \"سلام!\",\r\n  \"said Pim.\": \"پیم گفت.\",\r\n  \"" + LineKey + "\": \"" + Whole + "\",\r\n  \"Bye.\": \"خداحافظ.\"\r\n}\r\n", json);

        (string again, int addedAgain, int changedAgain) = SpeakerFirstLines.Rewrite(json, [(LineKey, Whole)]);
        Assert.Equal((json, 0, 0), (again, addedAgain, changedAgain));

        (string fixedUp, _, int rewritten) = SpeakerFirstLines.Rewrite(json.Replace(Whole, "old"), [(LineKey, Whole)]);
        Assert.Equal((json, 1), (fixedUp, rewritten));
    }

    [Fact]
    public void Two_lines_that_share_a_key_but_read_differently_are_refused()
    {
        Assert.Throws<InvalidOperationException>(() => SpeakerFirstLines.Rewrite(Original, [(LineKey, Whole), (LineKey, "other")]));
    }

    [Fact]
    public void A_trailing_comma_in_the_last_quote_closes_on_a_full_stop_inside_the_marks()
    {
        Assert.Equal("پیم گفت: «سلام.»", WrittenLines.Compose([Tag], ["سلام،"]));
        Assert.Equal("A said: «b. c.»", WrittenLines.Compose(["A said."], ["b.", "c,"]));
        Assert.Equal("A said: «b, c!»", WrittenLines.Compose(["A said."], ["b,", "c!"]));
    }

    // The app's path (StoryTranslator.TranslateAsync): the pieces as the story splits them, the table's pieces and line entries, the shown pages built from the joined pieces.
    private static async Task<(TranslatedStory Shown, BookLines Book)> ShownPigsAsync(string language)
    {
        Story story = SentenceDump.StoryOf("three-little-pigs");
        BookLines book = SpeakerFirstLines.Load(Books.Folder("three-little-pigs"), story, language)!;
        IReadOnlyList<SentenceSpan> sentences = StorySentences.Build(story.Text, LanguageRules.For(UiLanguage.Resolve(story.Language)), story.BreakMap());
        Assert.NotNull(BundledTranslations.TableFor(story, language)); // the app reads the same table it passes as the written lines
        PieceTranslator table = BundledTranslations.Compose(story, language, null);

        IReadOnlyList<SplitSegment> joined = await StoryTranslation.TranslateJoinedAsync(
            book.Source, table, language, story.Language, story.Text, sentences, CancellationToken.None, writtenLines: BundledTranslations.TableFor(story, language));

        return (TranslatedStoryBuilder.Build(story.Pages, sentences, joined, language: language), book);
    }

    [Theory]
    [InlineData("fa")]
    [InlineData("ar")]
    public async Task Three_Little_Pigs_shows_every_dialogue_line_speaker_first_through_the_apps_path_with_no_stray_marks(string language)
    {
        (TranslatedStory shown, BookLines book) = await ShownPigsAsync(language);

        Assert.NotEmpty(book.Lines);
        foreach (SpeakerFirst.DialogueLine line in book.Lines)
        {
            string whole = book.Table[WrittenLines.KeyOf(book.Source, line)]; // a key that matched no entry would leave the join's own marks, caught below
            Assert.Contains(whole, shown.Text);
        }

        // A tagless quote that follows a written line (Pim's second quote) stands on its own in « » like the line before it: the page never mixes the two styles.
        Assert.Equal(shown.Text.Count(c => c == '«'), shown.Text.Count(c => c == '»'));
        Assert.DoesNotContain('“', shown.Text);
        Assert.DoesNotContain('”', shown.Text);
    }

    [Fact]
    public async Task Another_language_keeps_the_curly_marks_for_its_quotes()
    {
        Layout layout = Plain();

        IReadOnlyList<SplitSegment> joined = await JoinAsync(layout, new Dictionary<string, string>());

        Assert.Equal("پیم گفت: “سلام!”", TranslatedStoryBuilder.Build([new StoryPage(layout.Text, null)], layout.OneSentence(), joined, language: "en").Text);
        Assert.Equal("پیم گفت: «سلام!»", TranslatedStoryBuilder.Build([new StoryPage(layout.Text, null)], layout.OneSentence(), joined, language: "fa").Text);
    }

    [Fact]
    public void A_quote_of_a_written_line_in_a_later_sentence_highlights_the_whole_line_never_a_gap()
    {
        const string source = "said Pim. Hello.";
        var tag = new SplitSegment(new Segment(SegmentKind.Narration, "said Pim.", 0, 9), 0, Shown: Whole);
        var quote = new SplitSegment(new Segment(SegmentKind.Quote, "Hello.", 10, 16, Who), 10, Shown: string.Empty);
        SentenceSpan[] sentences = [new(0, 9), new(10, 16)];

        TranslatedStory shown = TranslatedStoryBuilder.Build([new StoryPage(source, null)], sentences, [tag, quote], language: "fa");

        Assert.Equal(Whole, shown.Text);
        Assert.Equal(new SentenceSpan(0, Whole.Length), shown.Sentences[0]);
        Assert.Equal(shown.Sentences[0], shown.Sentences[1]);
    }

    [Fact]
    public async Task A_line_a_converted_table_has_no_entry_for_or_an_empty_one_is_reported_and_keeps_the_joins_marks()
    {
        Layout layout = Plain();
        var other = new Dictionary<string, string> { ["Other" + WrittenLines.KeySeparator + "Piece"] = Whole };
        var empty = new Dictionary<string, string> { [LineKey] = "  " };
        var missed = new List<string>();

        await StoryTranslation.TranslateJoinedAsync(layout.Pieces, (t, _) => Task.FromResult(Translate(t)), "fa", "en", layout.Text, layout.OneSentence(), CancellationToken.None, writtenLines: other, writtenLineMissed: missed.Add);
        await StoryTranslation.TranslateJoinedAsync(layout.Pieces, (t, _) => Task.FromResult(Translate(t)), "fa", "en", layout.Text, layout.OneSentence(), CancellationToken.None, writtenLines: empty, writtenLineMissed: missed.Add);
        await StoryTranslation.TranslateJoinedAsync(layout.Pieces, (t, _) => Task.FromResult(Translate(t)), "fa", "en", layout.Text, layout.OneSentence(), CancellationToken.None, writtenLines: new Dictionary<string, string>(), writtenLineMissed: missed.Add);

        Assert.Equal([LineKey, LineKey], missed); // a table with no line entry at all (a book not converted yet) is not a miss
        TranslatedStory shown = TranslatedStoryBuilder.Build([new StoryPage(layout.Text, null)], layout.OneSentence(), await JoinAsync(layout, empty), language: "fa");
        Assert.Equal("پیم گفت: «سلام!»", shown.Text);
    }

    // The pieces the app builds for a read (whole sentences or not) and translates for the page (Compose) or for speech (ComposeSpoken) must all find the table's line entries.
    [Theory]
    [InlineData("fa", false, false)]
    [InlineData("fa", true, false)]
    [InlineData("fa", false, true)]
    [InlineData("fa", true, true)]
    [InlineData("ar", true, true)]
    public async Task Three_Little_Pigs_finds_every_line_entry_for_the_pieces_of_a_page_read_and_a_speech_read(string language, bool wholePieces, bool forSpeech)
    {
        Story story = SentenceDump.StoryOf("three-little-pigs");
        LanguageRules rules = LanguageRules.For(UiLanguage.Resolve(story.Language));
        IReadOnlyList<SentenceSpan> sentences = StorySentences.Build(story.Text, rules, story.BreakMap());
        AttributionResult resolved = StoryCast.Resolve(new SpeakerAttributor(rules).Attribute(story.Text, new StorySegmenter(rules).Split(story.Text, story.BreakMap())), story.Cast);
        IReadOnlyList<SplitSegment> pieces = StoryPieces.Split(story, resolved, sentences, 0, wholePieces);
        PieceTranslator table = forSpeech ? BundledTranslations.ComposeSpoken(story, language, null) : BundledTranslations.Compose(story, language, null);
        var missed = new List<string>();

        await StoryTranslation.TranslateJoinedAsync(
            pieces, table, language, story.Language, story.Text, sentences, CancellationToken.None, writtenLines: BundledTranslations.TableFor(story, language), writtenLineMissed: missed.Add);

        Assert.Empty(missed);
    }

    [Fact]
    public void An_empty_line_entry_fails_the_check()
    {
        BookLines book = Book(Plain(), (LineKey, " "));

        Assert.Contains("empty line entry", Assert.Single(SpeakerFirstLines.Problems(book, strict: false)));
    }

    [Fact]
    public void A_baseline_stem_that_matches_no_book_is_a_problem()
    {
        IReadOnlyList<string> problems = SpeakerFirstLines.CheckBooks([Books.Folder("three-little-pigs")], strict: true, new HashSet<string> { "no-such-book" });

        Assert.Contains("no such book exists", Assert.Single(problems));
    }

    [Theory]
    [InlineData("fa")]
    [InlineData("ar")]
    public void Three_Little_Pigs_lines_never_end_their_quote_on_a_comma(string language)
    {
        BookLines book = SpeakerFirstLines.Load(Books.Folder("three-little-pigs"), SentenceDump.StoryOf("three-little-pigs"), language)!;

        Assert.DoesNotContain(book.Table.Where(p => WrittenLines.IsLineKey(p.Key)), p => p.Value.EndsWith("،»") || p.Value.EndsWith(",»"));
    }

    [Fact]
    public void The_baseline_names_only_real_books_that_are_not_converted_yet()
    {
        IReadOnlySet<string> baseline = SpeakerFirstLines.Baseline();

        Assert.All(baseline, stem => Assert.Contains(Books.All, b => b.Stem == stem));
        Assert.Empty(SpeakerFirstLines.CheckBooks(Books.All.Where(b => baseline.Contains(b.Stem)), strict: true, baseline)); // a listed book that is already converted would be a problem
    }

    [Fact]
    public void A_book_not_on_the_baseline_is_held_to_the_rule_and_a_converted_book_on_it_is_a_problem()
    {
        BookFolder pigs = Books.Folder("three-little-pigs");

        Assert.Empty(SpeakerFirstLines.CheckBooks([pigs], strict: true, new HashSet<string>()));
        Assert.Contains("listed in SpeakerFirstBaseline.txt", Assert.Single(SpeakerFirstLines.CheckBooks([pigs], strict: true, new HashSet<string> { "three-little-pigs" })));
    }

    [Fact]
    public void A_book_stored_quote_first_that_is_not_on_the_baseline_fails_the_strict_check()
    {
        // Three Little Pigs with its whole-line entries taken out of its fa and ar tables: every dialogue line is stored quote first again.
        BookFolder pigs = Books.Folder("three-little-pigs");
        string dir = Path.Combine(Path.GetTempPath(), "rtst-quote-first-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, BookFolder.TranslationsDirectory));
        try
        {
            foreach (string language in new[] { "fa", "ar" })
            {
                var table = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(pigs.TranslationsPath, language + ".json")))!;
                string stripped = JsonSerializer.Serialize(table.Where(p => !WrittenLines.IsLineKey(p.Key)).ToDictionary(p => p.Key, p => p.Value));
                File.WriteAllText(Path.Combine(dir, BookFolder.TranslationsDirectory, language + ".json"), stripped);
            }

            var quoteFirst = new BookFolder(pigs.Stem, dir, pigs.Info);

            Assert.NotEmpty(SpeakerFirstLines.CheckBooks([quoteFirst], strict: true, new HashSet<string>()));
            Assert.Empty(SpeakerFirstLines.CheckBooks([quoteFirst], strict: true, new HashSet<string> { pigs.Stem }));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Three_Little_Pigs_writes_every_dialogue_line_whole_in_persian_and_arabic_and_the_check_passes()
    {
        IReadOnlyList<string> problems = SpeakerFirstLines.CheckBooks([Books.Folder("three-little-pigs")], strict: true);

        Assert.Empty(problems);
    }
}
