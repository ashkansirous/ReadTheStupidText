using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader.BookBuilder;

/// <summary>One book's dialogue lines in one speaker-first language (Slice 491): the story's source pieces, its lines, and the language's table as it is in the file.</summary>
internal sealed record BookLines(string Stem, string Language, IReadOnlyList<SplitSegment> Source, IReadOnlyList<SpeakerFirst.DialogueLine> Lines, IReadOnlyDictionary<string, string> Table);

/// <summary>What <see cref="SpeakerFirstLines.Convert"/> did to one language of one book.</summary>
internal sealed record LineConversion(int Lines, int Added, int Changed, IReadOnlyList<string> NeedsHuman);

/// <summary>
/// Dialogue lines written whole, speaker first, in a book's own <c>translations/fa.json</c> and <c>ar.json</c> (Slice 491, <see cref="WrittenLines"/>). <c>speaker-first-lines [&lt;stem&gt;...]</c> writes one whole-line
/// entry for every quote the speaker-first join puts its tag in front of, from the piece entries and today's join (the same words, colon and quote marks the app showed), and leaves every piece entry untouched, so no clip text changes.
/// A line the join leaves quote first (a tag with an action clause, a tag that does not end the quote's sentence, a quote that began earlier) is listed for a human and written to nothing.
/// <c>check</c> holds a book that has whole-line entries to the rule (every such line has an entry that matches its pieces, and none is left quote first); <c>check-speaker-first</c> holds every book to it.
/// </summary>
internal static class SpeakerFirstLines
{
    private static readonly JsonSerializerOptions ReadOptions = new() { ReadCommentHandling = JsonCommentHandling.Skip };

    /// <summary>The languages that put the speaker first and that a book written in <paramref name="storyLanguage"/> is translated into.</summary>
    internal static IEnumerable<string> LanguagesFor(string storyLanguage) =>
        UiLanguage.Supported.Where(SpeakerFirst.Applies).Where(l => UiLanguage.Resolve(l) != UiLanguage.Resolve(storyLanguage));

