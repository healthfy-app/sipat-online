namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>
/// How high someone speaks. In a piece of speech this short the wave repeats itself, and the pitch is how often: the delay at
/// which it looks the most like itself. The pitch of the voice is the median of the loudest pieces: the music behind is what is
/// heard in the others, and a laugh, a question or a piece read wrong does not count.
/// </summary>
public static class VoicePitch
{
    /// <summary>Samples a second: plenty for the pitch of a voice.</summary>
    public const int SampleRate = 8000;

    /// <summary>Nobody speaks higher than 400 hertz nor lower than 65.</summary>
    private const int ShortestDelay = SampleRate / 400;

    private const int LongestDelay = SampleRate / 65;

    /// <summary>50 milliseconds.</summary>
    private const int PieceLength = SampleRate / 20;

    /// <summary>Only the loudest piece in every four is measured.</summary>
    private const int PiecesForEachMeasured = 4;

    /// <summary>Quieter than this, a piece is silence (about 40 dB below the loudest a sample gets).</summary>
    private const double Silence = 300;

    /// <summary>How much like itself, from 0 to 1, the wave must be to come from a voice, and not from a consonant or a noise.</summary>
    private const double Voiced = 0.6;

    /// <summary>Every multiple of the delay looks alike too: the shortest one this close to the best is the pitch.</summary>
    private const double AsGood = 0.9;

    /// <summary>Half a second of voice, at least, to tell anything.</summary>
    private const int FewestPieces = 10;

    /// <summary>The pitch of a voice in hertz; null when there is too little of it to tell.</summary>
    public static double? Of(ReadOnlySpan<short> samples)
    {
        var pieces = new List<(int At, double Loudness)>();
        for (var at = 0; at + PieceLength + LongestDelay <= samples.Length; at += PieceLength)
            pieces.Add((at, LoudnessOf(samples.Slice(at, PieceLength))));

        var pitches = new List<double>();
        foreach (var (at, _) in pieces.Where(piece => piece.Loudness >= Silence)
                     .OrderByDescending(piece => piece.Loudness).Take(pieces.Count / PiecesForEachMeasured))
        {
            if (OfPiece(samples.Slice(at, PieceLength + LongestDelay)) is { } pitch) pitches.Add(pitch);
        }

        if (pitches.Count < FewestPieces) return null;

        pitches.Sort();
        return pitches[pitches.Count / 2];
    }

    private static double? OfPiece(ReadOnlySpan<short> samples)
    {
        var likeness = new double[LongestDelay + 1];
        for (var delay = ShortestDelay; delay <= LongestDelay; delay++) likeness[delay] = LikenessAt(samples, delay);
        var best = likeness.Max();
        if (best < Voiced) return null;

        var found = Array.FindIndex(likeness, alike => alike >= best * AsGood);
        while (found < LongestDelay && likeness[found + 1] > likeness[found]) found++;
        return (double)SampleRate / found;
    }

    private static double LoudnessOf(ReadOnlySpan<short> samples)
    {
        var sum = 0.0;
        foreach (var sample in samples) sum += (double)sample * sample;
        return Math.Sqrt(sum / samples.Length);
    }

    /// <summary>How much the piece looks like what comes <paramref name="delay"/> samples later: 1 is the same wave.</summary>
    private static double LikenessAt(ReadOnlySpan<short> samples, int delay)
    {
        double both = 0, now = 0, later = 0;
        for (var index = 0; index < PieceLength; index++)
        {
            double sample = samples[index], delayed = samples[index + delay];
            both += sample * delayed;
            now += sample * sample;
            later += delayed * delayed;
        }

        return now == 0 || later == 0 ? 0 : both / Math.Sqrt(now * later);
    }
}
