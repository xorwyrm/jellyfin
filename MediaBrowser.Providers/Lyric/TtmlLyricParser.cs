using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using MediaBrowser.Controller.Lyrics;
using MediaBrowser.Controller.Resolvers;
using MediaBrowser.Model.Lyrics;

namespace MediaBrowser.Providers.Lyric;

/// <summary>
/// TTML Lyric Parser for parsing Timed Text Markup Language lyrics (including Apple Music-style TTML).
/// </summary>
public class TtmlLyricParser : ILyricParser
{
    /// <inheritdoc />
    public string Name => "TtmlLyricProvider";

    /// <inheritdoc />
    public ResolverPriority Priority => ResolverPriority.Fourth;

    /// <inheritdoc />
    public LyricDto? ParseLyrics(LyricFile lyrics)
    {
        if (!Path.GetExtension(lyrics.Name.AsSpan()).Equals(".ttml", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            var doc = XDocument.Parse(lyrics.Content, LoadOptions.PreserveWhitespace);
            if (doc.Root == null || !doc.Root.Name.LocalName.Equals("tt", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var langAttr = doc.Root.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("lang", StringComparison.OrdinalIgnoreCase));
            var language = langAttr?.Value;

            var timingAttr = doc.Root.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("timing", StringComparison.OrdinalIgnoreCase));
            var timingMode = timingAttr?.Value; // "Line" or "Word"

            var agentsList = new List<LyricAgent>();
            var songwritersList = new List<string>();
            var translationsMap = new Dictionary<string, string>();

            // Parse head metadata
            var head = doc.Root.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("head", StringComparison.OrdinalIgnoreCase));
            if (head != null)
            {
                var metadata = head.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("metadata", StringComparison.OrdinalIgnoreCase));
                if (metadata != null)
                {
                    // Parse agents
                    foreach (var agentEl in metadata.Elements().Where(e => e.Name.LocalName.Equals("agent", StringComparison.OrdinalIgnoreCase)))
                    {
                        var idAttr = agentEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("id", StringComparison.OrdinalIgnoreCase));
                        var typeAttr = agentEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("type", StringComparison.OrdinalIgnoreCase));
                        var nameEl = agentEl.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("name", StringComparison.OrdinalIgnoreCase));

                        if (idAttr != null && !string.IsNullOrEmpty(idAttr.Value))
                        {
                            agentsList.Add(new LyricAgent
                            {
                                Id = idAttr.Value,
                                AgentType = typeAttr?.Value ?? "person",
                                Name = nameEl?.Value
                            });
                        }
                    }

