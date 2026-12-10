namespace SipatOnline.Learning.Application;

/// <summary>How much of a video counts as watched.</summary>
public sealed class LearningProgressOptions
{
    public const string SectionName = "SipatOnline:Learning";

    public int CompletionThresholdPercent { get; set; } = 90;
}
