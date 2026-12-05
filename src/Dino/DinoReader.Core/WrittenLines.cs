namespace DinoReader.Core;

/// <summary>
/// Dialogue lines a speaker-first book (Persian, Arabic) writes whole (Slice 491). The book's table for the language holds, beside the piece entries the voices read (the tag by the narrator, the quote by the character,
/// each with its own clip), one entry per dialogue line whose key is the line's source pieces joined with <see cref="KeySeparator"/> and whose value is the line itself in the order the language says it:
/// «پیپ گفت: «آخ جون!»» (the tag, its colon, the quote in « »). Whatever reads the table, the app's page or a tool that prints the book, shows that text as it is, with no reordering and no marks added at read time.
/// The pieces keep their own texts, so no clip changes; the join still plays the tag before the quote, and this only decides what the page shows (<see cref="SplitSegment.Shown"/>).
/// </summary>
public static class WrittenLines
{
    /// <summary>Between the source pieces in a line's key (never part of a piece's text).</summary>
    public const string KeySeparator = " ‖ ";

    private const char OpeningMark = '«';
    private const char ClosingMark = '»';
    private const string Space = " ";
    private const string Stop = ".";

    /// <summary>The table key of the line made of these source pieces, in story order.</summary>
    public static string KeyOf(IEnumerable<string> sourcePieceTexts) => string.Join(KeySeparator, sourcePieceTexts);

    /// <summary>Whether a table key is a whole-line entry and not a piece.</summary>
    public static bool IsLineKey(string key) => key.Contains(KeySeparator, StringComparison.Ordinal);

    /// <summary>The line as the join reads it, written whole: the tags, the last with its stop as a colon, then the quotes in « ».</summary>
    public static string Compose(IReadOnlyList<string> tags, IReadOnlyList<string> quotes) => Compose(tags, quotes, []);

    /// <summary>
    /// The same, for a tag with an action (Slice 491): the saying parts first (the last with its colon), the quotes in « », then the action parts after the quote: «مرغ دریایی گفت: «...» و رفت وسط جشن.»
    /// With no <paramref name="actions"/> it is the line as above.
    /// </summary>
    public static string Compose(IReadOnlyList<string> tags, IReadOnlyList<string> quotes, IReadOnlyList<string> actions)
    {
        IEnumerable<string> shownTags = tags.Select((t, i) => i == tags.Count - 1 ? SpeakerFirst.Colon(t) : t);
        string line = string.Join(Space, shownTags) + Space + OpeningMark + string.Join(Space, EndedWithStop(quotes)) + ClosingMark;
        return actions.Count == 0 ? line : line + Space + string.Join(Space, actions);
    }

    // A quote that closes on a comma (the sentence went on past the tag) closes on a full stop inside « ».
    private static IEnumerable<string> EndedWithStop(IReadOnlyList<string> quotes) =>
        quotes.Select((q, i) => i == quotes.Count - 1 && EndsWithComma(q) ? q.TrimEnd()[..^1] + Stop : q);

    private static bool EndsWithComma(string text) => text.TrimEnd().EndsWith(',') || text.TrimEnd().EndsWith('،');

    /// <summary>The line's table key, from the source pieces.</summary>
    public static string KeyOf(IReadOnlyList<SplitSegment> sourcePieces, SpeakerFirst.DialogueLine line) =>
        KeyOf(line.Pieces.Select(i => sourcePieces[i].Segment.Text));

    /// <summary>
    /// <paramref name="joined"/> (the translated pieces in the order the join plays them) with each regrouped line the <paramref name="table"/> holds a whole entry for shown as that entry:
    /// its first piece carries the whole line, the others of the line nothing, and no colon is added. A line with no entry keeps the join's own marking.
    /// </summary>
    public static IReadOnlyList<SplitSegment> Apply(
        IReadOnlyList<SplitSegment> sourcePieces, IReadOnlyList<SplitSegment> joined, IReadOnlyList<SpeakerFirst.DialogueLine> lines, IReadOnlyDictionary<string, string>? table,
        Action<string>? missed = null)
    {
        if (table is null || lines.Count == 0)
        {
            return joined;
        }

        bool converted = table.Keys.Any(IsLineKey);
        var result = joined.ToList();
        foreach (SpeakerFirst.DialogueLine line in lines.Where(l => l.Regrouped))
        {
            string key = KeyOf(sourcePieces, line);
            if (table.TryGetValue(key, out string? whole) && !string.IsNullOrWhiteSpace(whole))
            {
                Show(result, line.Pieces.Select(i => IdentityOf(sourcePieces[i])).ToHashSet(), whole);
            }
            else if (converted)
            {
                missed?.Invoke(key); // a book not converted yet has no entries at all, which is not a miss
            }
        }

        return result;
    }

    private static void Show(List<SplitSegment> pieces, HashSet<(int, int, int, SegmentKind)> identities, string whole)
    {
        bool first = true;
        for (int i = 0; i < pieces.Count; i++)
        {
            if (identities.Contains(IdentityOf(pieces[i])))
            {
                pieces[i] = pieces[i] with { IntroducesQuote = false, Shown = first ? whole : string.Empty };
                first = false;
            }
        }
    }

    // A piece cut for speech keeps the source range and text start of the piece it came from, so all of its parts are the same piece.
    private static (int, int, int, SegmentKind) IdentityOf(SplitSegment piece) => (piece.TextStart, piece.Segment.SourceStart, piece.Segment.SourceEnd, piece.Segment.Kind);
}