                    // Parse iTunesMetadata
                    var itunesMetadata = metadata.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("iTunesMetadata", StringComparison.OrdinalIgnoreCase));
                    if (itunesMetadata != null)
                    {
                        // Songwriters
                        var songwritersEl = itunesMetadata.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("songwriters", StringComparison.OrdinalIgnoreCase));
                        if (songwritersEl != null)
                        {
                            foreach (var swEl in songwritersEl.Elements().Where(e => e.Name.LocalName.Equals("songwriter", StringComparison.OrdinalIgnoreCase)))
                            {
                                var name = swEl.Value.Trim();
                                if (!string.IsNullOrEmpty(name))
                                {
                                    songwritersList.Add(name);
                                }
                            }
                        }

                        // Translations
                        var translationsEl = itunesMetadata.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("translations", StringComparison.OrdinalIgnoreCase));
                        if (translationsEl != null)
                        {
                            foreach (var transEl in translationsEl.Elements().Where(e => e.Name.LocalName.Equals("translation", StringComparison.OrdinalIgnoreCase)))
                            {
                                foreach (var txtEl in transEl.Elements().Where(e => e.Name.LocalName.Equals("text", StringComparison.OrdinalIgnoreCase)))
                                {
                                    var forAttr = txtEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("for", StringComparison.OrdinalIgnoreCase));
                                    if (forAttr != null)
                                      {
                                        var key = forAttr.Value.TrimStart('L', 'l').Trim();
                                        var transText = txtEl.Value.Trim();
                                        if (!string.IsNullOrEmpty(transText))
                                        {
                                            translationsMap[key] = transText;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            var allLines = new List<LyricLine>();
            var sectionsList = new List<LyricSection>();

            // Parse body
            var body = doc.Root.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("body", StringComparison.OrdinalIgnoreCase));
            if (body != null)
            {
                foreach (var childEl in body.Elements())
                {
                    if (childEl.Name.LocalName.Equals("div", StringComparison.OrdinalIgnoreCase))
                    {
                        var sectionName = childEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("songPart", StringComparison.OrdinalIgnoreCase))?.Value;
                        var sectionAgent = childEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("agent", StringComparison.OrdinalIgnoreCase))?.Value;
                        var sectionLines = new List<LyricLine>();

                        foreach (var pEl in childEl.Elements().Where(e => e.Name.LocalName.Equals("p", StringComparison.OrdinalIgnoreCase)))
                        {
                            var line = ParseParagraph(pEl, sectionAgent, timingMode, translationsMap, agentsList);
                            if (line != null)
                            {
                                sectionLines.Add(line);
                                allLines.Add(line);
                            }
                        }

                        if (!string.IsNullOrEmpty(sectionName) && sectionLines.Count > 0)
                        {
                            long startMs = (sectionLines[0].Start ?? 0) / TimeSpan.TicksPerMillisecond;
                            long endMs = (sectionLines[^1].End ?? sectionLines[^1].Start ?? (startMs * TimeSpan.TicksPerMillisecond)) / TimeSpan.TicksPerMillisecond;

                            sectionsList.Add(new LyricSection
                            {
                                Name = sectionName,
                                StartTimeMs = startMs,
                                EndTimeMs = endMs,
                                Lines = sectionLines,
                                AgentId = sectionAgent
                            });
                        }
                    }
                    else if (childEl.Name.LocalName.Equals("p", StringComparison.OrdinalIgnoreCase))
                    {
                        var line = ParseParagraph(childEl, null, timingMode, translationsMap, agentsList);
                        if (line != null)
                        {
                            allLines.Add(line);
                        }
                    }
                }
            }

            // Ensure all lines are sorted by start time
            allLines = allLines.OrderBy(l => l.Start ?? 0).ToList();

            var isSynced = allLines.Any(l => l.Start.HasValue);

            return new LyricDto
            {
                Metadata = new LyricMetadata
                {
                    IsSynced = isSynced
                },
                Lyrics = allLines,
                Songwriters = songwritersList.Count > 0 ? songwritersList : null,
                Language = language,
                Agents = agentsList.Count > 0 ? agentsList : null,
                Sections = sectionsList.Count > 0 ? sectionsList : null
            };
        }
        catch (Exception)
        {
            // Fail silently to let other parsers try
            return null;
        }
    }

    private LyricLine? ParseParagraph(
        XElement pEl,
        string? parentAgent,
        string? timingMode,
        Dictionary<string, string> translationsMap,
        List<LyricAgent> agentsList)
    {
        var beginAttr = pEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("begin", StringComparison.OrdinalIgnoreCase))?.Value;
        var endAttr = pEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("end", StringComparison.OrdinalIgnoreCase))?.Value;
        var agentAttr = pEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("agent", StringComparison.OrdinalIgnoreCase))?.Value;
        var keyAttr = pEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("key", StringComparison.OrdinalIgnoreCase))?.Value;

        long? startTicks = ParseTtmlTimestampToTicks(beginAttr);
        long? endTicks = ParseTtmlTimestampToTicks(endAttr);

        var agentId = agentAttr ?? parentAgent;
        string? singer = null;
        if (!string.IsNullOrEmpty(agentId))
        {
            var matchedAgents = agentId.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(id => agentsList.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase)))
                .Where(a => a != null)
                .ToList();

            if (matchedAgents.Count > 0)
            {
                singer = string.Join(", ", matchedAgents.Select(a => !string.IsNullOrEmpty(a!.Name) ? a.Name : a.Id));
            }
            else
            {
                singer = agentId;
            }
        }

        string? translation = null;
        if (!string.IsNullOrEmpty(keyAttr))
        {
            var key = keyAttr.TrimStart('L', 'l').Trim();
            if (translationsMap.TryGetValue(key, out var transText))
            {
                translation = transText;
            }
        }

        var lineTextBuilder = new System.Text.StringBuilder();
        var cues = new List<LyricLineCue>();
        bool isWordSynced = string.Equals(timingMode, "Word", StringComparison.OrdinalIgnoreCase);

        var interSpanText = new System.Text.StringBuilder();

        // Spans can nest: Apple Music wraps background vocals in a
        // <span ttm:role="x-bg"> whose inner spans carry the word timing.
        void ReadNodes(IEnumerable<XNode> nodes, bool background)
        {
            foreach (var node in nodes)
            {
                if (node is XText textNode)
                {
                    var text = textNode.Value;
                    // Whitespace before the first word is formatting; after
                    // any word, timed or not, it separates words.
                    if (isWordSynced && lineTextBuilder.Length > 0)
                    {
                        interSpanText.Append(text);
                    }
                    else if (!isWordSynced)
                    {
                        lineTextBuilder.Append(text);
                    }
                }
                else if (node is XElement childEl && childEl.Name.LocalName.Equals("span", StringComparison.OrdinalIgnoreCase))
                {
                    var spanBackground = background || IsBackgroundSpan(childEl);
                    if (childEl.Elements().Any(e => e.Name.LocalName.Equals("span", StringComparison.OrdinalIgnoreCase)))
                    {
                        // Background vocals sit against the lead words in
                        // the source; keep a space between them in the text.
                        if (isWordSynced && lineTextBuilder.Length > 0 && interSpanText.Length == 0)
                        {
                            interSpanText.Append(' ');
                        }

                        ReadNodes(childEl.Nodes(), spanBackground);
                        if (isWordSynced && lineTextBuilder.Length > 0 && interSpanText.Length == 0)
                        {
                            interSpanText.Append(' ');
                        }

                        continue;
                    }

                    var spanBeginAttr = childEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("begin", StringComparison.OrdinalIgnoreCase))?.Value;
                    var spanEndAttr = childEl.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("end", StringComparison.OrdinalIgnoreCase))?.Value;
                    var spanText = childEl.Value;

                    var spanStartTicks = ParseSpanTimestampToTicks(spanBeginAttr, startTicks);
                    var spanEndTicks = ParseSpanTimestampToTicks(spanEndAttr, startTicks);

                    string wordPrefix = string.Empty;
                    if (interSpanText.Length > 0)
                    {
                        var gap = interSpanText.ToString();
                        interSpanText.Clear();
                        if (!string.IsNullOrWhiteSpace(gap))
                        {
                            wordPrefix = gap;
                        }
                        else if (gap.Length > 0)
                        {
                            if (lineTextBuilder.Length > 0
                                && !char.IsWhiteSpace(lineTextBuilder[lineTextBuilder.Length - 1])
                                && (spanText.Length == 0 || !char.IsWhiteSpace(spanText[0])))
                            {
                                wordPrefix = " ";
                            }
                        }
                    }

                    var wordText = wordPrefix + spanText;
                    var startCharPos = lineTextBuilder.Length;
                    lineTextBuilder.Append(wordText);
                    var endCharPos = lineTextBuilder.Length;

                    if (spanStartTicks.HasValue)
                    {
                        cues.Add(new LyricLineCue(
                            position: startCharPos,
                            endPosition: endCharPos,
                            start: spanStartTicks.Value,
                            end: spanEndTicks,
                            word: wordText,
                            isBackground: spanBackground));
                    }
                }
            }
        }

        ReadNodes(pEl.Nodes(), false);

        var textStr = lineTextBuilder.ToString();
        if (!isWordSynced || cues.Count == 0)
        {
            textStr = pEl.Value;
        }

        var textTrimmed = textStr.Trim();
        if (string.IsNullOrEmpty(textTrimmed))
        {
            return null;
        }

        var sectionName = pEl.Ancestors()
            .FirstOrDefault(a => a.Name.LocalName.Equals("div", StringComparison.OrdinalIgnoreCase))?
            .Attributes()
            .FirstOrDefault(a => a.Name.LocalName.Equals("songPart", StringComparison.OrdinalIgnoreCase))?
            .Value;

        return new LyricLine(
            text: textTrimmed,
            start: startTicks,
            cues: cues.Count > 0 ? cues : null,
            end: endTicks,
            agentId: agentId,
            translation: translation,
            singer: singer,
            section: sectionName);
    }

    private static bool IsBackgroundSpan(XElement span)
    {
        return span.Attributes().Any(a =>
            a.Name.LocalName.Equals("role", StringComparison.OrdinalIgnoreCase)
            && a.Value.Equals("x-bg", StringComparison.OrdinalIgnoreCase));
    }

    private long? ParseTtmlTimestampToTicks(string? ts)
    {
        if (string.IsNullOrWhiteSpace(ts))
        {
            return null;
        }

        ts = ts.Trim();

        // Check if it's an offset-time format: ending with s, ms, h, m, f, t
        if (ts.EndsWith("ms", StringComparison.OrdinalIgnoreCase))
        {
            if (double.TryParse(ts.Substring(0, ts.Length - 2).Trim(), out double ms))
            {
                return (long)Math.Round(ms * TimeSpan.TicksPerMillisecond);
            }
        }
        else if (ts.EndsWith('s') || ts.EndsWith('S'))
        {
            if (double.TryParse(ts.Substring(0, ts.Length - 1).Trim(), out double s))
            {
                return (long)Math.Round(s * TimeSpan.TicksPerSecond);
            }
        }
        else if (ts.EndsWith('m') || ts.EndsWith('M'))
        {
            if (double.TryParse(ts.Substring(0, ts.Length - 1).Trim(), out double m))
            {
                return (long)Math.Round(m * TimeSpan.TicksPerMinute);
            }
        }
        else if (ts.EndsWith('h') || ts.EndsWith('H'))
        {
            if (double.TryParse(ts.Substring(0, ts.Length - 1).Trim(), out double h))
            {
                return (long)Math.Round(h * TimeSpan.TicksPerHour);
            }
        }

        // Clock-time formats: e.g. "HH:MM:SS.mmm" or "MM:SS.mmm" or "SS.mmm"
        var parts = ts.Split(':');
        if (parts.Length == 1)
        {
            if (double.TryParse(parts[0], out double secs))
            {
                return (long)Math.Round(secs * TimeSpan.TicksPerSecond);
            }
        }
        else if (parts.Length == 2)
        {
            if (double.TryParse(parts[0], out double mins) && double.TryParse(parts[1], out double secs))
            {
                return (long)Math.Round((mins * TimeSpan.TicksPerMinute) + (secs * TimeSpan.TicksPerSecond));
            }
        }
        else if (parts.Length >= 3)
        {
            if (double.TryParse(parts[0], out double hours) && double.TryParse(parts[1], out double mins) && double.TryParse(parts[2], out double secs))
            {
                return (long)Math.Round((hours * TimeSpan.TicksPerHour) + (mins * TimeSpan.TicksPerMinute) + (secs * TimeSpan.TicksPerSecond));
            }
        }

        return null;
    }

    private long? ParseSpanTimestampToTicks(string? ts, long? parentStartTicks)
    {
        if (string.IsNullOrWhiteSpace(ts))
        {
            return null;
        }

        ts = ts.Trim();
        bool isRelative = false;

        if (ts.EndsWith("ms", StringComparison.OrdinalIgnoreCase) ||
            ts.EndsWith('s') || ts.EndsWith('S') ||
            ts.EndsWith('m') || ts.EndsWith('M') ||
            ts.EndsWith('h') || ts.EndsWith('H'))
        {
            isRelative = true;
        }
        else if (!ts.Contains(':', StringComparison.Ordinal))
        {
            if (double.TryParse(ts, out double val))
            {
                long ticks = (long)Math.Round(val * TimeSpan.TicksPerSecond);
                if (parentStartTicks.HasValue && ticks < parentStartTicks.Value)
                {
                    isRelative = true;
                }
            }
        }

        var parsedTicks = ParseTtmlTimestampToTicks(ts);
        if (!parsedTicks.HasValue)
        {
            return null;
        }

        if (isRelative && parentStartTicks.HasValue)
        {
            return parentStartTicks.Value + parsedTicks.Value;
        }

        return parsedTicks.Value;
    }
}
