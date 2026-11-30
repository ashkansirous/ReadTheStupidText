namespace DinoReader.Core;

/// <summary>
/// The sentence a read marks as it plays piece after piece (Slice 491). A regrouped Persian or Arabic line plays its tag first and its quote after, so the quote's source sentence can lie before the tag's;
/// within one read the mark never goes to a lower sentence than the last one, so the line stays on the sentence that shows it and the page never flips back mid-line.
/// </summary>
public sealed class HighlightMarks
{
    private int _last = -1;

    /// <summary>The sentence to mark for a piece whose source sentence is <paramref name="sentence"/>: never below the last one marked in this read.</summary>
    public int Next(int sentence)
    {
        _last = Math.Max(_last, sentence);
        return _last;
    }
}
