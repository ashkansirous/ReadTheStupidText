using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>
/// A Persian or Arabic dialogue tag with an action (Slice 491, owner 2026-11-30): «Seagull said: "..." and went to the party». The tag's translation holds the saying, the marker, then the action; the saying is read first,
/// then the quote, then the action, each its own narrator clip, and the page shows the line in that order. English and the other languages keep their order.
/// </summary>
public class ActionAfterQuoteTests
{
    private const string Seagull = "Seagull";
    private const string QuoteOne = "It's the best day!";
    private const string QuoteTwo = "Because it's my birthday!";
    private const string SourceTag = "said Seagull, and she joined the party.";
    private const string Saying = "مرغ دریایی گفت";
    private const string Action = "و رفت وسط جشن.";
    private const string QuoteOneFa = "امروز بهترین روزه!";
    private const string QuoteTwoFa = "چون تولدمه!";
    private const string Mark = SpeakerFirst.ActionMarker;
    private const string TagValue = Saying + Mark + Action;
    private const string OwnersLine = "مرغ دریایی گفت: «امروز بهترین روزه! چون تولدمه!» و رفت وسط جشن.";
    private static readonly string LineKey = WrittenLines.KeyOf([QuoteOne, QuoteTwo, SourceTag]);

    // Page 18 of Happy Birthday Seagull: two quote sentences, then a tag with an action.
    private sealed class Page
    {
        private readonly System.Text.StringBuilder _text = new();
        public List<SplitSegment> Pieces { get; } = [];

        public string Text => _text.ToString();

        public Page()
        {
            Quote(QuoteOne);
            _text.Append(' ');
            Quote(QuoteTwo);
            _text.Append(' ');
            int start = _text.Length;
            _text.Append(SourceTag);
            Pieces.Add(new SplitSegment(new Segment(SegmentKind.Narration, SourceTag, start, _text.Length), start));
        }

        private void Quote(string text)
        {
            int start = _text.Length;
            _text.Append('“').Append(text).Append('”');
            Pieces.Add(new SplitSegment(new Segment(SegmentKind.Quote, text, start, _text.Length, Seagull), start + 1));
        }

        // The quote's first sentence, then the second with its tag.
        public IReadOnlyList<SentenceSpan> Sentences() => [new SentenceSpan(0, Pieces[0].Segment.SourceEnd), new SentenceSpan(Pieces[1].Segment.SourceStart, Text.Length)];
    }

    private static readonly Dictionary<string, string> Table = new()
    {
        [QuoteOne] = QuoteOneFa,
        [QuoteTwo] = QuoteTwoFa,
        [SourceTag] = TagValue,
    };

    private static Task<IReadOnlyList<SplitSegment>> JoinAsync(Page page, string spoken, IReadOnlyDictionary<string, string>? written = null) =>
        StoryTranslation.TranslateJoinedAsync(page.Pieces, (t, _) => Task.FromResult(Table[t]), spoken, "en", page.Text, page.Sentences(), CancellationToken.None, writtenLines: written);

    [Theory]
    [InlineData("fa")]
    [InlineData("ar")]
    public async Task The_saying_is_read_first_then_the_quote_then_the_action(string language)
    {
        Page page = new();

        IReadOnlyList<SplitSegment> joined = await JoinAsync(page, language);

        Assert.Equal([Saying, QuoteOneFa, QuoteTwoFa, Action], joined.Select(p => p.Segment.Text));
        Assert.Equal([SegmentKind.Narration, SegmentKind.Quote, SegmentKind.Quote, SegmentKind.Narration], joined.Select(p => p.Segment.Kind));
        Assert.Equal([false, false, false, true], joined.Select(p => p.ActionPart));
        Assert.Equal([true, false, false, false], joined.Select(p => p.IntroducesQuote));
        Assert.All(joined.Where(p => p.Segment.Kind == SegmentKind.Narration), p => Assert.Equal((page.Pieces[2].Segment.SourceStart, page.Pieces[2].Segment.SourceEnd), (p.Segment.SourceStart, p.Segment.SourceEnd)));
    }

    [Fact]
    public async Task The_page_shows_the_owners_line_when_the_table_writes_it_whole_and_without_an_entry_the_join_marks_it_itself()
    {
        Page page = new();
        var written = new Dictionary<string, string> { [LineKey] = OwnersLine };

        TranslatedStory whole = TranslatedStoryBuilder.Build([new StoryPage(page.Text, null)], page.Sentences(), await JoinAsync(page, "fa", written), language: "fa");
        TranslatedStory joined = TranslatedStoryBuilder.Build([new StoryPage(page.Text, null)], page.Sentences(), await JoinAsync(page, "fa"), language: "fa");

        Assert.Equal(OwnersLine, whole.Text);
        Assert.EndsWith("»" + " " + Action, joined.Text);
        Assert.Contains(Saying + ":", joined.Text);
    }

