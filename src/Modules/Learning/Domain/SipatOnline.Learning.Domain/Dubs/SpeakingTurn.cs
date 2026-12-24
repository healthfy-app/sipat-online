using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>A stretch of a video, in seconds, in which one person speaks.</summary>
public sealed record SpeakingTurn(double Start, double End, int Person)
{
    public double Seconds => End - Start;

    /// <summary>How many seconds of it fall between two moments.</summary>
    public double Within(double start, double end) => Math.Max(0, Math.Min(End, end) - Math.Max(Start, start));

    /// <summary>A video is heard word by word: what one person says without a pause is one turn.</summary>
    public static IReadOnlyList<SpeakingTurn> Join(IEnumerable<SpeakingTurn> words)
    {
        var turns = new List<SpeakingTurn>();
        foreach (var word in words)
        {
            if (turns.Count > 0 && turns[^1] is var last && last.Person == word.Person && word.Start - last.End <= CaptionCues.PauseBreak)
                turns[^1] = last with { End = word.End };
            else
                turns.Add(word);
        }

        return turns;
    }
}
