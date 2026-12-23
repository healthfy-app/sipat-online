namespace SipatOnline.Infrastructure.Pictures;

/// <summary>How the pictures of the pages are made lighter: with which ffmpeg, how long to wait for it and how much to keep.</summary>
public sealed class LightPictureOptions
{
    public const string SectionName = "SipatOnline:LightPictures";

    /// <summary>The ffmpeg that converts: the one of the videos, unless another is set here.</summary>
    public string FfmpegPath { get; set; } = "ffmpeg";

    /// <summary>A picture up to this size is sent as it is: there is nothing to win.</summary>
    public int SmallEnoughBytes { get; set; } = 20 * 1024;

    /// <summary>How much of what was converted stays in memory.</summary>
    public long KeptBytes { get; set; } = 64 * 1024 * 1024;

    /// <summary>How many conversions run at the same time.</summary>
    public int AtOnce { get; set; } = 2;

    /// <summary>How long a request waits for the conversion before it gets the original.</summary>
    public TimeSpan Patience { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>The longest one conversion may take: an ffmpeg that hangs is stopped.</summary>
    public TimeSpan ConversionTimeout { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>After a conversion fails, how long until it is tried again.</summary>
    public TimeSpan RetryAfter { get; set; } = TimeSpan.FromMinutes(1);
}