    [Fact]
    public void The_whole_line_is_the_saying_with_its_colon_the_quotes_in_guillemets_then_the_action()
    {
        Assert.Equal(OwnersLine, WrittenLines.Compose([Saying], [QuoteOneFa, QuoteTwoFa], [Action]));
        Assert.Equal("پیم گفت: «سلام!»", WrittenLines.Compose(["پیم گفت"], ["سلام!"], []));
    }

    [Theory]
    [InlineData("de")]
    [InlineData("nb")]
    public async Task Another_language_keeps_the_order_it_was_translated_in(string language)
    {
        Page page = new();

        IReadOnlyList<SplitSegment> result = await StoryTranslation.TranslateJoinedAsync(
            page.Pieces, (t, _) => Task.FromResult(t == SourceTag ? "Seagull sagte, und rannte" : "Q"), language, "en", page.Text, page.Sentences(), CancellationToken.None);

        Assert.Equal(["Q", "Q", "Seagull sagte, und rannte"], result.Select(p => p.Segment.Text));
        Assert.DoesNotContain(result, p => p.ActionPart);
    }

    [Fact]
    public void A_tag_with_no_action_keeps_the_whole_tag_first()
    {
        Page page = new();
        IReadOnlyList<SplitSegment> translated = [.. page.Pieces.Take(2).Select(p => p with { Segment = p.Segment with { Text = "Q" } }), page.Pieces[2] with { Segment = page.Pieces[2].Segment with { Text = "TAG." } }];

        IReadOnlyList<SplitSegment> joined = SpeakerFirst.Join(translated, "fa", "en", page.Text, page.Sentences());

        Assert.Equal(["TAG.", "Q", "Q"], joined.Select(p => p.Segment.Text));
    }

    [Fact]
    public void The_marker_splits_a_tag_in_two_and_a_marker_with_one_side_empty_is_dropped()
    {
        Assert.Equal(("a", "b c"), SpeakerFirst.SplitAction("a" + Mark + "b" + Mark + "c"));
        Assert.Equal(("a", string.Empty), SpeakerFirst.SplitAction("a" + Mark));
        Assert.Equal(("b", string.Empty), SpeakerFirst.SplitAction(Mark + "b"));
        Assert.Equal(("a b", string.Empty), SpeakerFirst.SplitAction("a b"));
        Assert.True(SpeakerFirst.HasActionMark(TagValue));
        Assert.False(SpeakerFirst.HasActionMark("a b"));
        Assert.False(SpeakerFirst.HasActionMark("a⟂b"));
        Assert.Equal(("a⟂b", string.Empty), SpeakerFirst.SplitAction("a⟂b"));
    }

    [Fact]
    public void A_mark_without_its_spaces_fails_check()
    {
        Assert.Contains(SpeakerFirstLines.Problems(Book(Saying + "⟂" + Action, OwnersLine), strict: true), p => p.Contains("without a space"));
    }

    // “Q1,” said Seagull, and ran, “Q2,” said Seagull.: two tags in one sentence, the action on the first only.
    private static (List<SplitSegment> Pieces, string Text, IReadOnlyList<SentenceSpan> Sentences) TwoTags()
    {
        const string text = "“Q1,” said Seagull, and ran, “Q2,” said Seagull.";
        string[] parts = ["Q1,", "said Seagull, and ran,", "Q2,", "said Seagull."];
        var pieces = new List<SplitSegment>();
        foreach (string part in parts)
        {
            int start = text.IndexOf(part, StringComparison.Ordinal);
            bool quote = part.StartsWith('Q');
            pieces.Add(new SplitSegment(new Segment(quote ? SegmentKind.Quote : SegmentKind.Narration, part, start, start + part.Length, quote ? Seagull : null), start));
        }

        return (pieces, text, [new SentenceSpan(0, text.Length)]);
    }

