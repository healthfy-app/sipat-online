namespace SipatOnline.Infrastructure.Paces;

/// <summary>Section "SipatOnline:WritingPace".</summary>
public sealed class WritingPaceOptions
{
    public const string SectionName = "SipatOnline:WritingPace";

    /// <summary>How many times one person writes in a <see cref="Window"/>.</summary>
    public int Writes { get; set; } = 12;

    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);

    public bool IsValid => Writes > 0 && Window > TimeSpan.Zero;
}
