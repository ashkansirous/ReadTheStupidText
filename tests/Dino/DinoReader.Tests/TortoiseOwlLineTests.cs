using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>
/// Tortoise and Hare page 4 with the book's real Farsi and Arabic tables (Slice 491 device finding): «Owl said: "I'll be the judge!" and drew a line». The page shows the whole-line entry (saying, quote in « », action),
/// the read plays the saying, the quote, then the action, and the highlight never goes back.
/// </summary>
public class TortoiseOwlLineTests
{
    private const string Quote = "I'll be the judge!";
    private const string Tag = "said Owl, and he drew a line across the path with his stick.";

    private sealed record Built(Story Story, IReadOnlyList<SentenceSpan> Sentences, IReadOnlyList<SplitSegment> Pieces, IReadOnlyList<SplitSegment> Played, TranslatedStory Page);

    private static async Task<Built> BuildAsync(string language, bool wholePieces, bool forSpeech)
    {
        Story story = SentenceDump.StoryOf("tortoise-and-hare");
        LanguageRules rules = LanguageRules.For(UiLanguage.Resolve(story.Language));
        IReadOnlyList<SentenceSpan> sentences = StorySentences.Build(story.Text, rules, story.BreakMap());
        AttributionResult resolved = StoryCast.Resolve(new SpeakerAttributor(rules).Attribute(story.Text, new StorySegmenter(rules).Split(story.Text, story.BreakMap())), story.Cast);
        IReadOnlyList<SplitSegment> pieces = StoryPieces.Split(story, resolved, sentences, 0, wholePieces);
        PieceTranslator table = forSpeech ? BundledTranslations.ComposeSpoken(story, language, null) : BundledTranslations.Compose(story, language, null);
        IReadOnlyList<SplitSegment> played = await StoryTranslation.TranslateJoinedAsync(
            pieces, table, language, story.Language, story.Text, sentences, CancellationToken.None, writtenLines: BundledTranslations.TableFor(story, language));
        return new Built(story, sentences, pieces, played, TranslatedStoryBuilder.Build(story.Pages, sentences, played, language: language));
    }

    [Theory]
    [InlineData("fa", false, false)]
    [InlineData("fa", true, false)]
    [InlineData("fa", false, true)]
    [InlineData("ar", false, false)]
    [InlineData("ar", true, false)]
    [InlineData("ar", false, true)]
    public async Task The_page_shows_the_whole_line_entry_saying_then_quote_then_action(string language, bool wholePieces, bool forSpeech)
    {
        Built b = await BuildAsync(language, wholePieces, forSpeech);
        string whole = BundledTranslations.TableFor(b.Story, language)![WrittenLines.KeyOf([Quote, Tag])];

        int sentence = b.Sentences.ToList().FindIndex(s => b.Story.Text[s.Start..s.End].Contains(Quote));
        string shown = b.Page.Text[b.Page.Sentences[sentence].Start..b.Page.Sentences[sentence].End];

        Assert.Equal(whole, shown);
        Assert.Contains(b.Page.Pages.Select(p => p.Text), t => t.Contains(whole));
        Assert.True(whole.IndexOf('«') > 0 && whole.IndexOf('»') < whole.Length - 1, "the whole-line entry has its action after the quote");
    }

    [Theory]
    [InlineData("fa")]
    [InlineData("ar")]
    public async Task The_read_plays_the_saying_the_quote_then_the_action_and_the_highlight_never_goes_back(string language)
    {
        Built b = await BuildAsync(language, wholePieces: false, forSpeech: true);
        string tagValue = BundledTranslations.TableFor(b.Story, language)![Tag];
        (string saying, string action) = SpeakerFirst.SplitAction(tagValue);
        string quote = BundledTranslations.TableFor(b.Story, language)![Quote];
        int at = b.Played.ToList().FindIndex(p => p.Segment.Text == saying);

        Assert.Equal([saying, quote, action], b.Played.Skip(at).Take(3).Select(p => p.Segment.Text));
        Assert.Equal([false, false, true], b.Played.Skip(at).Take(3).Select(p => p.ActionPart));

        IReadOnlyList<int> marks = SpeakerFirst.HighlightSentences(b.Pieces, language, b.Story.Text, b.Sentences);
        Assert.Equal(marks.Order(), marks);
    }
}
