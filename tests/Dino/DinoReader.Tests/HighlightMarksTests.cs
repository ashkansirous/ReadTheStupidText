using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>The live highlight of a regrouped Persian or Arabic line (Slice 491 review): the session marks each piece by its source sentence, so a quote before its tag must not take the mark back.</summary>
public class HighlightMarksTests
{
    private static readonly string[] Books =
    [
        "billy-goats-gruff", "elves-and-shoemaker", "freddy-and-the-slipper", "gingerbread-man", "goldilocks", "jack-and-the-beanstalk", "love-from-seagull-island",
        "red-riding-hood", "tortoise-and-hare", "ugly-duckling", "x-marks-the-treasure", "good-enough", "lion-and-mouse", "little-red-hen", "town-mouse-country-mouse",
    ];

    [Fact]
    public void The_mark_never_goes_below_the_last_one_of_the_read()
    {
        var marks = new HighlightMarks();

        Assert.Equal(28, marks.Next(28));
        Assert.Equal(28, marks.Next(26));
        Assert.Equal(28, marks.Next(27));
        Assert.Equal(29, marks.Next(29));
    }

    [Theory]
    [InlineData("fa", false)]
    [InlineData("fa", true)]
    [InlineData("ar", false)]
    [InlineData("ar", true)]
    public void A_regrouped_book_read_in_play_order_never_marks_a_lower_sentence_than_before(string language, bool wholePieces)
    {
        int backwardsWithoutTheGuard = 0;
        foreach (string book in Books)
        {
            Story story = SentenceDump.StoryOf(book);
            LanguageRules rules = LanguageRules.For(UiLanguage.Resolve(story.Language));
            IReadOnlyList<SentenceSpan> sentences = StorySentences.Build(story.Text, rules, story.BreakMap());
            AttributionResult resolved = StoryCast.Resolve(new SpeakerAttributor(rules).Attribute(story.Text, new StorySegmenter(rules).Split(story.Text, story.BreakMap())), story.Cast);
            IReadOnlyList<SplitSegment> pieces = StoryPieces.Split(story, resolved, sentences, 0, wholePieces);
            IReadOnlyList<SplitSegment> inPlayOrder = SpeakerFirst.JoinedSourceOrder(pieces, language, story.Text, sentences);

            backwardsWithoutTheGuard += CountBackwards(sentences, inPlayOrder, out int backwardsWithTheGuard);

            Assert.Equal(0, backwardsWithTheGuard);
        }

        Assert.True(backwardsWithoutTheGuard > 0, "the books have regrouped lines whose quote lies in an earlier sentence than the tag, so the guard is what keeps the mark forward");
    }

    private static int CountBackwards(IReadOnlyList<SentenceSpan> sentences, IReadOnlyList<SplitSegment> inPlayOrder, out int guarded)
    {
        var marks = new HighlightMarks();
        int raw = 0;
        int last = -1;
        int lastGuarded = -1;
        guarded = 0;
        foreach (SplitSegment piece in inPlayOrder)
        {
            int sentence = StorySentences.IndexAt(sentences, piece.Segment.SourceStart);
            raw += sentence < last ? 1 : 0;
            last = sentence;
            int marked = marks.Next(sentence);
            guarded += marked < lastGuarded ? 1 : 0;
            lastGuarded = marked;
        }

        return raw;
    }

    // ReadingSession needs the MAUI main thread, so its wiring is pinned on its source (the pattern of ReadingPauseStateTests): a piece and a part take both mark through the read's HighlightMarks.
    [Fact]
    public void The_session_marks_a_piece_and_a_part_take_through_the_reads_marks()
    {
        string session = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "ReadingSession.cs"));

        Assert.Contains("MarkSentence(read, segment.SourceStart);", session);
        Assert.Contains("MarkSentence(read, take.SourceStart);", session);
        Assert.Contains("int marked = read.Marks.Next(sentence);", session);
    }
}
