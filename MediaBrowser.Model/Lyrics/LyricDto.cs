using System.Collections.Generic;

namespace MediaBrowser.Model.Lyrics;

/// <summary>
/// LyricResponse model.
/// </summary>
public class LyricDto
{
    /// <summary>
    /// Gets or sets Metadata for the lyrics.
    /// </summary>
    public LyricMetadata Metadata { get; set; } = new();

    /// <summary>
    /// Gets or sets a collection of individual lyric lines.
    /// </summary>
    public IReadOnlyList<LyricLine> Lyrics { get; set; } = [];

    /// <summary>
    /// Gets or sets the list of songwriters.
    /// </summary>
    public IReadOnlyList<string>? Songwriters { get; set; }

    /// <summary>
    /// Gets or sets the language of the lyrics.
    /// </summary>
    public string? Language { get; set; }

    /// <summary>
    /// Gets or sets the list of agents (singers/performers).
    /// </summary>
    public IReadOnlyList<LyricAgent>? Agents { get; set; }

    /// <summary>
    /// Gets or sets the list of song sections.
    /// </summary>
    public IReadOnlyList<LyricSection>? Sections { get; set; }
}
