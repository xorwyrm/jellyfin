using System.Collections.Generic;

namespace MediaBrowser.Model.Lyrics;

/// <summary>
/// Model representing a section of a song (e.g., Verse, Chorus, Bridge).
/// </summary>
public class LyricSection
{
    /// <summary>
    /// Gets or sets the name of the section.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the start time of the section in milliseconds.
    /// </summary>
    public long StartTimeMs { get; set; }

    /// <summary>
    /// Gets or sets the end time of the section in milliseconds.
    /// </summary>
    public long EndTimeMs { get; set; }

    /// <summary>
    /// Gets or sets the lines belonging to this section.
    /// </summary>
    public IReadOnlyList<LyricLine> Lines { get; set; } = [];

    /// <summary>
    /// Gets or sets the default agent identifier for this section.
    /// </summary>
    public string? AgentId { get; set; }
}
