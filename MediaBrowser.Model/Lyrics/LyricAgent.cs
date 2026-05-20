namespace MediaBrowser.Model.Lyrics;

/// <summary>
/// Model representing a lyric agent (singer or background voice).
/// </summary>
public class LyricAgent
{
    /// <summary>
    /// Gets or sets the unique identifier of the agent.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the type of the agent (e.g., "person", "other").
    /// </summary>
    public string AgentType { get; set; } = "person";

    /// <summary>
    /// Gets or sets the name/alias of the agent, if resolved.
    /// </summary>
    public string? Name { get; set; }
}
