namespace MediaBrowser.Model.Lyrics;

/// <summary>
/// LyricLineCue model, holds information about the timing of words within a LyricLine.
/// </summary>
public class LyricLineCue
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LyricLineCue"/> class.
    /// </summary>
    /// <param name="position">The start character index of the cue.</param>
    /// <param name="endPosition">The end character index of the cue.</param>
    /// <param name="start">The start of the timestamp the lyric is synced to in ticks.</param>
    /// <param name="end">The end of the timestamp the lyric is synced to in ticks.</param>
    /// <param name="word">The word text for this cue.</param>
    /// <param name="isBackground">Whether the word is a background vocal.</param>
    public LyricLineCue(int position, int endPosition, long start, long? end, string? word = null, bool isBackground = false)
    {
        Position = position;
        EndPosition = endPosition;
        Start = start;
        End = end;
        Word = word;
        IsBackground = isBackground;
    }

    /// <summary>
    /// Gets the start character index of the cue.
    /// </summary>
    public int Position { get; }

    /// <summary>
    /// Gets the end character index of the cue.
    /// </summary>
    public int EndPosition { get; }

    /// <summary>
    /// Gets the timestamp the lyric is synced to in ticks.
    /// </summary>
    public long Start { get; }

    /// <summary>
    /// Gets the end timestamp the lyric is synced to in ticks.
    /// </summary>
    public long? End { get; }

    /// <summary>
    /// Gets the word text.
    /// </summary>
    public string? Word { get; }

    /// <summary>
    /// Gets a value indicating whether the word is a background vocal, such as
    /// a TTML span with <c>ttm:role="x-bg"</c>.
    /// </summary>
    public bool IsBackground { get; }
}