    [Fact]
    public void An_action_on_only_the_first_of_two_tags_is_read_after_both_quotes_and_check_refuses_it()
    {
        (List<SplitSegment> pieces, string text, IReadOnlyList<SentenceSpan> sentences) = TwoTags();
        string[] values = ["Q1", "S1" + Mark + "A1", "Q2", "S2"];
        IReadOnlyList<SplitSegment> translated = pieces.Select((p, i) => p with { Segment = p.Segment with { Text = values[i] } }).ToList();

        (IReadOnlyList<SplitSegment> spoken, _) = SpeakerFirst.ExpandActions(translated, pieces);
        IReadOnlyList<SplitSegment> joined = SpeakerFirst.Join(spoken, "fa", "en", text, sentences);
        var table = pieces.Select((p, i) => (p.Segment.Text, values[i])).ToDictionary(t => t.Text, t => t.Item2);
        var book = new BookLines("t", "fa", pieces, SpeakerFirst.Lines(pieces, "fa", text, sentences), table);

        Assert.Equal(["S1", "S2", "Q1", "Q2", "A1"], joined.Select(p => p.Segment.Text));
        Assert.Contains(SpeakerFirstLines.Problems(book, strict: true), p => p.Contains("not the line's last tag"));
    }

    [Fact]
    public async Task A_marker_in_a_quote_is_not_split()
    {
        SplitSegment quote = new(new Segment(SegmentKind.Quote, "x", 0, 3, Seagull), 0);

        IReadOnlyList<SplitSegment> result = await StoryTranslation.TranslateAsync([quote], (_, _) => Task.FromResult("a" + Mark + "b"), CancellationToken.None);

        Assert.Single(result);
        Assert.False(result[0].ActionPart);
    }

    [Fact]
    public void The_highlight_of_the_four_pieces_never_goes_back()
    {
        Page page = new();
        IReadOnlyList<SplitSegment> translated = page.Pieces.Select(p => p with { Segment = p.Segment with { Text = Table[p.Segment.Text] } }).ToList();

        (IReadOnlyList<SplitSegment> spoken, IReadOnlyList<SplitSegment> source) = SpeakerFirst.ExpandActions(translated, page.Pieces);
        IReadOnlyList<int> highlights = SpeakerFirst.HighlightSentences(source, "fa", page.Text, page.Sentences());
        IReadOnlyList<SplitSegment> joined = SpeakerFirst.Join(spoken, "fa", "en", page.Text, page.Sentences());
        IReadOnlyList<SplitSegment> sourceOrder = SpeakerFirst.JoinedSourceOrder(source, "fa", page.Text, page.Sentences());

        Assert.Equal(4, spoken.Count);
        Assert.Equal(highlights.Order(), highlights);
        Assert.Equal([Saying, QuoteOneFa, QuoteTwoFa, Action], joined.Select(p => p.Segment.Text));
        Assert.Equal([SourceTag, QuoteOne, QuoteTwo, SourceTag], sourceOrder.Select(p => p.Segment.Text));
    }

    [Fact]
    public void The_sentence_dump_lists_the_saying_and_the_action_as_two_narrator_clips()
    {
        const string stem = "three-little-pigs";
        Story pigs = StoreBuilder.Build(Books.SpecOf(stem));
        Dictionary<string, string> fa = new(pigs.Translations!["fa"]) { ["said Pim."] = "پیم گفت" + Mark + "و رفت." };
        Story story = pigs with { Translations = new Dictionary<string, IReadOnlyDictionary<string, string>>(pigs.Translations) { ["fa"] = fa } };

        IReadOnlyList<SpokenSentence> sentences = SentenceDump.Build(stem, story, "fa").Sentences;

        int saying = sentences.ToList().FindIndex(s => s.Text == "پیم گفت" && s.Source == "said Pim.");
        Assert.True(saying >= 0);
        Assert.Equal("A strong house takes time,", sentences[saying + 1].Source);
        Assert.Equal(("و رفت.", "said Pim.", true), (sentences[saying + 2].Text, sentences[saying + 2].Source, sentences[saying + 2].Narrator));
        Assert.True(sentences[saying].Narrator);
        Assert.Equal(sentences.Select(s => s.Sentence).Order(), sentences.Select(s => s.Sentence));
        Assert.Equal(Enumerable.Range(0, sentences.Count), sentences.Select(s => s.Index));
    }

    [Fact]
    public void The_sentence_dump_splits_the_action_when_the_read_is_not_regrouped()
    {
        const string stem = "three-little-pigs";
        Story pigs = StoreBuilder.Build(Books.SpecOf(stem));
        var fa = new Dictionary<string, string> { ["said Pim."] = "پیم گفت" + Mark + "و رفت." };
        Story story = pigs with { Translations = new Dictionary<string, IReadOnlyDictionary<string, string>>(pigs.Translations!) { ["fa"] = fa } };

        IReadOnlyList<SpokenSentence> sentences = SentenceDump.Build(stem, story, "fa").Sentences;

        int saying = sentences.ToList().FindIndex(s => s.Text == "پیم گفت" && s.Source == "said Pim.");
        Assert.True(saying >= 0);
        Assert.Equal(("و رفت.", "said Pim."), (sentences[saying + 1].Text, sentences[saying + 1].Source));
    }

