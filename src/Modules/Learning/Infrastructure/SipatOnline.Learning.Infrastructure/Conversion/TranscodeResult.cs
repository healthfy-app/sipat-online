namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>How a run of the converter ended.</summary>
public sealed record TranscodeResult(bool Succeeded, ConversionError? Error, bool Canceled = false)
{
    public static readonly TranscodeResult Done = new(true, null);

    /// <summary>Stopped because the API is stopping, or the job is no longer this instance's.</summary>
    public static readonly TranscodeResult Stopped = new(false, null, Canceled: true);

    public static TranscodeResult Failed(ConversionError error) => new(false, error);
}
