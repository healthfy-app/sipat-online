namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>How a run of ffmpeg or ffprobe ended, with what it wrote.</summary>
internal sealed record ProcessRun(int ExitCode, string Output, string Error, bool TimedOut, bool Canceled)
{
    private const int ErrorTailLength = 500;

    /// <summary>The end of <paramref name="text"/>, where ffmpeg says what went wrong; <paramref name="fallback"/> when it said nothing.</summary>
    public static string Tail(string text, string fallback)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0) return fallback;

        return trimmed.Length <= ErrorTailLength ? trimmed : trimmed[^ErrorTailLength..];
    }
}