    /// <summary>The book's lines for a language, or null when the book has no table file for it.</summary>
    internal static BookLines? Load(BookFolder book, Story story, string language)
    {
        string path = Path.Combine(book.TranslationsPath, $"{language}.json");
        if (!File.Exists(path))
        {
            return null;
        }

        var table = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path), ReadOptions) ?? [];
        LanguageRules rules = LanguageRules.For(UiLanguage.Resolve(story.Language));
        LineBreakMap breaks = story.BreakMap();
        IReadOnlyList<SentenceSpan> spans = StorySentences.Build(story.Text, rules, breaks);
        AttributionResult resolved = StoryCast.Resolve(new SpeakerAttributor(rules).Attribute(story.Text, new StorySegmenter(rules).Split(story.Text, breaks)), story.Cast);
        IReadOnlyList<SplitSegment> source = StoryPieces.Split(story, resolved, spans, 0);
        return new BookLines(book.Stem, language, source, SpeakerFirst.Lines(source, language, story.Text, spans), table);
    }

    /// <summary>The whole line the pieces make (what the join and the page showed), or null when a piece it needs has no translation in the table.</summary>
    internal static string? Expected(BookLines book, SpeakerFirst.DialogueLine line)
    {
        List<string?> tags = line.Tags.Select(i => TextOf(book, i)).ToList();
        List<string?> quotes = line.Quotes.Select(i => TextOf(book, i)).ToList();
        if (tags.Concat(quotes).Any(t => t is null))
        {
            return null;
        }

        // A tag with an action (its value holds the marker) reads its saying first and its action after the quote (the join's order, Slice 491).
        var parts = tags.Select(t => SpeakerFirst.SplitAction(t!)).ToList();
        List<string> actions = parts.Where(p => p.Action.Length > 0).Select(p => p.Action).ToList();
        return WrittenLines.Compose(parts.Select(p => p.Saying).ToList(), quotes!, actions);
    }

    /// <summary>
    /// Whether an English dialogue tag says what the speaker did after the saying: a clause that starts with "and" or "then" (after a comma or straight after the speaker), or with an "-ing" verb ("said Owl, and he drew a line", "said Pim and ran home", "said Grampy, wiggling and giggling", "said Hans yawning").
    /// A manner phrase ("said Mouse with a smile", "said Seagull softly") is not an action.
    /// </summary>
    internal static bool TagHasAction(string tag) => ActionClause.IsMatch(tag);

    // "and" or "then" after a comma, or straight after the speaker, then a word that is not an article, possessive or "to" ("said Pim and ran home", "said Hans then left"; "said Pim and the fox" is two speakers);
    // or a lowercase "-ing" verb after a comma or the speaker that is not a time word ("said Hans yawning", "said Grampy, wiggling"; "said Mother, King of..." and "said Pim during the storm" are not).
    private const string NotAnAction = @"(?!(?:the|a|an|his|her|their|my|its|our|your|to|of|some|all|many|other|both|two|three|four|several|each|everyone)\b)";
    private const string NotATimeWord = @"(?!(?:during|morning|evening|nothing|something|anything|everything|according|being|thing)\b)";
    private static readonly Regex ActionClause = new(
        @",\s*(?:and|then)\s+" + NotAnAction + @"\p{L}|(?:(?<=\p{Lu}\p{L}*)|(?<=\s(?:the|a|an)\s+\p{L}+))\s+(?:and|then)\s+" + NotAnAction + @"\p{Ll}" +
        @"|,\s*" + NotATimeWord + @"\p{Ll}\p{L}{2,}ing\b|(?<=\p{Lu}\p{L}*)\s+" + NotATimeWord + @"\p{Ll}\p{L}{2,}ing\b",
        RegexOptions.CultureInvariant);

    // A piece with no letter is not translated (it is spoken as it is); any other piece needs its own entry.
    private static string? TextOf(BookLines book, int index)
    {
        string source = book.Source[index].Segment.Text;
        if (!source.Any(char.IsLetter))
        {
            return source;
        }

        return book.Table.TryGetValue(source, out string? translated) ? translated : null;
    }

    private static string Describe(BookLines book, SpeakerFirst.DialogueLine line) =>
        $"{book.Stem} {book.Language}: \"{string.Join(" | ", line.Pieces.Select(i => book.Source[i].Segment.Text))}\"";

    // The saying/action split (Slice 491): a tag piece with an action in the story must hold the marker in its Persian or Arabic value, the marker needs text on both sides, and only a tag piece may hold one.
    private static IEnumerable<string> ActionProblems(BookLines book, SpeakerFirst.DialogueLine line)
    {
        foreach (int i in line.Pieces)
        {
            string source = book.Source[i].Segment.Text;
            bool isTag = line.Tags.Contains(i);
            if (!book.Table.TryGetValue(source, out string? value) || (!isTag && !SpeakerFirst.HasActionMark(value)))
            {
                continue;
            }

            if (!isTag)
            {
                yield return $"{Describe(book, line)}: the quote piece \"{source}\" holds the action marker \"{SpeakerFirst.ActionMarker.Trim()}\" (only a dialogue tag does)";
            }
            else if (SpeakerFirst.HasActionMark(value) && value.Split(SpeakerFirst.ActionMarker).Length > 2)
            {
                yield return $"{Describe(book, line)}: the tag \"{source}\" holds more than one action marker \"{SpeakerFirst.ActionMarker.Trim()}\" (\"{value}\"): write one saying, one marker, one action";
            }
            else if (SpeakerFirst.HasActionMark(value) && SpeakerFirst.SplitAction(value).Action.Length == 0)
            {
                yield return $"{Describe(book, line)}: the tag \"{source}\" holds the action marker with no saying or no action on one side (\"{value}\")";
            }
            else if (TagHasAction(source) && !SpeakerFirst.HasActionMark(value))
            {
                yield return $"{Describe(book, line)}: the tag \"{source}\" has an action but its value \"{value}\" has no action marker \"{SpeakerFirst.ActionMarker.Trim()}\": write the saying, the marker, then the action (spoken register)";
            }
        }

        foreach (int i in line.Tags.Take(line.Tags.Count - 1).Where(i => book.Table.TryGetValue(book.Source[i].Segment.Text, out string? v) && SpeakerFirst.HasActionMark(v)))
        {
            yield return $"{Describe(book, line)}: the tag \"{book.Source[i].Segment.Text}\" has an action but is not the line's last tag, so the action would be read after the later tag's saying (give the action to the last tag)";
        }
    }

    // The action marker on a piece outside every regrouped line (a quote or narration piece, or a tag the join leaves quote first) would be shown and spoken as it is (Slice 491 review).
    private static IEnumerable<string> StrayMarkerProblems(BookLines book)
    {
        HashSet<int> grouped = book.Lines.Where(l => l.Regrouped).SelectMany(l => l.Pieces).ToHashSet();
        HashSet<string> tagTexts = book.Lines.Where(l => l.Regrouped).SelectMany(l => l.Tags).Select(i => book.Source[i].Segment.Text).ToHashSet();
        return Enumerable.Range(0, book.Source.Count)
            .Where(i => !grouped.Contains(i))
            .Select(i => book.Source[i].Segment.Text)
            .Where(t => !tagTexts.Contains(t) && book.Table.TryGetValue(t, out string? v) && SpeakerFirst.HasActionMark(v))
            .Distinct()
            .Select(t => $"{book.Stem} {book.Language}: the piece \"{t}\" holds the action marker \"{SpeakerFirst.ActionMarker.Trim()}\" but is not a dialogue tag the join regroups (only such a tag may)");
    }

    // The app splits only the spaced marker, so a mark without a space on both sides would be shown and spoken as it is.
    private static IEnumerable<string> BareMarkProblems(BookLines book) =>
        book.Table.Where(e => e.Value.Replace(SpeakerFirst.ActionMarker, string.Empty).Contains(SpeakerFirst.ActionMarker.Trim()))
            .Select(e => $"{book.Stem} {book.Language}: the value of \"{e.Key}\" holds the action mark \"{SpeakerFirst.ActionMarker.Trim()}\" without a space on both sides (write \"{SpeakerFirst.ActionMarker}\")");

    /// <summary>The problems <c>check</c> reports for one language of one book. A book with no whole-line entry yet is not held to the rule unless <paramref name="strict"/> (it has not been converted).</summary>
    internal static IReadOnlyList<string> Problems(BookLines book, bool strict)
    {
        bool converted = book.Table.Keys.Any(WrittenLines.IsLineKey);
        if (!converted && !strict)
        {
            return [];
        }

        var problems = new List<string>();
        var wanted = new HashSet<string>();
        foreach (SpeakerFirst.DialogueLine line in book.Lines)
        {
            problems.AddRange(LineProblems(book, line, wanted));
        }

        problems.AddRange(StrayMarkerProblems(book));
        problems.AddRange(BareMarkProblems(book));
        problems.AddRange(book.Table.Keys.Where(k => WrittenLines.IsLineKey(k) && !wanted.Contains(k)).Select(k => $"{book.Stem} {book.Language}: the line entry \"{k}\" matches no dialogue line of the story (run: speaker-first-lines {book.Stem})"));
        return problems;
    }

    private static IEnumerable<string> LineProblems(BookLines book, SpeakerFirst.DialogueLine line, HashSet<string> wanted)
    {
        if (!line.Regrouped)
        {
            yield return $"{Describe(book, line)} is a dialogue line stored quote first and the join cannot put its tag first (an action clause in the tag, a tag that does not end the quote's sentence, or a quote that began earlier): reword the story text so the tag stands alone, or ask for a rule";
            yield break;
        }

        string key = WrittenLines.KeyOf(book.Source, line);
        wanted.Add(key);
        foreach (string problem in ActionProblems(book, line))
        {
            yield return problem;
        }

        string? expected = Expected(book, line);
        if (!book.Table.TryGetValue(key, out string? written))
        {
            yield return $"{Describe(book, line)} has no whole speaker-first line entry (run: speaker-first-lines {book.Stem})";
        }
        else if (string.IsNullOrWhiteSpace(written))
        {
            yield return $"{Describe(book, line)} has an empty line entry, so the page would show nothing for it (run: speaker-first-lines {book.Stem})";
        }
        else if (expected is not null && written != expected)
        {
            yield return $"{Describe(book, line)} has a line entry that does not match its pieces: has \"{written}\", the pieces make \"{expected}\" (run: speaker-first-lines {book.Stem})";
        }
    }

    /// <summary>The problems of every named book's fa and ar tables (see <see cref="Problems"/>); a book that cannot be loaded is a problem of its own.</summary>
    internal static IReadOnlyList<string> CheckBooks(IEnumerable<BookFolder> books, bool strict, IReadOnlySet<string>? baseline = null)
    {
        var problems = new List<string>();
        foreach (BookFolder book in books.Where(b => Directory.Exists(b.TranslationsPath)))
        {
            try
            {
                Story story = SentenceDump.StoryOf(book.Stem);
                List<BookLines> loaded = LanguagesFor(story.Language).Select(l => Load(book, story, l)).OfType<BookLines>().ToList();
                problems.AddRange(baseline is not null && baseline.Contains(book.Stem) ? BaselineProblems(book, loaded) : loaded.SelectMany(l => Problems(l, strict)));
            }
            catch (Exception e) when (e is InvalidOperationException or JsonException or IOException)
            {
                problems.Add($"{book.Stem}: the speaker-first lines could not be checked: {e.Message}");
            }
        }

        if (baseline is not null)
        {
            problems.AddRange(StaleBaselineStems(baseline));
        }

        return problems;
    }

    // A listed stem that matches no book of the repo (a typo, a deleted book) holds nothing back and hides nothing: delete it.
    private static IEnumerable<string> StaleBaselineStems(IReadOnlySet<string> baseline) =>
        baseline.Where(stem => Books.All.All(b => b.Stem != stem)).Select(stem => $"{stem}: is listed in SpeakerFirstBaseline.txt but no such book exists: delete its line from the list");

    /// <summary>The books <c>check</c> does not hold to the rule yet (Slice 491): the stems in <c>SpeakerFirstBaseline.txt</c>, one per line, <c>#</c> for comments. The list may only shrink.</summary>
    internal static IReadOnlySet<string> Baseline() =>
        File.ReadAllLines(Path.Combine(Books.RepoRoot(), "tools", "dino", "DinoReader.BookBuilder", "SpeakerFirstBaseline.txt"))
            .Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')).ToHashSet(StringComparer.Ordinal);

    // A listed book is skipped while it is unconverted; once any of its tables has a whole-line entry it must leave the list (and is then held to the rule).
    // A listed book with no dialogue line left to convert is stale too.
    private static IEnumerable<string> BaselineProblems(BookFolder book, IReadOnlyList<BookLines> loaded)
    {
        if (loaded.Any(l => l.Table.Keys.Any(WrittenLines.IsLineKey)))
        {
            return [$"{book.Stem}: is listed in SpeakerFirstBaseline.txt but already has whole-line entries: delete its line from the list"];
        }

        return loaded.Count > 0 && loaded.All(l => Problems(l, strict: true).Count == 0)
            ? [$"{book.Stem}: is listed in SpeakerFirstBaseline.txt but has no dialogue line left to convert: delete its line from the list"]
            : [];
    }

    /// <summary><c>check-speaker-first</c>: every book (or the named ones) must write its dialogue lines whole in fa and ar.</summary>
    public static int CheckRun(IReadOnlyList<string> stems)
    {
        IReadOnlyList<string> problems = CheckBooks(stems.Count == 0 ? Books.All : stems.Select(Books.Folder), strict: true);
        problems.ToList().ForEach(Console.Error.WriteLine);
        Console.WriteLine(problems.Count == 0 ? "Every Persian and Arabic dialogue line is written whole, speaker first." : $"{problems.Count} problem(s).");
        return problems.Count == 0 ? 0 : 1;
    }

    /// <summary><c>speaker-first-lines</c>: writes the whole-line entries of each named book (all by default) for fa and ar and reports each language.</summary>
    public static int Run(IReadOnlyList<string> stems)
    {
        var needsHuman = new List<string>();
        foreach (BookFolder book in stems.Count == 0 ? Books.All : stems.Select(Books.Folder))
        {
            Story story = SentenceDump.StoryOf(book.Stem);
            foreach (string language in LanguagesFor(story.Language))
            {
                if (Load(book, story, language) is not { } loaded)
                {
                    continue;
                }

                LineConversion result = Convert(book, loaded);
                Console.WriteLine($"{book.Stem} {language}: {result.Lines} dialogue lines, {result.Added} written, {result.Changed} rewritten, {result.NeedsHuman.Count} for a human; every piece entry untouched (0 clip texts change)");
                needsHuman.AddRange(result.NeedsHuman);
            }
        }

        needsHuman.ForEach(Console.Error.WriteLine);
        return needsHuman.Count == 0 ? 0 : 1;
    }

    /// <summary>Rewrites the book's table file for the language: every existing line entry dropped and one written for each regrouped line, placed after the last of its piece entries; the piece entries and the file's layout stay.</summary>
    internal static LineConversion Convert(BookFolder book, BookLines loaded)
    {
        var needsHuman = new List<string>();
        var entries = new List<(string Key, string Value)>();
        foreach (SpeakerFirst.DialogueLine line in loaded.Lines)
        {
            if (!line.Regrouped)
            {
                needsHuman.Add($"{Describe(loaded, line)} is stored quote first and the join leaves it so: needs a human");
            }
            else if (Expected(loaded, line) is { } whole)
            {
                entries.Add((WrittenLines.KeyOf(loaded.Source, line), whole));
            }
            else
            {
                needsHuman.Add($"{Describe(loaded, line)} has a piece with no translation: translate it first");
            }
        }

        string path = Path.Combine(book.TranslationsPath, $"{loaded.Language}.json");
        string original = File.ReadAllText(path);
        (string json, int added, int changed) = Rewrite(original, entries);
        if (json != original)
        {
            File.WriteAllText(path, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }

        return new LineConversion(loaded.Lines.Count(l => l.Regrouped), added, changed, needsHuman);
    }

    /// <summary>The table text with its line entries replaced by <paramref name="lines"/> (story order), each after the last piece entry of its key's pieces (a line whose pieces are all unknown goes at the end).
    /// Same indentation and line endings as <paramref name="original"/>; two lines with one key must agree.</summary>
    internal static (string Json, int Added, int Changed) Rewrite(string original, IReadOnlyList<(string Key, string Value)> lines)
    {
        var root = JsonNode.Parse(original, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip })!.AsObject();
        var oldLines = root.Where(p => WrittenLines.IsLineKey(p.Key)).ToDictionary(p => p.Key, p => (string?)p.Value);
        var unique = new Dictionary<string, string>();
        foreach ((string key, string value) in lines)
        {
            if (unique.TryGetValue(key, out string? seen) && seen != value)
            {
                throw new InvalidOperationException($"Two dialogue lines share the key \"{key}\" and read differently (\"{seen}\" and \"{value}\"): the same words twice must be written the same.");
            }

            unique[key] = value;
        }

        string[] order = root.Select(p => p.Key).Where(k => !WrittenLines.IsLineKey(k)).ToArray();
        var after = unique.GroupBy(p => AnchorOf(p.Key, order), StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        var result = new JsonObject();
        foreach (string key in order)
        {
            result[key] = root[key]!.DeepClone();
            foreach (var line in after.GetValueOrDefault(key) ?? [])
            {
                result[line.Key] = line.Value;
            }
        }

        foreach (var line in after.GetValueOrDefault(string.Empty) ?? [])
        {
            result[line.Key] = line.Value;
        }

        int added = unique.Keys.Count(k => !oldLines.ContainsKey(k));
        int changed = unique.Count(p => oldLines.TryGetValue(p.Key, out string? old) && old != p.Value);
        return (Serialize(result, original), added, changed);
    }

    // The piece entry a line goes after: the last, in the table's order, of the pieces its key is made of.
    private static string AnchorOf(string lineKey, string[] order)
    {
        string[] pieces = lineKey.Split(WrittenLines.KeySeparator);
        int last = pieces.Select(p => Array.IndexOf(order, p)).DefaultIfEmpty(-1).Max();
        return last < 0 ? string.Empty : order[last];
    }

    private static string Serialize(JsonObject root, string original)
    {
        string newLine = original.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var options = new JsonWriterOptions { Indented = true, IndentSize = 2, NewLine = newLine, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, options))
        {
            root.WriteTo(writer);
        }

        string text = Encoding.UTF8.GetString(stream.ToArray());
        return original.EndsWith('\n') ? text + newLine : text;
    }
}
