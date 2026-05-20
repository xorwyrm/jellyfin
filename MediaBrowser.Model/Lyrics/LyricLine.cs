using System.Collections.Generic;

namespace MediaBrowser.Model.Lyrics;

/// <summary>
/// Lyric model.
/// </summary>
public class LyricLine
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LyricLine"/> class.
    /// </summary>
    /// <param name="text">The lyric text.</param>
    /// <param name="start">The lyric start time in ticks.</param>
    /// <param name="cues">The time-aligned cues for the song's lyrics.</param>
    /// <param name="end">The lyric end time in ticks.</param>
    /// <param name="agentId">The lyric line's agent identifier.</param>
    /// <param name="translation">The lyric line's translation.</param>
    /// <param name="singer">The lyric line's singer name.</param>
    /// <param name="section">The lyric line's section name.</param>
    public LyricLine(
        string text,
        long? start = null,
        IReadOnlyList<LyricLineCue>? cues = null,
        long? end = null,
        string? agentId = null,
        string? translation = null,
        string? singer = null,
        string? section = null)
    {
        Text = text;
        Start = start;
        Cues = cues;
        End = end;
        AgentId = agentId;
        Translation = translation;
        Singer = singer;
        Section = section;
    }

    /// <summary>
    /// Gets the text of this lyric line.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Gets the start time in ticks.
    /// </summary>
    public long? Start { get; }

    /// <summary>
    /// Gets the time-aligned cues for the song's lyrics.
    /// </summary>
    public IReadOnlyList<LyricLineCue>? Cues { get; }

    /// <summary>
    /// Gets the end time in ticks.
    /// </summary>
    public long? End { get; }

    /// <summary>
    /// Gets the agent identifier.
    /// </summary>
    public string? AgentId { get; }

    /// <summary>
    /// Gets the translation.
    /// </summary>
    public string? Translation { get; }

    /// <summary>
    /// Gets the singer name.
    /// </summary>
    public string? Singer { get; }

    /// <summary>
    /// Gets the section name.
    /// </summary>
    public string? Section { get; }
}