    [Theory]
    [InlineData("said Owl, and he drew a line across the path with his stick.", true)]
    [InlineData("said Grampy Seagull, wiggling and giggling.", true)]
    [InlineData("said Seagull softly, and she closed her eyes.", true)]
    [InlineData("said Mouse with a smile.", false)]
    [InlineData("said Seagull softly.", false)]
    [InlineData("said Pim.", false)]
    [InlineData("said Big Billy in a big, deep voice.", false)]
    [InlineData("said Pim and ran home.", true)]
    [InlineData("said Seagull then flew away.", true)]
    [InlineData("said Hans yawning.", true)]
    [InlineData("said Pim and Pam.", false)]
    [InlineData("said Pim and the fox.", false)]
    [InlineData("said Mother, King of the Wood.", false)]
    [InlineData("said Pim during the storm.", false)]
    [InlineData("said Pim at the wedding.", false)]
    [InlineData("said the owl and flew home.", true)]
    [InlineData("said the owl and the fox.", false)]
    [InlineData("said Wolf and both pigs.", false)]
    [InlineData("said Wolf and two pigs.", false)]
    public void An_english_tag_has_an_action_after_a_comma_with_and_then_or_an_ing_clause(string tag, bool expected) =>
        Assert.Equal(expected, SpeakerFirstLines.TagHasAction(tag));

    private static BookLines Book(string tagValue, string? line = OwnersLine, string quoteValue = QuoteOneFa)
    {
        Page page = new();
        var table = new Dictionary<string, string> { [QuoteOne] = quoteValue, [QuoteTwo] = QuoteTwoFa, [SourceTag] = tagValue };
        if (line is not null)
        {
            table[LineKey] = line;
        }

        return new BookLines("t", "fa", page.Pieces, SpeakerFirst.Lines(page.Pieces, "fa", page.Text, page.Sentences()), table);
    }

    [Fact]
    public void A_tag_with_an_action_and_the_owners_whole_line_passes_check()
    {
        Assert.Empty(SpeakerFirstLines.Problems(Book(TagValue), strict: true));
    }

    [Fact]
    public void A_tag_with_an_action_and_no_marker_fails_check_speaker_first()
    {
        IReadOnlyList<string> problems = SpeakerFirstLines.Problems(Book(Saying + " " + Action), strict: true);

        string problem = Assert.Single(problems, p => p.Contains("has an action but its value"));
        Assert.Contains(Mark.Trim(), problem);
    }

    [Fact]
    public void A_tag_value_with_two_markers_fails_check()
    {
        string two = Saying + Mark + Action + Mark + "x";
        Assert.Single(SpeakerFirstLines.Problems(Book(two, Saying + ": «" + QuoteOneFa + " " + QuoteTwoFa + "» " + Action), strict: true), p => p.Contains("more than one action marker"));
    }

    [Fact]
    public void A_marker_with_nothing_on_one_side_or_inside_a_quote_fails_check()
    {
        Assert.Contains("one side", Assert.Single(SpeakerFirstLines.Problems(Book(Saying + Mark, Saying + ": «" + QuoteOneFa + " " + QuoteTwoFa + "»"), strict: true)));
        Assert.Contains("only a dialogue tag", Assert.Single(SpeakerFirstLines.Problems(Book(TagValue, OwnersLine, QuoteOneFa + Mark + "x"), strict: true).Where(p => p.Contains("quote piece"))));
    }

    [Fact]
    public void A_marker_on_a_piece_outside_every_regrouped_line_fails_check()
    {
        const string Stray = "Then it rained.";
        BookLines book = Book(TagValue);
        var source = book.Source.Append(new SplitSegment(new Segment(SegmentKind.Narration, Stray, 0, Stray.Length), 0)).ToList();
        var table = new Dictionary<string, string>(book.Table) { [Stray] = "x" + Mark + "y" };

        string problem = Assert.Single(SpeakerFirstLines.Problems(book with { Source = source, Table = table }, strict: true));

        Assert.Contains("not a dialogue tag", problem);
        Assert.Contains(Stray, problem);
    }

    [Fact]
    public void A_whole_line_that_puts_the_action_before_the_quote_does_not_match_its_pieces()
    {
        string wrong = Saying + " " + Action + ": «" + QuoteOneFa + " " + QuoteTwoFa + "»";

        Assert.Contains("does not match its pieces", Assert.Single(SpeakerFirstLines.Problems(Book(TagValue, wrong), strict: true)));
    }
}
