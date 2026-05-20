using System.IO;
using System.Linq;
using MediaBrowser.Model.Lyrics;
using MediaBrowser.Providers.Lyric;
using Xunit;

namespace Jellyfin.Providers.Tests.Lyrics;

public static class TtmlLyricParserTests
{
    [Fact]
    public static void ParseBuryMe()
    {
        var parser = new TtmlLyricParser();
        var fileContents = File.ReadAllText(@"C:\Users\Marshall\Music\JellyfinTestMusic\PinkPantheress\Heaven knows\06. Bury Me.ttml");
        var parsed = parser.ParseLyrics(new LyricFile("06. Bury Me.ttml", fileContents));
        Assert.NotNull(parsed);

        using var sw = new StreamWriter(@"C:\Users\Marshall\.gemini\antigravity\brain\4eeb6aa3-6d80-479c-a77b-d5bb7ca7565c\scratch\test_output.txt");
        foreach (var line in parsed.Lyrics.Take(10))
        {
            sw.WriteLine($"LINE: '{line.Text}'");
            if (line.Cues != null)
            {
                foreach (var cue in line.Cues)
                {
                    sw.WriteLine($"  CUE: '{cue.Word}' ({cue.Position}-{cue.EndPosition})");
                }
            }
        }
    }

    [Fact]
    public static void ParseTtmlWithFullFeatures()
    {
        var parser = new TtmlLyricParser();
        var fileContents = File.ReadAllText(Path.Combine("Test Data", "Lyrics", "TestSong.ttml"));
        var parsed = parser.ParseLyrics(new LyricFile("TestSong.ttml", fileContents));

        Assert.NotNull(parsed);
        Assert.Equal("en", parsed.Language);
        Assert.True(parsed.Metadata.IsSynced);

        // Songwriters
        Assert.NotNull(parsed.Songwriters);
        Assert.Equal(2, parsed.Songwriters.Count);
        Assert.Equal("Songwriter One", parsed.Songwriters[0]);
        Assert.Equal("Songwriter Two", parsed.Songwriters[1]);

        // Agents
        Assert.NotNull(parsed.Agents);
        Assert.Equal(3, parsed.Agents.Count);

        var agent1 = parsed.Agents.First(a => a.Id == "singerA");
        Assert.Equal("person", agent1.AgentType);
        Assert.Equal("Alice", agent1.Name);

        var agent3 = parsed.Agents.First(a => a.Id == "bgVoice");
        Assert.Equal("other", agent3.AgentType);
        Assert.Equal("Background Vocal", agent3.Name);

        // Sections
        Assert.NotNull(parsed.Sections);
        Assert.Equal(2, parsed.Sections.Count);

        var section1 = parsed.Sections[0];
        Assert.Equal("Verse 1", section1.Name);
        Assert.Equal("singerA", section1.AgentId);
        Assert.Equal(2, section1.Lines.Count);

        var section2 = parsed.Sections[1];
        Assert.Equal("Chorus", section2.Name);
        Assert.Equal("bgVoice", section2.AgentId);
        Assert.Single(section2.Lines);

        // Lyrics Lines
        Assert.Equal(3, parsed.Lyrics.Count);

        // Line 1
        var line1 = parsed.Lyrics[0];
        Assert.Equal("Hello world this is it", line1.Text);
        // begin="0.5s" -> 0.5 * 10,000,000 = 5,000,000 ticks
        Assert.Equal(5000000, line1.Start);
        // end="4.0s" -> 40,000,000 ticks
        Assert.Equal(40000000, line1.End);
        Assert.Equal("singerA", line1.AgentId);
        Assert.Equal("Alice", line1.Singer);
        Assert.Equal("Verse 1", line1.Section);
        Assert.Equal("Bonjour le monde", line1.Translation);

        // Line 1 Word Cues
        Assert.NotNull(line1.Cues);
        Assert.Equal(5, line1.Cues.Count);

        // Cue 1: span begin="0.5s" -> relative to parent 0.5s -> 0.5s + 0.5s = 1.0s = 10,000,000 ticks
        Assert.Equal(10000000, line1.Cues[0].Start);
        // span end="1.0s" -> relative to parent 0.5s -> 0.5s + 1.0s = 1.5s = 15,000,000 ticks
        Assert.Equal(15000000, line1.Cues[0].End);
        Assert.Equal("Hello ", line1.Cues[0].Word);
        Assert.Equal(0, line1.Cues[0].Position);
        Assert.Equal(6, line1.Cues[0].EndPosition);

        // Cue 2 (whitespace reconstruction checked): word should start with space if it follows interSpanText whitespace
        // " world " -> word is "world " (with trailing space because that is part of the span text)
        // Wait, "world " in span was "world "
        Assert.Equal(6, line1.Cues[1].Position);
        Assert.Equal(12, line1.Cues[1].EndPosition);
        Assert.Equal("world ", line1.Cues[1].Word);

        // Line 2
        var line2 = parsed.Lyrics[1];
        Assert.Equal("Bob and Alice sing", line2.Text);
        // begin="00:05.000" -> 50,000,000 ticks
        Assert.Equal(50000000, line2.Start);
        Assert.Equal(85000000, line2.End);
        Assert.Equal("singerA singerB", line2.AgentId);
        Assert.Equal("Alice, Bob", line2.Singer);
        Assert.Equal("C'est la vie", line2.Translation);

        // Line 2 Word Cues (unitless timing heuristic checked)
        Assert.NotNull(line2.Cues);
        Assert.Equal(4, line2.Cues.Count);
        // span begin="5.0" -> unitless, >= parent start (5.0s), so absolute: 5.0s = 50,000,000 ticks
        Assert.Equal(50000000, line2.Cues[0].Start);
        Assert.Equal(60000000, line2.Cues[0].End);
        Assert.Equal("Bob ", line2.Cues[0].Word);

        // Line 3 (Chorus - plain text line under div)
        var line3 = parsed.Lyrics[2];
        Assert.Equal("This is chorus", line3.Text);
        Assert.Equal(100000000, line3.Start);
        Assert.Equal(150000000, line3.End);
        Assert.Equal("bgVoice", line3.AgentId);
        Assert.Equal("Background Vocal", line3.Singer);
        Assert.Equal("Chorus", line3.Section);
        Assert.Null(line3.Cues);
        Assert.Null(line3.Translation);
    }
}
